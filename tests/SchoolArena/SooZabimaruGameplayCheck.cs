using Godot;
using System.IO;
using System.Security.Cryptography;
namespace Adventure;

// Actual native Spine Whip casts with live ordinary targets and isolated save.
public partial class SooZabimaruGameplayCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/soo-zabimaru-test"));
        if(DisplayServer.GetName()!="headless" ||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PushError("Use isolated headless Soo Zabimaru test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(() => { _ = CheckSooZabimaruGameplay(); }).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}
public partial class Expedition
{
    protected async Task CheckSooZabimaruGameplay()
    {
        const int targetHp=100000;
        int exitCode=0;
        bool audioBaseline=OS.GetCmdlineUserArgs().Contains("audio-baseline");
        static string Sha(byte[] raw)=>Convert.ToHexString(SHA256.HashData(raw)).ToLowerInvariant();
        const string shikaiRelease="d4b0b5770b3fe3029c98a9f9cec4355f5db334f80d8be42bcdff5e68c8bcea47";
        const string bankaiRelease="d375a38007a0a59997c3eeb7f29457404bc06c6e44ba6121f671f0e62663cb39";
        const string shikaiOpen="d4aa6ce651ad3ac6f8a84c9f1ae1dfcfbd258770f67cf36ea7b33f71b0a312fa";
        const string bankaiOpen="5983a6da21eae64478ae315824437f9776a1adbc5148637a7ebcd7c6b1b7f7ba";
        const string shikaiEnd="d59434f0b9560319ffa969304b6ffd05e8405cddb95e594be4852e450f502bce";
        const string oldPeakEnd="2542d0a7e4163597283c4069c4114cc9b63f3061c73f2b85eb1cb36425f37fda";
        string trueEnd=audioBaseline?oldPeakEnd:"548d462455bfa4332cc6056e06f35d89196b70e1b582505a009b63251ed4ad53";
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
        void Silent(string label)=>Check(Pool().All(p=>p.Stream==null),"Unexpected duplicate cue: "+label);
        var seen=new System.Collections.Generic.Dictionary<string,ulong>();
        void VerifyCue(string sha,float volume,string label)
        {
            var played=Pool().Where(p=>p.Stream!=null).ToArray();
            Check(played.Length==1,"Exactly one accepted cue "+label+" / "+played.Length);
            var clip=played[0].Stream as AudioStreamWav;
            Check(clip!=null && clip.MixRate==44100 && !clip.Stereo &&
                clip.Format==AudioStreamWav.FormatEnum.Format16Bits && Sha(clip.Data)==sha &&
                Mathf.IsEqualApprox(played[0].PitchScale,1f)&&Mathf.IsEqualApprox(played[0].VolumeDb,volume),
                "Exact pinned/contact PCM and original mix "+label);
            ulong instance=clip!.GetInstanceId();
            if(seen.TryGetValue(sha,out ulong oldId))Check(instance==oldId,"Prewarmed resource changed: "+label);
            else seen[sha]=instance;
            if(sha==trueEnd)Check(clip.Data.Length==(audioBaseline?43218:54684),"Exact true finale PCM duration");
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
            int index=Array.FindIndex(j.Schools,s=>s.Name=="Spine Whip");
            Check(index>=0&&j.Study(index)&&j.ActiveSchool?.Name=="Spine Whip"&&
                j.LearnedSkill(12)&&j.EquipTalent(Talent.None),"Actual Spine Whip Study");
            characterPath=characters.Create(j,wardrobe);
            Check(characterPath!=null&&j.Cleared==3,"isolated actual Gate 3 progression");
            var safePath=Path.GetFullPath(characterPath!);
            string profile=Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            Check(safePath.StartsWith(profile,StringComparison.OrdinalIgnoreCase),"isolated save path");
            Build();SetupNetwork();await Frames(4);
            var school=j.ActiveSchool!;
            Check(school.Finale.Range==4&&school.Finale.Cost==22&&school.Finale.Percent==270&&
                school.Finale.Cooldown==5&&school.Play.AreaFor(12)==Area.Sweep&&
                school.Starter.Range==9&&school.Starter.Cost==14&&school.Starter.Percent==185&&
                school.Play.AreaFor(11)==Area.Point,"original cost, power, ranges unchanged");

            var primary=foes[2];var other=foes[3];var outside=foes[4];
            Vector3 origin=new(0,0,-10),axis=Vector3.Zero;
            async Task ResetRound(int mode,int test)
            {
                release=new();EndRegalia();ResetFlow();ResetReiatsu();
                Check(j.SelectLegacyZabimaru(mode==2),"actual legacy choice");
                guard=false;ward=dodge=dash=recovery=0;time=10+20*test;life=MaxLife;energy=100;saveAt=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes)
                {
                    f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Respawn=0;f.Hp=0;f.A.Root.Hide();
                }
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                var axes=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right};
                axis=axes.FirstOrDefault(a=>ClearTownPath(origin,origin+a*2.6f)&&
                    ClearTownPath(origin,origin-a*3.4f)&&ClearTownPath(origin,origin+a*5.2f));
                Check(axis!=Vector3.Zero,"actual open terrain, front and back sweep contacts");
                foreach(var foe in new[]{primary,other,outside})
                {
                    foe.Hp=foe.Max=targetHp;foe.A.Root.Show();foe.CastUntil=0;
                    Check(!foe.Heavyweight&&!foe.ContractElite&&!foe.FieldGuard&&!Friendly(foe)&&
                        !Shielded(foe)&&foe.InvasionRole==RiftPhase.Quiet,"ordinary unlocked enemy fixture");
                }
                primary.A.Pos=origin+axis*2.6f;
                other.A.Pos=origin-axis*3.4f;
                outside.A.Pos=origin+axis*5.2f;
                focus=primary;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                ClearAudio();release.Land(true,false,false,false);ActivateRelease();
                Check(Released&&!release.Bankai&&release.Remaining==ReleaseState.Duration,"actual first V and clock");
                VerifyCue(shikaiRelease,-7,"ordinary Shikai activation");
                if(mode>0)
                {
                    ClearAudio();ActivateRelease();VerifyCue(bankaiRelease,-7,"true/legacy Bankai activation unchanged");
                    Check(release.Remaining==ReleaseState.Duration,"Actual Bankai release clock unchanged");
                    ClearAudio();ActivateRelease();Silent("blocked repeated Bankai");
                }
                Check(Released&&release.Bankai==(mode>0)&&release.LegacyZabimaru==(mode==2),"real stage selection");
                await Wait(1.0f);await Frames();
            }

            // Real school proof, not an edited save flag. Both existing casts
            // land within Duel's four metres and five seconds before test-run.
            Check(!j.LegacyZabimaruUnlocked,"legacy requires authentic mastery");
            await ResetRound(0,0);
            Check(primary.A.Pos.DistanceTo(origin)<4,"legacy training distance");
            energy=100;recovery=0;CastTechnique(11);
            Check(primary.Hp<targetHp&&sequence.Marked(primary,time),"actual proof opener");
            time+=.45f;recovery=0;focus=primary;
            int proofHp=primary.Hp;CastTechnique(12);
            Check(primary.Hp<proofHp&&j.LegacyZabimaruUnlocked,"actual paired proof unlocked Hihio");
            release=new();EndRegalia();SaveJourney();
            byte[] baseline=File.ReadAllBytes(safePath);
            j.StartTestRun();
            bool oldBuild=OS.GetCmdlineUserArgs().Contains("--soo-old");
            for(int test=0;test<6;test++)
            {
                int mode=test/2,id=test%2==0?11:12;
                bool authored=mode==1,finale=id==12;
                await ResetRound(mode,test+1);
                var art=j.TechniqueFor(id);
                var area=school.Play.AreaFor(id);
                float before=60;energy=before;recovery=0;
                int power=j.Stats.Damage(art.Damage(j.Power),j.AttackStat(school.Stat,Released,release.Segunda));
                if(mode>0)power+=release.BankaiBonus(power);
                int primaryExpected=j.FactionStrike((int)art.Shape,power,false);
                int secondaryExpected=finale?j.FactionStrike((int)art.Shape,SchoolPlay.Splash(area,art,power,1),false):0;
                // Real failed input at original affordability gate; no
                // pressure cue while no action has been admitted.
                energy=0;ClearAudio();CastTechnique(id);Silent("insufficient SP");
                Check(primary.Hp==targetHp&&other.Hp==targetHp&&extraCooldowns[id]==0&&recovery==0,
                    "Rejected art changed HP, cooldown or recovery");
                energy=before;
                var aim=primary.A.Pos;
                var old=worldActors.GetChildren().OfType<MeshInstance3D>().Select(n=>n.GetInstanceId()).ToHashSet();
                ClearAudio();CastTechnique(id);
                string expected=mode==0?(finale?shikaiEnd:shikaiOpen):
                    !finale?bankaiOpen:authored?trueEnd:oldPeakEnd;
                VerifyCue(expected,finale?-5:-7,$"real cast {mode}/{id}");
                Check(targetHp-primary.Hp==primaryExpected&&targetHp-other.Hp==secondaryExpected&&outside.Hp==targetHp,
                    $"Actual original damage expected={primaryExpected}/{secondaryExpected}, got={targetHp-primary.Hp}/{targetHp-other.Hp}/{targetHp-outside.Hp}");
                Check(Mathf.Abs(energy-(before-art.Cost))<.002f&&
                    Mathf.Abs(extraCooldowns[id]-art.Cooldown)<.002f&&Mathf.Abs(recovery-.28f)<.002f,
                    "original SP, cooldown or recovery changed");
                int afterPrimary=primary.Hp,afterSecondary=other.Hp;
                float afterEnergy=energy,afterCooldown=extraCooldowns[id],afterRecovery=recovery;
                ClearAudio();CastTechnique(id);Silent("blocked immediate repeat");
                Check(primary.Hp==afterPrimary&&other.Hp==afterSecondary&&energy==afterEnergy&&
                    extraCooldowns[id]==afterCooldown&&recovery==afterRecovery,"Repeat changed admitted action");
                if(finale)
                {
                    recovery=0;CastTechnique(id);Silent("blocked cooldown");
                    Check(primary.Hp==afterPrimary&&other.Hp==afterSecondary&&energy==afterEnergy&&
                        extraCooldowns[id]==afterCooldown,"Cooldown changed admitted action");
                    recovery=afterRecovery;
                }
                var created=worldActors.GetChildren().OfType<MeshInstance3D>().Where(m=>!old.Contains(m.GetInstanceId())).ToArray();
                var effects=created.Where(m=>m.Name.ToString().StartsWith("SooFangFx",StringComparison.Ordinal)||
                    m.Name.ToString().StartsWith("SooZagaSweepFx",StringComparison.Ordinal)).ToArray();
                Check(effects.Length==(authored&&!oldBuild?1:0),"only actual true Bankai 11/12 owns one jaw effect");
                var oldStroke=created.Where(m=>m.MaterialOverride is ShaderMaterial sm &&
                    sm.Shader?.Code.Contains("VERTEX+=travel*") == true).ToArray();
                if(oldBuild&&authored&&finale)
                {
                    Check(oldStroke.Length==1,"real original primary sweep signature");
                    using var ar=oldStroke[0].Mesh!.SurfaceGetArrays(0);
                    var raw=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    var side=axis.Cross(Vector3.Up).Normalized();
                    float half=raw.Max(v=>Mathf.Abs(v.Dot(side)));
                    Check(half<2.1f,"original main signature not directional/narrow");
                    GD.Print($"SOO BASELINE actual sweep main lateral half-width={half:F2} m vs 4 m authoritative radius");
                }
                if(authored&&!oldBuild)
                {
                    Check(oldStroke.Length==0,"old generic bone serpent still drawn with new jaw");
                    var fx=effects[0];var mat=(ShaderMaterial)fx.MaterialOverride!;
                    Check(fx.GlobalPosition.DistanceTo(origin+Vector3.Up*1.05f)<.002f&&
                        fx.Mesh!.GetSurfaceCount()==1&&mat.GetShaderParameter("phase").AsSingle()<.001f&&
                        mat.GetShaderParameter("jaw_open").AsSingle()>.10f,"correct origin, aperture and initial clock");
                    using var arrays=fx.Mesh.SurfaceGetArrays(0);
                    var v=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    var uv=arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                    var channels=arrays[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
                    var normals=arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
                    Check(v.Length==uv.Length&&v.Length==channels.Length&&v.Length==normals.Length&&
                        v.Length==(finale?1536:972)&&v.All(p=>float.IsFinite(p.X+p.Y+p.Z))&&
                        normals.All(p=>float.IsFinite(p.X+p.Y+p.Z)),"bounded native one-mesh geometry");
                    Vector3[] Group(int channel)=>v.Where((p,i)=>Mathf.Abs(channels[i].X-channel)<.001f).ToArray();
                    var ring=Group(0);var upper=Group(1);var lower=Group(2);var flame=Group(3);
                    Vector3 up=mat.GetShaderParameter("jaw_up").AsVector3();
                    Vector3 center=finale?axis*(art.Range*.34f):aim-origin;
                    Check(upper.Length==432&&lower.Length==432&&
                        upper.All(p=>(p-center).Dot(up)>.025f)&&lower.All(p=>(p-center).Dot(up)<-.025f)&&
                        upper.Max(p=>(p-center).Dot(axis))-upper.Min(p=>(p-center).Dot(axis))>(finale?1.4f:.55f),
                        "actual paired volumetric jaw, distinct upper/lower and true cast center");
                    if(finale)
                    {
                        float FlatRadius(Vector3 p)=>new Vector2(p.X,p.Z).Length();
                        Check(ring.Length==64*6&&ring.All(p=>FlatRadius(p)>=3.944f&&FlatRadius(p)<=4.001f)&&
                            ring.Min(p=>p.Dot(axis))<-3.99f&&ring.Max(p=>p.Dot(axis))>3.99f&&
                            flame.Length==288&&flame.Max(FlatRadius)<4f,
                            "actual full radial boundary, including behind player, no fire outside admitted sweep");
                    }
                    else
                    {
                        var side=axis.Cross(Vector3.Up).Normalized();
                        Check(ring.Length==0&&flame.Length==108&&
                            upper.Concat(lower).All(p=>Mathf.Abs((p-center).Dot(side))<.15f),
                            "Fang is a narrow true target jaw, not a radial skill");
                    }
                    await Wait(.24f);
                    Silent("internal closure, no scheduled second playback");
                    Check(primary.Hp==afterPrimary&&other.Hp==afterSecondary&&energy==afterEnergy&&
                        extraCooldowns[id]==afterCooldown,"No delayed jaw damage/resources");
                    Check(GodotObject.IsInstanceValid(fx)&&mat.GetShaderParameter("phase").AsSingle()>.20f,
                        "same existing effect clock, true jaws still visible");
                    await Wait(.60f);await Frames();
                    Check(!GodotObject.IsInstanceValid(fx),"jaw transient leaked");
                    GD.Print($"SOO TRUE BANKAI id={id}, vertices={v.Length}, radial={ring.Length}, jaws={upper.Length+lower.Length}");
                }
                else await Wait(1.0f);
                GD.Print($"ZABIMARU ACTUAL CAST mode={mode}, id={id}, primary={targetHp-primary.Hp}, secondary={targetHp-other.Hp}, miss={targetHp-outside.Hp}, SP={energy:F2}");
            }
            Check(File.ReadAllBytes(safePath).SequenceEqual(baseline),"isolated original save changed");
            Check(seen.Count==(audioBaseline?6:7),"Exact unique prewarmed activation/opener/finale identity count");
            GD.Print($"SOO AUDIO {(audioBaseline?"BASELINE":"NATIVE")} six actual casts, old activation/opener/Hihio, exact true finale, PCM and no duplicate or delayed damage.");
            GD.Print("SOO ZABIMARU GAMEPLAY COMPLETE: real school mastery, Shikai/Soo/Hihio, six actual casts, unchanged damage/resources/clock/footprint and native cleanup");
        }
        catch(Exception e){GD.PushError(e.ToString());exitCode=1;}
        finally
        {
            if(GodotObject.IsInstanceValid(audio)&&audio.IsInsideTree())
            {
                ClearAudio();ulong began=Time.GetTicksMsec();int drainFrames=0;
                do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);drainFrames++;}
                while(drainFrames<4||Time.GetTicksMsec()-began<250);
                audio.QueueFree();for(int i=0;i<6;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(GodotObject.IsInstanceValid(audio)){GD.PushError("Owned audio pool not freed");exitCode=1;}
            }
            GetTree().Quit(exitCode);
        }
    }
}
