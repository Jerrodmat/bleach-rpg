using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class FactionOathCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/faction-oath-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated faction oath test.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckFactionOaths();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckFactionOaths()
    {
        static void Need(bool pass,string detail)
        {
            if(!pass)throw new InvalidOperationException(detail);
        }
        async Task Frames(int n=3)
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
        string[] Labels()=>panel!.FindChildren("*","Label",true,false).OfType<Label>()
            .Where(l=>l.IsVisibleInTree()&&!l.IsQueuedForDeletion()).Select(l=>l.Text).ToArray();
        async Task Click(string text)
        {
            var button=Buttons().Single(b=>b.Text.Contains(text,StringComparison.Ordinal));
            button.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        void Place(Vector3 pos)
        {
            body.Position=pos;body.Velocity=Vector3.Zero;
            body.ResetPhysicsInterpolation();
        }
        void Safe()
        {
            Close();focus=allyFocus=null;flow=new();guard=false;recovery=dodge=dash=ward=0;
            time+=20;life=MaxLife;energy=100;Place(mentorPos+Vector3.Back);UpdateHud();
        }
        async Task OpenOaths()
        {
            await Press(Key.T);await Click("Faction oaths");
            Need(panel?.Name=="FactionOaths","Actual T faction oath board");
        }
        async Task Begin(Banner side)
        {
            await OpenOaths();await Click("Begin "+FactionOathRun.Name(side,j.Route));
            Need(RaidActive&&factionOath is {Count:0}&&factionOath.Side==side&&!raid.Dread,
                "Actual native oath launch is normal solo raid");
            world.Stream(RaidSite,Vector3.Zero);
            await Frames();
        }
        void Seals(bool second)
        {
            Need(raid.Second==second,"Correct real raid half");
            Place(SealSite(0));TickRaid(.016f);
            Place(SealSite(1));TickRaid(.016f);
            Need(raid.Phase is RaidPhase.Retreat or RaidPhase.Gather&&raid.Lights==3,
                "Both actual seal circles linked");
        }
        void Wave(bool avoid)
        {
            var phase=raid.Phase;bool second=raid.Second;
            Need(phase is RaidPhase.Retreat or RaidPhase.Gather,"Actual telegraph before resolve");
            var point=phase==RaidPhase.Retreat?(avoid?6f:1f):(avoid?1f:6f);
            Place(RaidSite+Vector3.Back*point);
            guard=!avoid;flow=new();ward=dodge=0;evadeUntil=0;
            float before=life;
            time=raid.Until+.01f;TickRaid(.016f);
            guard=false;
            Need(raid.Phase==RaidPhase.Exposed&&factionOath!.Ready(second)==avoid&&
                (avoid?life>=before:life<before),"Actual blast avoidance or guarded HP loss");
            UpdateHud();
            Need(hud.Objective.Contains("Oath")&&hud.Objective.Contains(avoid?"warded":"Avoid the next wave"),
                "Actual HUD proof instructions follow real wave");
        }
        void StrikeProof(bool warded,bool lantern,bool terminal)
        {
            var target=raidBoss??throw new InvalidOperationException("Raid boss gone");
            bool second=raid.Second;
            Place(target.A.Pos+Vector3.Back*2);
            focus=target;flow=new();guard=false;recovery=dodge=ward=0;energy=100;
            Array.Clear(cooldown); // paused fixture models enough elapsed cooldown
            if(warded){Attack(3);Need(ward>0,"Actual core ward cast");recovery=0;}
            Need(ClearTownPath(body.Position,target.A.Pos),"Actual raid contact lane");
            // Test terminal HP gates, not a full fight time benchmark.
            if(terminal)target.Hp=second?1:target.Max/2+1;
            int before=target.Hp;
            if(lantern)Attack(1);
            else
            {
                Attack(0);
                Need(pending!=null,"Actual basic queued to boss");
                time=pending!.At+.0001f;Contact();
            }
            Need(target.Hp<before,"Actual accepted raid HP contact");
            if(!terminal)Need(RaidActive&&raid.Second==second,"Nonterminal contact stays in same half");
            else if(!second)Need(RaidActive&&raid.Second&&raid.Phase==RaidPhase.Seals,"Actual damage crosses half gate");
            else Need(!RaidActive,"Actual terminal damage completes ordinary raid");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string seed=ProjectSettings.GlobalizePath("user://faction-oath-source.json");
            Directory.CreateDirectory(Path.GetDirectoryName(seed)!);
            File.WriteAllText(seed,"""{"Route":4,"Awakened":true,"Level":10,"Training":3,"OriginStep":3,"Pages":5,"Realm":0,"Cleared":1,"Uses":[50,50,50,50],"Examined":[true,false,false]}""");
            var next=Journey.Load(seed);
            Need(next.Route==4&&next.Cleared==1&&next.Unlocked(3),"Valid post-first-guardian character");
            Need(next.JoinFaction(Banner.Home),"Join home initial state");
            var look=Wardrobe.Starter(4);look.Name="Faction oath QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated slot");
            EnterJourney(slot,next,look);await Frames(4);Safe();
            int coins=j.Coins;
            await Begin(Banner.Home);Seals(false);Wave(false);
            StrikeProof(true,false,false);
            Need(factionOath is { First:false,Count:0 },"Correct attack after unsafe wave gets no proof");
            // Don't force a reset: wait for the next real ordinary raid wave.
            time=raid.Until+.01f;TickRaid(.016f);Wave(true);
            StrikeProof(true,false,true);
            Need(factionOath is {First:true,Second:false},"First Home proof only on safe admitted contact");
            Seals(true);Wave(true);StrikeProof(true,false,true);
            Need(j.RaidWins==1&&j.RaidCleared&&j.TrophyRank(0)==2&&j.Coins==coins+30&&
                j.OathCleared(Banner.Home,0)&&j.Reputation(Banner.Home)==1,
                "Ordinary trophy/coins exactly once plus one Home renown");
            Need(hud.Message.Contains("fulfilled"),"Actual combined reward notice");

            Safe();await Press(Key.T);await Click("Lantern Pact");await Frames();Safe();
            Need(j.Allegiance==Banner.Lantern&&j.Reputation(Banner.Home)==1,"Actual allegiance button");
            await Begin(Banner.Lantern);Seals(false);Wave(true);
            StrikeProof(false,true,false);
            Need(factionOath is {First:false},"Unwarded accepted core art cannot prove Lantern");
            StrikeProof(true,true,true);
            Need(factionOath is {First:true,Second:false},"First Lantern proof");
            Seals(true);Wave(true);StrikeProof(true,true,true);
            Need(j.RaidWins==2&&j.TrophyRank(0)==2&&j.Coins==coins+38&&
                j.OathCleared(Banner.Lantern,0)&&j.Reputation(Banner.Lantern)==1,
                "Encore normal reward plus one independent Lantern renown");
            Safe();await OpenOaths();
            Need(Labels().Count(t=>t.Contains("Karakura Town")&&t.Contains("Recorded"))==2&&
                !Buttons().Any(b=>b.Text.StartsWith("Begin ")),
                "Both recorded local oaths no longer start or pay again; later realms locked");
            await Press(Key.Escape);SaveJourney();
            var saved=characters.List(()=>look).Single(s=>s.Path==slot);
            Need(saved.Journey.OathCleared(Banner.Home,0)&&saved.Journey.OathCleared(Banner.Lantern,0)&&
                saved.Journey.Reputation(Banner.Home)==1&&saved.Journey.Reputation(Banner.Lantern)==1&&
                saved.Journey.RaidWins==2,"Actual isolated archive receipts and ordinary raid wins");
            EnterJourney(slot,saved.Journey,saved.Wardrobe);await Frames(4);Safe();await OpenOaths();
            Need(Labels().Count(t=>t.Contains("Karakura Town")&&t.Contains("Recorded"))==2,"Actual reloaded ledger");
            GD.Print("FACTION OATH CHECK COMPLETE two actual normal raids, real seals/waves, rejected unsafe and unwarded proof, 2 ordinary rewards + capped banner receipts and archive");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
