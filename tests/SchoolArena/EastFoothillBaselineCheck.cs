using Godot;
using System.IO;
using System.Text.Json;
namespace Adventure;

public partial class WorldArt
{
    // Observational hooks only: no mutation of the source RNG, pose list,
    // scene, native setter parameters or geometry; compiled away shipping.
    internal (int X,int Z,int Roll,int Band)[] EastFoothillLotsQa{get;private set;}=[];
    internal (Transform3D Pose,Color Tint)[][] EastFoothillPrimitivesQa{get;private set;}=[];
    internal List<(Aabb LocalBounds,Transform3D Pose,Color Tint)> EastFoothillBedsQa{get;private set;}=[];
    internal Dictionary<Vector2I,(Transform3D Pose,Color Tint)[][]> EastFoothillNeighborPrimitivesQa{get;}=[];
    internal Dictionary<string,List<(Aabb LocalBounds,Transform3D Pose,Color Tint)>> EastFoothillNeighborBedsQa{get;}=[];
    static bool SurveyNeighbor(Vector2I key)=>key.X>=3&&key.X<=5&&Math.Abs(key.Y)<=1;
    partial void EastFoothillLotForQa(Vector2I key,int sx,int sz,int roll,int band)
    {
        if(SurveyNeighbor(key)&&sx==-1&&sz==-1)EastFoothillNeighborBedsQa[$"Block_{key.X}_{key.Y}"]=[];
        if(key!=new Vector2I(4,0))return;
        if(sx==-1&&sz==-1){EastFoothillLotsQa=[];EastFoothillBedsQa.Clear();}
        EastFoothillLotsQa=[..EastFoothillLotsQa,(sx,sz,roll,band)];
    }
    partial void EastFoothillBlockForQa(Vector2I key,List<(Transform3D Pose,Color Tint)>[] groups)
    {
        if(SurveyNeighbor(key))EastFoothillNeighborPrimitivesQa[key]=groups.Select(g=>g.ToArray()).ToArray();
        if(key==new Vector2I(4,0))EastFoothillPrimitivesQa=groups.Select(g=>g.ToArray()).ToArray();
    }
    partial void EastFoothillBedForQa(StaticBody3D owner,ArrayMesh mesh,List<(Transform3D Pose,Color Tint)> beds)
    {
        var bounds=mesh.GetAabb();
        if(EastFoothillNeighborBedsQa.TryGetValue(owner.Name.ToString(),out var neighbor))
            foreach(var (pose,tint) in beds)neighbor.Add((bounds,pose,tint));
        if(owner.Name.ToString()!="Block_4_0")return;
        foreach(var (pose,tint) in beds)EastFoothillBedsQa.Add((bounds,pose,tint));
    }
}

public partial class EastFoothillBaselineCheck:Node3D
{
    static readonly Vector3 Center=new(512,0,0);
    static readonly Aabb Target=new(new(448,-100,-64),new(128,200,128));
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("East foothill baseline: "+why);}
    async Task Frames(int n=5){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    async Task Retire(WorldArt w)
    {
        foreach(var p in w.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}
        foreach(var p in w.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>()){p.Stop();p.Stream=null;}
        ulong began=Time.GetTicksMsec();int n=0;
        do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);n++;}
        while(n<4||Time.GetTicksMsec()-began<250);
        w.QueueFree();await Frames(6);
    }
    static float[] V(Vector3 p)=>[p.X,p.Y,p.Z];
    static float[] C(Color c)=>[c.R,c.G,c.B,c.A];
    static object Pose(Transform3D t)=>new{origin=V(t.Origin),basis=new[]{V(t.Basis.X),V(t.Basis.Y),V(t.Basis.Z)}};
    static object Bounds(Aabb b)=>new{min=V(b.Position),max=V(b.End)};
    static Aabb Fit(IEnumerable<Vector3> vertices)
    {
        var vs=vertices.ToArray();Need(vs.Length>0,"actual geometry vertices");
        var p=vs[0];var a=p;var b=p;
        foreach(var v in vs){a=new(Mathf.Min(a.X,v.X),Mathf.Min(a.Y,v.Y),Mathf.Min(a.Z,v.Z));b=new(Mathf.Max(b.X,v.X),Mathf.Max(b.Y,v.Y),Mathf.Max(b.Z,v.Z));}
        return new(a,b-a);
    }
    static Aabb WorldBounds(Aabb local,Transform3D pose)
    {
        var p=local.Position;var e=local.End;
        return Fit(from x in new[]{p.X,e.X} from y in new[]{p.Y,e.Y} from z in new[]{p.Z,e.Z} select pose*new Vector3(x,y,z));
    }
    static bool HitsCell(Aabb b)=>b.End.X>=Target.Position.X&&b.Position.X<=Target.End.X&&b.End.Z>=Target.Position.Z&&b.Position.Z<=Target.End.Z;
    static Aabb ShapeBounds(Shape3D shape)=>shape switch
    {
        BoxShape3D b=>new(-b.Size*.5f,b.Size),
        CylinderShape3D c=>new(new(-c.Radius,-c.Height*.5f,-c.Radius),new(c.Radius*2,c.Height,c.Radius*2)),
        SphereShape3D s=>new(Vector3.One*-s.Radius,Vector3.One*s.Radius*2),
        CapsuleShape3D c=>new(new(-c.Radius,-c.Height*.5f,-c.Radius),new(c.Radius*2,c.Height,c.Radius*2)),
        ConvexPolygonShape3D p=>Fit(p.Points),
        ConcavePolygonShape3D m=>Fit(m.GetFaces()),
        _=>shape.GetDebugMesh().GetAabb()
    };
    static object ExactShape(Shape3D shape)=>shape switch
    {
        BoxShape3D b=>new{kind="box",size=V(b.Size)},
        CylinderShape3D c=>new{kind="cylinder",radius=c.Radius,height=c.Height},
        SphereShape3D s=>new{kind="sphere",radius=s.Radius},
        CapsuleShape3D c=>new{kind="capsule",radius=c.Radius,height=c.Height},
        ConvexPolygonShape3D c=>new{kind="convex",points=c.Points.Select(V).ToArray()},
        ConcavePolygonShape3D c=>new{kind="concave",points=c.GetFaces().Select(V).ToArray()},
        _=>new{kind=shape.GetClass().ToString(),bounds=Bounds(ShapeBounds(shape))}
    };
    static StaticBody3D Cell(WorldArt w)=>w.GetNode<StaticBody3D>("Block_4_0");
    static StaticBody3D Core(WorldArt w)=>w.GetNode<StaticBody3D>("Architecture");

    // Asset and instance bounds derived from exact native ArrayMesh vertex
    // arrays, not Dummy renderer MultiMesh getters. Each direct mesh records
    // all world-space low triangle bounds and vertices, including trunk
    // and low branches, for conservative height caps and intersection checks.
    static object DirectMesh(MeshInstance3D node)
    {
        var mesh=node.Mesh!;var pose=node.GlobalTransform;
        var low=new List<float[][]>();
        int count=0;
        for(int surface=0;surface<mesh.GetSurfaceCount();surface++)
        {
            using var a=mesh.SurfaceGetArrays(surface);
            var local=a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var iv=a[(int)Mesh.ArrayType.Index];
            var ids=iv.VariantType==Variant.Type.PackedInt32Array?iv.AsInt32Array():[];
            if(ids.Length==0)ids=Enumerable.Range(0,local.Length).ToArray();
            if(ids.Length%3!=0)continue;
            for(int j=0;j<ids.Length;j+=3)
            {
                var v=new[]{pose*local[ids[j]],pose*local[ids[j+1]],pose*local[ids[j+2]]};
                count++;
                var b=Fit(v);
                if(b.Position.Y<=12&&HitsCell(b))low.Add(v.Select(V).ToArray());
            }
        }
        return new{node=node.Name.ToString().StartsWith("@",StringComparison.Ordinal)?"mesh":node.Name.ToString(),
            pose=Pose(pose),aabb=Bounds(WorldBounds(mesh.GetAabb(),pose)),triangles=count,lowTriangles=low};
    }
    static (string Json,int Colliders,int PrimitiveCount,int BedCount,int DirectCount,bool Sparse) Export(WorldArt w)
    {
        var cell=Cell(w);
        var shapeList=new List<object>();int shapes=0;
        // Adjacent blocks may project a collider beyond their cell's nominal
        // bounds. Include every intersecting exact shape, conservatively.
        foreach(var block in w.GetChildren().OfType<StaticBody3D>().Where(b=>b.Name.ToString().StartsWith("Block_",StringComparison.Ordinal))
            .OrderBy(b=>b.Name.ToString()))
        {
            int index=0;
            foreach(var c in block.GetChildren().OfType<CollisionShape3D>())
            {
                if(c.Shape==null){index++;continue;}
                var pose=c.GlobalTransform;var ext=WorldBounds(ShapeBounds(c.Shape),pose);
                if(block==cell||HitsCell(ext))
                {
                    shapeList.Add(new{owner=block.Name.ToString(),index,disabled=c.Disabled,pose=Pose(pose),shape=ExactShape(c.Shape),aabb=Bounds(ext)});
                    if(block==cell)shapes++;
                }
                index++;
            }
        }
        var primitives=new List<object>();
        for(int kind=0;kind<w.EastFoothillPrimitivesQa.Length;kind++)
        {
            int i=0;
            foreach(var (pose,tint) in w.EastFoothillPrimitivesQa[kind])
            {
                // WorldArt.Flush supplies unit primitive mesh transforms,
                // all are safely contained by this exact bounding cube.
                var ext=WorldBounds(new Aabb(new(-.5f,-.5f,-.5f),Vector3.One),pose);
                primitives.Add(new{kind,index=i++,pose=Pose(pose),color=C(tint),aabb=Bounds(ext)});
            }
        }
        var beds=w.EastFoothillBedsQa.Select((p,i)=>new{index=i,pose=Pose(p.Pose),color=C(p.Tint),
            local=Bounds(p.LocalBounds),aabb=Bounds(WorldBounds(p.LocalBounds,p.Pose))}).ToArray();
        var direct=cell.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Mesh!=null).Select(DirectMesh).ToArray();
        // Check the actual source first-quadrant branch, not a reimplementation
        // of Random. If it isn't sparse, report that rather than forcing art.
        var lots=w.EastFoothillLotsQa;
        bool sparse=lots.Length==4&&lots[0].X==-1&&lots[0].Z==-1&&lots[0].Roll<lots[0].Band-2&&lots[0].Roll%2==1;
        bool raised=Core(w).GetNodeOrNull<CollisionShape3D>("EastFoothillHeightfield")!=null;
        object groundFloor=raised?(object)new{owner=Core(w).Name.ToString(),mode="four outside slabs plus one native heightfield",bounds=Bounds(new Aabb(new(-1028,-2,-1028),new(2056,2,2056)))}:
            new{owner=Core(w).Name.ToString(),position=V(new Vector3(0,-1,0)),size=V(new Vector3(2056,2,2056))};
        var payload=new{schema="bleach-rukongai-east-foothill-baseline-v1",
            realm=1,cell=new[]{4,0},center=V(Center),bounds=Bounds(Target),sparseFirstQuadrant=sparse,
            actualLots=lots.Select(l=>new{sx=l.X,sz=l.Z,roll=l.Roll,band=l.Band,sparseTrees=l.Roll<l.Band-2&&l.Roll%2==1}),
            primitiveSubmissions=primitives,bedSubmissions=beds,colliders=shapeList,directMeshes=direct,
            groundFloor,
            limitations="Exact native scene geometry and actual setter submissions, no GPU buffer readback or rendered frame; include transformed low triangles for visual footing/clearance mask. All geometry read-only."};
        return(JsonSerializer.Serialize(payload),shapes,primitives.Count,beds.Length,direct.Length,sparse);
    }
    readonly record struct Hit(bool Found,Vector3 At,Vector3 Normal,string Owner);
    Hit Ray(Vector3 a,Vector3 b)
    {
        using var q=PhysicsRayQueryParameters3D.Create(a,b,1);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
        if(hit.Count==0)return default;
        var body=hit["collider"].AsGodotObject() as StaticBody3D??throw new InvalidOperationException("actual static body owner");
        return new(true,hit["position"].AsVector3(),hit["normal"].AsVector3(),body.Name.ToString());
    }
    Hit[] Rays(WorldArt w)
    {
        var hits=new List<Hit>();
        var center=Center;
        // Test exact actual authored roads and root pads, including the
        // prospective cell boundary on both sides. All are currently y=0.
        void Floor(Vector3 p)
        {
            var hit=Ray(p+Vector3.Up*.14f,p-Vector3.Up*2);
            Need(hit.Found&&Mathf.Abs(hit.At.Y)<.04f&&hit.Owner=="Architecture","actual old flat-floor support "+p+" hit "+hit);
            hits.Add(hit);
        }
        for(int i=-66;i<=66;i+=2)
        {Floor(center+Vector3.Right*i);Floor(center+Vector3.Back*i);}
        foreach(float boundary in new[]{-64.025f,-64f,-63.975f,63.975f,64f,64.025f})
        foreach(float other in new[]{-10f,0,10f})
        {Floor(center+new Vector3(boundary,0,other));Floor(center+new Vector3(other,0,boundary));}
        var old=Core(w).GetChildren().OfType<CollisionShape3D>().Where(c=>c.Shape is BoxShape3D b&&b.Size==new Vector3(2056,2,2056)&&c.Position==new Vector3(0,-1,0)).ToArray();
        bool active=WorldArt.EastFoothillTerrainRequested;
        Need(active?old.Length==0:old.Length==1&&!old[0].Disabled,"exact one old permanent physical ground box only in off mode");
        return hits.ToArray();
    }

    static float[] SurveyFloor(WorldArt w)
    {
        var core=Core(w);
        var shape=core.GetNode<CollisionShape3D>("EastFoothillHeightfield");
        Need(!shape.Disabled&&shape.Position==Center&&shape.Transform.Basis==Basis.FromScale(new(2,1,2))&&
            shape.Shape is HeightMapShape3D,"exact single native raised floor shape/scale/owner");
        var data=(HeightMapShape3D)shape.Shape;
        var y=data.MapData;
        Need(data.MapWidth==65&&data.MapDepth==65&&y.Length==4225&&y.Count(h=>h>0)==309&&Mathf.Abs(y.Max()-6.996f)<.002f,"exact conservative 65x65 candidate millimetre samples");
        var slabs=new[]{("West",new Vector3(-290,-1,0),new Vector3(1476,2,2056)),
            ("East",new Vector3(802,-1,0),new Vector3(452,2,2056)),
            ("North",new Vector3(512,-1,-546),new Vector3(128,2,964)),
            ("South",new Vector3(512,-1,546),new Vector3(128,2,964))};
        foreach(var (name,at,size) in slabs)
        {
            var c=core.GetNode<CollisionShape3D>("EastFoothillFloor"+name);
            Need(!c.Disabled&&c.Transform.Basis==Basis.Identity&&c.Position==at&&c.Shape is BoxShape3D b&&b.Size==size,"exact nonoverlapping outside old floor slab "+name);
        }
        // Only these four outside slabs and one heightfield can be broad
        // ground in the core; no hidden duplicate old flat floor may remain.
        Need(core.GetChildren().OfType<CollisionShape3D>().Count(c=>c.Name.ToString().StartsWith("EastFoothill",StringComparison.Ordinal))==5,"exactly five named permanent floor pieces");
        var terrain=w.GetNode<MeshInstance3D>("EastFoothillTerrain");
        var visualSlabs=new[]{("West",new Vector3(-353,0,0),new Vector2(1602,2308)),("East",new Vector3(865,0,0),new Vector2(578,2308)),
            ("North",new Vector3(512,0,-609),new Vector2(128,1090)),("South",new Vector3(512,0,609),new Vector2(128,1090))};
        foreach(var (name,at,size) in visualSlabs)
        {
            var plane=w.GetNode<MeshInstance3D>("EastFoothillPlane"+name);
            Need(plane.Position==at&&plane.Mesh is PlaneMesh m&&m.Size==size,"exact nonoverlapping original visible plane slab "+name);
        }
        Need(terrain.Position==Center&&terrain.Mesh is ArrayMesh&&w.GetChildren().OfType<MeshInstance3D>().Count(m=>m.Mesh is PlaneMesh p&&p.Size==new Vector2(2308,2308))==0,"one real visible terrain, no original overlapping full plane");
        using var arrays=terrain.Mesh!.SurfaceGetArrays(0);
        var vertices=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();var normals=arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var indices=arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
        Need(vertices.Length==y.Length&&normals.Length==y.Length&&indices.Length==24576,"same exact indexed 8192 native visual triangles");
        for(int z=0;z<65;z++)for(int x=0;x<65;x++)
        {
            int i=z*65+x;Need(vertices[i]==new Vector3(x*2-64,y[i],z*2-64)&&normals[i].IsFinite(),"same exact per-vertex visual/native height sample");
            float wx=448+x*2,wz=-64+z*2;
            if(wx<=454||wx>=500||wz<=-58||wz>=-12)
                Need(y[i]==0,"exact old surrounding flat road/other quadrant/perimeter sample");
        }
        return y;
    }
    void SurveyNativeTerrain(WorldArt w,float[] y)
    {
        var core=Core(w);var shape=core.GetNode<CollisionShape3D>("EastFoothillHeightfield");
        var terrain=w.GetNode<MeshInstance3D>("EastFoothillTerrain");
        using var arrays=terrain.Mesh!.SurfaceGetArrays(0);
        var vertices=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();var ids=arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
        float maxError=0,maxGrade=0;int rays=0,clearances=0;
        var exclude=new Godot.Collections.Array<Rid>(w.GetChildren().OfType<StaticBody3D>().Where(b=>b!=core).Select(b=>b.GetRid()));
        void Probe(Vector3 at)
        {
            at+=Center;
            using var q=PhysicsRayQueryParameters3D.Create(at+Vector3.Up*.075f,at-Vector3.Up*.12f,1,exclude);
            using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
            Need(hit.Count>0&&hit["collider"].AsGodotObject()==core&&
                core.ShapeOwnerGetOwner(core.ShapeFindOwner(hit["shape"].AsInt32()))==shape&&
                Mathf.Abs(hit["position"].AsVector3().Y-at.Y)<.05f,"actual native heightfield owner versus visible sample "+at);
            maxError=Mathf.Max(maxError,Mathf.Abs(hit["position"].AsVector3().Y-at.Y));rays++;
        }
        // Probe all interior native sample vertices and both triangle centers.
        // The original road seam suite separately spans the exact perimeter.
        for(int z=1;z<64;z++)for(int x=1;x<64;x++)Probe(vertices[z*65+x]);
        for(int i=0;i<ids.Length;i+=3)
        {
            var a=vertices[ids[i]];var b=vertices[ids[i+1]];var c=vertices[ids[i+2]];
            float grade=Mathf.RadToDeg(Mathf.Acos(Mathf.Clamp(Mathf.Abs((b-a).Cross(c-a).Normalized().Y),0,1)));
            maxGrade=Mathf.Max(maxGrade,grade);Need(grade<45,"actual authored triangle floor angle under 45 degrees");Probe((a+b+c)/3f);
        }
        // Include every actual neighboring direct mesh, not just the target
        // export, and all native adjacent primitive/bed setter footprints.
        void Clearance(Aabb a,float pad,float slack,string kind)
        {
            int x0=Math.Max(0,(int)Math.Ceiling((a.Position.X-pad-448)/2)),x1=Math.Min(64,(int)Math.Floor((a.End.X+pad-448)/2));
            int z0=Math.Max(0,(int)Math.Ceiling((a.Position.Z-pad+64)/2)),z1=Math.Min(64,(int)Math.Floor((a.End.Z+pad+64)/2));
            float cap=Mathf.Max(0,a.Position.Y-slack);
            for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++)
                Need(y[z*65+x]<=cap+.0015f,"actual old "+kind+" clearance at "+new Vector2(448+x*2,-64+z*2)+" cap="+cap);
            clearances++;
        }
        foreach(var block in w.GetChildren().OfType<StaticBody3D>().Where(b=>b.Name.ToString().StartsWith("Block_",StringComparison.Ordinal)))
        {
            foreach(var c in block.GetChildren().OfType<CollisionShape3D>().Where(c=>c.Shape!=null))
                Clearance(WorldBounds(ShapeBounds(c.Shape!),c.GlobalTransform),3f,.25f,"collision");
            foreach(var m in block.GetChildren().OfType<MeshInstance3D>().Where(m=>m.Mesh!=null))
            {
                if(!HitsCell(WorldBounds(m.Mesh!.GetAabb(),m.GlobalTransform)))continue;
                for(int q=0;q<m.Mesh.GetSurfaceCount();q++)
                {
                    using var ar=m.Mesh.SurfaceGetArrays(q);var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    var index=ar[(int)Mesh.ArrayType.Index];var ix=index.VariantType==Variant.Type.PackedInt32Array?index.AsInt32Array():[];
                    if(ix.Length==0)ix=Enumerable.Range(0,v.Length).ToArray();
                    for(int i=0;i+2<ix.Length;i+=3)
                    {
                        var a=Fit(new[]{m.GlobalTransform*v[ix[i]],m.GlobalTransform*v[ix[i+1]],m.GlobalTransform*v[ix[i+2]]});
                        if(a.Position.Y<=12)Clearance(a,2.35f,.35f,"native low triangle");
                    }
                }
            }
        }
        Need(w.EastFoothillNeighborPrimitivesQa.Count>=9&&w.EastFoothillNeighborBedsQa.Count>=9,"actual nine neighboring source blocks observed");
        foreach(var entry in w.EastFoothillNeighborPrimitivesQa.Values)foreach(var kind in entry)foreach(var (pose,_) in kind)
            Clearance(WorldBounds(new Aabb(new(-.5f,-.5f,-.5f),Vector3.One),pose),2.5f,.3f,"primitive setter");
        foreach(var entry in w.EastFoothillNeighborBedsQa.Values)foreach(var (local,pose,_) in entry)
            Clearance(WorldBounds(local,pose),2.5f,.3f,"bed setter");
        GD.Print($"EAST FOOTHILL TERRAIN: {rays} actual sample/triangle rays max error {maxError:F6}m, actual steepest {maxGrade:F2}deg, {clearances} original native geometry clearance checks; exact 4 outside slabs + 1 heightfield, no overlapping full plane/floor.");
    }
    async Task<Vector3[]> Routes()
    {
        var cap=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,FloorSnapLength=.64f,FloorMaxAngle=Mathf.DegToRad(45f)};
        cap.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(cap);await Frames();var ends=new List<Vector3>();
        try
        {
            foreach(var dir in new[]{Vector3.Right,Vector3.Back})
            {
                cap.Position=Center-dir*68+Vector3.Up*.18f;cap.ResetPhysicsInterpolation();
                for(int k=0;k<6;k++){await Frames(1);cap.Velocity=Vector3.Down*4;cap.MoveAndSlide();}
                Need(cap.IsOnFloor(),"old native road at cell approach");
                for(int k=0;k<360&&(cap.Position-Center).Dot(dir)<68;k++)
                {
                    await Frames(1);cap.Velocity=dir*30+Vector3.Down*4;cap.MoveAndSlide();
                    Need(cap.IsOnFloor(),"actual old 30m/s road traversal over both cell boundaries");
                }
                Need((cap.Position-Center).Dot(dir)>=67.9f&&Mathf.Abs(cap.Position.Y)<.04f,"actual old road end across proposed cell");
                ends.Add(cap.Position);
            }
            return ends.ToArray();
        }
        finally{cap.QueueFree();await Frames();}
    }
    public override async void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/east-foothill-baseline-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated East foothill baseline profile.");GetTree().Quit(1);return;}
        try
        {
            Need(OS.GetCmdlineUserArgs().Contains("east-foothill-baseline"),"explicit opt-in read-only baseline capture");
            var w=new WorldArt();AddChild(w);w.Build(1);w.Stream(Center,Vector3.Zero);await Frames();
            var first=Export(w);Need(w.EastFoothillLotsQa.Length==4&&first.Colliders>0&&first.DirectCount>0&&first.BedCount>0,
                "actual four source lots, native scene and real setter observers");
            var site=SpiritChronicle.All[4];
            Need(site.Name=="The bamboo seal"&&site.Anchor==new System.Numerics.Vector3(384,0,0)&&
                site.Trace==new System.Numerics.Vector3(384,0,22)&&site.Rest==new System.Numerics.Vector3(384,0,-22)&&
                site.Correct==1&&site.Anchor.X<Target.Position.X,"actual all three original nearby quest sites outside proposed cell");
            var before=Rays(w);var routes=await Routes();var old=Cell(w);
            bool raised=WorldArt.EastFoothillTerrainRequested;
            float[] originalHeights=raised?SurveyFloor(w):[];
            if(raised)SurveyNativeTerrain(w,originalHeights);
            w.Stream(new(-640,0,512),Vector3.Zero);await Frames(6);
            Need(!GodotObject.IsInstanceValid(old),"actual target retirement in old streamer");
            // Original permanent ground remains even without streamed props.
            var floor=Ray(Center+Vector3.Up*.2f,Center-Vector3.Up);
            Need(floor.Found&&floor.Owner=="Architecture"&&Mathf.Abs(floor.At.Y)<.04f,"actual persistent old floor under retired target");
            if(raised){var hill=Ray(new(470,8,-48),new(470,6,-48));Need(hill.Found&&hill.Owner=="Architecture"&&Mathf.Abs(hill.At.Y-6.996f)<.05f,"actual permanent raised floor under retired target");}
            w.Stream(Center,Vector3.Zero);await Frames(6);
            var again=Export(w);var after=Rays(w);var moves=await Routes();
            if(raised){var heights=SurveyFloor(w);Need(heights.SequenceEqual(originalHeights),"exact native raised map retained on revisit");SurveyNativeTerrain(w,heights);}
            Need(first.Json==again.Json,"exact old native footprint/source primitive/bed rebuild, no RNG/geometry drift");
            Need(before.Length==170&&before.Length==after.Length&&before.Zip(after).All(x=>x.First.Found==x.Second.Found&&
                x.First.Owner==x.Second.Owner&&x.First.At.DistanceTo(x.Second.At)<.004f&&x.First.Normal.DistanceTo(x.Second.Normal)<.004f),
                "actual original 170 road/seam native rays unchanged on re-stream");
            Need(routes.Length==2&&routes.Zip(moves).All(x=>x.First.DistanceTo(x.Second)<.025f),"actual two 30m/s native road traversals exact on revisit");
            string file=Path.Combine(ProjectSettings.GlobalizePath("user://"),"east-foothill-native-footprints.json");
            File.WriteAllText(file,first.Json);
            GD.Print($"EAST FOOTHILL BASELINE PASS actual cell 4,0 sparseFirstQuadrant={first.Sparse}, solids={first.Colliders}, primitives={first.PrimitiveCount}, bedSetters={first.BedCount}, directMeshes={first.DirectCount}, 170 rays, two actual 30m/s road traversals passed re-stream, permanent {(raised?"single raised heightfield":"old flat slab")} floor.");
            GD.Print("ACTUAL READ-ONLY NATIVE FOOTPRINT EXPORT "+file);
            await Retire(w);GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
