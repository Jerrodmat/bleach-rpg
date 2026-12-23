using Godot;
using System.IO;
using System.Security.Cryptography;
using Env=Godot.Environment;
namespace Adventure;

public partial class KarakuraPaintedTownCheck:Node3D
{
    static void Need(bool ok,string why){if(!ok)throw new Exception("Karakura painted town: "+why);}
    static bool Near(float a,float b)=>Mathf.Abs(a-b)<.0002f;
    async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    // Optional implementation only in disposable QA stage; actual author
    // submissions from existing reusable Flush overlay, never shipping.
    static partial void PaintedTownQaArm(WorldArt world,ref bool installed);
    static partial void PaintedTownQaRead(WorldArt world,MultiMesh batch,ref bool found,
        ref Transform3D[] poses,ref Color[] tints);
    static string Hash(Action<BinaryWriter> action)
    {
        using var bytes=new MemoryStream();using(var w=new BinaryWriter(bytes,System.Text.Encoding.UTF8,true))action(w);
        return Convert.ToHexString(SHA256.HashData(bytes.ToArray()));
    }
    static void Vec(BinaryWriter w,Vector3 v){w.Write(v.X);w.Write(v.Y);w.Write(v.Z);}
    static void Pose(BinaryWriter w,Transform3D t){Vec(w,t.Origin);Vec(w,t.Basis.X);Vec(w,t.Basis.Y);Vec(w,t.Basis.Z);}
    static void Bounds(BinaryWriter w,Aabb b){Vec(w,b.Position);Vec(w,b.Size);}
    static void MeshData(BinaryWriter w,Mesh mesh)
    {
        w.Write(mesh.GetClass().ToString());Bounds(w,mesh.GetAabb());w.Write(mesh.GetSurfaceCount());
        if(mesh is not ArrayMesh ar)return;
        for(int i=0;i<ar.GetSurfaceCount();i++)
        {
            using var a=ar.SurfaceGetArrays(i);
            var pts=a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            w.Write(pts.Length);foreach(var p in pts)Vec(w,p);
            var ix=a[(int)Mesh.ArrayType.Index];
            if(ix.VariantType==Variant.Type.PackedInt32Array)
            {
                int[] q=ix.AsInt32Array();w.Write(q.Length);foreach(int j in q)w.Write(j);
            }
            else w.Write(0);
        }
    }
    readonly record struct SceneEvidence(string Geometry,string Submissions,int Colliders,int Meshes,int Batches,int Instances,
        int Authored,int DirectBuffers,string Actor,string[] Times,Vector3[] Travel);
    static (string Geometry,string Submissions,int Colliders,int Meshes,int Batches,int Instances,int Authored,int DirectBuffers)
        Geometry(WorldArt world)
    {
        var colliders=world.FindChildren("*","CollisionShape3D",true,false).OfType<CollisionShape3D>()
            .Where(c=>c.Shape!=null&&!c.IsQueuedForDeletion()).ToArray();
        var meshes=world.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>()
            .Where(m=>m.Mesh!=null&&!m.IsQueuedForDeletion()).ToArray();
        var batches=world.FindChildren("*","MultiMeshInstance3D",true,false).OfType<MultiMeshInstance3D>()
            .Where(m=>m.Multimesh?.Mesh!=null&&!m.IsQueuedForDeletion()).ToArray();
        int authored=0,direct=0,instances=batches.Sum(m=>m.Multimesh!.InstanceCount);
        string payload=Hash(w=>
        {
            foreach(var batch in batches)
            {
                var mm=batch.Multimesh!;w.Write(mm.InstanceCount);
                bool found=false;Transform3D[] poses=[];Color[] tints=[];
                PaintedTownQaRead(world,mm,ref found,ref poses,ref tints);
                if(found)
                {
                    Need(poses.Length==mm.InstanceCount&&tints.Length==mm.InstanceCount&&mm.UseColors&&!mm.UseCustomData,
                        "actual authored submit length");
                    for(int i=0;i<poses.Length;i++)
                    {
                        var p=poses[i];var c=tints[i];
                        Need(p.Origin.IsFinite()&&p.Basis.X.IsFinite()&&p.Basis.Y.IsFinite()&&p.Basis.Z.IsFinite()&&
                            float.IsFinite(c.R+c.G+c.B+c.A),"actual submitted finite street lot data");
                        Pose(w,p);w.Write(c.R);w.Write(c.G);w.Write(c.B);w.Write(c.A);
                    }
                    authored+=poses.Length;
                }
                else
                {
                    // The only separate native town instance submissions
                    // are authored tree batch buffers, already directly
                    // populated and independently verified by TreeArtCheck.
                    float[] raw=mm.Buffer;
                    Need((batch.Name.ToString() is "KarakuraTreeBark" or "KarakuraTreeCanopy")&&
                        !mm.UseCustomData&&raw.Length==mm.InstanceCount*(mm.UseColors?16:12)&&raw.All(float.IsFinite),
                        "unobserved real instance batch "+batch.Name);
                    foreach(float v in raw)w.Write(v);direct+=mm.InstanceCount;
                }
            }
        });
        Need(authored+direct==instances&&authored>1000&&direct>0&&meshes.Length>10&&colliders.Length>100&&batches.Length>20,
            "real streamed town topology/batch coverage");
        string geo=Hash(w=>
        {
            foreach(var c in colliders)
            {
                Pose(w,c.GlobalTransform);w.Write(c.Shape!.GetClass().ToString());w.Write(c.Disabled);
                switch(c.Shape)
                {
                    case BoxShape3D b:Vec(w,b.Size);break;
                    case CylinderShape3D cy:w.Write(cy.Height);w.Write(cy.Radius);break;
                    case CapsuleShape3D cp:w.Write(cp.Height);w.Write(cp.Radius);break;
                    case SphereShape3D sp:w.Write(sp.Radius);break;
                    case ConvexPolygonShape3D cv:foreach(var p in cv.Points)Vec(w,p);break;
                    case ConcavePolygonShape3D tri:foreach(var p in tri.GetFaces())Vec(w,p);break;
                }
            }
            foreach(var m in meshes){Pose(w,m.GlobalTransform);w.Write((int)m.CastShadow);MeshData(w,m.Mesh!);}
            foreach(var b in batches)
            {
                Pose(w,b.GlobalTransform);w.Write((int)b.CastShadow);MeshData(w,b.Multimesh!.Mesh!);
                w.Write(b.Multimesh.InstanceCount);
            }
        });
        return(geo,payload,colliders.Length,meshes.Length,batches.Length,instances,authored,direct);
    }
    static ShaderMaterial Ground(WorldArt w)=>(ShaderMaterial)((PlaneMesh)w.GetChildren().OfType<MeshInstance3D>()
        .Single(n=>n.Mesh is PlaneMesh p&&p.Material is ShaderMaterial sh&&sh.Shader.Code.Contains("karakura_painted_town")).Mesh!).Material!;
    static ShaderMaterial[] Materials(WorldArt world,string code)
    {
        return world.FindChildren("*","MultiMeshInstance3D",true,false).OfType<MultiMeshInstance3D>()
            .Select(n=>(n.Multimesh?.Mesh as PrimitiveMesh)?.Material).OfType<ShaderMaterial>()
            .Where(m=>m.Shader.Code.Contains(code)).Distinct().ToArray();
    }
    static ShaderMaterial[] Upper(WorldArt world)=>world.FindChildren("Karakura_UpperArcadeWindows","MeshInstance3D",true,false)
        .OfType<MeshInstance3D>().Select(n=>n.MaterialOverride).OfType<ShaderMaterial>().ToArray();
    static string ValidateMaterials(WorldArt world,bool painted,float time)
    {
        var ground=Ground(world);
        // Exact source marker avoids selecting the paper/lantern material.
        var windows=Materials(world,"float warm=smoothstep(room");
        var walls=Materials(world,"float grad=(.81+.19*height)");
        var upper=Upper(world);
        Need(windows.Length==1&&walls.Length==1,"actual shared window/plaster materials");
        Need(upper.Length>0,"actual upgraded upper arcade shader");
        var phase=TownPlan.Sky(time);
        Need(ground.GetShaderParameter("town").AsBool()&&ground.GetShaderParameter("karakura_painted_town").AsBool()==painted&&
            ground.Shader.Code.Contains("if(channel<26. && road.y>8.")&&
            ground.Shader.Code.Contains("along>5.8 && along<8.9 && across<4.48")&&
            ground.Shader.Code.Contains("vec3(.60,.584,.54)")&&ground.Shader.Code.Contains("vec3(.81,.8,.74)")&&
            Near(ground.GetShaderParameter("wet").AsSingle(),phase.Rain)&&Near(ground.GetShaderParameter("dark").AsSingle(),phase.Lights),
            "actual original lane masks, river discard, material A/B and real wet/night clock");
        foreach(var m in windows.Concat(walls).Concat(upper))
            Need(m.GetShaderParameter("karakura_painted_town").AsBool()==painted,"actual per-world material scope");
        Need(windows[0].Shader.Code.Contains("vec3(.18,.34,.43),.34")&&
            windows[0].Shader.Code.Contains("vec3(.15,.44,.63),.53")&&
            Near(windows[0].GetShaderParameter("dark").AsSingle(),phase.Lights)&&
            walls[0].Shader.Code.Contains("length(fwidth(point))"),"actual generic surface sources and warm room clock");
        foreach(var m in upper)
            Need(m.Shader.ResourcePath=="res://shaders/karakura_upper_windows.gdshader"&&
                Near(m.GetShaderParameter("dark").AsSingle(),phase.Lights)&&m.Shader.Code.Contains("vec3(.18,.31,.37),.30"),
                "actual current upper-arcade windows and night clock");
        var env=world.GetChildren().OfType<WorldEnvironment>().Single().Environment!;
        var sun=world.GetChildren().OfType<DirectionalLight3D>().Single();
        var sky=(ShaderMaterial)env.Sky!.SkyMaterial!;
        var drops=world.GetNodeOrNull<CpuParticles3D>("Sun shower");
        Need(drops!=null&&Near(sky.GetShaderParameter("rain").AsSingle(),phase.Rain)&&
            Near(sky.GetShaderParameter("night").AsSingle(),phase.Night)&&
            Near(sun.LightEnergy,(1.64f-phase.Dusk*.45f)*(1-.76f*phase.Night)*(1-.65f*phase.Rain))&&
            Near(env.FogDensity,.0042f+phase.Rain*.006f+phase.Night*.0014f)&&
            Near(env.AmbientLightEnergy,.48f-.13f*phase.Night)&&env.SsaoEnabled&&env.FogMode==Env.FogModeEnum.Exponential,
            "actual unchanged time light, fog, ambient and rain equipment");
        // These are 3D parameters; no claim of GPU pixels.
        return Hash(w=>
        {
            w.Write(env.FogDensity);w.Write(env.AmbientLightEnergy);w.Write(env.FogLightColor.ToHtml());
            w.Write(env.AmbientLightColor.ToHtml());w.Write(env.GlowIntensity);w.Write((int)env.TonemapMode);
            w.Write(env.SsaoRadius);w.Write(env.SsaoIntensity);w.Write(sun.LightColor.ToHtml());w.Write(sun.LightEnergy);
            Vec(w,sun.RotationDegrees);w.Write(sun.ShadowEnabled);w.Write(sun.ShadowBias);w.Write(sun.ShadowBlur);
            w.Write(sun.DirectionalShadowMaxDistance);w.Write(drops!.Amount);w.Write(drops.Emitting);
            foreach(var key in new[]{"evening","night","rain","morning"})
            {using var v=sky.GetShaderParameter(key);w.Write(v.AsSingle());}
            w.Write(ground.GetShaderParameter("wet").AsSingle());w.Write(ground.GetShaderParameter("dark").AsSingle());
            w.Write(windows[0].GetShaderParameter("dark").AsSingle());w.Write(upper.Length);
        });
    }
    static string ActorReadability(Actor actor)
    {
        var m=actor.Rig.BodyMaterial;
        Need(m.Shader.ResourcePath=="res://shaders/portrait.gdshader"&&m.GetShaderParameter("reaper_ink").AsBool(),
            "original actor portrait route/ink");
        return Hash(w=>
        {
            foreach(var part in actor.Root.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>())
            {
                if(part.MaterialOverride is not ShaderMaterial mat||mat.Shader?.ResourcePath!="res://shaders/portrait.gdshader")continue;
                w.Write(mat.Shader.ResourcePath);w.Write((int)part.CastShadow);
                foreach(string key in new[]{"pigment","surface_kind","panel","piping","reaper_ink","academy_blue","hero_paint_kind"})
                {using var v=mat.GetShaderParameter(key);w.Write(v.ToString());}
            }
        });
    }
    async Task<Vector3[]> Walk(Actor actor)
    {
        var capsule=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        capsule.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(capsule);await Frames();var poses=new List<Vector3>();
        try
        {
            capsule.Position=new(0,.11f,8);capsule.ResetPhysicsInterpolation();
            for(int i=0;i<16;i++)
            {
                using var hit=capsule.MoveAndCollide(Vector3.Forward);
                Need(hit==null&&capsule.Position.DistanceTo(new Vector3(0,.11f,7-i))<.008f,"actual pedestrian central crossing");
                actor.Pos=capsule.Position;actor.LocalMotion=Vector3.Forward;actor.Pose(i/60f,1f/60f,true);
                poses.Add(capsule.Position);
            }
            capsule.Position=new(-4,.11f,0);capsule.ResetPhysicsInterpolation();
            for(int i=0;i<8;i++)
            {
                using var hit=capsule.MoveAndCollide(Vector3.Right);
                Need(hit==null&&capsule.Position.DistanceTo(new Vector3(-3+i,.11f,0))<.008f,"actual lateral crossing");
                poses.Add(capsule.Position);
            }
            return poses.ToArray();
        }
        finally{capsule.QueueFree();await Frames();}
    }
    async Task<SceneEvidence> Sample(bool painted)
    {
        WorldArt.PaintedTownRequested=painted;
        var world=new WorldArt();AddChild(world);
        try
        {
            bool installed=false;PaintedTownQaArm(world,ref installed);
            Need(installed,"disposable existing Flush submit overlay must be armed");
            world.Build(0);await Frames(6);
            var g=Geometry(world);
            var actor=new Actor(world,1,"Painted Town QA",look:Look.Dusk with{Outfit=Look.Academy,Fabric=2,Accent=7,Mark=0});
            try
            {
                string art=ActorReadability(actor);
                var timeHashes=new List<string>();
                foreach(float t in new[]{0f,168f,240f,720f,750f})
                {
                    world.TickTown(t,new(0,0,8),false);
                    timeHashes.Add(ValidateMaterials(world,painted,t));
                }
                Vector3[] walk=await Walk(actor);
                art+=ActorReadability(actor);
                return new(g.Geometry,g.Submissions,g.Colliders,g.Meshes,g.Batches,g.Instances,g.Authored,g.DirectBuffers,
                    art,timeHashes.ToArray(),walk);
            }
            finally{actor.Root.QueueFree();}
        }
        finally{world.QueueFree();await Frames(6);}
    }
    public override async void _Ready()
    {
        bool prior=WorldArt.PaintedTownRequested;
        try
        {
            Need(prior==OS.GetCmdlineUserArgs().Contains("karakura-painted-town"),"actual launch flag");
            SceneEvidence a=await Sample(false),b=await Sample(true);
            Need(a.Geometry==b.Geometry&&a.Submissions==b.Submissions&&a.Colliders==b.Colliders&&a.Meshes==b.Meshes&&
                a.Batches==b.Batches&&a.Instances==b.Instances&&a.Authored==b.Authored&&a.DirectBuffers==b.DirectBuffers,
                "actual source-submit and native geometry/shadow/collision parity");
            Need(a.Actor==b.Actor&&a.Times.SequenceEqual(b.Times)&&a.Travel.SequenceEqual(b.Travel)&&a.Travel.Length==24,
                "actual same actor, weather/time, and native street crossing");
            // Actual Karakura duel must not use optional street palette.
            WorldArt.PaintedTownRequested=true;var duel=new WorldArt();AddChild(duel);
            try
            {
                duel.Build(0,true);await Frames();
                Need(!Ground(duel).GetShaderParameter("karakura_painted_town").AsBool()&&
                    !Ground(duel).GetShaderParameter("town").AsBool(),"actual duel legacy");
            }
            finally{duel.QueueFree();await Frames(4);}
            GD.Print($"KARAKURA PAINTED TOWN PASS meshes={a.Meshes} batches={a.Batches} instances={a.Instances} colliders={a.Colliders} "+
                $"authored={a.Authored} direct_tree_buffers={a.DirectBuffers} GEOMETRY_SHA256={a.Geometry} SUBMIT_SHA256={a.Submissions}; "+
                "5 actual clock/weather samples, 24 physical crossing steps, actual player ink unchanged, no duel scope; GPU picture and pacing pending");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
        finally{WorldArt.PaintedTownRequested=prior;}
    }
}
