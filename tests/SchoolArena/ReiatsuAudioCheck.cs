using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Collections.Generic;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class ReiatsuAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/reiatsu-audio-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated headless reiatsu-audio-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckReiatsuAudio();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckReiatsuAudio()
    {
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        const string flash="e0e34958bd862b791b5ea778fbac83c40d3a2fba9e83f54cbdbe545c18cd5060";
        const string reveal="659d47ef2c10f62d638e3523f0f03212640a729a7eb2382f10b966faf31f042c";
        string suppress=baseline?flash:"9ae33734c712b906990478c3d0df7345df6bab994d697dd081fcfbcb1bcde2c7",
            burst=baseline?reveal:"95e4b00b8e530d1db7257bf343702c8a3d60843a44ff0b19782935ad878ddaa2";
        int exitCode=0;
        string stage="setup";
        static void Need(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
        static string Sha(byte[] raw)=>Convert.ToHexString(SHA256.HashData(raw)).ToLowerInvariant();
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            Need(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Exact V3 bank");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            var pool=audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
            Need(pool.Length==8,"Existing pool size");
            void ClearAudio(){foreach(var p in pool){p.Stop();p.Stream=null;}}
            void Silent()=>Need(pool.All(p=>p.Stream==null),"Blocked or expired pressure state emitted cue");
            var ids=new Dictionary<string,ulong>();
            AudioStreamPlayer Verify(string hash,float pitch,float gain,float duration)
            {
                var active=pool.Where(p=>p.Stream!=null).ToArray();
                Need(active.Length==1,"Exactly one actual accepted cue");
                var clip=active[0].Stream as AudioStreamWav;
                Need(clip!=null&&clip.MixRate==44100&&!clip.Stereo&&clip.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                    Sha(clip.Data)==hash&&Mathf.IsEqualApprox(clip.Data.Length/88200f,duration)&&
                    Mathf.IsEqualApprox(active[0].PitchScale,pitch)&&Mathf.IsEqualApprox(active[0].VolumeDb,gain),
                    "Exact prewarmed material, duration, pitch and gain");
                ulong id=clip!.GetInstanceId();
                if(ids.TryGetValue(hash,out ulong prev))Need(id==prev,"Prewarmed pressure cue rebuilt");
                else ids[hash]=id;
                return active[0];
            }
            void PressR()
            {
                using var input=new InputEventKey{Keycode=Key.R,PhysicalKeycode=Key.R,Pressed=true,Echo=false};
                _UnhandledInput(input); // actual existing input route
            }
            for(int sample=0;sample<6;sample++)
            {
                int form=sample==5?1:sample+1;bool activeRelease=sample==5;
                stage=$"origin={form} released={activeRelease}";
                string file=ProjectSettings.GlobalizePath("user://reiatsu-audio-"+sample+".json");
                File.WriteAllText(file,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=form,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=1,Cleared=1,
                    Examined=new[]{true,true,false},Progress=new[]{0,4,0},Uses=new[]{2,2,2,2}
                }));
                j=Journey.Load(file);Need(j.Awakened&&j.BossReady,"Actual staged awakened journey");
                j.StartTestRun();wardrobe=Wardrobe.Starter(form);Build();if(sample==0)SetupNetwork();
                await Frames(4);Need(Form==form&&!Released,"Actual original origin");
                time=10+40*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();ResetReiatsu();
                var near=foes[2];var far=foes[3];
                var boss=Guardian??throw new InvalidOperationException("Actual heavyweight guardian missing");
                foreach(var f in foes)
                {
                    f.Recover();ClearWarning(f);f.ClearArt();
                    f.Hp=0;f.A.Root.Hide();f.Delay=40;
                }
                var origin=new Vector3(0,0,-10);
                var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.First(a=>
                    ClearTownPath(origin,origin+a*7.5f)&&ClearTownPath(origin,origin+a.Cross(Vector3.Up)*3.2f));
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(axis);
                near.A.Pos=origin+axis*4;
                far.A.Pos=origin+axis*7.5f;
                boss.A.Pos=origin+axis.Cross(Vector3.Up)*3.2f;
                foreach(var f in new[]{near,far,boss})
                {
                    f.Hp=f.Max;f.A.Root.Show();
                    Need(!Friendly(f)&&CanFightHere(f,body.Position),"Actual hostile field control");
                }
                Need(!near.Heavyweight&&!far.Heavyweight&&boss.Heavyweight,"Real ordinary/guardian actors");
                await Frames(2);
                if(sample==0)
                {
                    // Actual real step is still its original distinct input
                    // and resource; use before any warning could reward evade.
                    ClearAudio();Dodge();Need(dodge>0,"Actual accepted Shunpo");
                    Verify(flash,1,-5,.19f);
                    ResetFlow();dodge=dash=recovery=0;energy=100;ClearAudio();
                }
                if(activeRelease)
                {
                    Need(j.ReleaseUnlocked&&j.ActiveSchool==null,"Real generic release control");
                    release.Land(true,false,false,false);ClearAudio();ActivateRelease();
                    Need(Released,"Actual form activation");
                    Verify(reveal,.91f,-7,.95f);
                }
                var actualRelease=release.Remaining;
                var pressureMesh=spirit.GetChildren().OfType<MeshInstance3D>().Single();
                float hpBefore=life;
                int nHp=near.Hp,fHp=far.Hp,bHp=boss.Hp;
                var nPos=near.A.Pos;var fPos=far.A.Pos;var bPos=boss.A.Pos;
                ClearAudio();energy=9;PressR();Silent();
                Need(energy==9&&reiatsu.Hidden==0&&spirit.Visible,"Low SP cannot conceal");
                energy=100;
                practice=near;PressR();Silent();practice=null;
                Need(energy==100&&reiatsu.Hidden==0&&spirit.Visible,"Actual practice gate refuses R");
                duel=true;ToggleReiatsu();Silent();duel=false;
                Need(energy==100&&reiatsu.Hidden==0&&spirit.Visible,"Actual duel gate refuses R");
                Warn(near);Warn(far);
                var nearTell=near.Warning;var farTell=far.Warning;
                float farWindup=far.Windup;
                Need(nearTell!=null&&farTell!=null,"Actual two ordinary live warning owners");
                ClearAudio();PressR();
                Need(energy==90&&reiatsu.Hidden==8&&reiatsu.Loud==0&&reiatsu.Recovery==0&&!spirit.Visible&&
                    near.Warning==nearTell&&far.Warning==farTell&&near.Stun==0&&far.Stun==0&&
                    DetectionRadius(near)==2.5f&&DetectionRadius(boss)==16,"Actual concealment state and ordinary detection only");
                Verify(suppress,.68f,-12,.19f);
                Need(body.Position==origin&&body.Velocity==Vector3.Zero&&release.Remaining==actualRelease&&
                    Released==activeRelease&&life==hpBefore,"No displacement, form, health or release-clock change");
                ClearAudio();energy=14;PressR();Silent();
                Need(energy==14&&reiatsu.Hidden==8&&!spirit.Visible,"Actual blocked burst keeps suppression");
                energy=90;ClearAudio();PressR();
                Need(energy==75&&reiatsu.Hidden==0&&reiatsu.Loud==4&&reiatsu.Recovery==10&&spirit.Visible&&
                    DetectionRadius(near)==16&&DetectionRadius(boss)==16,"Actual pressure reveal state and wider detection");
                Need(near.Warning==null&&near.Windup<=0&&near.Stun==ReiatsuProgress.Stagger&&
                    near.Brace==near.Stun&&near.Shove.IsEqualApprox(axis*12)&&
                    far.Warning==farTell&&far.Windup==farWindup&&far.Stun==0&&far.Shove==Vector3.Zero&&
                    boss.Stun==0&&boss.Shove==Vector3.Zero,"Only ordinary in-radius foe staggered");
                Need(near.Hp==nHp&&far.Hp==fHp&&boss.Hp==bHp&&near.A.Pos==nPos&&far.A.Pos==fPos&&boss.A.Pos==bPos&&
                    body.Position==origin&&life==hpBefore&&release.Remaining==actualRelease&&Released==activeRelease,
                    "No damage, teleport, transformation or clock change from R");
                float expectedPower=Released?player.RegaliaFx?.Visual.BurstPower??0:0;
                Need(pressureMesh.Visible&&Mathf.IsEqualApprox(pressureMesh.GetInstanceShaderParameter("phase").AsSingle(),0)&&
                    Mathf.IsEqualApprox(pressureMesh.GetInstanceShaderParameter("burst_power").AsSingle(),expectedPower),
                    "Actual unchanged native pressure animation");
                var owner=Verify(burst,1.36f,-10,.95f);var resource=owner.Stream;
                for(int i=0;i<12;i++)audio.Play(AnimeSfxKind.SwordSlash,1,-11);
                Need(owner.Stream==resource&&owner.Playing&&pool.Length==8,"Existing protected burst category retained");
                ClearAudio();PressR();Silent();
                Need(energy==75&&reiatsu.Recovery==10,"Immediate cooldown refuses R");
                TickReiatsu(4);Silent();
                Need(reiatsu.Loud==0&&reiatsu.Recovery==6&&DetectionRadius(near)==9,"Actual loud lease expires");
                PressR();Silent();Need(energy==75,"Remaining recovery blocks R");
                TickReiatsu(6);Silent();Need(reiatsu.Recovery==0,"Actual recovery expires");
                PressR();Verify(suppress,.68f,-12,.19f);
                Need(energy==65&&reiatsu.Hidden==8,"Next actual concealment");
                ClearAudio();TickReiatsu(7);Silent();
                Need(reiatsu.Hidden==1&&!spirit.Visible,"Actual suppress lease still active");
                TickReiatsu(2);Silent();
                Need(reiatsu.Hidden==0&&reiatsu.Recovery==5&&spirit.Visible&&DetectionRadius(near)==9,
                    "Actual silent concealment expiry");
                PressR();Silent();Need(energy==65,"Expiry recovery gate");
                TickReiatsu(5);Silent();Need(reiatsu.Recovery==0,"Actual final recovery expires");
                PressR();Verify(suppress,.68f,-12,.19f);
                Need(energy==55&&reiatsu.Hidden==8,"Real R available again");
                ClearAudio();ResetReiatsu();ClearWarning(far);
                // Actual method's own unawakened guard, with no save changes.
                if(sample==0)
                {
                    var old=j;j=Journey.Begin(2);Need(!j.Awakened,"Actual unawakened profile");ToggleReiatsu();Silent();j=old;
                    Need(energy==55&&reiatsu.Hidden==0,"Unawakened blocked");
                }
                GD.Print($"REIATSU AUDIO origin={form} release={activeRelease} 2.5/16/9 radius; in-range stagger 1.3s; health unchanged; real block and silent expiry");
            }
            Need(ids.Count==(baseline?2:4),"Actual movement/reveal remain distinct from two new R cues");
            GD.Print($"REIATSU AUDIO {(baseline?"BASELINE":"NATIVE")} COMPLETE 5 origins + actual released control");
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);exitCode=1;}
        finally
        {
            if(GodotObject.IsInstanceValid(audio)&&audio.IsInsideTree())
            {
                foreach(var p in audio.GetChildren().OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}
                ulong began=Time.GetTicksMsec();int frames=0;
                do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
                while(frames<4||Time.GetTicksMsec()-began<250);
                audio.QueueFree();await Frames(5);
                if(GodotObject.IsInstanceValid(audio)){GD.PushError("Actual owned audio not freed");exitCode=1;}
            }
            GetTree().Quit(exitCode);
        }
    }
}
