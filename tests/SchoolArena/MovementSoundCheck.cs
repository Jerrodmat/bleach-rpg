using Godot;
using System;
using System.IO;
using System.Linq;
using BleachRpg.GodotGame.Audio;
namespace Adventure;

public partial class MovementSoundCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/movement-sound-test");
        if(DisplayServer.GetName()!="headless" ||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated headless movement-sound-test profile.");
            GetTree().Quit(1);return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckMovementSounds).CallDeferred();
    }
}
public partial class Expedition
{
    protected async void CheckMovementSounds()
    {
        static void Check(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            Journey Profile(int form)
            {
                if(form==0)return Journey.Begin(2);
                string path=ProjectSettings.GlobalizePath("user://movement-sound-"+form+".json");
                File.WriteAllText(path,$$"""
                    {"Route":{{form}},"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,"SurveyRank":2,"Remembered":7}
                    """);
                return Journey.Load(path);
            }
            j=Profile(1);j.StartTestRun();wardrobe=Wardrobe.Starter(1);
            Build();SetupNetwork();
            for(int i=0;i<3;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
            var pool=audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
            Check(pool.Length==8,"movement changed audio pool cap");
            // Clear streams for attribution (not playback timing). Actual native
            // accepted SpendStep and blocked step methods are still unchanged.
            void ClearPool()
            {
                foreach(var voice in pool){voice.Stop();voice.Stream=null;}
            }
            int priorIndex=-1;
            ulong Accepted(int form,InkSoundSynth.Voice expected,float pitch)
            {
                ClearPool();
                float initialEnergy=energy;
                Check(SpendStep(),"step rejected: "+form);
                var active=pool.Where(v=>v.Stream!=null).ToArray();
                Check(active.Length==1,"expected exactly one movement cue: "+form);
                int index=Array.IndexOf(pool,active[0]);
                Check(priorIndex<0 || index==(priorIndex+1)%pool.Length,"movement pool index advanced more than once");
                priorIndex=index;
                var stream=active[0].Stream as AudioStreamWav;
                Check(stream!=null && stream.Data.AsSpan().SequenceEqual(InkCinematicSynth.Render(expected).Pcm),"wrong movement PCM: "+form);
                Check(Mathf.IsEqualApprox(active[0].PitchScale,pitch),"wrong movement pitch: "+form);
                Check(dodge==Footwork.Duration && dash>0 && energy<initialEnergy,"movement timing/energy: "+form);
                var streamId=stream!.GetInstanceId();
                ClearPool();
                Check(!SpendStep() && pool.All(v=>v.Stream==null),"blocked movement emitted audio: "+form);
                return streamId;
            }
            ulong sonido=0;
            for(int form=0;form<=5;form++)
            {
                j=Profile(form);j.StartTestRun();wardrobe=Wardrobe.Starter(j.Route);
                Check(Form==form && (form!=0 || j.Route==2 && !j.Awakened && j.OpeningActive),$"invalid movement fixture profile {form}: route={j.Route}, awakened={j.Awakened}, opening={j.Opening}");
                Refit();
                footwork=new();steps=new();focus=null;
                dash=dodge=0;energy=100;time=10;combatUntil=time+5;
                var (voice,pitch)=form switch
                {
                    1=>(InkSoundSynth.Voice.FlashStep,1f),
                    2=>(InkSoundSynth.Voice.StepReishi,1f),
                    3=>(InkSoundSynth.Voice.StepSonido,.94f),
                    4=>(InkSoundSynth.Voice.StepBringer,.96f),
                    5=>(InkSoundSynth.Voice.StepSonido,1.02f),
                    _=>(InkSoundSynth.Voice.StepDodge,1f)
                };
                ulong id=Accepted(form,voice,pitch);
                if(form==3)sonido=id;
                if(form==5)Check(id==sonido,"Sonido family did not reuse same prewarmed stream");
                if(form==4)
                {
                    // First accepted kick opens the .68s follow-up window.
                    // Advance footwork time to the actual second-kick window;
                    // clear countdowns as physics would after the first kick.
                    Check(footwork.Cooldown==.24f,"first kick cooldown");
                    footwork.Tick(.30f);time+=.30f;dash=dodge=0;energy=100;
                    Check(Accepted(form,voice,1.06f)==id,"Bringer kick did not reuse stream");
                    Check(footwork.Cooldown==.68f,"second kick cooldown");
                }
            }
            GD.Print("MOVEMENT SOUND CHECK COMPLETE 7 accepted/7 blocked; exact per-form PCM, pitch, prewarmed stream reuse and 8-slot pool.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
