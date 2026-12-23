using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Cryptography;

namespace Adventure;

// Native actual cast / guard / damage boundary. Strong sandbox guard; no normal slots touched.
public partial class BenihimeWardGameplayCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/benihime-ward-test"));
        string profile=Path.GetFullPath(ProjectSettings.GlobalizePath("user://"));
        if(DisplayServer.GetName()!="headless" ||
            !profile.StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PushError("Use headless .godot/benihime-ward-test isolated data profile.");
            SetPhysicsProcess(false);
            GetTree().Quit(1);
            return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckBenihimeWardGameplay).CallDeferred();
    }
}

public partial class Expedition
{
    protected async void CheckBenihimeWardGameplay()
    {
        const float dt=1f/60f;
        const int targetHp=100000;
        int exitCode=0;
        bool audioBaseline=OS.GetCmdlineUserArgs().Contains("audio-baseline");
        const string blunt="1007c9edd063fc70a2c8198a7745b3494e7c2936e8baba608b47054e37393c7c";
        const string clash="3b4ed540dcfd9aeb0121b5c5dbb9e3bd0ba2933c9712642de1106dd085104a36";
        const string parry="03a08edcc611d7e2f7ff28ff6674eb493028f6116b616b3cf70b1c12f17afdd7";
        string pane=audioBaseline?blunt:"70610eef158f7805e86203477bb00c1daf21a1c37d5b371c05fbe0e586396411";
        static string Sha(byte[] raw)=>Convert.ToHexString(SHA256.HashData(raw)).ToLowerInvariant();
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
            // Keep the two real defense contacts below away from a mastery
            // threshold (and its separate, legitimate UI level-up cue).
            while(state.Count(Discipline.Hakuda)<2)state.RecordUse(Discipline.Hakuda,false);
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
                TickBenihimeWard();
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

        AudioStreamPlayer[] Pool()=>audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
        void ClearAudio(){foreach(var p in Pool()){p.Stop();p.Stream=null;}}
        ulong paneId=0;
        void Cue(string sha,string label,bool actualPane=false)
        {
            var active=Pool().Where(p=>p.Stream!=null).ToArray();
            Check(active.Length==1,"One original contact owner: "+label+" / "+active.Length);
            var clip=active[0].Stream as AudioStreamWav;
            Check(clip!=null && clip.MixRate==44100 && !clip.Stereo &&
                clip.Format==AudioStreamWav.FormatEnum.Format16Bits && Sha(clip.Data)==sha &&
                Near(active[0].PitchScale,1) && Near(active[0].VolumeDb,-5),"Exact contact material / original mix: "+label);
            if(actualPane)
            {
                Check(clip!.Data.Length==(audioBaseline?18964:26460),"Exact contact duration");
                ulong id=clip.GetInstanceId();
                if(paneId!=0)Check(id==paneId,"Prewarmed shield contact reused");
                else paneId=id;
            }
        }
        void Silent(string label)=>Check(Pool().All(p=>p.Stream==null),"Unexpected contact during "+label);

        try
        {
            Check(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Pinned V3");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            j=PrepareGraduate();wardrobe=Wardrobe.Starter(1);
            characterPath=characters.Create(j,wardrobe);
            Check(characterPath!=null,"isolated character slot");
            var safePath=Path.GetFullPath(characterPath!);
            var profile=Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            Check(safePath.StartsWith(profile,StringComparison.OrdinalIgnoreCase),"isolated character location");
            byte[] original=File.ReadAllBytes(safePath);
            j.StartTestRun();Build();SetupNetwork();
            await WaitFrames(4);

            Study("Red Loom");await ResetRound(false);BeginForm(false);
            Check(j.TechniqueFor(11,release.Segunda).Cost==17 &&
                Near(j.TechniqueFor(11,release.Segunda).Ward,2) &&
                Near(j.TechniqueFor(11,release.Segunda).Cooldown,6) &&
                j.TechniqueFor(11,release.Segunda).Percent==185,"existing opener data changed");
            Check(!BenihimeWardLive && benihimeWardRoot==null,"shield active from V alone");
            var startLife=life;
            ClearAudio();Hurt(20,primary);Cue(blunt,"no live shield");
            float unwarded=startLife-life;
            Check(unwarded>0 && !BenihimeWardLive,"before cast did not take normal damage");
            life=startLife;
            // Invalid range/cooldown and insufficient SP must not create a lease.
            energy=16;CastTechnique(11);
            Check(benihimeWardRoot==null && ward<=0 && extraCooldowns[11]<=0 && Near(energy,16),"failed opener conjured ward");
            energy=100;int hp=primary.Hp;
            CastTechnique(11);
            Check(primary.Hp<hp && Near(energy,83) && Near(ward,2) && Near(extraCooldowns[11],6),
                "live opener lost original hit, ward, cost or cooldown");
            Check(BenihimeWardLive && SchoolRecastName()=="Mist Shield" &&
                benihimeWardRoot!.GetParent()==player.Root && benihimeWardMesh!.GetParent()==benihimeWardRoot,
                "shield not on actual player or actual recast unavailable");
            var shield=benihimeWardRoot!;
            var mesh=benihimeWardMesh!;
            var bounds=mesh.Mesh.GetAabb();
            var arr=mesh.Mesh.SurfaceGetArrays(0);
            var colors=arr[(int)Mesh.ArrayType.Color].AsColorArray();
            int red=colors.Count(c=>c.R>.55f && c.R>c.G+.25f);
            int dark=colors.Count(c=>c.R<.35f && c.G<.12f);
            Check(bounds.Size.X>2 && bounds.Size.Y>2 && bounds.Size.Z>.25f && red>=72 && dark>=36 &&
                mesh.Position.Z<-.8f && shield.Position.Y>1,"shield mesh not convex black/crimson body cover");
            await Step(9); // real production tick helper grows the presentation
            Check(shield.Scale.X>.95f && Near(benihimeWardUntil-time,ward),"visual not on exact paid ward clock");
            startLife=life;
            ClearAudio();Hurt(20,primary);Cue(pane,"real live shield",true);
            float mitigated=startLife-life;
            Check(Near(mitigated,unwarded*.5f) && benihimeWardHitUntil>time && shield.Scale.X>1.01f &&
                benihimeWardPaint!.AlbedoColor.G<.75f,"existing ward damage / actual-hit flash broken");
            // Native scene transforms track the real character root; no world-space shield on enemy.
            Vector3 old=mesh.GlobalPosition;
            body.Position+=Vector3.Right*.5f;
            Check(Near(mesh.GlobalPosition.X-old.X,.5f),"shield detached from moving caster");
            body.Position-=Vector3.Right*.5f;
            await Step(13);
            Check(recovery<=.001f && extraCooldowns[11]>0 && CurrentPlay?.Trick==Adventure.Trick.Guard,"actual recast not ready");
            float firstLease=benihimeWardUntil,firstWard=ward,firstCooldown=extraCooldowns[11];
            energy=9;CastTechnique(11);
            Check(Near(energy,9) && Near(ward,firstWard) && Near(benihimeWardUntil,firstLease) &&
                CurrentPlay?.Trick==Adventure.Trick.Guard,"failed recast refreshed protection or consumed mark");
            energy=50;hp=primary.Hp;CastTechnique(11);
            Check(Near(energy,40) && Near(ward,2) && Near(benihimeWardUntil-time,2) &&
                Near(extraCooldowns[11],firstCooldown) && hp==primary.Hp &&
                benihimeWardRoot==shield && CurrentPlay==null,"paid recast changed attack, cooldown or repeated mark");
            await Step(15);float secondLease=benihimeWardUntil,secondWard=ward,secondCooldown=extraCooldowns[11];
            CastTechnique(11);
            Check(Near(energy,40) && Near(ward,secondWard) && Near(secondLease,benihimeWardUntil) &&
                Near(secondCooldown,extraCooldowns[11]),"double recast renewed shield or charged twice");
            // A separate generic ward may outlast this effect, but cannot keep it alive.
            ward=4;
            await Step(115);
            Check(ward>1.9f && benihimeWardRoot==null && (!IsInstanceValid(shield) || shield.IsQueuedForDeletion()) &&
                !player.Root.HasNode("Canon_Benihime_BloodMistShield"),"expired visual leaked into unrelated long ward");
            startLife=life;ClearAudio();Hurt(20,primary);Cue(blunt,"expired shield, real unrelated ward");
            Check(Near(startLife-life,unwarded*.5f),"visual expiry modified real unrelated mitigation");

            // Real Bankai/other-school ward paths keep identical protections, never mislabel artwork.
            await ResetRound(false);BeginForm(true);
            CastTechnique(11);
            Check(Near(ward,2) && benihimeWardRoot==null,"Bankai received Shikai-specific shield");
            ClearAudio();Hurt(20,primary);Cue(blunt,"Bankai ward");
            await Step(22);energy=50;CastTechnique(11);
            Check(Near(energy,40) && Near(ward,2) && benihimeWardRoot==null,"Bankai recast changed or mislabelled");
            await ResetRound(false);Study("Iron Regent");BeginForm(false);
            CastTechnique(11);
            Check(Near(ward,2) && benihimeWardRoot==null,"other school's ward got Benihime presentation");
            ClearAudio();Hurt(20,primary);Cue(blunt,"other school ward");

            // Existing out-of-release school opener may also ward. This game
            // adaptation is not a new activation or release state.
            await ResetRound(false);Study("Red Loom");
            CastTechnique(11);
            Check(!Released && Near(ward,2) && BenihimeWardLive,"existing nonrelease ward omitted or changed");
            ClearAudio();Hurt(20,primary);Cue(pane,"existing out-of-release live shield",true);
            var resetShield=benihimeWardRoot!;
            ResetFlow();
            Check(benihimeWardRoot==null && resetShield.IsQueuedForDeletion() && Near(ward,2),"flow reset leaked art or cleared real ward");
            // Separate real defense round; no changes to the original
            // exact opener, recast, expiry and flow-reset assertions above.
            await ResetRound(false);Study("Red Loom");BeginForm(false);
            CastTechnique(11);await Step(15);
            Check(BenihimeWardLive,"Actual defense round active shield");
            float savedLife=life,hitUntil=benihimeWardHitUntil;
            ClearAudio();Dodge();
            Check(dodge>0 && BenihimeWardLive,"Accepted actual evasive movement");
            ClearAudio();Hurt(20,primary);Silent("accepted evasion");
            Check(life==savedLife && benihimeWardHitUntil==hitUntil,"Evaded attack hit or flashed shield");
            await Step(15);
            Check(dodge<=0 && BenihimeWardLive,"Actual evade finished before shield expiry");
            ClearAudio();GuardCancel();guard=true;
            Check(flow.GuardUntil>time,"Actual parry window");
            savedLife=life;Hurt(20,primary);Cue(parry,"true perfect parry with shield");
            Check(life==savedLife && benihimeWardHitUntil==hitUntil && flow.CounterUntil>time,
                "True parry became mitigated shield injury");
            ClearAudio();Hurt(20,primary);Cue(clash,"original held guard even with live shield");
            Check(Near(savedLife-life,unwarded*.15f) && benihimeWardHitUntil>time &&
                BenihimeWardLive,"Actual held guard and ward retained their existing reduction");
            guard=false;float priorFlash=benihimeWardHitUntil;
            savedLife=life;ClearAudio();Hurt(0,primary);Cue(blunt,"zero-loss existing body route");
            Check(life==savedLife && priorFlash==benihimeWardHitUntil,"Zero loss became shield contact");
            ClearAudio();Hurt(20,primary);Cue(pane,"unguarded shield reuses one prewarm",true);
            Check(Near(savedLife-life,unwarded*.5f),"Audio changed real ward mitigation");
            ClearAudio();TickBenihimeWard();Silent("shield presentation tick");
            Check(File.ReadAllBytes(safePath).SequenceEqual(original),"isolated original save changed");
            GD.Print($"BENIHIME AUDIO {(audioBaseline?"BASELINE":"NATIVE")} actual pane/evade/parry/guard, no-loss/expired/other-school exclusions, pinned prewarm resource reused.");
            GD.Print($"BENIHIME actual damage unwarded={unwarded:F2} warded={mitigated:F2}; mesh={bounds.Size}, red={red}, dark={dark}; recast=10 SP, once");
            GD.Print("BENIHIME WARD COMPLETE: actual live opener, failed/paid/duplicate recast, native caster geometry/motion, real damage mitigation, independent expiry, Bankai/other-school exclusion, reset and isolated profile");
        }
        catch(Exception ex)
        {
            saveAt=0;GD.PushError(ex.ToString());exitCode=1;
        }
        finally
        {
            if(GodotObject.IsInstanceValid(audio)&&audio.IsInsideTree())
            {
                ClearAudio();ulong began=Time.GetTicksMsec();int frames=0;
                do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
                while(frames<4||Time.GetTicksMsec()-began<250);
                audio.QueueFree();
                for(int i=0;i<4;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(GodotObject.IsInstanceValid(audio)){GD.PushError("Owned audio pool not freed");exitCode=1;}
            }
            GetTree().Quit(exitCode);
        }
    }
}
