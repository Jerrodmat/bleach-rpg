using Godot;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Adventure;

// Compile only in isolated QA with existing SpatialCoreBoxesCheck.cs, whose
// erased production partial hook records real native setter arrays.
public partial class BroadcastStreetfrontCheck:Node3D
{
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("Broadcast: "+why);}
    async Task Frames(int n=5){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    static readonly Vector3 Lot=new(-36,0,-20),Center=Lot+Vector3.Up*8;
    static StaticBody3D Core(WorldArt w)=>w.GetNode<StaticBody3D>("Architecture");
    static string Shape(Shape3D? s)=>s switch
    {
        BoxShape3D b=>"box:"+b.Size,CylinderShape3D c=>"cylinder:"+c.Radius+":"+c.Height,
        SphereShape3D c=>"sphere:"+c.Radius,ConcavePolygonShape3D c=>"faces:"+string.Join(";",c.GetFaces()),
        ConvexPolygonShape3D c=>"points:"+string.Join(";",c.Points),_=>s?.GetClass().ToString()??"null"
    };
    static (string,Transform3D,string,bool,uint,uint)[] Shapes(WorldArt w)=>w.GetChildren().OfType<StaticBody3D>()
        .SelectMany(b=>b.GetChildren().OfType<CollisionShape3D>().Select(n=>(b.Name.ToString(),n.Transform,
            Shape(n.Shape),n.Disabled,b.CollisionLayer,b.CollisionMask))).ToArray();
    static string MaterialKey(PrimitiveMesh p)=>p.Material switch
    {
        ShaderMaterial s=>"shader:"+s.Shader.Code,
        StandardMaterial3D s=>$"standard:{s.ShadingMode}/{s.Transparency}/{s.VertexColorUseAsAlbedo}/{s.Roughness}/{s.EmissionEnabled}/{s.Emission}/{s.EmissionEnergyMultiplier}",
        _=>p.Material?.GetClass().ToString()??"none"
    };
    // Include real original mesh/color/transform/owner/material/visibility
    // parameters, normalize only the intentionally isolated fallback owner.
    // Compare exact multisets so no silently omitted/duplicated neighbor,
    // tower, detail or apartment row is tolerated.
    readonly record struct Row(string Owner,string Mesh,Aabb MeshBounds,string Material,Transform3D Pose,Color Tint,
        bool Core,int Shadow,float Begin,float End,float BeginMargin,float EndMargin,uint Layers);
    static Dictionary<Row,int> Rows(WorldArt w)
    {
        var dict=new Dictionary<Row,int>();
        foreach(var submission in w.SpatialBoxesForQa)
        {
            var n=submission.Node;var mm=n.Multimesh;var shape=(PrimitiveMesh)mm.Mesh;
            Need(mm.InstanceCount==submission.Rows.Length&&mm.UseColors,"actual submitted row count/color");
            string owner=n.GetParent().Name.ToString();if(owner=="BroadcastStreetfront_FarOriginal")owner="Architecture";
            foreach(var (pose,tint) in submission.Rows)
            {
                var key=new Row(owner,shape.GetClass().ToString(),shape.GetAabb(),MaterialKey(shape),pose,tint,
                    submission.Core,(int)n.CastShadow,n.VisibilityRangeBegin,n.VisibilityRangeEnd,
                    n.VisibilityRangeBeginMargin,n.VisibilityRangeEndMargin,n.Layers);
                dict.TryGetValue(key,out int count);dict[key]=count+1;
            }
        }
        return dict;
    }
    static bool Same(Dictionary<Row,int> a,Dictionary<Row,int> b)=>a.Count==b.Count&&a.All(r=>b.TryGetValue(r.Key,out int n)&&n==r.Value);
    readonly record struct Hit(bool Found,Vector3 At,Vector3 Normal);
    Hit Ray(Vector3 from,Vector3 to)
    {
        using var q=PhysicsRayQueryParameters3D.Create(from,to,1);
        using var r=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return r.Count==0?default:new(true,r["position"].AsVector3(),r["normal"].AsVector3());
    }
    Hit[] Rays()=>[
        Ray(new(-36,1,-7),new(-36,1,-20)),Ray(new(-36,30,-20),new(-36,-1,-20)),
        Ray(new(-39,25,-23),new(-39,-1,-23)),Ray(new(-25,1,-20),new(-36,1,-20)),
        Ray(new(0,1.1f,8),new(0,1.1f,-60)),Ray(new(-10,1.1f,0),new(10,1.1f,0)),
        Ray(new(0,2,0),new(0,-2,0)),Ray(new(-36,2,0),new(-36,-2,0))];
    static bool Same(Hit[] a,Hit[] b)=>a.Length==b.Length&&a.Zip(b).All(p=>p.First.Found==p.Second.Found&&
        (!p.First.Found||p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f));
    async Task<Vector3[]> Routes()
    {
        var cap=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        cap.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(cap);await Frames();var ends=new List<Vector3>();
        foreach(var (from,delta) in new (Vector3,Vector3)[]{
            (new(0,.12f,8),Vector3.Forward*52),(new(-10,.12f,0),Vector3.Right*20),
            (new(-48,.12f,0),Vector3.Right*32)})
        {
            cap.GlobalPosition=from;cap.ResetPhysicsInterpolation();using var h=cap.MoveAndCollide(delta);
            Need(h==null&&cap.GlobalPosition.DistanceTo(from+delta)<.008f,"actual clear central/landmark street capsule route "+from);
            ends.Add(cap.GlobalPosition);
        }
        cap.QueueFree();await Frames();return ends.ToArray();
    }
    async Task Retire(WorldArt w)
    {
        foreach(var n in w.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>()){n.Stop();n.Stream=null;}
        foreach(var n in w.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>()){n.Stop();n.Stream=null;}
        ulong began=Time.GetTicksMsec();int nframes=0;
        do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);nframes++;}
        while(nframes<4||Time.GetTicksMsec()-began<250);
        w.QueueFree();await Frames(6);Need(!GodotObject.IsInstanceValid(w),"world owner retired");
    }
    static void ValidateMesh(MeshInstance3D node,int lod)
    {
        Need(node.Mesh is ArrayMesh&&node.Transform.IsEqualApprox(new Transform3D(Basis.Identity,Lot)),
            "exact imported identity lot placement");
        var mesh=(ArrayMesh)node.Mesh!;
        var exact=new Aabb(new(-6.725f,0,-6.285f),new(13.45f,18.8f,13.625f));
        Need(mesh.GetAabb().IsEqualApprox(exact)&&node.CustomAabb.IsEqualApprox(exact)&&
            mesh.GetSurfaceCount()==(lod==0?12:8),"exact native mesh bounds/surfaces");
        int count=0,alpha=0,textures=0;
        for(int s=0;s<mesh.GetSurfaceCount();s++)
        {
            count+=mesh.SurfaceGetArrayIndexLen(s);
            using var arrays=mesh.SurfaceGetArrays(s);
            Need(arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length==
                arrays[(int)Mesh.ArrayType.Normal].AsVector3Array().Length&&
                arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length==
                arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array().Length,"actual mesh normal/UV alignment");
            var mat=node.GetActiveMaterial(s) as StandardMaterial3D;
            Need(mat!=null,"actual imported standard material");
            if(mat!.Transparency!=BaseMaterial3D.TransparencyEnum.Disabled)
            {
                alpha++;Need(lod==0&&mat.Transparency==BaseMaterial3D.TransparencyEnum.AlphaDepthPrePass&&
                    Mathf.Abs(mat.AlbedoColor.A-.29f)<.001f,"actual imported LOD0 alpha depth prepass glass");
            }
            foreach(var tex in new[]{mat.AlbedoTexture,mat.NormalTexture,mat.RoughnessTexture,mat.MetallicTexture})
            {
                if(tex==null)continue;
                using var image=tex.GetImage();
                Need(image!=null&&!image.IsEmpty()&&image.GetWidth()>0&&image.GetHeight()>0,
                    "actual imported embedded image bytes");
                textures++;
            }
        }
        Need(count==(lod==0?101610:29280)&&alpha==(lod==0?1:0)&&textures==(lod==0?16:15),
            $"actual index/alpha/texture slots {count}/{alpha}/{textures}");
        GD.Print($"BROADCAST native LOD{lod}: {count/3} triangles, {mesh.GetSurfaceCount()} surfaces, {alpha} transparent, {textures} texture slots");
    }
    public override async void _Ready()
    {
        bool original=WorldArt.BroadcastStreetfrontRequested;
        bool missing=OS.GetCmdlineUserArgs().Contains("--expect-broadcast-missing");
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/broadcast-streetfront-test"));
        bool headless=DisplayServer.GetName()=="headless"&&
            Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);
        bool gpu=QaCapture.Allowed(OS.GetCmdlineUserArgs(),DisplayServer.GetName(),RenderingServer.RenderLoopEnabled,
            ProjectSettings.GetSetting("application/config/use_custom_user_dir",false).AsBool(),
            ProjectSettings.GetSetting("application/config/custom_user_dir_name","").AsString(),OS.GetUserDataDir());
        if(!headless&&!gpu){GD.PrintErr("Use separate Broadcast QA profile");GetTree().Quit(1);return;}
        try
        {
            Need(original==OS.GetCmdlineUserArgs().Contains("--karakura-broadcast-streetfront"),"default OFF and opt-in flag");
            var camera=new Camera3D{Fov=62,Far=600};AddChild(camera);camera.Current=true;
            async Task Capture(WorldArt w,string name,Vector3 at,Vector3 target)
            {
                camera.GlobalPosition=at;camera.LookAt(target);camera.ResetPhysicsInterpolation();
                w.UpdateBroadcastStreetfront(camera.GlobalPosition);await Frames();
                if(!gpu)return;
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                var image=GetViewport().GetTexture().GetImage();
                Need(image!=null&&!image.IsEmpty()&&image.SavePng(ProjectSettings.GlobalizePath("user://"+name+".png"))==Error.Ok,
                    "actual controlled GPU viewport readback "+name);
            }
            WorldArt.BroadcastStreetfrontRequested=false;
            var old=new WorldArt{CaptureAllSpatialBoxesForQa=true};AddChild(old);old.Build(0);await Frames();
            Need(Core(old).GetNodeOrNull<Node3D>("BroadcastStreetfront_FarOriginal")==null,"source default no isolated asset/fallback");
            var rows=Rows(old);var shapes=Shapes(old);var rays=Rays();var routes=await Routes();
            Need(shapes.Any(s=>s.Item1=="Architecture"&&s.Item2.Origin.IsEqualApprox(Lot+new Vector3(0,7.5f,0))&&s.Item3=="box:"+new Vector3(13,15,12))&&
                shapes.Any(s=>s.Item1=="Architecture"&&s.Item2.Origin.IsEqualApprox(Lot+new Vector3(-3,16.2f,-3))&&s.Item3=="box:"+new Vector3(4,2.4f,3)),
                "exact native main/penthouse colliders");
            Need(rays[0].Found&&Mathf.Abs(rays[0].At.Z+14)<.005f&&rays[1].Found&&Mathf.Abs(rays[1].At.Y-15)<.005f&&
                rays[2].Found&&Mathf.Abs(rays[2].At.Y-17.4f)<.005f&&!rays[4].Found&&!rays[5].Found,
                "actual facade/roof/penthouse hits and clear crossing");
            // Matched actual world cameras, not the artist's approximate context.
            var entry=Lot+new Vector3(3,1.8f,14);var entryLook=Lot+new Vector3(0,2.7f,6);
            var mediumAt=Center+new Vector3(0,-3,48);var farAt=Center+new Vector3(0,-3,70);
            if(gpu){await Capture(old,"broadcast-A-near",entry,entryLook);await Capture(old,"broadcast-A-medium",mediumAt,Center);await Capture(old,"broadcast-A-far",farAt,Center);}
            await Retire(old);
            WorldArt.BroadcastStreetfrontRequested=true;
            var next=new WorldArt{CaptureAllSpatialBoxesForQa=true};AddChild(next);next.Build(0);await Frames();
            Need(Same(rows,Rows(next))&&shapes.SequenceEqual(Shapes(next))&&Same(rays,Rays())&&
                routes.Zip(await Routes()).All(p=>p.First.DistanceTo(p.Second)<.003f),
                "exact all original primitive row multisets incl tower/neighbors + native collider arrays/rays/capsule routes");
            var root=Core(next);var far=root.GetNodeOrNull<Node3D>("BroadcastStreetfront_FarOriginal");
            var near=root.GetNodeOrNull<MeshInstance3D>("BroadcastStreetfront_Near");
            var medium=root.GetNodeOrNull<MeshInstance3D>("BroadcastStreetfront_Medium");
            if(missing)
            {
                Need(far==null&&near==null&&medium==null,"missing authored tier fails before any original row extraction");
                GD.Print("BROADCAST MISSING PASS literal source fallback exact rows, collider/ray/routes");
                await Retire(next);GetTree().Quit();return;
            }
            Need(far!=null&&near!=null&&medium!=null,"one opt-in cached visual pair and far group");
            ValidateMesh(near!,0);ValidateMesh(medium!,1);
            var batches=far!.GetChildren().OfType<MultiMeshInstance3D>().ToArray();
            Need(batches.Length>1&&far.FindChildren("*","CollisionShape3D",true,false).Count==0&&
                near!.GetChildCount()==0&&medium!.GetChildCount()==0&&
                batches.Any(n=>n.Name=="OriginalTrim"&&n.VisibilityRangeEnd==136&&n.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off),
                "unchanged fallback trim policy; isolated visuals with no collision or navigation");
            var ids=batches.Select(n=>n.GetInstanceId()).Append(near.GetInstanceId()).Append(medium.GetInstanceId()).ToArray();
            var resources=batches.Select(n=>n.Multimesh.GetInstanceId()).Append(near.Mesh!.GetInstanceId()).Append(medium.Mesh!.GetInstanceId()).ToArray();
            void Tier(WorldArt.BroadcastTier tier,float d)
            {
                camera.GlobalPosition=Center+Vector3.Back*d;camera.LookAt(Center);
                next.UpdateBroadcastStreetfront(camera.GlobalPosition);
                bool isFar=tier==WorldArt.BroadcastTier.Far,isNear=tier==WorldArt.BroadcastTier.Near;
                Need(far.Visible==isFar&&near.Visible==isNear&&medium.Visible==(!isFar&&!isNear)&&
                    batches.All(n=>isFar?(n.Multimesh.VisibleInstanceCount==-1||n.Multimesh.VisibleInstanceCount==n.Multimesh.InstanceCount):
                        n.Multimesh.VisibleInstanceCount==0),"one exact active tier and zero inactive far instance submission "+tier+"/"+d);
                Need(ids.SequenceEqual(batches.Select(n=>n.GetInstanceId()).Append(near.GetInstanceId()).Append(medium.GetInstanceId()))&&
                    resources.SequenceEqual(batches.Select(n=>n.Multimesh.GetInstanceId()).Append(near.Mesh!.GetInstanceId()).Append(medium.Mesh!.GetInstanceId())),
                    "no scene or resource recreation");
            }
            foreach(var (tier,d) in new (WorldArt.BroadcastTier,float)[]{
                (WorldArt.BroadcastTier.Far,70),(WorldArt.BroadcastTier.Far,58),(WorldArt.BroadcastTier.Medium,53),
                (WorldArt.BroadcastTier.Medium,29),(WorldArt.BroadcastTier.Near,27),(WorldArt.BroadcastTier.Near,33),
                (WorldArt.BroadcastTier.Medium,35),(WorldArt.BroadcastTier.Medium,60),(WorldArt.BroadcastTier.Far,63),
                (WorldArt.BroadcastTier.Near,12),(WorldArt.BroadcastTier.Far,72)})Tier(tier,d);
            if(gpu)
            {
                await Capture(next,"broadcast-B-near",entry,entryLook);
                Need(near.Visible,"near captured actual");
                await Capture(next,"broadcast-B-medium",mediumAt,Center);
                Need(medium.Visible,"medium captured actual");
                await Capture(next,"broadcast-B-far",farAt,Center);
                Need(far.Visible,"far captured actual");
            }
            Need(Same(rows,Rows(next))&&shapes.SequenceEqual(Shapes(next))&&Same(rays,Rays()),"all rows/physics invariant after tier transitions");
            await Retire(next);Need(!GodotObject.IsInstanceValid(near)&&!GodotObject.IsInstanceValid(medium)&&!GodotObject.IsInstanceValid(far),
                "actual core world owns both authored tiers and isolated original group");
            GD.Print($"BROADCAST PASS {rows.Values.Sum()} exact native primitive rows; {shapes.Length} collider shapes; original eight rays/three capsule paths; 11 exact camera hysteresis tiers; native textures/alpha; GPU screenshots {gpu}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{WorldArt.BroadcastStreetfrontRequested=original;}
    }
}
