using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class ProofArtWayfindingCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/proof-art-wayfinding-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated proof-art-wayfinding-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckProofArtWayfinding();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckProofArtWayfinding()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});await Frames();
        }
        T Find<T>(string name) where T:Control=>panel!.FindChildren(name,"",true,false).OfType<T>()
            .Single(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion());
        async Task Click(Func<Button,bool> pred)
        {
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion()&&!n.Disabled&&pred(n));
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        void Safe()
        {
            if(Released)TickRelease(ReleaseState.Duration+.1f);
            ResetFlow();ResetReiatsu();time+=6;guard=false;recovery=dodge=dash=0;
            body.Position=mentorPos+Vector3.Back;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            world.Stream(body.Position,Vector3.Zero);UpdateHud();
            Need(!SkillEditLocked(),"Actual safe skill editor state");
        }
        string Load(int route,string json)
        {
            string file=ProjectSettings.GlobalizePath("user://proof-art-"+route+".json");
            File.WriteAllText(file,json);
            var state=Journey.Load(file);var look=Wardrobe.Starter(route);look.Name="Proof art QA "+route;
            string slot=characters.Create(state,look)??throw new InvalidOperationException("Isolated character slot");
            EnterJourney(slot,state,look);return slot;
        }
        void NeedBinding(int id,int count,int total)
        {
            UpdateHud();
            Need(hud.Tracked is {} step&&step.BindArt==id&&step.Done==count&&step.Total==total&&
                step.Target==StoryTarget.None&&hud.Objective.Contains("F1   ·   Bind "+j.Skill(id))&&
                trackedMapGoal==null&&hud.Bearing.Length==0&&
                (!GodotObject.IsInstanceValid(storyMarker)||!storyMarker!.Visible),
                "Real missing proof routes to binding, not bogus enemy waypoint");
        }
        async Task Unbind(int id)
        {
            await Press(Key.F1);await Click(b=>b.Name=="SkillChoice"+id);await Click(b=>b.Name=="SkillContextAction");
            Need(j.KeyForArt(id)=="Equip via F1","Explicit actual removed proof key");
            await Press(Key.F1);UpdateHud();
        }
        async Task Layout(int width,int height)
        {
            panel!.Size=new(width,height);await Frames(8);
            var b=Find<Button>("JourneyBindRequiredArt");
            var card=Find<PanelContainer>("CurrentObjective").GetGlobalRect();var r=b.GetGlobalRect();
            Need(r.Position.X>=card.Position.X&&r.End.X<=card.End.X&&r.Position.Y>=card.Position.Y&&r.End.Y<=card.End.Y&&
                b.GetThemeFont("font").GetStringSize(b.Text,fontSize:b.GetThemeFontSize("font_size")).X<=b.Size.X-8,
                "Direct actual binding action legible inside current objective");
            GD.Print($"PROOF BIND CARD {width}x{height}");
        }
        async Task BindFromJourney(int id)
        {
            var prior=j.EquippedSkills();await Press(Key.J);
            Need(panel?.Name=="JourneyOverview"&&Find<Button>("JourneyBindRequiredArt").Text.StartsWith("Bind "+j.Skill(id)),
                "Actual J offers precise learned required art");
            await Layout(1280,720);await Layout(820,620);
            await Click(b=>b.Name=="JourneyBindRequiredArt");
            Need(panel is SkillBook&&Find<Label>("SelectedSkillTitle").Text==j.Skill(id)&&prior.SequenceEqual(j.EquippedSkills()),
                "Actual F1 selection without automatic assignment");
            await Press(Key.Key0);Need(j.KeyForArt(id)=="0","Actual manual key0 allocation");
            await Press(Key.F1);UpdateHud();
            Need(hud.Tracked is {} step&&step.BindArt==0,"Field proof resumes after actual rebinding");
        }
        async Task Hit(int id,float gap)
        {
            var target=foes[2];foreach(var f in foes.Where(f=>f!=target)){f.Hp=0;f.A.Root.Hide();}
            var origin=new Vector3(0,0,-10);
            var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(v=>ClearTownPath(origin,origin+v*gap));
            Need(axis!=Vector3.Zero,"Actual clear field proof lane");
            time+=3;ResetFlow();guard=false;ward=dodge=dash=recovery=0;energy=100;Array.Clear(cooldown);
            world.Stream(origin,Vector3.Zero);body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            target.Recover();ClearWarning(target);target.Hp=target.Max=100000;target.Delay=100;target.CastUntil=0;
            target.A.Pos=origin+axis*gap;focus=target;yaw=Facing(axis);
            int hp=target.Hp;Need(int.TryParse(j.KeyForArt(id),out int key),"Actual bound proof art");
            await Press((Key)((int)Key.Key0+key));Need(target.Hp<hp,"Actual accepted live field art "+id);
            UpdateHud();
        }
        async Task Charge(int id,float gap)
        {
            Need(!Released,"Actual release not active while charging");
            for(int n=0;n<5&&release.Charge<100;n++)await Hit(id,gap);
            Need(release.Charge==100,"Gauge earned by actual live unreleased hits");
            await Press(Key.V);Need(Released,"Actual V release");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            // Returning late Quincy. Earlier first form, two guardians and
            // Seireitei observation are already earned; second shot/letter are not.
            string q=Load(2,"""{"Route":2,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Pages":4,"Realm":2,"Cleared":2,"Examined":[true,true,true],"Progress":[4,4,0],"SurveyRank":1,"SurveyMarks":1,"SurveyAccepted":true,"LongShots":3,"RainHits":2}""");
            await Frames();Safe();
            Need(j.FinalFormUnlocked&&!j.VollstandigUnlocked&&j.SurveyActive&&j.SurveyCount==1&&j.SurveyLetters==1&&
                j.Realm==2&&!j.StoryReady,"Actual late legal survey checkpoint");
            await Unbind(1);NeedBinding(1,1,2);
            // An explicit map pin retains its existing higher priority.
            SetTownPin("QA chosen destination",gatePos);
            UpdateHud();Need(hud.Tracked is { Heading:"Map pin",BindArt:0 }&&trackedMapGoal!=null,"Explicit map pin retains priority");
            townPin=null;UpdateHud();NeedBinding(1,1,2);
            int coins=j.Coins,xp=j.Xp;
            await BindFromJourney(1);
            Need(j.SurveyCount==1&&!j.VollstandigUnlocked&&j.Coins==coins&&j.Xp==xp,
                "Navigation/manual binding grants no marks or reward");
            await Charge(1,15);
            Need(j.SurveyCount==1&&j.SurveyLetters==1,"Charge does not count as form observation");
            await Press(Key.V);Need(release.FinalForm,"Actual second V Final Form");
            UpdateHud();
            Need(hud.Tracked is { BindArt:0,Target:StoryTarget.Enemy }&&hud.Objective.Contains("0   Star Arrow")&&
                hud.Objective.Contains("12 m")&&trackedMapGoal!=null,"Actual rebound key/range and live enemy waypoint");
            await Hit(1,15);Need(j.SurveyCount==2&&!j.SurveyReady&&!j.VollstandigUnlocked,"Real Hueco observation; second Schrift still needed");
            Safe();await Unbind(2);NeedBinding(2,2,3);await BindFromJourney(2);
            Need(hud.Tracked is { Target:StoryTarget.Enemy,Done:2,Total:3 }&&hud.Objective.StartsWith("0   ·")&&hud.Objective.Contains("Arrow Rain"),
                "Real missing letter now points to bound move and exact remaining proof");
            await Hit(2,3);Need(j.SurveyLetters==2&&j.SurveyReady&&!j.VollstandigUnlocked,"Actual required second letter unlocks chart, not form");
            Safe();Need(hud.Tracked is { Target:StoryTarget.None,BindArt:0 }&&hud.Objective.Contains("Chart the stars"),
                "Actual next progression gate replaces hunt after proof");
            await Press(Key.J);await Click(b=>b.Text==j.SurveyForm+"   /   "+j.SurveyTitle);
            await Click(b=>b.Text=="Chart the stars");Need(panel is SurveySky&&!j.VollstandigUnlocked,"Real claimed proof opens actual existing chart, no automatic evolved form");
            await Press(Key.Escape);
            // Explicit key binding wrote quest/archive. Last art may save
            // asynchronously in gameplay; the actual proof path is also checked in memory.
            var saved=ExistingCharacters().Single(s=>s.Path==q).Journey;
            Need(saved.SurveyCount==2&&saved.KeyForArt(2)=="0"&&!saved.VollstandigUnlocked,"Actual bound key and prior observation archive");

            string f=Load(4,"""{"Route":4,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Pages":2,"Realm":0,"ChosePower":true,"MemoriesOfHome":[4,0,0]}""");
            await Frames();Safe();
            Need(j.ReleaseUnlocked&&!j.StoryMastery&&j.SharedTask==PartyTask.Master&&j.Attunement(Keepsake.Bracelet)==4,"Actual required first-realm mastery checkpoint");
            await Unbind(2);NeedBinding(2,4,5);
            // The player may still fight with a different art; active release
            // must not allow the guided shortcut to bypass the real edit lock.
            await Charge(1,3.3f);Need(j.Attunement(Keepsake.Bracelet)==4,"Different actual art does not finish mastery");
            UpdateHud();
            Need(hud.Tracked is { BindArt:2,Target:StoryTarget.None }&&hud.Objective.Contains("Let your release end"),"Actual release safety directs binding");
            await Press(Key.J);Need(Find<Button>("JourneyBindRequiredArt").Text.StartsWith("View "+j.Skill(2)),"Actual busy shortcut only views art");
            await Click(b=>b.Name=="JourneyBindRequiredArt");await Press(Key.Key0);
            Need(j.KeyForArt(2)=="Equip via F1","Real existing edit lock prevents bind");
            await Press(Key.F1);Safe();NeedBinding(2,4,5);await BindFromJourney(2);
            Need(hud.Objective.Contains("0   ·   Land Pulse Reel")&&hud.Tracked is { Target:StoryTarget.Enemy,Done:4,Total:5 },
                "Mandatory story follows actual rebound Pulse Reel");
            await Hit(2,3.3f);Need(j.Attunement(Keepsake.Bracelet)==Journey.AttunementGoal&&j.StoryMastery,
                "Actual fifth qualifying hit earns mastery");
            Safe();Need(j.SharedTask!=PartyTask.Master&&hud.Tracked is { BindArt:0 }&&hud.QuestTitle!="Fullbring",
                "Actual campaign leaves mastery objective without forced extra hit or menu");
            Need(ExistingCharacters().Single(s=>s.Path==f).Journey.KeyForArt(2)=="0","Actual Fullbringer explicit key archive");
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);Need(!GodotObject.IsInstanceValid(audio),"Isolated audio owner retired");
            GD.Print("PROOF ART WAYFINDING PASS real advanced Quincy V/V shot, second-letter proof and chart; real mandatory Fullbring fifth mastery hit, manual binds and active lock, native 1280/820 layouts");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}
