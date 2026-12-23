using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

// Native-only actual combat fixture. Requires the staged Hihiō and twin
// Zangetsu changes. Strong sandbox path guard; no normal player slot touched.
public partial class OptionalFormGameplayCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/optional-form-test"));
        string profile=Path.GetFullPath(ProjectSettings.GlobalizePath("user://"));
        if(DisplayServer.GetName()!="headless" ||
            !profile.StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PushError("Use headless .godot/optional-form-test isolated data profile.");
            SetPhysicsProcess(false);
            GetTree().Quit(1);
            return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckOptionalFormsGameplay).CallDeferred();
    }
}

public partial class Expedition
{
    protected async void CheckOptionalFormsGameplay()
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

        // The user-selected legacy form should add exactly one 12 SP payout
        // per real primary ground finisher, not one for each AoE victim.
        // Unlike the twin special reward, Hihiō intentionally can reward
        // a second genuinely earned melee finisher in the same release.
        async Task<(int primaryDamage,int splashDamage,float spiritDelta)> GroundCombo(bool whiff=false)
        {
            for(int step=1;step<=3;step++)
            {
                Check(recovery<=.001f,"basic recovery");
                Check(body.IsOnFloor()&&!InFlight,"ground basic");
                focus=primary;
                if(step==3)
                {
                    energy=40;
                    if(whiff){primary.Hp=secondary.Hp=0;focus=null;}
                }
                int hp=primary.Hp,other=secondary.Hp;
                float sp=energy;
                Attack(0);
                Check(flow.Step==step&&!flow.Aerial&&!flow.Countering,"actual ground combo step "+step);
                if(whiff && step==3)
                {
                    Check(pending==null,"miss should not queue contact");
                    await Step(Mathf.CeilToInt((flow.Beat.Recovery+.03f)*60));
                    Check(Near(energy,sp),"miss awarded legacy spirit");
                    return(0,0,energy-sp);
                }
                Check(pending!=null,"ground contact queued");
                await Step(Mathf.CeilToInt((flow.Beat.Contact+.025f)*60));
                Check(pending==null&&primary.Hp<hp,"actual contact step "+step);
                int damage=hp-primary.Hp, splashDamage=other-secondary.Hp;
                float delta=energy-sp;
                await Step(Mathf.CeilToInt((Mathf.Max(0,recovery)+.025f)*60));
                if(step==3)return(damage,splashDamage,delta);
            }
            throw new Exception("combo incomplete");
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            j=PrepareGraduate();
            wardrobe=Wardrobe.Starter(1);
            // Save slot and baseline are created only INSIDE verified sandbox.
            characterPath=characters.Create(j,wardrobe);
            Check(characterPath!=null,"isolated actual character slot");
            var safePath=Path.GetFullPath(characterPath!);
            var profile=Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            Check(safePath.StartsWith(profile,StringComparison.OrdinalIgnoreCase),"isolated character location");
            Build();SetupNetwork();
            await WaitFrames(4);

            // Earn each school proof through actual world combat before test-run
            // mode, which deliberately suppresses normal school mastery writes.
            Study("Spine Whip");
            Check(!j.LegacyZabimaruUnlocked,"legacy locked before proof");
            await ResetRound();BeginForm(false);
            await Pair(false);
            Check(j.LegacyZabimaruUnlocked,"legacy unlock via real paired contact");
            release.Tick(ReleaseState.Duration);EndRegalia();
            Study("Night Arc");
            Check(!j.TwinZangetsuUnlocked,"twin locked before proof");
            await ResetRound();BeginForm(false);
            await Pair(true);
            Check(j.TwinZangetsuUnlocked,"twin unlock via real 11 + core art + 12");
            release=new();EndRegalia();
            Check(j.SelectTwinZangetsu(false),"restore default");
            string baseline=Path.Combine(profile,"optional-form-baseline.json");
            Check(j.Save(baseline),"sandbox baseline save");
            SaveJourney();
            byte[] baselineBytes=File.ReadAllBytes(baseline);
            byte[] characterBytes=File.ReadAllBytes(safePath);
            GD.Print("OPTIONAL FORM ACTUAL MASTERY COMPLETE 2/2");

            async Task LoadCase(string school,bool legacy=false,bool twin=false)
            {
                j=Journey.Load(baseline);
                Check(j.BankaiUnlocked && j.LegacyZabimaruUnlocked && j.TwinZangetsuUnlocked,"baseline unlocks");
                j.StartTestRun();
                release=new();EndRegalia();
                Study(school);
                if(school=="Spine Whip")Check(j.SelectLegacyZabimaru(legacy),"legacy preference");
                if(school=="Night Arc")Check(j.SelectTwinZangetsu(twin),"twin preference");
                await ResetRound();
            }

            // Same saved state, same world target and real Shikai casts:
            // earlier Zangetsu vs true twin. Must match exact primary+splash damage.
            await LoadCase("Night Arc");
            BeginForm(false);
            Check(!release.TrueTwin && !release.Bankai,"original Shikai");
            var normal=await Pair(true);
            GD.Print($"NORMAL ZANGETSU actual primary={normal.primaryDamage}, splash={normal.splashDamage}, SP={normal.spiritDelta:F1}, dash={normal.stepAfter:F2}");

            await LoadCase("Night Arc",twin:true);
            BeginForm(false);
            Check(release.TrueTwin && !release.Bankai && release.TwinPairReady,"selected twin active");
            float remaining=release.Remaining;
            ActivateRelease(); // explicitly must NOT invoke a fabricated true Tensa
            Check(release.TrueTwin&&!release.Bankai&&Near(remaining,release.Remaining)&&
                hud.Message.Contains("Twin Shikai"),"V advanced twin or reset its timer");
            var first=await Pair(true);
            Check(first.primaryDamage==normal.primaryDamage&&first.splashDamage==normal.splashDamage,
                "true twin changed damage");
            Check(Near(first.spiritDelta,normal.spiritDelta+15)&&Near(first.stepAfter,0)&&normal.stepAfter>.5f,
                "first true paired utility not exactly +15 SP / step");
            Check(!release.TwinPairReady,"first qualified reward was not spent");
            GD.Print($"TRUE TWIN first actual primary={first.primaryDamage}, splash={first.splashDamage}, SP={first.spiritDelta:F1}, dash={first.stepAfter:F2}");
            // Let actual cooldowns finish, not manually force a second art.
            int wait=0;
            while((extraCooldowns[11]>.001f||extraCooldowns[12]>.001f||recovery>.001f)&&wait++<450)
                await Step(1);
            Check(Released&&release.TrueTwin&&wait<450,"could not reach second real pair");
            energy=100;
            var second=await Pair(true);
            Check(Near(second.spiritDelta,normal.spiritDelta)&&second.stepAfter>.5f&&!release.TwinPairReady,
                "twin payout repeated within one release");
            // Real training ranks may legitimately move between cast sequences;
            // exact damage equivalence is the FIRST replay from fresh identical saves.
            GD.Print($"TRUE TWIN second actual SP={second.spiritDelta:F1}, dash={second.stepAfter:F2}");
            release.Tick(ReleaseState.Duration);
            Check(!release.TrueTwin&&!release.Bankai&&!release.TwinPairReady,"twin expiry reset");

            // A genuine unqualified cast: damage, no bonus, reward remains armed.
            await LoadCase("Night Arc",twin:true);
            BeginForm(false);
            energy=60;dash=.8f;
            int oldHp=primary.Hp;
            CastTechnique(12); // no setup
            Check(primary.Hp<oldHp && Near(energy-60,normal.spiritDelta) && dash>.5f &&
                release.TwinPairReady,"unqualified finale spent or granted twin utility");
            GD.Print("TRUE TWIN unqualified actual hit retained reward");

            // Replay confirmed ground contacts with the same school/default save.
            await LoadCase("Spine Whip");
            BeginForm(true);
            Check(!release.LegacyZabimaru,"true Sōō remains default");
            var soo=await GroundCombo();
            Check(soo.splashDamage>0,"ordinary Bankai finisher splash absent");
            var sooSecond=await GroundCombo();
            Check(sooSecond.splashDamage>0,"ordinary second finisher splash absent");

            await LoadCase("Spine Whip",legacy:true);
            BeginForm(true);
            Check(release.LegacyZabimaru,"solo Hihiō active");
            var hihio=await GroundCombo();
            Check(hihio.primaryDamage<soo.primaryDamage&&hihio.splashDamage>0,
                "legacy damage tradeoff or splash incorrect");
            Check(Near(hihio.spiritDelta,soo.spiritDelta+12),"legacy did not award exactly once on real multi-target finisher");
            GD.Print($"LEGACY actual Sōō primary={soo.primaryDamage}, Hihiō primary={hihio.primaryDamage}, splash={hihio.splashDamage}, SP={hihio.spiritDelta:F1}");
            var hihioSecond=await GroundCombo();
            Check(hihioSecond.splashDamage>0 && Near(hihioSecond.spiritDelta,sooSecond.spiritDelta+12),
                "legacy second earned grounded finisher did not award exactly once");
            // Miss the third strike in a fresh combo in the same live window.
            await GroundCombo(whiff:true);
            Check(Released&&release.LegacyZabimaru,"legacy ended unexpectedly");

            // Simulate the actual application Online/OnlineHost state only
            // around ActivateRelease. No sockets/listeners needed; proves the
            // production activation gate, not an end-to-end network handshake.
            foreach(string school in new[]{"Spine Whip","Night Arc"})
            {
                await LoadCase(school,legacy:school=="Spine Whip",twin:school=="Night Arc");
                Online=true;OnlineHost=true;
                try
                {
                    BeginForm(true);
                    Check(!release.LegacyZabimaru&&!release.TrueTwin&&release.Bankai,
                        "party gate did not fall back to original "+school);
                    Check(school=="Spine Whip"?j.LegacyZabimaruSelected:j.TwinZangetsuSelected,
                        "party gate discarded solo preference");
                    Check(release.BankaiBonus(100)==25,"party changed default Bankai damage");
                }
                finally{Online=OnlineHost=false;}
                GD.Print("OPTIONAL FORM PARTY ACTIVATION GUARD PASS "+school+" (simulated host state)");
            }

            // Actual SaveJourney must respect IsTestRun after each fresh load.
            SaveJourney();
            Check(File.ReadAllBytes(baseline).SequenceEqual(baselineBytes),"baseline mutated during testing");
            Check(File.ReadAllBytes(safePath).SequenceEqual(characterBytes),"isolated character slot mutated during test runs");
            Check(saveAt==0,"unexpected pending save");
            GD.Print("OPTIONAL FORM GAMEPLAY COMPLETE: live mastery, damage parity, one-shot utility, multi-hit reward, V guard, simulated party defaults, save isolation");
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
