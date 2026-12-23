using Godot;
namespace Adventure;

public partial class PlatformStationArtCheck:Node3D
{
    static readonly Vector3 Clue=new(40.5f,0,-7.45f);
    static void Need(bool ok,string why){if(!ok)throw new Exception("Platform station: "+why);}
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
    static StaticBody3D Core(WorldArt w)=>w.GetNode<StaticBody3D>("Architecture");
    static AnimatableBody3D Train(WorldArt w)=>w.GetNode<AnimatableBody3D>("LocalExpress");
    static string Shape(Shape3D? s)=>s switch{
        BoxShape3D a=>"box:"+a.Size,CylinderShape3D a=>"cylinder:"+a.Radius+":"+a.Height,
        ConvexPolygonShape3D a=>"convex:"+string.Join(";",a.Points),ConcavePolygonShape3D a=>"tri:"+string.Join(";",a.GetFaces()),
        SphereShape3D a=>"sphere:"+a.Radius,_=>s?.GetClass().ToString()??"null"};
    static (Transform3D,string,bool)[] Shapes(Node3D n)=>n.GetChildren().OfType<CollisionShape3D>()
        .Select(c=>(c.Transform,Shape(c.Shape),c.Disabled)).ToArray();
    static int Parts(Node3D n)=>n.GetChildren().OfType<MultiMeshInstance3D>().Sum(m=>m.Multimesh.InstanceCount);
    static (Transform3D,string,int,float,int,Color,float)[] OldLabels(WorldArt w)
    {
        var labels=Core(w).GetChildren().OfType<Label3D>().Where(l=>l.Text=="K A R A K U R A    /    01")
            .OrderBy(l=>l.Position.X).ToArray();
        Need(labels.Length==2&&labels[0].Position.IsEqualApprox(new(44.55f,6.57f,0))&&
            labels[1].Position.IsEqualApprox(new(51.45f,6.57f,0))&&labels.All(l=>l.FontSize==58&&l.PixelSize==.011f&&
                l.VisibilityRangeEnd==94),"actual unchanged two 01 sign glyph owners and placement");
        return labels.Select(l=>(l.Transform,l.Text,l.FontSize,l.PixelSize,l.OutlineSize,l.Modulate,l.VisibilityRangeEnd)).ToArray();
    }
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
        foreach(var p in new[]{Clue,Clue+Vector3.Back*2,Clue+Vector3.Left,Clue+Vector3.Forward,Clue+Vector3.Right})
        {
            var h=Ray(p+Vector3.Up*3,p+Vector3.Down*2);
            Need(h.Found&&Mathf.Abs(h.At.Y)<.035f,"actual pedestrian clue ground");hits.Add(h);
        }
        foreach(float x in new[]{45.5f,48f,50.5f}){
            var h=Ray(new(x,11,0),new(x,-2,0));
            Need(h.Found&&Mathf.Abs(h.At.Y-6.975f)<.035f,"actual elevated viaduct deck");hits.Add(h);
        }
        var pier=Ray(new(44,1.2f,24),new(52,1.2f,24));
        Need(pier.Found&&Mathf.Abs(pier.At.X-46.825f)<.035f,"actual original solid rail pier");
        hits.Add(pier);return hits.ToArray();
    }
    async Task<Vector3[]> Cross()
    {
        var cap=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        cap.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(cap);await Frames();var ends=new List<Vector3>();
        try{
            void Move(Vector3 p,Vector3 d,bool blocked)
            {
                cap.Position=p;cap.ResetPhysicsInterpolation();using var c=cap.MoveAndCollide(d);
                Need((c!=null)==blocked&&(blocked||cap.Position.DistanceTo(p+d)<.01f),
                    $"actual station path {p} {d} =>{cap.Position}");
                ends.Add(cap.Position);
            }
            Move(Clue+Vector3.Back*3.4f+Vector3.Up*.11f,Vector3.Forward*3.4f,false);
            Move(Clue+Vector3.Up*.11f,Vector3.Right*2,false);
            Move(new(43,.11f,0),Vector3.Right*10,false);
            Move(new(48,10,0),Vector3.Down*5,true);
            Need(Mathf.Abs(cap.Position.Y-6.975f)<.08f,"actual native original viaduct landing");
            return ends.ToArray();
        }
        finally{cap.QueueFree();await Frames();}
    }
    async Task<Hit> Motion(WorldArt w)
    {
        var train=Train(w);w.TickTown(6,Vector3.Zero,false);await Frames(5);
        Need(train.Position.DistanceTo(new(48,7.14f,0))<.001f,"actual existing train timetable and owner");
        var h=Ray(new(48,13,0),new(48,6,0));
        Need(h.Found&&Mathf.Abs(h.At.Y-10.665f)<.06f,"actual original moving train collision body");
        w.TickTown(0,Vector3.Zero,false);await Frames(5);return h;
    }
    static void Sculpt(WorldArt w)
    {
        var a=Core(w).GetNode<MeshInstance3D>("PlatformStationSignWest");var b=Core(w).GetNode<MeshInstance3D>("PlatformStationSignEast");
        Need(a.Mesh==b.Mesh&&a.MaterialOverride==b.MaterialOverride&&a.Mesh is ArrayMesh&&a.Mesh.GetSurfaceCount()==1&&
            a.Position.IsEqualApprox(new(44.66f,6.42f,0))&&b.Position.IsEqualApprox(new(51.34f,6.42f,0))&&
            a.Basis.Z.DistanceTo(Vector3.Left)<.001f&&b.Basis.Z.DistanceTo(Vector3.Right)<.001f,
            "actual shared two sign frames on opposite original station faces");
        using var data=a.Mesh.SurfaceGetArrays(0);
        var v=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();var t=data[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        var n=data[(int)Mesh.ArrayType.Normal].AsVector3Array();
        Need(v.Length==76*3&&v.Length==t.Length&&v.Length==n.Length&&v.Min(p=>p.X)==-4.5f&&v.Max(p=>p.X)==4.5f&&
            v.Where((p,i)=>t[i].X==0).Max(p=>p.Z)<.081f&&v.Where((p,i)=>t[i].X==1).Max(p=>p.Z)>.159f,
            $"actual 9m sign, recessed text face and original stripe {v.Length/3} triangles");
        for(int i=0;i<v.Length;i+=3)Need((v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(n[i])<-.98f,"actual dimensional sign normals");
    }
    public override async void _Ready()
    {
        bool prior=PlatformClueArt.Enabled;WorldArt? current=null;
        try
        {
            Need(prior==OS.GetCmdlineUserArgs().Contains("platform-clue-kit"),"actual literal opt-in");
            PlatformClueArt.Enabled=false;
            var old=new WorldArt();current=old;AddChild(old);old.Build(0);await Frames(6);
            var physical=Shapes(Core(old));var train=Shapes(Train(old));var label=OldLabels(old);
            int parts=Parts(Core(old)),trainParts=Parts(Train(old));int direct=Core(old).GetChildren().OfType<MeshInstance3D>().Count();
            int lights=old.FindChildren("*","",true,false).OfType<Light3D>().Count();
            Need(Core(old).GetNodeOrNull<Node3D>("PlatformStationSignWest")==null,"actual legacy signage branch");
            var rays=Rays();var crosses=await Cross();var motion=await Motion(old);await Retire(old);current=null;
            PlatformClueArt.Enabled=true;var w=new WorldArt();current=w;AddChild(w);w.Build(0);await Frames(6);
            PlatformClueArt.Enabled=false;Need(w.PlatformClueKit,"actual world capture");Sculpt(w);
            Need(physical.SequenceEqual(Shapes(Core(w)))&&train.SequenceEqual(Shapes(Train(w)))&&
                label.SequenceEqual(OldLabels(w))&&parts-Parts(Core(w))==4&&Parts(Train(w))==trainParts&&
                Core(w).GetChildren().OfType<MeshInstance3D>().Count()==direct+2&&
                lights==w.FindChildren("*","",true,false).OfType<Light3D>().Count(),
                $"actual static rail/train collision+labels+lights parity, four old pieces -> two surfaces: {parts-Parts(Core(w))}");
            Need(rays.Zip(Rays()).All(p=>p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f)&&
                crosses.Zip(await Cross()).All(p=>p.First.DistanceTo(p.Second)<.003f),"actual 9 static rays and 4 physical capsule moves");
            var now=await Motion(w);Need(motion.At.DistanceTo(now.At)<.003f&&motion.Normal.DistanceTo(now.Normal)<.003f,
                "actual original moving train live physics ray");
            await Retire(w);current=null;
            GD.Print("PASS PLATFORM STATION ART two shared 76tri frames, exact 01 glyphs, native nine static rays/four capsule paths+live train ray, no light/collider change. Actual puzzle and ending separate PlatformWayfindingCheck.");
            GetTree().Quit();
        }
        catch(Exception ex){if(GodotObject.IsInstanceValid(current))await Retire(current!);GD.PushError(ex.ToString());GetTree().Quit(1);}
        finally{PlatformClueArt.Enabled=prior;}
    }
}
