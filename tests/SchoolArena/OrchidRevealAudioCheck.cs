using Godot;
using System.IO;
using System.Buffers.Binary;
using System.Security.Cryptography;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

// Exact current owner, as in existing Fornicaras/Gamuza fixtures. Same-frame
// rewear queues the previous Manifestation; Godot auto-names the new root
// until deferred deletion. The old literal path is not current ownership.
internal sealed partial class ReleaseRegalia
{
    internal Node3D OrchidRevealAudioRoot=>root;
}

public partial class OrchidRevealAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/orchid-reveal-audio-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Orchid reveal audio test");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckOrchidRevealAudio();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckOrchidRevealAudio()
    {
        const int hp=100000;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        int exitCode=0;
        const string shikai="fa88dcdb93261092b61db872ee82af403cce644cd557238f44ef41382b8044e0";
        const string peak="ebb4f28f60f41013dfec7a2402d4d0ecc58bb3ffd29c2e7a9b6e893444b1db8a";
        const string newPeak="503e4bb7b785fb42fda1da1f657e8cf04f683ef916dc6419ac3cc2f593b8b04c";
        const string peakFinale="d2608ed3908dbb4e48f3b5afc7cc03437fd349f02ea3786223e041811bf42f83";
        const string controlFinale="1a9680445b72c07774e13b305683119d3d3ca916941d43ed532cd16face1d880";
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.002f;
        static string Sha(byte[] pcm)=>Convert.ToHexString(SHA256.HashData(pcm)).ToLowerInvariant();
        static int Sample(byte[] pcm,int i)=>BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(i*2,2));
        AudioStreamPlayer[] Pool()=>audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
        void ClearAudio(){foreach(var p in Pool()){p.Stop();p.Stream=null;}}
        void Silent(string label)=>Need(Pool().All(p=>p.Stream==null),"No extra/rejected sound "+label);
        AudioStreamWav Hear(string hash,float db,string label,bool protect=false)
        {
            var pool=Pool();var active=pool.Where(p=>p.Stream!=null).ToArray();
            Need(pool.Length==8&&active.Length==1,"Single real accepted cue "+label+" count="+active.Length);
            var owner=active.Single();var clip=owner.Stream as AudioStreamWav;
            Need(clip!=null&&clip.MixRate==44100&&!clip.Stereo&&clip.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                Sha(clip.Data)==hash&&Near(owner.PitchScale,1)&&Near(owner.VolumeDb,db),
                "Exact actual PCM/mix "+label+" observed="+(clip==null?"none":Sha(clip.Data)));
            if(protect)
            {
                for(int i=0;i<12;i++)audio.Play(AnimeSfxKind.SwordSlash,1,-11);
                Need(owner.Stream==clip&&owner.Playing&&Pool().Length==8,
                    "Protected actual V survived ordinary audio pressure");
            }
            return clip!;
        }
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Wait(float sec)=>await ToSignal(GetTree().CreateTimer(sec),SceneTreeTimer.SignalName.Timeout);
        MeshInstance3D[] Reveals()=>worldActors.GetChildren().OfType<MeshInstance3D>()
            .Where(x=>x.Name.ToString().StartsWith("OrchidRankToPetals",StringComparison.Ordinal)).ToArray();
        static float Alpha(MeshInstance3D x)=>((StandardMaterial3D)x.MaterialOverride).AlbedoColor.A;
        static (Vector3[] V,Vector2[] Kind,Vector2[] Group) Geometry(MeshInstance3D mesh)
        {
            Need(mesh.Mesh!=null&&mesh.Mesh.GetSurfaceCount()==1,"One original authored geometry");
            using var d=mesh.Mesh!.SurfaceGetArrays(0);
            return(d[(int)Mesh.ArrayType.Vertex].AsVector3Array(),d[(int)Mesh.ArrayType.TexUV].AsVector2Array(),
                d[(int)Mesh.ArrayType.TexUV2].AsVector2Array());
        }
        // The exact earned graduation and Bellflower Bankai path from the
        // existing actual OrchidForkGameplayCheck, not manually set flags.
        static BellflowerTrial WinBell(int rank)
        {
            var q=new BellflowerTrial(rank);
            for(int i=0;i<q.Goal;i++){q.Tick(q.Impact);Need(q.Answer(),"Bell answer");}
            Need(q.Won,"Bell complete");return q;
        }
        static ReleaseState ChargedShikai()
        {
            var r=new ReleaseState();r.Land(true,false,false,false);
            Need(r.Start(),"Shikai starts");return r;
        }
        static Journey PrepareGraduate()
        {
            var state=Journey.Begin(1);
            Need(state.AcceptOpening(),"accept");
            Need(state.FinishOpeningFight().Length>0,"opening fight");
            Need(state.ReadStory(0).Length>0,"story");
            Need(state.FinishOpeningFight().Length>0,"ambush");
            state.OriginHit(0,1,false,false,1);
            state.OriginHit(1,1,false,false,2);
            state.OriginHit(0,3,false,false,1);
            Need(state.TrialMovesComplete,"origin trials");
            Need(state.AcceptBellflower(WinBell(1)),"first Bellflower");
            Need(state.DemonstrateShikai(ChargedShikai()),"show Shikai");
            Need(state.CrossOpening().Length>0,"graduate");
            Need(state.ReadStory(1).Length>0,"chapter two");
            Need(state.BeginBankaiQuest(),"Bankai quest");
            Need(state.AcceptBellflower(WinBell(2)),"bond 2");
            var r=ChargedShikai();
            Need(state.RecordShikaiHit(1,false,false,r),"proof 1");
            Need(state.RecordShikaiHit(2,false,false,r),"proof 2");
            Need(state.RecordShikaiHit(0,true,false,r),"proof 3");
            for(int realm=0;realm<2;realm++)
            {
                state.Travel(realm);state.Investigate();
                for(int i=0;i<state.Goal;i++)state.Defeat();
                Need(state.BossReady,"guardian ready");state.Defeat(true);
                Need(state.Cleared==realm+1,"guardian proof");
            }
            Need(state.CompleteBankai(WinBell(3))&&state.BankaiUnlocked,"real Bankai progress");
            state.Travel(0);
            return state;
        }
        try
        {
            Need(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Immutable V3");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            j=PrepareGraduate();wardrobe=Wardrobe.Starter(1);characterPath=characters.Create(j,wardrobe);
            Need(characterPath!=null&&j.BankaiUnlocked,"Actual isolated character journey completed");
            string path=Path.GetFullPath(characterPath!);byte[] saved=File.ReadAllBytes(path);
            string profile=Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            Need(path.StartsWith(profile,StringComparison.OrdinalIgnoreCase),"Actual isolated save");
            j.StartTestRun();
            byte[] appearance=wardrobe.Forms[1].Pack();
            int initial=Array.FindIndex(j.Schools,s=>s.Name=="Orchid Rain");Need(initial>=0&&j.Study(initial),"Actual study");
            Build();SetupNetwork();await Frames(4);ulong revealed=0;int count=0;
            foreach(string name in new[]{"Orchid Rain","Hanging Bloom","Orchid Rain"})
            {
                bool orchid=name=="Orchid Rain";
                int index=Array.FindIndex(j.Schools,s=>s.Name==name);
                Need(index>=0&&j.Study(index)&&j.ActiveSchool?.Name==name&&j.LearnedSkill(12),"Actual school selection");
                Close();release=new();ResetFlow();ResetReiatsu();ResetAbilities();EndRegalia();Refit();
                guard=false;ward=dodge=dash=recovery=0;time=20+count*20;life=MaxLife;energy=63;saveAt=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes){f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Hp=0;f.A.Root.Hide();}
                var main=foes[2];var origin=new Vector3(0,0,-10);
                Vector3 axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(origin,origin+a*3.5f));
                Need(axis!=Vector3.Zero,"Actual open test position");
                main.A.Pos=origin+axis*3.5f;main.Hp=main.Max=hp;main.A.Root.Show();main.Shove=Vector3.Zero;
                Need(!main.Heavyweight&&!main.ContractElite&&!main.FieldGuard&&!Friendly(main)&&!Shielded(main),"Actual ordinary contact");
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                focus=main;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;await Frames(3);
                var before=foes.Select(f=>f.Hp).ToArray();float beforeLife=life;
                ClearAudio();ActivateRelease();Silent("unearned release charge");
                Need(!Released&&Near(energy,63)&&Reveals().Length==0,"Denied uncharged V unchanged");
                release.Land(true,false,false,false);
                ClearAudio();ActivateRelease();Hear(shikai,-7,"actual first V");
                Need(Released&&!release.Bankai&&Near(release.Remaining,ReleaseState.Duration)&&Near(energy,100)&&
                    before.SequenceEqual(foes.Select(f=>f.Hp))&&Reveals().Length==0,"Original Shikai and HP");
                var firstRoot=player.RegaliaFx!.OrchidRevealAudioRoot;
                ClearAudio();energy=37;ActivateRelease();
                Need(player.RegaliaFx is {Ending:false,Peak:true} actualPeak&&
                    actualPeak.Visual.Equipped?.Name==name&&
                    actualPeak.OrchidRevealAudioRoot!=firstRoot&&
                    actualPeak.OrchidRevealAudioRoot.GetParent()==player.Root&&
                    !actualPeak.OrchidRevealAudioRoot.IsQueuedForDeletion()&&
                    firstRoot.IsQueuedForDeletion(),"Actual second V replaced the queued Shikai owner");
                var heard=Hear(orchid&&!baseline?newPeak:peak,-7,"actual second V "+name,true);
                Need(Released&&release.Bankai&&Near(release.Remaining,ReleaseState.Duration)&&Near(energy,100)&&
                    Near(life,beforeLife)&&before.SequenceEqual(foes.Select(f=>f.Hp))&&
                    appearance.SequenceEqual(wardrobe.Forms[1].Pack())&&saved.SequenceEqual(File.ReadAllBytes(path)),
                    "Original actual peak V resources, HP, release clock, wardrobe, save");
                if(orchid)
                {
                    if(revealed==0)revealed=heard.GetInstanceId();else Need(revealed==heard.GetInstanceId(),"Same prewarmed reveal across real repeated Vs");
                }
                int n=heard.Data.Length/2;Need(n==42336&&Sample(heard.Data,0)==0&&Sample(heard.Data,n-1)==0,"Original .96s duration/endpoints");
                double total=0,late45=0,late68=0,late90=0;int max=0,delta=0,prev=0;
                for(int i=0;i<n;i++)
                {
                    int x=Sample(heard.Data,i);double e=(double)x*x;total+=e;
                    if(i>=19845)late45+=e;if(i>=29988)late68+=e;if(i>=39690)late90+=e;
                    max=Math.Max(max,Math.Abs(x));delta=Math.Max(delta,Math.Abs(x-prev));prev=x;
                }
                if(!orchid||baseline)Need(late45/total<.01&&late68/total<.0001,"Original Petals reveal envelope");
                else Need(max==21000&&delta<16000&&late45/total>.10&&late68/total is >.01 and <.015&&late90==0,
                    "Physical draw becomes the gradual original petal handoff, no continuing loop");
                ClearAudio();ActivateRelease();Silent("already highest V");
                Need(Reveals().Length==(orchid?1:0)&&before.SequenceEqual(foes.Select(f=>f.Hp))&&Near(energy,100),
                    "Denied third V no extra manifestation or damage");
                if(orchid)
                {
                    var reveal=Reveals().Single();var mat=(ShaderMaterial)reveal.MaterialOverride!;
                    Need(Near(mat.GetShaderParameter("phase").AsSingle(),0)&&reveal.GlobalPosition.DistanceTo(body.Position)<.002f,
                        "Actual one native rank reveal at real caster");
                    // The previous Shikai root may still have the literal
                    // Manifestation name this frame. Follow the real peak
                    // owner's root, not a pending-deletion sibling.
                    var manifest=player.RegaliaFx!.OrchidRevealAudioRoot;
                    var l=manifest.GetNode<MeshInstance3D>("Canon_Kageyoshi_LeftStream");
                    var r=manifest.GetNode<MeshInstance3D>("Canon_Kageyoshi_RightStream");
                    var g=Geometry(reveal);Need(g.V.Length==864&&!l.Visible&&!r.Visible,"Actual 16 ranks + 80 shards, before handoff");
                    for(int rank=0;rank<16;rank++)
                    {
                        var sword=Enumerable.Range(0,g.V.Length).Where(i=>g.Kind[i].X<.5f&&Near(g.Group[i].X,rank)).ToArray();
                        Need(sword.Length==24&&sword.Max(i=>g.V[i].Y)>2.45f,"Actual native rank "+rank);
                        for(int p=0;p<5;p++)Need(Enumerable.Range(0,g.V.Length).Count(i=>
                            g.Kind[i].X>.5f&&Near(g.Group[i].X,rank)&&Near(g.Group[i].Y,p))==6,
                            "Actual distinct authored petal "+rank+"/"+p);
                    }
                    foreach(int lane in new[]{0,1})
                    {
                        var s=Geometry(lane==0?l:r);var end=Enumerable.Range(0,g.V.Length).Where(i=>g.Kind[i].X>.5f&&
                            g.Group[i].X>=lane*8&&g.Group[i].X<lane*8+8).ToArray();
                        Need(end.Length==240&&s.V.Length==240&&end.Select(i=>g.V[i]).SequenceEqual(s.V),
                            "Actual same vertex handoff into existing persistent stream");
                    }
                    await Wait(.37f);player.AdvanceRelease(.37f);
                    Need(GodotObject.IsInstanceValid(reveal)&&mat.GetShaderParameter("phase").AsSingle() is >.30f and <.70f&&
                        !l.Visible&&!r.Visible,"Actual phase mid steel-to-petal; pre-handoff");
                    await Wait(.40f);player.AdvanceRelease(.40f);
                    Need(GodotObject.IsInstanceValid(reveal)&&mat.GetShaderParameter("phase").AsSingle() is >.70f and <1f&&
                        l.Visible&&r.Visible&&Alpha(l) is >.10f and <.80f&&Near(Alpha(l),Alpha(r)),
                        "Actual native reveal/crossfade overlap");
                    await Wait(.27f);player.AdvanceRelease(.27f);await Frames(2);
                    Need(!GodotObject.IsInstanceValid(reveal)&&Alpha(l)>.995f&&Alpha(r)>.995f,
                        "Original transient retired with actual streams fully visible");
                }
                else {await Wait(1.10f);player.AdvanceRelease(1.10f);await Frames(2);}
                Silent("no delayed release cue");Need(before.SequenceEqual(foes.Select(f=>f.Hp)),"No release damage");
                // Actual unrelated attack owner stays exact old. With only
                // one living primary there cannot be any additional branch.
                var school=j.ActiveSchool!;var art=j.TechniqueFor(12);
                energy=60;focus=main;int raw=j.Stats.Damage(art.Damage(j.Power),j.AttackStat(school.Stat,Released,release.Segunda));
                raw+=release.BankaiBonus(raw);int primary=j.FactionStrike((int)art.Shape,raw,false);
                ClearAudio();CastTechnique(12);Hear(orchid?peakFinale:controlFinale,orchid?-5:-5.5f,"actual untouched finale");
                Need(hp-main.Hp==primary&&Near(energy,60-art.Cost+art.Spirit)&&Near(extraCooldowns[12],art.Cooldown)&&
                    Near(recovery,.28f)&&Near(release.Remaining,ReleaseState.Duration),"Original accepted finale damage/SP/CD/clock");
                int after=main.Hp;ClearAudio();CastTechnique(12);Silent("recovery denied");
                recovery=0;CastTechnique(12);Silent("cooldown denied");
                Need(main.Hp==after&&saved.SequenceEqual(File.ReadAllBytes(path))&&appearance.SequenceEqual(wardrobe.Forms[1].Pack()),
                    "Original isolated progress and no second strike");
                await Wait(1.10f);await Frames(2);Silent("no late attack or reveal audio");
                Need(main.Hp==after&&Reveals().Length==0,"Original effect retirement/no late damage");
                TickRelease(ReleaseState.Duration+.1f);
                TickRelease(.55f);TickRelease(.55f);await Frames(3);
                Need(!Released&&player.RegaliaFx==null,"Original release clock and fold");
                GD.Print($"ORCHID REVEAL AUDIO {(baseline?"OLD":"NEW")} {name} exact gain -7, late45={late45/total:F6} late68={late68/total:F6} delta={delta}, finale damage={primary}");
                count++;
            }
            Need(count==3&&revealed!=0,"Two actual repeated Kageyoshi reveals and genuine other Petals control");
            GD.Print("ORCHID REVEAL AUDIO COMPLETE actual earned four Orchid V, two other Petals V, native 16->80 rank geometry and overlap, protected voice, exact untouched finalist, original progression/wardrobe/clock");
        }
        catch(Exception ex){GD.PushError(ex.ToString());exitCode=1;}
        finally
        {
            if(GodotObject.IsInstanceValid(audio)&&audio.IsInsideTree())
            {
                ClearAudio();ulong start=Time.GetTicksMsec();int n=0;
                do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);n++;}
                while(n<4||Time.GetTicksMsec()-start<250);
                audio.QueueFree();await Frames(4);
            }
            GetTree().Quit(exitCode);
        }
    }
}
