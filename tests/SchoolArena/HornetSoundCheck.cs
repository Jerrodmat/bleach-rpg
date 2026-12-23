using Godot;
using System.IO;
using System.Security.Cryptography;
using BleachRpg.GodotGame.Audio;
using Voice=BleachRpg.GodotGame.Audio.InkSoundSynth.Voice;

namespace Adventure;

// Actual school release/technique dispatch; compare every native pooled
// AudioStreamWav with audited existing bank PCM, not a simulated selection.
public partial class HornetSoundCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/hornet-sound-test"));
        if(DisplayServer.GetName()!="headless" ||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PushError("Use isolated headless hornet-sound-test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(() => { _ = CheckHornetSounds(); }).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckHornetSounds()
    {
        static void Need(bool good,string message)
        {
            if(!good)throw new InvalidOperationException(message);
        }
        const int targetHp=100000;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        try
        {
            // Same native dispatch coverage, now against the verified
            // production cinematic bank. V2 is independently SHA checked
            // by the retained offline movement-bank reference test.
            byte[] raw=Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat");
            using var input=new MemoryStream(raw,false);
            bool parsed=InkSoundBank.TryReadCinematic(input,out var bank);
            Need(InkSoundBank.CinematicVersion==3&&parsed&&bank.Count==290,
                "Production cinematic PCM schema/key count");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://hornet-synthetic.json");
            File.WriteAllText(file,"""
                {"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,
                "SurveyRank":2,"Remembered":7,"BellflowerRank":3,
                "BladeQuestStarted":true,"BladeProofs":7,"BladePact":true}
                """);
            j=Journey.Load(file);j.StartTestRun();
            int index=Array.FindIndex(j.Schools,s=>s.Name=="Hornet Moon");
            Need(j.BankaiUnlocked&&j.ReleaseUnlocked&&!j.OpeningActive&&index>=0&&j.Study(index)&&
                j.ActiveSchool?.Name=="Hornet Moon"&&j.EquipTalent(Talent.None),"Actual school and stage unlocks");
            wardrobe=Wardrobe.Starter(1);Build();
            for(int i=0;i<4;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
            var pool=audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
            Need(pool.Length==8,"Audio pool must remain eight voices");
            void ClearPool(){foreach(var voice in pool){voice.Stop();voice.Stream=null;}}
            int played=0,blocked=0,previous=-1;
            ulong Verify(bool bankai,bool releaseCue,bool finale)
            {
                var active=pool.Where(p=>p.Stream!=null).ToArray();
                Need(active.Length==1,"A successful Hornet action must emit exactly one cue");
                int actual=Array.IndexOf(pool,active[0]);
                Need(previous<0||actual==(previous+1)%8,"Audio pool advanced more or less than one slot");
                previous=actual;
                var p=active[0];
                var v=baseline?releaseCue?Voice.Release:Voice.Chime:
                    bankai&&(releaseCue||finale)?Voice.QuincyBlast:Voice.Needle;
                var key=baseline?new InkSoundBank.Key(v,false,false,false,0):
                    new InkSoundBank.Key(v,bankai,releaseCue,finale&&!releaseCue,0);
                float pitch=baseline?(releaseCue?.91f:finale?.78f:1.12f):1f;
                float volume=baseline?(releaseCue?-7f:-8f):
                    releaseCue?(bankai?-6.5f:-8.5f):finale?(bankai?-5.5f:-7.5f):-8.5f;
                var stream=p.Stream as AudioStreamWav;
                Need(stream!=null&&!stream.Stereo&&stream.MixRate==44100&&
                    stream.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                    stream.Data.AsSpan().SequenceEqual(bank[key]),"Wrong existing PCM for actual Hornet dispatch: "+key);
                Need(Mathf.Abs(p.PitchScale-pitch)<.001f&&Mathf.Abs(p.VolumeDb-volume)<.001f,
                    "Actual cue pitch/mix changed unexpectedly");
                string hash=Convert.ToHexString(SHA256.HashData(stream!.Data))[..12];
                GD.Print($"HORNET {(baseline?"BASELINE":"AUDIO")} bankai={bankai} release={releaseCue} finale={finale} voice={v} "+
                    $"pcm={hash} duration={stream.Data.Length/88200f:F3} pool={actual}");
                played++;
                return stream.GetInstanceId();
            }

            foreach(var f in foes)
            {
                f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Respawn=0;f.Hp=0;f.A.Root.Hide();
            }
            body.Position=new(0,0,-10);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            Vector3 origin=body.Position;
            var axes=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right};
            Vector3 axis=axes.FirstOrDefault(a=>ClearTownPath(origin,origin+a*3f)&&ClearTownPath(origin,origin+a*9f));
            Need(axis!=Vector3.Zero,"Open terrain for close sting and ranged Bankai discharge");
            var primary=foes[2];primary.Hp=primary.Max=targetHp;primary.A.Root.Show();primary.CastUntil=0;
            primary.A.Pos=origin+axis*3f;focus=primary;time=10;
            Need(!primary.Heavyweight&&!Friendly(primary)&&!Shielded(primary),"Ordinary unlocked enemy");
            yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
            guard=false;ward=dodge=dash=recovery=0;life=MaxLife;saveAt=0;

            ulong Art(int id,bool bankai,float distance)
            {
                primary.A.Pos=origin+axis*distance;focus=primary;
                recovery=0;energy=80;extraCooldowns[id]=0;time+=.8f;
                var art=j.TechniqueFor(id);
                float before=energy;
                int hp=primary.Hp;
                ClearPool();
                CastTechnique(id);
                Need(primary.Hp<hp&&Mathf.Abs(energy-(before-art.Cost))<.002f&&
                    Mathf.Abs(extraCooldowns[id]-art.Cooldown)<.002f&&
                    Mathf.Abs(recovery-(id==12?.68f:.28f))<.002f,
                    "Audio change must preserve actual hit, cost, cooldown and Sting recovery");
                ulong stream=Verify(bankai,false,id==12);
                // Try again while the real cooldown is nonzero; bypass only
                // general recovery so the actual cooldown gate is exercised.
                recovery=0;hp=primary.Hp;float sp=energy;ClearPool();
                CastTechnique(id);
                Need(pool.All(p=>p.Stream==null)&&primary.Hp==hp&&Mathf.Abs(energy-sp)<.001f,
                    "Blocked cooldown replay produced audio or damage");
                blocked++;
                return stream;
            }

            ulong unreleased=Art(11,false,3f);
            release.Land(true,false,false,false);
            ClearPool();ActivateRelease();
            Need(Released&&!release.Bankai,"Actual first V");
            Verify(false,true,false);
            ulong shikai=Art(11,false,3f);
            Need(unreleased==shikai,"Same original PCM should reuse prewarmed AudioStreamWav");
            Art(12,false,3f);
            ClearPool();ActivateRelease();
            Need(Released&&release.Bankai,"Actual second V");
            Verify(true,true,false);
            Art(11,true,3f);Art(12,true,9f);

            // Secondary Wild Cleaver now uses its actual Bone material,
            // not Hornet, generic chime or an overlapping second voice.
            ClearPool();Need(PlayFactionCue("Wild Cleaver",false,false),"Secondary material cue missing");
            var other=pool.Where(p=>p.Stream!=null).ToArray();
            Need(other.Length==1&&other[0].Stream is AudioStreamWav bone&&
                bone.Data.AsSpan().SequenceEqual(bank[new(Voice.Bone,true,false,false,0)]),
                "Secondary school did not receive its dedicated material");
            Need(played==7&&blocked==5&&pool.Length==8,"Wrong native cue coverage");
            GD.Print($"HORNET SOUND {(baseline?"BASELINE":"COMPLETE")} {played} accepted, {blocked} blocked, exact V3 PCM and prewarmed stream reuse.");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
