using Godot;
namespace Adventure;

// QA-only adapter calls the exact production dress and number switch. No
// new runtime authority or direct writes to the Journey's private bit.
public partial class Expedition
{
    internal static (Node3D Root,Node3D Number,Node3D Unlit,Node3D Thread,Node3D Sight,
        Node3D Petal,Node3D DrySeat,Action<Journey> Refresh) NativePitchArtDress(Node3D block)
    {
        var p=DressPitchPark(block);
        return (p.Root,p.Number,p.Unlit,p.Thread,p.Sight,p.Petal,p.DrySeat,j=>SetPitchNumber(p,j.SevenLit));
    }
}
public partial class RiversidePitchArtCheck:Node3D
{
    static readonly Vector3 Center=new(164,0,-36),Seven=new(158.86f,5.22f,-57.53f),Mitt=new(151,.73f,-52.92f);
    static void Need(bool yes,string why){if(!yes)throw new Exception(why);}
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
        Need(!GodotObject.IsInstanceValid(owner),"fixture world retirement");
    }
    static Vector3 P(float x,float y,float z)=>Center+new Vector3(x,y,z);
    readonly record struct Hit(bool Found,Vector3 At,Vector3 Normal);
    Hit Ray(Vector3 a,Vector3 b)
    {
        using var q=PhysicsRayQueryParameters3D.Create(a,b,1);
        using var result=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return result.Count==0?default:new(true,result["position"].AsVector3(),result["normal"].AsVector3());
    }
    Hit[] Rays()=>new[]{
        Ray(P(0,4,3),P(0,-2,3)),Ray(P(0,4,16),P(0,-2,16)),
        Ray(P(-13,4,3),P(-13,-2,3)),Ray(P(13,4,3),P(13,-2,3)),
        Ray(P(-13,3,-17),P(-13,-2,-17)),
        Ray(P(-5.14f,5.22f,-19.5f),P(-5.14f,5.22f,-23)),
        Ray(P(0,1.2f,-18),P(0,1.2f,-23)),
        Ray(P(-16,10,-19),P(-16,10,-23)),Ray(P(16,10,-19),P(16,10,-23)),
        Ray(P(-13,1.2f,-11),P(-13,1.2f,-16.1f)),Ray(P(0,8,0),P(0,8,-24))};
    async Task<Vector3[]> Travel()
    {
        var cap=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        cap.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(cap);await Frames();var ends=new List<Vector3>();
        void Move(Vector3 p,Vector3 d,bool blocked,string label)
        {
            cap.GlobalPosition=p;cap.ResetPhysicsInterpolation();using var contact=cap.MoveAndCollide(d);
            Need((contact!=null)==blocked&&(blocked||cap.GlobalPosition.DistanceTo(p+d)<.008f),$"actual old park {label}: {cap.GlobalPosition}");
            ends.Add(cap.GlobalPosition);
        }
        Move(P(0,.12f,16),Vector3.Forward*13,false,"home plate to mound");
        Move(P(0,.12f,3),Vector3.Back*13,false,"mound to home");
        Move(P(-13,.12f,-12),Vector3.Forward*4,false,"left field bench approach");
        Move(P(-13,.12f,-15.8f),Vector3.Forward*3,true,"old physical bench seat");
        Move(P(0,3,-19),Vector3.Forward*5,true,"old scoreboard solid face");
        Move(P(0,.12f,-18),Vector3.Forward*5,true,"old outfield wall");
        Move(P(0,8,0),Vector3.Forward*24,false,"clear sky over score");
        cap.QueueFree();await Frames();return ends.ToArray();
    }
    static string Shape(Shape3D? s)=>s switch
    {
        BoxShape3D b=>"box:"+b.Size,CylinderShape3D cy=>"cylinder:"+cy.Height+":"+cy.Radius,
        ConvexPolygonShape3D cv=>"convex:"+string.Join(";",cv.Points),ConcavePolygonShape3D cc=>"tri:"+string.Join(";",cc.GetFaces()),
        SphereShape3D a=>"sphere:"+a.Radius,_=>s?.GetClass().ToString()??"null"
    };
    static (Transform3D,string,bool)[] Shapes(StaticBody3D b)=>b.GetChildren().OfType<CollisionShape3D>()
        .Select(c=>(c.Transform,Shape(c.Shape),c.Disabled)).ToArray();
    static StaticBody3D Site(WorldArt w)=>w.GetNode<StaticBody3D>("Block_1_0");
    static int Parts(StaticBody3D b)=>b.GetChildren().OfType<MultiMeshInstance3D>().Sum(m=>m.Multimesh.InstanceCount);
    static string[] Lighting(StaticBody3D b)=>b.FindChildren("*","OmniLight3D",true,false).OfType<OmniLight3D>()
        .Select(n=>$"{n.Transform}:{n.LightColor}:{n.LightEnergy}:{n.OmniRange}").ToArray();
    static (Vector3[] V,Vector3[] N,Color[] C,Vector2[] T) Data(Mesh m)
    {
        using var a=m.SurfaceGetArrays(0);
        return(a[(int)Mesh.ArrayType.Vertex].AsVector3Array(),a[(int)Mesh.ArrayType.Normal].AsVector3Array(),
            a[(int)Mesh.ArrayType.Color].AsColorArray(),a[(int)Mesh.ArrayType.TexUV2].AsVector2Array());
    }
    static int Geometry(MeshInstance3D n,int low,int high)
    {
        Need(n.Mesh is ArrayMesh a&&a.GetSurfaceCount()==1,"one actual original surface: "+n.Name);
        var v=Data(n.Mesh);int tris=v.V.Length/3;
        Need(tris>=low&&tris<=high&&v.V.Length==tris*3&&v.N.Length==v.V.Length&&v.C.Length==v.V.Length&&v.T.Length==v.V.Length,
            $"native {n.Name} triangle budget {tris}");
        Need(v.N.All(x=>Mathf.Abs(x.Length()-1)<.01f),"actual normals, "+n.Name);
        for(int i=0;i<v.V.Length;i+=3)Need((v.V[i+1]-v.V[i]).Cross(v.V[i+2]-v.V[i]).LengthSquared()>1e-10f,
            "nondegenerate actual submitted geometry "+n.Name);
        return tris;
    }
    static void State(Node3D number,Node3D unlit,bool earned)
    {
        Need(number.Visible==earned&&unlit.Visible!=earned&&number.IsVisibleInTree()==earned&&unlit.IsVisibleInTree()!=earned,
            "actual existing mutually exclusive scoreboard owners "+earned);
    }
    static (Vector3,Vector3,bool,string)[] Layout(Node3D p)=>p.GetChildren().OfType<Node3D>()
        .Select(n=>(n.Position,n.Rotation,n.Visible,n.GetClass().ToString())).ToArray();
    public override async void _Ready()
    {
        bool prior=RiversidePitchArt.Enabled;
        try
        {
            var journey=new Journey();journey.Choose(4);
            Need(journey.AtPitchRally&&!journey.SevenLit&&!journey.CallFromStands(PitchSeat.Middle),
                "actual original early story guard");
            RiversidePitchArt.Enabled=false;
            var old=new WorldArt();AddChild(old);old.Build(0);old.Stream(Center,Vector3.Zero);await Frames(6);
            var b=Site(old);var shapes=Shapes(b);int parts=Parts(b);var lights=Lighting(b);
            var classic=Expedition.NativePitchArtDress(b);classic.Refresh(journey);State(classic.Number,classic.Unlit,false);
            Need(classic.Number.GetChildCount()==2&&classic.Unlit.GetChildCount()==2&&
                b.GetNodeOrNull<Node3D>("RiversideScoreboardArt")==null,"literal original body/digit branch");
            var thread=Layout(classic.Thread);var sight=Layout(classic.Sight);
            var petal=classic.Petal.Position;var dry=classic.DrySeat.Position;
            var rays=Rays();var moves=await Travel();
            Need(rays.Length==11&&rays.Take(9).All(h=>h.Found)&&rays.Skip(9).All(h=>!h.Found)&&
                Mathf.Abs(rays[4].At.Y-.625f)<.04f&&Mathf.Abs(rays[5].At.Z-(-57.745f))<.05f,
                "actual old field, score, seat and overhead geometry");
            await Retire(old);

            RiversidePitchArt.Enabled=true;
            var w=new WorldArt();AddChild(w);w.Build(0);w.Stream(Center,Vector3.Zero);await Frames(6);
            b=Site(w);var art=Expedition.NativePitchArtDress(b);art.Refresh(journey);State(art.Number,art.Unlit,false);
            var board=b.GetNode<MeshInstance3D>("RiversideScoreboardArt");
            var glove=art.Root.GetNode<MeshInstance3D>("RiversideKeepsakeArt");
            var on=art.Number.GetNode<MeshInstance3D>("RiversideSevenGlyph");
            var off=art.Unlit.GetNode<MeshInstance3D>("RiversideSevenGlyph");
            int bt=Geometry(board,1122,1122),gt=Geometry(glove,874,874),st=Geometry(on,24,24);
            Need(board.Position==Center&&glove.Position==Mitt&&on.Position==Seven&&off.Position==Seven&&
                on.Mesh==off.Mesh&&on.MaterialOverride is StandardMaterial3D am&&am.EmissionEnabled&&
                off.MaterialOverride is StandardMaterial3D cm&&!cm.EmissionEnabled&&
                on.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off&&glove.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off,
                "actual original scoreboard/glove/sight anchors and same old lit/unlit materials");
            var bd=Data(board.Mesh);var gd=Data(glove.Mesh);var sd=Data(on.Mesh);
            Need(bd.T.Where(t=>t.X==5).Select(t=>t.Y).Distinct().Count()==9&&
                bd.T.Where(t=>t.X==6).Select(t=>t.Y).Distinct().Count()==9&&
                bd.V.Max(v=>v.Y)>7.63f&&bd.C.Distinct().Count()>4,
                "actual nine dimensional inning cells/numerals and board header");
            Need(gd.T.Where(t=>t.X==3).Select(t=>t.Y).Distinct().Count()==5&&gd.T.Count(t=>t.X==4)>150&&
                gd.C.Distinct().Count()>6&&gd.V.Max(v=>v.Z)>.21f&&
                sd.V.Max(v=>v.Y)-sd.V.Min(v=>v.Y)>1.9f,
                "actual curved five fingers, recessed leather and edge stitching, full 7 silhouette");
            Need(shapes.SequenceEqual(Shapes(b))&&parts-Parts(b)==30&&lights.SequenceEqual(Lighting(b))&&
                thread.SequenceEqual(Layout(art.Thread))&&sight.SequenceEqual(Layout(art.Sight))&&
                petal==art.Petal.Position&&dry==art.DrySeat.Position,"same original physics/lights, only 30 board parts replaced, Q thread/sight/rain/petal unchanged");
            Need(rays.Zip(Rays()).All(p=>p.First.Found==p.Second.Found&&(!p.First.Found||
                p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f))&&
                moves.Zip(await Travel()).All(p=>p.First.DistanceTo(p.Second)<.003f),"actual old/new 11 rays and seven capsules");
            int coins=journey.Coins;var main=(journey.Cleared,journey.StoryChapter,journey.Kills);
            foreach(int i in new[]{0,1,2})
            {
                Need(!journey.CallFromStands(PitchSeat.Middle)&&journey.VisitTownSite(i)!=""&&journey.VisitTownSite(i)=="",
                    "actual original stamp ordering and no duplicate reward");
                art.Refresh(journey);State(art.Number,art.Unlit,false);
            }
            Need(journey.Coins==coins+10&&journey.CanCallFromStands&&!journey.CallFromStands(PitchSeat.Left)&&
                !journey.CallFromStands(PitchSeat.Right)&&!journey.SevenLit,"actual wrong seat still rejected");
            art.Refresh(journey);State(art.Number,art.Unlit,false);
            Need(journey.CallFromStands(PitchSeat.Middle)&&journey.SevenLit&&!journey.CallFromStands(PitchSeat.Middle)&&
                journey.Coins==coins+10&&main==(journey.Cleared,journey.StoryChapter,journey.Kills),
                "actual correct middle seat earns original persistent number only");
            art.Refresh(journey);State(art.Number,art.Unlit,true);
            var bm=board.Mesh;var gm=glove.Mesh;var sm=on.Mesh;
            w.Stream(new(-640,0,-640),Vector3.Zero);await Frames(6);
            Need(!GodotObject.IsInstanceValid(board)&&!GodotObject.IsInstanceValid(art.Root),"actual world and story art stream ownership");
            w.Stream(Center,Vector3.Zero);await Frames(6);b=Site(w);
            var again=Expedition.NativePitchArtDress(b);again.Refresh(journey);State(again.Number,again.Unlit,true);
            Need(b.GetNode<MeshInstance3D>("RiversideScoreboardArt").Mesh==bm&&
                again.Root.GetNode<MeshInstance3D>("RiversideKeepsakeArt").Mesh==gm&&
                again.Number.GetNode<MeshInstance3D>("RiversideSevenGlyph").Mesh==sm&&
                shapes.SequenceEqual(Shapes(b)),"same immutable native geometry after earned revisit");
            var fresh=new Journey();fresh.Choose(4);again.Refresh(fresh);State(again.Number,again.Unlit,false);
            again.Refresh(journey);State(again.Number,again.Unlit,true);
            await Retire(w);
            GD.Print($"PASS RIVERSIDE PITCH actual board={bt} keepsake={gt} glyph={st} triangles; 30 old static parts ->1, 11 rays/7 capsules, actual stamp/wrong-seat/correct existing SevenLit + exact reward, same production owner switch and stream retirement; no raster or full interactive quest claim.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{RiversidePitchArt.Enabled=prior;}
    }
}
