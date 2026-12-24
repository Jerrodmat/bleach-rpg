using Godot;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Security.Cryptography;

namespace Adventure;

public partial class WorldArt
{
    internal bool CaptureWorld01TreesForQa;
    internal readonly List<(string Owner,string Name,float[] Payload)> World01TreesForQa=[];
    partial void World01TreeSubmittedForQa(StaticBody3D owner,string name,float[] payload)
    {
        if(CaptureWorld01TreesForQa)World01TreesForQa.Add((owner.Name.ToString(),name,payload.ToArray()));
    }
    internal sealed record World01Snapshot(Node3D Fallback,MeshInstance3D Near,MeshInstance3D Medium,MeshInstance3D Far,
        MultiMeshInstance3D[] Batches,Vector3 Center,World01Tier Tier);
    internal World01Snapshot[] World01Snapshots()=>world01Mounts.Select(x=>
        new World01Snapshot(x.Fallback,x.Near,x.Medium,x.Far,x.Batches,x.Center,x.Tier)).ToArray();
    internal int World01CachedAssetCount=>world01Assets.Count;
    // Cache canary only: two temporary true native visual nodes may refer to
    // the same already loaded pair. No unapproved production lot created.
    internal bool World01CacheCanary()
    {
        foreach(var rule in World01AssetRules)
        {
            var a=ReadWorld01Pair(rule);var b=ReadWorld01Pair(rule);
            if(!ReferenceEquals(a,b)||a.Near!=b.Near||a.Medium!=b.Medium||a.Far!=b.Far)return false;
            foreach(var (m,n) in new[]{(a.Near,b.Near),(a.Medium,b.Medium),(a.Far,b.Far)})
            {
                var x=new MeshInstance3D{Mesh=m};var y=new MeshInstance3D{Mesh=n,Position=Vector3.Right*17};
                try { if(x.Mesh.GetRid()!=y.Mesh.GetRid()||x.GetActiveMaterial(0)!=y.GetActiveMaterial(0))return false; }
                finally{x.Free();y.Free();}
            }
        }
        return true;
    }
    internal (int Resources,int Slots,string[] Hashes) World01SharedTextureEvidence()
    {
        var resources=new Dictionary<ulong,Texture2D>();int slots=0;
        foreach(var pair in world01Assets.Values)
        foreach(var mesh in new[]{pair.Near,pair.Medium,pair.Far})
        for(int i=0;i<mesh.GetSurfaceCount();i++)
        {
            var mat=(StandardMaterial3D)mesh.SurfaceGetMaterial(i)!;
            foreach(var tex in new[]{mat.AlbedoTexture,mat.NormalTexture,mat.RoughnessTexture,mat.MetallicTexture})
            {
                if(tex==null)continue;
                resources.TryAdd(tex.GetInstanceId(),tex);slots++;
            }
        }
        var hashes=new List<string>();
        foreach(var tex in resources.Values)
        {
            using var im=tex.GetImage();
            if(im==null||im.IsEmpty()||im.GetWidth()!=2048||im.GetHeight()!=2048)throw new InvalidOperationException("WORLD01 atlas unavailable");
            if(im.IsCompressed())im.Decompress();
            im.Convert(Image.Format.Rgba8);
            hashes.Add(Convert.ToHexString(SHA256.HashData(im.GetData())).ToLowerInvariant());
        }
        return(resources.Count,slots,hashes.OrderBy(h=>h).ToArray());
    }
}

public partial class World01BlockCheck:Node3D
{
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("WORLD01: "+why);}
    async Task Frames(int n=5){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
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
    static string Material(PrimitiveMesh p)=>p.Material switch
    {
        ShaderMaterial s=>"shader:"+s.Shader.Code,
        StandardMaterial3D s=>$"standard:{s.ShadingMode}/{s.Transparency}/{s.VertexColorUseAsAlbedo}/{s.Roughness}/{s.EmissionEnabled}/{s.Emission}/{s.EmissionEnergyMultiplier}",
        _=>p.Material?.GetClass().ToString()??"none"
    };
    readonly record struct Row(string Owner,string Mesh,Aabb Bounds,string Material,Transform3D Pose,Color Tint,
        bool Core,int Shadow,float Begin,float End,float BeginMargin,float EndMargin,uint Layers);
    static Dictionary<Row,int> Rows(WorldArt w)
    {
        var dict=new Dictionary<Row,int>();
        foreach(var submission in w.SpatialBoxesForQa)
        {
            var n=submission.Node;var mm=n.Multimesh;var shape=(PrimitiveMesh)mm.Mesh;
            Need(mm.InstanceCount==submission.Rows.Length&&mm.UseColors,"actual submitted row count/color");
            string owner=n.GetParent().Name.ToString();
            if(owner.StartsWith("World01Far_")||owner=="BroadcastStreetfront_FarOriginal")owner="Architecture";
            foreach(var (pose,tint) in submission.Rows)
            {
                var key=new Row(owner,shape.GetClass().ToString(),shape.GetAabb(),Material(shape),pose,tint,
                    submission.Core,(int)n.CastShadow,n.VisibilityRangeBegin,n.VisibilityRangeEnd,
                    n.VisibilityRangeBeginMargin,n.VisibilityRangeEndMargin,n.Layers);
                dict.TryGetValue(key,out int count);dict[key]=count+1;
            }
        }
        return dict;
    }
    static bool Same(Dictionary<Row,int> a,Dictionary<Row,int> b)=>a.Count==b.Count&&a.All(r=>b.TryGetValue(r.Key,out int n)&&n==r.Value);
    static bool SameTrees((string Owner,string Name,float[] Payload)[] a,WorldArt w)=>
        a.Length==w.World01TreesForQa.Count&&a.Zip(w.World01TreesForQa).All(p=>p.First.Owner==p.Second.Owner&&
            p.First.Name==p.Second.Name&&p.First.Payload.SequenceEqual(p.Second.Payload));
    readonly record struct Hit(bool Found,Vector3 At,Vector3 Normal);
    Hit Ray(Vector3 from,Vector3 to)
    {
        using var q=PhysicsRayQueryParameters3D.Create(from,to,1);
        using var r=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return r.Count==0?default:new(true,r["position"].AsVector3(),r["normal"].AsVector3());
    }
    Hit[] Rays()=>[
        Ray(new(-53,1,-8),new(-53,1,-21)),Ray(new(-53,20,-21),new(-53,-1,-21)),
        Ray(new(-36,1,-48),new(-36,1,-35)),Ray(new(-36,20,-35),new(-36,-1,-35)),
        Ray(new(-51,8,-40),new(-51,-1,-40)),Ray(new(-57,8,-40),new(-57,-1,-40)),
        Ray(new(0,1.1f,8),new(0,1.1f,-60)),Ray(new(-10,1.1f,0),new(10,1.1f,0)),
        Ray(new(-48,2,0),new(-48,-2,0)),Ray(new(-36,2,0),new(-36,-2,0))];
    static bool Same(Hit[] a,Hit[] b)=>a.Length==b.Length&&a.Zip(b).All(p=>p.First.Found==p.Second.Found&&
        (!p.First.Found||p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f));
    async Task<Vector3[]> Routes()
    {
        var cap=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        cap.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(cap);await Frames();var ends=new List<Vector3>();
        foreach(var (from,delta) in new (Vector3,Vector3)[]{
            (new(0,.12f,8),Vector3.Forward*52),(new(-10,.12f,0),Vector3.Right*20),
            (new(-64,.12f,0),Vector3.Right*42)})
        {
            cap.GlobalPosition=from;cap.ResetPhysicsInterpolation();using var h=cap.MoveAndCollide(delta);
            Need(h==null&&cap.GlobalPosition.DistanceTo(from+delta)<.008f,"actual clear central/adjacent block street "+from);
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
    static void ValidateLotShapes((string,Transform3D,string,bool,uint,uint)[] shapes)
    {
        void BoxAt(Vector3 origin,Basis basis,Vector3 center,Vector3 size)
        {
            var pose=new Transform3D(basis,origin+basis*center);
            Need(shapes.Any(s=>s.Item1=="Architecture"&&s.Item2.IsEqualApprox(pose)&&s.Item3=="box:"+size&&!s.Item4),
                "literal original direct collider "+origin+" / "+center);
        }
        foreach(var (origin,turn) in new (Vector3,int)[]{(new(-53,0,-20),0),(new(-36,0,-36),2)})
        {
            var basis=new Basis(Vector3.Up,turn*Mathf.Pi*.5f);
            BoxAt(origin,basis,new(0,3,-1),new(10.8f,6,9.8f));
            BoxAt(origin,basis,new(-3.8f,.53f,6.29f),new(5,1.06f,.25f));
            BoxAt(origin,basis,new(3.8f,.53f,6.29f),new(5,1.06f,.25f));
            var roof=new Transform3D(basis,origin+basis*new Vector3(0,6,-1));
            Need(shapes.Any(s=>s.Item1=="Architecture"&&s.Item2.IsEqualApprox(roof)&&s.Item3.StartsWith("points:")),
                "literal original convex roof collider");
        }
        var garden=new Vector3(-53,0,-36);var q=new Basis(Vector3.Up,-Mathf.Pi/2);
        BoxAt(garden,q,new(-4,.55f,4),new(3.14f,.15f,.75f));
        float a=2.53f*1.06f,b=2.53f*.89f;
        BoxAt(garden,q,new(-4,a/2,-2),new(.45f*1.06f,a,.45f*1.06f));
        BoxAt(garden,q,new(4,b/2,2),new(.45f*.89f,b,.45f*.89f));
    }
    public override async void _Ready()
    {
        bool original=WorldArt.World01BlockRequested;
        bool originalBroadcast=WorldArt.BroadcastStreetfrontRequested;
        bool missing=OS.GetCmdlineUserArgs().Contains("--expect-world01-missing");
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/world01-block-test"));
        bool headless=DisplayServer.GetName()=="headless"&&Path.GetFullPath(ProjectSettings.GlobalizePath("user://"))
            .StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);
        bool gpu=QaCapture.Allowed(OS.GetCmdlineUserArgs(),DisplayServer.GetName(),RenderingServer.RenderLoopEnabled,
            ProjectSettings.GetSetting("application/config/use_custom_user_dir",false).AsBool(),
            ProjectSettings.GetSetting("application/config/custom_user_dir_name","").AsString(),OS.GetUserDataDir());
        if(!headless&&!gpu){GD.PrintErr("Use dedicated WORLD01 QA profile");GetTree().Quit(1);return;}
        try
        {
            Need(original==OS.GetCmdlineUserArgs().Contains("--karakura-world01-block"),"default OFF / explicit flag");
            var camera=new Camera3D{Fov=62,Far=600};AddChild(camera);camera.Current=true;
            // Artist matched CPU camera transforms, now in actual full native
            // town scene (local reference origin -36,0,-20). Additional
            // far and literal fallback views are explicit tier distances.
            var shotPositions=new (string,Vector3,Vector3)[]{
                ("street",new(-58,2.5f,0),new(-44,4,-22)),("studio-entry",new(-49,2,-4),new(-53,3,-20)),
                ("courtyard-entry",new(-36,2,-48),new(-36,3,-36)),("garden",new(-60,3,-49),new(-43,3,-35)),
                ("medium-overview",new(-59,22,21),new(-45,6,-29)),("authored-far",new(-46,53,40),new(-46,6,-28)),("original-distant",new(-46,70,85),new(-46,6,-28))};
            async Task Capture(WorldArt w,string name,Vector3 at,Vector3 target)
            {
                camera.GlobalPosition=at;camera.LookAt(target);camera.ResetPhysicsInterpolation();
                w.UpdateBroadcastStreetfront(camera.GlobalPosition);w.UpdateWorld01Block(camera.GlobalPosition);await Frames();
                if(!gpu)return;
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                var image=GetViewport().GetTexture().GetImage();
                Need(image!=null&&!image.IsEmpty()&&image.SavePng(ProjectSettings.GlobalizePath("user://"+name+".png"))==Error.Ok,
                    "actual controlled native GPU viewport "+name);
            }
            bool fullBlockGpu=gpu&&originalBroadcast&&OS.GetCmdlineUserArgs().Contains("--world01-gpu-full-block-ab");
            // Optional diagnostic combined four-lot A/B on the real GPU:
            // baseline all source, candidate both independent optional kits.
            // Headless and normal isolated three-lot tests do not change it.
            if(fullBlockGpu)WorldArt.BroadcastStreetfrontRequested=false;
            WorldArt.World01BlockRequested=false;
            var old=new WorldArt{CaptureAllSpatialBoxesForQa=true,CaptureWorld01TreesForQa=true};AddChild(old);old.Build(0);await Frames();
            Need(old.World01Snapshots().Length==0,"literal world baseline no new nodes");
            var rows=Rows(old);var shapes=Shapes(old);var rays=Rays();var routes=await Routes();
            var trees=old.World01TreesForQa.Select(x=>(x.Owner,x.Name,x.Payload.ToArray())).ToArray();
            ValidateLotShapes(shapes);
            Need(rays[0].Found&&rays[1].Found&&rays[3].Found&&rays[4].Found&&!rays[6].Found&&!rays[7].Found,
                "actual house/roof/garden and original road clear");
            if(gpu)foreach(var (name,at,target) in shotPositions)await Capture(old,"world01-A-"+name,at,target);
            await Retire(old);
            if(fullBlockGpu)WorldArt.BroadcastStreetfrontRequested=originalBroadcast;
            WorldArt.World01BlockRequested=true;
            var next=new WorldArt{CaptureAllSpatialBoxesForQa=true,CaptureWorld01TreesForQa=true};AddChild(next);next.Build(0);await Frames();
            Need(Same(rows,Rows(next))&&shapes.SequenceEqual(Shapes(next))&&SameTrees(trees,next)&&Same(rays,Rays())&&
                routes.Zip(await Routes()).All(p=>p.First.DistanceTo(p.Second)<.003f),
                "all exact native original primitive rows incl shrubs and neighbor, tree GPU setter payloads, physical collider arrays/rays/routes invariant");
            var mounts=next.World01Snapshots();
            if(missing)
            {
                Need(mounts.Length==0&&next.World01CachedAssetCount==0,"one missing tier fails whole block to exact original");
                GD.Print("WORLD01 MISSING PASS all three original lots and vegetation untouched");
                await Retire(next);GetTree().Quit();return;
            }
            Need(mounts.Length==3&&next.World01CachedAssetCount==3&&next.World01CacheCanary(),
                "three actual distinct approved sites, imported immutable pairs cached per key and reusable native resource canary");
            var tex=next.World01SharedTextureEvidence();
            string[] exactHashes=["9736ed2f6e545c9a5a5a6591d8243655afe85bbd45d7a82249b69259b3de6ee7",
                "dd16371bb5b8ffa6ee08765a3dffaa70b3b935af82a1fcc7562447dccd933d41",
                "91589e62154a12c1b6790bf49363b60539ec9104ed166a388a124d51b330ff47"];
            Need(tex.Resources==3&&tex.Slots==36&&tex.Hashes.SequenceEqual(exactHashes.OrderBy(h=>h)),
                "all nine native mesh tiers genuinely share exactly three original decoded pixel resources");
            ulong[][] Ids()=>next.World01Snapshots().Select(x=>x.Batches.Select(n=>n.GetInstanceId()).Append(x.Near.GetInstanceId()).Append(x.Medium.GetInstanceId()).Append(x.Far.GetInstanceId()).ToArray()).ToArray();
            ulong[][] MeshIds()=>next.World01Snapshots().Select(x=>x.Batches.Select(n=>n.Multimesh.GetInstanceId()).Append(x.Near.Mesh!.GetInstanceId()).Append(x.Medium.Mesh!.GetInstanceId()).Append(x.Far.Mesh!.GetInstanceId()).ToArray()).ToArray();
            var ids=Ids();var meshIds=MeshIds();
            Need(mounts.All(x=>x.Near.GetParent()==Core(next)&&x.Medium.GetParent()==Core(next)&&x.Far.GetParent()==Core(next)&&x.Fallback.GetParent()==Core(next)&&
                x.Near.GetChildCount()==0&&x.Medium.GetChildCount()==0&&x.Far.GetChildCount()==0&&x.Fallback.FindChildren("*","CollisionShape3D",true,false).Count==0),
                "all render-only nodes under original core owner");
            bool mixed=false;var before=mounts;int samples=0;
            foreach(var dir in new[]{Vector3.Left,Vector3.Right,Vector3.Back,Vector3.Forward,Vector3.Up})
            foreach(float d in new[]{115f,100f,93f,65f,55f,52f,31f,26f,33f,36f,62f,72f,104f,106f})
            {
                camera.GlobalPosition=mounts[0].Center+dir*d;camera.LookAt(mounts[0].Center,dir==Vector3.Up?Vector3.Forward:Vector3.Up);
                next.UpdateWorld01Block(camera.GlobalPosition);var current=next.World01Snapshots();
                for(int i=0;i<current.Length;i++)
                {
                    var n=current[i];var expected=WorldArt.World01TierAt(before[i].Tier,camera.GlobalPosition.DistanceTo(n.Center));
                    bool f=expected==WorldArt.World01Tier.Original,h=expected==WorldArt.World01Tier.Near;
                    Need(n.Tier==expected&&n.Fallback.Visible==f&&n.Near.Visible==h&&n.Medium.Visible==(expected==WorldArt.World01Tier.Medium)&&
                        n.Far.Visible==(expected==WorldArt.World01Tier.Far)&&n.Batches.All(b=>
                        f?(b.Multimesh.VisibleInstanceCount==-1||b.Multimesh.VisibleInstanceCount==b.Multimesh.InstanceCount):b.Multimesh.VisibleInstanceCount==0),
                        "independent per-lot native hysteresis and one active tier");
                }
                mixed|=current.Select(x=>x.Tier).Distinct().Count()>1;samples++;
                Need(ids.Zip(Ids()).All(p=>p.First.SequenceEqual(p.Second))&&meshIds.Zip(MeshIds()).All(p=>p.First.SequenceEqual(p.Second)),
                    "no native nodes or rendering resources recreated during transition");
                before=current;
            }
            Need(mixed,"actual placed camera demonstrably drives different simultaneous tiers across adjacent lots");
            if(gpu)foreach(var (name,at,target) in shotPositions)await Capture(next,"world01-B-"+name,at,target);
            Need(Same(rows,Rows(next))&&shapes.SequenceEqual(Shapes(next))&&SameTrees(trees,next)&&Same(rays,Rays()),
                "unchanged source/physics/vegetation after full movement and LOD transitions");
            await Retire(next);Need(mounts.All(x=>!GodotObject.IsInstanceValid(x.Far)&&!GodotObject.IsInstanceValid(x.Near)&&!GodotObject.IsInstanceValid(x.Medium)&&!GodotObject.IsInstanceValid(x.Fallback)),
                "native lot visual nodes retire with original world");
            GD.Print($"WORLD01 PASS 3 authored lots + exact vegetation, {rows.Values.Sum()} actual primitive rows, {shapes.Length} collider shapes, {samples} placed camera transitions; {tex.Resources} exact shared textures/{tex.Slots} slots, cache canary; GPU screenshots {gpu}; combined four-lot A/B {fullBlockGpu}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{WorldArt.World01BlockRequested=original;WorldArt.BroadcastStreetfrontRequested=originalBroadcast;}
    }
}
