using Godot;
namespace Adventure;

// Disposable observer of real setter submission arrays. The renderer's Dummy
// backend does not guarantee meaningful per-instance getter values.
public partial class WorldArt
{
    internal sealed record SpatialBoxSubmission(MultiMeshInstance3D Node,
        (Transform3D Pose,Color Tint)[] Rows,bool Core);
    internal bool CaptureSpatialBoxesForQa,CaptureAllSpatialBoxesForQa;
    internal readonly List<SpatialBoxSubmission> SpatialBoxesForQa=[];
    partial void SpatialBoxSubmittedForQa(MultiMeshInstance3D node,
        List<(Transform3D Pose,Color Tint)> source,bool coreBoxes)
    {
        if(CaptureAllSpatialBoxesForQa||(CaptureSpatialBoxesForQa&&(node.GetParent().Name.ToString() is "Architecture" or "Block_-1_1")))
            SpatialBoxesForQa.Add(new(node,source.ToArray(),coreBoxes));
    }
}
public partial class SpatialCoreBoxesCheck:Node3D
{
    static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException("Spatial core boxes: "+why);}
    async Task Frames(int n=5){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    async Task Retire(WorldArt w)
    {
        foreach(var p in w.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}
        foreach(var p in w.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>()){p.Stop();p.Stream=null;}
        ulong began=Time.GetTicksMsec();int n=0;
        do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);n++;}
        while(n<4||Time.GetTicksMsec()-began<250);
        w.QueueFree();await Frames(6);Need(!GodotObject.IsInstanceValid(w),"world retired");
    }
    static StaticBody3D Core(WorldArt w)=>w.GetNode<StaticBody3D>("Architecture");
    static StaticBody3D Neighbor(WorldArt w)=>w.GetNode<StaticBody3D>("Block_-1_1");
    static string Shape(Shape3D? s)=>s switch
    {
        BoxShape3D b=>"box:"+b.Size,CylinderShape3D c=>"cylinder:"+c.Radius+":"+c.Height,
        SphereShape3D c=>"sphere:"+c.Radius,ConcavePolygonShape3D c=>"faces:"+string.Join(";",c.GetFaces()),
        ConvexPolygonShape3D c=>"points:"+string.Join(";",c.Points),_=>s?.GetClass().ToString()??"null"
    };
    static (Transform3D,string,bool)[] Shapes(StaticBody3D b)=>b.GetChildren().OfType<CollisionShape3D>()
        .Select(n=>(n.Transform,Shape(n.Shape),n.Disabled)).ToArray();
    readonly record struct Hit(bool Found,Vector3 At,Vector3 Normal);
    Hit Ray(Vector3 from,Vector3 to)
    {
        using var q=PhysicsRayQueryParameters3D.Create(from,to,1);
        using var r=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return r.Count==0?default:new(true,r["position"].AsVector3(),r["normal"].AsVector3());
    }
    Hit[] Rays()=>new[]{
        Ray(new(0,1.1f,8),new(0,1.1f,-60)),
        Ray(new(-10,1.1f,0),new(10,1.1f,0)),
        Ray(new(-9.7f,1.1f,-10),new(-9.7f,1.1f,-60)),
        Ray(new(9.7f,1.1f,-10),new(9.7f,1.1f,-60)),
        Ray(new(-128,1.1f,116),new(-128,1.1f,140)),
        Ray(new(-140,1.1f,128),new(-116,1.1f,128)),
        Ray(new(0,2,0),new(0,-2,0)),
        Ray(new(-24,20,20),new(-24,-2,20)),
        Ray(new(36,24,-36),new(36,-2,-36))
    };
    async Task<Vector3[]> Routes()
    {
        var cap=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        cap.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(cap);await Frames();var ends=new List<Vector3>();
        foreach(var (from,delta) in new (Vector3,Vector3)[]{
            (new(0,.12f,8),Vector3.Forward*52),
            (new(-10,.12f,0),Vector3.Right*20),
            (new(0,.12f,-8),Vector3.Back*52)})
        {
            cap.GlobalPosition=from;cap.ResetPhysicsInterpolation();using var h=cap.MoveAndCollide(delta);
            Need(h==null&&cap.GlobalPosition.DistanceTo(from+delta)<.008f,"actual clear crossing capsule route "+from);
            ends.Add(cap.GlobalPosition);
        }
        cap.QueueFree();await Frames();return ends.ToArray();
    }
    static int Quadrant(Vector3 p)=>(p.X>=0?1:0)+(p.Z>=0?2:0);
    static Vector3[] Corners(Aabb a)=>Enumerable.Range(0,8).Select(i=>a.Position+a.Size*
        new Vector3((i&1)==0?0:1,(i&2)==0?0:1,(i&4)==0?0:1)).ToArray();
    sealed record Batch((Transform3D Pose,Color Tint)[] Rows,Aabb Bounds,Aabb Custom,
        bool Core,string Owner,string Mesh, Aabb MeshBounds,string Material,bool Colored,
        GeometryInstance3D.ShadowCastingSetting Shadow,float Begin,float End,float BeginMargin,float EndMargin,
        int Fade,uint Layers,int Visible,float Extra);
    static string MaterialKey(PrimitiveMesh p)=>p.Material switch{
        ShaderMaterial s=>"shader:"+s.Shader.Code,
        StandardMaterial3D s=>$"standard:{s.ShadingMode}/{s.Transparency}/{s.VertexColorUseAsAlbedo}/{s.Roughness}/{s.EmissionEnabled}/{s.Emission}/{s.EmissionEnergyMultiplier}",
        _=>p.Material?.GetClass().ToString()??"none"
    };
    static Batch[] Batches(WorldArt w)
    {
        var result=new List<Batch>();
        foreach(var v in w.SpatialBoxesForQa)
        {
            var n=v.Node;var mm=n.Multimesh;var shape=(PrimitiveMesh)mm.Mesh;
            Need(GodotObject.IsInstanceValid(n)&&mm.InstanceCount==v.Rows.Length&&mm.UseColors&&
                (mm.VisibleInstanceCount==-1||mm.VisibleInstanceCount==v.Rows.Length)&&mm.TransformFormat==MultiMesh.TransformFormatEnum.Transform3D,
                "actual native submitted renderer inventory");
            var points=v.Rows.SelectMany(r=>Corners(shape.GetAabb()).Select(p=>r.Pose*p)).ToArray();
            Need(points.Length>0&&points.All(p=>p.IsFinite()),"finite exact submitted transformed mesh corners");
            var lo=points.Aggregate((a,b)=>a.Min(b));var hi=points.Aggregate((a,b)=>a.Max(b));
            var bounds=new Aabb(lo,hi-lo);
            if(v.Core&&n.CustomAabb.Size.LengthSquared()>0)
                Need(points.All(p=>n.CustomAabb.HasPoint(p))&&n.CustomAabb.IsEqualApprox(bounds.Grow(.02f)),
                    "actual native spatial cull bounds include all transformed box corners, including seam crossing");
            result.Add(new(v.Rows,bounds,n.CustomAabb,v.Core,n.GetParent().Name.ToString(),shape.GetClass().ToString(),
                shape.GetAabb(),MaterialKey(shape),mm.UseColors,n.CastShadow,n.VisibilityRangeBegin,n.VisibilityRangeEnd,
                n.VisibilityRangeBeginMargin,n.VisibilityRangeEndMargin,(int)n.VisibilityRangeFadeMode,n.Layers,mm.VisibleInstanceCount,n.ExtraCullMargin));
        }
        return result.ToArray();
    }
    static bool SameProperties(Batch a,Batch b)=>a.Owner==b.Owner&&a.Mesh==b.Mesh&&a.MeshBounds==b.MeshBounds&&
        a.Material==b.Material&&a.Colored==b.Colored&&a.Shadow==b.Shadow&&a.Begin==b.Begin&&a.End==b.End&&
        a.BeginMargin==b.BeginMargin&&a.EndMargin==b.EndMargin&&a.Fade==b.Fade&&a.Layers==b.Layers&&a.Extra==b.Extra;
    static bool Same(Batch a,Batch b)=>SameProperties(a,b)&&a.Rows.SequenceEqual(b.Rows)&&a.Custom==b.Custom&&a.Visible==b.Visible;
    static bool SameOther(Batch[] old,Batch[] current)
    {
        var a=old.Where(b=>!b.Core).ToArray();var c=current.Where(b=>!b.Core).ToArray();
        return a.Length==c.Length&&a.Zip(c).All(p=>Same(p.First,p.Second));
    }
    // Only a conservative frustum proxy using actual native camera planes and
    // submitted affine bounds. It is neither rendered draw/triangles nor FPS.
    static bool FrustumMaySee(Camera3D camera,Aabb b)
    {
        var corners=Corners(b);
        var inside=camera.GlobalPosition-camera.GlobalBasis.Z*8;
        foreach(var plane in camera.GetFrustum())
        {
            float sign=plane.DistanceTo(inside)>=0?1:-1;
            if(corners.All(p=>sign*plane.DistanceTo(p)<-.002f))return false;
        }
        return true;
    }
    void Proxy(Batch old,Batch[] current)
    {
        var camera=new Camera3D{Fov=62,Near=.05f,Far=600};AddChild(camera);camera.Current=true;
        int saw=0,reduced=0,totalOld=0,totalNew=0;
        foreach(int sign in new[]{-1,1})
        foreach(float along in new[]{18f,35f,52f})
        foreach(int turn in new[]{-1,1})
        foreach(bool xRoad in new[]{false,true})
        {
            var from=xRoad?new Vector3(sign*along,5,0):new Vector3(0,5,sign*along);
            var direction=xRoad?new Vector3(0,-.12f,turn):new Vector3(turn,-.12f,0);
            camera.GlobalPosition=from;camera.LookAt(from+direction,Vector3.Up);camera.ResetPhysicsInterpolation();
            int prior=FrustumMaySee(camera,old.Bounds.Grow(.02f))?old.Rows.Length:0;
            int now=current.Where(b=>FrustumMaySee(camera,b.Custom)).Sum(b=>b.Rows.Length);
            Need(now<=prior,"partition cannot increase geometry proxy with same padded parent bound");
            if(prior>0){saw++;if(now<prior&&now>0)reduced++;}
            totalOld+=prior;totalNew+=now;
        }
        Need(saw>=8&&reduced>=1&&totalNew<totalOld,
            $"actual road-camera conservative proxy: cameras={saw}, reduced={reduced}, submitted-instance potential {totalOld}->{totalNew}");
        GD.Print($"SPATIAL BOXES PROXY only: {saw}/24 camera samples saw central bounds; {reduced} partial reductions; potential instances {totalOld}->{totalNew}; no real GPU draws/FPS");
        camera.QueueFree();
    }
    public override async void _Ready()
    {
        bool start=WorldArt.CoreSpatialBoxesRequested;
        try
        {
            Need(start==OS.GetCmdlineUserArgs().Contains("--karakura-core-spatial-boxes"),"default off, explicit argument only");
            WorldArt.CoreSpatialBoxesRequested=false;
            var old=new WorldArt{CaptureSpatialBoxesForQa=true};AddChild(old);old.Build(0);old.Stream(new(-128,0,128),Vector3.Zero);await Frames(6);
            var before=Batches(old);var baseCore=before.Single(b=>b.Core);
            Need(baseCore.Owner=="Architecture"&&baseCore.Mesh=="BoxMesh"&&baseCore.Begin==0&&baseCore.End==0&&baseCore.Material.Contains("karakura_painted_town")&&
                baseCore.Rows.Length>100&&baseCore.Rows.Select(r=>Quadrant(r.Pose.Origin)).Distinct().Count()==4,
                "literal unsplit original central opaque wall batch");
            Need(before.Count(b=>b.End==136&&b.EndMargin==10&&b.Shadow==GeometryInstance3D.ShadowCastingSetting.Off)>=2,
                "actual original central and adjacent unchanged trim batches");
            var shapes=Shapes(Core(old));var otherShapes=Shapes(Neighbor(old));var rays=Rays();var routes=await Routes();
            Need(shapes.Length>100&&otherShapes.Length>80&&!rays[0].Found&&!rays[1].Found&&rays[6].Found&&rays[7].Found&&rays[8].Found,
                "actual original road, roof and floor coverage");
            await Retire(old);
            WorldArt.CoreSpatialBoxesRequested=true;
            var next=new WorldArt{CaptureSpatialBoxesForQa=true};AddChild(next);next.Build(0);next.Stream(new(-128,0,128),Vector3.Zero);await Frames(6);
            var after=Batches(next);var groups=after.Where(b=>b.Core).ToArray();
            var nodes=next.SpatialBoxesForQa.Where(v=>v.Core).Select(v=>v.Node).ToArray();
            Need(groups.Length==4&&nodes.All(n=>n.Multimesh.Mesh==nodes[0].Multimesh.Mesh)&&
                nodes.Select(n=>n.Name.ToString()).SequenceEqual(Enumerable.Range(0,4).Select(i=>$"KarakuraCoreOpaque{i}")),
                "exact four deterministic quadrant objects sharing one actual mesh/material resource");
            for(int i=0;i<4;i++)
                Need(SameProperties(baseCore,groups[i])&&
                    baseCore.Rows.Where(r=>Quadrant(r.Pose.Origin)==i).SequenceEqual(groups[i].Rows),
                    $"exact original affine transform and tint order within quadrant {i}");
            Need(groups.Sum(g=>g.Rows.Length)==baseCore.Rows.Length&&SameOther(before,after),
                "actual central & neighbor remainder, including original trim range/fade/shadow, unchanged");
            Need(shapes.SequenceEqual(Shapes(Core(next)))&&otherShapes.SequenceEqual(Shapes(Neighbor(next)))&&
                rays.Zip(Rays()).All(p=>p.First.Found==p.Second.Found&&(!p.First.Found||
                    p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f))&&
                routes.Zip(await Routes()).All(p=>p.First.DistanceTo(p.Second)<.003f),
                "actual native collider arrays, nine rays and three open capsule paths unchanged");
            Proxy(baseCore,groups);
            var neighbor=Neighbor(next);
            next.Stream(new(640,0,640),Vector3.Zero);await Frames(6);
            Need(!GodotObject.IsInstanceValid(neighbor)&&nodes.All(n=>GodotObject.IsInstanceValid(n)&&n.GetParent()==Core(next)),
                "actual neighbor retirement leaves central quadrant objects persistent");
            await Retire(next);Need(nodes.All(n=>!GodotObject.IsInstanceValid(n)),"quad objects retired with actual world");
            GD.Print($"PASS central opaque boxes {baseCore.Rows.Length} exact submissions, 1->4 groups [{string.Join(",",groups.Select(g=>g.Rows.Length))}], one shared resource, original trim/neighbor/colliders/rays/routes unchanged. Default OFF; GPU evidence still required.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{WorldArt.CoreSpatialBoxesRequested=start;}
    }
}
