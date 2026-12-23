using Godot;
using System.Diagnostics;
namespace Adventure;

// Runs with the disposable PIPE04 actual setter observer, never in a shipping
// assembly. Native mesh/resource identity proof; times are local headless
// CPU call durations only (no GPU or rendered framerate inference).
public partial class DistrictBoxCacheCheck:Node3D
{
    static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException("District box cache: "+why);}
    async Task Frames(int n=5){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    async Task Retire(WorldArt w)
    {
        foreach(var p in w.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}
        foreach(var p in w.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>()){p.Stop();p.Stream=null;}
        ulong began=Time.GetTicksMsec();int count=0;
        do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);count++;}
        while(count<4||Time.GetTicksMsec()-began<250);
        w.QueueFree();await Frames(6);Need(!GodotObject.IsInstanceValid(w),"actual world retired");
    }
    static StaticBody3D[] Bodies(WorldArt w)=>w.GetChildren().OfType<StaticBody3D>().ToArray();
    static int Blocks(WorldArt w)=>Bodies(w).Count(b=>b.Name.ToString().StartsWith("Block_"));
    static Vector3 First=new(0,0,8);
    void Ring(WorldArt w)
    {
        for(int i=0;i<16;i++)w.Stream(First,Vector3.Zero);
        Need(Blocks(w)==24,"literal 8-near + 16-prefetched ordinary district set");
    }
    static bool Wall(WorldArt.SpatialBoxSubmission s)=>s.Node.Multimesh.Mesh is BoxMesh box&&box.Material is ShaderMaterial m&&
        m.Shader.Code.Contains("karakura_painted_town")&&m.Shader.Code.Contains("float fleck=");
    static string Shape(Shape3D? s)=>s switch{
        BoxShape3D b=>"box:"+b.Size,CylinderShape3D c=>"cylinder:"+c.Radius+":"+c.Height,
        SphereShape3D c=>"sphere:"+c.Radius,ConcavePolygonShape3D c=>"faces:"+string.Join(";",c.GetFaces()),
        ConvexPolygonShape3D c=>"points:"+string.Join(";",c.Points),_=>s?.GetClass().ToString()??"null"
    };
    static (string,Transform3D,string,bool)[] Shapes(WorldArt world)=>Bodies(world)
        .SelectMany(b=>b.GetChildren().OfType<CollisionShape3D>().Select(s=>(b.Name.ToString(),s.Transform,Shape(s.Shape),s.Disabled))).ToArray();
    static string Key(Material? mat)=>mat switch
    {
        ShaderMaterial m=>"shader:"+m.Shader.Code,
        StandardMaterial3D m=>$"standard:{m.ShadingMode}/{m.Transparency}/{m.VertexColorUseAsAlbedo}/{m.Roughness}/{m.EmissionEnabled}/{m.Emission}/{m.EmissionEnergyMultiplier}",
        _=>mat?.GetClass().ToString()??"none"
    };
    sealed record Batch(string Owner,bool Wall,bool Core,Transform3D Local,
        (Transform3D Pose,Color Tint)[] Rows,string Mesh,Aabb Bounds,Aabb Custom,string Material,
        ulong MeshId,ulong MaterialId,int Count,int Visible,bool Colors,GeometryInstance3D.ShadowCastingSetting Shadow,
        float Begin,float End,float BeginMargin,float EndMargin,int Fade,uint Layers,float Margin);
    static Batch One(WorldArt.SpatialBoxSubmission v)
    {
        var n=v.Node;var mm=n.Multimesh;var mesh=(PrimitiveMesh)mm.Mesh;
        Need(mm.InstanceCount==v.Rows.Length&&mm.UseColors&&mm.TransformFormat==MultiMesh.TransformFormatEnum.Transform3D&&
            v.Rows.Length>0&&mesh.GetInstanceId()!=0&&mesh.Material!=null,"native attached actual submission");
        return new(n.GetParent().Name.ToString(),Wall(v),v.Core,n.Transform,v.Rows,mesh.GetClass().ToString(),
            mesh.GetAabb(),n.CustomAabb,Key(mesh.Material),mesh.GetInstanceId(),mesh.Material!.GetInstanceId(),
            mm.InstanceCount,mm.VisibleInstanceCount,mm.UseColors,n.CastShadow,n.VisibilityRangeBegin,n.VisibilityRangeEnd,
            n.VisibilityRangeBeginMargin,n.VisibilityRangeEndMargin,(int)n.VisibilityRangeFadeMode,n.Layers,n.ExtraCullMargin);
    }
    static Batch[] Batches(WorldArt w)=>w.SpatialBoxesForQa.Where(v=>GodotObject.IsInstanceValid(v.Node)).Select(One).ToArray();
    static bool Same(Batch a,Batch b)=>a.Owner==b.Owner&&a.Wall==b.Wall&&a.Core==b.Core&&a.Local==b.Local&&
        a.Rows.SequenceEqual(b.Rows)&&a.Mesh==b.Mesh&&a.Bounds==b.Bounds&&a.Custom==b.Custom&&a.Material==b.Material&&
        a.Count==b.Count&&a.Visible==b.Visible&&a.Colors==b.Colors&&a.Shadow==b.Shadow&&a.Begin==b.Begin&&a.End==b.End&&
        a.BeginMargin==b.BeginMargin&&a.EndMargin==b.EndMargin&&a.Fade==b.Fade&&a.Layers==b.Layers&&a.Margin==b.Margin;
    sealed record Surface(Vector3 Size,int Width,int Height,int Depth,bool Flip,
        Vector3[] Vertices,Vector3[] Normals,float[] Tangents,Vector2[] Uv,Vector2[] Uv2,int[] Indices,Vector3[] Faces);
    static Surface SurfaceOf(BoxMesh b)
    {
        Need(b.GetSurfaceCount()==1&&b.Material is ShaderMaterial&&b.GetAabb().Size==Vector3.One,
            "actual identical opaque default unit box");
        using var a=b.SurfaceGetArrays(0);
        return new(b.Size,b.SubdivideWidth,b.SubdivideHeight,b.SubdivideDepth,b.FlipFaces,
            a[(int)Mesh.ArrayType.Vertex].AsVector3Array(),a[(int)Mesh.ArrayType.Normal].AsVector3Array(),
            a[(int)Mesh.ArrayType.Tangent].AsFloat32Array(),a[(int)Mesh.ArrayType.TexUV].AsVector2Array(),
            a[(int)Mesh.ArrayType.TexUV2].VariantType==Variant.Type.Nil?[]:a[(int)Mesh.ArrayType.TexUV2].AsVector2Array(),a[(int)Mesh.ArrayType.Index].AsInt32Array(),b.GetFaces());
    }
    static bool ExactSurface(Surface a,Surface b)=>a.Size==b.Size&&a.Width==b.Width&&a.Height==b.Height&&a.Depth==b.Depth&&a.Flip==b.Flip&&
        a.Vertices.SequenceEqual(b.Vertices)&&a.Normals.SequenceEqual(b.Normals)&&a.Tangents.SequenceEqual(b.Tangents)&&
        a.Uv.SequenceEqual(b.Uv)&&a.Uv2.SequenceEqual(b.Uv2)&&a.Indices.SequenceEqual(b.Indices)&&a.Faces.SequenceEqual(b.Faces);
    static BoxMesh[] WallMeshes(WorldArt w)=>w.SpatialBoxesForQa.Where(v=>GodotObject.IsInstanceValid(v.Node)&&Wall(v))
        .Select(v=>(BoxMesh)v.Node.Multimesh.Mesh).Distinct().ToArray();
    readonly record struct Hit(bool Found,Vector3 Point,Vector3 Normal);
    Hit Ray(Vector3 a,Vector3 b)
    {
        using var q=PhysicsRayQueryParameters3D.Create(a,b,1);
        using var r=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return r.Count==0?default:new(true,r["position"].AsVector3(),r["normal"].AsVector3());
    }
    Hit[] Rays()=>new[]{
        Ray(new(0,1.1f,8),new(0,1.1f,-60)),Ray(new(-10,1.1f,0),new(10,1.1f,0)),
        Ray(new(-128,1.1f,116),new(-128,1.1f,140)),Ray(new(-140,1.1f,128),new(-116,1.1f,128)),
        Ray(new(-24,20,20),new(-24,-2,20)),Ray(new(0,2,0),new(0,-2,0)),Ray(new(-170,20,-150),new(-170,-2,-150))};
    readonly record struct Measurement(double Milliseconds,long Bytes);
    static Measurement Measure(Action act)
    {
        long a=GC.GetAllocatedBytesForCurrentThread(),begin=Stopwatch.GetTimestamp();
        act();
        return new(Stopwatch.GetElapsedTime(begin).TotalMilliseconds,GC.GetAllocatedBytesForCurrentThread()-a);
    }
    static double P(IEnumerable<double> input,double percentile)
    {
        var a=input.OrderBy(x=>x).ToArray();return a[Math.Clamp((int)Math.Ceiling(a.Length*percentile)-1,0,a.Length-1)];
    }
    async Task<(Measurement Build,Measurement[] Single)> Timing(bool cache,int run)
    {
        WorldArt.DistrictBoxCacheRequested=cache;
        // Observer deliberately OFF for timings. Each world is fresh; the
        // engine/process may be warm, so no claim of GPU/shader-cache cold.
        var w=new WorldArt();AddChild(w);
        var cold=Measure(()=>w.Build(0));await Frames();
        Need(Blocks(w)==8&&cold.Milliseconds>0,"fresh real native world startup with literal near blocks");
        var steps=new List<Measurement>();
        for(int i=0;i<16;i++)
        {
            int before=Blocks(w);
            var sample=Measure(()=>w.Stream(First,Vector3.Zero));
            Need(Blocks(w)==before+1&&sample.Milliseconds>0&&sample.Bytes>=0,
                "timed actual outer ring call must build exactly one new block");
            steps.Add(sample);
            await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        Need(Blocks(w)==24,"timed complete actual resident set");
        // Warm ready no-build control demonstrates we aren't mistaking an
        // empty streaming tick for a construction sample.
        var idle=Measure(()=>w.Stream(First,Vector3.Zero));
        Need(Blocks(w)==24,"settled control no build");
        GD.Print($"DISTRICT CACHE CPU ONLY run={run} cache={cache} fresh-world={cold.Milliseconds:F3}ms/{cold.Bytes}B one-block n={steps.Count} first={steps[0].Milliseconds:F3}ms median={P(steps.Select(x=>x.Milliseconds),.5):F3} p95={P(steps.Select(x=>x.Milliseconds),.95):F3} managed median={P(steps.Select(x=>(double)x.Bytes),.5):F0}B settled={idle.Milliseconds:F4}ms/{idle.Bytes}B");
        await Retire(w);
        return(cold,steps.ToArray());
    }
    public override async void _Ready()
    {
        bool cacheStart=WorldArt.DistrictBoxCacheRequested,spatialStart=WorldArt.CoreSpatialBoxesRequested;
        try
        {
            Need(cacheStart==OS.GetCmdlineUserArgs().Contains("--karakura-district-box-cache"),"default off unless explicit flag");
            WorldArt.CoreSpatialBoxesRequested=false;WorldArt.DistrictBoxCacheRequested=false;
            var first=new WorldArt{CaptureAllSpatialBoxesForQa=true};AddChild(first);first.Build(0);Ring(first);await Frames(6);
            var a=Batches(first);var old=WallMeshes(first);var oldBoxes=a.Where(b=>b.Wall).ToArray();
            Need(old.Length==oldBoxes.Length&&old.Length>=30&&oldBoxes.Select(b=>b.Owner).Distinct().Count()>=20&&
                oldBoxes.Select(b=>b.MaterialId).Distinct().Count()==1&&oldBoxes.Count(b=>b.End==136)>=15,
                $"literal baseline repeated identical wall geometry resources (unique {old.Length}, actual batches {oldBoxes.Length})");
            var surface=SurfaceOf(old[0]);
            Need(surface.Vertices.Length>0&&surface.Normals.Length==surface.Vertices.Length&&surface.Faces.Length==36&&
                old.All(m=>ExactSurface(surface,SurfaceOf(m))),"all baseline duplicate wall native surface data identical");
            int baselineOther=a.Where(b=>!b.Wall).Select(b=>b.MeshId).Distinct().Count();
            var shapes=Shapes(first);var rays=Rays();
            Need(shapes.Length>100&&!rays[0].Found&&!rays[1].Found&&rays[4].Found&&rays[5].Found&&rays[6].Found,"literal original road/floor/roof rays");
            await Retire(first);

            WorldArt.DistrictBoxCacheRequested=true;
            var candidate=new WorldArt{CaptureAllSpatialBoxesForQa=true};AddChild(candidate);candidate.Build(0);Ring(candidate);await Frames(6);
            var b=Batches(candidate);var groups=WallMeshes(candidate);var newBoxes=b.Where(x=>x.Wall).ToArray();
            Need(groups.Length==1&&old.All(m=>m.GetInstanceId()!=groups[0].GetInstanceId())&&
                groups[0].Material!=old[0].Material&&ExactSurface(surface,SurfaceOf(groups[0])),
                "actual shared opaque mesh native resource; exact old surface, distinct world lifetime and material");
            Need(a.Length==b.Length&&a.Zip(b).All(x=>Same(x.First,x.Second))&&
                b.Where(x=>!x.Wall).Select(x=>x.MeshId).Distinct().Count()==baselineOther&&
                newBoxes.Select(x=>x.MaterialId).Distinct().Count()==1,
                "only resource identities change, exact all actual submissions/visibility/shadow/material/mesh envelope");
            Need(shapes.SequenceEqual(Shapes(candidate))&&rays.Zip(Rays()).All(p=>p.First.Found==p.Second.Found&&
                (!p.First.Found||p.First.Point.DistanceTo(p.Second.Point)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f)),
                "actual native world-wide colliders and seven road/roof/floor rays unchanged");
            var before=newBoxes.Where(x=>x.Owner=="Block_-1_1").ToArray();
            var block=candidate.GetNode<StaticBody3D>("Block_-1_1");var id=groups[0].GetInstanceId();
            candidate.Stream(new(640,0,640),Vector3.Zero);await Frames(6);
            Need(!GodotObject.IsInstanceValid(block),"actual streamed district retired");
            candidate.Stream(First,Vector3.Zero);Ring(candidate);await Frames(6);
            var rebuilt=Batches(candidate).Where(x=>x.Owner=="Block_-1_1"&&x.Wall).ToArray();
            Need(before.Length>0&&before.Length==rebuilt.Length&&before.Zip(rebuilt).All(p=>Same(p.First,p.Second)&&p.Second.MeshId==id)&&
                WallMeshes(candidate).Length==1,"actual rebuilt old district reuses exact same world-local resource and original payload");
            GD.Print($"DISTRICT CACHE NATIVE resources {old.Length}->1 for {newBoxes.Length} exact wall batches / {newBoxes.Sum(x=>x.Count)} instances; {old.Select(m=>m.GetRid()).Distinct().Count()}->{groups.Select(m=>m.GetRid()).Distinct().Count()} engine mesh RID identities (not GPU byte count).");
            await Retire(candidate);

            // Ensure combining both opt-ins and constructing a second world
            // still shares only one new world-local mesh; no cross-world pool.
            WorldArt.CoreSpatialBoxesRequested=true;
            var combined=new WorldArt{CaptureAllSpatialBoxesForQa=true};AddChild(combined);combined.Build(0);await Frames(6);
            var combinedMeshes=WallMeshes(combined);var cc=Batches(combined).Where(x=>x.Core).ToArray();
            Need(combinedMeshes.Length==1&&combinedMeshes[0].GetInstanceId()!=id&&
                combinedMeshes[0].Material!=groups[0].Material&&cc.Length==4&&cc.All(x=>x.MeshId==combinedMeshes[0].GetInstanceId())&&
                ExactSurface(surface,SurfaceOf(combinedMeshes[0])),"PIPE04 four quadrants independently retain exact geometry and share cached resource, never another world");
            await Retire(combined);
            WorldArt.CoreSpatialBoxesRequested=false;

            // Candidate disabled in non-town owner despite explicit opt-in.
            var duel=new WorldArt{CaptureAllSpatialBoxesForQa=true};AddChild(duel);duel.Build(0,true);await Frames(5);
            Need(WallMeshes(duel).Length==0,"duel has no town wall cache");
            await Retire(duel);

            var on=new List<Measurement>();var off=new List<Measurement>();var onBuild=new List<Measurement>();var offBuild=new List<Measurement>();
            foreach(var (enabled,run) in new[]{(false,1),(true,2),(false,3),(true,4)})
            {
                var sample=await Timing(enabled,run);
                (enabled?on:off).AddRange(sample.Single);(enabled?onBuild:offBuild).Add(sample.Build);
            }
            GD.Print($"DISTRICT CACHE CPU ONLY paired old/new fresh-world median {P(offBuild.Select(x=>x.Milliseconds),.5):F3}/{P(onBuild.Select(x=>x.Milliseconds),.5):F3}ms; actual one-block n={off.Count}/{on.Count}, median {P(off.Select(x=>x.Milliseconds),.5):F3}/{P(on.Select(x=>x.Milliseconds),.5):F3}ms, p95 {P(off.Select(x=>x.Milliseconds),.95):F3}/{P(on.Select(x=>x.Milliseconds),.95):F3}ms; managed median {P(off.Select(x=>(double)x.Bytes),.5):F0}/{P(on.Select(x=>(double)x.Bytes),.5):F0}B. Diagnostic only; no GPU/FPS claim.");
            GD.Print("PASS exact ordinary town geometry resource cache, world and streamed lifetime, no collision/material/visibility or other mesh changes. Optional off by default.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{WorldArt.DistrictBoxCacheRequested=cacheStart;WorldArt.CoreSpatialBoxesRequested=spatialStart;}
    }
}
