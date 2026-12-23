using Godot;
using System;
using System.IO;
using System.Linq;
using BleachRpg.GodotGame.Audio;
using Voice=BleachRpg.GodotGame.Audio.InkSoundSynth.Voice;

namespace Adventure;
public partial class TravelAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/travel-audio-test");
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated headless travel-audio-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(CheckTravelAudio).CallDeferred();
    }
}

public partial class Expedition
{
    protected async void CheckTravelAudio()
    {
        const float dt=1f/60f;
        int exitCode=0;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        static void Need(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
        async Task Frames(int count)
        {for(int i=0;i<count;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            using var file=new MemoryStream(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"),false);
            Need(InkSoundBank.TryReadCinematic(file,out var bank)&&bank.Count==290,"Actual V3 bank unavailable");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            Journey Profile(int form,int realm=0)
            {
                string path=ProjectSettings.GlobalizePath($"user://travel-audio-{form}-{realm}.json");
                File.WriteAllText(path,$$"""
                {"Route":{{form}},"Awakened":true,"Level":43,"Training":3,"OriginStep":3,
                 "Realm":{{realm}},"Cleared":3,"Examined":[true,true,true],"MovementXp":450,
                 "Movement":{"Velocity":3,"Control":2,"Footwork":1,"Style":0} }
                """);
                var profile=Journey.Load(path);profile.StartTestRun();return profile;
            }
            j=Profile(1);wardrobe=Wardrobe.Starter(1);Build();SetupNetwork();await Frames(4);
            var pool=audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
            Need(pool.Length==8,"Existing prewarmed pool changed");
            void Clear(){foreach(var p in pool){p.Stop();p.Stream=null;}}
            void Silent()=>Need(pool.All(p=>p.Stream==null),"Blocked/continuous movement emitted another cue");
            (Voice voice,float pitch,float volume) Expected(int origin,float speed)
            {
                if(baseline||origin==1)return (Voice.FlashStep,speed,-12);
                return origin switch
                {
                    2=>(Voice.StepReishi,speed,-14f),
                    3=>(Voice.StepSonido,speed*.94f,-13.5f),
                    5=>(Voice.StepSonido,speed*1.02f,-13.5f),
                    4=>(Voice.StepBringer,speed*.96f,-10.75f),
                    _=>(Voice.StepDodge,speed,-12f)
                };
            }
            var streamIds=new Dictionary<Voice,ulong>();
            void Verify(int origin,float speed)
            {
                var key=Expected(origin,speed);var active=pool.Where(p=>p.Stream!=null).ToArray();
                Need(active.Length==1,"Exactly one actual traversal audio owner");
                var stream=active[0].Stream as AudioStreamWav;
                Need(stream!=null&&stream.MixRate==44100&&!stream.Stereo&&
                    stream.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                    stream.Data.AsSpan().SequenceEqual(bank[new(key.voice,false,false,false,0)]),
                    "Actual traversal PCM differs from origin: "+origin);
                Need(Mathf.IsEqualApprox(active[0].PitchScale,key.pitch)&&Mathf.IsEqualApprox(active[0].VolumeDb,key.volume),
                    "Actual traversal gain/pitch differs from calibrated v3 route");
                ulong id=stream!.GetInstanceId();
                if(streamIds.TryGetValue(key.voice,out ulong old))Need(id==old,"Prewarmed movement resource rebuilt");
                else streamIds[key.voice]=id;
            }
            foreach(var f in foes){f.Hp=0;f.A.Root.Hide();}
            for(int form=1;form<=5;form++)
            {
                j=Profile(form);wardrobe=Wardrobe.Starter(form);Refit();Close();ResetFlow();
                time+=15;energy=100;life=MaxLife;guard=false;recovery=dodge=ward=dash=0;
                body.Position=new(0,40,-15);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();yaw=0;pitch=.14f;
                player.Dashing=false;
                await Frames(2);
                Need(Form==form&&j.Mobility.TravelSpeed>=55&& !MovementCombat,"Actual flight boost-ready profile");
                ToggleFlight();Need(Flying,"Actual flight toggle failed");
                Clear();
                int accepted=0,above=0;float maxPace=0;
                // Pump actual physics displacement (no fabricated travel
                // delta or cue call), using the same TraversalState/Fly
                // path as the held Shift sprint in the expedition.
                for(int tick=0;tick<100&&above<8;tick++)
                {
                    await Frames(1);time+=dt;
                    Vector3 before=body.Position;
                    traversal.Tick(dt,j.Mobility,Form,false,body.IsOnFloor(),false,true,false,TravelSpeed);
                    Need(Flying&&Traveling,"Boost state left open-air travel");
                    body.Velocity=Fly(Vector3.Zero,Vector3.Forward,dt,j.Mobility,false,false,false);
                    body.MoveAndSlide();
                    var delta=body.Position-before;
                    float previous=lastPace,pace=delta.Length()/dt;
                    maxPace=Mathf.Max(maxPace,pace);
                    Clear();TravelEffects(dt,delta);
                    if(previous<35&&pace>=35)
                    {
                        Verify(form,.82f);accepted++;
                    }
                    else Silent();
                    if(pace>=35)above++;
                }
                Need(accepted==1&&above==8&&maxPace>=35,"One real boost crossing with continuous no-replay");
                // A non-traveling state cannot emit the speed-crossing cue,
                // even while physics still coasts forward.
                traversal.Tick(dt,j.Mobility,Form,false,false,false,false,false,TravelSpeed);
                Need(!Traveling,"Travel stop not accepted");
                var stopBefore=body.Position;body.MoveAndSlide();
                Clear();TravelEffects(dt,body.Position-stopBefore);Silent();
                GD.Print($"TRAVEL AUDIO origin={form} actual boost max={maxPace:F2} crossing=1 continuous=7 stop=0");
                EndFlight();
            }

            // Actual guardian factory sets its true constructor race. Keep
            // player form different; the pursuer's race is not the player.
            for(int realm=0;realm<=2;realm++)
            {
                j=Profile(5,realm);
                var actor=CreateGuardian();
                var home=new Vector3(0,0,-15);actor.Pos=home+Vector3.Up*30;
                var foe=new Foe(actor,home,1000,true);
                body.Position=actor.Pos+Vector3.Up*8+Vector3.Back*10;body.ResetPhysicsInterpolation();
                time+=15;
                int origin=realm switch {0=>2,1=>1,_=>3};
                Clear();
                // Windup guards are part of the real pursuit entry.
                foe.Windup=.25f;
                Need(!PursueInAir(foe,body.Position,true,dt,3),"Windup bypassed existing pursuit block");
                Silent();foe.Windup=0;
                var before=actor.Pos;
                Need(PursueInAir(foe,body.Position,true,dt,3)&&actor.Pos.DistanceTo(before)>.01f,
                    "Actual committed guardian pursuit absent");
                Need(Mathf.IsEqualApprox(foe.NextBurst,time+.82f)&&Mathf.IsEqualApprox(foe.BurstUntil,time+.24f),
                    "Existing pursuit cooldown or burst changed");
                Verify(origin,.88f);
                float next=foe.NextBurst;
                Clear();time+=dt;
                Need(PursueInAir(foe,body.Position,true,dt,3),"Continuous pursuit stopped too early");
                Silent();Need(Mathf.IsEqualApprox(next,foe.NextBurst),"Continuous chase re-armed audio");
                GD.Print($"TRAVEL AUDIO guardian={realm} origin={origin} burst=1 windup=0 cooldown=0");
                actor.Root.QueueFree();await Frames(4);
            }
            Need(streamIds.Count==(baseline?1:4),"Unexpected movement family coverage");
            GD.Print($"TRAVEL AUDIO {(baseline?"BASELINE":"NATIVE")} COMPLETE 5 player boosts + 3 guardian pursuits, actual V3 PCM and unchanged accepted clocks.");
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
