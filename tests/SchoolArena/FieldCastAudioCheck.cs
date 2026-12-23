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

public partial class FieldCastAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/field-cast-audio-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated headless field-cast-audio-test profile.");SetPhysicsProcess(false);GetTree().Quit(1);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckFieldCastAudio();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckFieldCastAudio()
    {
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");int result=0;string stage="setup";
        const float dt=1f/60;
        const string impact="1007c9edd063fc70a2c8198a7745b3494e7c2936e8baba608b47054e37393c7c";
        string[] hashes=["d0147fd3cec4c9d98a1445b212caed1fad0239f851f28530adf00a78582c6683",
            "0e5a9b9bfc5c8d49455f99025595e77c011575673441e3359967515194ad88a0",
            "111e527cd253385059d7ac29333686243108a1014083ab8fb220f67fb9cf3c15",
            "28cd8f08d9ef128cc0395756f8c950ef322abf764a7b6b4c7048cf3dfb1e574c"];
        int[] lengths=[52920,22932,54684,26460];float[] gains=[-12,-9,-13,-10];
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
            var pool=audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();Need(pool.Length==8,"Existing eight voices");
            AudioStreamPlayer[] Cues()=>pool.Where(p=>p.Stream!=null).ToArray();
            string Describe()=>string.Join(", ",Cues().Select(p=>$"{(p.Stream is AudioStreamWav clip?Sha(clip.Data)[..8]:"non-PCM")} pitch={p.PitchScale:R} gain={p.VolumeDb:R}"));
            void ClearAudio(){foreach(var p in pool){p.Stop();p.Stream=null;}}
            void Silent()=>Need(Cues().Length==0,"Unexpected cue: "+Describe());
            bool IsFieldCue(AudioStreamPlayer p)=>p.Stream is AudioStreamWav c&&hashes.Contains(Sha(c.Data));
            void NoFieldCue()=>Need(!Cues().Any(IsFieldCue),"Unexpected dedicated field cue: "+Describe());
            var ids=new Dictionary<string,ulong>();
            void Verify(string hash,float pitch,float gain,int length=0)
            {
                var owners=Cues().Where(p=>p.Stream is AudioStreamWav s&&Sha(s.Data)==hash&&p.PitchScale==pitch&&p.VolumeDb==gain).ToArray();
                Need(owners.Length==1,"Exactly one actual source/pitch/gain: "+Describe());
                var clip=(AudioStreamWav)owners[0].Stream!;
                Need(clip.MixRate==44100&&!clip.Stereo&&clip.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                    (length==0||clip.Data.Length==length),"Exact actual PCM length/format");
                ulong id=clip.GetInstanceId();if(ids.TryGetValue(hash,out ulong old))Need(id==old,"Prewarmed resource rebuilt");else ids.Add(hash,id);
            }
            int admitted=0,discharged=0;
            for(int realm=1;realm<=2;realm++)
            {
                stage=$"realm{realm}/setup";string file=ProjectSettings.GlobalizePath("user://field-cast-audio-"+realm+".json");
                File.WriteAllText(file,JsonSerializer.Serialize(new{Route=5,Awakened=true,Level=43,Training=3,OriginStep=3,
                    Realm=realm,Cleared=realm,Remembered=7,Uses=new[]{26,26,26,26}}));
                j=Journey.Load(file);j.StartTestRun();wardrobe=Wardrobe.Starter(5);Build();await Frames(4);
                Need(j.Awakened&&j.Realm==realm&&!j.OpeningActive&&!Online&&!duel&&j.PatrolIdentity.Side==Banner.None,
                    "Valid actual solo neutral ordinary field profile");
                var a=foes.Single(f=>f.WorldId==3);var b=foes.Single(f=>f.WorldId==6);
                var origin=new Vector3(0,0,-10);body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                for(int k=0;k<12&&!body.IsOnFloor();k++){await Frames(1);body.Velocity=Vector3.Down*3;body.MoveAndSlide();}
                Need(body.IsOnFloor(),"Actual grounded cast intercept lane");origin=body.Position;
                var dir=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(v=>
                    ClearTownPath(origin,origin+v*7.5f)&&ClearTownPath(origin,origin-v*8.7f));
                Need(dir!=Vector3.Zero,"Actual clear aim corridors");
                bool hado=realm==1;int family=hado?2:0;
                void Reset(bool both=true)
                {
                    ResetFlow();time+=20;clashReady=0;guard=false;dodge=dash=ward=recovery=evadeUntil=0;energy=100;life=MaxLife;
                    Array.Clear(cooldown);release=new();body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                    foreach(var f in foes)
                    {
                        f.Recover();ClearWarning(f);f.ClearArt();f.Hp=0;f.Respawn=60;f.A.Root.Hide();f.Delay=60;
                    }
                    a.A.Pos=origin+dir*7.5f;b.A.Pos=origin-dir*8.7f;
                    foreach(var f in both?new[]{a,b}:new[]{a}){f.Hp=f.Max;f.A.Root.Show();f.Delay=0;f.NextCast=0;}
                    focus=allyFocus=null;ClearAudio();
                    Need(a.A.MovementAudioForm==3&&!Friendly(a)&&Engaged(a)&&HadoSentry(a)==hado,"Actual enemy identity/range");
                }
                void Lock(Foe f)
                {
                    if(focus!=null)ToggleFocus();yaw=Facing(Flat(f.A.Pos-body.Position));ToggleFocus();
                    Need(focus==f,"Real Tab target selection");
                }
                void Tick(Foe f){time+=dt;TickFoe(f,dt);}
                float Commit(Foe f)
                {
                    float before=life,sp=energy;int hp=f.Hp;Tick(f);
                    Need(Mathf.Abs(f.CastUntil-time-1.55f)<.001f&&Mathf.Abs(f.NextCast-time-9)<.001f&&
                        life==before&&energy==sp&&f.Hp==hp,"Actual unmodified cast start/deadline/cooldown");
                    Need((f.HadoWarning!=null)==hado,"Actual fixed versus tracking cast geometry");
                    if(hado)Need(InHado(f,body.Position)&&f.HadoWarning!.Mesh is PlaneMesh mesh&&
                        Mathf.IsEqualApprox(mesh.Size.X,EnemyProgress.HadoHalfWidth*2)&&Mathf.IsEqualApprox(mesh.Size.Y,f.HadoReach),
                        "Unchanged actual Hadō authored lane");
                    if(baseline)Silent();else{Need(Cues().Length==1,"One actual ignition: "+Describe());Verify(hashes[family],1,gains[family],lengths[family]);}
                    GD.Print($"FIELD CAST AUDIO realm={realm} owner={f.WorldId} ignition {f.CastUntil-time:R} cooldown={f.NextCast-time:R} cues={Cues().Length}");
                    admitted++;float end=f.CastUntil;ClearAudio();Tick(f);Silent();Need(f.CastUntil==end,"No replay/clock change");return end;
                }
                void Resolve(Foe f,float deadline,string defense)
                {
                    float before=life;var mark=f.HadoWarning;var start=f.HadoOrigin;var axis=f.HadoAxis;float reach=f.HadoReach;int count=0;
                    if(defense=="sidestep")
                    {
                        var side=axis.Cross(Vector3.Up);var p=new[]{origin+side*1.6f,origin-side*1.6f}.First(v=>
                            ClearTownPath(f.A.Pos,v)&&ClearTownPath(origin,v));
                        body.Position=p;body.ResetPhysicsInterpolation();Need(!InHado(f,p)&&Engaged(f),"Actual side exit from fixed Hado lane");
                    }
                    while(f.CastUntil>0&&count++<120)
                    {
                        if(defense=="dodge"&&f.CastUntil-time<.12f&&dodge<=0)
                        {
                            Dodge();Need(dodge>0&&life==before,"Actual late tracking-shot evade");
                            Need(Cues().Length>0,"Existing movement one-shot");NoFieldCue();ClearAudio();
                        }
                        Tick(f);
                        if(f.CastUntil>0)
                        {
                            Silent();Need(f.CastUntil==deadline&&f.HadoWarning==mark&&f.HadoOrigin==start&&f.HadoAxis==axis&&f.HadoReach==reach,
                                "Existing fixed or tracking cast not re-aimed/replayed");
                        }
                    }
                    float expected=defense=="hit"?IncomingDamage(f)*FieldAtPlayer().Incoming:0;
                    Need(f.CastUntil==0&&f.HadoWarning==null&&count<120&&time>=deadline-.001f&&time<deadline+dt+.001f&&
                        Mathf.Abs(before-life-expected)<.02f&&Mathf.Abs(f.Delay-1.3f)<.001f,
                        $"Original resolution/HP/recovery actual={before-life:R} expected={expected:R} time={time:R} deadline={deadline:R}");
                    int owners=(baseline?0:1)+(defense=="hit"?1:0);
                    Need(Cues().Length==owners,"One genuine discharge plus separate actual Hurt only when hit: "+Describe());
                    if(!baseline)Verify(hashes[family+1],1,gains[family+1],lengths[family+1]);
                    if(defense=="hit")Verify(impact,1,-5,18964);
                    GD.Print($"FIELD CAST AUDIO realm={realm} owner={f.WorldId} {defense} hpLoss={before-life:R} dischargeClock={time-deadline:R} cues={Cues().Length}");
                    discharged++;ClearAudio();dodge=dash=0;
                }
                stage=$"realm{realm}/unlocked";Reset();Tick(a);Need(a.CastUntil==0&&a.NextCast==0,"No lock, no commitment");Silent();
                stage=$"realm{realm}/reserved";Reset();Lock(a);float first=Commit(a);Lock(b);Tick(a);Tick(b);
                Need(a.CastUntil==first&&b.CastUntil==0&&b.NextCast==0&&b.Warning==null,"Existing second caster reservation; lock switch cannot cancel first");Silent();
                Resolve(a,first,"hit");float second=Commit(b);Need(second-first>=1.55f,"Second only after first existing deadline resolved");Resolve(b,second,"hit");
                stage=$"realm{realm}/avoid";Reset(false);Lock(a);float avoided=Commit(a);Resolve(a,avoided,hado?"sidestep":"dodge");
                stage=$"realm{realm}/interrupted reservation";Reset();Lock(a);float cancelled=Commit(a);Lock(b);ClearWarning(a);
                Need(a.CastUntil==0&&a.HadoWarning==null,"Existing warning clear immediately retires actual cast");Silent();
                float afterClear=Commit(b);Need(afterClear<cancelled+1.55f,"Clear releases reservation immediately");Resolve(b,afterClear,"hit");
                stage=$"realm{realm}/actual X interceptor";Reset(false);Lock(a);float originalDeadline=Commit(a);
                using(var x=new InputEventKey{Keycode=Key.X,Pressed=true,Echo=false})_UnhandledInput(x);
                Need(a.CastUntil==0&&a.HadoWarning==null&&time<originalDeadline,"Real X contest interrupts accepted cast before deadline");NoFieldCue();ClearAudio();
                int clashTicks=0;while(clash!=null&&clashTicks++<600){TickClash();NoFieldCue();ClearAudio();}
                Need(clash==null&&clashTicks<600,"Original real contest completes normally");
                Need(!Cues().Any(IsFieldCue),"No fake discharge after actual intercept");
                GD.Print($"FIELD CAST AUDIO realm={realm} original X cleared cast; clashTicks={clashTicks}");
                await Frames(3);
            }
            Need(admitted==12&&discharged==8&&(baseline?ids.Count==1:hashes.All(ids.ContainsKey)),"All real cast phases and original contact controls");
            GD.Print($"FIELD CAST AUDIO {(baseline?"BASELINE":"CANDIDATE")} COMPLETE 12 commitments, 8 deliveries, 2 explicit clears, 2 X interceptions, second reservation/lock/avoid/clear controls");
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
