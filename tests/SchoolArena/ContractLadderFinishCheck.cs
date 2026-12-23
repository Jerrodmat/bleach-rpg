using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class ContractLadderFinishCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/contract-finish-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated contract finish test.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckContractLadderFinish();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckContractLadderFinish()
    {
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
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
        Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()&&!b.Disabled).ToArray();
        string[] Labels()=>panel!.FindChildren("*","Label",true,false).OfType<Label>()
            .Where(l=>l.IsVisibleInTree()&&!l.IsQueuedForDeletion()).Select(l=>l.Text).ToArray();
        async Task Click(string text)
        {
            var b=Buttons().Single(x=>x.Text.Contains(text,StringComparison.Ordinal));
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        void PlaceSafe()
        {
            Close();ResetFlow();guard=false;recovery=dodge=dash=0;time+=4;
            body.Position=mentorPos+Vector3.Back;body.Velocity=Vector3.Zero;
            body.ResetPhysicsInterpolation();UpdateHud();
        }
        async Task FinishCurrentWave(int expectedKind)
        {
            // Only shorten the encounter to a terminal hit; actual accepted
            // contact, defeat, receipt, checkpoint, reward/save and menu execute.
            var target=foes.Single(f=>f.ContractKind>=0&&f.Hp>0);
            Need(target.ContractKind==expectedKind&&target.ContractGuardian,"Actual champion roster");
            world.Stream(target.A.Pos,Vector3.Zero);
            body.Position=target.A.Pos+Vector3.Back*2.6f;
            body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            focus=target;guard=false;recovery=dodge=dash=0;energy=100;Array.Clear(cooldown);
            ResetFlow();target.Hp=1;
            for(int i=0;i<3;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
            Need(ClearTownPath(body.Position,target.A.Pos),"Champion contact lane");
            Attack(1);
            Need(target.Hp==0,"Actual terminal hit");
            time+=2;
            TickContracts();await Frames();
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string seed=ProjectSettings.GlobalizePath("user://contract-finish-source.json");
            Directory.CreateDirectory(Path.GetDirectoryName(seed)!);
            var receipts=Enumerable.Repeat(3,Contracts.Count).ToArray();
            receipts[^1]=2; // a completed campaign, final contract at its last checkpoint
            File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                Route=4,Realm=2,Awakened=true,Level=100,Training=3,OriginStep=3,Pages=5,Cleared=3,
                Examined=new[]{true,true,true},ContractReceipts=receipts
            }));
            var next=Journey.Load(seed);
            Need(next.SharedTask==PartyTask.Finished&&next.ContractTier==100&&
                next.ContractStep(100)==2&&!next.ContractCleared(100),"Valid final checkpoint");
            var look=Wardrobe.Starter(4);look.Name="Contract finish QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated slot");
            EnterJourney(slot,next,look);await Frames(4);PlaceSafe();
            Need(hud.QuestTitle=="The bells restored"&&hud.Objective.Contains("Defeat three champions"),
                "First-clear objective must remain until last receipt");
            int tokens=j.ContractTokens(2);
            await Press(Key.F2);Need(Labels().Any(t=>t.Contains("First clear")),"Actual F2 first-clear page");
            await Click("Resume at wave 3");
            Need(ContractActive&&contractTier==100&&contractStep==2&&championStart<0,"Actual resume; not timed");
            await FinishCurrentWave(11);
            Need(!ContractActive&&j.ContractCleared(100)&&j.ContractTokens(2)==tokens+1&&j.ChampionBestMs==0,
                "One actual final receipt/token, no false timed result");
            Need(hud.Message.Contains("All 47 contracts complete")==!baseline,"First-clear notice");
            PlaceSafe();
            if(baseline)
                Need(hud.QuestTitle=="The bells restored"&&hud.Objective.Contains("Defeat three champions"),
                    "Baseline still calls completed contract a mandatory goal");
            else
                Need(hud.QuestTitle=="Contract ladder complete"&&hud.Objective.Contains("Optional solo champion time trial")&&
                    hud.Tracked is { Done:47, Total:47 },"Persistent 47/47 and optional goal");
            await Press(Key.J);
            Need(Labels().Any(t=>t.Contains("47/47 first clears"))==!baseline,"Journey completion card");
            await Press(Key.J);Need(panel==null,"J close");
            await Press(Key.F2);
            Need(Labels().Any(t=>t.Contains("Ladder complete (47/47)"))==!baseline,"Actual F2 completion state");
            await Click(baseline?"Deploy":"Start solo time trial");
            Need(ContractActive&&contractStep==0&&championStart>=0,"Actual timed rematch");
            foreach(int kind in new[]{3,7,11})await FinishCurrentWave(kind);
            Need(!ContractActive&&j.ContractTokens(2)==tokens+2&&j.ChampionBestMs>0,
                "Actual solo run still records existing best and one full token");
            Need(!hud.Message.Contains("contracts complete"),"Do not repeat ladder completion notification");
            int best=j.ChampionBestMs;
            SaveJourney();var saved=characters.List(()=>look).Single(s=>s.Path==slot);
            Need(saved.Journey.ContractCleared(100)&&saved.Journey.ChampionBestMs==best&&
                saved.Journey.ContractTokens(2)==tokens+2,"Isolated slot persisted final and timed rematch");
            EnterJourney(slot,saved.Journey,saved.Wardrobe);await Frames(4);PlaceSafe();
            if(!baseline)Need(hud.Objective.Contains("Optional champion rematch")&&
                hud.Objective.Contains((best/1000f).ToString("0.00")+" s"),
                "Reloaded objective uses recorded time");
            GD.Print($"CONTRACT LADDER FINISH {(baseline?"BASELINE":"CHECK")} COMPLETE final receipt -> F2 rematch; actual J/HUD, tokens={tokens+2}, best={best}ms");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
