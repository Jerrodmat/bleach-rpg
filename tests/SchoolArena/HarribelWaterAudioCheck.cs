using Godot;
using System.IO;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Adventure;

public partial class HarribelWaterAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/harribel-water-audio-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Harribel water audio test.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckHarribelWaterAudio();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckHarribelWaterAudio()
    {
        const int hp=100000;const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        int exitCode=0;
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.002f;
        static string Sha(byte[] pcm)=>Convert.ToHexString(SHA256.HashData(pcm)).ToLowerInvariant();
        static int Sample(byte[] pcm,int i)=>BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(i*2,2));
        AudioStreamPlayer[] Pool()=>audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
        void ClearAudio(){foreach(var p in Pool()){p.Stop();p.Stream=null;}}
        void Silent(string tag)=>Need(Pool().All(p=>p.Stream==null),"Rejected/no delayed audio "+tag);
        AudioStreamWav Hear(string expected,float db,string tag)
        {
            var all=Pool();var voices=all.Where(p=>p.Stream!=null).ToArray();
            Need(all.Length==8&&voices.Length==1,"One actual accepted owner "+tag+" count="+voices.Length);
            var owner=voices.Single();var wav=owner.Stream as AudioStreamWav;
            Need(wav!=null&&wav.MixRate==44100&&!wav.Stereo&&wav.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                Sha(wav.Data)==expected&&Near(owner.PitchScale,1)&&Near(owner.VolumeDb,db),
                "Exact actual PCM/mix "+tag+" hash="+(wav==null?"none":Sha(wav.Data)));
            return wav!;
        }
        static string Original(int flag)=>flag switch
        {
            0=>"c817c5ebe07232f237d01c6dcbaf770b0017e52b6e95cc9c5264efdaa346ad2c",
            1=>"f3508e0fb8a12586476ff0f6b35c5e87934826e3ff1dcaadd10acb01ff8c32d8",
            2=>"ec25ded2ce62c1f5b486035163a5907bc94a3e9967c96aadf1dde338fbc5d3c6",
            3=>"a69d87aca753bd216e5bea25f38485c5ea9a67eeacb03118f293f72b96b23356",
            4=>"14fe4ec8bca78b4054de6493987654ee4208f141495d7020ba2337fadfa6fa87",
            _=>"e950aad8cca71d4c2cb7b3e0f0184cd02f2b44b030c42bf9bd30a6db7c7d26ef"
        };
        string Finale(string school,bool peak)=>baseline?Original(peak?5:4):(school,peak) switch
        {
            ("Flood Shark",false)=>"19bdb23eeb08dd8cc15f096729f7e28c578a4d7770d77cc4cdc73406579e42e5",
            ("Flood Shark",true)=>"389ab2ba26826cedb5dbed23ecf85ac078f6c4f9a6a0d5341f8085167f532787",
            ("Rain Shark",false)=>"ff48baa950ad845899c82b84c4ca0e7ae44fdf6e8cf90160beb9d69ad27a534f",
            ("Rain Shark",true)=>"6e24a0fda968024861cec013308d8dc07500aa424512c82f8ff7fbe7c292c785",
            _=>Original(peak?5:4)
        };
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Settle(int n)
        {
            for(int k=0;k<n;k++)
            {
                await Frames(1);time+=dt;recovery=Mathf.Max(0,recovery-dt);
                for(int id=0;id<cooldown.Length;id++)cooldown[id]=Mathf.Max(0,cooldown[id]-dt);
                for(int id=5;id<extraCooldowns.Length;id++)extraCooldowns[id]=Mathf.Max(0,extraCooldowns[id]-dt);
                body.Velocity=Vector3.Down*2;body.MoveAndSlide();
            }
        }
        Journey Profile(string school)
        {
            string file=ProjectSettings.GlobalizePath("user://water-audio.json");
            File.WriteAllText(file,"{\"Route\":5,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Realm\":1,\"Cleared\":3,\"Remembered\":7,\"SurveyRank\":2}");
            var s=Journey.Load(file);s.StartTestRun();
            int i=Array.FindIndex(s.Schools,x=>x.Name==school);
            Need(i>=0&&s.Study(i)&&s.ReleaseUnlocked&&s.SegundaEtapa&&s.EquipTalent(Talent.None)&&
                s.PatrolIdentity.Side==Banner.None,"Actual eligible Water family profile "+school);
            return s;
        }
        try
        {
            Need(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Immutable V3 bank");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;j=Profile("Flood Shark");wardrobe=Wardrobe.Starter(5);Build();SetupNetwork();await Frames(4);
            int cases=0;
            foreach(string name in new[]{"Flood Shark","Rain Shark","Leaping Whale"})
            foreach(bool peak in new[]{false,true})
            {
                j=Profile(name);Close();ResetFlow();ResetReiatsu();release=new();EndRegalia();Refit();
                time=20+cases*20;life=MaxLife;energy=90;guard=false;ward=dodge=dash=recovery=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes){f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Hp=0;f.A.Root.Hide();}
                var target=foes[2];var origin=new Vector3(0,0,-10);
                Vector3 axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(origin,origin+a*3));
                Need(axis!=Vector3.Zero,"Actual open Water family lane");
                target.A.Pos=origin+axis*3;target.Hp=target.Max=hp;target.A.Root.Show();target.Shove=Vector3.Zero;
                Need(!target.Heavyweight&&!Friendly(target)&&!Shielded(target),"Actual eligible target");
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;focus=target;await Frames(2);
                await Settle(3);Need(body.IsOnFloor()&&!InFlight,"Actual grounded cast");
                var school=j.ActiveSchool!;Need(school.Name==name,"Actual active school");
                ClearAudio();CastTechnique(12);Silent("unreleased "+name);
                Need(target.Hp==hp&&energy==90&&extraCooldowns[12]==0,"Rejected unchanged state");
                release.Land(true,false,false,false);
                ClearAudio();ActivateRelease();Hear(Original(2),-7,name+" original base release");
                if(peak){ClearAudio();ActivateRelease();Hear(Original(3),-7,name+" original advanced release");}
                Need(Released&&release.Segunda==peak,"Actual accepted existing stage");
                player.AdvanceRelease(1f);await Frames(2);energy=90;
                ClearAudio();energy=0;CastTechnique(12);Silent("insufficient energy "+name);
                Need(target.Hp==hp&&energy==0&&extraCooldowns[12]==0,"Rejected unchanged costs");
                energy=90;
                var art=j.TechniqueFor(12,release.Segunda);
                target.A.Pos=origin+axis*(art.Range+4);focus=target;
                ClearAudio();CastTechnique(12);Silent("out of reach "+name);
                Need(target.Hp==hp&&energy==90&&extraCooldowns[12]==0,"Rejected unchanged reach");
                target.A.Pos=origin+axis*3;focus=target;ClearSetup();
                var opener=j.TechniqueFor(11,release.Segunda);
                float remaining=release.Remaining;
                ClearAudio();CastTechnique(11);Hear(Original(peak?1:0),-7,name+" unchanged actual opener");
                Need(target.Hp<hp&&Near(energy,90-opener.Cost)&&Near(extraCooldowns[11],opener.Cooldown)&&
                    Near(release.Remaining,remaining),"Actual accepted opener damage/SP/CD");
                await Settle(48);
                if(name=="Flood Shark")
                {
                    int beforeCore=target.Hp;focus=target;Attack(1);
                    Need(target.Hp<beforeCore&&sequence.Marked(target,time),"Actual landed qualifying Weave core");
                    await Settle(25);
                }
                else ClearSetup();
                focus=target;recovery=0;float sp=energy;
                var cast=new SchoolCast(time,body.Position.DistanceTo(target.A.Pos),InFlight,ward>0,
                    life/MaxLife,(float)target.Hp/target.Max,sp-art.Cost,j.Stats);
                if(name=="Flood Shark")Need(sequence.Qualifies(school,target,cast),"Actual qualified Weave original");
                int bonus=name=="Flood Shark"?school.Bonus:0;
                int raw=j.Stats.Damage(SchoolSequence.Damage(school,12,j.Power,cast,bonus),
                    j.AttackStat(school.Stat,Released,release.Segunda));
                int expected=j.FactionStrike((int)art.Shape,raw,false);
                int before=target.Hp;remaining=release.Remaining;
                ClearAudio();CastTechnique(12);
                var wav=Hear(Finale(name,peak),-5.5f,name+" actual finale peak="+peak);
                Need(before-target.Hp==expected&&Near(energy,sp-art.Cost)&&Near(extraCooldowns[12],art.Cooldown)&&
                    Near(recovery,.28f)&&Near(release.Remaining,remaining),
                    $"Original damage/SP/CD/clock {name} {before-target.Hp}/{expected}");
                var pcm=wav.Data;int n=pcm.Length/2;
                Need(n==(peak?37044:34398)&&Sample(pcm,0)==0&&Sample(pcm,n-1)==0,"Original duration/zero endpoints");
                double total=0,late=0,late35=0;int max=0,delta=0,prev=0;
                for(int i=0;i<n;i++)
                {
                    int s=Sample(pcm,i);double e=(double)s*s;total+=e;
                    if(i>=8820)late+=e;if(i>=15435)late35+=e;
                    max=Math.Max(max,Math.Abs(s));delta=Math.Max(delta,Math.Abs(s-prev));prev=s;
                }
                if(baseline||name=="Leaping Whale")Need(late/total<.009&&late35/total<.001,"Old same short Water tail");
                else
                {
                    Need(max==22937&&delta<21000&&late/total>(name=="Flood Shark"?.15:.07)&&
                        late35/total>(name=="Flood Shark"?.055:.014),"Actual expanded stage-appropriate nonclipping water tail");
                }
                int after=target.Hp;float afterSp=energy,afterCd=extraCooldowns[12];
                ClearAudio();CastTechnique(12);Silent("recovery "+name);
                recovery=0;CastTechnique(12);Silent("actual cooldown "+name);
                Need(target.Hp==after&&Near(energy,afterSp)&&Near(extraCooldowns[12],afterCd),"Both rejections unchanged");
                await Settle(62);Silent("no added water playback after original cue");
                Need(target.Hp==after,"No delayed/double damage");
                GD.Print($"HARRIBEL WATER {(baseline?"OLD":"NEW")} {name} peak={peak} damage={expected} SP={afterSp:F1} CD={afterCd:F2} late20={late/total:F5} late35={late35/total:F5} delta={delta} resource={wav.GetInstanceId()}");
                cases++;
            }
            Need(cases==6,"Six actual school/stage finals");
            GD.Print("HARRIBEL WATER AUDIO COMPLETE four Harribel finals, two unchanged Whale finals, six openers and nine V, actual blocked/recovery/cooldown and no later damage");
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
