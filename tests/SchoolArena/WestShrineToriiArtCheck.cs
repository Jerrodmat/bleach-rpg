using Godot;
using System.IO;
namespace Adventure;

public partial class WorldArt
{
    internal (Transform3D Pose,Color Tint)[][] LowerGateQaBatch{get;private set;}=[];
    internal (Transform3D Pose,Color Tint)[][] UpperGateQaBatch{get;private set;}=[];
    partial void ShrineGateSubmittedForQa(float y,float z,float k,List<(Transform3D Pose,Color Tint)>[] groups)
    {
        var copy=groups.Select(g=>g.ToArray()).ToArray();
        if(y==0)LowerGateQaBatch=copy;else UpperGateQaBatch=copy;
    }
}

public partial class WestShrineToriiArtCheck:Node3D
{
    static readonly Vector3 Center=new(-164,0,36),Stamp=new(-164,8,41);
    static readonly (float Y,float Z,float K)[] Gates=[(0,23,1.15f),(8,.35f,.81f)];
    static Vector3 P(float x,float y,float z)=>Center+new Vector3(-x,y,-z);
    static bool Near(float a,float b)=>Mathf.Abs(a-b)<.002f;
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("West shrine torii: "+why);}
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
    static StaticBody3D Site(WorldArt w)=>w.GetNode<StaticBody3D>("Block_-1_0");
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
    static (bool,ulong,ulong) Hall(WorldArt w)
    {
        var a=Site(w).GetNodeOrNull<MeshInstance3D>("WestShrineHallFacade");
        var b=Site(w).GetNodeOrNull<MeshInstance3D>("WestShrineHallTiles");
        Need((a!=null&&b!=null)==WestShrineHallArt.Enabled,"old independent hall art flag");
        return(a!=null&&b!=null,a?.Mesh?.GetInstanceId()??0UL,b?.Mesh?.GetInstanceId()??0UL);
    }
    static void StampOwner()
    {
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic;
        var value=((Array)typeof(Expedition).GetField("StampSites",flags)!.GetValue(null)!).GetValue(0)!;
        Need((string)value.GetType().GetProperty("Name")!.GetValue(value)! == "West shrine"&&
            (Vector3)value.GetType().GetProperty("Point")!.GetValue(value)! == Stamp&&
            ((string[])typeof(Expedition).GetField("StampActions",flags)!.GetValue(null)!)[0]=="Make a wish",
            "exact original West shrine first stamp owner and action");
    }
    static void Batch((Transform3D Pose,Color Tint)[][] before,(Transform3D Pose,Color Tint)[][] after,int count)
    {
        Need(before.Length==10&&after.Length==10,"real authored block submissions");
        for(int i=0;i<10;i++)
        {
            int want=(i switch{0=>31,1=>12,_=>0})*count,at=0,miss=0;
            foreach(var p in before[i])if(at<after[i].Length&&after[i][at]==p)at++;else miss++;
            Need(at==after[i].Length&&miss==want&&before[i].Length-after[i].Length==want,
                $"exact ordered original plaques, seed/environment retained, group {i}, removed {miss}");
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
        void Trace(Vector3 a,Vector3 b,bool hit)
        {
            var r=Ray(a,b);Need(r.Found==hit,$"actual original gate ray {a}->{b}, hit {r.Found}");
            h.Add(r);
        }
        foreach(var (y,z,k) in Gates)
        {
            Trace(P(0,y+1.2f,z+1.3f),P(0,y+1.2f,z-1.3f),false);
            foreach(int side in new[]{-1,1})
                Trace(P(3.5f*k*side,y+2*k,z+1.7f),P(3.5f*k*side,y+2*k,z-1.7f),true);
            Trace(P(0,y+5.2f*k,z+1.7f),P(0,y+5.2f*k,z-1.7f),true);
            Trace(P(0,y+6.41f*k,z+1.7f),P(0,y+6.41f*k,z-1.7f),true);
            Trace(P(0,y+8*k,z),P(0,y+5.8f*k,z),true);
            Need(Mathf.Abs(h[^1].At.Y-(y+6.65f*k))<.04f,"actual top beam support");
            Trace(P(0,y+4*k,z),P(0,y+6.3f*k,z),true);
            Need(Mathf.Abs(h[^1].At.Y-(y+5.03f*k))<.04f,"actual lower beam underside");
        }
        foreach(float z in new[]{18,11,4})Trace(P(0,12,z),P(0,-2,z),true);
        Trace(Stamp+Vector3.Up*4,Stamp-Vector3.Up*2,true);
        Need(Mathf.Abs(h[^1].At.Y-8)<.04f,"actual +8m shrine stamp courtyard floor");
        return h.ToArray();
    }
    async Task<Vector3[]> Paths()
    {
        var body=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,FloorSnapLength=.65f,FloorMaxAngle=Mathf.DegToRad(45f)};
        body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
        AddChild(body);await Frames();var ends=new List<Vector3>();
        try
        {
            // Real continuous grounded walk: road outside lower torii,
            // complete existing stair slope, upper gate, actual first stamp.
            body.GlobalPosition=P(0,.06f,26);body.ResetPhysicsInterpolation();
            for(int n=0;n<5;n++){await Frames(1);body.Velocity=Vector3.Down*3;body.MoveAndSlide();}
            Need(body.IsOnFloor(),"actual road before shrine climb");
            for(int i=0;i<720&&body.Position.Z<Stamp.Z;i++)
            {await Frames(1);body.Velocity=new(0,-3,6);body.MoveAndSlide();}
            Need(body.IsOnFloor()&&body.Position.DistanceTo(Stamp)<.19f,
                $"actual continuous grounded walk all the way to stamp at {body.Position}");
            ends.Add(body.Position);
            body.MotionMode=CharacterBody3D.MotionModeEnum.Floating;
            void Move(Vector3 p,Vector3 motion,bool blocked)
            {
                body.GlobalPosition=p;body.ResetPhysicsInterpolation();
                using var c=body.MoveAndCollide(motion);
                Need((c!=null)==blocked&&(blocked||body.Position.DistanceTo(p+motion)<.009f),
                    $"actual original capsule path {p} -> {body.Position}");
                ends.Add(body.Position);
            }
            foreach(var (y,z,k) in Gates)
            {
                Move(P(0,y+.12f,z+1.3f),Vector3.Back*2.6f,false);
                foreach(int s in new[]{-1,1})
                    Move(P(s*3.5f*k,y+.3f,z+1.7f),Vector3.Back*3.4f,true);
                Move(P(0,y+5.2f*k-.93f,z+1.7f),Vector3.Back*3.4f,true);
                Move(P(0,y+1.9f*k,z),Vector3.Up*6,true);
                Need(Mathf.Abs(body.Position.Y-(y+5.03f*k-1.86f))<.08f,"actual unchanged solid crossbeam underside");
                Move(P(0,y+8*k,z+1.7f),Vector3.Back*3.4f,false);
            }
            return ends.ToArray();
        }
        finally{body.QueueFree();await Frames();}
    }
    readonly record struct Geometry(Vector3[] V,Vector3[] N,Color[] C,Vector2[] T);
    static Geometry Data(MeshInstance3D m)
    {
        Need(m.Mesh is ArrayMesh&&m.Mesh.GetSurfaceCount()==1&&m.GetChildCount()==0&&
            m.CastShadow==GeometryInstance3D.ShadowCastingSetting.On&&
            m.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,VertexColorIsSrgb:true},
            "actual one bounded original timber surface");
        using var a=m.Mesh!.SurfaceGetArrays(0);
        var v=a[(int)Mesh.ArrayType.Vertex].AsVector3Array();var n=a[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var c=a[(int)Mesh.ArrayType.Color].AsColorArray();var t=a[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        Need(v.Length==2152*3&&v.Length==n.Length&&v.Length==c.Length&&v.Length==t.Length&&c.Distinct().Count()>10,
            $"actual triangle/colour budget {v.Length/3}");
        for(int i=0;i<v.Length;i+=3)
            Need(float.IsFinite(v[i].X+v[i].Y+v[i].Z)&&
                (v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(n[i])<-.98f,"actual outward clockwise winding");
        return new(v,n,c,t);
    }
    static void Closed(Vector3[] q)
    {
        string Key(Vector3 p)=>$"{Mathf.RoundToInt(p.X*10000)}:{Mathf.RoundToInt(p.Y*10000)}:{Mathf.RoundToInt(p.Z*10000)}";
        string Edge(Vector3 a,Vector3 b){string x=Key(a),y=Key(b);return string.CompareOrdinal(x,y)<0?x+"|"+y:y+"|"+x;}
        var edges=Enumerable.Range(0,q.Length/3).SelectMany(i=>new[]{
            Edge(q[i*3],q[i*3+1]),Edge(q[i*3+1],q[i*3+2]),Edge(q[i*3+2],q[i*3])});
        Need(edges.GroupBy(x=>x).All(x=>x.Count()==2),"actual closed raised timber/cord/paper volume");
    }
    static (MeshInstance3D Lower,MeshInstance3D Upper) Inspect(WorldArt w,int parts,int direct)
    {
        var block=Site(w);var lower=block.GetNode<MeshInstance3D>("WestShrineToriiLower");
        var upper=block.GetNode<MeshInstance3D>("WestShrineToriiUpper");
        Need(lower.Mesh==upper.Mesh&&lower.MaterialOverride==upper.MaterialOverride&&
            Parts(w)==parts-86&&Direct(w)==direct+2&&block.FindChildren("WestShrineTorii*","CollisionShape3D",true,false).Count==0,
            "exact 86 primitive skins replaced by two instances of one reusable mesh");
        foreach(var (node,gate) in new[]{(lower,Gates[0]),(upper,Gates[1])})
        {
            var (y,z,k)=gate;
            Need(node.Position.DistanceTo(P(0,y,z))<.002f&&node.Transform.Basis.IsEqualApprox(
                new Basis(Vector3.Up,Mathf.Pi)*Basis.FromScale(Vector3.One*k)),"actual old rotated/scaled gate transform");
        }
        var a=Data(lower);
        Vector3[] Group(int tag,int id)=>a.V.Where((p,i)=>a.T[i]==new Vector2(tag,id)).ToArray();
        foreach(int side in new[]{-1,1})
        {
            var q=Group(1,side);Need(q.Length==288*3&&Near(q.Min(v=>v.Y),0)&&Near(q.Max(v=>v.Y),6.4f)&&
                q.All(v=>new Vector2(v.X-3.5f*side,v.Z).Length()<=.436f)&&q.Any(v=>Near(v.Y,1.16f)&&Near(v.X,3.5f*side+.435f)),
                "actual lathed old post envelope, brass collar and end");
            Closed(q);
        }
        foreach(int id in new[]{0,1})
        {
            var q=Group(2,id);float c=id==0?6.41f:6.73f,h=id==0?.48f:.23f,d=id==0?.85f:1.07f;
            Need(q.Length==368*3&&Near(q.Min(v=>v.X),-5.66f)&&Near(q.Max(v=>v.X),5.66f)&&
                Near(q.Min(v=>v.Y),c-h*.5f)&&Near(q.Max(v=>v.Y),c+.368f+h*.5f)&&
                q.All(v=>Mathf.Abs(v.Z)<=d*.5f+.001f),"actual continuous roof/cap exact old end envelope");
            for(int j=0;j<5;j++)
            {
                float x=3.3f+j*.52f,y=c+.023f*j*j;
                Need(q.Any(v=>Near(v.X,x)&&Near(v.Y,y+h*.5f))&&q.Any(v=>Near(v.X,-x)&&Near(v.Y,y-h*.5f)),
                    "actual old end anchor sampled in new continuous upturn");
            }
            Closed(q);
        }
        var cross=Group(3,0);Need(cross.Length==80*3&&cross.All(v=>Mathf.Abs(v.X)<=4.701f&&Mathf.Abs(v.Y-5.2f)<=.171f&&Mathf.Abs(v.Z)<=.226f),
            "exact existing lower member envelope");Closed(cross);
        var cord=Group(4,0);Need(cord.Length==600*3&&cord.Min(v=>v.Y)>4.45f&&cord.Max(v=>v.Y)<4.94f,
            "actual continuous rope and clearance from solid lower beam");Closed(cord);
        foreach(int i in new[]{-3,-1,1,3})
        {
            float h=4.52f+i*i*.039f;var q=Group(5,i);
            Need(q.Length==40*3&&Near(q.Max(v=>v.Y),h+.01f)&&Near(q.Min(v=>v.Y),h-.705f)&&
                q.All(v=>v.X>=i-.231f&&v.X<=i+.111f&&Mathf.Abs(v.Z)<=.021f)&&
                q.Any(v=>v.Z>.015f)&&q.Any(v=>v.Z<-.015f),"actual folded paper fits old anchors and two-box envelope");
            Closed(q);
        }
        GD.Print("WEST SHRINE TORII: one cached 2152-triangle mesh, two original gate transforms and real closed timber/cord/paper volumes.");
        return(lower,upper);
    }
    public override async void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/west-shrine-torii-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated West Shrine torii QA profile.");GetTree().Quit(1);return;}
        bool prior=WestShrineToriiArt.Enabled;
        try
        {
            Need(prior==OS.GetCmdlineUserArgs().Contains("west-shrine-torii"),"literal opt-in default off");
            WestShrineToriiArt.Enabled=false;
            var old=new WorldArt();AddChild(old);old.Build(0);old.Stream(Center,Vector3.Zero);await Frames();
            var shapes=Shapes(old);var lights=Lights(old);var hall=Hall(old);
            var lower=old.LowerGateQaBatch;var upper=old.UpperGateQaBatch;int parts=Parts(old),direct=Direct(old);
            var before=Rays();var routes=await Paths();StampOwner();
            await Retire(old);
            WestShrineToriiArt.Enabled=true;
            var w=new WorldArt();AddChild(w);w.Build(0);w.Stream(Center,Vector3.Zero);await Frames();
            var art=Inspect(w,parts,direct);
            Batch(lower,w.LowerGateQaBatch,1);Batch(upper,w.UpperGateQaBatch,2);
            Need(shapes.SequenceEqual(Shapes(w))&&lights.SequenceEqual(Lights(w))&&hall.Equals(Hall(w)),
                "exact all original collider arrays/order, other site lights and separate prayer hall");
            var after=Rays();Need(before.Length==18&&after.Length==before.Length&&
                before.Zip(after).All(x=>x.First.Found==x.Second.Found&&(!x.First.Found||
                    x.First.At.DistanceTo(x.Second.At)<.004f&&x.First.Normal.DistanceTo(x.Second.Normal)<.004f)),"exact native 18 contact rays");
            var moves=await Paths();Need(routes.Length==13&&moves.Length==routes.Length&&routes.Zip(moves).All(x=>x.First.DistanceTo(x.Second)<.025f),
                "true complete grounded route and 12 capsule passes/obstructions unchanged");
            StampOwner();
            ulong mesh=art.Lower.Mesh!.GetInstanceId();
            w.Stream(new(640,0,512),Vector3.Zero);await Frames(6);
            Need(!GodotObject.IsInstanceValid(art.Lower)&&!GodotObject.IsInstanceValid(art.Upper),"actual block retirement");
            w.Stream(Center,Vector3.Zero);await Frames(6);
            var revisit=Inspect(w,parts,direct);
            Need(revisit.Upper.Mesh!.GetInstanceId()==mesh&&shapes.SequenceEqual(Shapes(w))&&lights.SequenceEqual(Lights(w))&&hall.Equals(Hall(w)),
                "cached torii mesh and unchanged native scene on revisit");
            Batch(lower,w.LowerGateQaBatch,1);Batch(upper,w.UpperGateQaBatch,2);StampOwner();
            GD.Print("WEST SHRINE TORII PASS: actual 18 grade/post/beam rays, continuous grounded approach to original stamp, 12 capsule passage/block proofs, exact physical & retained primitive submissions, closed mesh, cache and streaming. No GPU appearance assertion.");
            await Retire(w);GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{WestShrineToriiArt.Enabled=prior;}
    }
}
