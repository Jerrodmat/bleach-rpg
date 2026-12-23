using Godot;
using System.IO;
using System.Security.Cryptography;
namespace Adventure;

// Actual native Kageyoshi fork casts, no test-only visual or damage hooks.
public partial class OrchidForkGameplayCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/orchid-fork-test"));
        if(DisplayServer.GetName()!="headless" ||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PushError("Use isolated headless Orchid fork test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(() => { _ = CheckOrchidForkGameplay(); }).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}
public partial class Expedition
{
    protected async Task CheckOrchidForkGameplay()
    {
        const int targetHp=100000;
        int exitCode=0;
        bool audioBaseline=OS.GetCmdlineUserArgs().Contains("audio-baseline");
        static string Sha(byte[] raw)=>Convert.ToHexString(SHA256.HashData(raw)).ToLowerInvariant();
        const string shikaiRelease="fa88dcdb93261092b61db872ee82af403cce644cd557238f44ef41382b8044e0";
        string peakRelease=audioBaseline?"ebb4f28f60f41013dfec7a2402d4d0ecc58bb3ffd29c2e7a9b6e893444b1db8a":
            "503e4bb7b785fb42fda1da1f657e8cf04f683ef916dc6419ac3cc2f593b8b04c";
        const string shikaiOpen="c41765d94702f03874fcb3a13058bd50540ea32e44df21195c3372208b424803";
        const string peakOpen="7cef29b3e70df5c16bcb74319e3cd6bab4ffe0b3e117fcd51110aac2dd3a2d5a";
        const string shikaiEnd="325c6b26ddc28a334e486fe1aed2ae9b5a43455841944764b6dfdcaba41abf0a";
        string peakEnd=audioBaseline?"1a9680445b72c07774e13b305683119d3d3ca916941d43ed532cd16face1d880":
            "d2608ed3908dbb4e48f3b5afc7cc03437fd349f02ea3786223e041811bf42f83";
        static void Check(bool good,string text)
        {
            if(!good)throw new InvalidOperationException(text);
        }
        async Task Frames(int count=2)
        {
            for(int i=0;i<count;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        async Task Wait(float seconds)=>await ToSignal(GetTree().CreateTimer(seconds),SceneTreeTimer.SignalName.Timeout);

        // Real graduation/Bankai quest methods, not anonymous save flags.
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
            for(int realm=0;realm<2;realm++)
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
        void Silent(string why)=>Check(Pool().All(p=>p.Stream==null),"Unexpected duplicate audio: "+why);
        var streams=new System.Collections.Generic.Dictionary<string,ulong>();
        void Cue(string sha,float gain,string why)
        {
            var pool=Pool();Check(pool.Length==8,"Original eight-voice cap");
            var voices=pool.Where(p=>p.Stream!=null).ToArray();
            Check(voices.Length==1,"Exactly one accepted cue "+why+" / "+voices.Length);
            var clip=voices[0].Stream as AudioStreamWav;
            Check(clip!=null&&clip.MixRate==44100&&!clip.Stereo&&clip.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                Sha(clip.Data)==sha&&Mathf.IsEqualApprox(voices[0].PitchScale,1f)&&
                Mathf.IsEqualApprox(voices[0].VolumeDb,gain),"Exact PCM/original mix "+why);
            ulong id=clip!.GetInstanceId();
            if(streams.TryGetValue(sha,out ulong prior))Check(id==prior,"Prewarmed cue replaced: "+why);
            else streams[sha]=id;
            if(sha==peakEnd)Check(clip.Data.Length==64386,"Exact old finale .73s duration");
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
            Check(characterPath!=null&&j.BankaiUnlocked,"isolated actual Bankai progression");
            var safePath=Path.GetFullPath(characterPath!);
            string profile=Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            Check(safePath.StartsWith(profile,StringComparison.OrdinalIgnoreCase),"isolated save path");
            byte[] baseline=File.ReadAllBytes(safePath);
            j.StartTestRun();
            int index=Array.FindIndex(j.Schools,s=>s.Name=="Orchid Rain");
            Check(index>=0&&j.Study(index)&&j.ActiveSchool?.Name=="Orchid Rain"&&j.LearnedSkill(12),
                "Actual Orchid Rain Study");
            Build();SetupNetwork();await Frames(4);
            var school=j.ActiveSchool!;var art=j.TechniqueFor(12);
            Check(art.Range==18&&art.Cost==24&&art.Percent==330&&art.Cooldown==5&&
                school.Play.AreaFor(12)==Area.Fork,"original range, cost, attack data changed");

            // Keep the original cap/radius cases, plus actual one/no
            // secondary contact. All accepted Bankai casts use one rush.
            for(int test=0;test<5;test++)
            {
                bool bankai=test>0;bool outsideRadius=test>=2;
                int branchCount=test==3?1:test==4?0:2;
                release=new();EndRegalia();ResetFlow();ResetReiatsu();
                guard=false;ward=dodge=dash=recovery=0;time=10+20*test;life=MaxLife;energy=100;saveAt=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes)
                {
                    f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Respawn=0;f.Hp=0;f.A.Root.Hide();
                }
                body.Position=new(0,0,-10);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                var origin=body.Position;const float gap=7f;
                Vector3[] Sample(Vector3 a)
                {
                    var p=origin+a*gap;var side=a.Cross(Vector3.Up);
                    return [p,p+side*1.45f,p-side*2.10f,p+a*(outsideRadius?5.6f:3.3f)];
                }
                bool PathClear(Vector3 a)
                {
                    var points=Sample(a);
                    return points.All(p=>ClearTownPath(origin,p))&&points.Skip(1).All(p=>ClearTownPath(points[0],p));
                }
                var axes=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right};
                Vector3 axis=axes.FirstOrDefault(PathClear);
                Check(axis!=Vector3.Zero,"actual open terrain for four fork candidates");
                var positions=Sample(axis);
                var primary=foes[2];var first=foes[3];var second=foes[4];var rejected=foes[5];
                Foe[] candidates=[primary,first,second,rejected];
                for(int i=0;i<candidates.Length;i++)
                {
                    var foe=candidates[i];foe.A.Pos=positions[i];
                    foe.Hp=foe.Max=targetHp;foe.A.Root.Show();foe.CastUntil=0;
                    Check(!foe.Heavyweight&&!foe.ContractElite&&!foe.FieldGuard&&!Friendly(foe)&&
                        !Shielded(foe)&&foe.InvasionRole==RiftPhase.Quiet,"ordinary unlocked enemy fixture");
                }
                if(branchCount<2){second.Hp=0;second.A.Root.Hide();}
                if(branchCount<1){first.Hp=0;first.A.Root.Hide();}
                focus=primary;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                ClearAudio();release.Land(true,false,false,false);ActivateRelease();
                Cue(shikaiRelease,-7,"actual Shikai activation");
                Check(Released&&!release.Bankai&&release.Remaining==ReleaseState.Duration,"actual first V");
                if(bankai)
                {
                    ClearAudio();ActivateRelease();Cue(peakRelease,-7,"actual protected Bankai rank reveal");
                    Check(release.Remaining==ReleaseState.Duration,"actual release clock");
                }
                Check(Released&&release.Bankai==bankai,"actual stage selection");
                await Wait(1.0f);await Frames();
                float before=60;energy=before;recovery=0;
                int power=j.Stats.Damage(art.Damage(j.Power),j.AttackStat(school.Stat,Released,release.Segunda));
                if(bankai)power+=release.BankaiBonus(power);
                int primaryExpected=j.FactionStrike((int)art.Shape,power,false);
                int secondaryExpected=branchCount==0?0:
                    j.FactionStrike((int)art.Shape,SchoolPlay.Splash(Area.Fork,art,power,branchCount),false);
                int beforeFirst=first.Hp,beforeSecond=second.Hp;
                ClearAudio();energy=0;CastTechnique(12);Silent("insufficient SP");
                Check(primary.Hp==targetHp&&first.Hp==beforeFirst&&second.Hp==beforeSecond&&
                    extraCooldowns[12]==0&&recovery==0,"Rejected finale changed action");
                energy=before;
                var old=worldActors.GetChildren().OfType<MeshInstance3D>().Select(n=>n.GetInstanceId()).ToHashSet();
                ClearAudio();CastTechnique(12);Cue(bankai?peakEnd:shikaiEnd,-5,"actual finale contacts "+(1+branchCount));
                int firstExpected=branchCount>=1?secondaryExpected:0,secondExpected=branchCount>=2?secondaryExpected:0;
                Check(targetHp-primary.Hp==primaryExpected&&beforeFirst-first.Hp==firstExpected&&
                    beforeSecond-second.Hp==secondExpected&&rejected.Hp==targetHp,
                    $"Original Fork expected={primaryExpected}/{firstExpected}/{secondExpected}/0, got={targetHp-primary.Hp}/{beforeFirst-first.Hp}/{beforeSecond-second.Hp}/{targetHp-rejected.Hp}");
                Check(Mathf.Abs(energy-(before-art.Cost))<.002f&&Mathf.Abs(extraCooldowns[12]-art.Cooldown)<.002f&&
                    Mathf.Abs(recovery-.28f)<.002f,"original SP, cooldown or recovery changed");
                int afterPrimary=primary.Hp,afterFirst=first.Hp,afterSecond=second.Hp;
                float afterEnergy=energy,afterCooldown=extraCooldowns[12],afterRecovery=recovery;
                ClearAudio();CastTechnique(12);Silent("blocked recovery");
                recovery=0;CastTechnique(12);Silent("blocked cooldown");
                Check(primary.Hp==afterPrimary&&first.Hp==afterFirst&&second.Hp==afterSecond&&
                    energy==afterEnergy&&extraCooldowns[12]==afterCooldown,"Duplicate action changed resources or HP");
                recovery=afterRecovery;
                var effects=worldActors.GetChildren().OfType<MeshInstance3D>().Where(m=>!old.Contains(m.GetInstanceId())&&
                    m.Name.ToString().StartsWith("ZanOrchidFork",StringComparison.Ordinal)).ToArray();
                Check(effects.Length==(bankai?1+branchCount:0),"Only real Bankai owns admitted blade clouds");
                if(bankai)
                {
                    var main=effects.Single(m=>m.Name.ToString().StartsWith("ZanOrchidFork_Primary"));
                    var branches=effects.Where(m=>m.Name.ToString().StartsWith("ZanOrchidFork_Branch")).ToArray();
                    var mainEnd=positions[0]+Vector3.Up*1.36f;
                    var branchEnds=positions.Skip(1).Take(branchCount).Select(p=>p+Vector3.Up*1.36f).ToArray();
                    var excluded=positions.Skip(1+branchCount).Select(p=>p+Vector3.Up*1.36f).ToArray();
                    Check(branches.Length==branchCount&&main.GlobalPosition.DistanceTo(mainEnd)<.002f&&
                        branchEnds.All(p=>branches.Count(m=>m.GlobalPosition.DistanceTo(p)<.002f)==1)&&
                        effects.All(m=>excluded.All(p=>m.GlobalPosition.DistanceTo(p)>1.2f)),
                        "Actual admitted branch endpoints or rejected/dead ghost");
                    foreach(var fx in effects)
                    {
                        var mat=(ShaderMaterial)fx.MaterialOverride!;
                        var travel=mat.GetShaderParameter("flight").AsVector3();
                        Vector3 start=fx==main?origin+Vector3.Up*1.12f:mainEnd;
                        Check((fx.GlobalPosition-travel).DistanceTo(start)<.002f&&
                            mat.GetShaderParameter("moving").AsBool()&&mat.GetShaderParameter("phase").AsSingle()<.001f,
                            "actual traveling native cloud must begin at caster or real primary contact");
                        Check(fx.Mesh!.GetSurfaceCount()==1,"one bounded mesh per cloud");
                        using var arrays=fx.Mesh.SurfaceGetArrays(0);
                        var v=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                        var uv=arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                        var c=arrays[(int)Mesh.ArrayType.Color].AsColorArray();
                        int expected=(fx==main?48:28)*12+12*3;
                        var glint=v.Where((p,i)=>Mathf.Abs(uv[i].Y-.97f)<.0003f).ToArray();
                        Check(v.Length==expected&&v.Length==uv.Length&&v.Length==c.Length&&
                            v.All(p=>float.IsFinite(p.X+p.Y+p.Z)&&p.Length()<2.1f)&&glint.Length==36&&
                            glint.All(p=>p.Length()<.58f)&&c.Any(p=>p.R>.55f&&p.R>p.G+.15f),
                            $"render payload not faceted blade cloud/contact: {v.Length}/{expected}, glints={glint.Length}");
                    }
                    await Wait(.07f);
                    Check(((ShaderMaterial)main.MaterialOverride!).GetShaderParameter("phase").AsSingle()>.04f&&
                        branches.All(n=>((ShaderMaterial)n.MaterialOverride!).GetShaderParameter("phase").AsSingle()<.001f),
                        "branches must wait for initial cloud");
                    await Wait(.28f);
                    Silent("internal swarm texture, no branch dispatch");
                    Check(primary.Hp==afterPrimary&&first.Hp==afterFirst&&second.Hp==afterSecond&&
                        energy==afterEnergy&&extraCooldowns[12]==afterCooldown,"No delayed branch damage/resources");
                    Check(branches.All(n=>GodotObject.IsInstanceValid(n)&&
                        ((ShaderMaterial)n.MaterialOverride!).GetShaderParameter("phase").AsSingle()>.10f),
                        "actual delayed branch motion not running");
                    await Wait(.40f);await Frames();
                    Check(effects.All(n=>!GodotObject.IsInstanceValid(n)),"petal torrent transient leaked");
                }
                else await Wait(1.0f);
                GD.Print($"ORCHID ACTUAL CAST bankai={bankai}, branches={branchCount}, rejected={(outsideRadius?"radius":"cap")}, damage={targetHp-primary.Hp}/{beforeFirst-first.Hp}/{beforeSecond-second.Hp}/{targetHp-rejected.Hp}, SP={energy:F2}, clouds={effects.Length}");
            // Actual opener baseline/post: screenshot 18 comes from the
            // ordinary petal-cloud layer, not the separate bankai fork.
            // Reuse the real release state and original Sweep footprint;
            // run after the proven finale so its unpaired damage check stays intact.
            if(test<2)
            {
                var open=j.TechniqueFor(11);
                Check(open.Shape==TechniqueShape.Wave&&open.Range==5&&open.Cost==16&&
                    school.Play.AreaFor(11)==Area.Sweep,"Original petal opener catalog");
                foreach(var f in candidates)
                {
                    f.Recover();ClearWarning(f);f.ClearArt();f.Hp=0;f.A.Root.Hide();
                }
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                var side=axis.Cross(Vector3.Up);
                primary.A.Pos=origin+axis*3f;
                first.A.Pos=origin+axis*3f+side*1.0f;
                rejected.A.Pos=origin+axis*5.5f;
                foreach(var f in new[]{primary,first,rejected})
                {f.Hp=f.Max=targetHp;f.A.Root.Show();}
                Check(new[]{primary,first,rejected}.All(f=>ClearTownPath(origin,f.A.Pos)),
                    "Actual open/closed radius sample lanes");
                focus=primary;guard=false;recovery=ward=dash=dodge=0;energy=60;extraCooldowns[11]=0;
                int raw=j.Stats.Damage(open.Damage(j.Power),j.AttackStat(school.Stat,Released,release.Segunda));
                if(bankai)raw+=release.BankaiBonus(raw);
                int nearExpected=j.FactionStrike((int)open.Shape,raw,false);
                int splashExpected=j.FactionStrike((int)open.Shape,SchoolPlay.Splash(Area.Sweep,open,raw,1),false);
                var prior=worldActors.GetChildren().OfType<MeshInstance3D>().Select(n=>n.GetInstanceId()).ToHashSet();
                ClearAudio();CastTechnique(11);Cue(bankai?peakOpen:shikaiOpen,-7,"unchanged real opener");
                Check(targetHp-primary.Hp==nearExpected&&targetHp-first.Hp==splashExpected&&rejected.Hp==targetHp&&
                    Mathf.Abs(energy-(60-open.Cost))<.002f&&Mathf.Abs(extraCooldowns[11]-open.Cooldown)<.002f&&
                    Mathf.Abs(recovery-.28f)<.002f,"Real petal opener damage/footprint/cost/timing changed");
                var petalLayers=worldActors.GetChildren().OfType<MeshInstance3D>().Where(m=>!prior.Contains(m.GetInstanceId())&&
                    m.MaterialOverride is ShaderMaterial shader&&shader.Shader.Code.Contains("uniform vec3 travel")).ToArray();
                Check(petalLayers.Length==1,"One ordinary signature mesh, not a duplicate static cloud");
                var cloud=petalLayers.Single();var paint=(ShaderMaterial)cloud.MaterialOverride!;
                bool oldPetals=OS.GetCmdlineUserArgs().Contains("legacy-petals");
                Check((cloud.Name.ToString().StartsWith("OrchidFlowPetals"))==!oldPetals&&
                    cloud.GlobalPosition.DistanceTo(origin+Vector3.Up*1.05f)<.002f&&
                    paint.GetShaderParameter("travel").AsVector3()==Vector3.Zero&&
                    paint.GetShaderParameter("phase").AsSingle()<.001f,
                    "Actual Sweep visual origin/ownership");
                Check(cloud.Mesh!.GetSurfaceCount()==1,"One native surface");
                using(var payload=cloud.Mesh.SurfaceGetArrays(0))
                {
                    var v=payload[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    var uv=payload[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                    var colors=payload[(int)Mesh.ArrayType.Color].AsColorArray();
                    Check(v.Length==(bankai?840:360)&&uv.Length==v.Length&&colors.Length==v.Length&&
                        v.All(p=>float.IsFinite(p.X+p.Y+p.Z)&&new Vector2(p.X,p.Z).Length()<3.55f&&p.Y<2.95f),
                        "Exact old per-cast geometry budget/footprint");
                    if(!oldPetals)for(int k=0;k<v.Length;k+=3)
                        Check((v[k+1]-v[k]).Cross(v[k+2]-v[k]).LengthSquared()>1e-15f,"Degenerate new petal facet");
                    float MaxSpan(int[] ids)=>ids.SelectMany(a=>ids.Select(b=>v[a].DistanceTo(v[b]))).Max();
                    float widest=0;
                    if(oldPetals)
                    {
                        int at=0;
                        for(int i=0;i<(bankai?80:34);i++)
                        {
                            widest=Mathf.Max(widest,MaxSpan(Enumerable.Range(at,9).ToArray()));
                            at+=9+(i%4==0?6:0);
                        }
                        Check(at==v.Length&&widest>(bankai?.35f:.27f),"Reproduced dominant legacy slabs");
                    }
                    else
                    {
                        var groups=payload[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
                        Check(groups.Length==v.Length&&paint.GetShaderParameter("pivot").AsVector3()==Vector3.Zero&&
                            Mathf.IsEqualApprox(paint.GetShaderParameter("bankai").AsSingle(),bankai?1:0),
                            "Per-blade/group motion material data");
                        var blades=Enumerable.Range(0,v.Length).GroupBy(i=>groups[i]).Select(g=>g.ToArray()).ToArray();
                        Check(blades.Length==(bankai?128:54)&&blades.Count(g=>g.Length==12)==(bankai?12:6)&&
                            blades.All(g=>g.Length is 6 or 12)&&groups.Select(g=>g.X).Distinct().Count()==3,
                            "Distinct blades and three actual ordered streams in the original budget");
                        foreach(var b in blades)
                            widest=Mathf.Max(widest,MaxSpan(b.Take(6).ToArray()));
                        Check(widest<.17f&&widest>.12f,"Fine individually painted blade silhouette");
                    }
                    GD.Print($"ORCHID FLOW {(oldPetals?"BASELINE":"PASS")} bankai={bankai} vertices={v.Length} "+
                        $"maxBladeSpan={widest:F4} primary={nearExpected} splash={splashExpected} outside=0 SP={energy:F2}");
                }
                await Wait(.11f);
                float phase1=paint.GetShaderParameter("phase").AsSingle();
                Check(phase1>.06f&&phase1<.52f&&GodotObject.IsInstanceValid(cloud),"Actual cloud animation started");
                await Wait(.19f);
                Check(paint.GetShaderParameter("phase").AsSingle()>phase1+.15f&&GodotObject.IsInstanceValid(cloud),
                    "Native phase tween advancing, not frozen geometry");
                await Wait(.58f);await Frames();
                Check(!GodotObject.IsInstanceValid(cloud),"Original transient lifetime/cleanup");
            }
            }
            Check(File.ReadAllBytes(safePath).SequenceEqual(baseline),"isolated original save changed");
            Check(streams.Count==6,"Six original/derived distinct prewarmed resources");
            GD.Print($"ORCHID AUDIO {(audioBaseline?"BASELINE":"NATIVE")} admitted solo/one/two branches, one exact reusable cue, no delayed/rejected playback; old stages/opener unchanged.");
            GD.Print("ORCHID FORK GAMEPLAY COMPLETE: actual Study/V and Kageyoshi branch, two accepted foes, cap and radius exclusion, correct damage / resource / native destination + travel / delay / cleanup");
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
