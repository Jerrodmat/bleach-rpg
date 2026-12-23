using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Text.Json;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class OrdinaryThreatAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/ordinary-threat-audio-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated headless ordinary-threat-audio-test profile.");SetPhysicsProcess(false);GetTree().Quit(1);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckOrdinaryThreatAudio();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckOrdinaryThreatAudio()
    {
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");int result=0;string stage="setup";
        const float dt=1f/60;
        const string impact="1007c9edd063fc70a2c8198a7745b3494e7c2936e8baba608b47054e37393c7c";
        const string clash="3b4ed540dcfd9aeb0121b5c5dbb9e3bd0ba2933c9712642de1106dd085104a36";
        string[] hashes=["7b8a5894b62c7374a2660cf94fc2e381e1e2413f4699767da39740e20d750302",
            "4c50c166cbe881003fbbed49861a8eba245c79932b8e14c2a993908a240143a0",
            "b798a1d9abe5adb96475f9bccc56f64b372cc3fe049d6f7ed7b729d50a961801"];
        int[] lengths=[19404,17640,26460];float[] gains=[-12,-13,-13];
        static void Need(bool ok,string msg){if(!ok)throw new InvalidOperationException(msg);}
        static string Sha(byte[] data)=>Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            Need(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Immutable V3 bank");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            var pool=audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();Need(pool.Length==8,"Existing eight voice pool");
            AudioStreamPlayer[] Cues()=>pool.Where(p=>p.Stream!=null).ToArray();
            string Describe()=>string.Join(", ",Cues().Select(p=>$"{(p.Stream is AudioStreamWav clip?Sha(clip.Data)[..8]:"non-PCM")} pitch={p.PitchScale:R} gain={p.VolumeDb:R}"));
            void ClearAudio(){foreach(var p in pool){p.Stop();p.Stream=null;}}
            void Silent()=>Need(Cues().Length==0,"Unexpected one-shot: "+Describe());
            var ids=new Dictionary<string,ulong>();
            AudioStreamPlayer Verify(string hash,float pitch,float gain,int length=0)
            {
                var owners=Cues();Need(owners.Length==1,"Single actual audio owner: "+Describe());
                var clip=owners[0].Stream as AudioStreamWav;
                Need(clip!=null&&Sha(clip.Data)==hash&&clip.MixRate==44100&&!clip.Stereo&&clip.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                    (length==0||clip.Data.Length==length)&&owners[0].PitchScale==pitch&&owners[0].VolumeDb==gain,
                    "Exact audio material/clock/gain: "+Describe());
                ulong id=clip!.GetInstanceId();if(ids.TryGetValue(hash,out ulong known))Need(id==known,"Prewarmed material rebuilt");else ids.Add(hash,id);
                return owners[0];
            }
            int commits=0;
            foreach(int realm in new[]{0,2})
            {
                stage=$"realm{realm}/setup";string file=ProjectSettings.GlobalizePath("user://ordinary-threat-"+realm+".json");
                File.WriteAllText(file,JsonSerializer.Serialize(new{Route=1,Awakened=true,Level=43,Training=3,OriginStep=3,
                    Realm=realm,Cleared=3,Remembered=7,Uses=new[]{26,26,26,26}}));
                j=Journey.Load(file);j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();await Frames(4);
                Need(j.Awakened&&j.Realm==realm&&!j.OpeningActive&&!Online&&!duel&&j.PatrolIdentity.Side==Banner.None,
                    "Valid ordinary neutral solo hunt");
                Vector3 origin=new(0,0,-10);
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                for(int k=0;k<12&&!body.IsOnFloor();k++){await Frames(1);body.Velocity=Vector3.Down*3;body.MoveAndSlide();}
                Need(body.IsOnFloor(),"Real grounded hunt lane");origin=body.Position;
                var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.First(a=>ClearTownPath(origin,origin+a*8)&&ClearTownPath(origin,origin-a*6));
                void ResetBout(Foe f,float gap)
                {
                    ResetFlow();time+=18;guard=false;ward=dodge=dash=recovery=evadeUntil=0;life=MaxLife;energy=100;
                    body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                    foreach(var other in foes)
                    {
                        other.Recover();ClearWarning(other);other.ClearArt();other.Hp=0;other.Respawn=60;
                        other.A.Root.Hide();other.Delay=60;
                    }
                    f.Hp=f.Max;f.A.Pos=origin+axis*gap;f.A.Root.Show();f.Delay=0;f.NextCast=0;
                    yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;ClearAudio();
                    Need(f.A.MovementAudioForm==3&&OnWatch(f)&&ClearTownPath(body.Position,f.A.Pos),"Actual roaming Hollow and clear lane");
                }
                void Tick(Foe f){time+=dt;TickFoe(f,dt);}
                void Commit(Foe f,int family,bool lunge=false)
                {
                    float expected=EnemyDuration(f),priorHp=life,sp=energy;
                    Tick(f);
                    Need(f.Warning!=null&&f.Windup==expected&&f.Duration==expected&&f.HunterLunge==lunge&&InsideAttack(f)&&
                        life==priorHp&&energy==sp&&f.Hp==f.Max,"Real nearby authoritative warning and unchanged gameplay");
                    var expectedMark=(lunge?f.HunterLanding:f.A.Pos)+Vector3.Up*.055f;
                    Need(f.Warning!.Position.IsEqualApprox(expectedMark)&&f.Warning.Mesh is PlaneMesh plane&&
                        plane.Size.IsEqualApprox(Vector2.One*Radius(f)*2),"Actual committed danger geometry");
                    if(baseline)Silent();else Verify(hashes[family],1,gains[family],lengths[family]);
                    GD.Print($"ORDINARY THREAT realm={realm} id={f.WorldId} role={family} lunge={lunge} tell={expected:R} radius={Radius(f):R} owners={Cues().Length}");
                    commits++;ClearAudio();Tick(f);Silent();Need(f.Windup<expected&&f.Windup>0,"Existing warning clock and no repeat");
                }
                void Resolve(Foe f,string defense)
                {
                    float before=life;int count=0;float lossExpected=0;
                    if(defense=="guard")guard=true;
                    if(defense=="miss")body.Position=origin-axis*4.5f;
                    body.ResetPhysicsInterpolation();
                    if(defense=="hit"||defense=="guard")lossExpected=EnemyProgress.Strike(f.WorldId,realm).Damage*FieldAtPlayer().Incoming*(guard?.3f:1);
                    while(f.Windup>0&&count++<120)
                    {
                        if(defense=="dodge"&&f.Windup<.13f&&dodge<=0)
                        {
                            Need(InsideAttack(f),"Actual late dodge begins inside the live lane");
                            Dodge();Need(dodge>0&&flow.CounterUntil>time&&life==before,"Actual precision evade accepted");
                            Need(Cues().Length>0&&Cues().All(p=>p.Stream is AudioStreamWav clip&&!hashes.Contains(Sha(clip.Data))),
                                "Actual movement/precision cues but no repeated tell");ClearAudio();
                        }
                        Tick(f);
                        if(f.Windup>0)Silent();
                    }
                    Need(f.Windup<=0&&f.Warning==null&&count<120&&Mathf.Abs(before-life-lossExpected)<.02f,
                        $"Original {defense} contact loss={before-life:R} expected={lossExpected:R}");
                    if(defense=="hit")Verify(impact,1,-5,18964);
                    else if(defense=="guard")Verify(clash,1,-5);
                    else Silent();
                    GD.Print($"ORDINARY THREAT realm={realm} id={f.WorldId} {defense} loss={before-life:R} resolutionTicks={count}");
                    guard=false;ClearAudio();
                }
                var actualHunter=foes.Single(f=>f.WorldId==1);var actualFlanker=foes.Single(f=>f.WorldId==2);
                var sentry=foes.Single(f=>f.WorldId==3);
                stage=$"realm{realm}/hunter-hit";ResetBout(actualHunter,1.65f);Commit(actualHunter,0);Resolve(actualHunter,"hit");
                stage=$"realm{realm}/flanker-guard";ResetBout(actualFlanker,1.65f);Commit(actualFlanker,1);Resolve(actualFlanker,"guard");
                stage=$"realm{realm}/sentry-dodge";ResetBout(sentry,1.65f);Commit(sentry,2);Resolve(sentry,"dodge");
                stage=$"realm{realm}/sentry-miss";ResetBout(sentry,1.65f);Commit(sentry,2);Resolve(sentry,"miss");
                if(realm==2)
                {
                    stage="Hueco actual hunter lunge";ResetBout(actualHunter,4.0f);Commit(actualHunter,0,true);
                    Need(actualHunter.HunterLanding.IsEqualApprox(origin)&&actualHunter.HunterTakeoff.IsEqualApprox(origin+axis*4),
                        "Real accepted HunterLanding snapshot");Resolve(actualHunter,"hit");
                }
                stage=$"realm{realm}/far";ResetBout(actualHunter,8);Tick(actualHunter);
                Need(actualHunter.Warning==null&&actualHunter.Windup<=0,"Far actual AI does not commit");Silent();
                stage=$"realm{realm}/overlap";ResetBout(actualHunter,1.65f);
                actualFlanker.Hp=actualFlanker.Max;actualFlanker.A.Pos=origin+axis*2;actualFlanker.A.Root.Show();
                Warn(actualFlanker);Need(actualFlanker.Warning!=null,"Existing overlapping warning preparation");Silent();
                Tick(actualHunter);Need(actualHunter.Warning==null&&actualHunter.Windup<=0,"Actual existing same-lane spacing rejects second commit");Silent();
                stage=$"realm{realm}/friendly";Need(j.JoinFaction(Banner.Home),"Join actual friendly faction");ResetBout(actualHunter,1.65f);
                Need(Friendly(actualHunter),"Actual friendly Hunter");Tick(actualHunter);Need(actualHunter.Warning==null,"Friendly cannot commit");Silent();
                Need(j.JoinFaction(Banner.None),"Leave faction");
                stage=$"realm{realm}/silent-hydration";ResetBout(actualHunter,1.65f);
                // This is the unchanged helper as used by the real replicated
                // warning hydration path, not a simulated network packet.
                Warn(actualHunter);Need(actualHunter.Warning!=null,"Legacy helper still builds warning");Silent();
                ClearWarning(actualHunter);ClearAudio();
                if(realm==0)
                {
                    stage="actual practice F";Practice();Need(practice!=null,"Actual practice created");ClearAudio();
                    using var e=new InputEventKey{Keycode=Key.F,Pressed=true,Echo=false};_UnhandledInput(e);
                    Need(practice!.Warning!=null,"Actual practice F remains live warning");Silent();EndPractice();
                }
            }
            Need(commits==9&&(baseline?ids.Count==2:hashes.All(ids.ContainsKey)),"Three actual materials, original contact controls");
            GD.Print($"ORDINARY THREAT AUDIO {(baseline?"BASELINE":"CANDIDATE")} COMPLETE 9 accepted actual commitments, role/lunge, hit/guard/dodge/miss, far/overlap/friendly/legacy/practice");
        }
        catch(Exception e){result=1;GD.PushError(stage+": "+e);}
        finally
        {
            if(GodotObject.IsInstanceValid(audio)&&audio.IsInsideTree())
            {
                foreach(var p in audio.GetChildren().OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}
                ulong began=Time.GetTicksMsec();int frames=0;
                do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}while(frames<4||Time.GetTicksMsec()-began<250);
                audio.QueueFree();for(int i=0;i<4;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(GodotObject.IsInstanceValid(audio)){GD.PushError("Owned audio pool not freed after native drain");result=1;}
            }
            GetTree().Quit(result);
        }
    }
}
