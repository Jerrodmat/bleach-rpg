using Godot;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Security.Cryptography;
using Env=Godot.Environment;

namespace Adventure;

// QA-only fixture, uses existing SpatialCoreBoxesCheck.cs observer of real
// native primitive setter arrays. No duplicate production partial hook.
public partial class KarakuraRoadFilteringCheck:Node3D
{
    static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException("ROAD FILTER: "+message);}
    async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    static void Vec(BinaryWriter w,Vector3 p){w.Write(p.X);w.Write(p.Y);w.Write(p.Z);}
    static void Pose(BinaryWriter w,Transform3D t){Vec(w,t.Origin);Vec(w,t.Basis.X);Vec(w,t.Basis.Y);Vec(w,t.Basis.Z);}
    static void ColorData(BinaryWriter w,Color c){w.Write(c.R);w.Write(c.G);w.Write(c.B);w.Write(c.A);}
    static void Bounds(BinaryWriter w,Aabb b){Vec(w,b.Position);Vec(w,b.Size);}
    static string Hash(Action<BinaryWriter> action)
    {
        using var stream=new MemoryStream();using(var w=new BinaryWriter(stream,System.Text.Encoding.UTF8,true))action(w);
        return Convert.ToHexString(SHA256.HashData(stream.ToArray()));
    }
    static string MaterialKey(PrimitiveMesh p)=>p.Material switch
    {
        ShaderMaterial s=>"shader:"+s.Shader.Code,
        StandardMaterial3D s=>$"standard:{s.ShadingMode}/{s.Transparency}/{s.VertexColorUseAsAlbedo}/{s.Roughness}/{s.EmissionEnabled}/{s.Emission}/{s.EmissionEnergyMultiplier}",
        _=>p.Material?.GetClass().ToString()??"none"
    };
    static string ShapeKey(Shape3D? s)=>s switch
    {
        BoxShape3D b=>"box:"+b.Size,CylinderShape3D c=>"cylinder:"+c.Radius+":"+c.Height,
        SphereShape3D c=>"sphere:"+c.Radius,CapsuleShape3D c=>"capsule:"+c.Radius+":"+c.Height,
        ConcavePolygonShape3D c=>"faces:"+string.Join(";",c.GetFaces()),
        ConvexPolygonShape3D c=>"points:"+string.Join(";",c.Points),_=>s?.GetClass().ToString()??"null"
    };
    readonly record struct Footprint(string Colliders,string DirectVisuals,string PrimitiveRows,
        int PhysicsShapes,int VisualMeshes,int PrimitiveBatches,int PrimitiveRowsCount,int NonPrimitiveBatches);
    static Footprint Snapshot(WorldArt world)
    {
        var colliders=world.FindChildren("*","CollisionShape3D",true,false).OfType<CollisionShape3D>()
            .Where(c=>!c.IsQueuedForDeletion()).ToArray();
        var meshes=world.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>()
            .Where(m=>m.Mesh!=null&&!m.IsQueuedForDeletion()).ToArray();
        var batches=world.SpatialBoxesForQa.Where(b=>GodotObject.IsInstanceValid(b.Node)&&
            !b.Node.IsQueuedForDeletion()&&b.Node.IsInsideTree()).ToArray();
        var others=world.FindChildren("*","MultiMeshInstance3D",true,false).OfType<MultiMeshInstance3D>()
            .Where(n=>GodotObject.IsInstanceValid(n)&&n.Multimesh?.Mesh!=null&&!n.IsQueuedForDeletion()&&
                !batches.Any(b=>b.Node==n)).ToArray();
        var physics=Hash(w=>{
            foreach(var c in colliders){Pose(w,c.GlobalTransform);w.Write(ShapeKey(c.Shape));w.Write(c.Disabled);}
        });
        var direct=Hash(w=>{
            foreach(var n in meshes)
            {
                var mesh=n.Mesh!;w.Write(mesh.GetClass().ToString());Pose(w,n.GlobalTransform);Bounds(w,mesh.GetAabb());
                w.Write((int)n.CastShadow);w.Write(mesh.GetSurfaceCount());
                if(mesh is ArrayMesh a)for(int i=0;i<a.GetSurfaceCount();i++)
                {
                    using var arr=a.SurfaceGetArrays(i);
                    var pts=arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();w.Write(pts.Length);
                    foreach(var v in pts)Vec(w,v);
                    var ix=arr[(int)Mesh.ArrayType.Index];
                    if(ix.VariantType==Variant.Type.PackedInt32Array)
                    {var ints=ix.AsInt32Array();w.Write(ints.Length);foreach(int j in ints)w.Write(j);}
                    else w.Write(0);
                }
                if(mesh is PlaneMesh p){w.Write(p.Size.X);w.Write(p.Size.Y);}
            }
            // Non-primitive town-tree native batches: exact current structure,
            // bounds and count, not Dummy-backend GPU buffer readback.
            foreach(var n in others){string name=n.Name.ToString();w.Write(name.StartsWith("@")?"generated":name);Pose(w,n.GlobalTransform);
                Bounds(w,n.CustomAabb);w.Write(n.Multimesh!.InstanceCount);w.Write(n.Multimesh.UseColors);
                w.Write((int)n.CastShadow);w.Write(n.VisibilityRangeEnd);w.Write(n.VisibilityRangeEndMargin);}
        });
        var rows=Hash(w=>{
            foreach(var x in batches)
            {
                var n=x.Node;var mm=n.Multimesh;var mesh=(PrimitiveMesh)mm.Mesh;
                w.Write(n.GetParent().Name.ToString());w.Write(mesh.GetClass().ToString());Bounds(w,mesh.GetAabb());
                w.Write(MaterialKey(mesh));w.Write(x.Core);w.Write(mm.InstanceCount);w.Write(mm.UseColors);
                w.Write((int)n.CastShadow);w.Write(n.VisibilityRangeBegin);w.Write(n.VisibilityRangeEnd);
                w.Write(n.VisibilityRangeBeginMargin);w.Write(n.VisibilityRangeEndMargin);
                Need(x.Rows.Length==mm.InstanceCount&&mm.UseColors,"actual setter row count/colors");
                foreach(var (pose,tint) in x.Rows){Pose(w,pose);ColorData(w,tint);}
            }
        });
        return new(physics,direct,rows,colliders.Length,meshes.Length,batches.Length,batches.Sum(b=>b.Rows.Length),others.Length);
    }
    static ShaderMaterial Ground(WorldArt w)=>(ShaderMaterial)((PlaneMesh)w.GetChildren().OfType<MeshInstance3D>()
        .Single(n=>n.Mesh is PlaneMesh p&&p.Material is ShaderMaterial m&&m.Shader.Code.Contains("karakura_road_filtering")).Mesh!).Material!;
    static void ValidateGround(WorldArt world,bool expected)
    {
        var ground=Ground(world);var code=ground.Shader.Code;
        Need(ground.GetShaderParameter("karakura_road_filtering").AsBool()==expected&&
            code.Contains("along>5.8 && along<8.9 && across<4.48")&&
            code.Contains("abs(across-4.65)<.08")&&code.Contains("abs(along-10.)<.14")&&
            code.Contains("along>10. && across<.072 && mod(along,4.)<2.5")&&
            code.Contains("if(channel<26. && road.y>8. && abs(p.y)<1088.) discard;")&&
            code.Contains("road_mirror_pulse(across,.31,.85,.55,aw)")&&
            code.Contains("road_sinc(60.*aw)")&&code.Contains("vec3(.81,.8,.74)")&&
            code.Contains("vec3(.98,.58,.11)")&&code.Contains("vec3(.97,.6,.12)"),
            "actual literal original road masks/channel discard/colors preserved and new filter path present");
        var uniforms=ground.Shader.GetShaderUniformList().Select(p=>p.AsGodotDictionary()["name"].AsString()).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
        Need(uniforms.SequenceEqual(new[]{"dark","karakura_painted_town","karakura_rain_afterglow","karakura_road_filtering",
            "realm","retained_film","retained_puddles","town","wet"}),"actual shader parser has exact original eight + one filter flag");
    }
    static string MaterialTime(WorldArt world,float time)
    {
        var ground=Ground(world);var env=world.GetChildren().OfType<WorldEnvironment>().Single().Environment!;
        var sun=world.GetChildren().OfType<DirectionalLight3D>().Single();
        var sky=(ShaderMaterial)env.Sky!.SkyMaterial!;
        var phase=TownPlan.Sky(time);
        Need(Mathf.Abs(ground.GetShaderParameter("wet").AsSingle()-phase.Rain)<.0002f&&
            Mathf.Abs(ground.GetShaderParameter("dark").AsSingle()-phase.Lights)<.0002f,
            "exact original weather/light authority");
        return Hash(w=>{
            foreach(string k in new[]{"wet","dark","retained_film","retained_puddles"})w.Write(ground.GetShaderParameter(k).AsSingle());
            foreach(string k in new[]{"town","karakura_painted_town","karakura_rain_afterglow"})w.Write(ground.GetShaderParameter(k).AsBool());
            foreach(string k in new[]{"evening","night","rain","morning"})w.Write(sky.GetShaderParameter(k).AsSingle());
            w.Write(env.FogDensity);w.Write(env.AmbientLightEnergy);w.Write(env.SsaoIntensity);
            w.Write(env.SsaoRadius);ColorData(w,env.AmbientLightColor);ColorData(w,env.FogLightColor);
            w.Write(sun.LightEnergy);ColorData(w,sun.LightColor);Vec(w,sun.RotationDegrees);
            w.Write(sun.ShadowEnabled);w.Write(sun.DirectionalShadowMaxDistance);
        });
    }
    readonly record struct Hit(bool Found,Vector3 At,Vector3 Normal);
    Hit Ray(Vector3 from,Vector3 to)
    {
        using var q=PhysicsRayQueryParameters3D.Create(from,to,1);using var r=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return r.Count==0?default:new(true,r["position"].AsVector3(),r["normal"].AsVector3());
    }
    Hit[] Rays()=>[
        Ray(new(0,2,0),new(0,-2,0)),Ray(new(0,1.1f,8),new(0,1.1f,-60)),
        Ray(new(-10,1.1f,0),new(10,1.1f,0)),Ray(new(256,4,0),new(256,-5,0)),
        Ray(new(256,4,24),new(256,-5,24)),Ray(new(231,4,24),new(231,-5,24)),
        Ray(new(260,1.1f,0),new(245,1.1f,0))];
    static bool Same(Hit[] a,Hit[] b)=>a.Zip(b).All(p=>p.First.Found==p.Second.Found&&
        (!p.First.Found||p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f));
    async Task<Vector3[]> Routes()
    {
        var cap=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        cap.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(cap);await Frames();var ends=new List<Vector3>();
        foreach(var (from,delta) in new (Vector3,Vector3)[]{
            (new(0,.12f,8),Vector3.Forward*52),(new(-10,.12f,0),Vector3.Right*20),
            (new(227,.12f,0),Vector3.Right*58)})
        {
            cap.GlobalPosition=from;cap.ResetPhysicsInterpolation();using var hit=cap.MoveAndCollide(delta);
            Need(hit==null&&cap.GlobalPosition.DistanceTo(from+delta)<.008f,"actual clear road/bridge route "+from);
            ends.Add(cap.GlobalPosition);
        }
        cap.QueueFree();await Frames();return ends.ToArray();
    }
    async Task Retire(WorldArt w)
    {
        foreach(var n in w.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>()){n.Stop();n.Stream=null;}
        foreach(var n in w.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>()){n.Stop();n.Stream=null;}
        ulong began=Time.GetTicksMsec();int frames=0;
        do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
        while(frames<4||Time.GetTicksMsec()-began<250);
        w.QueueFree();await Frames(6);Need(!GodotObject.IsInstanceValid(w),"world retired");
    }
    public override async void _Ready()
    {
        bool start=WorldArt.KarakuraRoadFilteringRequested;
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/karakura-road-filtering-test"));
        bool headless=DisplayServer.GetName()=="headless"&&Path.GetFullPath(ProjectSettings.GlobalizePath("user://"))
            .StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);
        bool gpu=QaCapture.Allowed(OS.GetCmdlineUserArgs(),DisplayServer.GetName(),RenderingServer.RenderLoopEnabled,
            ProjectSettings.GetSetting("application/config/use_custom_user_dir",false).AsBool(),
            ProjectSettings.GetSetting("application/config/custom_user_dir_name","").AsString(),OS.GetUserDataDir());
        if(!headless&&!gpu){GD.PrintErr("Use dedicated road filtering QA profile");GetTree().Quit(1);return;}
        try
        {
            Need(start==OS.GetCmdlineUserArgs().Contains("--karakura-road-filtering"),"default OFF / explicit flag");
            var camera=new Camera3D{Fov=62,Far=600};AddChild(camera);camera.Current=true;
            var shots=new (string,Vector3,Vector3)[]{
                ("street-diagonal",new(-8,3.1f,14),new(0,1.2f,0)),
                ("source-default",new(0,1.48f+6.8f*Mathf.Sin(.14f),8+6.8f*Mathf.Cos(.14f)),new(0,1.48f,8)),
                ("bridge",new(248,3,12),new(256,0,0))};
            async Task Capture(WorldArt w,string side)
            {
                if(!gpu)return;
                foreach(float time in new[]{0f,168f,240f})
                foreach(var (name,at,target) in shots)
                foreach(float jitter in new[]{0f,.02f})
                {
                    var shift=Vector3.Right*jitter;
                    camera.GlobalPosition=at+shift;camera.LookAt(target+shift);camera.ResetPhysicsInterpolation();
                    w.TickTown(time,camera.GlobalPosition,false);await Frames();
                    await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    var image=GetViewport().GetTexture().GetImage();
                    Need(image!=null&&!image.IsEmpty()&&image.SavePng(ProjectSettings.GlobalizePath(
                        $"user://road-{side}-{name}-time{time:F0}-jitter{jitter:F2}.png"))==Error.Ok,
                        "actual controlled GPU viewport");
                }
            }
            float[] times=[0,168,194,240,480];string[] OldTime(WorldArt w)
            {
                var evidence=new List<string>();
                foreach(float t in times){w.TickTown(t,new(0,0,8),false);evidence.Add(MaterialTime(w,t));}
                return evidence.ToArray();
            }
            WorldArt.KarakuraRoadFilteringRequested=false;
            var old=new WorldArt{CaptureAllSpatialBoxesForQa=true};AddChild(old);old.Build(0);
            old.Stream(new(256,0,0),Vector3.Zero);await Frames(6);
            ValidateGround(old,false);var baseline=Snapshot(old);var rays=Rays();var routes=await Routes();var clock=OldTime(old);
            Need(baseline.PhysicsShapes>100&&baseline.PrimitiveRowsCount>1000&&rays[0].Found&&!rays[1].Found&&!rays[2].Found&&
                rays[3].Found&&rays[4].Found&&Mathf.Abs(rays[3].At.Y)<.003f&&Mathf.Abs(rays[4].At.Y+3.4f)<.003f,
                "actual floor/bridge/river-bed and clear road authority");
            await Capture(old,"A-original");await Retire(old);
            WorldArt.KarakuraRoadFilteringRequested=true;
            var next=new WorldArt{CaptureAllSpatialBoxesForQa=true};AddChild(next);next.Build(0);
            next.Stream(new(256,0,0),Vector3.Zero);await Frames(6);
            ValidateGround(next,true);
            Need(baseline==Snapshot(next)&&Same(rays,Rays())&&routes.Zip(await Routes()).All(p=>p.First.DistanceTo(p.Second)<.003f)&&
                clock.SequenceEqual(OldTime(next)),
                "exact original physical collider/road/camera ground geometry, actual setter rows, river/rays/capsule and weather clocks invariant");
            await Capture(next,"B-filtered");await Retire(next);
            // An actual non-town arena must never activate the town filter
            // even when the global QA flag is requested.
            var arena=new WorldArt();AddChild(arena);arena.Build(0,true);await Frames();
            Need(!Ground(arena).GetShaderParameter("town").AsBool()&&!Ground(arena).GetShaderParameter("karakura_road_filtering").AsBool(),
                "non-town world inherits no road filter");
            await Retire(arena);
            GD.Print($"ROAD FILTER PASS {baseline.PhysicsShapes} collider shapes; {baseline.VisualMeshes} direct meshes; {baseline.PrimitiveRowsCount} exact native setter rows; {baseline.NonPrimitiveBatches} other native batch structures; seven rays/three routes/five original weather times and non-town untouched; GPU screenshots {gpu}");
            GetTree().Quit();
        }
        catch(Exception err){GD.PushError(err.ToString());GetTree().Quit(1);}
        finally{WorldArt.KarakuraRoadFilteringRequested=start;}
    }
}
