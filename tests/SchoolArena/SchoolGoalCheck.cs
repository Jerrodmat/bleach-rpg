using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class SchoolGoalCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/school-goal-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated school goal test.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckSchoolGoal();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckSchoolGoal()
    {
        static void Need(bool pass,string detail)
        {
            if(!pass)throw new InvalidOperationException(detail);
        }
        async Task Frames(int n=4)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        }
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});
            await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});
            await Frames(2);
        }
        Godot.Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Godot.Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()&&!b.Disabled).ToArray();
        async Task Click(string label,bool exact=false)
        {
            var button=Buttons().Single(b=>exact?b.Text==label:b.Text.Contains(label,StringComparison.Ordinal));
            button.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        T Node<T>(string name)where T:Godot.Node=>
            panel!.FindChild(name,true,false) as T??throw new InvalidOperationException("Missing "+name);
        Label[] CardLabels()=>Node<Control>("PinnedSchoolCard").FindChildren("*","Label",true,false)
            .OfType<Label>().Where(l=>!l.IsQueuedForDeletion()).ToArray();
        void CheckGates(int completed)
        {
            var card=Node<Control>("PinnedSchoolCard");
            var progress=Node<Control>("PinnedSchoolProgress");
            Need(progress.GetMeta("done").AsInt32()==completed&&progress.GetMeta("total").AsInt32()==4,
                "Actual visual checklist count");
            Need(CardLabels().Count(l=>l.Name.ToString().StartsWith("PinnedSchoolGate")&&
                l.GetMeta("complete").AsBool())==completed,"Actual real requirement row flags");
            foreach(var label in CardLabels())
                Need(label.GetGlobalRect().Position.X>=card.GetGlobalRect().Position.X-1&&
                    label.GetGlobalRect().End.X<=card.GetGlobalRect().End.X+1,"Card label stays in horizontal bounds");
        }
        Journey Seed(string file,string json)
        {
            string path=ProjectSettings.GlobalizePath("user://"+file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);File.WriteAllText(path,json);
            return Journey.Load(path);
        }
        void Safe()
        {
            Close();focus=allyFocus=null;flow=new();guard=false;recovery=dodge=dash=0;time+=10;
            body.Position=mentorPos+Vector3.Back;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            UpdateHud();
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            var next=Seed("school-goal-start.json","""{"Route":2,"Awakened":true,"Level":12,"Training":3,"OriginStep":3,"Pages":2,"Realm":0,"Cleared":0}""");
            Need(next.CanSurvey&&!next.FinalFormUnlocked&&!next.SurveyActive,"Actual prerequisite state");
            var look=Wardrobe.Starter(2);look.Name="School goal QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated slot");
            EnterJourney(slot,next,look);await Frames();Safe();
            await Press(Key.G);Need(panel is PathBook,"Actual G path");
            await Click("Explore Bow schools");
            var search=panel!.FindChildren("*","LineEdit",true,false).OfType<LineEdit>().Single(l=>!l.IsQueuedForDeletion());
            search.Text="Broken Glove";search.EmitSignal(LineEdit.SignalName.TextChanged,search.Text);await Frames();
            await Click("Pin goal");
            Need(j.PinnedSchool?.Name=="Broken Glove"&&!j.CanStudy(j.PinnedSchool!),"Actual pin does not unlock school");
            await Press(Key.Escape);Need(panel==null,"Close G");
            UpdateHud();await Press(Key.J);Need(panel?.Name=="JourneyOverview","Actual J pinned card");
            panel!.Size=new Vector2(1440,900);await Frames(7);CheckGates(2);
            Need(Node<Label>("PinnedSchoolNext").Text.Contains("Accept Iori")&&
                CardLabels().Any(l=>l.Text.Contains("Warden Shino")&&l.Text.Contains("0/2")),
                "Later guardian shown but actual commission is next");
            panel.Size=new Vector2(820,620);await Frames(7);CheckGates(2);
            await Click("Iori’s survey   /   Accept first");
            Need(!j.SurveyActive,"Opening details must not autoaccept");
            await Click("Accept Iori’s survey");
            Need(j.SurveyActive&&j.SurveyCount==0&&j.PinnedSchool?.Name=="Broken Glove",
                "Actual existing commission acceptance");

            // Controlled real combat: precharge existing gauge, actual V,
            // live target at a confirmed long range, real core-art attack.
            var foe=foes.Single(f=>f.WorldId==1);
            foreach(var other in foes.Where(x=>x!=foe)){other.Hp=0;other.A.Root.Hide();}
            var origin=new Vector3(0,0,-10);
            var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Right,Vector3.Left}.FirstOrDefault(v=>
                ClearTownPath(origin,origin+v*12)&&!InsideRaid(origin+v*12));
            Need(axis!=Vector3.Zero,"Actual clear long-shot lane");
            body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            foe.A.Pos=origin+axis*12;foe.Recover();foe.Max=24000;foe.Hp=10000;foe.Delay=12;
            focus=foe;yaw=Facing(axis);guard=false;recovery=dodge=0;energy=100;Array.Clear(cooldown);
            release.Land(true,false,false,false);
            await Press(Key.V);Need(Released&&!release.FinalForm,"Actual Reishi Storm");
            int hp=foe.Hp;Attack(1);
            Need(foe.Hp<hp&&j.SurveyCount==1&&!j.CanStudy(j.PinnedSchool!),"Actual qualifying Star Arrow saves first proof, still locked");
            await Press(Key.J);Need(Node<Label>("PinnedSchoolNext").Text.Contains("Arrow Rain")&&
                Node<Label>("PinnedSchoolNext").Text.Contains("1/2"),"Pinned card immediately tracks second actual proof");
            CheckGates(2);SaveJourney();
            var saved=characters.List(()=>look).Single(x=>x.Path==slot);
            Need(saved.Journey.PinnedSchool?.Name=="Broken Glove"&&saved.Journey.SurveyCount==1,
                "Actual existing pin/survey persistence unchanged");

            // Separate valid historical completed-forms profile. Pure tests
            // cover exact guardian/form conjunction; native checks ready UI/equip.
            var ready=Seed("school-goal-ready.json","""{"Route":2,"Awakened":true,"Level":18,"Training":3,"OriginStep":3,"Pages":4,"Realm":1,"Cleared":2,"SurveyRank":1}""");
            int index=Array.FindIndex(ready.Schools,s=>s.Name=="Broken Glove");
            Need(index>=0&&ready.FinalFormUnlocked&&ready.PinSchool(index)&&ready.CanStudy(ready.Schools[index]),"Valid earned historical gate");
            string readySlot=characters.Create(ready,look)??throw new InvalidOperationException("Isolated ready slot");
            EnterJourney(readySlot,ready,look);await Frames();Safe();
            await Press(Key.J);CheckGates(4);
            Need(Node<Label>("PinnedSchoolNext").Text.Contains("equip"),"All gates complete, explicit equip step");
            await Click("View & equip pinned school");
            Need(panel is PathBook&&j.ActiveSchool==null,"Open exact pinned browser, not auto-equip");
            await Click("Equip",true);
            Need(j.ActiveSchool?.Name=="Broken Glove"&&j.PinnedSchool==null,"Actual G equips and clears existing pin");
            await Press(Key.Escape);Safe();await Press(Key.J);
            Need(panel!.FindChild("PinnedSchoolCard",true,false)==null,"Completed pinned card removed");
            GD.Print("SCHOOL GOAL CHECK COMPLETE G pin, native J 4 gate flags across sizes, actual Iori acceptance and live Reishi proof, native G equip and existing save");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
