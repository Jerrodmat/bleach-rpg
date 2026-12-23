using Godot;
using System.IO;
using System.Security.Cryptography;
namespace Adventure;

// Actual native Ember Compass casts with live ordinary targets and isolated save.
public partial class ZankaEastGameplayCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/zanka-east-test"));
        if(DisplayServer.GetName()!="headless" ||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PushError("Use isolated headless Zanka East test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(() => { _ = CheckZankaEastGameplay(); }).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}
public partial class Expedition
{
    protected async Task CheckZankaEastGameplay()
    {
        const int targetHp=100000;
        int exitCode=0;
        bool audioBaseline=OS.GetCmdlineUserArgs().Contains("audio-baseline");
        static string Sha(byte[] raw)=>Convert.ToHexString(SHA256.HashData(raw)).ToLowerInvariant();
        const string shikaiRelease="f45cc7f7bff58a168e694481d05c4a13df8e407afb64e94489eed7d119e4a3b4";
        string peakReveal=audioBaseline?"1607f2e56d0b43e54596e8789b0d731a2b7fbbe9b410e286b97e9539871cbf7b":
            "39c62f29e5e19034cfa932d22831bd7b0689a9885186c303504a1627ae27c132";
        const string shikaiOpen="0a7c13df7b2991b4dc78f21f10ab41775a758f795bc1534430fcb103899a0624";
        const string peakOpen="72db63a3bd76dfc644969d984cb49ed58b61c79c3f37f45e182a74dc0fdbc6ef";
        const string shikaiEnd="b2e23fdaaaf93563dcece8a2899d3eaec7c23e6ba537b538472747067a83dc47";
        const string peakEnd="837806e052660007642e7074746bf697194fddd887d43a46f54845e0c7a78166";
        static void Check(bool good,string text)
        {
            if(!good)throw new InvalidOperationException(text);
        }
        async Task Frames(int count=2)
        {
            for(int i=0;i<count;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        async Task Wait(float seconds)=>await ToSignal(GetTree().CreateTimer(seconds),SceneTreeTimer.SignalName.Timeout);

        // Real quest methods unlock the Gate 3 school without arbitrary save flags.
        static BellflowerTrial WinBell(int rank)
        {
            var q=new BellflowerTrial(rank);
            for(int i=0;i<q.Goal;i++){q.Tick(q.Impact);Check(q.Answer(),"Bell answer");}
            Check(q.Won,"Bell complete");
            return q;
        }
        static ReleaseState ChargedShikai()
        {
            var r=new ReleaseState();
            r.Land(true,false,false,false);
            Check(r.Start(),"Shikai starts");
            return r;
        }
        static Journey PrepareGraduate()
        {
            var state=Journey.Begin(1);
            Check(state.AcceptOpening(),"accept");
            Check(state.FinishOpeningFight().Length>0,"opening fight");
            Check(state.ReadStory(0).Length>0,"story");
            Check(state.FinishOpeningFight().Length>0,"ambush");
            state.OriginHit(0,1,false,false,1);
            state.OriginHit(1,1,false,false,2);
            state.OriginHit(0,3,false,false,1);
            Check(state.TrialMovesComplete,"origin trials");
            Check(state.AcceptBellflower(WinBell(1)),"first Bellflower");
            Check(state.DemonstrateShikai(ChargedShikai()),"show Shikai");
            Check(state.CrossOpening().Length>0,"graduate");
            Check(state.ReadStory(1).Length>0,"chapter two");
            Check(state.BeginBankaiQuest(),"Bankai quest");
            Check(state.AcceptBellflower(WinBell(2)),"bond 2");
            var r=ChargedShikai();
            Check(state.RecordShikaiHit(1,false,false,r),"proof 1");
            Check(state.RecordShikaiHit(2,false,false,r),"proof 2");
            Check(state.RecordShikaiHit(0,true,false,r),"proof 3");
            for(int realm=0;realm<3;realm++)
            {
                state.Travel(realm);state.Investigate();
                for(int i=0;i<state.Goal;i++)state.Defeat();
                Check(state.BossReady,"guardian ready");
                state.Defeat(true);
                Check(state.Cleared==realm+1,"guardian proof");
            }
            Check(state.CompleteBankai(WinBell(3)) && state.BankaiUnlocked,"real Bankai progress");
            state.Travel(0);
            return state;
        }

        AudioStreamPlayer[] Pool()=>audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
        void ClearAudio(){foreach(var p in Pool()){p.Stop();p.Stream=null;}}
        void Silent(string label)=>Check(Pool().All(p=>p.Stream==null),"Unexpected duplicate cue "+label);
        var streams=new System.Collections.Generic.Dictionary<string,ulong>();
        AudioStreamPlayer VerifyCue(string sha,float gain,string label)
        {
            var pool=Pool();Check(pool.Length==8,"Original eight-voice cap");
            var voices=pool.Where(p=>p.Stream!=null).ToArray();
            Check(voices.Length==1,"Exactly one accepted cue "+label+" / "+voices.Length);
            var player=voices[0];var clip=player.Stream as AudioStreamWav;
            Check(clip!=null && clip.MixRate==44100 && !clip.Stereo &&
                clip.Format==AudioStreamWav.FormatEnum.Format16Bits && Sha(clip.Data)==sha &&
                Mathf.IsEqualApprox(player.PitchScale,1f)&&Mathf.IsEqualApprox(player.VolumeDb,gain),
                "Actual exact PCM and original mix "+label);
            ulong instance=clip!.GetInstanceId();
            if(streams.TryGetValue(sha,out ulong prior))Check(instance==prior,"Prewarmed stream replaced "+label);
            else streams[sha]=instance;
            return player;
        }

        try
        {
            Check(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Pinned V3 bank");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            j=PrepareGraduate();wardrobe=Wardrobe.Starter(1);
            characterPath=characters.Create(j,wardrobe);
            Check(characterPath!=null&&j.Cleared==3,"isolated actual Gate 3 progression");
            var safePath=Path.GetFullPath(characterPath!);
            string profile=Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            Check(safePath.StartsWith(profile,StringComparison.OrdinalIgnoreCase),"isolated save path");
            byte[] baseline=File.ReadAllBytes(safePath);
            j.StartTestRun();
            int index=Array.FindIndex(j.Schools,s=>s.Name=="Ember Compass");
            Check(index>=0&&j.Study(index)&&j.ActiveSchool?.Name=="Ember Compass"&&j.LearnedSkill(12),
                "Actual Ember Compass Study");
            Build();SetupNetwork();await Frames(4);
            var school=j.ActiveSchool!;
            Check(school.Finale.Range==16&&school.Finale.Cost==27&&school.Finale.Percent==380&&
                school.Finale.Cooldown==7&&school.Play.AreaFor(12)==Area.Line&&
                school.Starter.Range==5&&school.Play.AreaFor(11)==Area.Sweep,"original cost, power, ranges unchanged");

            // Preserve the original three geometry cases and add the
            // independent Shikai opener audio/damage control.
            for(int test=0;test<4;test++)
            {
                bool bankai=test is 1 or 2;
                int id=test is 1 or 3?11:12;
                bool east=bankai&&id==12;
                var art=j.TechniqueFor(id);
                var area=school.Play.AreaFor(id);
                release=new();EndRegalia();ResetFlow();ResetReiatsu();
                guard=false;ward=dodge=dash=recovery=0;time=10+20*test;life=MaxLife;energy=100;saveAt=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes)
                {
                    f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Respawn=0;f.Hp=0;f.A.Root.Hide();
                }
                body.Position=new(0,0,-10);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                var origin=body.Position;
                float gap=id==11?3.1f:7.0f,far=id==11?4.3f:13.0f;
                Vector3 Outside(Vector3 a)=>id==11?origin+a*6.2f:origin+a*gap+a.Cross(Vector3.Up)*2.5f;
                var axes=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right};
                Vector3 axis=axes.FirstOrDefault(a=>ClearTownPath(origin,origin+a*gap)&&
                    ClearTownPath(origin,origin+a*far)&&ClearTownPath(origin,Outside(a)));
                Check(axis!=Vector3.Zero,"actual open terrain for both linear contacts");
                var primary=foes[2];var other=foes[3];var outside=foes[4];
                foreach(var foe in new[]{primary,other,outside})
                {
                    foe.Hp=foe.Max=targetHp;foe.A.Root.Show();foe.CastUntil=0;
                    Check(!foe.Heavyweight&&!foe.ContractElite&&!foe.FieldGuard&&!Friendly(foe)&&
                        !Shielded(foe)&&foe.InvasionRole==RiftPhase.Quiet,"ordinary unlocked enemy fixture");
                }
                primary.A.Pos=origin+axis*gap;
                other.A.Pos=origin+axis*far;
                outside.A.Pos=Outside(axis);
                focus=primary;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                ClearAudio();release.Land(true,false,false,false);ActivateRelease();
                VerifyCue(shikaiRelease,-7,"actual Shikai activation unchanged");
                Check(Released&&!release.Bankai&&release.Remaining==ReleaseState.Duration,
                    "Actual first V and release clock");
                if(bankai)
                {
                    ClearAudio();ActivateRelease();
                    var voice=VerifyCue(peakReveal,-7,"actual second V");
                    var clip=(AudioStreamWav)voice.Stream!;
                    Check(clip.Data.Length==71442&&voice.Playing&&release.Bankai&&
                        release.Remaining==ReleaseState.Duration&&energy==100,"Actual protected .81s Bankai V and clock");
                    ulong acceptedId=clip.GetInstanceId();
                    // Same-frame native playback stress: real accepted V
                    // survives 12 ordinary transient dispatches in cap8.
                    for(int step=0;step<6;step++)
                    {
                        audio.PlayBasicWindup(1,step%3+1);audio.PlayBasicContact(1,step%3+1);
                        Check(voice.Playing&&voice.Stream!.GetInstanceId()==acceptedId&&
                            Mathf.IsEqualApprox(voice.VolumeDb,-7f)&&Mathf.IsEqualApprox(voice.PitchScale,1f),
                            "Ordinary burst stole or modified actual protected release");
                    }
                    Check(Pool().Count(p=>p.Stream?.GetInstanceId()==acceptedId)==1,
                        "Actual accepted V duplicated under burst");
                    // Clearing here only isolates the actual rejected V
                    // assertion; production does not stop its accepted cue.
                    ClearAudio();float remaining=release.Remaining,sp=energy;
                    ActivateRelease();Silent("blocked third V");
                    Check(release.Remaining==remaining&&energy==sp&&release.Bankai,"Rejected V changed stage or resources");
                }
                Check(Released&&release.Bankai==bankai,"actual stage selection");
                await Wait(1.0f);await Frames();
                // No school pair. The exact original damage calculation and
                // one accepted splash remain unchanged, as does the cast cost.
                float before=60;energy=before;recovery=0;
                int power=j.Stats.Damage(art.Damage(j.Power),j.AttackStat(school.Stat,Released,release.Segunda));
                if(bankai)power+=release.BankaiBonus(power);
                int primaryExpected=j.FactionStrike((int)art.Shape,power,false);
                int secondaryExpected=j.FactionStrike((int)art.Shape,SchoolPlay.Splash(area,art,power,1),false);
                var primaryPos=primary.A.Pos;var secondPos=other.A.Pos;var missPos=outside.A.Pos;
                var old=worldActors.GetChildren().OfType<MeshInstance3D>().Select(n=>n.GetInstanceId()).ToHashSet();
                ClearAudio();CastTechnique(id);
                VerifyCue(bankai?(id==12?peakEnd:peakOpen):(id==12?shikaiEnd:shikaiOpen),
                    id==12?-5:-7,$"unchanged actual attack {bankai}/{id}");
                Check(targetHp-primary.Hp==primaryExpected&&targetHp-other.Hp==secondaryExpected&&outside.Hp==targetHp,
                    $"Actual original damage/footprint expected={primaryExpected}/{secondaryExpected}, got={targetHp-primary.Hp}/{targetHp-other.Hp}/{targetHp-outside.Hp}");
                Check(Mathf.Abs(energy-(before-art.Cost))<.002f&&
                    Mathf.Abs(extraCooldowns[id]-art.Cooldown)<.002f&&Mathf.Abs(recovery-.28f)<.002f,
                    "original SP, cooldown or recovery changed");
                var effects=worldActors.GetChildren().OfType<MeshInstance3D>().Where(m=>!old.Contains(m.GetInstanceId())&&
                    m.Name.ToString().StartsWith("ZanZankaEastFx",StringComparison.Ordinal)).ToArray();
                Check(effects.Length==(east?1:0),"only actual Bankai 12 owns single East effect");
                if(east)
                {
                    var fx=effects[0];var mat=(ShaderMaterial)fx.MaterialOverride!;
                    Check(fx.GlobalPosition.DistanceTo(origin+Vector3.Up*.09f)<.002f&&
                        fx.Mesh!.GetSurfaceCount()==1&&mat.GetShaderParameter("phase").AsSingle()<.001f&&
                        !mat.GetShaderParameter("moving").AsBool(),"line origin or stationary contact cue incorrect");
                    using var arrays=fx.Mesh.SurfaceGetArrays(0);
                    var v=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    var uv=arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                    var colors=arrays[(int)Mesh.ArrayType.Color].AsColorArray();
                    Check(v.Length==uv.Length&&v.Length==colors.Length&&v.Length>450&&v.Length<700&&
                        v.All(p=>float.IsFinite(p.X+p.Y+p.Z)),"bounded native one-mesh geometry");
                    Vector3[] Group(float end)=>v.Where((p,i)=>Mathf.Abs(uv[i].Y-end)<.0003f).ToArray();
                    var slit=Group(.78f);var edge=Group(.51f);var impacts=Group(.47f);
                    float Side(Vector3 p)=>Mathf.Abs(p.Dot(axis.Cross(Vector3.Up)));
                    Check(slit.Length==32*6&&edge.Length==32*6&&slit.All(p=>Side(p)<.12f)&&
                        edge.All(p=>Side(p)<.025f)&&Mathf.Abs(edge.Max(p=>p.Dot(axis))-far)<.004f&&
                        edge.Min(p=>p.Dot(axis))>=-.002f,"thin actual axis must reach second accepted foe, not full empty range");
                    Vector3 p1=primaryPos+Vector3.Up*1.36f-fx.GlobalPosition;
                    Vector3 p2=secondPos+Vector3.Up*1.36f-fx.GlobalPosition;
                    Vector3 miss=missPos+Vector3.Up*1.36f-fx.GlobalPosition;
                    Check(impacts.Length==2*8*3&&
                        impacts.Count(p=>p.DistanceTo(p1)<.47f)==8*3&&
                        impacts.Count(p=>p.DistanceTo(p2)<.47f)==8*3&&
                        impacts.All(p=>p.DistanceTo(miss)>1.8f),
                        "local pale cut belongs to every actual hit and no off-lane victim");
                    GD.Print($"ZANKA EAST line={edge.Max(p=>p.Dot(axis)):F2} / range={art.Range}; contact vertices={impacts.Length}; total={v.Length}");
                    await Wait(.20f);
                    Check(GodotObject.IsInstanceValid(fx)&&mat.GetShaderParameter("phase").AsSingle()>.08f,
                        "actual effect clock not advancing");
                    await Wait(.72f);await Frames();
                    Check(!GodotObject.IsInstanceValid(fx),"East transient leaked");
                }
                else await Wait(1.0f);
                GD.Print($"ZANKA ACTUAL CAST bankai={bankai}, id={id}, primary={targetHp-primary.Hp}, secondary={targetHp-other.Hp}, miss={targetHp-outside.Hp}, SP={energy:F2}");
            }
            Check(File.ReadAllBytes(safePath).SequenceEqual(baseline),"isolated original save changed");
            Check(streams.Count==6,"Six exact unique reused activation and attack PCM resources");
            GD.Print($"ZANKA AUDIO {(audioBaseline?"BASELINE":"NATIVE")} real Shikai/Bankai activation, protected burst, blocked V and four unchanged attacks.");
            GD.Print("ZANKA EAST GAMEPLAY COMPLETE: real Gate 3 Study, Shikai/Bankai controls, actual line hit contacts, no false contact, original stats and native effect cleanup");
        }
        catch(Exception e){GD.PushError(e.ToString());exitCode=1;}
        finally
        {
            if(GodotObject.IsInstanceValid(audio)&&audio.IsInsideTree())
            {
                ClearAudio();ulong began=Time.GetTicksMsec();int frames=0;
                do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
                while(frames<4||Time.GetTicksMsec()-began<250);
                audio.QueueFree();for(int i=0;i<6;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(GodotObject.IsInstanceValid(audio)){GD.PushError("Owned audio pool not freed");exitCode=1;}
            }
            GetTree().Quit(exitCode);
        }
    }
}
