using Godot;
namespace Adventure;

public partial class HillRelayDishArtCheck:Node3D
{
    static readonly Vector3 Launch=new(92,0,-158.2f),Deck=new(92.85f,35.845f,-179.5f),Lot=new(92,0,-164);
    static readonly Vector3 Pivot=new(92,18.7f,-180.4f);
    static void Need(bool ok,string why){if(!ok)throw new Exception("Hill relay dish: "+why);}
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
    static StaticBody3D Block(WorldArt w)=>w.GetNode<StaticBody3D>("Block_1_-1");
    static Node3D Rotor(WorldArt w)=>Block(w).GetNode<Node3D>("Relay array");
    static string Shape(Shape3D? s)=>s switch{
        BoxShape3D box=>"box:"+box.Size,CylinderShape3D cy=>"cylinder:"+cy.Radius+":"+cy.Height,
        ConvexPolygonShape3D cv=>"convex:"+string.Join(";",cv.Points),
        ConcavePolygonShape3D cc=>"tri:"+string.Join(";",cc.GetFaces()),
        SphereShape3D sp=>"sphere:"+sp.Radius,_=>s?.GetClass().ToString()??"null"};
    static (Transform3D,string,bool)[] Shapes(WorldArt w)=>Block(w).GetChildren().OfType<CollisionShape3D>()
        .Select(n=>(n.Transform,Shape(n.Shape),n.Disabled)).ToArray();
    static int Parts(WorldArt w)=>Block(w).GetChildren().OfType<MultiMeshInstance3D>().Sum(n=>n.Multimesh.InstanceCount);
    static int Lights(WorldArt w)=>Block(w).FindChildren("*","",true,false).OfType<Light3D>().Count();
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
        void Ground(Vector3 p,float y,float start=5)
        {
            var hit=Ray(p+Vector3.Up*start,p+Vector3.Down*2);
            Need(hit.Found&&Mathf.Abs(hit.At.Y-y)<.035f,$"actual original tower physical ray {p} =>{hit.At}, wanted {y}");
            hits.Add(hit);
        }
        Ground(Launch,0);Ground(Lot,0);
        foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
            Ground(Lot+new Vector3(x*7.3f,0,-16.4f+z*7.3f),1.48f);
        Ground(Deck,Deck.Y,3);
        Ground(Deck+Vector3.Left*1.4f,Deck.Y,3);Ground(Deck+Vector3.Forward*.8f,Deck.Y,3);
        Ground(new(92,14f,-180.4f),15.905f,6);
        Ground(new(73,0,-170),5.385f,8);
        return hits.ToArray();
    }
    async Task<Vector3[]> Routes()
    {
        var cap=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        cap.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(cap);await Frames();var ends=new List<Vector3>();
        try
        {
            void Move(Vector3 p,Vector3 d,bool blocked,string label)
            {
                cap.Position=p;cap.ResetPhysicsInterpolation();using var c=cap.MoveAndCollide(d);
                Need((c!=null)==blocked&&(blocked||cap.Position.DistanceTo(p+d)<.008f),
                    $"actual {label} physical path {cap.Position}");
                ends.Add(cap.Position);
            }
            Move(Launch+Vector3.Back*3.4f+Vector3.Up*.11f,Vector3.Forward*3.4f,false,"ground approach");
            Move(Launch+Vector3.Up*.11f,Vector3.Up*40,false,"clear original vertical ascent lane");
            Move(new(Launch.X,40,Launch.Z),new Vector3(Deck.X-Launch.X,0,Deck.Z-Launch.Z),false,"clear original high approach");
            Move(Deck+Vector3.Up*4.4f,Vector3.Down*7,true,"actual upper roof");
            Need(Mathf.Abs(cap.Position.Y-Deck.Y)<.08f,"native exact existing deck landing height");
            return ends.ToArray();
        }
        finally{cap.QueueFree();await Frames();}
    }
    static void Motion(WorldArt world,Node3D pivot)
    {
        foreach(float t in new[]{0f,1.3f,3.2f,7.1f})
        {
            world.TickTown(t,Launch,false);
            var wanted=new Basis(Vector3.Up,.74f*t);
            Need(pivot.Position.DistanceTo(Pivot)<.001f&&pivot.Basis.X.DistanceTo(wanted.X)<.001f&&
                pivot.Basis.Z.DistanceTo(wanted.Z)<.001f,"actual existing rotating mechanism, same pivot and phase");
        }
    }
    static (Vector3[] V,Vector2[] Tags) Native(MeshInstance3D n,int tris)
    {
        Need(n.Mesh is ArrayMesh a&&a.GetSurfaceCount()==1,"actual single surface "+n.Name);
        using var ar=n.Mesh.SurfaceGetArrays(0);
        var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var tags=ar[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        var normals=ar[(int)Mesh.ArrayType.Normal].AsVector3Array();
        Need(v.Length==tris*3&&v.Length==tags.Length&&v.Length==normals.Length,$"actual triangle budget {n.Name}: {v.Length/3}");
        for(int i=0;i<v.Length;i+=3)Need((v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(normals[i])<-.98f,
            "actual clockwise dimensional face winding");
        return(v,tags);
    }
    static (MeshInstance3D Metal,MeshInstance3D Feed) Inspect(WorldArt w,bool restored)
    {
        var p=Rotor(w);
        var metal=p.GetNode<MeshInstance3D>("HillRelayDishMetal");var feed=p.GetNode<MeshInstance3D>("HillRelaySignalFeed");
        Need(p.GetChildCount()==2&&p.Position.DistanceTo(Pivot)<.001f&&metal.Position==Vector3.Zero&&feed.Position==Vector3.Zero&&
            metal.VisibilityRangeEnd==142&&feed.VisibilityRangeEnd==142&&
            feed.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off&&p.FindChildren("*","CollisionShape3D",true,false).Count==0&&
            p.FindChildren("*","",true,false).OfType<Light3D>().Count()==0,
            "actual five old rotor boxes become two shared attached surfaces; no new physical/light owner");
        var m=Native(metal,1212);var f=Native(feed,96);
        for(int i=0;i<2;i++){
            int s=i==0?-1:1;
            var bowl=m.V.Where((q,k)=>m.Tags[k]==new Vector2(1,i)).ToArray();
            var rear=m.V.Where((q,k)=>m.Tags[k]==new Vector2(2,i)).ToArray();
            var ribs=m.V.Where((q,k)=>m.Tags[k]==new Vector2(4,i)).ToArray();
            float R(Vector3 q)=>new Vector2(q.Y,q.Z).Length();
            Need(bowl.Length==168*3&&rear.Length==168*3&&ribs.Length==132*3&&
                bowl.Where(q=>R(q)<.01f).All(q=>Mathf.Abs(q.X*s-5.54f)<.001f)&&
                bowl.Where(q=>R(q)>1.23f).All(q=>Mathf.Abs(q.X*s-6.08f)<.002f)&&
                bowl.Max(R)>1.23f&&rear.Min(q=>q.X*s)<5.47f&&
                rear.All(q=>q.X*s<=6.01f),"actual hollow curved depth/rear reinforcement, not flat board");
            var glass=f.V.Where((q,k)=>f.Tags[k].Y==i).ToArray();
            Need(glass.Length==48*3&&glass.All(q=>Mathf.Abs(q.X*s-6.461f)<.001f)&&glass.Max(R)>.30f,
                "actual attached two feed lenses within old span");
        }
        Need(m.V.All(q=>Mathf.Abs(q.X)<6.5f)&&f.V.All(q=>Mathf.Abs(q.X)<6.5f),
            "actual 13m old rotor span");
        Need(feed.MaterialOverride is StandardMaterial3D status&&status.EmissionEnabled==restored&&
            status.AlbedoColor.IsEqualApprox(restored?HillRelayDishArt.Restored:HillRelayDishArt.Dormant),
            "actual feed material reflects current existing relay status");
        return(metal,feed);
    }
    public override async void _Ready()
    {
        bool prior=HillRelayDishArt.Enabled;WorldArt? current=null;
        try
        {
            Need(prior==OS.GetCmdlineUserArgs().Contains("hill-relay-dish"),"literal opt-in, production legacy");
            HillRelayDishArt.Enabled=false;var old=new WorldArt();current=old;AddChild(old);old.Build(0);old.Stream(Launch,Vector3.Zero);await Frames(6);
            var physical=Shapes(old);int parts=Parts(old),lights=Lights(old);
            Need(Rotor(old).GetChildCount()==5&&Rotor(old).GetNodeOrNull<Node3D>("HillRelaySignalFeed")==null,
                "actual old five box mechanism");
            Motion(old,Rotor(old));var rays=Rays();var paths=await Routes();await Retire(old);current=null;
            HillRelayDishArt.Enabled=true;var w=new WorldArt();current=w;AddChild(w);w.Build(0);
            HillRelayDishArt.Enabled=false;w.Stream(Launch,Vector3.Zero);await Frames(6);
            var model=Inspect(w,false);Motion(w,Rotor(w));
            Need(physical.SequenceEqual(Shapes(w))&&parts==Parts(w)&&lights==Lights(w)&&
                rays.Zip(Rays()).All(p=>p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f)&&
                paths.Zip(await Routes()).All(p=>p.First.DistanceTo(p.Second)<.003f),
                "actual original static tower, collision order, lights, 11 rays and 4 physics traversals");
            // Presentation adapter unit control only: authentic full flight
            // authority is separately exercised by SkylineRelayCheck.
            w.SetHillRelayRestored(true);Inspect(w,true);
            var material=model.Feed.MaterialOverride;var mesh=model.Metal.Mesh;var lenses=model.Feed.Mesh;
            w.Stream(new(640,0,640),Vector3.Zero);await Frames(6);Need(!GodotObject.IsInstanceValid(model.Metal),"actual streamed rotor retired");
            w.Stream(Launch,Vector3.Zero);await Frames(6);
            var revived=Inspect(w,true);Need(revived.Metal.Mesh==mesh&&revived.Feed.Mesh==lenses&&revived.Feed.MaterialOverride!=material&&
                physical.SequenceEqual(Shapes(w)),"actual cached meshes, separate restored material owner and native tower after revisit");
            w.SetHillRelayRestored(false);Inspect(w,false);await Retire(w);current=null;
            GD.Print("PASS HILL RELAY DISH actual five boxes -> two 1212+96tri curved receivers, original motion phase, 11 native rays/4 physical routes, stream/material state. Actual story proof separate SkylineRelayCheck.");
            GetTree().Quit();
        }
        catch(Exception ex){if(GodotObject.IsInstanceValid(current))await Retire(current!);GD.PushError(ex.ToString());GetTree().Quit(1);}
        finally{HillRelayDishArt.Enabled=prior;}
    }
}
