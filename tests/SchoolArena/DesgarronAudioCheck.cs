using Godot;
using System.IO;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Adventure;

public partial class DesgarronAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/desgarron-audio-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Desgarron audio test");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckDesgarronAudio();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckDesgarronAudio()
    {
        const int hp=100000;const float dt=1f/60;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        int exitCode=0;
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.002f;
        static string Sha(byte[] pcm)=>Convert.ToHexString(SHA256.HashData(pcm)).ToLowerInvariant();
        static int Sample(byte[] pcm,int i)=>BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(2*i,2));
        AudioStreamPlayer[] Pool()=>audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
        void ClearAudio(){foreach(var p in Pool()){p.Stop();p.Stream=null;}}
        void Silent(string label)=>Need(Pool().All(p=>p.Stream==null),"No extra/rejected sound "+label);
        AudioStreamWav Hear(string hash,float db,string label)
        {
            var pool=Pool();var active=pool.Where(p=>p.Stream!=null).ToArray();
            Need(pool.Length==8&&active.Length==1,"Single real accepted audio owner "+label+" count="+active.Length);
            var owner=active.Single();var clip=owner.Stream as AudioStreamWav;
            Need(clip!=null&&clip.MixRate==44100&&!clip.Stereo&&clip.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                Sha(clip.Data)==hash&&Near(owner.PitchScale,1)&&Near(owner.VolumeDb,db),
                "Exact original event format/mix "+label+" observed="+(clip==null?"none":Sha(clip.Data)));
            return clip!;
        }
        static string Original(int flag)=>flag switch
        {
            0=>"919088232f389fc773d930acdd96c2a7c0e0a6d2de836dd3b08a0a63276a4224",
            1=>"1005e337c17f690ee0219965986b6f321aea56822fabed7a43b45d2ecd0bda48",
            2=>"d26d0aee6d067c631c95a2d323766adc6206cdbbb4f3ddcb9be41fb4784fd068",
            3=>"a63a247ef227e8629a845f4ff78d34a9a1887461dd7ad1c119a1a78fa4709271",
            4=>"72385a1a9fe049436430dffa2e76509e92f038e44b74fe6291c210727faa0543",
            _=>"f28a577ef986f7df2ca3edcea094cd4fc9fa08679a0318899664b5ffe2546193"
        };
        string Finale(bool blue,bool peak)=>baseline||!blue?Original(peak?5:4):peak?
            "ca3ea68a2358209f86a05fa4b106d2a7d855977c79216ea2b2a3ec88760380d0":
            "1d6f75c50c6406c3acdf63ea6d8590ad47259a54f7db2a9472fa03382f415342";
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Settle(int n,Foe? active=null)
        {
            for(int k=0;k<n;k++)
            {
                await Frames(1);time+=dt;recovery=Mathf.Max(0,recovery-dt);
                for(int id=0;id<cooldown.Length;id++)cooldown[id]=Mathf.Max(0,cooldown[id]-dt);
                for(int id=5;id<extraCooldowns.Length;id++)extraCooldowns[id]=Mathf.Max(0,extraCooldowns[id]-dt);
                var v=Vector3.Down*2;
                // Blue Prowler's existing close footing uses real open-path
                // character movement, not a fabricated target mark or timer.
                ApplySchoolMotion(ref v,dt);body.Velocity=v;body.MoveAndSlide();
                if(active!=null)TickReaction(active,dt);
            }
        }
        Journey Profile(string name)
        {
            string file=ProjectSettings.GlobalizePath("user://desgarron-audio.json");
            File.WriteAllText(file,"{\"Route\":5,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Realm\":1,\"Cleared\":3,\"Remembered\":7,\"SurveyRank\":2}");
            var s=Journey.Load(file);s.StartTestRun();int i=Array.FindIndex(s.Schools,x=>x.Name==name);
            Need(i>=0&&s.Study(i)&&s.ReleaseUnlocked&&s.SegundaEtapa&&s.EquipTalent(Talent.None)&&
                s.PatrolIdentity.Side==Banner.None,"Actual eligible Pantera school "+name);
            return s;
        }
        try
        {
            Need(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Immutable V3");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;j=Profile("Blue Prowler");wardrobe=Wardrobe.Starter(5);Build();SetupNetwork();await Frames(4);
            int count=0;ulong[] resource=new ulong[2];
            foreach(string name in new[]{"Blue Prowler","Sky Panther"})
            foreach(bool peak in new[]{false,true})
            foreach(bool qualified in name=="Blue Prowler"?new[]{false,true}:new[]{false})
            {
                bool blue=name=="Blue Prowler";
                j=Profile(name);Close();ResetFlow();ResetReiatsu();release=new();EndRegalia();Refit();
                time=20+count*20;life=MaxLife;energy=90;guard=false;ward=dodge=dash=recovery=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes){f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Hp=0;f.A.Root.Hide();}
                var main=foes[2];var other=foes[3];var origin=new Vector3(0,0,-10);
                float gap=3.4f;
                Vector3 axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(origin-a*3,origin+a*(gap+1.5f))&&
                    ClearTownPath(origin+a*gap,origin+a*(gap+1)+a.Cross(Vector3.Up)*.45f));
                Need(axis!=Vector3.Zero,"Actual open Pantera lane");
                main.A.Pos=origin+axis*gap;main.Hp=main.Max=hp;main.A.Root.Show();main.Shove=Vector3.Zero;
                Need(!main.Heavyweight&&!main.ContractElite&&!Friendly(main)&&!Shielded(main),"Actual eligible ordinary target");
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;focus=main;await Frames(2);await Settle(3);
                Need(body.IsOnFloor()&&!InFlight,"Actual grounded cast");
                var school=j.ActiveSchool!;
                Need(school.Name==name&&school.Play.AreaFor(12)==(blue?Area.Sweep:Area.Point),"Original school footprint");
                ClearAudio();CastTechnique(12);Silent("unreleased");
                Need(main.Hp==hp&&Near(energy,90)&&extraCooldowns[12]==0,"Denied unreleased unchanged");
                release.Land(true,false,false,false);
                ClearAudio();ActivateRelease();Hear(Original(2),-7,"original activation");
                if(peak){ClearAudio();ActivateRelease();Hear(Original(3),-7,"original advanced activation");}
                Need(Released&&release.Segunda==peak,"Real accepted release stage");
                player.AdvanceRelease(1);await Frames(2);energy=90;
                var art=j.TechniqueFor(12,release.Segunda);
                Need(art.Name==(blue?"Desgarrón":"Spine Salvo")&&art.Shape==(blue?TechniqueShape.Wave:TechniqueShape.Shot),
                    "Exact authored finale");
                // Neither an unaffordable cast nor a targetless Wave/Shot
                // reaches the original accepted ordinary cue dispatch.
                ClearAudio();energy=art.Cost-1;CastTechnique(12);Silent("insufficient energy");
                Need(main.Hp==hp&&Near(energy,art.Cost-1)&&extraCooldowns[12]==0,"Low energy unchanged");
                energy=90;main.Hp=0;main.A.Root.Hide();focus=null;
                Need(TechniqueTarget(12,art,school.Play.AreaFor(12))==null,"Actual absent target");
                ClearAudio();CastTechnique(12);Silent("no target");
                Need(Near(energy,90)&&extraCooldowns[12]==0,"Absent target unchanged");
                main.Hp=hp;main.A.Root.Show();main.A.Pos=origin+axis*(art.Range+5);focus=main;
                ClearAudio();CastTechnique(12);Silent("out of range");
                Need(main.Hp==hp&&Near(energy,90)&&extraCooldowns[12]==0,"Denied reach unchanged");
                main.A.Pos=origin+axis*gap;focus=main;
                var opener=j.TechniqueFor(11,release.Segunda);float remaining=release.Remaining;
                ClearAudio();CastTechnique(11);Hear(Original(peak?1:0),-7,"original real opener");
                Need(main.Hp<hp&&Near(energy,90-opener.Cost)&&Near(extraCooldowns[11],opener.Cooldown)&&
                    Near(remaining,release.Remaining)&&sequence.Marked(main,time),"Actual landed opener");
                await Settle(48,main); // .80s: authentic close footing, old .58s ink retired, within 2s pair window
                Need(recovery<=0&&sequence.Marked(main,time),"Actual elapsed recovery and setup");
                if(!qualified)ClearSetup();
                else Need(time>=20+count*20&&sequence.Marked(main,time),"Actual short link still eligible");
                focus=main;
                if(blue)
                {
                    var direction=Flat(main.A.Pos-body.Position).Normalized();
                    other.A.Pos=main.A.Pos+direction*.65f+direction.Cross(Vector3.Up)*.32f;
                    other.Hp=other.Max=hp;other.A.Root.Show();other.Shove=Vector3.Zero;
                    Need(!Friendly(other)&&!Shielded(other)&&!other.Heavyweight&&!other.ContractElite&&
                        SchoolSplash(Area.Sweep,body.Position,main,art.Range).SetEquals(new[]{other}),
                        "Original Sweep includes real collateral");
                    // WaveTarget is based on the marked foe or closest;
                    // choose a lane in which the authentic main remains its primary.
                    Need(TechniqueTarget(12,art,Area.Sweep)==main,"Actual same live primary");
                }
                Need(TechniqueTargetInReach(main,art)&&TechniqueTargetOpen(main),"Genuine admitted finale lane");
                float sp=energy;remaining=release.Remaining;
                var cast=new SchoolCast(time,body.Position.DistanceTo(main.A.Pos),InFlight,ward>0,
                    life/MaxLife,(float)main.Hp/main.Max,sp-art.Cost,j.Stats);
                Need(sequence.Qualifies(school,main,cast)==qualified,"Actual Blue pair or ordinary cleared setup");
                int raw=j.Stats.Damage(SchoolSequence.Damage(school,12,j.Power,cast,qualified?school.Bonus:0),
                    j.AttackStat(school.Stat,Released,release.Segunda));
                int primary=j.FactionStrike((int)art.Shape,raw,false);
                int splash=blue?j.FactionStrike((int)art.Shape,SchoolPlay.Splash(Area.Sweep,art,raw,1),false):0;
                int before=main.Hp,secondary=other.Hp;
                var meshes=worldActors.GetChildren().OfType<MeshInstance3D>().Select(m=>m.GetInstanceId()).ToHashSet();
                float beforeCd=extraCooldowns[12];
                ClearAudio();CastTechnique(12);
                var wav=Hear(Finale(blue,peak),-5.5f,"actual admitted "+art.Name);
                if(blue)
                {
                    int i=peak?1:0;
                    if(resource[i]!=0)Need(resource[i]==wav.GetInstanceId(),"Actual identical prewarmed stage on paired/unpaired");
                    else resource[i]=wav.GetInstanceId();
                }
                Need(before-main.Hp==primary&&secondary-other.Hp==splash&&
                    Near(energy,sp-art.Cost+art.Spirit)&&Near(extraCooldowns[12],art.Cooldown)&&beforeCd==0&&
                    Near(recovery,.28f)&&Near(remaining,release.Remaining)&&!sequence.Marked(main,time),
                    $"Original contact/SP/CD/clock {name} {before-main.Hp}/{primary}, {secondary-other.Hp}/{splash}");
                MeshInstance3D? cue=null;
                if(blue)
                {
                    cue=worldActors.GetChildren().OfType<MeshInstance3D>().Single(m=>!meshes.Contains(m.GetInstanceId())&&
                        m.Name.ToString().StartsWith("ArrancarSignature_BlueProwler",StringComparison.Ordinal));
                    Need(cue.Mesh!=null&&cue.Mesh.GetSurfaceCount()==1&&cue.MaterialOverride is ShaderMaterial mat&&
                        Near(mat.GetShaderParameter("phase").AsSingle(),0),"Actual original Desgarron one ink mesh");
                    using var data=cue.Mesh!.SurfaceGetArrays(0);
                    var uv=data[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                    for(int k=0;k<5;k++)
                    {
                        float birth=.08f+k*.015f,first=-.04f+k*.013f,end=.61f+k*.023f;
                        Need(uv.Count(x=>Near(x.X,birth)&&Near(x.Y,.75f))>=6&&
                            uv.Count(x=>Near(x.X,first)&&Near(x.Y,end))>=36,
                            "Actual authored ripper/white trailing contour "+k);
                    }
                }
                byte[] pcm=wav.Data;int n=pcm.Length/2;
                Need(n==(peak?27342:24696)&&Sample(pcm,0)==0&&Sample(pcm,n-1)==0,"Original duration/zero endpoints");
                double total=0,late=0,late35=0;int max=0,delta=0,prev=0;
                for(int i=0;i<n;i++)
                {
                    int s=Sample(pcm,i);double e=(double)s*s;total+=e;if(i>=8820)late+=e;if(i>=15435)late35+=e;
                    max=Math.Max(max,Math.Abs(s));delta=Math.Max(delta,Math.Abs(s-prev));prev=s;
                }
                if(baseline||!blue)Need(late/total<.001&&late35/total<.0001,"Original short Claw family tail");
                else Need(max==22937&&delta<17400&&late/total>.09&&late35/total>.0005,
                    "Five continuous edges and restrained sustained blade pressure, bounded transient");
                int after=main.Hp,otherAfter=other.Hp;float afterSp=energy,cd=extraCooldowns[12];
                ClearAudio();CastTechnique(12);Silent("recovery");
                recovery=0;CastTechnique(12);Silent("actual cooldown");
                Need(main.Hp==after&&other.Hp==otherAfter&&Near(energy,afterSp)&&Near(extraCooldowns[12],cd),"Rejected unchanged");
                await Settle(70);Silent("no delayed Desgarron owner");
                Need(main.Hp==after&&other.Hp==otherAfter&&(!blue||!GodotObject.IsInstanceValid(cue)),
                    "Actual original mesh retirement, no extra damage");
                GD.Print($"DESGARRON AUDIO {(baseline?"OLD":"NEW")} {name} peak={peak} qualified={qualified} damage={primary}/{splash} SP={afterSp:F1} CD={cd:F2} late20={late/total:F6} late35={late35/total:F6} delta={delta}");
                count++;
            }
            Need(count==6&&resource.All(r=>r!=0),"Four true Desgarron and two Sky Panther control casts");
            GD.Print("DESGARRON AUDIO COMPLETE six actual stage casts, authentic Blue pair/sweep, Sky ordinary control, unchanged V/opener, denial and no extra damage");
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
