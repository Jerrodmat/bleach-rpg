using Godot;
using System.IO;
namespace Adventure;

public partial class WorldArt
{
    internal (Transform3D Pose,Color Tint)[][] CandyShopQaBatch{get;private set;}=[];
    partial void CandyShopSubmittedForQa(List<(Transform3D Pose,Color Tint)>[] groups)
        =>CandyShopQaBatch=groups.Select(g=>g.ToArray()).ToArray();
}
public partial class UraharaShopFrontArtCheck:Node3D
{
    internal static readonly Vector3 Center=new(-24,0,20),Counter=new(-24,0,21.75f),Road=new(-24,.08f,9.5f);
    static Vector3 P(float x,float y,float z)=>Center+new Vector3(-x,y,-z);
    static bool Near(float a,float b)=>Mathf.Abs(a-b)<.003f;
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("Urahara Shop: "+why);}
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
    static int Direct(WorldArt w)=>Site(w).GetChildren().OfType<MeshInstance3D>().Count();
    static (Vector3,Color,float,float)[] Lights(WorldArt w)=>Site(w).GetChildren().OfType<OmniLight3D>()
        .Select(l=>(l.Position,l.LightColor,l.LightEnergy,l.OmniRange)).ToArray();
    static void Batch((Transform3D Pose,Color Tint)[][] before,(Transform3D Pose,Color Tint)[][] after)
    {
        Need(before.Length==10&&after.Length==10,"actual source block submissions");
        for(int i=0;i<10;i++)
        {
            int want=i==0?79:0,at=0,miss=0;
            foreach(var p in before[i])if(at<after[i].Length&&after[i][at]==p)at++;else miss++;
            Need(at==after[i].Length&&miss==want&&before[i].Length-after[i].Length==want,
                $"exact ordered original signs, interior RNG palette, light parts, collision skins; group {i} removed {miss}");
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
        void Trace(Vector3 a,Vector3 b,bool expected)
        {
            var hit=Ray(a,b);Need(hit.Found==expected,$"actual shop ray {a}->{b}: found {hit.Found}");h.Add(hit);
        }
        Trace(P(0,1.4f,9),P(0,1.4f,5),false);
        foreach(int s in new[]{-1,1})
        {
            Trace(P(4.6f*s,1.65f,9),P(4.6f*s,1.65f,6),true);
            Trace(P(10.1f*s,2.1f,0),P(8.5f*s,2.1f,0),true);
        }
        Trace(P(0,4.07f,9),P(0,4.07f,6.5f),true);
        Trace(P(0,2.4f,7.66f),P(0,3.7f,7.66f),true);
        Need(Near(h[^1].At.Y,3.175f),"old structural awning underside");
        Trace(P(0,10,0),P(0,6.5f,0),true);
        Need(Near(h[^1].At.Y,7.565f),"original rooftop support");
        Trace(P(0,.65f,-1.75f),P(0,.65f,-5),true);
        Need(Near(h[^1].At.Z,22.9f),"old counter front collider");
        Trace(Counter+Vector3.Up,Counter-Vector3.Up,true);
        Need(Near(h[^1].At.Y,0),"physical floor at actual counter reach");
        Trace(P(0,1.2f,5),P(0,-1,5),true);
        return h.ToArray();
    }
    async Task<Vector3[]> Paths()
    {
        var body=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,FloorSnapLength=.65f,FloorMaxAngle=Mathf.DegToRad(45f)};
        body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
        AddChild(body);await Frames();var ends=new List<Vector3>();
        try
        {
            body.GlobalPosition=Road;body.ResetPhysicsInterpolation();
            for(int n=0;n<6;n++){await Frames(1);body.Velocity=Vector3.Down*3;body.MoveAndSlide();}
            Need(body.IsOnFloor(),"real west road before shop");
            for(int i=0;i<360&&body.Position.Z<Counter.Z;i++)
            {
                await Frames(1);body.Velocity=new(0,-3,6);body.MoveAndSlide();
                Need(body.IsOnFloor(),"actual continuous grounded shop path");
            }
            Need(body.Position.DistanceTo(Counter)<.18f,$"walk through green curtain doors to actual counter {body.Position}");
            ends.Add(body.Position);
            for(int i=0;i<90;i++){await Frames(1);body.Velocity=new(0,-3,6);body.MoveAndSlide();}
            Need(Mathf.Abs(body.Position.Z-(22.9f-.34f))<.10f,"actual counter blocks after reach");ends.Add(body.Position);
            body.MotionMode=CharacterBody3D.MotionModeEnum.Floating;
            void Move(Vector3 start,Vector3 motion,bool blocked)
            {
                body.GlobalPosition=start;body.ResetPhysicsInterpolation();
                using var c=body.MoveAndCollide(motion);
                Need((c!=null)==blocked&&(blocked||body.Position.DistanceTo(start+motion)<.009f),
                    $"actual old capsule route {start} -> {body.Position}");
                ends.Add(body.Position);
            }
            Move(P(0,.12f,9),Vector3.Back*4,false);
            foreach(int s in new[]{-1,1})
                Move(P(s*4.6f,.12f,9),Vector3.Back*4,true);
            Move(P(0,2.4f,9),Vector3.Back*4,true);
            Move(P(0,.12f,7.66f),Vector3.Up*5,true);
            Move(P(0,7.8f,0),Vector3.Back*4,false);
            return ends.ToArray();
        }
        finally{body.QueueFree();await Frames();}
    }
    static void Closed(Vector3[] q)
    {
        string Key(Vector3 p)=>$"{Mathf.RoundToInt(p.X*10000)}:{Mathf.RoundToInt(p.Y*10000)}:{Mathf.RoundToInt(p.Z*10000)}";
        string Edge(Vector3 a,Vector3 b){string x=Key(a),y=Key(b);return string.CompareOrdinal(x,y)<0?x+"|"+y:y+"|"+x;}
        var e=Enumerable.Range(0,q.Length/3).SelectMany(i=>new[]{
            Edge(q[i*3],q[i*3+1]),Edge(q[i*3+1],q[i*3+2]),Edge(q[i*3+2],q[i*3])});
        Need(e.GroupBy(x=>x).All(x=>x.Count()==2),"actual closed eave/cloth shell");
    }
    static MeshInstance3D Inspect(WorldArt w,int parts,int direct)
    {
        var m=Site(w).GetNode<MeshInstance3D>("UraharaShopCraftedFront");
        Need(m.Position.DistanceTo(Center)<.002f&&m.Transform.Basis.IsEqualApprox(new Basis(Vector3.Up,Mathf.Pi))&&
            m.Mesh is ArrayMesh&&m.Mesh.GetSurfaceCount()==1&&m.GetChildCount()==0&&
            m.CastShadow==GeometryInstance3D.ShadowCastingSetting.On&&
            m.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,VertexColorIsSrgb:true}&&
            Parts(w)==parts-79&&Direct(w)==direct+1,"one actual original facade mesh replacing 79 visual boxes, no additional owner");
        using var a=m.Mesh!.SurfaceGetArrays(0);
        var v=a[(int)Mesh.ArrayType.Vertex].AsVector3Array();var n=a[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var c=a[(int)Mesh.ArrayType.Color].AsColorArray();var t=a[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        Need(v.Length==15684*3&&v.Length==n.Length&&v.Length==c.Length&&v.Length==t.Length&&c.Distinct().Count()>20,
            $"actual triangle/colour budget {v.Length/3}");
        for(int i=0;i<v.Length;i+=3)
            Need(float.IsFinite(v[i].X+v[i].Y+v[i].Z)&&
                (v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(n[i])<-.98f,"actual outward clockwise winding");
        Vector3[] Group(int key,int id)=>v.Where((p,i)=>t[i]==new Vector2(key,id)).ToArray();
        var eave=Group(1,0);
        Need(eave.Length==8160*3,"actual tiled eave triangle budget");Closed(eave);
        var pose=new Transform3D(new Basis(Vector3.Right,.27f),new Vector3(0,3.59f,7.63f));
        var local=eave.Select(p=>pose.AffineInverse()*p).ToArray();
        Need(Near(local.Min(p=>p.X),-10.18f)&&Near(local.Max(p=>p.X),10.18f)&&
            Near(local.Min(p=>p.Z),-1.075f)&&Near(local.Max(p=>p.Z),1.075f)&&
            Near(local.Min(p=>p.Y),-.115f)&&local.Max(p=>p.Y)<.13f&&local.Max(p=>p.Y)>.125f,
            "actual eave original slope and width including old raised tile ribs");
        for(int j=-2;j<=2;j++)
        {
            var q=Group(2,j);var min=3.25f-(Math.Abs(j)==2?.97f:.49f);
            Need(q.Length==360*3&&Near(q.Min(p=>p.X),j*.87f-.42f)&&Near(q.Max(p=>p.X),j*.87f+.42f)&&
                Near(q.Min(p=>p.Y),min)&&Near(q.Max(p=>p.Y),3.25f)&&q.All(p=>p.Z>=7.335f&&p.Z<=7.485f)&&
                q.Min(p=>p.Z)<7.365f&&q.Max(p=>p.Z)>7.415f,"actual folded green curtains preserve lower approach opening and original strips");
            Closed(q);
        }
        for(int j=-5;j<=5;j++)foreach(int side in new[]{-1,1})
        {
            var q=Group(3,j*2+(side>0?1:0));
            Need(q.Length==234*3&&q.All(p=>Mathf.Abs(p.X-j*1.66f)<=.756f&&p.Y>=4.684f&&p.Y<=6.576f&&
                p.Z*side>=7.094f&&p.Z*side<=7.146f)&&Near(q.Min(p=>p.X),j*1.66f-.755f)&&
                Near(q.Max(p=>p.X),j*1.66f+.755f),"actual upper shutter frame contained by old envelope");
        }
        foreach(int side in new[]{-1,1})
        {
            var q=Group(4,side);
            Need(q.Length==288*3&&q.All(p=>Mathf.Abs(p.X-5.98f*side)<=3.48f&&p.Y>=.544f&&p.Y<=2.936f&&p.Z>=7.179f&&p.Z<=7.276f),"actual bevelled original lower lattice envelope");
        }
        return m;
    }
    public override async void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/urahara-shop-front-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Urahara Shop facade QA profile.");GetTree().Quit(1);return;}
        bool prior=UraharaShopFrontArt.Enabled;
        try
        {
            Need(prior==OS.GetCmdlineUserArgs().Contains("urahara-shop-front"),"literal opt-in default off");
            UraharaShopFrontArt.Enabled=false;
            var old=new WorldArt();AddChild(old);old.Build(0);await Frames();
            var shapes=Shapes(old);var lights=Lights(old);var batch=old.CandyShopQaBatch;
            int parts=Parts(old),direct=Direct(old);var before=Rays();var routes=await Paths();await Retire(old);
            UraharaShopFrontArt.Enabled=true;
            var w=new WorldArt();AddChild(w);w.Build(0);await Frames();var art=Inspect(w,parts,direct);
            Batch(batch,w.CandyShopQaBatch);
            Need(shapes.SequenceEqual(Shapes(w))&&lights.SequenceEqual(Lights(w)),"all exact original physical shapes and shop lighting");
            var after=Rays();
            Need(before.Length==11&&before.Length==after.Length&&before.Zip(after).All(x=>x.First.Found==x.Second.Found&&(!x.First.Found||
                x.First.At.DistanceTo(x.Second.At)<.004f&&x.First.Normal.DistanceTo(x.Second.Normal)<.004f)),"exact 11 native ground/entry/roof/counter rays");
            var moves=await Paths();Need(routes.Length==8&&moves.Length==routes.Length&&routes.Zip(moves).All(x=>x.First.DistanceTo(x.Second)<.025f),
                "actual unchanged continuous grounded approach, counter obstruction and six capsule paths");
            ulong mesh=art.Mesh!.GetInstanceId();
            w.Stream(new(640,0,512),Vector3.Zero);await Frames(6);w.Stream(Center,Vector3.Zero);await Frames(6);
            Need(GodotObject.IsInstanceValid(art)&&Inspect(w,parts,direct)==art&&shapes.SequenceEqual(Shapes(w)),
                "actual persistent core ownership across far streaming/revisit");
            Batch(batch,w.CandyShopQaBatch);await Retire(w);
            var revisit=new WorldArt();AddChild(revisit);revisit.Build(0);await Frames();
            Need(Inspect(revisit,parts,direct).Mesh!.GetInstanceId()==mesh&&shapes.SequenceEqual(Shapes(revisit))&&
                lights.SequenceEqual(Lights(revisit)),"fresh world instance reuses exact canonical facade geometry");
            Batch(batch,revisit.CandyShopQaBatch);await Retire(revisit);
            GD.Print("URAHARA SHOP FRONT PASS: exact original collider, light, sign and RNG submissions; actual 11 rays, continuous road-to-counter walk, physical blockage and 6 capsule tests; persistent core and reusable closed eave/cloth geometry. GPU visual proof pending.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{UraharaShopFrontArt.Enabled=prior;}
    }
}
