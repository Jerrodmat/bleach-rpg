using Godot;
namespace Adventure;

public partial class IrisGardenArtCheck:Node3D
{
    static readonly Vector3 Center=new(-92,0,92);
    static void Need(bool ok,string why){if(!ok)throw new Exception(why);}
    async Task Frames(int n=5){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    async Task Retire(WorldArt owner)
    {
        foreach(var p in owner.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>())
        {p.Stop();p.Stream=null;}
        foreach(var p in owner.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>())
        {p.Stop();p.Stream=null;}
        ulong began=Time.GetTicksMsec();int n=0;
        do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);n++;}
        while(n<4||Time.GetTicksMsec()-began<250);
        owner.QueueFree();await Frames(6);
        Need(!GodotObject.IsInstanceValid(owner),"actual Iris Garden world retired");
    }
    static Vector3 P(float x,float y,float z)=>Center+new Vector3(x,y,z);
    readonly record struct Hit(bool Found,Vector3 At,Vector3 Normal);
    Hit Ray(Vector3 from,Vector3 to)
    {
        using var q=PhysicsRayQueryParameters3D.Create(from,to,1);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count==0?default:new(true,hit["position"].AsVector3(),hit["normal"].AsVector3());
    }
    Hit[] Rays()
    {
        var r=new List<Hit>();
        foreach(int i in new[]{-7,-5,-3,0,3,5,7})
            r.Add(Ray(P(-14+i*.77f,4,0),P(-14+i*.77f,-2,0)));
        r.Add(Ray(P(0,4,0),P(0,-2,0)));
        r.Add(Ray(P(1.88f,3,-11.6f),P(1.88f,-2,-11.6f)));
        r.Add(Ray(P(0,8,-15),P(0,0,-15)));
        r.Add(Ray(P(0,2,-11.8f),P(0,2,-16)));
        r.Add(Ray(P(-14,2,0),P(-14,2,2.3f)));
        r.Add(Ray(P(0,1,0),P(0,1,-10)));
        r.Add(Ray(P(0,10,0),P(0,10,-18)));
        return r.ToArray();
    }
    async Task<Vector3[]> Travel()
    {
        var cap=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        cap.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(cap);await Frames();var ends=new List<Vector3>();
        void Move(Vector3 p,Vector3 d,bool blocked,string label)
        {
            cap.GlobalPosition=p;cap.ResetPhysicsInterpolation();
            using var c=cap.MoveAndCollide(d);
            Need((c!=null)==blocked&&(blocked||cap.GlobalPosition.DistanceTo(p+d)<.008f),$"old actual garden {label}: {cap.GlobalPosition}");
            ends.Add(cap.GlobalPosition);
        }
        Move(P(0,.12f,0),Vector3.Forward*9,false,"central haven approach");
        Move(P(0,.12f,-9),Vector3.Back*9,false,"return from tea approach");
        Move(P(-17,1.70f,0),Vector3.Right*6,false,"clear bridge above original grade");
        foreach(int i in new[]{-5,0,5})Move(P(-14+i*.77f,4,0),Vector3.Down*6,true,"bridge landing grade");
        Move(P(1,1.2f,-11.9f),Vector3.Forward*4,true,"original solid pavilion facade");
        Move(P(0,10,0),Vector3.Forward*18,false,"existing aerial pavilion crossing");
        cap.QueueFree();await Frames();return ends.ToArray();
    }
    static string Shape(Shape3D? s)=>s switch
    {
        BoxShape3D b=>"box:"+b.Size,CylinderShape3D cy=>"cylinder:"+cy.Height+":"+cy.Radius,
        ConvexPolygonShape3D cv=>"convex:"+string.Join(";",cv.Points),
        ConcavePolygonShape3D cc=>"tri:"+string.Join(";",cc.GetFaces()),
        SphereShape3D a=>"sphere:"+a.Radius,CapsuleShape3D cp=>"capsule:"+cp.Height+":"+cp.Radius,
        _=>s?.GetClass().ToString()??"null"
    };
    static (Transform3D,string,bool)[] Shapes(StaticBody3D b)=>b.GetChildren().OfType<CollisionShape3D>()
        .Select(c=>(c.Transform,Shape(c.Shape),c.Disabled)).ToArray();
    static StaticBody3D Site(WorldArt w)=>w.GetNode<StaticBody3D>("Block_-1_1");
    static int Instances(StaticBody3D b)=>b.GetChildren().OfType<MultiMeshInstance3D>().Sum(m=>m.Multimesh.InstanceCount);
    static string Pond(StaticBody3D b)=>((ShaderMaterial)b.GetChildren().OfType<MeshInstance3D>().Single(m=>
        m.Position.IsEqualApprox(P(-14,.06f,0))&&m.MaterialOverride is ShaderMaterial s&&s.Shader.Code.Contains("float wave=")).MaterialOverride!).Shader.Code;
    static string[] Lighting(StaticBody3D b)=>b.FindChildren("*","OmniLight3D",true,false).OfType<OmniLight3D>()
        .Select(n=>$"{n.Transform}:{n.LightColor}:{n.LightEnergy}:{n.OmniRange}:{n.DistanceFadeBegin}:{n.DistanceFadeLength}").ToArray();
    static Node3D Tray(StaticBody3D b)=>b.GetNode<Node3D>("Homecoming");
    static (Vector3[] V,Vector3[] N,Color[] C,Vector2[] Tag) Data(Mesh mesh)
    {
        using var arr=mesh.SurfaceGetArrays(0);
        return (arr[(int)Mesh.ArrayType.Vertex].AsVector3Array(),arr[(int)Mesh.ArrayType.Normal].AsVector3Array(),
            arr[(int)Mesh.ArrayType.Color].AsColorArray(),arr[(int)Mesh.ArrayType.TexUV2].AsVector2Array());
    }
    static void Geometry(MeshInstance3D m,int triangles)
    {
        Need(m.Mesh is ArrayMesh a&&a.GetSurfaceCount()==1,"actual single authored surface "+m.Name);
        var data=Data(m.Mesh);
        Need(data.V.Length==triangles*3&&data.N.Length==data.V.Length&&data.C.Length==data.V.Length&&data.Tag.Length==data.V.Length,
            $"actual authored {m.Name} budget v={data.V.Length}; expected {triangles*3}");
        Need(data.N.All(n=>Mathf.Abs(n.Length()-1)<.01f)&&data.C.Distinct().Count()>1&&data.V.Distinct().Count()>24,
            "actual authored dimensional normals/colors "+m.Name);
        for(int i=0;i<data.V.Length;i+=3)
            Need((data.V[i+1]-data.V[i]).Cross(data.V[i+2]-data.V[i]).LengthSquared()>1e-10f,
                "unexpected degenerate native triangle "+m.Name);
    }
    static (MeshInstance3D Bridge,MeshInstance3D Pavilion,MeshInstance3D Dew) Inspect(WorldArt w)
    {
        var b=Site(w);var bridge=b.GetNode<MeshInstance3D>("IrisArchedBridge");
        var pavilion=b.GetNode<MeshInstance3D>("IrisTeaPavilion");var dew=Tray(b).GetNode<MeshInstance3D>("HomecomingDew");
        Geometry(bridge,1940);Geometry(pavilion,4956);Geometry(dew,240);
        Need(bridge.Position==Center&&pavilion.Position==Center&&
            bridge.MaterialOverride==pavilion.MaterialOverride&&dew.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off,
            "two same-world body draws and one shadowless memory draw");
        var br=Data(bridge.Mesh);var pa=Data(pavilion.Mesh);var de=Data(dew.Mesh);
        // Actual continuous curve geometry, old 17 centered plank rows,
        // two side rails, post silhouette and broad hip roof.
        Need(br.Tag.Where(t=>t.X==0).Select(t=>t.Y).Distinct().Count()==17&&
            br.Tag.Where(t=>t.X==1).Select(t=>t.Y).Distinct().Count()==2&&
            br.Tag.Where(t=>t.X==7).Select(t=>t.Y).Distinct().Count()==18,"paired bridge rails/planks/posts lost");
        var rail=br.V.Where((v,i)=>br.Tag[i].X==1).ToArray();
        Need(rail.Max(v=>v.Y)-rail.Min(v=>v.Y)>1.4f&&rail.All(v=>Mathf.Abs(v.Z)>1.41f),
            "actual arch silhouette and clear plank lane");
        Need(pa.V.Max(v=>v.Y)>6.23f&&pa.V.Where((v,i)=>pa.Tag[i].X==3).Select(v=>v.Y).Distinct().Count()>6&&
            pa.Tag.Where(t=>t.X==8).Select(t=>t.Y).Distinct().Count()==7&&
            pa.Tag.Where(t=>t.X==4).Select(t=>t.Y).Distinct().Count()==70,
            "hip roof facets, seven shoji frames and 70 tile ribs");
        var pair0=de.V.Where((v,i)=>de.Tag[i].Y==0).ToArray();var pair1=de.V.Where((v,i)=>de.Tag[i].Y==1).ToArray();
        Need(pair0.Length==360&&pair1.Length==360&&pair0.Max(v=>v.X)<pair1.Min(v=>v.X)&&
            pair0.Max(v=>v.Z)-pair0.Min(v=>v.Z)>7f&&pair1.Max(v=>v.Z)-pair1.Min(v=>v.Z)>6f,
            "actual two unequal separate homecoming tracks");
        return (bridge,pavilion,dew);
    }
    static void State(StaticBody3D b,bool earned,bool classic=false)
    {
        var tray=Tray(b);
        Need(tray.Visible==earned&&tray.GetChildren().OfType<MeshInstance3D>().Count(m=>m.Mesh is CylinderMesh)==2&&
            tray.GetChildren().OfType<MeshInstance3D>().Count(m=>m.Mesh is TorusMesh)==2,"old two cups visibility and geometry");
        if(!classic)Need(tray.GetNode<MeshInstance3D>("HomecomingDew").IsVisibleInTree()==earned,
            "same existing Homecoming visibility owns two dew tracks");
    }
    public override async void _Ready()
    {
        bool prior=IrisGardenArt.Enabled;
        try
        {
            var district=DistrictLife.All[0];var haven=district.Haven;
            Need(haven.Name=="Iris tea garden"&&haven.X==-92&&haven.Z==92&&haven.Radius==6&&
                district.Story=="The last transmission"&&district.Keeper=="Mio"&&district.Worker=="Daichi"&&
                FieldEffect.At(0,true,false,false).Healing==8,"actual original earned haven and story");
            IrisGardenArt.Enabled=false;
            var old=new WorldArt();AddChild(old);old.Build(0);old.Stream(Center,Vector3.Zero);await Frames(6);
            var block=Site(old);var shapes=Shapes(block);var lamp=Lighting(block);var pond=Pond(block);
            int parts=Instances(block);State(block,false,true);
            Need(block.GetNodeOrNull<Node3D>("IrisArchedBridge")==null,"literal old art branch");
            var rays=Rays();var walk=await Travel();
            Need(rays.Length==14&&rays.Take(12).All(r=>r.Found)&&!rays[12].Found&&!rays[13].Found&&
                rays[3].At.Y>1.4f&&rays[3].At.Y>rays[0].At.Y+.65f&&Mathf.Abs(rays[8].At.Y-.68f)<.03f&&
                Mathf.Abs(rays[9].At.Y-4.355f)<.03f,"actual original bridge crest, deck, roof, posts and clear route");
            await Retire(old);
            IrisGardenArt.Enabled=true;
            var w=new WorldArt();AddChild(w);w.Build(0);w.Stream(Center,Vector3.Zero);await Frames(6);
            var art=Inspect(w);block=Site(w);State(block,false);
            Need(shapes.SequenceEqual(Shapes(block))&&lamp.SequenceEqual(Lighting(block))&&pond==Pond(block)&&
                parts-Instances(block)==176&&district==DistrictLife.All[0],"exact physical original grade, veranda, roof and posts, unchanged pond/lights, 176 old parts replaced");
            Need(rays.Zip(Rays()).All(p=>p.First.Found==p.Second.Found&&(!p.First.Found||
                p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f))&&
                walk.Zip(await Travel()).All(p=>p.First.DistanceTo(p.Second)<.003f),"14 actual rays/8 capsule routes changed");
            var j=new Journey();j.Choose(1);
            Need(j.Realm==0&&!j.HasDeed(2)&&j.RecordDeed(0,2,true)==""&&
                j.RecordDeed(0,1,false)=="","actual old premature and non-peaceful deed rejection");
            Need(j.RecordDeed(0,0,true)!=""&&j.RecordDeed(0,1,true)!=""&&!j.HasDeed(2),"actual original station and rescue bits");
            w.TeaGardenMemory(j.HasDeed(2));State(block,false);
            int coins=j.Coins;
            Need(j.RecordDeed(0,2,true)!=""&&j.HasDeed(2)&&j.Coins==coins+25&&j.RecordDeed(0,2,true)==""&&j.Coins==coins+25,
                "actual original one-time homecoming completion and reward");
            w.TeaGardenMemory(j.HasDeed(2));State(block,true);
            var bridge=art.Bridge.Mesh;var pavilion=art.Pavilion.Mesh;var memory=art.Dew.Mesh;
            w.Stream(new(640,0,-640),Vector3.Zero);await Frames(6);
            Need(!GodotObject.IsInstanceValid(art.Bridge)&&!GodotObject.IsInstanceValid(art.Pavilion)&&!GodotObject.IsInstanceValid(art.Dew),
                "actual landmark nodes retire on stream");
            w.TeaGardenMemory(j.HasDeed(2));w.Stream(Center,Vector3.Zero);await Frames(6);
            var again=Inspect(w);State(Site(w),true);
            Need(again.Bridge.Mesh==bridge&&again.Pavilion.Mesh==pavilion&&again.Dew.Mesh==memory&&
                shapes.SequenceEqual(Shapes(Site(w))),"same immutable artwork and earned streamed state, no new collider");
            await Retire(w);
            var fresh=new WorldArt();AddChild(fresh);fresh.Build(0);fresh.Stream(Center,Vector3.Zero);await Frames(6);
            State(Site(fresh),false);await Retire(fresh);
            var restored=new WorldArt();restored.TeaGardenMemory(j.HasDeed(2));AddChild(restored);
            restored.Build(0);restored.Stream(Center,Vector3.Zero);await Frames(6);State(Site(restored),true);await Retire(restored);
            GD.Print("PASS IRIS GARDEN 176 old parts ->2 static surfaces +1 earned dew mesh; 14 actual rays/8 capsule routes and pond/lamp parity; actual original homecoming deed + one reward and independent streamed visibility. Native geometry/state only, not rendered pixels or actual field combat.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{IrisGardenArt.Enabled=prior;}
    }
}
