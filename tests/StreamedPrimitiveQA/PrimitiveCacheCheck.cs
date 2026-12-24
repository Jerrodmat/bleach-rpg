using Godot;
using System.Security.Cryptography;
using System.IO;
using System.Text.Json;
namespace Adventure;

public partial class WorldArt
{
    internal readonly Dictionary<ulong,(string Value,int Count)> PrimitiveObservedForQa=[];
    internal bool PrimitiveScopeEnabledForQa=>districtPrimitiveCache;
    internal bool PrimitiveCacheExitedForQa;
    internal int PrimitiveCacheCountForQa=>districtPrimitives.Count;
    partial void DistrictStaticExitForQa()
    {
        PrimitiveCacheExitedForQa=districtPrimitives.Count==0&&!streamedPrimitiveScope&&!districtPrimitiveCache;
    }
    partial void SpatialBoxSubmittedForQa(MultiMeshInstance3D node,List<(Transform3D Pose,Color Tint)> rows,bool coreBoxes)
    {
        if(!node.GetParent().Name.ToString().StartsWith("Block_"))return;
        using var stream=new MemoryStream();
        using var w=new BinaryWriter(stream);
        foreach(var (pose,tint) in rows)
        {
            foreach(var v in new[]{pose.Basis.X,pose.Basis.Y,pose.Basis.Z,pose.Origin}){w.Write(v.X);w.Write(v.Y);w.Write(v.Z);}
            w.Write(tint.R);w.Write(tint.G);w.Write(tint.B);w.Write(tint.A);
        }
        w.Flush();
        PrimitiveObservedForQa.Add(node.GetInstanceId(),(Convert.ToHexString(SHA256.HashData(stream.ToArray())),rows.Count));
    }
}
public partial class PrimitiveCacheCheck:Node3D
{
    static readonly Vector3 Start=new(0,0,8),Far=new(640,0,640);
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("WORLD56 primitive cache: "+why);}
    async Task Frames(int n=5){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    static StaticBody3D[] Blocks(WorldArt w)=>w.GetChildren().OfType<StaticBody3D>().Where(x=>x.Name.ToString().StartsWith("Block_")).OrderBy(x=>x.Name.ToString(),StringComparer.Ordinal).ToArray();
    static HashSet<string> Ring(Vector3 p,int size)
    {
        var center=WorldLayout.CellAt(p.X,p.Z);var keys=new HashSet<string>();
        for(int x=-size;x<=size;x++)for(int z=-size;z<=size;z++)
        {var cell=new DistrictCell(center.X+x,center.Z+z);if(cell.Streamable)keys.Add($"Block_{cell.X}_{cell.Z}");}
        return keys;
    }
    void Fill(WorldArt w,Vector3 p)
    {
        var target=Ring(p,2);
        for(int i=0;i<20;i++){w.Stream(p,Vector3.Zero);if(target.IsSubsetOf(Blocks(w).Select(b=>b.Name.ToString())))break;}
        Need(target.IsSubsetOf(Blocks(w).Select(b=>b.Name.ToString()))&&Blocks(w).Length<=49,"full native ring, retention cap");
    }
    async Task Retire(WorldArt w)
    {
        foreach(var p in w.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}
        foreach(var p in w.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>()){p.Stop();p.Stream=null;}
        ulong start=Time.GetTicksMsec();do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}while(Time.GetTicksMsec()-start<250);
        w.QueueFree();await Frames(6);Need(!GodotObject.IsInstanceValid(w)&&w.PrimitiveCacheExitedForQa,"world/cache ownership retired");
    }
    static string Hash(byte[] b)=>Convert.ToHexString(SHA256.HashData(b));
    static string V(Variant v)=>v.VariantType==Variant.Type.Object
        ?v.AsGodotObject() is Resource r?$"{r.GetClass()}:{r.ResourcePath}":"object"
        :Hash(GD.VarToBytes(v));
    static string MaterialKey(Material? mat)
    {
        if(mat is StandardMaterial3D s)return $"standard:{s.VertexColorUseAsAlbedo}:{s.Roughness:R}:{s.ShadingMode}:{s.EmissionEnabled}:{s.Emission}:{s.EmissionEnergyMultiplier:R}";
        if(mat is ShaderMaterial sh && sh.Shader!=null)
        {
            var entries=sh.Shader.GetShaderUniformList().Select(d=>d.AsGodotDictionary()["name"].AsString()).OrderBy(x=>x,StringComparer.Ordinal).Select(n=>$"{n}={V(sh.GetShaderParameter(n))}");
            return "shader:"+Hash(System.Text.Encoding.UTF8.GetBytes(sh.Shader.Code))+":"+string.Join(";",entries);
        }
        return mat?.GetClass().ToString()??"null";
    }
    sealed record Row(string Owner,int Ordinal,string Shape,string Data,string Mat,string NodeState,int Count,string Source,ulong MeshId,ulong MeshRid,ulong MultiId);
    sealed record Snapshot(string Phase,string[] Blocks,Row[] Rows,string[] Collision,int Meshes,int MeshRids,int Instances,int CacheCount);
    Snapshot Snap(WorldArt w,string phase)
    {
        var rows=new List<Row>();var collision=new List<string>();
        foreach(var block in Blocks(w))
        {
            string owner=block.Name.ToString();
            Rid body=block.GetRid();Need(body.IsValid,"valid static body");
            for(int j=0;j<PhysicsServer3D.BodyGetShapeCount(body);j++)
            {
                Rid sr=PhysicsServer3D.BodyGetShape(body,j);
                var shape=PhysicsServer3D.ShapeGetData(sr);
                var pose=PhysicsServer3D.BodyGetShapeTransform(body,j);
                var shapeOwner=block.ShapeOwnerGetOwner(block.ShapeFindOwner(j)) as CollisionShape3D;
                Need(shapeOwner!=null,"exact physical index maps actual node");
                collision.Add($"{owner}:{j}:{PhysicsServer3D.ShapeGetType(sr)}:{V(shape)}:{pose}:{shapeOwner.Disabled}:{block.CollisionLayer}:{block.CollisionMask}");
            }
            foreach(var node in block.GetChildren().OfType<MultiMeshInstance3D>())
            {
                if(!w.PrimitiveObservedForQa.TryGetValue(node.GetInstanceId(),out var original))continue;
                var mm=node.Multimesh;Need(mm!=null&&mm.Mesh is PrimitiveMesh,"actual primitive attached");
                var mesh=(PrimitiveMesh)mm!.Mesh!;Need(mesh.GetRid().IsValid&&mm.GetRid().IsValid&&mm.InstanceCount==original.Count&&mm.UseColors,"actual submitted count/colors and RID");
                string data=Hash(GD.VarToBytes(mesh.GetMeshArrays()));
                string state=$"{node.Transform}:{node.CustomAabb}:{node.ExtraCullMargin:R}:{node.CastShadow}:{node.VisibilityRangeBegin:R}:{node.VisibilityRangeEnd:R}:{node.VisibilityRangeBeginMargin:R}:{node.VisibilityRangeEndMargin:R}:{node.VisibilityRangeFadeMode}:{node.Visible}:{mm.VisibleInstanceCount}:{mm.TransformFormat}:{mm.UseColors}";
                rows.Add(new(owner,node.GetIndex(),mesh.GetClass().ToString(),data,MaterialKey(mesh.Material),state,original.Count,original.Value,mesh.GetInstanceId(),mesh.GetRid().Id,mm.GetInstanceId()));
            }
        }
        Need(rows.Count>0&&collision.Count>0,"real native payload observed");
        Need(rows.Select(r=>r.MultiId).Distinct().Count()==rows.Count,"each batch still independent MultiMesh");
        int ids=rows.Select(r=>r.MeshId).Distinct().Count(),rids=rows.Select(r=>r.MeshRid).Distinct().Count();
        Need(ids==rids,"mesh native handles and instances agree");
        var snap=new Snapshot(phase,Blocks(w).Select(b=>b.Name.ToString()).ToArray(),rows.ToArray(),collision.ToArray(),ids,rids,rows.Sum(r=>r.Count),w.PrimitiveCacheCountForQa);
        GD.Print($"WORLD56 native phase={phase} enabled={w.PrimitiveScopeEnabledForQa} blocks={snap.Blocks.Length} primitiveBatches={rows.Count} sourceInstances={snap.Instances} distinctMeshes/RIDs={ids}/{rids} actualPhysicsShapes={collision.Count} scopedCache={snap.CacheCount}");
        return snap;
    }
    static string RowValue(Row r)=>$"{r.Owner}:{r.Ordinal}:{r.Shape}:{r.Data}:{r.Mat}:{r.NodeState}:{r.Count}:{r.Source}";
    static void Same(Snapshot a,Snapshot b)
    {
        Need(a.Blocks.SequenceEqual(b.Blocks)&&a.Rows.Select(RowValue).SequenceEqual(b.Rows.Select(RowValue))&&a.Instances==b.Instances,"exact source rows, authored mesh arrays, material, and node visibility/AABB/shadow state "+a.Phase);
        Need(a.Collision.SequenceEqual(b.Collision),"all physics-server shape types, data, poses, owner indices and masks same "+a.Phase);
    }
    readonly record struct RaySample(bool Found,Vector3 At,Vector3 Normal,string Owner);
    RaySample Ray(Vector3 from,Vector3 to)
    {
        using var q=PhysicsRayQueryParameters3D.Create(from,to,1);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count==0?default:new(true,hit["position"].AsVector3(),hit["normal"].AsVector3(),(hit["collider"].AsGodotObject() as Node)?.Name.ToString()??"");
    }
    RaySample[] Rays()
    {
        var o=new List<RaySample>(); foreach(int n in new[]{-160,-128,-64,-20,0,20,64,128,160}){o.Add(Ray(new(n,20,0),new(n,-2,0)));o.Add(Ray(new(0,20,n),new(0,-2,n)));}
        foreach(var (a,b) in new (Vector3,Vector3)[]{(new(0,1.1f,8),new(0,1.1f,-60)),(new(-10,1.1f,0),new(10,1.1f,0)),(new(-128,1.1f,116),new(-128,1.1f,140)),(new(-140,1.1f,128),new(-116,1.1f,128)),(new(-24,30,20),new(-24,-2,20)),(new(36,30,-36),new(36,-2,-36))})o.Add(Ray(a,b));
        return o.ToArray();
    }
    readonly record struct RouteSample(bool Blocked,Vector3 End,Vector3 Normal);
    async Task<RouteSample[]> Routes()
    {
        var cap=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        cap.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(cap);await Frames();var o=new List<RouteSample>();
        foreach(var (from,d) in new (Vector3,Vector3)[]{(new(0,.12f,8),Vector3.Forward*52),(new(-10,.12f,0),Vector3.Right*20),(new(0,.12f,-8),Vector3.Back*52),(new(-128,.12f,110),Vector3.Back*36),(new(-146,.12f,128),Vector3.Right*36),(new(0,8,0),Vector3.Down*12)})
        {cap.GlobalPosition=from;cap.ResetPhysicsInterpolation();using var c=cap.MoveAndCollide(d);o.Add(new(c!=null,cap.GlobalPosition,c?.GetNormal()??Vector3.Zero));}
        cap.QueueFree();await Frames();return o.ToArray();
    }
    static bool SameRay(RaySample a,RaySample b)=>a.Found==b.Found&&(!a.Found||(a.Owner==b.Owner&&a.At.DistanceTo(b.At)<.003f&&a.Normal.DistanceTo(b.Normal)<.003f));
    static bool SameRoute(RouteSample a,RouteSample b)=>a.Blocked==b.Blocked&&a.End.DistanceTo(b.End)<.003f&&a.Normal.DistanceTo(b.Normal)<.003f;
    async Task<(Snapshot[],RaySample[],RouteSample[])> Run(int realm,bool enabled)
    {
        WorldArt.DistrictPrimitiveCacheRequested=enabled;
        // Test incremental improvement over previously-shipped optional box caches.
        WorldArt.DistrictStaticShapeCacheRequested=true;
        WorldArt.DistrictBoxCacheRequested=true;
        var w=new WorldArt();AddChild(w);w.Build(realm);Need(w.PrimitiveScopeEnabledForQa==enabled,"captured flag");
        Fill(w,Start);await Frames(6);var initial=Snap(w,"initial");
        var rays=Rays();var routes=await Routes();
        Need(rays.Count(r=>r.Found)>=12&&routes.Any(r=>!r.Blocked)&&routes.Last().Blocked,"actual rays and navigable capsule route witnesses");
        var retired=w.GetNode<StaticBody3D>("Block_-1_1");Fill(w,Far);await Frames(8);
        Need(!GodotObject.IsInstanceValid(retired),"actual previous block deleted");
        var far=Snap(w,"far");
        Fill(w,Start);await Frames(8);var revisit=Snap(w,"revisit");
        Need(rays.Zip(Rays()).All(p=>SameRay(p.First,p.Second))&&routes.Zip(await Routes()).All(p=>SameRoute(p.First,p.Second)),"same navigation on revisit");
        await Retire(w);
        // A fresh world never receives Mesh IDs from the preceding world.
        var fresh=new WorldArt();AddChild(fresh);fresh.Build(realm);await Frames(6);
        var independent=Snap(fresh,"independent-near");
        var prior=initial.Rows.Concat(far.Rows).Concat(revisit.Rows).Select(r=>r.MeshId).ToHashSet();
        Need(independent.Rows.All(r=>!prior.Contains(r.MeshId)),"fresh native world resource identities independent");
        await Retire(fresh);
        return ([initial,far,revisit,independent],rays,routes);
    }
    public override async void _Ready()
    {
        if(DisplayServer.GetName()!="headless"||!ProjectSettings.GlobalizePath("user://").Contains("world56-primitive-test")){GD.PrintErr("isolate user profile");GetTree().Quit(1);return;}
        try{
            int realm=OS.GetCmdlineUserArgs().Contains("--hueco")?2:OS.GetCmdlineUserArgs().Contains("--society")?1:0;
            var (old,rays,routes)=await Run(realm,false);var (now,rays2,routes2)=await Run(realm,true);
            for(int i=0;i<old.Length;i++)
            {
                Same(old[i],now[i]);Need(now[i].Meshes<=old[i].Meshes&&now[i].CacheCount<=40,"bounded cache no resource increase");
            }
            Need(old.Zip(now).Any(p=>p.Second.Meshes<p.First.Meshes),"measured native resource-handle reduction");
            Need(rays.Zip(rays2).All(p=>SameRay(p.First,p.Second))&&routes.Zip(routes2).All(p=>SameRoute(p.First,p.Second)),"all 24 native ray and six navigable capsule outcomes same");
            var summary=old.Zip(now).Select(p=>new{phase=p.First.Phase,blocks=p.First.Blocks.Length,batches=p.First.Rows.Length,instances=p.First.Instances,physics=p.First.Collision.Length,baseline=p.First.Meshes,candidate=p.Second.Meshes,cache=p.Second.CacheCount}).ToArray();
            File.WriteAllText(ProjectSettings.GlobalizePath($"user://world56-realm{realm}.json"),JsonSerializer.Serialize(new{realm,summary,rayParity=24,capsuleParity=6,exactGeometry=true,exactPhysics=true,worldOwnership=true},new JsonSerializerOptions{WriteIndented=true}));
            GD.Print($"WORLD56 PASS realm={realm} exact source instance transforms/tints, primitive geometry and material, all physical shapes and 24 rays/6 capsule routes, independent worlds; resource counts only (GPU unverified)");
            GetTree().Quit();
        }catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}
