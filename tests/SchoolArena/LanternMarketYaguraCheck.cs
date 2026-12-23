using Godot;
namespace Adventure;

public partial class LanternMarketYaguraCheck:Node3D
{
    static readonly Vector3 Center=new(-36,0,-92),Stamp=new(-36,0,-101);
    static void Need(bool ok,string why){if(!ok)throw new Exception("Lantern market: "+why);}
    async Task Frames(int n=5){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    async Task Retire(WorldArt w)
    {
        foreach(var p in w.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>())
        {p.Stop();p.Stream=null;}
        foreach(var p in w.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>())
        {p.Stop();p.Stream=null;}
        ulong began=Time.GetTicksMsec();int n=0;
        do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);n++;}
        while(n<4||Time.GetTicksMsec()-began<250);
        w.QueueFree();await Frames(6);
    }
    static StaticBody3D Block(WorldArt w)=>w.GetNode<StaticBody3D>("Block_0_-1");
    static string Shape(Shape3D? s)=>s switch{
        BoxShape3D b=>"box:"+b.Size,CylinderShape3D cy=>"cylinder:"+cy.Radius+":"+cy.Height,
        ConvexPolygonShape3D cv=>"convex:"+string.Join(";",cv.Points),
        ConcavePolygonShape3D cc=>"tri:"+string.Join(";",cc.GetFaces()),
        SphereShape3D sp=>"sphere:"+sp.Radius,_=>s?.GetClass().ToString()??"null"};
    static (Transform3D,string,bool)[] Shapes(WorldArt w)=>Block(w).GetChildren().OfType<CollisionShape3D>()
        .Select(n=>(n.Transform,Shape(n.Shape),n.Disabled)).ToArray();
    static int Parts(WorldArt w)=>Block(w).GetChildren().OfType<MultiMeshInstance3D>().Sum(n=>n.Multimesh.InstanceCount);
    static int Direct(WorldArt w)=>Block(w).GetChildren().OfType<MeshInstance3D>().Count();
    static (Vector3,Color,float,float)[] Lights(WorldArt w)=>Block(w).GetChildren().OfType<OmniLight3D>()
        .Select(n=>(n.Position,n.LightColor,n.LightEnergy,n.OmniRange)).ToArray();

    readonly record struct Hit(bool Found,Vector3 At,Vector3 Normal);
    Hit Ray(Vector3 a,Vector3 b)
    {
        using var q=PhysicsRayQueryParameters3D.Create(a,b,1);
        using var r=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return r.Count==0?default:new(true,r["position"].AsVector3(),r["normal"].AsVector3());
    }
    Hit[] Rays()
    {
        var hits=new List<Hit>();
        void Height(Vector3 p,float height,float top=4)
        {
            var h=Ray(p+Vector3.Up*top,p+Vector3.Down*2);
            Need(h.Found&&Mathf.Abs(h.At.Y-height)<.05f,$"actual old stage surface {p} =>{h.At}");
            hits.Add(h);
        }
        foreach(float z in new[]{-77f,-85f,-93f,-101f})Height(new(-36,0,z),0);
        Height(Center+new Vector3(-2.7f,0,-14),1.4f,5);Height(Center+new Vector3(2.7f,0,-14),1.4f,5);
        Height(Center+new Vector3(0,0,-14),4.2f,5);
        Height(Center+new Vector3(0,0,-14),5.995f,11);
        foreach(int z in new[]{-1,0,1})Height(new(-36,0,-111.5f+z),.7f+z*1.4f/3,4);
        Height(new(-36,0,-110.04f),1.4f-.04f*1.4f/3); // old slope meets old box deck
        Height(new(-36,0,-109.4f),1.4f);
        return hits.ToArray();
    }
    async Task<Vector3[]> Routes()
    {
        var cap=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        cap.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(cap);await Frames();var ends=new List<Vector3>();
        try
        {
            void Move(Vector3 p,Vector3 d,bool blocked)
            {
                cap.Position=p;cap.ResetPhysicsInterpolation();using var c=cap.MoveAndCollide(d);
                Need((c!=null)==blocked&&(blocked||cap.Position.DistanceTo(p+d)<.01f),
                    $"actual old stage/avenue route {p} {d} ->{cap.Position}");
                ends.Add(cap.Position);
            }
            Move(new(-36,.11f,-74),Vector3.Forward*23,false);
            Move(new(-36,.11f,-85),Vector3.Right*2,false);
            Move(new(-36,.11f,-85),Vector3.Left*2,false);
            Move(Stamp+Vector3.Up*.11f,Vector3.Forward*3,true); // original solid stage front
            // Begin below the original roof beam (underside 5.645m), with the 1.86m capsule clear.
            Move(new(-38.7f,3.5f,-106),Vector3.Down*3,true); // actual native stage floor
            Need(Mathf.Abs(cap.Position.Y-1.4f)<.08f,"actual native deck landing");
            Move(new(-36,.11f,-116),Vector3.Back*2.3f,false); // rear approach checked again by real ramp walk below
            cap.MotionMode=CharacterBody3D.MotionModeEnum.Grounded;cap.FloorSnapLength=.3f;
            cap.Position=new(-36,.11f,-114.2f);cap.ResetPhysicsInterpolation();
            for(int i=0;i<160&&cap.Position.Z< -109.4f;i++)
            {
                await Frames(1);cap.Velocity=new(0,-3,3);cap.MoveAndSlide();
            }
            Need(cap.IsOnFloor()&&cap.Position.Z>-110.2f&&Mathf.Abs(cap.Position.Y-1.4f)<.11f,
                $"actual continuous native ramp ascent to old deck-height seam {cap.Position}");
            Vector3 seam=cap.Position;ends.Add(seam);

            // The original slope reaches the flat box at z=-110; the native
            // capsule can stop on this seam. Cross it with the actual ordinary
            // jump launch/gravity constants (ActionCombat.Jump/FlightSpeed).
            // No teleport, clearance modification, or alternative collider.
            cap.Velocity=new(0,7,0);
            float peak=cap.Position.Y,dt=1f/Engine.PhysicsTicksPerSecond;bool airborne=false;
            for(int i=0;i<90;i++)
            {
                await Frames(1);
                cap.Velocity=new(0,cap.Velocity.Y-21*dt,cap.Position.Z<-108.9f?3:0);
                cap.MoveAndSlide();peak=Mathf.Max(peak,cap.Position.Y);
                airborne|=!cap.IsOnFloor();
                if(airborne&&cap.IsOnFloor()&&cap.Position.Z>=-109.2f)break;
            }
            Need(airborne&&peak>2.25f&&cap.IsOnFloor()&&cap.Position.Z>=-109.2f&&cap.Position.Z<-108.6f&&
                Mathf.Abs(cap.Position.Y-1.4f)<.08f,
                $"actual jump across old ramp/deck seam, peak={peak:F3}, landing={cap.Position}");
            GD.Print($"MARKET RAMP seam={seam}, real jump peak={peak:F3} landing={cap.Position}");
            ends.Add(cap.Position);return ends.ToArray();
        }
        finally{cap.QueueFree();await Frames();}
    }
    static MeshInstance3D Sculpt(WorldArt w)
    {
        var n=Block(w).GetNode<MeshInstance3D>("LanternMarketYagura");
        Need(n.Mesh is ArrayMesh a&&a.GetSurfaceCount()==1&&n.Position==Center&&
            n.MaterialOverride is StandardMaterial3D m&&m.VertexColorUseAsAlbedo,"actual one original market surface");
        using var ar=n.Mesh.SurfaceGetArrays(0);
        var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();var t=ar[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        var normals=ar[(int)Mesh.ArrayType.Normal].AsVector3Array();var c=ar[(int)Mesh.ArrayType.Color].AsColorArray();
        Need(v.Length==2034*3&&v.Length==t.Length&&v.Length==normals.Length&&v.Length==c.Length&&c.Distinct().Count()>14,
            $"actual art triangle/colors {v.Length/3}");
        for(int i=0;i<v.Length;i+=3)Need((v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(normals[i])<-.98f,
            "actual clockwise dimensional roof/drum winding");
        var roof=v.Where((p,i)=>t[i].X==0).ToArray();
        Need(roof.Length==192*3&&roof.Min(p=>p.Y)==5.97f&&roof.Max(p=>p.Y)==8.055f&&
            roof.Max(p=>Mathf.Abs(p.X))<=4.736f&&roof.Max(p=>Mathf.Abs(p.Z+14))<=4.736f&&
            t.Where(p=>p.X==1).Select(p=>p.Y).Distinct().Count()==36&&
            t.Where(p=>p.X==2).Select(p=>p.Y).Distinct().Count()==4,
            "actual continuous upturned ceramic roof, 36 seam tracks and four support brackets within old envelope");
        var curtains=v.Where((p,i)=>t[i].X==3).ToArray();
        Need(curtains.Length==282*3&&t.Where(p=>p.X==3).Select(p=>p.Y).Distinct().Count()==47&&
            curtains.Min(p=>p.Y)==.08f&&curtains.Max(p=>p.Y)==1.32f&&
            curtains.Where(p=>p.Z< -18).All(p=>Mathf.Abs(p.X)>.91f),
            "actual tailored stage skirt and visible original rear ramp opening");
        var drum=v.Where((p,i)=>t[i].X==4).ToArray();
        var hide=v.Where((p,i)=>t[i].X==5).ToArray();
        Need(drum.Length==480*3&&hide.Length==48*3&&hide.Max(p=>p.Z)>-12.93f&&hide.Min(p=>p.Z)<-15.07f&&
            drum.All(p=>new Vector2(p.X,p.Y-3).Length()<=1.221f)&&t.Where(p=>p.X==6).Select(p=>p.Y).Distinct().Count()==32,
            "actual curved barrel and two hide heads with 32 fitted rim tacks");
        return n;
    }
    public override async void _Ready()
    {
        bool prior=LanternMarketYaguraArt.Enabled;WorldArt? current=null;
        try
        {
            Need(prior==OS.GetCmdlineUserArgs().Contains("lantern-market-yagura"),"actual opt-in default off");
            LanternMarketYaguraArt.Enabled=false;
            var old=new WorldArt();current=old;AddChild(old);old.Build(0);old.Stream(Center,Vector3.Zero);await Frames(6);
            var shapes=Shapes(old);var lights=Lights(old);int parts=Parts(old),direct=Direct(old);
            Need(Block(old).GetNodeOrNull<Node3D>("LanternMarketYagura")==null&&lights.Length>=3,"actual old roof/drum and lantern site");
            var rays=Rays();var paths=await Routes();await Retire(old);current=null;
            LanternMarketYaguraArt.Enabled=true;
            var w=new WorldArt();current=w;AddChild(w);w.Build(0);LanternMarketYaguraArt.Enabled=false;w.Stream(Center,Vector3.Zero);await Frames(6);
            var art=Sculpt(w);
            Need(shapes.SequenceEqual(Shapes(w))&&lights.SequenceEqual(Lights(w))&&parts-Parts(w)==71&&Direct(w)==direct+1,
                $"actual same old ordered bodies/post/deck/ramp/drum, identical lamps and71 old pieces ->1 sculpture {parts-Parts(w)}");
            Need(rays.Zip(Rays()).All(p=>p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f)&&
                paths.Zip(await Routes()).All(p=>p.First.DistanceTo(p.Second)<.02f),
                "actual 13 physical rays and seven native routes including rear ascent and jump, eight endpoints");
            var mesh=art.Mesh;w.Stream(new(640,0,640),Vector3.Zero);await Frames(6);Need(!GodotObject.IsInstanceValid(art),"actual streamed market retired");
            w.Stream(Center,Vector3.Zero);await Frames(6);
            Need(Sculpt(w).Mesh==mesh&&shapes.SequenceEqual(Shapes(w))&&lights.SequenceEqual(Lights(w)),
                "actual original physical/lamp and cached art on revisit");
            await Retire(w);current=null;
            GD.Print("PASS LANTERN MARKET YAGURA actual 2034tri continuous roof, curtain and taiko, 71 old parts->1, 13 native rays/7 routes incl actual ramp ascent and jump, original lights/colliders. Story check separate.");
            GetTree().Quit();
        }
        catch(Exception ex){if(GodotObject.IsInstanceValid(current))await Retire(current!);GD.PushError(ex.ToString());GetTree().Quit(1);}
        finally{LanternMarketYaguraArt.Enabled=prior;}
    }
}
