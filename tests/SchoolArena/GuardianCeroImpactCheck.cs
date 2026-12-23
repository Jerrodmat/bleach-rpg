using Godot;
using System.IO;
using System.Buffers.Binary;
using System.Security.Cryptography;
using BleachRpg.GodotGame.Audio;
using Voice=BleachRpg.GodotGame.Audio.InkSoundSynth.Voice;
namespace Adventure;

public partial class GuardianCeroImpactCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/guardian-cero-impact-test");
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated guardian Cero impact profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(() => { _ = CheckGuardianCeroImpact(); }).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckGuardianCeroImpact()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        bool audioBaseline=OS.GetCmdlineUserArgs().Contains("audio-baseline");
        bool chargeBaseline=OS.GetCmdlineUserArgs().Contains("charge-baseline");
        static void Need(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
        }
        async Task Frames(int n)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            byte[] raw=Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat");
            using var bankFile=new MemoryStream(raw,false);
            Need(InkSoundBank.TryReadCinematic(bankFile,out var bank)&&bank.Count==290,"Actual V3 audio bank unavailable");
            var pool=audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
            Need(pool.Length==8,"Eight existing prewarmed voices required");
            ulong tellId=0;
            void ClearAudio(){foreach(var voice in pool){voice.Stop();voice.Stream=null;}}
            AudioStreamPlayer[] VerifyAudio(params Voice[] expected)
            {
                var active=pool.Where(p=>p.Stream!=null).ToArray();
                Need(active.Length==expected.Length,"Unexpected committed audio owners: expected "+expected.Length+" actual "+active.Length);
                foreach(var voice in expected)
                {
                    var key=new InkSoundBank.Key(voice,false,false,false,0);
                    Need(active.Count(p=>p.Stream is AudioStreamWav stream && stream.MixRate==44100 &&
                        !stream.Stereo && stream.Format==AudioStreamWav.FormatEnum.Format16Bits &&
                        stream.Data.AsSpan().SequenceEqual(bank[key]))==1,"Actual V3 PCM not owned exactly once: "+voice);
                }
                return active;
            }
            byte[] oldCharge=bank[new InkSoundBank.Key(Voice.Charge,false,false,false,0)];
            static string Sha(byte[] pcm)=>Convert.ToHexString(SHA256.HashData(pcm)).ToLowerInvariant();
            static int At(byte[] pcm,int i)=>BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(i*2,2));
            static int Peak(byte[] pcm)=>Enumerable.Range(0,pcm.Length/2).Max(i=>Math.Abs(At(pcm,i)));
            static int MaxDelta(byte[] pcm)=>Enumerable.Range(1,pcm.Length/2-1).Max(i=>Math.Abs(At(pcm,i)-At(pcm,i-1)));
            static double RmsDb(byte[] pcm,int count)
            {
                double sum=0;
                for(int i=0;i<count;i++){double x=At(pcm,i)/32768d;sum+=x*x;}
                return 20*Math.Log10(Math.Max(1e-10,Math.Sqrt(sum/count)))-7.5;
            }
            // Generic Charge remains the exact original stream; the new
            // committed resource must never replace the player/sandbox cue.
            ClearAudio();audio.Play(AnimeSfxKind.CeroCharge,.60f,-7.5f);
            var generic=(AudioStreamWav)VerifyAudio(Voice.Charge).Single().Stream!;
            Need(Sha(generic.Data)=="67016e04334604b2d8e4fdb3857c8a57448aafa9c2f931e143c82b38d4811d1d",
                "Original generic Charge changed");
            ClearAudio();
            for(int test=0;test<2;test++)
            {
                bool inside=test==0;
                string file=ProjectSettings.GlobalizePath("user://cero-impact-"+test+".json");
                File.WriteAllText(file,
                    """
                    {"Route":2,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,
                    "Realm":2,"Cleared":2,"Examined":[true,true,true],"Progress":[4,4,4]}
                    """);
                j=Journey.Load(file);
                Need(j.Realm==2&&j.Route==2&&j.BossReady&&j.ReleaseUnlocked,"real unlocked synthetic guardian");
                j.StartTestRun();wardrobe=Wardrobe.Starter(2);Build();
                if(test==0)SetupNetwork();
                await Frames(4);
                var foe=Guardian??throw new InvalidOperationException("Bone Choir missing");
                foreach(var other in foes.Where(x=>x!=foe)){other.Hp=0;other.A.Root.Hide();}
                foe.A.Pos=foe.Home;body.Position=foe.Home+Vector3.Back*2.4f;
                body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                focus=foe;time=10+20*test;life=MaxLife;energy=100;
                guard=false;dodge=dash=ward=recovery=0;evadeUntil=0;foe.Delay=0;
                Array.Clear(cooldown);release=new();
                // Existing combat release changes the real mind's first reply
                // to Cero. Do not assign an AttackPlan or inject its damage.
                release.Land(true,false,false,false);ActivateRelease();
                Need(Released&&Engaged(foe)&&ClearTownPath(foe.A.Pos,body.Position),"release-driven guardian engagement");
                void Tick(){time+=dt;TickFoe(foe,dt);}
                // A released player provokes Cero, but a real cooldown still
                // blocks commitment and must not play its charge early.
                ClearAudio();foe.Delay=.35f;Tick();
                Need(foe.Windup<=0&&foe.Mind.Turns==0,"Blocked guardian unexpectedly committed");
                VerifyAudio();
                foe.Delay=0;Tick();
                var owners=pool.Where(p=>p.Stream!=null).ToArray();
                Need(owners.Length==1,"Single accepted Cero warning owner");
                var tell=audioBaseline||chargeBaseline?VerifyAudio(audioBaseline?Voice.Chime:Voice.Charge).Single():owners.Single();
                var stream=(AudioStreamWav)tell.Stream!;
                Need(Mathf.Abs(tell.PitchScale-(audioBaseline?.68f:.60f))<.001f &&
                    Mathf.Abs(tell.VolumeDb-(audioBaseline?-8f:-7.5f))<.001f,"Actual tell pitch/mix mismatch");
                if(!audioBaseline)
                {
                    byte[] pcm=stream.Data;
                    Need(stream.MixRate==44100&&!stream.Stereo&&stream.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                        pcm.Length==64386&&pcm.Length==oldCharge.Length&&
                        pcm.Length/88200f/tell.PitchScale<1.48f&&pcm.Length/88200f/tell.PitchScale>1.12f,
                        "Exact original warning duration and PCM layout");
                    double onset=RmsDb(pcm,1588),whole=RmsDb(pcm,pcm.Length/2);
                    if(chargeBaseline)
                        Need(Sha(pcm)==Sha(oldCharge)&&onset< -60,"Demonstrate actual previous inaudible charge onset");
                    else
                    {
                        Need(Sha(pcm)=="8cf0ae678033ec3c95f493fdb017da66a008c92ed5f10a1839b98430d107d41d"&&
                            pcm.AsSpan(23814).SequenceEqual(oldCharge.AsSpan(23814))&&stream!=generic,
                            "Actual new ignition with identical late charge and distinct prewarm");
                        Need(onset> -24&&onset< -20&&Math.Abs(whole-RmsDb(oldCharge,oldCharge.Length/2))<.6&&
                            Peak(pcm)==Peak(oldCharge)&&MaxDelta(pcm)<=MaxDelta(oldCharge)&&
                            At(pcm,0)==0&&At(pcm,pcm.Length/2-1)==0,
                            "Audible onset, unchanged peak, bounded RMS/transients and endpoints");
                    }
                    GD.Print($"CERO IGNITION {(chargeBaseline?"OLD":"NEW")} first60={onset:F2}dBFS whole={whole:F2}dBFS rawPeak={Peak(pcm)} maxDelta={MaxDelta(pcm)}");
                    // The actual committed warning is protected through
                    // the existing pool; audio-only stress, no game hit.
                    for(int i=0;i<12;i++)audio.Play(AnimeSfxKind.SwordSlash,1,-12);
                    Need(tell.Playing&&tell.Stream==stream&&pool.Count(p=>p.Stream==stream)==1,
                        "Committed warning survives ordinary cue churn");
                }
                ulong id=stream.GetInstanceId();
                Need(tellId==0||id==tellId,"Prewarmed guardian tell stream rebuilt");tellId=id;
                ClearAudio();
                var attack=foe.AttackPlan;
                Need(foe.Mind.Turns==1&&attack.Move==GuardianMove.Cero&&foe.Warning!=null&&foe.Windup>0,
                    "actual first Choir Cero tell missing");
                Need(attack.Shape==GuardianShape.Lane&&Mathf.Abs(attack.Width-2.3f)<.001f&&
                    Mathf.Abs(attack.Depth-10f)<.001f&&Mathf.Abs(attack.Tell-1.48f)<.001f&&
                    attack.Damage==39&&Mathf.Abs(attack.Recovery-1.8f)<.001f,
                    "existing Cero gameplay values changed");
                var mark=foe.Mark;var axis=foe.StrikeAxis;var side=axis.Cross(Vector3.Up);
                var origin=body.Position;
                float lateral=inside?2.20f:2.40f;
                var next=origin+side*lateral;
                if(!ClearTownPath(foe.A.Pos,next))next=origin-side*lateral;
                body.Position=next;body.ResetPhysicsInterpolation();
                Need(ClearTownPath(foe.A.Pos,next)&&GuardianThreat(foe,next)==inside,
                    "real near-edge sample: clear path and expected committed hit test");
                float before=life;
                var oldRootMeshes=GetChildren().OfType<MeshInstance3D>().Select(n=>n.GetInstanceId()).ToHashSet();
                int ticks=0;
                while(foe.Windup>0&&ticks++<120)
                {
                    Need(mark==foe.Mark&&axis==foe.StrikeAxis,"Cero retargeted during existing tell");
                    Tick();
                    if(foe.Windup>0)VerifyAudio(); // No per-frame replay during the committed tell.
                }
                VerifyAudio(inside?[Voice.Beam,Voice.Impact]:[Voice.Beam]);
                GD.Print($"CERO AUDIO {(audioBaseline?"CHIME-BASELINE":chargeBaseline?"CHARGE-BASELINE":"PASS")} inside={inside} chargeOwnerCount=1 blocked=1 windupReplay=0 impactOwners={(inside?2:1)}");
                ClearAudio();
                Need(ticks<120&&Mathf.Abs(ticks*dt-attack.Tell)<=dt+.001f&&foe.Warning==null,
                    "Cero tell duration or cleanup changed");
                float damage=before-life;
                Need(inside?damage>0&&foe.OpenUntil<=time:Mathf.Abs(damage)<.001f&&foe.OpenUntil>time,
                    "near-edge hit versus sidestep punish mismatch");
                MeshInstance3D impact;
                if(baseline)
                {
                    // Run this test before the patch with -- baseline. The
                    // old actual BoxMesh width .94 is much narrower than
                    // the committed width 4.60: .47m versus 2.30m half-width.
                    impact=GetChildren().OfType<MeshInstance3D>().Single(n=>!oldRootMeshes.Contains(n.GetInstanceId())&&
                        n.Mesh is BoxMesh box&&Mathf.Abs(box.Size.X-.94f)<.001f&&Mathf.Abs(box.Size.Z-20f)<.001f);
                    var box=(BoxMesh)impact.Mesh!;
                    Need(box.Size.X*.5f<lateral&&box.Size.X<attack.Width*2f,
                        "baseline visual does not demonstrate discrepancy");
                    GD.Print($"CERO BASELINE inside={inside} actualDamage={damage:F3} renderedWidth={box.Size.X:F2} committedWidth={attack.Width*2:F2}");
                }
                else
                {
                    impact=worldActors.GetNodeOrNull<MeshInstance3D>("Guardian_CeroCommittedImpact")??
                        throw new InvalidOperationException("actual lane-footprint Cero impact missing");
                    Need(impact.Mesh!=null&&impact.GlobalPosition.IsEqualApprox(mark)&&
                        Mathf.Abs(impact.GlobalBasis.Z.Normalized().Dot(axis))>.999f&&
                        impact.Scale.IsEqualApprox(Vector3.One),"impact retargeted or scaled away from committed lane");
                    var verts=impact.Mesh!.GetFaces();
                    Need(verts.Length>=180&&verts.Length<=300&&verts.All(v=>float.IsFinite(v.X+v.Y+v.Z)&&
                        Mathf.Abs(v.X)<=attack.Width+.001f&&Mathf.Abs(v.Z)<=attack.Depth+.001f&&
                        v.Y>=0&&v.Y<=attack.Height),"impact footprint or vertex budget");
                    var bounds=impact.GetAabb();
                    Need(Mathf.Abs(bounds.Size.X-attack.Width*2)<.001f&&
                        Mathf.Abs(bounds.Size.Z-attack.Depth*2)<.001f,
                        "actual footprint still narrower than authoritative lane");
                    foreach(int edge in new[]{-1,1})
                    {
                        // Every visible boundary rail follows the same
                        // current committed rectangle, including both ends.
                        Need(verts.Any(v=>Mathf.Abs(v.X-edge*attack.Width)<.001f&&
                            Mathf.Abs(v.Z+attack.Depth)<.001f)&&verts.Any(v=>
                            Mathf.Abs(v.X-edge*attack.Width)<.001f&&Mathf.Abs(v.Z-attack.Depth)<.001f),
                            "missing actual lane edge endpoint");
                    }
                    Need(impact.MaterialOverride is ShaderMaterial mat&&
                        mat.GetShaderParameter("phase").AsSingle()<.001f,
                        "impact begins at existing strike, not a late visual");
                    GD.Print($"CERO IMPACT PASS inside={inside} actualDamage={damage:F3} width={bounds.Size.X:F2} depth={bounds.Size.Z:F2} tellFrames={ticks}");
                }
                // Real tween cleanup, no extra attack window or orphan
                // marker; the same .18 second presentation in both versions.
                await Frames(18);
                Need(!GodotObject.IsInstanceValid(impact),"impact remained after existing lifetime");
            }
            GD.Print(baseline?"CERO BASELINE COMPLETE 2":"CERO IMPACT COMPLETE 2");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
