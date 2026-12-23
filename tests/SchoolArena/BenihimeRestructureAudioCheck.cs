using Godot;
using System.IO;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Adventure;

public partial class BenihimeRestructureAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/benihime-restructure-audio-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Benihime restructure audio test.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckBenihimeRestructureAudio();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckBenihimeRestructureAudio()
    {
        const int hp=100000;const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        const string oldPeak="6da3bfdaa258fcffddda6aa68b1cba8c2c4277e78eebea968506493d63cf679f";
        const string newPeak="4588fd4ae20c3f0a29a9f3145e0724f2ffb39b4cc634e9410760324a0dd8cafc";
        const string oldShikai="005bbd6ec560239c029e1ab6f13c76bbbfad0ce20ba0724d0d9e6fe612613229";
        int exitCode=0;
        static void Need(bool ok,string label){if(!ok)throw new InvalidOperationException(label);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.002f;
        static string Sha(byte[] pcm)=>Convert.ToHexString(SHA256.HashData(pcm)).ToLowerInvariant();
        static int Sample(byte[] pcm,int i)=>BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(2*i,2));
        AudioStreamPlayer[] Pool()=>audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
        void ClearAudio(){foreach(var p in Pool()){p.Stop();p.Stream=null;}}
        void Silent(string label)=>Need(Pool().All(p=>p.Stream==null),"No new audio "+label);
        AudioStreamWav Hear(string expected,float db,string label)
        {
            var pool=Pool();var owners=pool.Where(p=>p.Stream!=null).ToArray();
            Need(pool.Length==8&&owners.Length==1,"One actual authoritative owner "+label+" count="+owners.Length);
            var owner=owners.Single();var wav=owner.Stream as AudioStreamWav;
            Need(wav!=null&&wav.MixRate==44100&&!wav.Stereo&&wav.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                Sha(wav.Data)==expected&&Near(owner.VolumeDb,db)&&Near(owner.PitchScale,1),
                "Exact PCM and original mix "+label+" observed="+(wav==null?"none":Sha(wav.Data)));
            return wav!;
        }
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Step(int n)
        {
            for(int i=0;i<n;i++)
            {
                await Frames(1);time+=dt;recovery=Mathf.Max(0,recovery-dt);
                ward=Mathf.Max(0,ward-dt);TickRelease(dt);TickBenihimeWard();
                for(int id=0;id<cooldown.Length;id++)cooldown[id]=Mathf.Max(0,cooldown[id]-dt);
                for(int id=5;id<extraCooldowns.Length;id++)extraCooldowns[id]=Mathf.Max(0,extraCooldowns[id]-dt);
                body.Velocity=Vector3.Down*2;body.MoveAndSlide();player.Pose(time,dt,false);
            }
        }
        Journey Profile()
        {
            string file=ProjectSettings.GlobalizePath("user://benihime-restructure.json");
            File.WriteAllText(file,"""
                {"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,
                 "SurveyRank":2,"Remembered":7,"BladeQuestStarted":true,"BladeProofs":7,"BladePact":true,"BellflowerRank":3}
                """);
            var s=Journey.Load(file);s.StartTestRun();
            int i=Array.FindIndex(s.Schools,x=>x.Name=="Red Loom");
            Need(i>=0&&s.Study(i)&&s.ShikaiUnlocked&&s.BankaiUnlocked&&!s.OpeningActive&&s.EquipTalent(Talent.None)&&
                s.PatrolIdentity.Side==Banner.None,"Actual eligible graduate and Red Loom");
            return s;
        }
        try
        {
            Need(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Pinned immutable V3");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;j=Profile();wardrobe=Wardrobe.Starter(1);Build();SetupNetwork();await Frames(4);
            int cases=0;ulong bankaiResource=0;
            foreach(bool peak in new[]{false,true})
            foreach(bool qualified in new[]{false,true})
            {
                j=Profile();Close();ResetFlow();ResetReiatsu();release=new();EndRegalia();Refit();
                time=20+cases*20;life=MaxLife-34;energy=90;guard=false;ward=dodge=dash=recovery=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes){f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Hp=0;f.A.Root.Hide();}
                var target=foes[2];var origin=new Vector3(0,0,-10);
                Vector3 axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(origin,origin+a*3.5f));
                Need(axis!=Vector3.Zero,"Actual open Benihime lane");
                target.A.Pos=origin+axis*3.5f;target.Hp=target.Max=hp;target.A.Root.Show();target.Shove=Vector3.Zero;
                Need(!target.Heavyweight&&!target.ContractElite&&!Friendly(target)&&!Shielded(target),"Actual eligible ordinary target");
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;focus=target;await Frames(2);await Step(3);
                Need(body.IsOnFloor()&&!InFlight,"Actual grounded cast");
                var school=j.ActiveSchool!;var art=j.TechniqueFor(12);
                float originalLife=life;
                ClearAudio();CastTechnique(12);Silent("unreleased");
                Need(target.Hp==hp&&energy==90&&extraCooldowns[12]==0&&life==originalLife,"Rejected unreleased unchanged");
                release.Land(true,false,false,false);ClearAudio();ActivateRelease();
                Hear("468e2ce875e9a6b5da6f499234148c008e9f36227377a617480ae00e0e054977",-7,"original Shikai activation");
                if(peak)
                {
                    ClearAudio();ActivateRelease();
                    Hear("fc3a3174723c64537d15a9f32351fa8d1f5c6e87a0f59aeb5aebac6c8268684f",-7,"original Bankai activation");
                }
                Need(Released&&release.Bankai==peak,"Actual existing release stage");
                player.AdvanceRelease(1f);await Frames(2);energy=90;
                Need(art.Cost==23&&school.Finale.Heal==17&&art.Heal==Math.Max(17,(17*j.BaseHp+150)/300)&&school.Play.AreaFor(12)==Area.Point,
                    $"Original authored 23 SP / base17 scaled HP / Point: liveHeal={art.Heal}, BaseHp={j.BaseHp}");
                energy=art.Cost-1;ClearAudio();CastTechnique(12);Silent("insufficient SP");
                Need(target.Hp==hp&&energy==art.Cost-1&&life==originalLife&&extraCooldowns[12]==0,"Rejected insufficient SP unchanged");
                energy=90;target.A.Pos=origin+axis*(art.Range+4);ClearAudio();CastTechnique(12);Silent("out of reach");
                Need(target.Hp==hp&&energy==90&&life==originalLife&&extraCooldowns[12]==0,"Rejected reach unchanged");
                target.A.Pos=origin+axis*3.5f;focus=target;
                var opener=j.TechniqueFor(11);ClearAudio();CastTechnique(11);
                Hear(peak?"e673ab51b14c73ed1b085a2709207d55110caffb5add268944f7cf69bf782e41":
                    "cef4ae9c382367049c2c354885c063a09cd6ba9a36d555e5a1c9a4819b294f0a",-7,"unchanged actual opening cast");
                Need(target.Hp<hp&&Near(energy,90-opener.Cost)&&Near(ward,2)&&BenihimeWardLive==!peak,"Actual opener ward/resource/contact");
                // AUDIO18 still owns the actual live Shikai shield, never
                // ordinary Bankai ward. This remains independent of the new finale.
                float beforeHurt=life;ClearAudio();Hurt(20,target);
                Hear(peak?"1007c9edd063fc70a2c8198a7745b3494e7c2936e8baba608b47054e37393c7c":
                    "70610eef158f7805e86203477bb00c1daf21a1c37d5b371c05fbe0e586396411",-5,"original ward damage route");
                Need(Near(beforeHurt-life,10),"Original actual ward damage mitigation");
                await Step(22);Need(ward>0&&recovery<=.001f,"Actual opener recovery and remaining ward");
                if(!qualified)ClearSetup();
                focus=target;float sp=energy,beforeLife=life,remaining=release.Remaining,beforeWard=ward;
                var cast=new SchoolCast(time,body.Position.DistanceTo(target.A.Pos),InFlight,ward>0,
                    life/MaxLife,(float)target.Hp/target.Max,sp-art.Cost,j.Stats);
                Need(sequence.Qualifies(school,target,cast)==qualified,"Actual intended Rescue qualification");
                int bonus=qualified?school.Bonus:0;
                int raw=j.Stats.Damage(SchoolSequence.Damage(school,12,j.Power,cast,bonus),
                    j.AttackStat(school.Stat,Released,release.Segunda));
                if(peak)raw+=release.BankaiBonus(raw);
                int expected=j.FactionStrike((int)art.Shape,raw,false);
                int before=target.Hp;
                var existing=worldActors.GetChildren().OfType<MeshInstance3D>().Select(m=>m.GetInstanceId()).ToHashSet();
                ClearAudio();CastTechnique(12);
                var clip=Hear(peak?(baseline?oldPeak:newPeak):oldShikai,-5,"actual finale peak="+peak+" qualified="+qualified);
                float expectWard=qualified?Mathf.Max(beforeWard,school.Payoff.Ward):beforeWard;
                Need(before-target.Hp==expected&&Near(energy,sp-art.Cost+art.Spirit)&&
                    Near(life,Mathf.Min(MaxLife,beforeLife+art.Heal))&&Near(extraCooldowns[12],art.Cooldown)&&
                    Near(recovery,.28f)&&Near(remaining,release.Remaining)&&Near(ward,expectWard),
                    $"Exact instantaneous damage/heal/SP/CD/ward {before-target.Hp}/{expected} HP gain {life-beforeLife:F3}");
                MeshInstance3D? accent=null;
                if(peak)
                {
                    if(bankaiResource!=0)Need(clip.GetInstanceId()==bankaiResource,"Same prewarmed actual Bankai clip");
                    else bankaiResource=clip.GetInstanceId();
                    // Read actual submitted mesh UV lifetime for all three stitch waves,
                    // not a duplicate test timing constant used in place of geometry.
                    foreach(var mesh in worldActors.GetChildren().OfType<MeshInstance3D>().Where(m=>!existing.Contains(m.GetInstanceId())))
                    {
                        if(mesh.Mesh==null||mesh.Mesh.GetSurfaceCount()!=1||mesh.MaterialOverride is not ShaderMaterial mat||
                            !mat.Shader.Code.Contains("float age=clamp((phase-UV.x)",StringComparison.Ordinal))continue;
                        using var d=mesh.Mesh.SurfaceGetArrays(0);
                        var uv=d[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                        if(new[]{.18f,.21f,.24f}.All(birth=>uv.Count(v=>Near(v.X,birth)&&Near(v.Y,.95f))==66))
                        {Need(accent==null,"One real closure lattice");accent=mesh;}
                    }
                    Need(accent!=null&&accent.MaterialOverride is ShaderMaterial closure&&
                        Near(closure.GetShaderParameter("phase").AsSingle(),0),"Actual three staggered closure births");
                    byte[] pcm=clip.Data;int n=pcm.Length/2;Need(n==29106&&Sample(pcm,0)==0&&Sample(pcm,n-1)==0,"Original .66s duration and zero endpoints");
                    double total=0,late=0,close=0;int max=0,delta=0,prev=0;
                    for(int i=0;i<n;i++){int s=Sample(pcm,i);double e=(double)s*s;total+=e;if(i>=8820)late+=e;
                        if(i>=5733&&i<13230)close+=e;max=Math.Max(max,Math.Abs(s));delta=Math.Max(delta,Math.Abs(s-prev));prev=s;}
                    if(baseline)Need(late/total<.001&&close/total<.03,"Original Stitch expires before visual closure");
                    else Need(max==22937&&delta<20000&&late/total>.065&&close/total>.095,
                        "Original closure-timed sound with bounded transient/no clipping");
                    GD.Print($"BENIHIME RESTRUCTURE {(baseline?"OLD":"NEW")} qualified={qualified} close={close/total:F6} late20={late/total:F6} delta={delta}");
                }
                int after=target.Hp;float afterLife=life,afterSp=energy,afterCd=extraCooldowns[12];
                ClearAudio();CastTechnique(12);Silent("recovery");
                recovery=0;CastTechnique(12);Silent("cooldown");
                Need(target.Hp==after&&Near(life,afterLife)&&Near(energy,afterSp)&&Near(extraCooldowns[12],afterCd),"Rejected casts do not change HP/SP/CD");
                await Step(62);Silent("no later audio");
                Need(target.Hp==after&&Near(life,afterLife)&&(accent==null||!GodotObject.IsInstanceValid(accent)),
                    "No delayed hit/heal and actual visual retires");
                GD.Print($"BENIHIME RESTRUCTURE ACTUAL peak={peak} qualified={qualified} damage={expected} heal={afterLife-beforeLife:F1} SP={afterSp:F1} CD={afterCd:F2}");
                cases++;
            }
            Need(cases==4&&bankaiResource!=0,"Four actual stage finals both qualified/unqualified");
            GD.Print("BENIHIME RESTRUCTURE AUDIO COMPLETE four real finals, unchanged activation/opener/ward, two actual Bankai prewarm reuses, denied controls and no delayed hit/heal");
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
