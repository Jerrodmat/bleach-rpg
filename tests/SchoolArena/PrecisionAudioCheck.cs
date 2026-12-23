using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BleachRpg.GodotGame.Audio;
using Voice=BleachRpg.GodotGame.Audio.InkSoundSynth.Voice;

namespace Adventure;

public partial class PrecisionAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/precision-audio-test");
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated headless precision-audio-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(CheckPrecisionAudio).CallDeferred();
    }
}

public partial class Expedition
{
    protected async void CheckPrecisionAudio()
    {
        int exitCode=0;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        static void Need(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            using var file=new MemoryStream(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"),false);
            Need(InkSoundBank.TryReadCinematic(file,out var bank)&&bank.Count==290,"Actual V3 bank unavailable");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            Journey Profile(int form)
            {
                var journey=new Journey();journey.Choose(form);
                for(int i=0;i<3;i++){journey.RecordUse((Discipline)i,true);journey.Defeat();}
                Need(journey.Awakened&&journey.Route==form,"Actual fixture awakening");
                journey.StartTestRun();return journey;
            }
            j=Profile(1);wardrobe=Wardrobe.Starter(1);Build();SetupNetwork();await Frames(4);
            var pool=audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
            Need(pool.Length==8,"Existing audio pool changed");
            void Clear(){foreach(var p in pool){p.Stop();p.Stream=null;}}
            AudioStreamPlayer[] Cues()=>pool.Where(p=>p.Stream!=null).ToArray();
            bool Is(AudioStreamPlayer p,Voice v,float pitch,float volume)=>
                p.Stream is AudioStreamWav wav&&wav.MixRate==44100&&!wav.Stereo&&
                wav.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                wav.Data.AsSpan().SequenceEqual(bank[new(v,false,false,false,0)])&&
                Mathf.IsEqualApprox(p.PitchScale,pitch)&&Mathf.IsEqualApprox(p.VolumeDb,volume);
            (Voice voice,float pitch,float gain) Step(int form)=>form switch
            {
                1=>(Voice.FlashStep,1f,-5f),2=>(Voice.StepReishi,1f,-9f),
                3=>(Voice.StepSonido,.94f,-5f),4=>(Voice.StepBringer,.96f,-9f),
                _=>(Voice.StepSonido,1.02f,-6f)
            };
            var target=foes.Single(f=>f.WorldId==3);
            foreach(var f in foes.Where(f=>f!=target)){f.Hp=0;f.A.Root.Hide();}
            for(int form=1;form<=5;form++)
            {
                j=Profile(form);wardrobe=Wardrobe.Starter(form);Refit();Close();await Frames(2);
                void Situation(float remaining)
                {
                    ResetFlow();time+=5;
                    precision="";perfectUntil=0;
                    life=MaxLife;energy=80;guard=false;ward=dodge=dash=recovery=0;
                    body.Position=new Vector3(0,40,-15);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                    target.A.Pos=body.Position+Vector3.Back*1.2f;
                    target.Hp=target.Max;ClearWarning(target);Warn(target);target.Windup=remaining;
                    Need(!Friendly(target)&&InsideAttack(target)&&MovementCombat,"Actual hostile warning and combat gate");
                    Clear();
                }
                var step=Step(form);
                Situation(.10f);float hp=life,cost=StepCost,sp=energy;
                Dodge();var accepted=Cues();
                Need(accepted.Length==2&&accepted.Count(p=>Is(p,step.voice,step.pitch,step.gain))==1,
                    "Exact original origin movement once");
                Need(accepted.Count(p=>baseline?Is(p,Voice.Parry,1f,-5f):Is(p,Voice.Chime,1.47f,-3f))==1,
                    "Exactly one correct accepted precision cue");
                Need(precision=="Perfect dodge"&&counterTarget==target&&life==hp&&
                    Mathf.IsEqualApprox(dodge,Footwork.Duration)&&Mathf.IsEqualApprox(flow.CounterUntil,time+1.15f)&&
                    Mathf.IsEqualApprox(energy,Mathf.Min(100,sp-cost+22)),
                    "Existing accepted dodge mechanics unchanged");
                Clear();Dodge();Hurt(10,target);
                Need(Cues().Length==0&&life==hp,"Blocked repeat step / avoided hit emitted duplicate cue");

                Situation(.30f);hp=life;
                Dodge();var early=Cues();
                Need(early.Length==1&&Is(early[0],step.voice,step.pitch,step.gain)&&
                    counterTarget==null&&flow.CounterUntil<=time&&precision==""&&life==hp,
                    "Early unqualified movement remains only the original step");

                Situation(.10f);hp=life;sp=energy;
                GuardCancel();guard=true;Need(flow.GuardUntil>time,"Real guard input did not open parry window");
                Hurt(10,target);var parry=Cues();
                Need(parry.Length==1&&Is(parry[0],Voice.Parry,1f,-5f),
                    "Real parry lost its original metal cue");
                Need(precision=="Perfect parry"&&counterTarget==target&&life==hp&&
                    Mathf.IsEqualApprox(flow.CounterUntil,time+1.15f)&&
                    Mathf.IsEqualApprox(energy,Mathf.Min(100,sp+22)),
                    "Existing accepted parry mechanics unchanged");
                Clear();Hurt(10,target);var blocked=Cues();
                Need(blocked.Length==1&&Is(blocked[0],Voice.Clash,1f,-5f)&&life<hp,
                    "Ordinary guard lost its actual metal contact, or re-awarded parry");
                ClearWarning(target);guard=false;
                GD.Print($"PRECISION AUDIO form={form} accepted=2 early=1 repeat=0 parry=1 guard=1");
            }
            GD.Print($"PRECISION AUDIO {(baseline?"BASELINE":"NATIVE")} COMPLETE all five origins, exact bank PCM and accepted mechanics.");
        }
        catch(Exception ex){GD.PushError(ex.ToString());exitCode=1;}
        finally
        {
            if(GodotObject.IsInstanceValid(audio))
            {
                foreach(var p in audio.GetChildren().OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}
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
