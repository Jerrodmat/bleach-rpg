using Godot;
using System.IO;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Adventure;

public partial class ShinsoStrokeAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/shinso-stroke-audio-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Shinso stroke audio test");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckShinsoStrokeAudio();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckShinsoStrokeAudio()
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
            Need(pool.Length==8&&active.Length==1,"Single real accepted cue "+label+" count="+active.Length);
            var owner=active.Single();var clip=owner.Stream as AudioStreamWav;
            Need(clip!=null&&clip.MixRate==44100&&!clip.Stereo&&clip.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                Sha(clip.Data)==hash&&Near(owner.PitchScale,1)&&Near(owner.VolumeDb,db),
                "Exact actual PCM/mix "+label+" observed="+(clip==null?"none":Sha(clip.Data)));
            return clip!;
        }
        static string Original(int flags)=>flags switch
        {
            0=>"1ac715b036aaf88845e9bd0879833e179eab2a9799d523d8a43a5ca6c786dc80",
            1=>"d82eac490e5beae93c7af3b5f8d08c30dfec30ec6575adec86c52d34c332a4e6",
            2=>"36094f85c8ca49015eded8a34a2436e63c6b041f138c04f320099576dde4e872",
            3=>"37e8d4ddfe5e22112e40dbf3971ac6c8b7b837a3f99592f01c55029dee1cd4d3",
            4=>"5069d3d4aa548a7206b936db948c24fa3289094377e605182ff9df0badd61d5e",
            _=>"c241719ba8a955f8b7e34fc0f7dadc1811c698e3d22ce363fe6c553590e51ca0"
        };
        string Hash(bool gin,int flags)=>baseline||!gin?Original(flags):flags switch
        {
            0=>"b15cff295cc52e9cd341bb0392d32ec501ed2aa36b43d24942ee0439b945bae0",
            1=>"caf92228f4b99e5467074b5e2fccb0bec52ef9dfe042d7680b666f02e7e54991",
            4=>"b3ea7fb5684f1d0998352ee481b2d9559c07beee6ece960cc51e3660eb3b98de",
            _=>"89d74640613ac5078624b13c03ad19b948a3e8d2c54e1556bdf7b8405675d0a5"
        };
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Settle(int n,Vector3 walk=default)
        {
            for(int k=0;k<n;k++)
            {
                await Frames(1);time+=dt;recovery=Mathf.Max(0,recovery-dt);
                for(int id=0;id<cooldown.Length;id++)cooldown[id]=Mathf.Max(0,cooldown[id]-dt);
                for(int id=5;id<extraCooldowns.Length;id++)extraCooldowns[id]=Mathf.Max(0,extraCooldowns[id]-dt);
                Vector3 v=Vector3.Down*2+(k>=12?walk:Vector3.Zero);
                ApplySchoolMotion(ref v,dt);body.Velocity=v;body.MoveAndSlide();
            }
        }
        Journey Profile(string name)
        {
            string file=ProjectSettings.GlobalizePath("user://shinso-audio.json");
            File.WriteAllText(file,"""
                {"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,
                 "SurveyRank":2,"Remembered":7,"BladeQuestStarted":true,"BladeProofs":7,"BladePact":true,"BellflowerRank":3}
                """);
            var s=Journey.Load(file);s.StartTestRun();int i=Array.FindIndex(s.Schools,x=>x.Name==name);
            Need(i>=0&&s.Study(i)&&s.ShikaiUnlocked&&s.BankaiUnlocked&&!s.OpeningActive&&s.EquipTalent(Talent.None)&&
                s.PatrolIdentity.Side==Banner.None,"Actual eligible sword school "+name);
            return s;
        }
        try
        {
            Need(ShinsoBladeArt.Enabled&&Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Immutable V3 and active real continuous steel");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;j=Profile("Viper Reed");wardrobe=Wardrobe.Starter(1);Build();SetupNetwork();await Frames(4);
            int count=0;ulong[] resource=new ulong[4];
            foreach(string name in new[]{"Viper Reed","Passing Needle"})
            foreach(bool peak in new[]{false,true})
            foreach(bool qualified in name=="Viper Reed"?new[]{false,true}:new[]{false})
            {
                bool gin=name=="Viper Reed";
                j=Profile(name);Close();ResetFlow();ResetReiatsu();release=new();EndRegalia();Refit();
                time=20+count*20;life=MaxLife-30;energy=90;guard=false;ward=dodge=dash=recovery=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes){f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Hp=0;f.A.Root.Hide();}
                var main=foes[2];var outside=foes[3];var origin=new Vector3(0,0,-10);
                const float gap=3.5f;
                Vector3 axis=Enumerable.Range(0,16).Select(i=>Vector3.Forward.Rotated(Vector3.Up,i*Mathf.Tau/16))
                    .FirstOrDefault(a=>ClearTownPath(origin-a*6.5f,origin+a*5)&&
                        ClearTownPath(origin,origin+a*5));
                Need(axis!=Vector3.Zero,"Actual open retreat/steel lane");
                void Place()
                {
                    main.A.Pos=origin+axis*gap;main.Hp=main.Max=hp;main.A.Root.Show();main.Shove=Vector3.Zero;
                    body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                    yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;focus=main;
                }
                Place();await Frames(2);await Settle(3);
                Need(body.IsOnFloor()&&!InFlight&&!main.Heavyweight&&!main.ContractElite&&!Friendly(main)&&!Shielded(main),
                    "Actual ordinary target and grounded cast");
                var school=j.ActiveSchool!;
                Need(school.Name==name&&school.Pattern==Pattern.Ambush&&
                    school.Play.AreaFor(11)==(gin?Area.Line:Area.Point)&&school.Play.AreaFor(12)==(gin?Area.Point:Area.Fork),
                    "Actual authored repertoire");
                ClearAudio();CastTechnique(12);Silent("unreleased finale");
                Need(main.Hp==hp&&Near(energy,90)&&extraCooldowns[12]==0,"Unreleased finale denied unchanged");
                if(gin&&count==0)
                {
                    ClearAudio();CastTechnique(11);Hear(Original(0),-7,"unreleased opener still original");
                    Need(main.Hp<hp,"Genuine unreleased opener");
                    await Settle(48);ResetAbilities();ResetFlow();ResetReiatsu();Array.Clear(extraCooldowns);Array.Clear(cooldown);
                    energy=90;Place();await Frames(2);await Settle(3);
                }
                release.Land(true,false,false,false);ClearAudio();ActivateRelease();Hear(Original(2),-7,"original Shikai activation");
                if(peak){ClearAudio();ActivateRelease();Hear(Original(3),-7,"original Bankai activation");}
                Need(Released&&release.Bankai==peak,"Actual accepted stage");
                player.AdvanceRelease(1);await Frames(2);energy=90;
                var opener=j.TechniqueFor(11);var finale=j.TechniqueFor(12);
                if(gin)Need(opener.Shape==TechniqueShape.Shot&&finale.Shape==TechniqueShape.Shot&&
                    opener.Range==18&&finale.Range==20,"Original actual Gin shot repertoire");
                main.Hp=0;focus=null;ClearAudio();CastTechnique(11);Silent("no target opener");
                CastTechnique(12);Silent("no target finale");Need(Near(energy,90)&&extraCooldowns[11]==0&&extraCooldowns[12]==0,"No-target unchanged");
                main.Hp=hp;focus=main;
                ClearAudio();energy=opener.Cost-1;CastTechnique(11);Silent("low opener SP");
                energy=finale.Cost-1;CastTechnique(12);Silent("low finale SP");
                Need(main.Hp==hp&&extraCooldowns[11]==0&&extraCooldowns[12]==0,"Denied resource unchanged");
                energy=90;main.A.Pos=origin+axis*(finale.Range+5);
                CastTechnique(12);Silent("out of range");Need(main.Hp==hp&&extraCooldowns[12]==0,"Denied reach unchanged");
                main.A.Pos=origin+axis*gap;focus=main;
                MeshInstance3D? Cast(int id,int bonus)
                {
                    var a=j.TechniqueFor(id);float sp=energy,hpBefore=life,clock=release.Remaining;
                    var hit=new SchoolCast(time,body.Position.DistanceTo(main.A.Pos),InFlight,ward>0,
                        (life-a.LifeCost)/MaxLife,(float)main.Hp/main.Max,sp-a.Cost,j.Stats);
                    int raw=j.Stats.Damage(SchoolSequence.Damage(school,id,j.Power,hit,bonus),
                        j.AttackStat(school.Stat,Released,release.Segunda));
                    if(peak)raw+=release.BankaiBonus(raw);
                    int damage=j.FactionStrike((int)a.Shape,raw,false);
                    int before=main.Hp,outHp=outside.Hp;
                    var old=worldActors.GetChildren().OfType<MeshInstance3D>().Select(m=>m.GetInstanceId()).ToHashSet();
                    ClearAudio();CastTechnique(id);
                    int flag=(id==12?4:0)+(peak?1:0);
                    var wav=Hear(Hash(gin,flag),gin?(id==12?-5:-7):(id==12?-5.5f:-8),"actual "+name+" "+id);
                    Need(before-main.Hp==damage&&outside.Hp==outHp&&Near(life,hpBefore-a.LifeCost)&&
                        Near(energy,sp-a.Cost+a.Spirit)&&Near(extraCooldowns[id],a.Cooldown)&&
                        Near(recovery,.28f)&&Near(clock,release.Remaining),
                        $"Original damage/SP/CD/clock {name}/{id} {before-main.Hp}/{damage} SP={energy:F1}");
                    if(gin)
                    {
                        int index=(id==12?2:0)+(peak?1:0);
                        if(resource[index]!=0)Need(resource[index]==wav.GetInstanceId(),"Same prewarmed stage/cast across actual repetitions");
                        else resource[index]=wav.GetInstanceId();
                    }
                    byte[] pcm=wav.Data;int n=pcm.Length/2;
                    Need(n==(id==12?(peak?21168:18522):(peak?15876:13230))&&Sample(pcm,0)==0&&Sample(pcm,n-1)==0,
                        "Original clip length and endpoints");
                    double total=0,post=0,retract=0,late=0;int max=0,delta=0,prev=0;
                    for(int i=0;i<n;i++)
                    {
                        int x=Sample(pcm,i);double e=(double)x*x;total+=e;
                        if(i>=(peak?5027:6747))post+=e;else if(i>=(peak?3131:3925))retract+=e;
                        if(i>=11246)late+=e;
                        max=Math.Max(max,Math.Abs(x));delta=Math.Max(delta,Math.Abs(x-prev));prev=x;
                    }
                    if(baseline||!gin)Need(post/total>.12&&retract/total<.15&&late>0,"Original longer needle envelope");
                    else Need(max==(peak?(id==12?22937:20800):(id==12?21800:18400))&&delta<18000&&
                        retract/total>.22&&(peak?post/total is >.03 and <.05:post==0)&&late==0,
                        "Same one compressed steel stroke plus only actual Bankai dust");
                    GD.Print($"SHINSO AUDIO {(baseline?"OLD":"NEW")} {name} peak={peak} id={id} paired={bonus>0} damage={damage} SP={energy:F1} CD={extraCooldowns[id]:F2} retract={retract/total:F6} post={post/total:F6} delta={delta}");
                    if(!gin)return null;
                    var mesh=worldActors.GetChildren().OfType<MeshInstance3D>().Single(m=>!old.Contains(m.GetInstanceId())&&
                        m.Name.ToString().StartsWith("ZanShinsoContinuousSteel",StringComparison.Ordinal));
                    Need(mesh.Mesh!=null&&mesh.Mesh.GetSurfaceCount()==1&&mesh.MaterialOverride is ShaderMaterial mat&&
                        Near(mat.GetShaderParameter("phase").AsSingle(),0),"Actual one original continuous steel cue");
                    using var arrays=mesh.Mesh!.SurfaceGetArrays(0);var uv=arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                    Need(uv.Count(x=>x.Y==1)==(peak?(id==12?216:168):0),"Bankai-only actual steel dust, original mesh unchanged");
                    float arrive=peak?.047f:.070f,hold=peak?.071f:.089f,end=peak?.114f:.153f;
                    Need(Near(ShinsoBladeArt.Sample(arrive,peak).X,1)&&Near(ShinsoBladeArt.Sample(hold,peak).X,1)&&
                        Near(ShinsoBladeArt.Sample(end,peak).X,0)&&Near(ShinsoBladeArt.Sample(.255f,peak).Z,0)&&
                        (ShinsoBladeArt.Sample(.102f,peak).Z>.9f)==peak,"Original native authored extension/retraction/dust curve");
                    return mesh;
                }
                var open=Cast(11,0);
                Need(sequence.Marked(main,time),"Actual original link opened");
                await Settle(48,qualified?-axis*5:Vector3.Zero);
                Need(recovery<=0&&sequence.Marked(main,time)&&(!gin||!GodotObject.IsInstanceValid(open)),
                    "Actual elapsed setup and old stroke retired");
                focus=main;
                var sample=new SchoolCast(time,body.Position.DistanceTo(main.A.Pos),InFlight,ward>0,
                    (life-finale.LifeCost)/MaxLife,(float)main.Hp/main.Max,energy-finale.Cost,j.Stats);
                Need(sequence.Qualifies(school,main,sample)==qualified,
                    "Actual Ambush range change from grounded physical movement, range "+sample.Range);
                var last=Cast(12,qualified?school.Bonus:0);
                int after=main.Hp;float afterSp=energy,cd=extraCooldowns[12],afterLife=life;
                ClearAudio();CastTechnique(12);Silent("recovery");recovery=0;CastTechnique(12);Silent("cooldown");
                Need(main.Hp==after&&Near(energy,afterSp)&&Near(life,afterLife)&&Near(extraCooldowns[12],cd),"Denied unchanged");
                await Settle(60);Silent("no delayed steel sound");
                Need(main.Hp==after&&(!gin||!GodotObject.IsInstanceValid(last)),"Original mesh retirement and no delayed hit");
                count++;
            }
            Need(count==6&&resource.All(r=>r!=0),"Four actual Gin stage/qualification cases and two other Needle controls");
            GD.Print("SHINSO AUDIO COMPLETE 12 real accepted strokes, 1 original unreleased opener, original V, genuine Ambush, exact stage audio, rejected and no delayed hit");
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
