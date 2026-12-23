using Godot;
using System.IO;
using System.Security.Cryptography;
using BleachRpg.GodotGame.Audio;
using Voice=BleachRpg.GodotGame.Audio.InkSoundSynth.Voice;

namespace Adventure;

// Actual Segunda stage, school techniques and target damage, with the
// existing shader's committed phase and selected native audio stream
// inspected in the same action tick. No test playback scheduling hook.
public partial class LanzaCueCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/lanza-cue-test"));
        if(DisplayServer.GetName()!="headless" ||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PushError("Use isolated headless lanza-cue-test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(() => { _ = CheckLanzaCues(); }).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckLanzaCues()
    {
        const int targetHp=100000;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        static void Need(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
        }
        async Task Frames(int n=2)
        {
            for(int k=0;k<n;k++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        async Task Wait(float seconds)=>await ToSignal(GetTree().CreateTimer(seconds),SceneTreeTimer.SignalName.Timeout);

        try
        {
            byte[] raw=Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat");
            using var input=new MemoryStream(raw,false);
            bool parsed=InkSoundBank.TryReadCinematic(input,out var bank);
            Need(parsed&&InkSoundBank.CinematicVersion==3&&bank.Count==290,"Production V3 bank version/key count");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://lanza-synthetic.json");
            File.WriteAllText(file,"""
                {"Route":5,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,
                "SurveyRank":2,"Remembered":7}
                """);
            j=Journey.Load(file);j.StartTestRun();
            Need(j.ResurreccionUnlocked&&j.SegundaEtapa&&j.EquipTalent(Talent.None)&&!j.OpeningActive,
                "Actual earned legacy Segunda progression");
            wardrobe=Wardrobe.Starter(5);Build();await Frames(4);
            var pool=audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
            Need(pool.Length==8,"Original audio pool count");
            int prior=-1,accepted=0,blocked=0;
            void ClearPool(){foreach(var voice in pool){voice.Stop();voice.Stream=null;}}
            (float Duration,double Early,float PeakMs,ulong Id) Verify(string school,bool peak,bool activation,bool finale)
            {
                var active=pool.Where(p=>p.Stream!=null).ToArray();
                Need(active.Length==1,"One actual school action must own exactly one audio cue");
                int i=Array.IndexOf(pool,active[0]);
                Need(prior<0||i==(prior+1)%pool.Length,"Unexpected pool index advance");
                prior=i;
                var expected=!baseline&&school=="Black Antlers"&&peak&&finale&&!activation?
                    Voice.ArrancarLance:Voice.ArrancarBeam;
                var key=new InkSoundBank.Key(expected,peak,activation,finale&&!activation,0);
                var s=active[0].Stream as AudioStreamWav;
                Need(s!=null&&s.MixRate==44100&&!s.Stereo&&s.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                    s.Data.AsSpan().SequenceEqual(bank[key]),"Actual dispatch did not choose exact audited PCM "+key);
                Need(Mathf.Abs(active[0].PitchScale-1)<.0001f&&
                    Mathf.Abs(active[0].VolumeDb-(activation?-7f:finale?-5.5f:-7f))<.0001f,
                    "Existing audio mix/pitch changed");
                byte[] pcm=s!.Data;
                double energy=0,early=0;
                int peakAt=0,peakValue=0;
                for(int pos=0;pos<pcm.Length/2;pos++)
                {
                    int sample=(short)(pcm[pos*2]|pcm[pos*2+1]<<8);
                    double square=(double)sample*sample;
                    energy+=square;
                    if(pos<1323)early+=square; // exact first 30ms at 44.1kHz
                    if(Math.Abs(sample)>peakValue){peakValue=Math.Abs(sample);peakAt=pos;}
                }
                float duration=pcm.Length/88200f;
                float onsetPeak=peakAt/44.1f;
                double portion=early/energy;
                GD.Print($"LANZA AUDIO {(baseline?"BASELINE":"PASS")} {school} peak={peak} activation={activation} finale={finale} "+
                    $"voice={expected} duration={duration:F3}s early30={100*portion:F3}% peakMs={onsetPeak:F2}");
                accepted++;
                return(duration,portion,onsetPeak,s.GetInstanceId());
            }

            var origin=new Vector3(0,0,-10);
            body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            var axes=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right};
            const float gap=8f;
            Vector3 axis=axes.FirstOrDefault(a=>ClearTownPath(origin,origin+a*3)&&
                ClearTownPath(origin,origin+a*gap)&&
                ClearTownPath(origin,origin+a*gap+a.Cross(Vector3.Up)*1.5f)&&
                ClearTownPath(origin+a*gap,origin+a*gap+a.Cross(Vector3.Up)*1.5f)&&
                ClearTownPath(origin,origin+a*gap-a.Cross(Vector3.Up)*3.5f));
            Need(axis!=Vector3.Zero,"Actual terrain has close and long clear test lanes");
            var side=axis.Cross(Vector3.Up);
            Foe primary=foes[2],near=foes[3],miss=foes[4];
            void Targets()
            {
                foreach(var f in foes)
                {
                    f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Respawn=0;f.Hp=0;f.A.Root.Hide();
                }
                foreach(var f in new[]{primary,near,miss})
                {
                    f.Hp=f.Max=targetHp;f.A.Root.Show();f.CastUntil=0;
                    Need(!f.Heavyweight&&!Friendly(f)&&!Shielded(f),"Ordinary unlocked target");
                }
                primary.A.Pos=origin+axis*gap;
                near.A.Pos=origin+axis*gap+side*1.5f;
                miss.A.Pos=origin+axis*gap-side*3.5f;
                focus=primary;
            }
            void Stage(string key)
            {
                release=new();EndRegalia();ResetFlow();ResetReiatsu();
                int index=Array.FindIndex(j.Schools,s=>s.Name==key);
                Need(index>=0&&j.Study(index)&&j.ActiveSchool?.Name==key,"Actual school selection "+key);
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                guard=false;ward=dodge=dash=recovery=0;energy=100;life=MaxLife;time+=20;saveAt=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                Targets();
                release.Land(true,false,false,false);
                ClearPool();ActivateRelease();
                Need(Released&&!release.Segunda,"Actual first V did not activate Resurreccion");
                Verify(key,false,true,false);
            }
            void Segunda(string key)
            {
                ClearPool();ActivateRelease();
                Need(Released&&release.Segunda&&player.RegaliaFx?.Stage==Manifestation.Segunda,
                    "Actual second V did not activate Segunda");
                Verify(key,true,true,false);
            }

            async Task<(float Duration,double Early,float PeakMs,ulong Id)> Finale(string key,bool lanza)
            {
                Targets();ClearSetup();
                recovery=0;energy=80;body.Velocity=Vector3.Zero;
                var art=j.TechniqueFor(12);
                Need(art.Range==20&&art.Cost==(lanza?26:24),"Original school range/cost");
                var primaryBefore=primary.A.Pos;
                var old=worldActors.GetChildren().OfType<MeshInstance3D>().Select(m=>m.GetInstanceId()).ToHashSet();
                ClearPool();CastTechnique(12);
                Need(primary.Hp<targetHp&&miss.Hp==targetHp&&
                    (lanza?near.Hp<targetHp:near.Hp==targetHp),"Existing burst vs line target footprint changed");
                Need(Mathf.Abs(energy-(80-art.Cost))<.002f&&Mathf.Abs(extraCooldowns[12]-art.Cooldown)<.002f&&
                    Mathf.Abs(recovery-.28f)<.002f,"Original damage commitment/cost/recovery/cooldown");
                var result=Verify(key,true,false,true);
                string fxName="ArrancarSignature_"+key.Replace(" ","");
                var effect=worldActors.GetChildren().OfType<MeshInstance3D>().Single(m=>
                    !old.Contains(m.GetInstanceId())&&m.Name.ToString().StartsWith(fxName,StringComparison.Ordinal));
                var mat=(ShaderMaterial)effect.MaterialOverride!;
                var center=mat.GetShaderParameter("impact_position").AsVector3()+effect.GlobalPosition;
                Need(mat.GetShaderParameter("phase").AsSingle()<.001f&&
                    center.DistanceTo(primaryBefore+Vector3.Up*1.1f)<.002f&&
                    effect.GlobalPosition.DistanceTo(origin+Vector3.Up*1.1f)<.002f,
                    "Real world cast did not begin at this damage tick/target center");
                using var arrays=effect.Mesh!.SurfaceGetArrays(0);
                var vertices=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var uv=arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                var motion=arrays[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
                Need(vertices.Length==uv.Length&&uv.Length==motion.Length&&
                    vertices.All(v=>float.IsFinite(v.X+v.Y+v.Z)),"Actual cast geometry arrays");
                if(lanza)
                {
                    var rings=Enumerable.Range(0,uv.Length).Where(i=>
                        motion[i].X>2.5f&&Mathf.Abs(uv[i].X+.04f)<.0002f&&
                        (Mathf.Abs(uv[i].Y-.81f)<.0002f||Mathf.Abs(uv[i].Y-.33f)<.0002f)).ToArray();
                    Need(rings.Length==2*24*6&&rings.All(i=>
                        // Actual AQInk shader local age at phase=0. Both
                        // existing contact rings are already visibly born.
                        -uv[i].X/Mathf.Max(.02f,uv[i].Y-uv[i].X)>=.045f&&
                        (vertices[i]+effect.GlobalPosition).DistanceTo(center)<1.9f),
                        "Lanza's actual rings no longer confirm immediate target contact");
                    if(baseline)
                        Need(result.Early<.01&&result.PeakMs>30f&&Mathf.Abs(result.Duration-.97f)<.002f,
                            "Baseline did not expose beam startup mismatch");
                    else
                        Need(result.Early>.30&&result.PeakMs<22f&&Mathf.Abs(result.Duration-.68f)<.002f,
                            "New lance PCM does not deliver early energy at the committed strike");
                }
                int hp=primary.Hp;float sp=energy;
                recovery=0;ClearPool();CastTechnique(12);
                Need(primary.Hp==hp&&Mathf.Abs(energy-sp)<.001f&&pool.All(p=>p.Stream==null),
                    "Blocked cooldown replay emitted damage/audio");
                blocked++;
                await Wait(1.09f);await Frames();
                Need(!GodotObject.IsInstanceValid(effect),"Existing signature cleanup leaked");
                GD.Print($"LANZA ACTUAL {key} primary={targetHp-primary.Hp} other={targetHp-near.Hp} miss={targetHp-miss.Hp}");
                return result;
            }

            Stage("Black Antlers");
            float before=energy;
            ClearPool();CastTechnique(12);
            Need(!release.Segunda&&primary.Hp==targetHp&&energy==before&&extraCooldowns[12]==0&&
                pool.All(p=>p.Stream==null),"Blocked first-stage Lanza emitted a cue/hit");
            blocked++;
            Segunda("Black Antlers");
            primary.A.Pos=origin+axis*3f;focus=primary;energy=80;recovery=0;
            ClearPool();CastTechnique(11);
            Need(primary.Hp<targetHp&&extraCooldowns[11]>0,"Actual advanced opener did not hit");
            Verify("Black Antlers",true,false,false);
            // Both ordinary casts use the same node name; let the existing
            // opener lifetime retire before inspecting the unique finale.
            await Wait(.75f);await Frames();
            var lance=await Finale("Black Antlers",true);

            Stage("Dark Pinion");Segunda("Dark Pinion");
            var beam=await Finale("Dark Pinion",false);
            Need(beam.Early<.01&&beam.PeakMs>30f&&Mathf.Abs(beam.Duration-.97f)<.002f,
                "Actual Cero Oscuras beam was replaced by lance");
            Need(baseline?lance.Id==beam.Id:lance.Id!=beam.Id,
                "Existing prewarmed stream identity should demonstrate shared baseline vs distinct lance");
            Need(accepted==7&&blocked==3&&pool.Length==8,"Wrong actual stage/cast cue coverage");
            GD.Print($"LANZA CUE {(baseline?"BASELINE":"COMPLETE")} {accepted} accepted, {blocked} blocked; actual contact UV and original bank/pool");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
