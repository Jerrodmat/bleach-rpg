using Godot;
using System.IO;
namespace Adventure;

public partial class WorldArt
{
    internal (Transform3D Pose,Color Tint)[][] CourtRoofQaBatch{get;private set;}=[];
    partial void CourtRoofsSubmittedForQa(List<(Transform3D Pose,Color Tint)>[] groups)
        =>CourtRoofQaBatch=groups.Select(g=>g.ToArray()).ToArray();
}
internal static partial class CourtTiledRoofArt
{
    // Headless Dummy GPU does not reliably read MultiMesh instance buffers.
    // Observe exactly the argument submitted to the real native setter.
    internal static readonly Dictionary<ulong,List<Transform3D>> QaPoses=[];
    static partial void SubmittedForQa(MultiMesh batch,int index,Transform3D pose)
    {
        ulong id=batch.GetInstanceId();
        if(index==0)QaPoses[id]=new();
        var group=QaPoses[id];
        if(group.Count!=index||index>=batch.InstanceCount)throw new InvalidOperationException("Court roof native submission order");
        group.Add(pose);
    }
}
public partial class CourtTiledRoofArtCheck:Node3D
{
    internal readonly record struct Roof(Transform3D At,float W,float D,float Rise,bool Top);
    internal static Roof[] Roofs()
    {
        var result=new List<Roof>();
        foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})
        {
            var lot=new Transform3D(new Basis(Vector3.Up,-sx*Mathf.Pi*.5f),new Vector3(sx*39,0,sz*42));
            int tiers=sz<0?(sx<0?3:5):2;
            void Hall(float x,float z,float w,float d,int count)
            {
                for(int f=0;f<count;f++)result.Add(new(lot*new Transform3D(Basis.Identity,new Vector3(x,6*f+5.16f,z)),
                    w-f*1.85f+3.33f,d-f*1.67f+3.33f,2.26f,f==count-1));
            }
            Hall(0,-5,23,19,tiers);
            if(sz<0){Hall(23,-2,14,17,1);Hall(-23,-2,14,17,1);}
            else {Hall(19,-1,12,16,1);Hall(-19,-1,12,16,1);}
        }
        return result.ToArray();
    }
    internal static float Surface(float rise,float fraction)=>Mathf.Lerp(-.14f,rise,(.5f-fraction)/.29f);
    static readonly Vector3 RouteStart=new(0,.08f,-19),Turn=new(0,0,-33.5f),Courtyard=new(18.75f,0,-33.5f);
    static bool Near(float a,float b,float tol=.003f)=>Mathf.Abs(a-b)<tol;
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("Court roofs: "+why);}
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
    static StaticBody3D Site(WorldArt w)=>w.GetNode<StaticBody3D>("Architecture");
    static string Shape(Shape3D? s)=>s switch
    {
        BoxShape3D b=>"box:"+b.Size,CylinderShape3D c=>"cylinder:"+c.Radius+":"+c.Height,
        SphereShape3D c=>"sphere:"+c.Radius,ConcavePolygonShape3D c=>"faces:"+string.Join(";",c.GetFaces()),
        ConvexPolygonShape3D c=>"points:"+string.Join(";",c.Points),_=>s?.GetClass().ToString()??"null"
    };
    static (Transform3D,string,bool)[] Shapes(WorldArt w)=>Site(w).GetChildren().OfType<CollisionShape3D>()
        .Select(c=>(c.Transform,Shape(c.Shape),c.Disabled)).ToArray();
    static int Parts(WorldArt w)=>Site(w).GetChildren().OfType<MultiMeshInstance3D>().Sum(m=>m.Multimesh.InstanceCount);
    static (Vector3,Color,float,float)[] Lights(WorldArt w)=>Site(w).GetChildren().OfType<OmniLight3D>()
        .Select(l=>(l.Position,l.LightColor,l.LightEnergy,l.OmniRange)).ToArray();
    static MultiMeshInstance3D[] Batches(WorldArt w)=>Site(w).GetChildren().OfType<MultiMeshInstance3D>()
        .Where(m=>m.Name.ToString().StartsWith("CourtTiledRoofBatch",StringComparison.Ordinal)).ToArray();
    static void Batch((Transform3D Pose,Color Tint)[][] before,(Transform3D Pose,Color Tint)[][] after)
    {
        Need(before.Length==10&&after.Length==10,"actual source court batch submissions");
        for(int i=0;i<10;i++)
        {
            int want=i==3?20:0,at=0,miss=0;
            foreach(var p in before[i])if(at<after[i].Length&&after[i][at]==p)at++;else miss++;
            Need(at==after[i].Length&&miss==want&&before[i].Length-after[i].Length==want,
                $"exact ordered original structural timber, ridge caps, hip lines, ornamental gold, RNG; group {i} removed {miss}");
        }
    }
    readonly record struct Hit(bool Found,Vector3 At,Vector3 Normal);
    Hit Ray(Vector3 from,Vector3 to)
    {
        using var q=PhysicsRayQueryParameters3D.Create(from,to,1);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count==0?default:new(true,hit["position"].AsVector3(),hit["normal"].AsVector3());
    }
    Hit[] Rays()
    {
        var h=new List<Hit>();
        // Roofs on top tier of all twelve actual building footprints.
        // At .36 of width/depth the point lies on the exact sloped hull,
        // away from the separately authored cap and upper story.
        foreach(var r in Roofs().Where(r=>r.Top))
        {
            foreach(var d in new[]{new Vector3(0,0,r.D*.36f),new Vector3(0,0,-r.D*.36f),
                new Vector3(r.W*.36f,0,0),new Vector3(-r.W*.36f,0,0)})
            {
                var hit=Ray(r.At*(d+Vector3.Up*(r.Rise+3)),r.At*(d-Vector3.Up));
                Need(hit.Found&&Near(hit.At.Y,r.At.Origin.Y+Surface(r.Rise,.36f),.055f)&&hit.Normal.Y>.6f,
                    $"actual four physical roof slopes {r.At.Origin} => {hit.At} {hit.Normal}");h.Add(hit);
            }
        }
        var ground=Ray(Courtyard+Vector3.Up*2,Courtyard-Vector3.Up);Need(ground.Found&&Near(ground.At.Y,0,.04f),"actual initial courtyard ground");h.Add(ground);
        var beam=Ray(new(0,18,-31),new(0,10,-31));Need(beam.Found&&Near(beam.At.Y,16.46f,.04f),"real original central arch upper walkable beam");h.Add(beam);
        var road=Ray(new(0,1.1f,-26),new(0,1.1f,-36));Need(!road.Found,"real road through arch remains open");h.Add(road);
        Need(RealmVisits.For(1)[0].Name=="Division courtyard"&&RealmVisits.For(1)[0].Point==new Vector3(21,0,-32),"unaltered existing visit location");
        return h.ToArray();
    }
    async Task<Vector3[]> Paths()
    {
        var b=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,FloorSnapLength=.64f,FloorMaxAngle=Mathf.DegToRad(45f)};
        b.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
        AddChild(b);await Frames();var ends=new List<Vector3>();
        try
        {
            // All four flagship hall top terraces, actual native airborne
            // capsule drops then walks down existing convex roof support.
            foreach(var r in Roofs().Where(r=>r.Top&&r.At.Origin.Y>8))
            {
                b.GlobalPosition=r.At*new Vector3(0,r.Rise+4,r.D*.36f);b.ResetPhysicsInterpolation();
                for(int k=0;k<180;k++)
                {
                    await Frames(1);b.Velocity=Vector3.Down*8;b.MoveAndSlide();if(b.IsOnFloor())break;
                }
                Need(b.IsOnFloor()&&Near(b.Position.Y,r.At.Origin.Y+Surface(r.Rise,.36f),.22f),
                    $"physical airborne roof landing {b.Position}");ends.Add(b.Position);
                for(int k=0;k<150 && (r.At.AffineInverse()*b.Position).Z<r.D*.45f;k++)
                {
                    await Frames(1);b.Velocity=r.At.Basis.Z*3+Vector3.Down*4;b.MoveAndSlide();
                    Need(b.IsOnFloor(),"actual native downhill roof walk");
                }
                var local=r.At.AffineInverse()*b.Position;
                Need(local.Z>=r.D*.445f&&local.Z<r.D*.47f&&Near(local.Y,Surface(r.Rise,.45f),.25f),
                    "actual roof landing and descent remained on old walkable plane");ends.Add(b.Position);
            }
            b.GlobalPosition=RouteStart;b.ResetPhysicsInterpolation();
            for(int n=0;n<6;n++){await Frames(1);b.Velocity=Vector3.Down*3;b.MoveAndSlide();}
            foreach(var p in new[]{Turn,Courtyard})
                for(int n=0;n<400&&b.Position.DistanceTo(p)>.14f;n++)
                {
                    var dir=p-b.Position;dir.Y=0;await Frames(1);
                    b.Velocity=dir.Normalized()*Mathf.Min(5,dir.Length()*12)+Vector3.Down*3;b.MoveAndSlide();
                    Need(b.IsOnFloor(),"actual central road/courtyard grade");
                }
            Need(b.Position.DistanceTo(Courtyard)<.16f&&b.Position.DistanceTo(RealmVisits.For(1)[0].Point)<3.6f,"real ground route through processional arch to first letter reach");
            ends.Add(b.Position);
            return ends.ToArray();
        }
        finally{b.QueueFree();await Frames();}
    }
    static void Closed(Vector3[] q)
    {
        string Key(Vector3 p)=>$"{Mathf.RoundToInt(p.X*10000)}:{Mathf.RoundToInt(p.Y*10000)}:{Mathf.RoundToInt(p.Z*10000)}";
        string Edge(Vector3 a,Vector3 b){string x=Key(a),y=Key(b);return string.CompareOrdinal(x,y)<0?x+"|"+y:y+"|"+x;}
        var e=Enumerable.Range(0,q.Length/3).SelectMany(i=>new[]{
            Edge(q[i*3],q[i*3+1]),Edge(q[i*3+1],q[i*3+2]),Edge(q[i*3+2],q[i*3])});
        Need(e.GroupBy(x=>x).All(x=>x.Count()==2),"watertight exact shared hip and ridge/sole caps");
    }
    static ulong[] Inspect(WorldArt w,int oldParts)
    {
        var expected=Roofs();var actual=Batches(w);Need(expected.Length==20&&actual.Length==7&&Parts(w)==oldParts&&
            actual.Sum(b=>b.Multimesh.InstanceCount)==20,"actual twenty roof replacements in seven reusable draw batches");
        var poses=new List<Roof>();var ids=new List<ulong>();
        foreach(var m in actual)
        {
            var mm=m.Multimesh;
            Need(mm.Mesh is ArrayMesh&&mm.Mesh.GetSurfaceCount()==1&&m.GetChildCount()==0&&m.Transform.IsEqualApprox(Transform3D.Identity)&&
                m.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,VertexColorIsSrgb:true}&&m.CastShadow==GeometryInstance3D.ShadowCastingSetting.On,
                "actual cached roof surface and retained shadows");
            var bounds=mm.Mesh!.GetAabb();float width=bounds.Size.X,depth=bounds.Size.Z,rise=bounds.End.Y;
            Need(Near(bounds.Position.X,-width*.5f)&&Near(bounds.Position.Z,-depth*.5f)&&Near(bounds.Position.Y,-.14f)&&Near(rise,2.26f),
                "exact old roof hull outer bounds");
            using var a=mm.Mesh.SurfaceGetArrays(0);
            var v=a[(int)Mesh.ArrayType.Vertex].AsVector3Array();var n=a[(int)Mesh.ArrayType.Normal].AsVector3Array();
            var c=a[(int)Mesh.ArrayType.Color].AsColorArray();var tag=a[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
            Need(v.Length==CourtTiledRoofArt.TriangleCount(width,depth)*3&&v.Length==n.Length&&v.Length==c.Length&&v.Length==tag.Length&&
                c.Distinct().Count()>15&&v.Length<=42000,"bounded actual physical tile topology");
            Closed(v);float maxBump=0;
            for(int i=0;i<v.Length;i+=3)
                Need((v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(n[i])<-.98f,"outward clockwise winding");
            for(int i=0;i<v.Length;i++)
            {
                int face=(int)tag[i].X;if(face==4)continue;
                float frac=face%2==0?Mathf.Abs(v[i].Z)/depth:Mathf.Abs(v[i].X)/width;
                float bump=v[i].Y-Surface(rise,frac);
                Need(float.IsFinite(bump)&&bump>=-.002f&&bump<=.041f,"actual relief glued to old physical hull");
                maxBump=Mathf.Max(maxBump,bump);
            }
            Need(maxBump>.03f,"actual geometry relief, not shader-only pattern");
            Need(CourtTiledRoofArt.QaPoses.TryGetValue(mm.GetInstanceId(),out var submitted)&&submitted.Count==mm.InstanceCount,
                "actual native MultiMesh setter observed for every instance");
            foreach(var pose in submitted!)poses.Add(new(pose,width,depth,rise,false));
            ids.Add(mm.Mesh.GetInstanceId());
        }
        foreach(var e in expected)
            Need(poses.Count(q=>q.At.IsEqualApprox(e.At)&&Near(q.W,e.W)&&Near(q.D,e.D)&&Near(q.Rise,e.Rise))==1,
                $"all original local-to-world roof transforms and dimensions: expected {e.At} {e.W}x{e.D}, actual same origin {string.Join(";",poses.Where(q=>q.At.Origin.DistanceTo(e.At.Origin)<.01f))}");
        return ids.ToArray();
    }
    public override async void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/court-tiled-roof-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Court of Souls roof QA profile.");GetTree().Quit(1);return;}
        bool prior=CourtTiledRoofArt.Enabled;
        try
        {
            Need(prior==OS.GetCmdlineUserArgs().Contains("court-tiled-roofs"),"literal optional default off");
            CourtTiledRoofArt.Enabled=false;
            var old=new WorldArt();AddChild(old);old.Build(1);await Frames();
            var shapes=Shapes(old);var lights=Lights(old);var batch=old.CourtRoofQaBatch;int parts=Parts(old);
            Need(Batches(old).Length==0,"old natural roofs remain in legacy batch");
            var oldRays=Rays();var oldPaths=await Paths();await Retire(old);
            CourtTiledRoofArt.Enabled=true;
            var w=new WorldArt();AddChild(w);w.Build(1);await Frames();var ids=Inspect(w,parts);
            Need(shapes.SequenceEqual(Shapes(w))&&lights.SequenceEqual(Lights(w)),"all original colliders, ordering, original illumination");
            Batch(batch,w.CourtRoofQaBatch);
            var rays=Rays();var paths=await Paths();
            Need(rays.Length==51&&rays.Length==oldRays.Length&&rays.Zip(oldRays).All(x=>x.First.Found==x.Second.Found&&
                (!x.First.Found||x.First.At.DistanceTo(x.Second.At)<.004f&&x.First.Normal.DistanceTo(x.Second.Normal)<.004f)),
                "actual 48 roof slopes plus 3 existing street/beam rays agree");
            Need(paths.Length==9&&paths.Length==oldPaths.Length&&paths.Zip(oldPaths).All(x=>x.First.DistanceTo(x.Second)<.03f),
                "four real airborne landings and slope walks plus clear first quest route");
            var ownership=Batches(w).Select(m=>m.GetInstanceId()).ToArray();
            w.Stream(new(640,0,512),Vector3.Zero);await Frames(6);w.Stream(new(0,0,8),Vector3.Zero);await Frames(6);
            Need(ownership.SequenceEqual(Batches(w).Select(m=>m.GetInstanceId()))&&ids.SequenceEqual(Inspect(w,parts))&&shapes.SequenceEqual(Shapes(w)),
                "actual persistent central hall owner during streamed revisit");
            await Retire(w);
            var again=new WorldArt();AddChild(again);again.Build(1);await Frames();
            Need(ids.SequenceEqual(Inspect(again,parts))&&shapes.SequenceEqual(Shapes(again))&&lights.SequenceEqual(Lights(again)),
                "fresh core uses actual cached mesh resources and unchanged native shapes");
            Batch(batch,again.CourtRoofQaBatch);await Retire(again);
            GD.Print("COURT ROOFS PASS: original 20 roof transforms, seven batched watertight ceramic surfaces, exact ordered untouched collider/primitive/light arrays, 51 actual rays, 4 airborne landings/downhill walks and a continuous ground path through processional arch to original first letter site. GPU proof pending.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{CourtTiledRoofArt.Enabled=prior;}
    }
}
