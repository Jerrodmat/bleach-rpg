using Godot;
using System.IO;
namespace Adventure;

public partial class WorldArt
{
    // QA-only partial observers; actual source choices and the existing
    // primitive batch payload just before the real Flush. No renderer
    // readback claim; compiled away when this fixture is not included.
    internal (float Height,string Tone)[] SpringQaSeeds{get;private set;}=[];
    internal (Transform3D Pose,Color Tint)[][] SpringQaBatch{get;private set;}=[];
    partial void SpringSeedForQa(int index,float height,string tone)
    {
        if(index==0)SpringQaSeeds=new (float,string)[19];
        SpringQaSeeds[index]=(height,tone);
    }
    partial void SpringBlockForQa(Vector2I key,List<(Transform3D Pose,Color Tint)>[] groups)
    {if(key==Vector2I.Left)SpringQaBatch=groups.Select(g=>g.ToArray()).ToArray();}
}

public partial class SpringBasinArtCheck:Node3D
{
    static readonly Vector3 Center=new(-95,0,33);
    static Vector3 P(float x,float y,float z)=>Center+new Vector3(x,y,z);
    static void Need(bool ok,string why){if(!ok)throw new Exception("Fourth Division Spring: "+why);}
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
    static string Shape(Shape3D? shape)=>shape switch{
        BoxShape3D b=>"box:"+b.Size,CylinderShape3D c=>"cylinder:"+c.Radius+":"+c.Height,
        ConcavePolygonShape3D c=>"faces:"+string.Join(";",c.GetFaces()),ConvexPolygonShape3D c=>"points:"+string.Join(";",c.Points),
        SphereShape3D s=>"sphere:"+s.Radius,_=>shape?.GetClass().ToString()??"null"};
    static (Transform3D,string,bool)[] Shapes(WorldArt w)
    {
        var site=Site(w);var c=site.GetChildren().OfType<CollisionShape3D>().Single(n=>n.Position==P(0,.22f,-8.74f)&&
            n.Shape is BoxShape3D b&&b.Size==new Vector3(16,.44f,5.98f));
        Need(!c.Disabled,"actual exact original basin support");return site.GetChildren().OfType<CollisionShape3D>()
            .Select(n=>(n.Transform,Shape(n.Shape),n.Disabled)).ToArray();
    }
    static string Water(WorldArt w)
    {
        var n=Site(w).GetChildren().OfType<MeshInstance3D>().Single(n=>n.Position==P(0,.48f,-8.74f)&&
            n.Mesh is PlaneMesh plane&&plane.Size==new Vector2(15.5f,5.42f));
        Need(n.Mesh is PlaneMesh p&&p.Material is ShaderMaterial sh&&sh.Shader.Code.Contains("for(int i=0;i<4;i++)"),
            "actual original koi water owner and four source fish");
        return ((ShaderMaterial)((PlaneMesh)n.Mesh).Material).Shader.Code;
    }
    static (Transform3D,Color,float,float)[] Lamps(WorldArt w)=>Site(w).GetChildren().OfType<OmniLight3D>()
        .Select(n=>(n.Transform,n.LightColor,n.LightEnergy,n.OmniRange)).ToArray();
    static int Parts(WorldArt w)=>Site(w).GetChildren().OfType<MultiMeshInstance3D>().Sum(n=>n.Multimesh.InstanceCount);
    static int Direct(WorldArt w)=>Site(w).GetChildren().OfType<MeshInstance3D>().Count();
    static void Batch((Transform3D Pose,Color Tint)[][] old,(Transform3D Pose,Color Tint)[][] now)
    {
        Need(old.Length==10&&now.Length==10,"actual block primitive submissions");
        for(int i=0;i<10;i++)
        {
            int wanted=i switch{0=>3,1=>8,3=>19,_=>0};int at=0,omit=0;
            foreach(var p in old[i]){if(at<now[i].Length&&p==now[i][at])at++;else omit++;}
            Need(at==now[i].Length&&omit==wanted&&old[i].Length-now[i].Length==wanted,
                $"actual unchanged ordered source primitive poses/colors for old surrounding architecture/seed stream group{i}, omitted {omit}");
        }
    }
    readonly record struct Hit(Vector3 At,Vector3 Normal);
    Hit[] Rays()
    {
        var hits=new List<Hit>();
        void Surface(Vector3 p,float y)
        {
            using var q=PhysicsRayQueryParameters3D.Create(p+Vector3.Up*4,p+Vector3.Down*2,1);
            using var h=GetWorld3D().DirectSpaceState.IntersectRay(q);
            Need(h.Count>0&&Mathf.Abs(h["position"].AsVector3().Y-y)<.045f,$"actual native old surface {p}");
            hits.Add(new(h["position"].AsVector3(),h["normal"].AsVector3()));
        }
        Surface(Center,0);
        foreach(var d in new[]{Vector3.Right,Vector3.Left,Vector3.Forward,Vector3.Back})
            Surface(Center+d*5.0f,0);
        foreach(float x in new[]{-7.5f,0,7.5f})
        foreach(float z in new[]{-10.5f,-8.74f,-6f})Surface(P(x,0,z),.44f);
        return hits.ToArray();
    }
    async Task<Vector3[]> Paths()
    {
        var body=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
        AddChild(body);await Frames();var ends=new List<Vector3>();
        try
        {
            void Move(Vector3 p,Vector3 d,bool blocked)
            {
                body.Position=p;body.ResetPhysicsInterpolation();using var c=body.MoveAndCollide(d);
                Need((c!=null)==blocked&&(blocked||body.Position.DistanceTo(p+d)<.008f),
                    $"actual old refuge approach {p} {d} -> {body.Position}");
                ends.Add(body.Position);
            }
            Move(P(0,.11f,5),Vector3.Forward*5,false);
            Move(P(-5,.11f,0),Vector3.Right*10,false);
            Move(P(5,.11f,0),Vector3.Left*10,false);
            Move(P(0,.11f,0),Vector3.Forward*7,true); // original low solid basin
            Move(P(0,4,-8.74f),Vector3.Down*6,true);
            Need(Mathf.Abs(body.Position.Y-.44f)<.04f,"actual old basin landing");
            Move(P(0,3,-3),Vector3.Forward*7.5f,false);
            Move(P(0,7,0),Vector3.Down*9,true);Need(Mathf.Abs(body.Position.Y)<.04f,"actual refuge landing");
            return ends.ToArray();
        }
        finally{body.QueueFree();await Frames();}
    }
    static (MeshInstance3D,MeshInstance3D) Sculpt(WorldArt w)
    {
        var a=Site(w).GetNode<MeshInstance3D>("FourthDivisionSpringStone");
        var flow=Site(w).GetNode<MeshInstance3D>("FourthDivisionSpringFlow");
        Need(a.Position==Center&&flow.Position==Center&&a.Mesh is ArrayMesh&&flow.Mesh is ArrayMesh&&
            a.Mesh.GetSurfaceCount()==1&&flow.Mesh.GetSurfaceCount()==1&&
            a.MaterialOverride is StandardMaterial3D m&&m.VertexColorUseAsAlbedo&&!m.EmissionEnabled&&
            flow.MaterialOverride is ShaderMaterial sh&&sh.Shader.Code.Contains("fall_height*29.+TIME*12.")&&
            flow.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off,
            "actual one stone+one bounded cascade surface, no new light/collider");
        using var ar=a.Mesh.SurfaceGetArrays(0);var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var t=ar[(int)Mesh.ArrayType.TexUV2].AsVector2Array();var n=ar[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var c=ar[(int)Mesh.ArrayType.Color].AsColorArray();
        Need(v.Length==4536*3&&t.Length==v.Length&&n.Length==v.Length&&c.Length==v.Length&&c.Distinct().Count()>12,
            $"actual original geometry budget tris={v.Length/3}, native colors={c.Distinct().Count()}");
        for(int i=0;i<v.Length;i+=3)Need((v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(n[i])<-.98f,"actual clockwise stone/pipe winding");
        var basin=v.Where((p,i)=>t[i].X<=2).ToArray();
        Need(Mathf.Abs(basin.Max(p=>p.Y)-.44f)<.0001f&&basin.Min(p=>p.Y)==0&&
            Mathf.Abs(basin.Min(p=>p.X)+8)<.0001f&&Mathf.Abs(basin.Max(p=>p.X)-8)<.0001f&&
            Mathf.Abs(basin.Min(p=>p.Z)+11.73f)<.001f&&Mathf.Abs(basin.Max(p=>p.Z)+5.75f)<.001f&&
            t.Count(q=>q.X==0)==64*3&&t.Count(q=>q.X==1)==1536*3&&t.Count(q=>q.X==2)==640*3&&t.Count(q=>q.X==3)==320*3,
            "actual old basin envelope, real distinct cut-stone facing, preserved border caps");
        var seeds=w.SpringQaSeeds;Need(seeds.Length==19&&seeds.All(p=>p.Height>=.49f&&p.Height<.75f),"actual old 19 seeded stones");
        for(int id=0;id<19;id++)
        {
            int j=id-9;var spin=new Basis(Vector3.Up,-j*.39f);var center=new Vector3(j*.9f,0,-5.82f);
            var rock=v.Where((p,i)=>t[i]==new Vector2(4,id)).Select(p=>spin*(p-center)).ToArray();
            Need(rock.Length==80*3&&Mathf.Abs(rock.Max(p=>p.Y)-seeds[id].Height)<.0001f&&
                rock.Min(p=>p.Y)==0&&rock.Max(p=>Mathf.Abs(p.X))<=.771f&&rock.Max(p=>Mathf.Abs(p.Z))<=.676f,
                "actual old seeded stone center, height and bounded rotated silhouette "+id);
        }
        foreach(int s in new[]{-1,1})
        {
            var end=new Vector3(s*3.28f,1.62f,-9.11f);var axis=(end-new Vector3(s*3.28f,1.92f,-11.13f)).Normalized();
            var lip=v.Where((p,i)=>t[i]==new Vector2(7,s)).ToArray();var inner=v.Where((p,i)=>t[i]==new Vector2(8,s)).ToArray();
            Need(t.Count(q=>q==new Vector2(5,s))==96*3&&t.Count(q=>q==new Vector2(6,s))==84*3&&
                lip.Length==24*3&&inner.Length==24*3&&lip.All(p=>Mathf.Abs((p-end).Dot(axis))<.001f&&
                    p.DistanceTo(end)>=.070f&&p.DistanceTo(end)<=.096f)&&inner.Min(p=>(p-end).Dot(axis))<-.17f,
                "actual open annular mouth and recessed inner passage, no false painted black hole");
        }
        using var fr=flow.Mesh.SurfaceGetArrays(0);var fv=fr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var ft=fr[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        Need(fv.Length==64*3&&ft.Select(p=>p.Y).Distinct().Count()==4&&
            Mathf.Abs(fv.Min(p=>p.Y)-.51f)<.001f&&Mathf.Abs(fv.Max(p=>p.Y)-1.61f)<.001f&&
            fv.All(p=>Mathf.Abs(Mathf.Abs(p.X)-3.28f)<.060f),"actual thin source-coincident cascades to old pool");
        GD.Print($"SPRING actual tris={v.Length/3}+{fv.Length/3},19 seeded cut stones,2 hollow mouths");
        return(a,flow);
    }
    public override async void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/fourth-division-spring-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated spring art fixture.");GetTree().Quit(1);return;}
        bool prior=SpringBasinArt.Enabled;WorldArt? current=null;
        try
        {
            Need(prior==OS.GetCmdlineUserArgs().Contains("fourth-division-spring"),"actual literal opt-in default off");
            SpringBasinArt.Enabled=false;
            var old=new WorldArt();current=old;AddChild(old);old.Build(1);old.Stream(Center,Vector3.Zero);await Frames(6);
            var physical=Shapes(old);var water=Water(old);var lights=Lamps(old);var seeds=old.SpringQaSeeds;var batch=old.SpringQaBatch;
            int parts=Parts(old),direct=Direct(old);
            Need(Site(old).GetNodeOrNull<Node3D>("FourthDivisionSpringStone")==null,"actual original artwork branch");
            var rays=Rays();var paths=await Paths();await Retire(old);current=null;
            SpringBasinArt.Enabled=true;
            var w=new WorldArt();current=w;AddChild(w);w.Build(1);w.Stream(Center,Vector3.Zero);await Frames(6);
            var sculpture=Sculpt(w);
            Need(physical.SequenceEqual(Shapes(w))&&water==Water(w)&&lights.SequenceEqual(Lamps(w))&&
                seeds.SequenceEqual(w.SpringQaSeeds)&&parts-Parts(w)==30&&Direct(w)==direct+2,
                $"actual exact old physical/koi/light/seed parity,30 old primitives->2 surfaces {parts-Parts(w)}");
            Batch(batch,w.SpringQaBatch);
            Need(rays.Zip(Rays()).All(p=>p.First.At.DistanceTo(p.Second.At)<.003f&&
                p.First.Normal.DistanceTo(p.Second.Normal)<.003f)&&paths.Zip(await Paths()).All(p=>p.First.DistanceTo(p.Second)<.008f),
                "actual matched 14 physical rays/7 refuge and pool capsule routes");
            var refuge=DistrictLife.All[1].Haven;var heal=FieldEffect.At(1,true,false,false);
            Need(refuge.X==-95&&refuge.Z==33&&refuge.Radius==6&&heal.Healing==8&&heal.Regen==2,
                "actual original healing authority unchanged; actual Suzu/Indigo story fixture separate");
            var a=sculpture.Item1.Mesh;var b=sculpture.Item2.Mesh;
            w.Stream(new(640,0,640),Vector3.Zero);await Frames(6);Need(!GodotObject.IsInstanceValid(sculpture.Item1),"actual streamed spring retires");
            w.Stream(Center,Vector3.Zero);await Frames(6);var again=Sculpt(w);
            Need(again.Item1.Mesh==a&&again.Item2.Mesh==b&&physical.SequenceEqual(Shapes(w))&&seeds.SequenceEqual(w.SpringQaSeeds),
                "actual cached spring art with same seed/physical site on revisit");
            await Retire(w);current=null;
            GD.Print("FOURTH DIVISION SPRING PASS · actual 4536+64tri,30 old pieces→2, seeded block parity, unchanged koi/physical/light, actual 14 rays/7 native routes. Indigo live proof separate.");
            GetTree().Quit();
        }
        catch(Exception ex){if(GodotObject.IsInstanceValid(current))await Retire(current!);GD.PushError(ex.ToString());GetTree().Quit(1);}
        finally{SpringBasinArt.Enabled=prior;}
    }
}
