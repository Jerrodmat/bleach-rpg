using Godot;
using System.IO;
using System.Security.Cryptography;
using BleachRpg.GodotGame.Audio;
namespace Adventure;

public partial class QuincyActivationCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/quincy-activation-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Quincy activation profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(() => { _=CheckQuincyActivation(); }).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckQuincyActivation()
    {
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        bool audioBaseline=OS.GetCmdlineUserArgs().Contains("audio-baseline");
        int exitCode=0;
        const string fate0="2dc28e98f1d7a1aeab14f90bdaea431d88ec34f46be2277003218ec67fbc8ea8";
        const string fate1="3bd09013404c8c80cd1a366bb96f07e1f931a410bfaa9764fd06a48059f5921f";
        const string arrow0="c0a5bf9ceca2db553492872dd7645909d35ddcf146d92a5b4c8e46002666971c";
        const string arrow1="6f847b5e87b854f11ef860ef671db8959e8a33f4fac110b3cb296b07cc328055";
        const string choir1="ab129e934e6a450f7d85f3f2c52e3c38ebb74b8c447c8d36b08f567211ad964a";
        const string royal1="0188d2bc1b37510d9dfe1ba4f44205be3078a4bcf5eb65060b7f21039947cc5e";
        static string Sha(byte[] raw)=>Convert.ToHexString(SHA256.HashData(raw)).ToLowerInvariant();
        AudioStreamPlayer[] SoundPool()=>audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
        void ClearAudio(){foreach(var p in SoundPool()){p.Stop();p.Stream=null;}}
        void SilentAudio()=>Need(SoundPool().All(p=>p.Stream==null),"Rejected Quincy V emitted audio");
        void CheckAudio(string hash,float gain,string label,bool protectedPeak=false)
        {
            var pool=SoundPool();var voices=pool.Where(p=>p.Stream!=null).ToArray();
            Need(pool.Length==8&&voices.Length==1,"Exactly one actual cue "+label);
            var clip=voices[0].Stream as AudioStreamWav;
            Need(clip!=null&&clip.MixRate==44100&&!clip.Stereo&&clip.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                Sha(clip.Data)==hash&&Mathf.IsEqualApprox(voices[0].PitchScale,1)&&Mathf.IsEqualApprox(voices[0].VolumeDb,gain),
                "Actual PCM/gain "+label);
            if(protectedPeak)
            {
                var owner=voices[0];
                for(int i=0;i<12;i++)audio.Play(AnimeSfxKind.SwordSlash,1f,-11f);
                Need(owner.Stream==clip&&owner.Playing&&SoundPool().Length==8,
                    "Protected Quincy peak lost under ordinary burst");
            }
        }
        (string hash,float gain) Expected(string key,int i)
        {
            if(audioBaseline)return (i==0?fate0:fate1,-7);
            if(key=="Forked Future")return (i==0?fate0:i==1?fate1:royal1,-7);
            return i switch {0=>(arrow0,-8.5f),1=>(arrow1,-8f),_=>(choir1,-6.5f)};
        }
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            Need(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Exact V3 bank pin");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            var hashes=new HashSet<string>();
            var heardPcm=new HashSet<string>();
            int count=0;
            foreach(string key in new[]{"Polar Shift","Forked Future"})
            {
                string file=ProjectSettings.GlobalizePath("user://quincy-activation-"+count+".json");
                File.WriteAllText(file,
                    """
                    {"Route":2,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,
                    "Realm":1,"Cleared":3,"SurveyRank":2}
                    """);
                j=Journey.Load(file);Need(j.Route==2&&j.ReleaseUnlocked&&j.FinalFormUnlocked&&j.VollstandigUnlocked,
                    "actual earned synthetic Quincy profile");
                j.StartTestRun();wardrobe=Wardrobe.Starter(2);
                int index=Array.FindIndex(j.Schools,s=>s.Name==key);
                Need(index>=0&&j.Study(index)&&j.ActiveSchool?.Name==key,"actual equipped school");
                Build();
                if(count==0)SetupNetwork();
                await Frames(4);
                body.Position=new(0,0,-10);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=0;player.Root.Rotation=Vector3.Zero;
                var originalHp=foes.ToDictionary(f=>f,f=>f.Hp);
                var expected=new[]{Manifestation.Bow,Manifestation.FinalForm,Manifestation.Vollstandig};
                string family=key=="Polar Shift"?"Antithesis":"Almighty";
                MeshInstance3D? prior=null;
                release.Land(true,false,false,false);
                for(int i=0;i<3;i++)
                {
                    energy=37;
                    ClearAudio();ActivateRelease();
                    var hear=Expected(key,i);CheckAudio(hear.hash,hear.gain,key+"/"+expected[i],i==2);
                    heardPcm.Add(hear.hash);
                    GD.Print("QUINCY AUDIO "+key+"/"+expected[i]+" SHA="+hear.hash);
                    Need(Released&&release.Remaining==ReleaseState.Duration&&energy==100&&
                        player.RegaliaFx is {Ending:false} fx&&fx.Stage==expected[i]&&fx.Visual.Equipped?.Name==key,
                        "actual V transition and original SP/clock "+key+"/"+expected[i]);
                    Need(originalHp.All(kv=>kv.Key.Hp==kv.Value),"activation cannot damage or create new target effects");
                    var active=worldActors.GetChildren().OfType<MeshInstance3D>().Where(m=>
                        m.Name.ToString().StartsWith("QuincyActivation_",StringComparison.Ordinal)&&
                        m.Visible&&!m.IsQueuedForDeletion()).ToArray();
                    if(baseline)Need(active.Length==0,"baseline skipped Quincy signature activation");
                    else
                    {
                        Need(active.Length==1,"one visible actual stage cue");
                        var effect=active[0];
                        Need(effect.Name.ToString()=="QuincyActivation_"+family+"_"+expected[i]&&
                            effect.GlobalPosition.IsEqualApprox(body.Position+Vector3.Up*1.1f)&&
                            effect.Mesh!=null&&effect.MaterialOverride is ShaderMaterial,
                            "exact activation source, family and stage");
                        if(prior!=null&&GodotObject.IsInstanceValid(prior))
                            Need(!prior.Visible&&prior.IsQueuedForDeletion(),"rapid legitimate V replaced old reveal");
                        var pts=effect.Mesh!.GetFaces();
                        Need(pts.Length is >=120 and <=1400&&pts.All(p=>float.IsFinite(p.X+p.Y+p.Z)&&
                            Mathf.Abs(p.X)<=2.7f&&Mathf.Abs(p.Z)<=2.7f&&p.Y>=-1.13f&&p.Y<=.80f),
                            "bounded geometry, no giant face-covering aura");
                        string signature=string.Join(";",pts.Select(p=>$"{Mathf.RoundToInt(p.X*1000)},{Mathf.RoundToInt(p.Y*1000)},{Mathf.RoundToInt(p.Z*1000)}"));
                        Need(hashes.Add(signature),"all six true stages have distinct geometry");
                        Need(((ShaderMaterial)effect.MaterialOverride!).GetShaderParameter("phase").AsSingle()<.001f,
                            "actual cue begins on this V");
                        prior=effect;
                        GD.Print($"QUINCY ACTIVATION PASS {key}/{expected[i]} vertices={pts.Length} stage={player.RegaliaFx!.Stage}");
                    }
                    if(baseline)GD.Print($"QUINCY ACTIVATION BASELINE {key}/{expected[i]} missing=true");
                    // The same actual faction dispatch route for school
                    // attacks still owns the original Fate material, not
                    // the new activation-only sounds.
                    ClearAudio();Need(PlayFactionCue(key,false,false),"Ordinary Quincy school cue");
                    CheckAudio(i==0?"2581a2e2685255ae00695b657184b89ea4960c77d057e9941ab7c71cb0ffbf17":
                        "65e1259d21ab7c4f2ed7023bbc5209f1e3748131f2e7230785018ee25e50be71",-7,key+" opener");
                    ClearAudio();Need(PlayFactionCue(key,false,true),"Finale Quincy school cue");
                    CheckAudio(i==0?"70606d27c0dc8a20575eeea7c414c2a1fe9205b3d9a0fd90aa698e426825097c":
                        "6720e2156733675440b57ffe4771b62cd36dd11e80b60312344261ad1dae152f",-5.5f,key+" finale");
                    count++;
                    // Rapid legal stage advance: one frame for the original
                    // weapon/rig queue, not long enough to finish the cue.
                    await Frames(1);
                }
                // A fourth V is rejected by the existing release-state gate,
                // and neither triggers a new cue nor resets SP.
                energy=41;
                ClearAudio();ActivateRelease();SilentAudio();
                Need(release.Vollstandig&&release.Remaining==ReleaseState.Duration&&energy==41,
                    "no fabricated fourth transformation or free refill");
                if(!baseline)Need(GodotObject.IsInstanceValid(prior)&&!prior!.IsQueuedForDeletion(),"rejected V did not replace active cue");
                await Frames(66);
                if(!baseline)Need(!GodotObject.IsInstanceValid(prior)&&
                    !worldActors.GetChildren().Any(m=>m.Name.ToString().StartsWith("QuincyActivation_")),
                    "real cue tween cleanup");
            }
            Need(count==6&&(baseline||hashes.Count==6),"all six actual release stages covered");
            Need(heardPcm.Count==(audioBaseline?2:6),"All six actual featured activations distinct");
            // A nonfeatured Quincy school retains the original normal/peak
            // behavior on actual accepted V, including the existing shared
            // Final/Vollstandig material outside this narrow redesign.
            release=new();EndRegalia();ResetFlow();
            int ordinary=Array.FindIndex(j.Schools,s=>s.Name=="Silver Kite");
            Need(ordinary>=0&&j.Study(ordinary),"Actual nonfeatured school");
            RefreshSkills();release.Land(true,false,false,false);
            for(int i=0;i<3;i++)
            {
                ClearAudio();energy=37;ActivateRelease();
                CheckAudio(i==0?arrow0:arrow1,-7,"Silver Kite unchanged "+i);
                Need(Released&&release.Remaining==ReleaseState.Duration&&energy==100,"Unchanged ordinary V");
            }
            GD.Print(baseline?"QUINCY ACTIVATION BASELINE COMPLETE 6":"QUINCY ACTIVATION COMPLETE 6");
        }
        catch(Exception e){GD.PushError(e.ToString());exitCode=1;}
        finally
        {
            if(GodotObject.IsInstanceValid(audio)&&audio.IsInsideTree())
            {
                ClearAudio();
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
