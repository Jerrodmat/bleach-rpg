using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Cryptography;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

// Native-only actual combat fixture: real twin mastery, Demi pair and combined Bankai. Strong sandbox path guard; no normal player slot touched.
public partial class ReforgedBankaiGameplayCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/reforged-form-test"));
        string profile=Path.GetFullPath(ProjectSettings.GlobalizePath("user://"));
        if(DisplayServer.GetName()!="headless" ||
            !profile.StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PushError("Use headless .godot/reforged-form-test isolated data profile.");
            SetPhysicsProcess(false);
            GetTree().Quit(1);
            return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckReforgedBankaiGameplay).CallDeferred();
    }
}

public partial class Expedition
{
    protected async void CheckReforgedBankaiGameplay()
    {
        const float dt=1f/60f;
        const int targetHp=100000;
        static void Check(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
        }
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.035f;
        int exitCode=0;
        bool audioBaseline=OS.GetCmdlineUserArgs().Contains("audio-baseline");
        bool finaleBaseline=audioBaseline||OS.GetCmdlineUserArgs().Contains("finale-baseline");
        const string shikaiPcm="e3d8ed78db9894fe5bca1d6e0a66f677b3bee159aa5e2e86c8d99a016a77b0af";
        const string bankaiPcm="58884d2f0ba01d8df10ffdae4eea18f3f34ec3f2c716f18fa097f8737cd4531f";
        const string demiPcm="5ce63a6237a0e6f34b5403e4cfb9a796691f63ce7af5e7accd46ffa0a4217198";
        const string reforgedPcm="3c3f3a51fd19cabc51f15b3e2aad265cdef44fdb79d453fd6587b9dbe758ff95";
        static string Sha(byte[] pcm)=>Convert.ToHexString(SHA256.HashData(pcm)).ToLowerInvariant();
        AudioStreamPlayer[] SoundPool()=>audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
        void ClearAudio(){foreach(var p in SoundPool()){p.Stop();p.Stream=null;}}
        void SilentAudio()=>Check(SoundPool().All(p=>p.Stream==null),"Blocked action or non-event emitted a sound");
        void CheckActivationAudio(string hash,string label,bool pressureBurst=false)
        {
            var pool=SoundPool();var voices=pool.Where(p=>p.Stream!=null).ToArray();
            Check(pool.Length==8&&voices.Length==1,"Exactly one actual V voice: "+label);
            var owner=voices[0];var clip=owner.Stream as AudioStreamWav;
            Check(clip!=null&&clip.MixRate==44100&&!clip.Stereo&&clip.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                Sha(clip.Data)==hash&&Mathf.IsEqualApprox(owner.PitchScale,1)&&Mathf.IsEqualApprox(owner.VolumeDb,-6),
                "Actual release PCM/mix: "+label);
            if(pressureBurst)
            {
                // Existing protected family must keep the accepted V tail
                // under real pooled transient saturation, no ninth voice.
                for(int i=0;i<12;i++)audio.Play(AnimeSfxKind.SwordSlash,1f,-11f);
                Check(owner.Stream==clip&&owner.Playing&&SoundPool().Length==8,
                    "Protected hybrid activation lost under ordinary burst");
                ClearAudio();
            }
            GD.Print("REFORGED AUDIO "+label+" SHA="+hash);
        }

        var finaleIds=new System.Collections.Generic.Dictionary<string,ulong>();
        void CheckTechniqueAudio(bool finale,string label)
        {
            string hash=release.Bankai?
                (finale?"83730f813f47e290d27f6b6a4f6fdb48aa7ce5cfeb8be969a770934aa04fecc8":
                        "c9828a450e1b4df967f9901dd1b0427942e1ab70275c5031d6d7a53fa6c42ec9"):
                (finale?"be690a01a576f02a966667dc20c4d1c8d20e0e47d2e3fce5ca97b3436a0365a4":
                        "2b13c557d6b0e314bef712aa7b9e1b5ba025614a53966586349926ef4f86a308");
            bool demi=finale&&Released&&release.TrueTwin&&release.DemiActive&&!release.Bankai;
            bool cross=finale&&Released&&release.TrueTwin&&!release.DemiActive&&!release.Bankai;
            if(demi)hash=finaleBaseline?
                "20e7d4071dec0f898cc6f57b7c6a7c74e1264c58eaf5e429dfdf92f6a0349c23":
                "113651e09389c0d6a8cc133293e8fdf263e9602a973a6d2e459169112ce57336";
            else if(cross&&!finaleBaseline)hash="45c61998d46a2ef9cf79bf56bf54b20c3e1f6321c0351e2f450a5ae261d85b59";
            var pool=SoundPool();var voices=pool.Where(p=>p.Stream!=null).ToArray();
            Check(pool.Length==8&&voices.Length==1,"Exactly one accepted Night Arc cast cue: "+label);
            var owner=voices[0];var clip=owner.Stream as AudioStreamWav;
            Check(clip!=null&&clip.MixRate==44100&&!clip.Stereo&&clip.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                Sha(clip.Data)==hash&&Mathf.IsEqualApprox(owner.PitchScale,demi?.94f:1)&&
                Mathf.IsEqualApprox(owner.VolumeDb,demi?-8:-5),
                "Exact Night Arc material/mix: "+label);
            ulong identity=clip!.GetInstanceId();
            if(finaleIds.TryGetValue(hash,out ulong old))Check(identity==old,"Prewarmed Night Arc resource rebuilt");
            else finaleIds[hash]=identity;
            GD.Print("NIGHT ARC FINALE AUDIO "+label+" SHA="+hash+" voices=1");
        }
        void CheckHybridMesh(HashSet<ulong> previous)
        {
            if(!release.TrueTwin||release.Bankai)return;
            string fx=release.DemiActive?"ZanDemiCrescentFx":"ZanJujishoFx";
            Check(worldActors.GetChildren().OfType<MeshInstance3D>().Any(n=>
                !previous.Contains(n.GetInstanceId())&&n.Name.ToString()==fx&&n.Mesh!=null),
                "Actual same-frame hybrid finale visual "+fx);
        }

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
            ClearAudio();
            ActivateRelease(); // actual Expedition release path, not forced visual
            Check(Released && !release.Bankai,"actual first V");
            CheckActivationAudio(shikaiPcm,"initial/Twin Shikai");
            if(bankai)
            {
                ClearAudio();
                ActivateRelease();
                Check(release.Bankai && Released,"actual second V -> Bankai");
                CheckActivationAudio(bankaiPcm,"classic Bankai");
            }
        }

        // Actual technique 11 + optional real core art + technique 12.
        // SchoolSequence, ApplyDamage and live mastery all run normally.
        async Task<(int primaryDamage,int splashDamage,float spiritDelta,float stepAfter)> Pair(bool weave)
        {
            Check(Released&&primary.Hp>0,"pair active primary");
            focus=primary;
            int before=primary.Hp;
            ClearAudio();CastTechnique(11);
            Check(primary.Hp<before && extraCooldowns[11]>0,"actual opener hit");
            CheckTechniqueAudio(false,"actual opener");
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
            var beforeMesh=worldActors.GetChildren().OfType<MeshInstance3D>().Select(n=>n.GetInstanceId()).ToHashSet();
            ClearAudio();CastTechnique(12);
            Check(primary.Hp<hp && extraCooldowns[12]>0,"actual finale hit");
            if(secondary.Max==targetHp && other>0 && weave)
                Check(secondary.Hp<other,"actual Fan splash hit");
            CheckTechniqueAudio(true,release.DemiActive?"actual Demi finale":release.TrueTwin?"actual Jujisho":"actual ordinary finale");
            CheckHybridMesh(beforeMesh);
            var outcome=(hp-primary.Hp,other-secondary.Hp,energy-60f,dash);
            int postHit=primary.Hp,postOther=secondary.Hp;float sp=energy,cd=extraCooldowns[12],clock=release.Remaining;
            ClearAudio();CastTechnique(12);SilentAudio();
            Check(primary.Hp==postHit&&secondary.Hp==postOther&&energy==sp&&extraCooldowns[12]==cd&&release.Remaining==clock,
                "Actual immediate duplicate blocked by existing recovery/cooldown");
            await WaitFrames(8);SilentAudio();
            Check(primary.Hp==postHit&&secondary.Hp==postOther&&energy==sp&&extraCooldowns[12]==cd&&release.Remaining==clock,
                "No additional timed sound, hit, reward or simulation clock");
            return outcome;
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
            Check(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286",
                "Actual V3 bank pin");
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
            string baseline=Path.Combine(profile,"reforged-baseline.json");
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

            await LoadCase(false);
            Check(j.SelectTwinZangetsu(false),"classic selection");
            BeginForm(true);
            Check(release.Bankai&&!release.ReforgedBankai,"classic remains default Bankai");
            var classic=await Pair(true);
            float ordinaryBankaiClock=ReleaseState.Duration;
            GD.Print($"REFORGED classic baseline={classic.primaryDamage}/{classic.splashDamage}; SP={classic.spiritDelta:F1}");

            await LoadCase(false);BeginForm(false);
            Check(release.TrueTwin&&!release.DemiPath,"regular Twin remains independent");
            var twin=await Pair(true);
            float remaining=release.Remaining;
            ClearAudio();ActivateRelease();SilentAudio();
            Check(release.TrueTwin&&!release.Bankai&&!release.ReforgedBankai&&Near(remaining,release.Remaining),
                "regular Twin received unwanted new Bankai");

            await LoadCase(true);BeginForm(false);
            Check(release.DemiPath&&release.TrueTwin&&!release.DemiActive,"Demi selection");
            remaining=release.Remaining;
            ClearAudio();ActivateRelease();SilentAudio();
            Check(!release.DemiActive&&!release.ReforgedBankai&&Near(remaining,release.Remaining),"unprimed V advanced");
            energy=100;await Counter();
            remaining=release.Remaining;float spiritBeforeDemi=energy;
            ClearAudio();ActivateRelease();
            CheckActivationAudio(audioBaseline?shikaiPcm:demiPcm,"Demi-Hollow actual V",true);
            Check(Near(release.Remaining,remaining)&&Near(energy,spiritBeforeDemi),
                "Demi reveal changed existing clock or SP");
            Check(release.DemiActive&&release.TrueTwin&&!release.Bankai&&release.TwinPairReady,"actual Demi awakening");
            remaining=release.Remaining;
            ClearAudio();ActivateRelease();SilentAudio();
            Check(release.DemiActive&&!release.Bankai&&Near(remaining,release.Remaining),
                "third V before actual pair bypassed gate");
            energy=60;
            var demi=await Pair(true);
            Check(!release.TwinPairReady&&release.CanInvokeReforgedBankai(j),"live qualified pair did not ready true Bankai");
            Check(!release.CanInvokeReforgedBankai(j,false),"online gate ignored");
            Check(release.NextForm(j).Contains("Reforged Bankai"),"new ready stage absent from HUD");
            energy=37;dash=.82f;
            float finaleCooldown=extraCooldowns[12],openerCooldown=extraCooldowns[11];
            var oldLeft=player.TwinBladeSocket!.GetNode<Node3D>("Canon_Zangetsu_TrueTwin_Left");
            ClearAudio();ActivateRelease(); // actual fourth V: classic duration / energy path, no new reward.
            CheckActivationAudio(audioBaseline?bankaiPcm:reforgedPcm,"Reforged Bankai actual V",true);
            Check(release.Bankai&&release.ReforgedBankai&&!release.TrueTwin&&!release.DemiPath&&!release.DemiActive&&
                !release.TwinPairReady&&Near(release.Remaining,ordinaryBankaiClock)&&Near(energy,100)&&Near(dash,.82f)&&
                Near(extraCooldowns[12],finaleCooldown)&&Near(extraCooldowns[11],openerCooldown),
                "reforged Bankai did not use exactly ordinary Bankai duration/energy or changed cooldowns");
            Check(player.RegaliaFx?.Visual.IsReforgedBankai==true&&oldLeft.IsQueuedForDeletion()&&
                !player.TwinBladeSocket.HasNode("Canon_Zangetsu_TrueTwin_Left"),"combined blade did not replace real left grip");
            Check(release.BankaiBonus(100)==25&&!release.ClaimTwinPair(true)&&!release.TryInvokeReforgedBankai(j,true),
                "new Bankai granted extra damage or recycled pair");
            remaining=release.Remaining;energy=59;
            ClearAudio();ActivateRelease();SilentAudio();
            Check(Near(remaining,release.Remaining)&&Near(energy,59),"duplicate V reset new Bankai");
            StartOnline(true,"not-a-port");
            Check(panel!=null&&panel.FindChildren("*","Label",true,false).OfType<Label>()
                .Any(l=>l.Text.Contains("Let the solo form end"))&&!Online&&!OnlineBusy,"reforged solo form allowed online");
            Close();

            int wait=0;
            while((extraCooldowns[11]>.001f||extraCooldowns[12]>.001f||recovery>.001f)&&wait++<450)await Step(1);
            Check(Released&&release.ReforgedBankai&&wait<450,"reforged actual cast time");
            // Match the same live target environment as the classic control.
            // Keep the real release/cooldowns and prior verified pair history.
            ResetFlow();ResetReiatsu();
            primary.Recover();secondary.Recover();
            primary.Hp=secondary.Hp=targetHp;
            primary.A.Pos=origin+Vector3.Forward*2.6f;
            secondary.A.Pos=origin+new Vector3(.85f,0,-3.3f);
            focus=primary;
            energy=100;
            var reforged=await Pair(true);
            Check(reforged.primaryDamage==classic.primaryDamage&&reforged.splashDamage==classic.splashDamage&&
                Near(reforged.spiritDelta,classic.spiritDelta)&&reforged.stepAfter>.50f&&!release.TwinPairReady&&
                !player.TwinCrossCue,"reforged actual casts deviated from classic Bankai damage/reward");
            GD.Print($"REFORGED actual damage={reforged.primaryDamage}/{reforged.splashDamage}; SP={reforged.spiritDelta:F1}; same Bankai balance");

            // Real unqualified and repeated Demi casts retain the same
            // visual/audio identity but cannot pay the once-use pair twice.
            await LoadCase(true);BeginForm(false);await Counter();
            ClearAudio();ActivateRelease();
            CheckActivationAudio(audioBaseline?shikaiPcm:demiPcm,"Demi replay control V");
            energy=0;ClearAudio();int beforeBlocked=primary.Hp;float beforeClock=release.Remaining;
            CastTechnique(12);SilentAudio();
            Check(primary.Hp==beforeBlocked&&energy==0&&release.Remaining==beforeClock&&
                extraCooldowns[12]==0&&release.TwinPairReady,"Blocked low-SP hybrid finale");
            energy=60;dash=.8f;
            var oldMesh=worldActors.GetChildren().OfType<MeshInstance3D>().Select(n=>n.GetInstanceId()).ToHashSet();
            ClearAudio();int beforeUnqualified=primary.Hp;CastTechnique(12);
            Check(primary.Hp<beforeUnqualified&&release.TwinPairReady&&Near(energy-60,twin.spiritDelta-15),
                "Real unqualified Demi retains original reward gate");
            CheckTechniqueAudio(true,"actual unqualified Demi");CheckHybridMesh(oldMesh);
            ClearAudio();await WaitFrames(8);SilentAudio();
            // New real release, rather than extending the 12s Shikai clock
            // just to cram both controls into the same transformation.
            await LoadCase(true);BeginForm(false);await Counter();
            ClearAudio();ActivateRelease();
            CheckActivationAudio(audioBaseline?shikaiPcm:demiPcm,"Demi repeat control V");
            energy=100;var firstDemi=await Pair(true);
            Check(!release.TwinPairReady&&Near(firstDemi.spiritDelta,demi.spiritDelta),"Real qualified Demi one payout");
            int reuse=0;
            while((extraCooldowns[11]>.001f||extraCooldowns[12]>.001f||recovery>.001f)&&reuse++<450)await Step(1);
            Check(Released&&release.DemiActive&&reuse<450,"Actual repeated cast time");
            energy=100;var nextDemi=await Pair(true);
            Check(!release.TwinPairReady&&Near(nextDemi.spiritDelta,twin.spiritDelta-15)&&
                release.CanInvokeReforgedBankai(j),"Real repeat cue but no second reward");

            await LoadCase(true);Online=true;OnlineHost=true;
            try
            {
                BeginForm(true);
                Check(!release.TrueTwin&&!release.DemiPath&&!release.ReforgedBankai&&release.Bankai&&j.DemiHollowSelected,
                    "party activated local combined form or lost preference");
            }
            finally{Online=OnlineHost=false;}
            release.Tick(ReleaseState.Duration);EndRegalia();
            Check(!release.Active&&!release.ReforgedBankai&&!release.TrueTwin&&!release.DemiPath&&!release.TwinPairReady,"expiry leak");
            SaveJourney();
            Check(File.ReadAllBytes(baseline).SequenceEqual(baselineBytes),"mutated baseline");
            Check(File.ReadAllBytes(safePath).SequenceEqual(characterBytes),"mutated isolated character");
            Check(saveAt==0,"unexpected pending save");
            Check(finaleIds.Count==(finaleBaseline?5:6),"Actual distinct prewarmed opener/finale control coverage");
            GD.Print($"NIGHT ARC FINALE AUDIO {(finaleBaseline?"BASELINE":"NATIVE")} COMPLETE: actual ordinary, Twin, Demi qualified/unqualified/repeated, classic/reforged; no repeated cue");
            GD.Print("REFORGED GAMEPLAY COMPLETE: actual mastery, confirmed parry/counter, Demi pair gate, ordinary Bankai balance, actual classic/combined casts, co-op guard and isolated save");
        }
        catch(Exception ex)
        {
            saveAt=0;
            GD.PushError(ex.ToString());
            exitCode=1;
        }
        finally
        {
            if(GodotObject.IsInstanceValid(audio)&&audio.IsInsideTree())
            {
                ClearAudio();
                ulong began=Time.GetTicksMsec();int frames=0;
                do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
                while(frames<4||Time.GetTicksMsec()-began<250);
                audio.QueueFree();
                for(int i=0;i<4;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(GodotObject.IsInstanceValid(audio)){GD.PushError("Owned audio pool not freed after native drain");exitCode=1;}
            }
            GetTree().Quit(exitCode);
        }
    }
}
