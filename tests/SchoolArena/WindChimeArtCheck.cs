using Godot;
namespace Adventure;

// QA-only adapter to the exact production stage placement logic.
public partial class Expedition
{
    internal static void NativeWindChimeStage(Node3D model,Journey journey)=>ApplyChimeStage(model,journey.ChimeStep);
    internal static Vector3[] NativeChimeStops()=>ChimeSites.ToArray();
}
public partial class WindChimeArtCheck:Node3D
{
    static void Need(bool pass,string why){if(!pass)throw new Exception(why);}
    async Task Frames(int n=5){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    async Task Drain(Node owner)
    {
        foreach(var p in owner.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>())
        {p.Stop();p.Stream=null;}
        foreach(var p in owner.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>())
        {p.Stop();p.Stream=null;}
        ulong began=Time.GetTicksMsec();int n=0;
        do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);n++;}
        while(n<4||Time.GetTicksMsec()-began<250);
    }
    readonly record struct Hit(bool Found,Vector3 At,Vector3 Normal);
    Hit Ray(Vector3 a,Vector3 b)
    {
        using var q=PhysicsRayQueryParameters3D.Create(a,b,1);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count==0?default:new(true,hit["position"].AsVector3(),hit["normal"].AsVector3());
    }
    Hit[] SchoolRays()=>new[]{
        Ray(new(-180.8f,20,-141),new(-180.8f,-2,-141)),Ray(new(-180.8f,20,-146),new(-180.8f,-2,-146)),
        Ray(new(-180.8f,20,-151),new(-180.8f,-2,-151)),Ray(new(-180.8f,20,-156.8f),new(-180.8f,-2,-156.8f)),
        Ray(new(-150,20,-142),new(-150,-2,-142))};
    Hit[] BridgeRays()=>new[]{
        Ray(new(224,1.1f,6.2f),new(288,1.1f,6.2f)),Ray(new(256,6,6),new(256,-4,6)),
        Ray(new(256,.55f,0),new(256,.55f,14)),Ray(new(224,5,0),new(288,5,0))};
    async Task<Vector3[]> Routes(bool roof)
    {
        var cap=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        cap.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(cap);await Frames();var ends=new List<Vector3>();
        void Move(Vector3 p,Vector3 d,bool blocked,string label)
        {
            cap.GlobalPosition=p;cap.ResetPhysicsInterpolation();using var contact=cap.MoveAndCollide(d);
            Need((contact!=null)==blocked&&(blocked||cap.GlobalPosition.DistanceTo(p+d)<.008f),$"old physical {label}: {cap.GlobalPosition}");
            ends.Add(cap.GlobalPosition);
        }
        if(roof)
        {
            Move(new(-176,13.12f,-150),Vector3.Right*26,false,"roof lane");
            Move(new(-150,13.12f,-150),Vector3.Back*8,false,"school rail route");
            Move(new(-150,20,-142),Vector3.Down*10,true,"old roof landing");
        }
        else
        {
            Move(new(224,.11f,6.2f),Vector3.Right*64,false,"deck pedestrian route");
            Move(new(256,.11f,0),Vector3.Back*14,true,"old solid rail");
            Move(new(224,5,0),Vector3.Right*64,false,"open air crossing");
        }
        cap.QueueFree();await Frames();return ends.ToArray();
    }
    static string[] Shapes(StaticBody3D b)=>b.GetChildren().OfType<CollisionShape3D>()
        .Select(n=>$"{n.Transform}:{n.Shape?.GetClass()}:{(n.Shape is BoxShape3D box?box.Size:Vector3.Zero)}:{n.Disabled}").ToArray();
    static bool Same(Hit[] a,Hit[] b)=>a.Length==b.Length&&a.Zip(b).All(p=>p.First.Found==p.Second.Found&&
        (!p.First.Found||p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f));
    static bool Same(Vector3[] a,Vector3[] b)=>a.Length==b.Length&&a.Zip(b).All(p=>p.First.DistanceTo(p.Second)<.003f);
    static (Vector3[] V,Vector3[] N,Color[] C,Vector2[] Tag) Geometry(MeshInstance3D n,int tris)
    {
        Need(n.Mesh is ArrayMesh a&&a.GetSurfaceCount()==1,"one actual authored chime surface");
        using var data=n.Mesh.SurfaceGetArrays(0);
        var v=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();var normal=data[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var c=data[(int)Mesh.ArrayType.Color].AsColorArray();var tags=data[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        Need(v.Length==tris*3&&normal.Length==v.Length&&c.Length==v.Length&&tags.Length==v.Length&&
            normal.All(n=>Mathf.Abs(n.Length()-1)<.01f)&&c.Distinct().Count()>1,$"actual {n.Name} triangle count {v.Length/3}");
        return(v,normal,c,tags);
    }
    static void AllJourneys()
    {
        for(int route=1;route<=Journey.RouteCount;route++)
        {
            var j=new Journey();Need(j.CarryChime(0)=="","unselected origin rejected");j.Choose(route);
            var before=(j.Coins,j.Cleared,j.StoryChapter,j.Kills);
            Need(j.CarryChime(1)==""&&j.CarryChime(2)==""&&j.ChimeStep==0,"order still required");
            Need(j.CarryChime(0)!=""&&j.ChimeStep==1&&j.CarryChime(0)==""&&j.CarryChime(2)=="","actual paper strip");
            Need(j.CarryChime(1)!=""&&j.ChimeStep==2&&j.Coins==before.Coins,"actual carry step");
            Need(j.CarryChime(2)!=""&&j.ChimeStep==3&&j.CarryChime(2)==""&&j.Coins==before.Coins+12&&
                (j.Cleared,j.StoryChapter,j.Kills)==(before.Cleared,before.StoryChapter,before.Kills),"actual one existing reward only");
        }
    }
    public override async void _Ready()
    {
        try
        {
            AllJourneys();
            Need(Expedition.NativeChimeStops().SequenceEqual(new Vector3[]{new(-24,0,21.75f),new(-150,13,-142),new(256,0,6)}),
                "original actual quest destinations");
            var w=new WorldArt();AddChild(w);w.Build(0);w.Stream(new(-150,13,-142),Vector3.Zero);await Frames(6);
            var block=w.GetNode<StaticBody3D>("Block_-1_-1");var schoolShapes=Shapes(block);
            var sr=SchoolRays();var sm=await Routes(true);
            Need(sr.All(h=>h.Found)&&Mathf.Abs(sr[0].At.Y-13*4/19f)<.06f&&
                Mathf.Abs(sr[1].At.Y-13*9/19f)<.06f&&Mathf.Abs(sr[2].At.Y-13*14/19f)<.06f&&
                Mathf.Abs(sr[4].At.Y-13)<.04f,"actual existing roof slope samples");
            var j=new Journey();j.Choose(1);
            var model=new WindChimeArt{Name="GlassChime"};w.AddChild(model);
            Expedition.NativeWindChimeStage(model,j);
            var shell=model.GetNode<Node3D>("WindBellPivot");
            var striker=shell.GetNode<Node3D>("WindStrikerPivot");
            var paper=striker.GetNode<Node3D>("WindPaperPivot");
            var sh=shell.GetNode<MeshInstance3D>("HollowGlassShell");
            var cl=striker.GetNode<MeshInstance3D>("GlassClapper");
            var tag=paper.GetNode<MeshInstance3D>("WindPaperStrip");
            var snd=model.GetNode<AudioStreamPlayer3D>("EarnedGlassNote");
            var sg=Geometry(sh,352);Geometry(cl,112);Geometry(tag,30);
            var mouth=sg.V.Where(v=>Mathf.Abs(v.Y+.57f)<.001f).ToArray();
            Need(mouth.Length>=64&&mouth.All(v=>new Vector2(v.X,v.Z).Length()>=.171f)&&
                sg.Tag.Any(t=>t.X==1)&&sg.Tag.Any(t=>t.X==2)&&sg.Tag.Any(t=>t.X==3)&&
                model.FindChildren("*","CollisionObject3D",true,false).Count==0,
                "actual hollow open glass wall/inner shell/lip, no fake collider");
            Need(snd.Stream is AudioStreamWav clip&&clip.MixRate==16000&&clip.Data.Length==30080&&
                clip.LoopMode==AudioStreamWav.LoopModeEnum.Disabled&&snd.MaxDistance==18&&
                snd.VolumeDb==-27&&snd.AttenuationModel==AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance,
                "one original native quiet spatial PCM owner");
            var samples=((AudioStreamWav)snd.Stream!).Data;
            var pcm=Enumerable.Range(0,samples.Length/2).Select(i=>(short)(samples[i*2]|samples[i*2+1]<<8)).ToArray();
            Need(pcm.Select(s=>Math.Abs((int)s)).Max() is >5000 and <32760&&pcm[0]==0&&pcm[^1]==0&&
                pcm.Take(8000).Select(s=>(double)s*s).Sum()>8*pcm.Skip(8000).Select(s=>(double)s*s).Sum(),
                "actual original bounded glass PCM decay");
            Vector3 roof=new(-150,14.08f,-141.27f);
            Need(model.Position==roof&&model.Visible,"original roof anchor");
            model.Tick(6.99f,0,roof,true);model.Tick(7.21f,0,roof,true);
            Need(!snd.Playing&&model.NotesPlayed==0,"no pre-quest sound even near valid gust");
            model.Tick(12.3f,0,roof,false);var dry=shell.Rotation;var strike=striker.Rotation;var strip=paper.Rotation;
            model.Tick(12.3f,168,roof,false);
            Need(shell.Rotation.Length()>dry.Length()*1.6f&&striker.Rotation!=strike&&paper.Rotation!=strip&&
                striker.Rotation!=shell.Rotation&&paper.Rotation!=striker.Rotation,"actual weather-linked independent pendulum/strip");
            Need(Same(sr,SchoolRays())&&Same(sm,await Routes(true))&&schoolShapes.SequenceEqual(Shapes(block)),
                "actual native chime never changes physical roof lane");
            Need(j.CarryChime(0)!="","actual paper strip");Expedition.NativeWindChimeStage(model,j);
            model.Tick(13.99f,0,roof,true);model.Tick(14.41f,0,roof,true);
            Need(model.Visible&&model.NotesPlayed==0&&!snd.Playing,"paper stage silently mounted");
            Need(j.CarryChime(1)!="","actual carry");Expedition.NativeWindChimeStage(model,j);
            model.Tick(21.61f,0,roof,true);Need(!model.Visible&&!snd.Playing&&model.NotesPlayed==0,"carried chime hidden and silent");
            w.Stream(new(256,0,6),Vector3.Zero);await Frames(6);
            block=w.GetNode<StaticBody3D>("Block_2_0");var bridgeShapes=Shapes(block);
            var br=BridgeRays();var bm=await Routes(false);
            Need(!br[0].Found&&br[1].Found&&br[2].Found&&!br[3].Found,"actual bridge/rail/deck controls");
            int coins=j.Coins;Need(j.CarryChime(2)!=""&&j.Coins==coins+12,"actual original homecoming");
            Expedition.NativeWindChimeStage(model,j);
            Vector3 bridge=new(256,4.02f,7.57f),listener=new(256,0,6);
            Need(model.Position==bridge&&model.Visible&&snd.GlobalPosition.DistanceTo(bridge+new Vector3(0,-.49f,0))<.002f,
                "actual completed physical bridge sound source");
            model.Tick(7.22f,0,listener,true);
            Need(model.NotesPlayed==0&&!snd.Playing,"fresh completed state no catch-up note");
            model.Tick(14.39f,0,listener,true);model.Tick(14.41f,0,listener,true);
            Need(model.NotesPlayed==1&&snd.Playing,"actual next eligible gust source plays once");
            model.Tick(14.42f,0,listener,true);Need(model.NotesPlayed==1,"no duplicate same gust");
            model.Silence();Need(!snd.Playing,"explicit menu silence");
            model.Tick(21.59f,0,listener,false);model.Tick(21.61f,0,listener,true);
            Need(model.NotesPlayed==1&&!snd.Playing,"no replay across menu/blocked gust");
            model.Tick(28.79f,0,listener+Vector3.Right*30,true);model.Tick(28.81f,0,listener,true);
            Need(model.NotesPlayed==1&&!snd.Playing,"no remote note or catch-up on approach");
            model.Tick(35.99f,0,listener,true);model.Tick(36.01f,0,listener,true);
            Need(model.NotesPlayed==2&&snd.Playing,"next distinct valid edge");
            await Frames(4);Need(!snd.Playing&&model.NotesPlayed==2,"parent pause stops source without replay");
            model.Tick(1,0,listener,true);Need(!snd.Playing&&model.NotesPlayed==2,"clock rewind no catchup");
            Need(Same(br,BridgeRays())&&Same(bm,await Routes(false))&&bridgeShapes.SequenceEqual(Shapes(block)),
                "actual old physical bridge path and rail unchanged");
            var shellSource=sh.Mesh;var soundSource=snd.Stream;
            await Drain(model);model.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(model)&&!GodotObject.IsInstanceValid(snd),"actual physical sound/art owner disposed");
            var again=new WindChimeArt{Name="RestoredGlassChime"};w.AddChild(again);
            Expedition.NativeWindChimeStage(again,j);
            var next=again.GetNode<AudioStreamPlayer3D>("EarnedGlassNote");again.Tick(14.41f,0,listener,true);
            Need(next.Stream==soundSource&&again.GetNode<MeshInstance3D>("WindBellPivot/HollowGlassShell").Mesh==shellSource&&
                !next.Playing&&again.NotesPlayed==0&&again.Position==bridge,"restored earned state shares only immutable assets, no duplicate play");
            await Drain(w);w.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(again)&&!GodotObject.IsInstanceValid(next),"realm exit cleans actual independent art/source");
            GD.Print("PASS WIND CHIME real all-origin ordered reward, 352+112+30 triangles hollow glass and independent weather swing; one native original 16000Hz spatial note only on consecutive eligible earned gusts, no menu/far/restore/clock duplicates; 9 old/new physical rays and 6 capsule routes. Native submission, not raster/audio-device capture.");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
