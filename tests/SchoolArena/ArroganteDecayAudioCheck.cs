using Godot;
using System.IO;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Adventure;

public partial class ArroganteDecayAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/arrogante-decay-audio-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Arrogante decay audio test");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckArroganteDecayAudio();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckArroganteDecayAudio()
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
            0=>"2057c4b9f0c76efe53188e30ce3fca4f2140d59e0a44770d743bfd4fceb10311",
            1=>"dc6d259af0640371f229f46917924165d8d2e9af92f4ed7e566b9ad1c0b38013",
            2=>"a30bc6e9858fa58c72376f632305efe15d92531cc7a52650899111d6373b7a63",
            3=>"456200c69f1058656fb7a98c31924273cad16ac4f8a14ea54a6ba7497c4d4629",
            4=>"f0f1a049c574fd3cc577309acaf510c490f642d786d8c5956a7aae8ffc540038",
            _=>"40aa4688d8819484ec0ba6af7dbded37a3335430ec9b10aee034b6569ddc0733"
        };
        string Finale(bool peak)=>baseline?Original(peak?5:4):peak?
            "fdba730d0116882fb3b5402f526679a26fa72448933ba6444a6277b9e1e44886":
            "333493bbfb4fb2bbfc4dd42341031c58035b85f0085c4d64fbbc27fc03fca0af";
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
            string file=ProjectSettings.GlobalizePath("user://arrogante-audio.json");
            File.WriteAllText(file,"{\"Route\":5,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Realm\":1,\"Cleared\":3,\"Remembered\":7,\"SurveyRank\":2}");
            var s=Journey.Load(file);s.StartTestRun();int i=Array.FindIndex(s.Schools,x=>x.Name=="Grey Breath");
            Need(i>=0&&s.Study(i)&&s.ReleaseUnlocked&&s.SegundaEtapa&&s.EquipTalent(Talent.None)&&
                s.PatrolIdentity.Side==Banner.None,"Actual eligible Grey Breath");
            return s;
        }
        try
        {
            Need(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Immutable V3");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;j=Profile();wardrobe=Wardrobe.Starter(5);Build();SetupNetwork();await Frames(4);
            int count=0;ulong[] resource=new ulong[2];
            foreach(bool peak in new[]{false,true})
            foreach(bool qualified in new[]{false,true})
            {
                j=Profile();Close();ResetFlow();ResetReiatsu();release=new();EndRegalia();Refit();
                time=20+count*20;life=MaxLife;energy=90;guard=false;ward=dodge=dash=recovery=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes){f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Hp=0;f.A.Root.Hide();}
                var main=foes[2];var ring=foes[3];var inner=foes[4];var outer=foes[1];
                Foe[] group=[main,ring,inner,outer];
                var origin=new Vector3(0,0,-10);
                float reach=qualified?4.1f:3.5f;
                Vector3[] Spots(Vector3 a)=>[origin+a*reach,origin+a.Rotated(Vector3.Up,Mathf.DegToRad(76))*reach,
                    origin+a.Rotated(Vector3.Up,Mathf.DegToRad(-76))*(reach-1.7f),
                    origin+a.Rotated(Vector3.Up,Mathf.DegToRad(120))*(reach+1.7f)];
                Vector3 axis=Enumerable.Range(0,16).Select(i=>Vector3.Forward.Rotated(Vector3.Up,i*Mathf.Tau/16))
                    .FirstOrDefault(a=>Spots(a).All(p=>ClearTownPath(origin,p)));
                Need(axis!=Vector3.Zero,"Actual open ring lane");
                void Place()
                {
                    var spots=Spots(axis);
                    for(int i=0;i<group.Length;i++){group[i].A.Pos=spots[i];group[i].Shove=Vector3.Zero;}
                }
                Place();
                foreach(var f in group){f.Hp=f.Max=hp;f.A.Root.Show();Need(!f.Heavyweight&&!f.ContractElite&&!Friendly(f)&&!Shielded(f),"Ordinary actual target");}
                // Open the trap on the real primary only. Re-enable other
                // actual recipients for the original Ring transaction later.
                ring.Hp=inner.Hp=outer.Hp=0;
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;focus=main;await Frames(2);await Settle(3);
                Need(body.IsOnFloor()&&!InFlight,"Actual grounded cast");
                var school=j.ActiveSchool!;Need(school.Name=="Grey Breath"&&school.Play.AreaFor(11)==Area.Fan&&school.Play.AreaFor(12)==Area.Ring,"Original Grey Breath repertoire");
                ClearAudio();CastTechnique(12);Silent("unreleased");
                Need(main.Hp==hp&&Near(energy,90)&&extraCooldowns[12]==0,"Denied unchanged");
                release.Land(true,false,false,false);ClearAudio();ActivateRelease();Hear(Original(2),-7,"original activation");
                if(peak){ClearAudio();ActivateRelease();Hear(Original(3),-7,"original advanced activation");}
                Need(Released&&release.Segunda==peak,"Actual accepted stage");
                player.AdvanceRelease(1);await Frames(2);energy=90;
                var art=j.TechniqueFor(12,release.Segunda);
                Need(art.Range==6&&art.Cost==25&&art.Cooldown==6,"Original authored finale range/SP/CD");
                ClearAudio();energy=art.Cost-1;CastTechnique(12);Silent("low SP");
                Need(main.Hp==hp&&energy==art.Cost-1&&extraCooldowns[12]==0,"Denied energy unchanged");
                energy=90;main.A.Pos=origin+axis*(art.Range+4);CastTechnique(12);Silent("too far");
                Need(main.Hp==hp&&Near(energy,90)&&extraCooldowns[12]==0,"Denied reach unchanged");
                Place();focus=main;
                var opener=j.TechniqueFor(11,release.Segunda);float remaining=release.Remaining;
                CastTechnique(11);Hear(Original(peak?1:0),-7,"original actual Slow Breath");
                Need(main.Hp<hp&&Near(energy,90-opener.Cost)&&Near(extraCooldowns[11],opener.Cooldown)&&
                    Near(remaining,release.Remaining)&&sequence.Marked(main,time),"Actual original trap open");
                await Settle(qualified?97:64); // real elapsed trap window, .98s old visual already retired
                if(!qualified)ClearSetup();
                ring.Hp=inner.Hp=outer.Hp=hp;Place();focus=main;
                Need(SchoolSplash(Area.Ring,body.Position,main,art.Range).SetEquals(new[]{ring}),
                    "Exact Ring admitted another same-range target, rejects inner/outer");
                bool focused=CurrentPlay?.Trick==Adventure.Trick.Focus&&body.Position.DistanceTo(playOrigin)<=2;
                Need(focused==qualified,"Actual stationary Focus setup parity");
                float sp=energy;remaining=release.Remaining;
                var cast=new SchoolCast(time,body.Position.DistanceTo(main.A.Pos),InFlight,ward>0,
                    life/MaxLife,(float)main.Hp/main.Max,sp-art.Cost,j.Stats);
                Need(sequence.Qualifies(school,main,cast)==qualified,"Actual elapsed and qualified Trap or cleared setup");
                int raw=j.Stats.Damage(SchoolSequence.Damage(school,12,j.Power,cast,qualified?school.Bonus:0),
                    j.AttackStat(school.Stat,Released,release.Segunda));
                int primary=j.FactionStrike((int)art.Shape,raw,false);
                int splash=j.FactionStrike((int)art.Shape,SchoolPlay.Splash(Area.Ring,art,raw,1),false);
                int[] before=group.Select(f=>f.Hp).ToArray();
                var existing=worldActors.GetChildren().OfType<MeshInstance3D>().Select(m=>m.GetInstanceId()).ToHashSet();
                float beforeCore=cooldown[1];
                ClearAudio();CastTechnique(12);
                var wav=Hear(Finale(peak),-5.5f,"actual admitted Ash of Ages");
                int index=peak?1:0;
                if(resource[index]!=0)Need(resource[index]==wav.GetInstanceId(),"Same prewarmed stage for actual both ranges");
                else resource[index]=wav.GetInstanceId();
                Need(before[0]-main.Hp==primary&&before[1]-ring.Hp==splash&&inner.Hp==before[2]&&outer.Hp==before[3]&&
                    Near(energy,Mathf.Min(100,sp-art.Cost+(focused?12:0)))&&Near(extraCooldowns[12],art.Cooldown)&&Near(recovery,.28f)&&Near(remaining,release.Remaining)&&
                    Near(cooldown[1],qualified?Mathf.Max(0,beforeCore-1.5f):beforeCore),
                    $"Unchanged primary/Ring splash/SP/CD/clock {before[0]-main.Hp}/{primary}, {before[1]-ring.Hp}/{splash}");
                var cue=worldActors.GetChildren().OfType<MeshInstance3D>().Single(m=>!existing.Contains(m.GetInstanceId())&&
                    m.Name.ToString().StartsWith("ArrancarSignature_GreyBreath",StringComparison.Ordinal));
                Need(cue.Mesh!=null&&cue.Mesh.GetSurfaceCount()==1&&cue.MaterialOverride is ShaderMaterial mat&&
                    Near(mat.GetShaderParameter("phase").AsSingle(),0),"One original actual Ash mesh");
                using(var data=cue.Mesh!.SurfaceGetArrays(0))
                {
                    var uv=data[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                    Need(uv.Count(v=>Near(v.X,.14f)&&Near(v.Y,.82f))==45&&
                        uv.Any(v=>Near(v.X,.05f)&&Near(v.Y,.82f)),"Actual fifteen ash flakes born phase .14 and real floor Ring");
                }
                byte[] pcm=wav.Data;int n=pcm.Length/2;
                Need(n==(peak?38367:35721)&&Sample(pcm,0)==0&&Sample(pcm,n-1)==0,"Original .81/.87s duration/endpoints");
                double total=0,late=0,late35=0;int max=0,delta=0,prev=0;
                for(int i=0;i<n;i++){int s=Sample(pcm,i);double e=(double)s*s;total+=e;if(i>=8820)late+=e;
                    if(i>=15435)late35+=e;max=Math.Max(max,Math.Abs(s));delta=Math.Max(delta,Math.Abs(s-prev));prev=s;}
                if(baseline)Need(late/total<.009&&late35/total<.001,"Original cue expires before ash flaking");
                else Need(max==22937&&delta<20000&&late/total>.175&&late35/total>.09,"New sustained original erosion texture with bounded transient");
                int[] after=group.Select(f=>f.Hp).ToArray();float afterSp=energy,afterCd=extraCooldowns[12];
                ClearAudio();CastTechnique(12);Silent("recovery");recovery=0;CastTechnique(12);Silent("cooldown");
                Need(group.Select(f=>f.Hp).SequenceEqual(after)&&Near(energy,afterSp)&&Near(extraCooldowns[12],afterCd),"Denied unchanged");
                await Settle(70);Silent("no delayed ash audio");
                Need(!GodotObject.IsInstanceValid(cue)&&group.Select(f=>f.Hp).SequenceEqual(after),"Original retirement with no delayed damage");
                GD.Print($"ARROGANTE DECAY {(baseline?"OLD":"NEW")} peak={peak} qualified={qualified} damage={primary}/{splash}, SP={afterSp:F1}, CD={afterCd:F2}, late20={late/total:F6}, late35={late35/total:F6}, delta={delta}");
                count++;
            }
            Need(count==4&&resource.All(r=>r!=0),"Four actual stage and trap cases");
            GD.Print("ARROGANTE DECAY AUDIO COMPLETE 4 actual finals / 8 accepted contacts, original Ring and excludes, both prewarmed, unchanged Slow Breath and V, denied and no later damage");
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
