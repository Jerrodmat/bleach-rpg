using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Cryptography;

namespace Adventure;

// Native-only actual combat fixture. Exercises the solo Daiguren path. Strong sandbox path guard; no normal player slot touched.
public partial class CompleteDaigurenGameplayCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/rime-form-test"));
        string profile=Path.GetFullPath(ProjectSettings.GlobalizePath("user://"));
        if(DisplayServer.GetName()!="headless" ||
            !profile.StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PushError("Use headless .godot/rime-form-test isolated data profile.");
            SetPhysicsProcess(false);
            GetTree().Quit(1);
            return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckCompleteDaigurenGameplay).CallDeferred();
    }
}

public partial class Expedition
{
    protected async void CheckCompleteDaigurenGameplay()
    {
        const float dt=1f/60f;
        const int targetHp=100000;
        int exitCode=0;
        bool audioBaseline=OS.GetCmdlineUserArgs().Contains("audio-baseline");
        static string Sha(byte[] pcm)=>Convert.ToHexString(SHA256.HashData(pcm)).ToLowerInvariant();
        const string shikaiRelease="c58260df0957d5e65ec4d0b304bc6d1290e0c216ce98dc2dd8c59ccdfd5ff87d";
        const string peakRelease="54c439428ee01d3a084c60ecb17871b38c5b7c94b94c292d078e894f704349db";
        const string shikaiOpen="2c1c199dcee81ede484add5c02bede6699cd2ebb503ed3270acd876af6634b69";
        const string peakOpen="47b99e89629847b84de3cef8661e9da0ee2a0fbc70e3f5f883c9db82bf1d0d9e";
        const string shikaiEnd="b3417dd1238fd88efb511f0d5e62992d3c700fac62eb1175818dcf986252c960";
        const string peakEnd="b0d68cbe91bbd3efb0a61a2e8e348b0624575d66c1d6ed509eecb2ec0b5be8b7";
        string holdEnd=audioBaseline?peakEnd:"965d09f6f9b5146980ccd648bc21ebb13831f395b8feb7d32d6cfb23a12d2458";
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

        AudioStreamPlayer[] Pool()=>audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
        void ClearAudio(){foreach(var p in Pool()){p.Stop();p.Stream=null;}}
        void Silent(string label)=>Check(Pool().All(p=>p.Stream==null),"Unexpected duplicate/blocked cue "+label);
        var cues=new System.Collections.Generic.Dictionary<string,ulong>();
        void Cue(string sha,float gain,string label)
        {
            var p=Pool();var active=p.Where(v=>v.Stream!=null).ToArray();
            Check(p.Length==8&&active.Length==1,"Exactly one actual cue "+label+" / "+active.Length);
            var clip=active[0].Stream as AudioStreamWav;
            Check(clip!=null&&clip.MixRate==44100&&!clip.Stereo&&clip.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                Sha(clip.Data)==sha&&Mathf.IsEqualApprox(active[0].PitchScale,1)&&
                Mathf.IsEqualApprox(active[0].VolumeDb,gain),"Exact actual PCM and original mix "+label);
            ulong id=clip!.GetInstanceId();
            if(cues.TryGetValue(sha,out ulong old))Check(id==old,"Prewarmed actual sound reused "+label);
            else cues[sha]=id;
            if(sha==holdEnd)Check(clip.Data.Length==75852,"Exact original .86s duration");
        }

        void BeginForm(bool bankai)
        {
            ClearAudio();release.Land(true,false,false,false);
            ActivateRelease(); // actual Expedition release path, not forced visual
            Cue(shikaiRelease,-7,"actual Shikai activation unchanged");
            Check(Released && !release.Bankai,"actual first V");
            if(bankai)
            {
                ClearAudio();ActivateRelease();Cue(peakRelease,-7,"actual second V unchanged");
                Check(release.Bankai && Released,"actual second V -> Bankai");
            }
        }

        // Pair the actual Rime opener (Vault) with its aerial finale.
        // Native physics, real SchoolSequence qualification and ApplyDamage run.
        async Task<(int damage,int splash,float stun,float spirit)> Pair(bool qualified=true)
        {
            Check(Released&&primary.Hp>0,"active primary");
            focus=primary;
            if(qualified)
            {
                int hp=primary.Hp;
                ClearAudio();CastTechnique(11);Cue(release.Bankai?peakOpen:shikaiOpen,-7,"actual opener unchanged");
                Check(primary.Hp<hp && extraCooldowns[11]>0,"actual Rime opener");
                await Step(22);
                Check(InFlight,"Vault did not lift the actual body for Pursuit qualification");
            }
            else Check(!InFlight,"unqualified replay must stay grounded");
            Check(recovery<=.001f && extraCooldowns[12]<=.001f,"finale ready");
            energy=0;ClearAudio();
            int before=primary.Hp,other=secondary.Hp;
            CastTechnique(12);Silent("insufficient SP");
            Check(primary.Hp==before&&secondary.Hp==other&&extraCooldowns[12]==0,"Rejected finale changed action");
            energy=60;
            bool hadToken=release.RimeHoldReady;
            CastTechnique(12);
            Check(primary.Hp<before && extraCooldowns[12]>0,"actual Rime finale contact");
            bool held=hadToken&&!release.RimeHoldReady;
            Cue(held?holdEnd:release.Bankai?peakEnd:shikaiEnd,-5,held?"actual claimed frozen hold":"actual nonhold finale");
            Check(!held||GodotObject.IsInstanceValid(primary.RimeFreezeMesh),"Accepted hold missing actual ice");
            int damage=before-primary.Hp,splash=other-secondary.Hp;
            float stun=primary.Stun,spiritDelta=energy-60f,cd=extraCooldowns[12],rec=recovery;
            ClearAudio();CastTechnique(12);Silent("blocked actual repeated finale");
            await WaitFrames(8);Silent("crack tail has no later playback");
            Check(damage==before-primary.Hp&&splash==other-secondary.Hp&&stun==primary.Stun&&
                spiritDelta==energy-60f&&cd==extraCooldowns[12]&&rec==recovery,
                "No delayed hit/resource/hold clock change");
            return(damage,splash,stun,spiritDelta);
        }

        async Task Complete()
        {
            Check(release.Bankai&&release.RimeCompletionPath&&!release.RimeComplete,"completion path active");
            // A deliberately invalid endpoint can never contact a peer,
            // even if the local guard regresses. Inspect the actual lobby text.
            StartOnline(true,"not-a-port");
            Check(panel!=null&&panel.FindChildren("*","Label",true,false).OfType<Label>()
                .Any(l=>l.Text.Contains("Let the solo form end"))&&!Online&&!OnlineBusy,"active solo path did not block online");
            Close();
            float at=release.Remaining;
            energy=37;
            ClearAudio();ActivateRelease();Silent("premature V");
            Check(!release.RimeComplete&&Near(at,release.Remaining)&&Near(energy,37),"early V changed release or SP");
            // Use actual release updates. At each threshold, the visual
            // and authoritative flower count must agree outside one frame.
            await Step(123);
            Check(release.RimeFlowers==2,"first flower did not fade");
            await Step(120);
            Check(release.RimeFlowers==1,"second flower did not fade");
            await Step(120);
            Check(release.RimeFlowers==0&&release.RimeCanComplete,"completion not ready");
            at=release.Remaining;
            energy=37;
            ClearAudio();ActivateRelease();Cue(peakRelease,-7,"actual third V unchanged");
            Check(release.RimeComplete&&release.RimeHoldReady&&Near(at,release.Remaining)&&Near(energy,37),
                "third V reset clock/SP or failed completion");
            Check(player.RegaliaFx?.Visual.IsRimeComplete==true,"visual not complete");
            Check(release.BankaiBonus(103)==25,"completed damage bonus changed");
            ClearAudio();ActivateRelease();Silent("blocked fourth V");
            Check(Near(at,release.Remaining)&&Near(energy,37),"fourth V reset clock/SP");
            energy=100;
        }

        try
        {
            Check(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Pinned V3 bank");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            j=PrepareGraduate();wardrobe=Wardrobe.Starter(1);
            characterPath=characters.Create(j,wardrobe);
            Check(characterPath!=null,"isolated actual character slot");
            var safePath=Path.GetFullPath(characterPath!);
            var profile=Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            Check(safePath.StartsWith(profile,StringComparison.OrdinalIgnoreCase),"isolated character location");
            Build();SetupNetwork();
            await WaitFrames(4);

            Study("Rime Crown");
            Check(!j.RimeCompletionUnlocked,"completion unlocked before actual mastery");
            await ResetRound();BeginForm(false);
            await Pair();
            Check(j.RimeCompletionUnlocked,"actual Rime mastery not earned");
            release=new();EndRegalia();
            Check(j.SelectRimeCompletion(false),"default");
            string baseline=Path.Combine(profile,"rime-baseline.json");
            Check(j.Save(baseline),"isolated baseline");
            SaveJourney();
            byte[] baselineBytes=File.ReadAllBytes(baseline),characterBytes=File.ReadAllBytes(safePath);

            async Task LoadCase(bool complete)
            {
                j=Journey.Load(baseline);
                Check(j.RimeCompletionUnlocked&&j.BankaiUnlocked,"baseline unlocks");
                j.StartTestRun();release=new();EndRegalia();
                Study("Rime Crown");
                Check(j.SelectRimeCompletion(complete),"select completion");
                await ResetRound();
            }

            // Baseline and completed replay start from equal elapsed time,
            // saved school/build, position, energy, and ordinary live foe.
            await LoadCase(false);
            BeginForm(true);
            await Step(363);
            Check(!release.RimeCompletionPath&&!release.RimeComplete,"ordinary changed");
            var ordinary=await Pair();
            Check(ordinary.splash>0,"actual area splash missing");
            Check(primary.RimeFreezeMesh==null&&secondary.RimeFreezeMesh==null,"ordinary Bankai got completed ice");
            await LoadCase(true);
            BeginForm(true);
            await Complete();
            var matured=await Pair();
            Check(matured.damage==ordinary.damage&&matured.splash==ordinary.splash&&Near(matured.spirit,ordinary.spirit),
                "completed form changed damage or spirit");
            Check(Near(matured.stun,.85f)&&matured.stun>ordinary.stun+.15f&&!release.RimeHoldReady,
                "first eligible actual paired finale did not hold once");
            Check(secondary.Stun<.80f&&secondary.RimeFreezeMesh==null,"hold or ice replicated onto splash victim");
            var frozen=primary.RimeFreezeMesh;
            Check(GodotObject.IsInstanceValid(frozen)&&frozen!.GetParent()==primary.A.Root&&
                Near(primary.RimeFreezeUntil-time,matured.stun)&&frozen.Name.ToString()=="Canon_CompleteDaiguren_FrozenHold",
                "actual hold missing real recipient-bound ice lease");
            var bounds=frozen!.Mesh!.GetAabb();
            using(var arrays=frozen.Mesh.SurfaceGetArrays(0))
            {
                var vertices=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var colors=arrays[(int)Mesh.ArrayType.Color].AsColorArray();
                Check(bounds.Size.X>1.50f&&bounds.Size.Z>1.50f&&bounds.Size.Y>1.50f&&
                    vertices.Length==288&&colors.Length==vertices.Length&&
                    colors.Any(c=>c.B>.85f&&c.B>c.R+.25f&&c.A<.70f)&&
                    colors.Any(c=>c.R>.85f&&c.G>.95f),"actual open faceted translucent ice geometry");
            }
            var iceAt=frozen.GlobalPosition;
            primary.A.Pos+=Vector3.Right*.28f;
            Check(Near(frozen.GlobalPosition.X-iceAt.X,.28f),"frozen shard mesh detached from recipient");
            primary.A.Pos-=Vector3.Right*.28f;
            GD.Print($"RIME COMPLETE actual damage {ordinary.damage} -> {matured.damage}; splash {matured.splash}; hold {ordinary.stun:F2} -> {matured.stun:F2}");

            // The natural 6s finale cooldown outlasts the remaining 6s
            // completion window. To stress the consumed guard a second time,
            // deliberately reset only technique cooldowns in this test.
            // Simulate an independent longer stun. Tick the real reaction path
            // while holding other AI fixed; the visual must not extend with it.
            primary.Stun=1.30f;
            for(int frame=0;frame<65;frame++)
            {
                await Step(1);TickReaction(primary,dt);
                if(frame==25)Check(primary.RimeFreezeMesh==frozen&&frozen.Scale.Y>.95f,
                    "ice vanished before its real lease");
            }
            Check(primary.Stun>.15f&&primary.RimeFreezeMesh==null&&
                (!GodotObject.IsInstanceValid(frozen)||frozen.IsQueuedForDeletion())&&
                !primary.A.Root.HasNode("Canon_CompleteDaiguren_FrozenHold"),
                "ice outlived actual hold or changed independent stun");
            Check(Released&&release.RimeComplete,"insufficient release time for stress test");
            body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            primary.Recover();secondary.Recover();ResetFlow();Array.Clear(extraCooldowns);recovery=0;
            await Step(10);
            energy=100;
            var repeated=await Pair();
            Check(repeated.stun<.8f&&!release.RimeHoldReady&&primary.RimeFreezeMesh==null,"already-spent hold or ice repeated");
            GD.Print("RIME COMPLETE consumed-hold stress PASS (fixture reset technique cooldowns only)");

            await LoadCase(true);BeginForm(true);await Complete();
            body.Position=origin;body.Velocity=Vector3.Zero;
            await Step(6);
            var unqualified=await Pair(false);
            Check(unqualified.damage>0&&unqualified.stun<.8f&&release.RimeHoldReady&&primary.RimeFreezeMesh==null,
                "unqualified finale consumed hold or emitted ice");
            // The unqualified hit left the true once-token ready. Reset only
            // cooldowns as above, then earn a real hold to test live recovery.
            body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            primary.Recover();secondary.Recover();ResetFlow();Array.Clear(extraCooldowns);recovery=0;
            await Step(10);energy=100;
            await Pair();
            var resetIce=primary.RimeFreezeMesh;
            Check(GodotObject.IsInstanceValid(resetIce)&&primary.Stun>.8f&&!release.RimeHoldReady,
                "live recovery probe failed to earn actual hold");
            primary.Recover();
            Check(primary.RimeFreezeMesh==null&&resetIce!.IsQueuedForDeletion()&&primary.Stun==0,
                "real enemy recovery did not clear ice");

            // Simulated protected target flags on real damage contacts.
            // This tests the actual ApplyDamage gate, not enemy AI/encounter design.
            foreach(bool boss in new[]{false,true})
            {
                await LoadCase(true);BeginForm(true);await Complete();
                primary.ContractElite=!boss;
                primary.Boss=boss;
                primary.NextArt=time+100; // no unrelated new guardian art in this probe
                try
                {
                    var protectedHit=await Pair();
                    Check(protectedHit.damage>0&&protectedHit.stun<.8f&&release.RimeHoldReady&&primary.RimeFreezeMesh==null,
                        "protected foe consumed complete hold or emitted ice: "+(boss?"guardian":"elite"));
                }
                finally{primary.ContractElite=false;primary.Boss=false;}
                GD.Print("RIME COMPLETE protected contact PASS "+(boss?"guardian flag":"elite flag"));
            }

            await LoadCase(true);
            Online=true;OnlineHost=true;
            try
            {
                BeginForm(true);
                Check(!release.RimeCompletionPath&&!release.RimeComplete&&j.RimeCompletionSelected,
                    "actual party activation did not retain preference/use ordinary form");
            }
            finally{Online=OnlineHost=false;}
            release.Tick(ReleaseState.Duration);EndRegalia();
            Check(!release.RimeCompletionPath&&!release.RimeComplete&&!release.RimeHoldReady,"expiry state leak");
            SaveJourney();
            Check(File.ReadAllBytes(baseline).SequenceEqual(baselineBytes),"baseline mutated in test");
            Check(File.ReadAllBytes(safePath).SequenceEqual(characterBytes),"isolated player save mutated in test");
            Check(saveAt==0,"unexpected pending save");
            Check(cues.Count==(audioBaseline?6:7),"Six original/one derived unique PCM resources");
            GD.Print($"RIME AUDIO {(audioBaseline?"BASELINE":"NATIVE")} actual first claimed crystalline hold, damage parity, repeated/unqualified/protected originals, one owner/no delayed sound.");
            GD.Print("RIME GAMEPLAY COMPLETE: actual mastery, premature V, timed flowers, third V, damage parity, hold, real recipient-bound freeze mesh/expiry/recover, protected contacts, simulated party fallback, save isolation");
        }
        catch(Exception ex)
        {
            saveAt=0;
            GD.PushError(ex.ToString());exitCode=1;
        }
        finally
        {
            if(GodotObject.IsInstanceValid(audio)&&audio.IsInsideTree())
            {
                ClearAudio();ulong started=Time.GetTicksMsec();int frames=0;
                do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
                while(frames<4||Time.GetTicksMsec()-started<250);
                audio.QueueFree();
                for(int i=0;i<6;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(GodotObject.IsInstanceValid(audio)){GD.PushError("Owned audio pool not freed");exitCode=1;}
            }
            GetTree().Quit(exitCode);
        }
    }
}
