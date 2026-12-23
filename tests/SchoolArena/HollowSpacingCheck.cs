using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Cryptography;
namespace Adventure;

public partial class HollowSpacingCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/hollow-spacing-test");
        if(DisplayServer.GetName()!="headless" ||
           !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Hollow spacing test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckHollowSpacing).CallDeferred();
    }
}

public partial class Expedition
{
    protected async void CheckHollowSpacing()
    {
        int exitCode=0;
        bool audioBaseline=OS.GetCmdlineUserArgs().Contains("audio-baseline");
        const string oldCue="659d47ef2c10f62d638e3523f0f03212640a729a7eb2382f10b966faf31f042c";
        string[] cues=[
            "7ec01719bc01c4a7bafb9fdcdf7ce5eeae5c518657993b355c36b4916b7d44de",
            "50315eb4bb58964db43c3d6ba2650737ff9f89688ffa7bd0ba6d4ee7ba49a954",
            "9f8acff3f726f0a015eae5c4cc60093ad726adc7040555f1981b6ba2a6228cb7",
            "0b5c1eb592912cf58f7d97a007944afd4eb51ac0728d74695b5e135148051910",
            "416f890fe370eaaf358a109c617b79943a9e489b60584e57c4a65dc18e6ad6e4"];
        int[] lengths=[81586,87318,93052,98784,104518];
        static string Sha(byte[] raw)=>Convert.ToHexString(SHA256.HashData(raw)).ToLowerInvariant();

        static void Check(bool pass,string why)
        {
            if(!pass)throw new InvalidOperationException(why);
        }
        async Task Frames(int n)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        AudioStreamPlayer[] Pool()=>audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
        void ClearAudio(){foreach(var p in Pool()){p.Stop();p.Stream=null;}}
        void Silent(string why)=>Check(Pool().All(p=>p.Stream==null),"Unexpected evolution cue "+why);
        static System.Collections.Generic.IEnumerable<Godot.Button> MenuButtons(Node owner)
        {
            if(owner is Godot.Button button)yield return button;
            foreach(Node child in owner.GetChildren())
                foreach(var b in MenuButtons(child))yield return b;
        }
        Godot.Button? EvolutionButton()=>panel==null?null:
            MenuButtons(panel).SingleOrDefault(b=>b.Text.StartsWith("Evolve into ",StringComparison.Ordinal));
        void BlockedMenu(string reason)
        {
            int stage=j.HollowEvolutionStage;
            ClearAudio();OpenMastery();
            Check(panel!=null&&EvolutionButton()==null,"Real M gate unexpectedly offered evolution "+reason);
            Check(j.HollowEvolutionStage==stage,"Blocked M gate changed stage "+reason);
            Silent(reason);Close();
        }
        var playedIds=new System.Collections.Generic.HashSet<ulong>();
        try
        {
            Check(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Pinned V3 bank");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            // Same actual awakening helpers as HollowEvolutionTests, no stage
            // data injection. This also starts Small with no opening lock.
            j=new Journey();j.Choose(3);
            for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
            Check(j.Awakened && j.HollowEvolutionStage==0,"Small awakening");
            j.OriginHit(0,1,true,false,1);
            j.OriginHit(0,1,false,false,1);
            j.OriginHit(2,1,false,false,1);
            Check(j.OriginComplete,"Hollow release trial");
            j.StartTestRun();
            wardrobe=Wardrobe.Starter(3);
            Build();SetupNetwork();
            await Frames(4);
            var target=foes.First(f=>f.WorldId==3);
            foreach(var other in foes.Where(f=>f!=target)){other.Hp=0;other.A.Root.Hide();}
            // Native physics ground check, not an override of InFlight.
            body.Position=new(0,.22f,-8);
            for(int i=0;i<12;i++)
            {
                await Frames(1);
                body.Velocity=Vector3.Down*4;
                body.MoveAndSlide();
            }
            body.Velocity=Vector3.Zero;
            Check(body.IsOnFloor() && !InFlight,"grounded claw test required");
            float[] limits=[3.50f,3.75f,4.20f,3.85f,4.30f,3.90f];
            Check(!j.CanEvolve,"Initial unearned evolution is locked");
            BlockedMenu("unearned initial stage");

            void ClearRealm(int realm)
            {
                j.Travel(realm);
                j.Investigate();
                for(int i=0;i<4;i++){j.ConsumeHollow(false);j.Defeat();}
                Check(j.BossReady,"guardian ready "+realm);
                j.ConsumeHollow(false);j.Defeat(true);
                Check(j.Cleared==realm+1,"guardian clear "+realm);
                j.Travel(0);
            }
            void StartRealRelease()
            {
                release=new();release.Land(true,false,false,false);
                ActivateRelease();
                Check(Released,"real V activation");
            }
            void FinishRealRelease()
            {
                TickRelease(ReleaseState.Duration+1);
                Check(!Released,"release expired");
            }
            void AdvanceForm(int stage)
            {
                switch(stage)
                {
                    case 0:Check(j.ConsumeHollow(false),"Small hunt");break;
                    case 1:
                        Check(j.ConsumeHollow(false),"Medium hunt");
                        Check(j.RecordHollowHit(1,false,false,false,false),"Medium Fang");
                        break;
                    case 2:
                        Check(j.ConsumeHollow(false),"Large hunt");
                        Check(j.RecordHollowHit(0,false,true,false,false),"Large finisher");
                        break;
                    case 3:
                        ClearRealm(0);
                        StartRealRelease();
                        Check(j.RecordHollowHit(2,false,false,false,Released),"Menos Rend");
                        Check(j.RecordHollowHit(0,true,false,false,Released),"Menos air claws");
                        // Satisfy the exact earned condition but prove V
                        // still blocks evolution even with all foes quiet.
                        target.Hp=0;target.A.Root.Hide();
                        Check(j.CanEvolve&&Released,"Eligible Menos proof still in actual release");
                        BlockedMenu("active Menos release");
                        FinishRealRelease();
                        break;
                    case 4:
                        ClearRealm(1);ClearRealm(2);
                        StartRealRelease();
                        Check(j.RecordHollowHit(1,false,false,false,Released),"Adjuchas Fang");
                        Check(j.ConsumeHollow(Released),"Adjuchas released kill");
                        target.Hp=0;target.A.Root.Hide();
                        Check(j.CanEvolve&&Released,"Eligible Adjuchas proof still in actual release");
                        BlockedMenu("active Adjuchas release");
                        FinishRealRelease();
                        break;
                }
                Check(j.CanEvolve && !Released,"legitimate next evolution "+stage);
                // Prove actual M gating with a real engaged ordinary foe.
                // The previously tested range/damage is already resolved;
                // restore the same target later through existing ResetHit.
                target.Hp=target.Max=10000;target.A.Pos=body.Position+Vector3.Forward*1.8f;
                target.A.Root.Show();target.Tracking=true;
                Check(Engaged(target),"Actual real foe is not engaged for M test");
                BlockedMenu("engaged live foe");
                foreach(var foe in foes){foe.Hp=0;foe.A.Root.Hide();}
                Check(!foes.Any(f=>f!=practice&&f.Hp>0&&Engaged(f)),"Actual safe evolution menu");
                var before=worldActors.GetChildren().OfType<MeshInstance3D>().Select(m=>m.GetInstanceId()).ToHashSet();
                ClearAudio();OpenMastery();
                var button=EvolutionButton();
                Check(button!=null&&!button.Disabled&&button.Text=="Evolve into "+j.NextStage,
                    "Actual earned M evolution button");
                int next=stage+1;
                button!.EmitSignal(Godot.Button.SignalName.Pressed);
                Check(j.HollowEvolutionStage==next&&!Released&&panel!=null,"Actual authorized pressed evolution");
                var pool=Pool();var active=pool.Where(p=>p.Stream!=null).ToArray();
                Check(pool.Length==8&&active.Length==1&&active[0].Playing,"One accepted protected evolution cue");
                var clip=active[0].Stream as AudioStreamWav;
                Check(clip!=null&&clip.MixRate==44100&&!clip.Stereo&&
                    clip.Format==AudioStreamWav.FormatEnum.Format16Bits&&clip.Data.Length==(audioBaseline?83790:lengths[stage])&&
                    Sha(clip.Data)==(audioBaseline?oldCue:cues[stage])&&
                    Mathf.IsEqualApprox(active[0].PitchScale,audioBaseline?.74f:1f)&&
                    Mathf.IsEqualApprox(active[0].VolumeDb,-8f),"Exact stage PCM, duration and gain "+next);
                playedIds.Add(clip!.GetInstanceId());
                var dims=j.HollowFormScale;
                Check(player.Root.Scale.DistanceTo(new Vector3(dims.Width,dims.Height,dims.Depth))<.001f&&
                    j.MutationSlots==Math.Max(0,next-2),"Actual native stage rig and existing mutation slots");
                var reveal=worldActors.GetChildren().OfType<MeshInstance3D>().Where(m=>!before.Contains(m.GetInstanceId())).ToArray();
                Check(reveal.Length==1&&reveal[0].Position.DistanceTo(body.Position)<.001f&&
                    reveal[0].MaterialOverride is ShaderMaterial paint&&paint.GetShaderParameter("phase").AsSingle()<.001f,
                    "Actual stage presentation created once at original location/clock");
                // Actual accepted protected reveal is not cut by normal hits,
                // even when the cursor wraps. Stage V audio remains separate.
                var voice=active[0];ulong cueId=clip.GetInstanceId();
                for(int i=0;i<9;i++)
                {
                    audio.PlayBasicContact(3,i%3+1);
                    Check(voice.Playing&&voice.Stream?.GetInstanceId()==cueId,
                        "Ordinary cue stole accepted evolution "+next);
                }
                Check(pool.Count(v=>v.Stream?.GetInstanceId()==cueId)==1,"Evolution cue duplicated");
                Close();Check(!j.CanEvolve,"Next stage not yet earned / final completed");
                BlockedMenu(next==5?"completed Vasto":"next stage unearned");
                GD.Print($"HOLLOW AUDIO stage={next} {(audioBaseline?"BASELINE":"NATIVE")} PCM bytes={clip.Data.Length}, original rig/reveal/slot.");
            }

            void ResetHit(float gap)
            {
                time+=2;
                CancelBasic();flow=new();
                guard=false;dodge=dash=ward=recovery=0;
                target.Recover();target.Max=target.Hp=10000;
                target.A.Pos=body.Position+Vector3.Forward*gap;
                target.A.Root.Show();
                focus=target;
                energy=100;
                Check(!InFlight && ClearTownPath(body.Position,target.A.Pos),"clear grounded lane");
            }
            for(int stage=0;stage<6;stage++)
            {
                Check(j.HollowEvolutionStage==stage,"exact evolution "+stage);
                float limit=limits[stage];
                ResetHit(limit-.04f);
                int before=target.Hp;
                Attack(0);
                Check(pending!=null && !flow.Aerial && Mathf.Abs(pending.Reach-limit)<.001f,
                    $"inside edge target selected {j.HollowTitle} {limit:F2}m");
                time=pending!.At+.001f;
                Contact(); // actual hit-time reach and damage resolver
                Check(target.Hp<before,"inside edge should deal live claw damage "+j.HollowTitle);
                int damage=before-target.Hp;
                ResetHit(limit+.06f);
                before=target.Hp;
                Attack(0);
                Check(pending==null,"outside edge cannot acquire target "+j.HollowTitle);
                Contact();
                Check(target.Hp==before,"outside edge cannot damage "+j.HollowTitle);
                ResetHit(limit-.04f);
                Attack(0);
                Check(pending!=null,"inside edge pending "+j.HollowTitle);
                before=target.Hp;
                target.A.Pos=body.Position+Vector3.Forward*(limit+.08f);
                time=pending!.At+.001f;
                Contact();
                Check(target.Hp==before,"moved out before contact cannot damage "+j.HollowTitle);
                GD.Print($"HOLLOW SPACING {j.HollowTitle}: actual hit {limit-.04f:F2}m, misses {limit+.06f:F2}/{limit+.08f:F2}m, damage {damage}");
                if(stage<5)AdvanceForm(stage);
                await Frames(2);
            }
            Check(j.HollowEvolutionComplete && j.HollowStage==3 && j.MutationSlots==3,"Vasto tier complete");
            Check(playedIds.Count==(audioBaseline?1:5),"Five physical stages own distinct prewarmed PCM resources");
            GD.Print("HOLLOW AUDIO COMPLETE five actual M button acceptances, initial/next/combat/release/completed gates, one original voice.");
            GD.Print("HOLLOW SPACING COMPLETE 6/6");
        }
        catch(Exception ex){GD.PushError(ex.ToString());exitCode=1;}
        finally
        {
            if(GodotObject.IsInstanceValid(audio)&&audio.IsInsideTree())
            {
                ClearAudio();ulong began=Time.GetTicksMsec();int frames=0;
                do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
                while(frames<4||Time.GetTicksMsec()-began<250);
                audio.QueueFree();for(int i=0;i<6;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(GodotObject.IsInstanceValid(audio)){GD.PushError("Owned audio pool not freed");exitCode=1;}
            }
            GetTree().Quit(exitCode);
        }
    }
}
