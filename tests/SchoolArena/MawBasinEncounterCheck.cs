using Godot;
using System.IO;
using System.Security.Cryptography;
using BleachRpg.GodotGame.Audio;
using Voice=BleachRpg.GodotGame.Audio.InkSoundSynth.Voice;

namespace Adventure;

public partial class MawBasinEncounterCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/maw-basin-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Maw Basin test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckMawBasin();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckMawBasin()
    {
        const float dt=1f/60;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        bool audioBaseline=OS.GetCmdlineUserArgs().Contains("audio-baseline");
        int exitCode=0;
        const string roar="2047fdc50242f7faa025a2e8270788f8f9a63cf56fa56ae3d96fb6f40afba6a8";
        const string rasp="1249cc24397e081959f12ab036bf2a4cf277ef2e25ca0bf98a329deffc5290d6";
        static string Sha(byte[] pcm)=>Convert.ToHexString(SHA256.HashData(pcm)).ToLowerInvariant();
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            byte[] bankBytes=Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat");
            Need(Sha(bankBytes)=="16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Exact V3 bank");
            using var input=new MemoryStream(bankBytes,false);
            Need(InkSoundBank.TryReadCinematic(input,out var bank)&&bank.Count==290,"Actual V3 bank");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            var pool=audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
            Need(pool.Length==8,"Existing audio pool");
            AudioStreamPlayer[] Cues()=>pool.Where(p=>p.Stream!=null).ToArray();
            void ClearAudio(){foreach(var p in pool){p.Stop();p.Stream=null;}}
            void Silent()=>Need(Cues().Length==0,"Extra uncommitted/continuous Maw cue");
            bool Match(AudioStreamPlayer p,Voice v,float pitch,float gain)=>
                p.Stream is AudioStreamWav wav&&wav.MixRate==44100&&!wav.Stereo&&
                wav.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                wav.Data.AsSpan().SequenceEqual(bank[new(v,false,false,false,0)])&&
                Mathf.IsEqualApprox(p.PitchScale,pitch)&&Mathf.IsEqualApprox(p.VolumeDb,gain);
            ulong[] roarIds=new ulong[2];
            void VerifyWarning(bool teeth)
            {
                var active=Cues();Need(active.Length==1,"Exactly one real survivor warning");
                var owner=active[0];var clip=owner.Stream as AudioStreamWav;
                if(audioBaseline)Need(Match(owner,Voice.Beam,.68f,-11),"Actual prior generic tell");
                else
                {
                    Need(clip!=null&&clip.MixRate==22050&&!clip.Stereo&&
                        clip.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                        Sha(clip.Data)==(teeth?roar:rasp)&&
                        Mathf.IsEqualApprox(owner.PitchScale,1)&&
                        Mathf.IsEqualApprox(owner.VolumeDb,teeth?-9f:-10.25f)&&
                        clip.Data.Length/44100f<MawBasinProgress.Tell-.15f,
                        "Actual original creature PCM / gain / tell duration");
                    for(int i=0;i<12;i++)audio.Play(AnimeSfxKind.SwordSlash,1f,-11f);
                    Need(owner.Stream==clip&&owner.Playing&&pool.Length==8,"Protected creature tell truncated under burst");
                }
                int index=teeth?0:1;ulong id=clip!.GetInstanceId();
                Need(roarIds[index]==0||roarIds[index]==id,"Prewarmed creature warning rebuilt");
                roarIds[index]=id;
                GD.Print("MAW AUDIO "+(teeth?"Teeth":"Cross")+" SHA="+Sha(clip.Data));
                ClearAudio();
            }
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string path=ProjectSettings.GlobalizePath("user://maw-basin.json");
            File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(new{
                Route=5,Awakened=true,Level=20,Training=3,OriginStep=3,Realm=2,Cleared=2
            }));
            j=Journey.Load(path);
            Need(j.Realm==2&&j.Route==5&&j.Awakened,"actual unlocked Hueco profile");
            j.StartTestRun();wardrobe=Wardrobe.Starter(5);
            async Task Enter()
            {
                Build();
                var site=Center(District.Danger);
                body.Position=site;body.ResetPhysicsInterpolation();
                world.Stream(site,Vector3.Zero);await Frames(4);
                foreach(var f in foes.Where(x=>x!=hunter&&x!=flanker)){
                    f.Hp=0;f.A.Root.Hide();
                }
                Need(InDanger(body.Position)&&hunter.Hp>0&&flanker.Hp>0&&Engaged(hunter)&&Engaged(flanker),
                    "actual basin two guards, both hostile");
                time+=20;life=MaxLife;energy=100;guard=false;dodge=dash=recovery=ward=0;evadeUntil=0;
                flow=new();release=new();focus=allyFocus=null;clashReady=0;counterTarget=null;
                Array.Clear(cooldown);
            }
            await Enter();SetupNetwork();
            Need(Mathf.IsEqualApprox(FieldAtPlayer().Drain,4),"original thirst before Orrery");
            Need(j.RecordDeed(2,0,true)!=""&&Mathf.IsEqualApprox(FieldAtPlayer().Drain,2),"actual original protection");
            var center=Center(District.Danger);
            // The existing field casters could bypass melee spacing by
            // switching the target lock. Now the actual paired event owns
            // only one committed attack at a time.
            hunter.A.Pos=center+Vector3.Left*7;
            flanker.A.Pos=center+Vector3.Right*7;
            Need(ClearTownPath(hunter.A.Pos,center)&&ClearTownPath(flanker.A.Pos,center),"open basin pair lanes");
            ClearAudio();focus=hunter;time+=dt;TickFoe(hunter,dt);
            Need(hunter.CastUntil>time,"original first field cast");
            focus=flanker;time+=dt;TickFoe(flanker,dt);
            bool overlap=flanker.CastUntil>time;
            Need(overlap==baseline,"pair reservation: baseline overlap, post one committed turn");
            if(!baseline)
            {
                Need(flanker.NextCast==0&&flanker.Warning==null,"waiting guard spends nothing");
                Silent(); // Both guards alive: no survivor creature tell.
            }
            GD.Print($"MAW PAIR {(baseline?"BASELINE":"PASS")} overlap={overlap}");
            ClearWarning(hunter);ClearWarning(flanker);await Frames(2);

            void Place(Vector3 pos)
            {
                body.Position=pos;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            }
            void Kill(Foe f)
            {
                // Synthetic power isolates an actual accepted lethal contact,
                // not a fabricated dead flag or calm timer.
                Place(center);yaw=Facing(Flat(f.A.Pos-center));focus=f;
                Need(ClearTownPath(center,f.A.Pos),"actual accepted guard path "+f.WorldId);
                ApplyDamage(1,f,9999,15);
                Need(f.Hp<=0,"actual guard defeated "+f.WorldId);
                focus=null;
            }
            async Task<(Foe guard,Vector3 danger,Vector3 safe)> Prepare(bool teeth)
            {
                await Enter();
                center=Center(District.Danger);
                var guard=teeth?hunter:flanker;
                var partner=teeth?flanker:hunter;
                Kill(partner);
                Need(!Calm&&partner.Respawn>0&&guard.Hp>0,"actual one-survivor phase");
                guard.Delay=0;guard.NextCast=0;
                guard.A.Pos=guard.Home;
                var danger=center+(teeth?Vector3.Right*6:new Vector3(4,0,4));
                var safe=center+(teeth?Vector3.Zero:Vector3.Right*6);
                Place(danger);time+=20;life=MaxLife;energy=100;dodge=dash=recovery=ward=0;evadeUntil=0;
                focus=null;counterTarget=null;flow=new();release=new();clashReady=0;guard.A.Root.Show();
                Need(Engaged(guard)&&ClearTownPath(guard.A.Pos,danger)&&ClearTownPath(center,danger)&&
                    ClearTownPath(center,safe)&&InDanger(danger)&&InDanger(safe),"actual danger and safe pocket geometry");
                ClearAudio();
                if(!baseline)
                {
                    // The real recovery gate prevents a survivor commit.
                    guard.Delay=.35f;time+=dt;TickFoe(guard,dt);
                    Need(guard.MawMove==MawPattern.None&&!guard.MawSpent&&guard.Windup<=0,
                        "Blocked survivor must not own arena phrase");
                    Silent();guard.Delay=0;guard.A.Pos=guard.Home;
                }
                time+=dt;TickFoe(guard,dt);
                if(baseline)
                {
                    Need(guard.Warning==null||guard.Warning.Name.ToString().StartsWith("MawBasin_")==false,
                        "baseline no survivor arena warning");
                }
                else
                {
                    string expected=teeth?"MawBasin_TeethWarning":"MawBasin_CrossWarning";
                    Need(guard.Warning!=null&&guard.Warning.Name==expected&&
                        Mathf.Abs(guard.Windup-1.45f)<.02f&&
                        ((PlaneMesh)guard.Warning.Mesh).Size.IsEqualApprox(Vector2.One*21)&&InsideAttack(guard),
                        "actual survivor shape commits exact mark");
                    VerifyWarning(teeth);
                    TickDistrictLife(dt);
                    var mask=worldActors.GetNodeOrNull<MeshInstance3D>("MawMask_PressureFractures");
                    Need(mask!=null&&((ShaderMaterial)mask.MaterialOverride).GetShaderParameter("state").AsSingle()==1,
                        "actual landmark pressure follows survivor phase");
                }
                return (guard,danger,safe);
            }
            float Resolve(Foe f)
            {
                float prior=life;int frames=0;
                bool teeth=f.MawMove==MawPattern.Teeth,inside=InsideAttack(f);
                ClearAudio();
                while(f.Windup>0&&frames++<120)
                {
                    time+=dt;TickFoe(f,dt);
                    if(f.Windup>0)Silent();
                }
                Need(f.Windup==0&&frames<120&&Mathf.Abs(frames*dt-MawBasinProgress.Tell)<=dt+.001f,
                    "one resolved attack at original tell clock");
                var impact=Cues();
                Need(impact.Length==(inside?2:1)&&
                    impact.Count(p=>Match(p,teeth?Voice.Beam:Voice.Slash,.69f,-7))==1,
                    "Exact original Maw impact owner");
                if(inside)Need(impact.Count(p=>Match(p,Voice.Impact,1f,-5))==1,"Exact original player contact impact");
                ClearAudio();return prior-life;
            }
            foreach(bool teeth in new[]{true,false})
            {
                var (guard,danger,safe)=await Prepare(teeth);
                if(baseline)
                {
                    GD.Print($"MAW SURVIVOR BASELINE id={guard.WorldId} no arena phrase");
                    continue;
                }
                float stood=Resolve(guard);
                Need(Mathf.IsEqualApprox(stood,EnemyProgress.Strike(guard.WorldId,2).Damage),"same original role damage");
                var art=worldActors.GetNodeOrNull<MeshInstance3D>(teeth?"MawBasin_RisingTeeth":"MawBasin_BoneCross");
                var floor=worldActors.GetNodeOrNull<MeshInstance3D>("MawBasin_ImpactFloor");
                Need(art!=null&&floor!=null&&((ArrayMesh)art.Mesh).GetSurfaceCount()==1&&
                    ((PlaneMesh)floor.Mesh).Size.IsEqualApprox(Vector2.One*21),"one bounded impact plus exact authored floor");
                var paint=(ShaderMaterial)floor!.MaterialOverride;
                Need(Mathf.IsEqualApprox(paint.GetShaderParameter("fade").AsSingle(),1f),"impact begins at full fade factor");
                for(int i=0;i<8;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                float fading=paint.GetShaderParameter("fade").AsSingle();
                Need(fading>0&&fading<1,"native typed fade advances before retirement");
                for(int i=0;i<32;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                Need(!GodotObject.IsInstanceValid(floor)&&!GodotObject.IsInstanceValid(art),
                    "floor and one-shot art retire after original lifetimes");
                GD.Print($"MAW IMPACT FADE PASS id={guard.WorldId} intermediate={fading:F2}");
                (guard,danger,safe)=await Prepare(teeth);
                Place(safe);
                Need(!InsideAttack(guard),"actual safe pocket outside committed danger");
                float missed=Resolve(guard);
                Need(missed==0&&guard.A.Tag.Text=="OPEN · STEP IN","actual safe pocket earns original recovery");
                Need(Mathf.IsEqualApprox(guard.Delay,EnemyProgress.Strike(guard.WorldId,2).Recovery),"original role recovery");
                int frames=0;
                while(guard.Delay>0&&frames++<180){time+=dt;TickFoe(guard,dt);}
                Need(guard.Delay==0&&guard.Windup==0,"original recovery completes");
                // At most one special phrase for this solitary guard. Normal
                // combat resumes; no repeated forced arena attack.
                Place(guard.A.Pos+Vector3.Right*.9f);
                for(int n=0;n<4&&guard.Windup<=0;n++){time+=dt;TickFoe(guard,dt);}
                Need(guard.Windup>0&&guard.Warning!=null&&
                    !guard.Warning.Name.ToString().StartsWith("MawBasin_"),"ordinary fight resumes after survivor phrase");
                Need(Cues().All(p=>p.Stream is not AudioStreamWav wav|| (Sha(wav.Data)!=roar&&Sha(wav.Data)!=rasp)),
                    "Ordinary continuation replayed survivor call");
                GD.Print($"MAW SURVIVOR PASS id={guard.WorldId} standing={stood:F1} safe={missed:F1}");
                ClearWarning(guard);
                await Frames(2);
            }

            // Final actual pair defeat still invokes the existing peaceful
            // rescue receipt, heal refuge and 75-second synchronized timer.
            var last=await Prepare(false);
            ClearWarning(last.guard);
            last.guard.A.Pos=last.guard.Home;
            Kill(last.guard);
            Need(Calm&&PeaceLeft==75,"actual original calm window");
            Place(center);TickDistrictLife(dt);
            Need(rescueLight.Visible&&Mathf.IsEqualApprox(FieldAtPlayer().Healing,8)&&
                NearFieldSite()==1,"real rescue light and refuge");
            if(!baseline)
            {
                var mask=worldActors.GetNodeOrNull<MeshInstance3D>("MawMask_PressureFractures");
                Need(mask!=null&&((ShaderMaterial)mask.MaterialOverride).GetShaderParameter("state").AsSingle()==2,
                    "environment pressure calms with rescue");
            }
            Need(j.RecordDeed(2,1,Calm)!=""&&j.NextDeed==2,"original rescue receipt");
            int coins=j.Coins;
            Need(j.RecordDeed(2,2,true)!=""&&j.Coins==coins+25&&j.NextDeed==3,"original 25 coin completion");
            Need(j.RecordDeed(2,2,true)==""&&j.Coins==coins+25,"no duplicate reward");
            GD.Print(baseline?"MAW BASIN BASELINE COMPLETE":"MAW BASIN ENCOUNTER COMPLETE");
        }
        catch(Exception e){GD.PushError(e.ToString());exitCode=1;}
        finally
        {
            if(GodotObject.IsInstanceValid(audio)&&audio.IsInsideTree())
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
