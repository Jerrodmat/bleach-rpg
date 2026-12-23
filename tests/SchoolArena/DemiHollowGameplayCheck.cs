using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

// Native-only actual combat fixture. Demi-Hollow chosen through real twin mastery. Strong sandbox path guard; no normal player slot touched.
public partial class DemiHollowGameplayCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/demi-form-test"));
        string profile=Path.GetFullPath(ProjectSettings.GlobalizePath("user://"));
        if(DisplayServer.GetName()!="headless" ||
            !profile.StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PushError("Use headless .godot/demi-form-test isolated data profile.");
            SetPhysicsProcess(false);
            GetTree().Quit(1);
            return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckDemiHollowGameplay).CallDeferred();
    }
}

public partial class Expedition
{
    protected async void CheckDemiHollowGameplay()
    {
        const float dt=1f/60f;
        const int targetHp=100000;
        static void Check(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
        }
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.035f;

        // Progression preconditions use the real quest methods, not anonymous
        // JSON bit injection. School mastery is earned below by actual live casts.
        static BellflowerTrial WinBell(int rank)
        {
            var q=new BellflowerTrial(rank);
            for(int i=0;i<q.Goal;i++){q.Tick(q.Impact);Check(q.Answer(),"Bell answer");}
            Check(q.Won,"Bell complete");
            return q;
        }
        static ReleaseState ChargedShikai()
        {
            var r=new ReleaseState();
            r.Land(true,false,false,false);
            Check(r.Start(),"Shikai starts");
            return r;
        }
        static Journey PrepareGraduate()
        {
            var state=Journey.Begin(1);
            Check(state.AcceptOpening(),"accept");
            Check(state.FinishOpeningFight().Length>0,"opening fight");
            Check(state.ReadStory(0).Length>0,"story");
            Check(state.FinishOpeningFight().Length>0,"ambush");
            state.OriginHit(0,1,false,false,1);
            state.OriginHit(1,1,false,false,2);
            state.OriginHit(0,3,false,false,1);
            Check(state.TrialMovesComplete,"origin trials");
            Check(state.AcceptBellflower(WinBell(1)),"first Bellflower");
            Check(state.DemonstrateShikai(ChargedShikai()),"show Shikai");
            Check(state.CrossOpening().Length>0,"graduate");
            Check(state.ReadStory(1).Length>0,"chapter two");
            Check(state.BeginBankaiQuest(),"Bankai quest");
            Check(state.AcceptBellflower(WinBell(2)),"bond 2");
            var r=ChargedShikai();
            Check(state.RecordShikaiHit(1,false,false,r),"proof 1");
            Check(state.RecordShikaiHit(2,false,false,r),"proof 2");
            Check(state.RecordShikaiHit(0,true,false,r),"proof 3");
            for(int realm=0;realm<2;realm++)
            {
                state.Travel(realm);state.Investigate();
                for(int i=0;i<state.Goal;i++)state.Defeat();
                Check(state.BossReady,"guardian ready");
                state.Defeat(true);
                Check(state.Cleared==realm+1,"guardian proof");
            }
            Check(state.CompleteBankai(WinBell(3)) && state.BankaiUnlocked,"real Bankai progress");
            state.Travel(0);
            return state;
        }

        async Task WaitFrames(int frames)
        {
            for(int i=0;i<frames;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }

        // Advance real game clocks/cooldown/contact/release and native body
        // physics, but deliberately don't run uncontrolled enemy AI or passive
        // SP regeneration. Resource deltas are measured at one action boundary.
        async Task Step(int frames)
        {
            for(int i=0;i<frames;i++)
            {
                await WaitFrames(1);
                time+=dt;
                recovery=Mathf.Max(0,recovery-dt);
                dodge=Mathf.Max(0,dodge-dt);
                dash=Mathf.Max(0,dash-dt);
                ward=Mathf.Max(0,ward-dt);
                TickRelease(dt);
                for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                for(int k=5;k<extraCooldowns.Length;k++)extraCooldowns[k]=Mathf.Max(0,extraCooldowns[k]-dt);
                body.Velocity=new(0,Mathf.Max(-2,body.Velocity.Y-21*dt),0);
                body.MoveAndSlide();
                Contact();
                player.Pose(time,dt,false,guard);
            }
        }

        void Study(string key)
        {
            int index=Array.FindIndex(j.Schools,s=>s.Name==key);
            Check(index>=0 && j.Study(index) && j.ActiveSchool?.Name==key,"actual Study "+key);
            RefreshSkills();
        }

        Foe primary=null!, secondary=null!;
        Vector3 origin=new(0,0,-10);
        async Task ResetRound(bool splash=true)
        {
            release=new();EndRegalia();ResetFlow();ResetReiatsu();
            guard=false;ward=dodge=dash=recovery=0;
            time=10f;life=MaxLife;energy=100;saveAt=0;
            Array.Clear(cooldown);Array.Clear(extraCooldowns);
            body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            yaw=0;player.Root.Rotation=Vector3.Zero;
            primary=foes[2];secondary=foes[1];
            foreach(var f in foes)
            {
                f.Recover();ClearWarning(f);f.ClearArt();
                f.Respawn=0;f.Delay=40;
                f.Hp=0;f.A.Root.Hide();
            }
            primary.Hp=primary.Max=targetHp;
            primary.A.Pos=origin+Vector3.Forward*2.6f;
            primary.A.Root.Show();
            secondary.Hp=splash?targetHp:0;secondary.Max=targetHp;
            secondary.A.Pos=origin+new Vector3(.85f,0,-3.3f);
            if(splash)secondary.A.Root.Show();
            focus=primary;
            await Step(10);
            Check(body.IsOnFloor()&&!InFlight,"arena body not grounded");
            Check(!Friendly(primary)&&!Shielded(primary)&&ClearTownPath(body.Position,primary.A.Pos),"primary lane");
            if(splash)Check(!Friendly(secondary)&&ClearTownPath(body.Position,secondary.A.Pos),"splash lane");
            Check(!Released,"round begins inactive");
        }

        void BeginForm(bool bankai)
        {
            release.Land(true,false,false,false);
            ActivateRelease(); // actual Expedition release path, not forced visual
            Check(Released && !release.Bankai,"actual first V");
            if(bankai)
            {
                ActivateRelease();
                Check(release.Bankai && Released,"actual second V -> Bankai");
            }
        }

        // Actual technique 11 + optional real core art + technique 12.
        // SchoolSequence, ApplyDamage and live mastery all run normally.
        async Task<(int primaryDamage,int splashDamage,float spiritDelta,float stepAfter)> Pair(bool weave)
        {
            Check(Released&&primary.Hp>0,"pair active primary");
            focus=primary;
            int before=primary.Hp;
            CastTechnique(11);
            Check(primary.Hp<before && extraCooldowns[11]>0,"actual opener hit");
            await Step(22);
            if(weave)
            {
                before=primary.Hp;
                Attack(1);
                Check(primary.Hp<before && cooldown[0]>0,"actual core art hit for Weave");
                await Step(24);
            }
            Check(recovery<=.001f && extraCooldowns[12]<=.001f,"finale ready");
            energy=60f;dash=.80f; // measure immediate actual cost/reward, step state
            int hp=primary.Hp,other=secondary.Hp;
            CastTechnique(12);
            Check(primary.Hp<hp && extraCooldowns[12]>0,"actual finale hit");
            if(secondary.Max==targetHp && other>0 && weave)
                Check(secondary.Hp<other,"actual Fan splash hit");
            return(hp-primary.Hp,other-secondary.Hp,energy-60f,dash);
        }

        // Simulated incoming damage boundary invokes the production
        // Hurt -> TryParry -> Perfect logic. The subsequent Attack and Contact
        // are actual native combat, not direct flag injection.
        async Task Counter(bool whiff=false)
        {
            Check(flow.RaiseGuard(time,Kendo.Window(Form,swordStyle)),"timed guard");
            guard=true;float hp=life;
            Hurt(10,primary);
            guard=false;
            Check(Near(life,hp)&&counterTarget==primary&&flow.CounterUntil>time,"actual parry did not create counter");
            Check(!release.DemiPrimed,"parry alone primed transformation");
            int before=primary.Hp;
            Attack(0);
            Check(flow.Countering&&pending!=null,"actual counter queued");
            if(whiff)primary.A.Pos=origin+Vector3.Forward*30;
            await Step(Mathf.CeilToInt((flow.Beat.Contact+.03f)*60));
            Check(pending==null,"contact did not resolve");
            Check(whiff?primary.Hp==before:primary.Hp<before,"counter contact or intentional miss wrong");
            await Step(Mathf.CeilToInt((Mathf.Max(0,recovery)+.03f)*60));
            Check(release.DemiPrimed==(release.DemiPath&&!whiff),"confirmed counter gate");
            if(whiff)primary.A.Pos=origin+Vector3.Forward*2.6f;
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            j=PrepareGraduate();wardrobe=Wardrobe.Starter(1);
            characterPath=characters.Create(j,wardrobe);
            Check(characterPath!=null,"isolated character slot");
            var safePath=Path.GetFullPath(characterPath!);
            var profile=Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            Check(safePath.StartsWith(profile,StringComparison.OrdinalIgnoreCase),"isolated character location");
            Build();SetupNetwork();
            await WaitFrames(4);
            Study("Night Arc");
            Check(!j.TwinZangetsuUnlocked,"no mastery yet");
            await ResetRound();BeginForm(false);
            await Pair(true);
            Check(j.TwinZangetsuUnlocked,"actual Night Arc mastery");
            release=new();EndRegalia();
            Check(j.SelectTwinZangetsu(true),"regular twin selection");
            string baseline=Path.Combine(profile,"demi-baseline.json");
            Check(j.Save(baseline),"isolated baseline");
            SaveJourney();
            byte[] baselineBytes=File.ReadAllBytes(baseline),characterBytes=File.ReadAllBytes(safePath);

            async Task LoadCase(bool demi)
            {
                j=Journey.Load(baseline);
                Check(j.TwinZangetsuUnlocked&&j.BankaiUnlocked,"baseline proof");
                j.StartTestRun();release=new();EndRegalia();
                Study("Night Arc");
                Check(demi?j.SelectDemiHollow():j.SelectTwinZangetsu(true),"select form");
                await ResetRound();
            }

            await LoadCase(false);BeginForm(false);
            Check(release.TrueTwin&&!release.DemiPath,"regular Twin remains selected");
            await Counter();
            energy=100;
            var regular=await Pair(true);
            Check(regular.stepAfter<.035f&&regular.splashDamage>0&&!release.TwinPairReady,"regular Twin reward and splash");
            GD.Print($"DEMI baseline actual regular primary={regular.primaryDamage}; splash={regular.splashDamage}; SP={regular.spiritDelta:F1}");

            await LoadCase(true);BeginForm(false);
            Check(release.DemiPath&&release.TrueTwin&&!release.DemiActive&&!release.TwinPairReady,"pretransform path");
            float remaining=release.Remaining;
            energy=37;dash=.83f;
            ActivateRelease();
            Check(!release.DemiActive&&Near(remaining,release.Remaining)&&Near(energy,37)&&dash>.80f,"premature V changed state");
            StartOnline(true,"not-a-port"); // invalid endpoint cannot contact any peer
            Check(panel!=null&&panel.FindChildren("*","Label",true,false).OfType<Label>()
                .Any(l=>l.Text.Contains("Let the solo form end"))&&!Online&&!OnlineBusy,"solo path did not block online");
            Close();
            energy=100;
            await Counter();
            remaining=release.Remaining;float spiritBefore=energy;dash=.82f;
            ActivateRelease(); // actual second V
            Check(release.DemiActive&&release.TrueTwin&&!release.Bankai&&Near(remaining,release.Remaining)&&
                Near(energy,spiritBefore)&&Near(dash,0)&&release.TwinPairReady,"Demi transformation changed clock/SP or failed step refresh");
            Check(player.RegaliaFx?.Visual.IsDemiHollow==true&&release.BankaiBonus(100)==0,"Demi visual or damage changed");
            dash=.84f;
            ActivateRelease();
            Check(Near(remaining,release.Remaining)&&Near(energy,spiritBefore)&&dash>.80f&&!release.Bankai,"duplicate V refreshed step or fabricated Bankai");
            energy=100;
            var transformed=await Pair(true);
            Check(transformed.primaryDamage==regular.primaryDamage&&transformed.splashDamage==regular.splashDamage&&
                Near(transformed.spiritDelta,regular.spiritDelta),"Demi damage or SP differed");
            Check(transformed.stepAfter>.5f&&!release.TwinPairReady&&!player.TwinCrossCue,"Demi repeated step or retained crossed pose");
            GD.Print($"DEMI actual transformed primary={transformed.primaryDamage}; splash={transformed.splashDamage}; SP={transformed.spiritDelta:F1}; one step at V");

            int wait=0;
            while((extraCooldowns[11]>.001f||extraCooldowns[12]>.001f||recovery>.001f)&&wait++<450)await Step(1);
            Check(Released&&release.DemiActive&&wait<450,"could not reach actual repeat pair");
            energy=100;
            var second=await Pair(true);
            Check(Near(second.spiritDelta,regular.spiritDelta-15)&&second.stepAfter>.5f&&!release.TwinPairReady,
                "transformed pair payout repeated");

            await LoadCase(true);BeginForm(false);
            await Counter(whiff:true);
            Check(!release.DemiPrimed,"miss primed Demi");
            remaining=release.Remaining;ActivateRelease();
            Check(!release.DemiActive&&Near(remaining,release.Remaining),"miss permitted V");

            await LoadCase(true);BeginForm(false);
            var pre=await Pair(true);
            Check(Near(pre.spiritDelta,regular.spiritDelta-15)&&pre.stepAfter>.5f&&!release.TwinPairReady,
                "pretransform paid regular twin reward");

            await LoadCase(true);BeginForm(false);
            await Counter();ActivateRelease();
            energy=60;dash=.8f;
            int oldHp=primary.Hp;CastTechnique(12); // no qualified setup
            Check(primary.Hp<oldHp&&Near(energy-60,regular.spiritDelta-15)&&dash>.5f&&release.TwinPairReady,
                "unqualified Demi used or awarded token");

            await LoadCase(true);
            Online=true;OnlineHost=true;
            try
            {
                BeginForm(true);
                Check(!release.TrueTwin&&!release.DemiPath&&!release.DemiActive&&release.Bankai&&j.DemiHollowSelected,
                    "party activated Demi or lost solo choice");
            }
            finally{Online=OnlineHost=false;}
            release.Tick(ReleaseState.Duration);EndRegalia();
            Check(!release.DemiPath&&!release.DemiPrimed&&!release.DemiActive&&!release.TwinPairReady,"expiry leak");
            SaveJourney();
            Check(File.ReadAllBytes(baseline).SequenceEqual(baselineBytes),"mutated baseline");
            Check(File.ReadAllBytes(safePath).SequenceEqual(characterBytes),"mutated isolated character");
            Check(saveAt==0,"unexpected pending save");
            GD.Print("DEMI GAMEPLAY COMPLETE: actual mastery, production parry and counter Contact, V gating, damage parity, single utility, pretransform/miss, simulated party guard, isolated save");
            GetTree().Quit();
        }
        catch(Exception ex)
        {
            saveAt=0;
            GD.PushError(ex.ToString());
            GetTree().Quit(1);
        }
    }
}
