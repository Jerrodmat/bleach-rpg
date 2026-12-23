using Godot;
using System.IO;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Adventure;

public partial class NozarashiCleaverAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/nozarashi-cleaver-audio-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Nozarashi audio test");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckNozarashiCleaverAudio();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckNozarashiCleaverAudio()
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
            0=>"d4aa6ce651ad3ac6f8a84c9f1ae1dfcfbd258770f67cf36ea7b33f71b0a312fa",
            1=>"5983a6da21eae64478ae315824437f9776a1adbc5148637a7ebcd7c6b1b7f7ba",
            2=>"d4b0b5770b3fe3029c98a9f9cec4355f5db334f80d8be42bcdff5e68c8bcea47",
            3=>"d375a38007a0a59997c3eeb7f29457404bc06c6e44ba6121f671f0e62663cb39",
            4=>"d59434f0b9560319ffa969304b6ffd05e8405cddb95e594be4852e450f502bce",
            _=>"2542d0a7e4163597283c4069c4114cc9b63f3061c73f2b85eb1cb36425f37fda"
        };
        string Finale(bool peak)=>baseline?Original(peak?5:4):peak?
            "c52d95da3dcc6c78e689f60f8136c497f8c5493953ebe7c4c104f5fa9a17d714":
            "0167e8249d04a3f66e672ce3af7607c66c3f70db846a2f8be86c671f73b88e54";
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
        Journey Profile()
        {
            string file=ProjectSettings.GlobalizePath("user://nozarashi-audio.json");
            File.WriteAllText(file,"""
                {"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,
                 "SurveyRank":2,"Remembered":7,"BladeQuestStarted":true,"BladeProofs":7,"BladePact":true,"BellflowerRank":3}
                """);
            var s=Journey.Load(file);s.StartTestRun();int i=Array.FindIndex(s.Schools,x=>x.Name=="Wild Cleaver");
            Need(i>=0&&s.Study(i)&&s.ShikaiUnlocked&&s.BankaiUnlocked&&!s.OpeningActive&&s.EquipTalent(Talent.None)&&
                s.PatrolIdentity.Side==Banner.None,"Actual eligible Nozarashi");
            return s;
        }
        try
        {
            Need(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Immutable V3");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;j=Profile();wardrobe=Wardrobe.Starter(1);Build();SetupNetwork();await Frames(4);
            int count=0;ulong[] resource=new ulong[2];
            foreach(bool peak in new[]{false,true})
            foreach(bool qualified in new[]{false,true})
            {
                j=Profile();Close();ResetFlow();ResetReiatsu();release=new();EndRegalia();Refit();
                time=20+count*20;life=MaxLife-30;energy=90;guard=false;ward=dodge=dash=recovery=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes){f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Hp=0;f.A.Root.Hide();}
                var main=foes[2];var line=foes[3];var outside=foes[4];
                Foe[] group=[main,line,outside];var origin=new Vector3(0,0,-10);
                Vector3[] Spots(Vector3 a)
                {
                    var side=a.Cross(Vector3.Up);
                    return [origin+a*3.5f,origin+a*5+side*.55f,origin+a*3.5f-side*1.7f];
                }
                Vector3 axis=Enumerable.Range(0,16).Select(i=>Vector3.Forward.Rotated(Vector3.Up,i*Mathf.Tau/16))
                    .FirstOrDefault(a=>Spots(a).All(p=>ClearTownPath(origin,p)));
                Need(axis!=Vector3.Zero,"Actual open cleaver lane");
                void Place(){var spots=Spots(axis);for(int i=0;i<group.Length;i++){group[i].A.Pos=spots[i];group[i].Shove=Vector3.Zero;}}
                Place();
                foreach(var f in group){f.Hp=f.Max=hp;f.A.Root.Show();Need(!f.Heavyweight&&!f.ContractElite&&!Friendly(f)&&!Shielded(f),"Actual ordinary target");}
                main.Hp=qualified?hp*45/100:hp;line.Hp=outside.Hp=0;
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;focus=main;await Frames(2);await Settle(3);
                Need(body.IsOnFloor()&&!InFlight,"Actual grounded cast");
                var school=j.ActiveSchool!;Need(school.Name=="Wild Cleaver"&&school.Play.AreaFor(11)==Area.Point&&school.Play.AreaFor(12)==Area.Line,"Actual Nozarashi repertoire");
                int initial=main.Hp;float initialLife=life;
                ClearAudio();CastTechnique(12);Silent("unreleased");Need(main.Hp==initial&&Near(energy,90)&&extraCooldowns[12]==0,"Denied unchanged");
                release.Land(true,false,false,false);ClearAudio();ActivateRelease();Hear(Original(2),-7,"original Shikai activation");
                if(peak){ClearAudio();ActivateRelease();Hear(Original(3),-7,"original canonical unnamed Bankai activation");}
                Need(Released&&release.Bankai==peak,"Actual accepted stage");
                player.AdvanceRelease(1);await Frames(2);energy=90;
                var art=j.TechniqueFor(12);Need(art.Range==6&&art.Cost==26&&art.Cooldown==7&&school.Finale.Heal==0&&art.Heal==0,"Original finale costs/range");
                main.Hp=0;focus=null;ClearAudio();CastTechnique(12);Silent("absent actual target");
                Need(Near(energy,90)&&extraCooldowns[12]==0&&Near(life,initialLife),"Absent target unchanged");
                main.Hp=initial;focus=main;
                ClearAudio();energy=art.Cost-1;CastTechnique(12);Silent("low SP");
                Need(main.Hp==initial&&energy==art.Cost-1&&extraCooldowns[12]==0,"Denied energy unchanged");
                energy=90;main.A.Pos=origin+axis*(art.Range+4);CastTechnique(12);Silent("too far");
                Need(main.Hp==initial&&Near(energy,90)&&extraCooldowns[12]==0,"Denied reach unchanged");
                Place();focus=main;
                var opener=j.TechniqueFor(11);float remaining=release.Remaining;
                CastTechnique(11);Hear(Original(peak?1:0),-8,"original actual Rough Hew");
                Need(main.Hp<initial&&Near(energy,90-opener.Cost)&&Near(extraCooldowns[11],opener.Cooldown)&&
                    Near(remaining,release.Remaining)&&sequence.Marked(main,time),"Actual original Reap pair opened");
                await Settle(48);
                line.Hp=outside.Hp=hp;Place();focus=main;
                Need(SchoolSplash(Area.Line,body.Position,main,art.Range).SetEquals(new[]{line}),"Exact actual Line one collateral/excludes outside");
                float sp=energy,beforeLife=life;remaining=release.Remaining;
                var cast=new SchoolCast(time,body.Position.DistanceTo(main.A.Pos),InFlight,ward>0,
                    life/MaxLife,(float)main.Hp/main.Max,sp-art.Cost,j.Stats);
                Need(sequence.Qualifies(school,main,cast)==qualified,"Actual low-HP Reap or healthy target");
                int raw=j.Stats.Damage(SchoolSequence.Damage(school,12,j.Power,cast,qualified?school.Bonus:0),
                    j.AttackStat(school.Stat,Released,release.Segunda));
                if(peak)raw+=release.BankaiBonus(raw);
                int primary=j.FactionStrike((int)art.Shape,raw,false);
                int splash=j.FactionStrike((int)art.Shape,SchoolPlay.Splash(Area.Line,art,raw,1),false);
                int[] before=group.Select(f=>f.Hp).ToArray();
                var existing=worldActors.GetChildren().OfType<MeshInstance3D>().Select(m=>m.GetInstanceId()).ToHashSet();
                ClearAudio();CastTechnique(12);
                var wav=Hear(Finale(peak),-5.5f,"actual Heaven Split");
                int index=peak?1:0;
                if(resource[index]!=0)Need(resource[index]==wav.GetInstanceId(),"Same stage prewarm qualified or not");else resource[index]=wav.GetInstanceId();
                Need(before[0]-main.Hp==primary&&before[1]-line.Hp==splash&&outside.Hp==before[2]&&
                    Near(energy,sp-art.Cost)&&Near(life,Mathf.Min(MaxLife,beforeLife+(qualified?school.Payoff.Heal:0)))&&
                    Near(extraCooldowns[12],art.Cooldown)&&Near(recovery,.28f)&&Near(remaining,release.Remaining),
                    $"Actual primary/Line/SP/heal/CD/clock {before[0]-main.Hp}/{primary}, {before[1]-line.Hp}/{splash}, SP{energy}, HP{life-beforeLife}");
                var effects=worldActors.GetChildren().OfType<MeshInstance3D>().Where(m=>!existing.Contains(m.GetInstanceId())&&
                    m.Name.ToString().StartsWith("ZanSecondaryFx",StringComparison.Ordinal)).ToArray();
                Need(effects.Length==2,"Exactly two original heavy fracture visual meshes");
                int fragments=0,ground=0;
                foreach(var cue in effects)
                {
                    Need(cue.Mesh!=null&&cue.Mesh.GetSurfaceCount()==1&&cue.MaterialOverride is ShaderMaterial mat&&
                        Near(mat.GetShaderParameter("phase").AsSingle(),0),"Actual native phase0");
                    using var d=cue.Mesh!.SurfaceGetArrays(0);var uv=d[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                    fragments+=uv.Count(v=>v.X>=.158f&&v.X<=.262f&&Near(v.Y,.92f));
                    ground+=uv.Count(v=>Near(v.X,.14f)&&Near(v.Y,.87f));
                }
                Need(fragments==72&&ground==(peak?108:60),"Actual 12 staggered fracture ribbons and ground cracks");
                byte[] pcm=wav.Data;int n=pcm.Length/2;
                Need(n==(peak?21609:27783)&&Sample(pcm,0)==0&&Sample(pcm,n-1)==0,"Original .49/.63s durations/endpoints");
                double total=0,late=0,late35=0;int max=0,delta=0,prev=0;
                for(int i=0;i<n;i++){int s=Sample(pcm,i);double e=(double)s*s;total+=e;if(i>=8820)late+=e;
                    if(i>=15435)late35+=e;max=Math.Max(max,Math.Abs(s));delta=Math.Max(delta,Math.Abs(s-prev));prev=s;}
                if(baseline)Need(late/total<.001,"Original Bone energy expires before fracture dust");
                else Need(max==22937&&delta<18000&&late/total>(peak?.07:.05)&&late35/total>(peak?.008:.015),"Original distinct tail and bounded transients");
                int[] after=group.Select(f=>f.Hp).ToArray();float afterSp=energy,afterCd=extraCooldowns[12],afterLife=life;
                ClearAudio();CastTechnique(12);Silent("recovery");recovery=0;CastTechnique(12);Silent("cooldown");
                Need(group.Select(f=>f.Hp).SequenceEqual(after)&&Near(energy,afterSp)&&Near(extraCooldowns[12],afterCd)&&Near(life,afterLife),"Denied unchanged");
                await Settle(60);Silent("no delayed rubble audio");
                Need(effects.All(e=>!GodotObject.IsInstanceValid(e))&&group.Select(f=>f.Hp).SequenceEqual(after)&&Near(life,afterLife),"Original retirement/no delayed damage or heal");
                GD.Print($"NOZARASHI {(baseline?"OLD":"NEW")} peak={peak} qualified={qualified} damage={primary}/{splash}, SP={afterSp:F1}, CD={afterCd:F2}, heal={afterLife-beforeLife:F1}, late20={late/total:F6}, late35={late35/total:F6}, delta={delta}");
                count++;
            }
            Need(count==4&&resource.All(r=>r!=0),"Four actual cases");
            GD.Print("NOZARASHI AUDIO COMPLETE 4 real stage finals / 8 contacts, original Line/Reap, exact unchanged cast/activation controls and two prewarms");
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
