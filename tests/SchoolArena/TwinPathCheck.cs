using Godot;
using System.IO;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class TwinPathCheck : Expedition
{
    public override void _Ready()
    {
        string root=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/twin-path-test"));
        if(DisplayServer.GetName()!="headless" || !Path.GetFullPath(ProjectSettings.GlobalizePath("user://"))
            .StartsWith(root+Path.DirectorySeparatorChar,StringComparison.Ordinal))
        { GD.PrintErr("Use isolated twin-path-test profile.");SetPhysicsProcess(false);GetTree().Quit(1);return; }
        base._Ready();
        Callable.From(()=>{_=CheckTwinPath();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckTwinPath()
    {
        var args=OS.GetCmdlineUserArgs();
        static void Need(bool ok,string what){if(!ok)throw new InvalidOperationException(what);}
        async Task Wait(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Press(Key key)
        {
            foreach(bool down in new[]{true,false})
            {
                Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=down});
                await Wait(down?1:3);
            }
        }
        async Task Until(Func<bool> ready,int ticks,string why)
        {
            for(int i=0;i<ticks&&!ready();i++)await Wait(1);
            Need(ready(),why+" at "+time);
        }
        Godot.Button ButtonAt(Func<Godot.Button,bool> matches)=>panel!.FindChildren("*","Button",true,false)
            .OfType<Godot.Button>().Single(x=>x.IsVisibleInTree()&&!x.IsQueuedForDeletion()&&matches(x));
        void Click(Godot.Button b)
        {
            Need(!b.Disabled,"disabled "+b.Text);b.EmitSignal(Godot.Button.SignalName.Pressed);
        }
        async Task SelectButton(Func<Godot.Button,bool> match){Click(ButtonAt(match));await Wait();}
        Task Starts(string text)=>SelectButton(b=>b.Text.StartsWith(text,StringComparison.Ordinal));
        bool TextOnPage(string term)=>panel!.FindChildren("*","Label",true,false).OfType<Label>()
            .Any(l=>l.IsVisibleInTree()&&l.Text.Contains(term,StringComparison.Ordinal));
        async Task Aim(Foe enemy,float distance)
        {
            if(focus!=null)await Press(Key.Tab);
            var pos=enemy.A.Pos+Vector3.Back*distance;
            world.Stream(pos,Vector3.Zero);body.Position=pos;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            yaw=Facing(enemy.A.Pos-pos);player.Root.Rotation=Vector3.Up*yaw;
            await Wait(3);await Press(Key.Tab);
            Need(focus==enemy&&enemy.Hp==enemy.Max&&ClearTownPath(body.Position,enemy.A.Pos),"stock field enemy");
        }
        static BellflowerTrial Won(int rank)
        {
            var trial=new BellflowerTrial(rank);
            for(int n=0;n<trial.Goal;n++){trial.Tick(trial.Impact);Need(trial.Answer(),"earlier guard");}
            return trial;
        }
        try
        {
            string row=args.Single(a=>a is "--blade-pact" or "--blade-twin" or "--blade-demi");
            bool pact=row=="--blade-pact",demi=row=="--blade-demi";
            var seed=Journey.Begin(1);
            Need(seed.AcceptOpening()&&seed.FinishOpeningFight()!=""&&seed.ReadStory(0,true)!=""&&
                seed.EquipTalent(Talent.Edge)&&seed.FinishOpeningFight()!="","earlier graduation");
            seed.OriginHit(0,1,false,false,2);seed.OriginHit(1,1,false,false,2);seed.OriginHit(0,3,false,false,2);
            var prior=new ReleaseState();prior.Land(true,false,false,false);
            Need(seed.AcceptBellflower(Won(1))&&prior.Start(seed)&&seed.DemonstrateShikai(prior)&&seed.CrossOpening()!=""&&
                seed.ReadStory(1)!=""&&seed.BeginBankaiQuest()&&seed.AcceptBellflower(Won(2)),"bond 2");
            var field=new ReleaseState();field.Land(true,false,false,false);
            Need(field.Start(seed)&&seed.RecordShikaiHit(1,false,false,field)&&seed.RecordShikaiHit(2,false,false,field)&&
                seed.RecordShikaiHit(0,true,false,field),"prior commission strikes");
            for(int realm=0;realm<2;realm++)
            {
                seed.Travel(realm);seed.Investigate();
                for(int n=0;n<seed.Goal;n++)seed.Defeat();
                Need(seed.BossReady,"earlier guardian");seed.Defeat(true);Need(seed.Cleared==realm+1,"guardian milestone");
                if(realm==0)Need(seed.ReadStory(2)!="","Ren branch");
            }
            Need(seed.BankaiTrialReady,"pact requirements");
            if(!pact)Need(seed.CompleteBankai(Won(3)),"prior Bankai");
            seed.Travel(2);
            var look=Wardrobe.Starter(1);look.Name="Twin QA";
            string path=characters.Create(seed,look)??throw new InvalidOperationException("isolated character");
            async Task Reload()
            {
                var slot=characters.List(()=>Wardrobe.Starter(1)).Single(s=>s.Path==path);
                EnterJourney(path,slot.Journey,slot.Wardrobe);await Wait(14);UpdateHud();
                Need(!Online&&!j.IsTestRun&&j.Realm==2&&j.Cleared==2&&!Released&&!PathBusy()&&panel==null,"field archive");
            }
            async Task Arsenal()
            {
                await Press(Key.G);await Starts("Explore Zanpakutō");
            }
            async Task Journal(string expected,bool ordinary=false)
            {
                var before=(j.Level,j.Xp,j.Coins,j.SpiritBond,j.SchoolIndex,j.TwinZangetsuSelected,j.DemiHollowSelected);
                await Press(Key.J);
                var card=panel!.FindChildren("NextUnlockCard","",true,false).OfType<Control>().Single(c=>c.IsVisibleInTree());
                var labels=card.FindChildren("*","Label",true,false).OfType<Label>().Where(l=>l.IsVisibleInTree()).ToArray();
                Need(labels.Any(l=>l.Text.Contains(expected))&&labels.Any(l=>l.Text.Contains("V again during Shikai"))==ordinary,"J card "+expected);
                await Press(Key.J);
                Need(panel==null&&before==(j.Level,j.Xp,j.Coins,j.SpiritBond,j.SchoolIndex,j.TwinZangetsuSelected,j.DemiHollowSelected),"read-only card");
            }
            async Task Meditation(bool variant)
            {
                await Press(Key.M);
                Need(TextOnPage(variant?"Solo Zangetsu path":"Press V again during Shikai"),"M pact");
                if(variant)Need(TextOnPage(j.FieldReleasePath(release,true))&&!TextOnPage("Call again")&&
                    !TextOnPage("Press V again during Shikai"),"M current choice");
                await Press(Key.Escape);
            }
            async Task Original()
            {
                release.Land(true,false,false,false);await Press(Key.V);
                Need(Released&&!release.Bankai&&!release.TrueTwin,"original Shikai");
                await Journal("V again during Shikai",true);
                await Press(Key.V);Need(release.Bankai&&!release.ReforgedBankai&&hud.ReleaseLabel.Contains("Tensa Zangetsu"),"original Bankai");
            }
            await Reload();await Arsenal();await Starts("Equip");
            Need(j.ActiveSchool?.Name=="Night Arc"&&ButtonAt(b=>b.Text.Contains("twin locked")).Disabled,"active Zangetsu, no trial credit");
            await Press(Key.Escape);await Reload();
            if(pact)
            {
                Need(!j.BankaiUnlocked&&j.BankaiTrialReady,"requires M");
                await Press(Key.M);await Starts("Begin Bankai trial");
                for(int i=1;i<=5;i++)
                {
                    await Until(()=>TextOnPage("Beat "+i+" of 5")&&TextOnPage("Guard now!"),220,"actual timing");
                    Need(!j.BankaiUnlocked,"no early credit");await Press(Key.Space);
                }
                Need(j.BankaiUnlocked&&j.SpiritBond==3&&!j.TwinZangetsuUnlocked,"rank 3 without mastery");
                GD.Print("RPG57 PACT FIVE");await Press(Key.Escape);await Reload();await Meditation(false);await Original();
                Need(j.BankaiUnlocked&&!j.Proven(j.ActiveSchool!),"standard Tensa needs no optional pair");
                GD.Print("RPG57 TENSA PASS");GetTree().Quit();return;
            }
            Key Art(int id)=>Enum.Parse<Key>("Key"+j.KeyForArt(id));
            async Task Weave()
            {
                // Isolate the pair on a separate full-health patrol. Neither
                // clock nor SP nor target health is reset during this test.
                var target=foes.Single(f=>f.WorldId==4);target.Delay=20;
                await Aim(target,3);
                await Until(()=>recovery<=0&&pending==null,45,"recover before opener");
                int hp=target.Hp;
                await Press(Art(11));
                Need(target.Hp<hp&&extraCooldowns[11]>0&&!release.CanInvokeReforgedBankai(j),"opener alone");
                await Until(()=>recovery<=0,35,"opener recovery");
                int uses=j.ArtUses(1);await Press(Art(1));
                Need(j.ArtUses(1)==uses+1&&!release.CanInvokeReforgedBankai(j),"core alone");
                await Until(()=>recovery<=0,35,"core recovery");
                await Until(()=>hud.SchoolLinkReady,10,"live link cue");
                int last=target.Hp;Need(last>0&&sequence.Marked(target,time),"qualified link");
                await Press(Art(12));
                Need(target.Hp<last&&extraCooldowns[12]>0&&j.Proven(j.ActiveSchool!),"live primary finale");
                SaveJourney();Need(saveAt==0,"archive mastery");
            }
            Need(!j.TwinZangetsuUnlocked&&j.BankaiUnlocked,"Bankai alone");
            release.Land(true,false,false,false);await Press(Key.V);
            await Weave();await Reload();
            Need(j.TwinZangetsuUnlocked&&!j.TwinZangetsuSelected,"mastery never auto-selects");
            GD.Print(demi?"RPG57 DEMI LIVE":"RPG57 WEAVE LIVE");
            await Arsenal();await Starts("Original Zangetsu · switch to twin");
            if(demi)await Starts("Twin Shikai · switch to Demi path");
            await Press(Key.Escape);await Reload();
            Need(j.TwinZangetsuSelected&&j.DemiHollowSelected==demi,"explicit G choice saved");
            await Meditation(true);
            await Journal(demi?"Charge with live hits, then V":"Twin Shikai has no second V");
            release.Land(true,false,false,false);await Press(Key.V);await Press(Key.V);
            Need(release.TrueTwin&&release.DemiPath==demi&&!release.Bankai&&!release.DemiActive,"no direct second V");
            if(!demi)
            {
                await Journal("Switch to Demi, then to Original");
                GD.Print("RPG57 TWIN BLOCK");
                await Reload();await Arsenal();await Starts("Twin Shikai · switch to Demi path");
                await Starts("Demi path (solo) · switch to original");await Press(Key.Escape);await Reload();
                Need(!j.TwinZangetsuSelected&&j.TwinZangetsuUnlocked,"return to original retains earned choice");
                await Meditation(false);await Original();GD.Print("RPG57 ORIGINAL PASS");GetTree().Quit();return;
            }
            await Journal("LMB counter the same foe");
            var hunter=foes.Single(f=>f.WorldId==1);
            await Aim(hunter,1.85f);
            await Until(()=>hunter.Windup>0&&hunter.Windup<=.08f&&InsideAttack(hunter),220,"incoming attack");
            void Mouse(MouseButton b,bool down)=>Input.ParseInputEvent(new InputEventMouseButton{ButtonIndex=b,Pressed=down});
            Mouse(MouseButton.Right,true);
            await Until(()=>counterTarget==hunter&&flow.CounterUntil>time,16,"actual parry");
            Mouse(MouseButton.Right,false);await Wait(1);
            Need(!release.DemiPrimed,"parry is not a counter");
            Mouse(MouseButton.Left,true);await Wait(1);Mouse(MouseButton.Left,false);
            await Until(()=>release.DemiPrimed,40,"confirmed counter");
            Need(hunter.Hp<hunter.Max&&!release.DemiActive,"own foe damaged");
            await Journal("Awaken Demi-Hollow now");GD.Print("RPG57 COUNTER NOW");
            await Press(Key.V);await Press(Key.V);
            Need(release.DemiActive&&!release.Bankai,"no Reforged before pair");
            await Journal($"{j.KeyForArt(11)} opener → {j.KeyForArt(1)} core art → {j.KeyForArt(12)} finale");
            await Weave();
            Need(release.CanInvokeReforgedBankai(j),"first qualified pair spent");
            await Journal("Invoke Reforged Bankai");GD.Print("RPG57 PAIR NOW");
            await Press(Key.V);Need(release.Bankai&&release.ReforgedBankai&&!release.TrueTwin,"advanced via V");
            await Journal("Reforged Bankai active");
            float remaining=release.Remaining;await Press(Key.V);
            Need(release.Remaining<remaining&&!release.TwinPairReady,"no refresh on repeated V");
            await Reload();
            Need(j.DemiHollowSelected&&!release.DemiPrimed&&!release.ReforgedBankai,"preference only persists");
            await Journal("Charge with live hits, then V");GD.Print("RPG57 REFORGED PASS");GetTree().Quit();
        }
        catch(Exception ex){GD.PrintErr("RPG57 FAIL "+ex);GetTree().Quit(1);}
    }
}
