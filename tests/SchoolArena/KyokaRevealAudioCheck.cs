using Godot;
using System.IO;
using System.Buffers.Binary;
using System.Security.Cryptography;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

// Actual local V, real accepted Mirror attacks, real expiry and late
// presentation hydration (no new local V). Test-only independent profile.
public partial class KyokaRevealAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/kyoka-reveal-audio-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Kyoka reveal audio profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckKyokaRevealAudio();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckKyokaRevealAudio()
    {
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        const float dt=1f/60f;
        const string oldShikai="30aa3a91394746effbcc4669b6afa5577ac7dd66a90ae24ae4fe73111277132f";
        const string newShikai="b1d633f2e5448fd08a9cb89ed2788d5642eb8c76e090581afa87b2ef8d4bba2a";
        int exitCode=0;
        Actor? replica=null;
        static void Need(bool pass,string label){if(!pass)throw new InvalidOperationException(label);}
        static string Sha(byte[] pcm)=>Convert.ToHexString(SHA256.HashData(pcm)).ToLowerInvariant();
        static int Sample(byte[] pcm,int i)=>BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(2*i,2));
        static double Power(byte[] pcm,int start,int end)
        {
            double sum=0;for(int i=start;i<end;i++){double x=Sample(pcm,i)/32768d;sum+=x*x;}
            return sum;
        }
        AudioStreamPlayer[] Pool()=>audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
        void ClearAudio(){foreach(var p in Pool()){p.Stop();p.Stream=null;}}
        void Silent(string label)=>Need(Pool().All(p=>p.Stream==null),"No new audio "+label);
        AudioStreamPlayer Hear(string hash,float gain,string label,float pitch=1)
        {
            var pool=Pool();var active=pool.Where(p=>p.Stream!=null).ToArray();
            Need(pool.Length==8&&active.Length==1,"Single actual audio owner "+label);
            var p=active[0];
            Need(p.Stream is AudioStreamWav wav&&wav.MixRate==44100&&!wav.Stereo&&
                wav.Format==AudioStreamWav.FormatEnum.Format16Bits&&Sha(wav.Data)==hash&&
                Mathf.IsEqualApprox(p.PitchScale,pitch)&&Mathf.IsEqualApprox(p.VolumeDb,gain),
                "Actual exact native PCM and mix "+label);
            return p;
        }
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task PoseTicks(int n)
        {
            for(int i=0;i<n;i++)
            {
                await Frames(1);time+=dt;
                recovery=Mathf.Max(0,recovery-dt);
                TickRelease(dt);
                player.Pose(time,dt,false);
            }
        }
        try
        {
            Need(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Exact immutable V3 bank");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string file=ProjectSettings.GlobalizePath("user://kyoka-reveal-audio.json");
            File.WriteAllText(file,"""
                {"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,
                 "SurveyRank":2,"Remembered":7,"BladeQuestStarted":true,"BladeProofs":7,"BladePact":true,"BellflowerRank":3}
                """);
            j=Journey.Load(file);j.StartTestRun();
            int index=Array.FindIndex(j.Schools,s=>s.Name=="Still Mirror");
            Need(index>=0&&j.Study(index)&&j.ShikaiUnlocked&&j.BankaiUnlocked&&!j.OpeningActive&&
                j.PatrolIdentity.Side==Banner.None,"Actual eligible neutral profile");
            wardrobe=Wardrobe.Starter(1);Build();SetupNetwork();await Frames(4);
            var target=foes.Single(f=>f.WorldId==4);
            foreach(var f in foes){f.Recover();ClearWarning(f);f.Delay=999;f.Hp=0;f.A.Root.Hide();}
            var origin=new Vector3(0,0,-10);
            Vector3 axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                ClearTownPath(origin-a*6,origin+a*4));
            Need(axis!=Vector3.Zero,"Actual open Mirror cast corridor");
            body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
            time=20;energy=37;life=MaxLife;guard=false;dodge=dash=ward=recovery=0;
            Array.Clear(cooldown);Array.Clear(extraCooldowns);release=new();

            ClearAudio();ActivateRelease();Silent("uncharged blocked first V");
            Need(!Released&&energy==37,"Blocked V unchanged");
            release.Land(true,false,false,false);
            ClearAudio();ActivateRelease();
            var owner=Hear(baseline?oldShikai:newShikai,-7,"actual Shikai reveal");
            var first=(AudioStreamWav)owner.Stream!;
            byte[] pcm=first.Data;int count=pcm.Length/2;
            Need(count==34398&&Sample(pcm,0)==0&&Sample(pcm,count-1)==0,"Original .78s mono duration/endpoints");
            double total=Power(pcm,0,count),early=Power(pcm,0,7497)/total,late=Power(pcm,23373,count)/total;
            int peakAt=Enumerable.Range(0,count).MaxBy(i=>Math.Abs(Sample(pcm,i)));
            int peak=Math.Abs(Sample(pcm,peakAt));
            int maxDelta=Enumerable.Range(1,count-1).Max(i=>Math.Abs(Sample(pcm,i)-Sample(pcm,i-1)));
            double rms=20*Math.Log10(Math.Sqrt(total/count));
            if(baseline)Need(early>.65&&late<.001&&peakAt<7497,"Demonstrate original premature spectral reveal");
            else Need(early<.35&&late>.035&&peakAt>=7497&&peakAt<11025&&peak<=22937&&
                maxDelta<19116&&Math.Abs(rms-(-19.863538))<1,
                "Real fracture after visible onset, bounded tail/peak/RMS and transient");
            Need(Released&&!release.Bankai&&release.Remaining==ReleaseState.Duration&&energy==100&&
                player.RegaliaFx is {Stage:Manifestation.Shikai,Ending:false}&&foes.All(f=>f.Hp==0),
                "Actual Shikai accepted, unchanged clock/SP and no damage");
            var shikai=CurrentVisual;ulong firstId=first.GetInstanceId();
            // Same actual committed cue protected by the existing pool.
            for(int i=0;i<12;i++)audio.Play(AnimeSfxKind.SwordSlash,1,-12);
            Need(owner.Stream==first&&owner.Playing&&Pool().Count(p=>p.Stream==first)==1,
                "Existing protected reveal survives ordinary cue churn");
            ClearAudio();
            var socket=player.Rig.WeaponSocket;
            var steel=socket.GetNode<MeshInstance3D>("SpiritEdge/Canon_Kyoka_Suigetsu");
            var shards=Enumerable.Range(0,12).Select(i=>player.Root.GetNode<MeshInstance3D>(
                $"Manifestation/Canon_Kyoka_Veil_{i:D2}")).ToArray();
            await PoseTicks(5);
            Need(shards.All(s=>!s.Visible),"Actual reflected image hidden before .17");
            await PoseTicks(10);
            Need(shards.All(s=>s.IsVisibleInTree())&&steel.IsVisibleInTree(),"Actual glass reflection, intact sword during reveal");
            var initial=shards.Select(s=>steel.ToLocal(s.GlobalPosition)).ToArray();
            await PoseTicks(14);
            var spread=shards.Select(s=>steel.ToLocal(s.GlobalPosition)).ToArray();
            Need(spread.Zip(initial,(a,b)=>a.DistanceTo(b)).All(d=>d>.22f),"Actual shard dispersal after .25");
            await PoseTicks(22);
            Need(shards.All(s=>!s.Visible)&&steel.IsVisibleInTree(),"Actual reveal retires, intact sword");
            Silent("no additional fracture audio on reveal ticks");
            GD.Print($"KYOKA REVEAL {(baseline?"OLD":"NEW")} peakAt={peakAt/44100f:F3}s earlyEnergy={early:F4} late={late:F4} RMS={rms:F2} maxDelta={maxDelta}");

            void ActualAttack(int id,bool peakStage)
            {
                // Same genuinely admitted native school attack, not a
                // direct audio helper. Reset only isolated trial setup.
                ResetFlow();guard=false;dodge=dash=ward=recovery=0;energy=100;
                Array.Clear(extraCooldowns);body.Position=origin;body.Velocity=Vector3.Zero;
                body.ResetPhysicsInterpolation();target.Recover();ClearWarning(target);
                target.A.Pos=origin+axis*3.5f;target.Max=target.Hp=100000;target.Delay=999;target.A.Root.Show();
                focus=target;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                Need(!Friendly(target)&&FieldCastActor(target)&&ClearTownPath(body.Position,target.A.Pos),"Actual eligible Mirror target");
                var art=j.TechniqueFor(id);float remaining=release.Remaining;
                ClearAudio();CastTechnique(id);
                Need(target.Hp<100000&&energy==100-art.Cost&&extraCooldowns[id]==art.Cooldown&&release.Remaining==remaining,
                    "Actual unchanged accepted Mirror attack damage/cost/cooldown "+id);
                string hash=(peakStage,id) switch
                {
                    (false,11)=>"89c0be9e0df0e872f9a634ef696be555f14072eeadc59381a4ea827e8e4a112c",
                    (false,12)=>"f1f045c5510ecb63831e633a872ee27225f442bc463ab732af865fac2757f381",
                    (true,11)=>"48a49fadca00b26bf15cdeca6d9378ee8d6d6884ce359ef0213b4c15362f6558",
                    _=>"fc2a8d798e43ead2f1369f23ed9982fb50eff4817cde714e379fe6be64072a70"
                };
                Hear(hash,id==11?-7:-5,"unchanged actual Mirror attack "+id+" peak="+peakStage);
                GD.Print($"KYOKA ATTACK peak={peakStage} id={id} damage={100000-target.Hp} cost={art.Cost} cd={extraCooldowns[id]:F2}");
                ClearAudio();target.Hp=0;target.A.Root.Hide();ResetFlow();
            }
            ActualAttack(11,false);ActualAttack(12,false);
            energy=37;ClearAudio();ActivateRelease();
            Hear("b1d49b1a3a9bafbb4e4d2b040c35f2fb96ec2dbcd62ecdf14ca5b58e7e7112dd",-7,"unchanged actual fan Bankai");
            Need(Released&&release.Bankai&&energy==100&&release.Remaining==ReleaseState.Duration&&
                player.RegaliaFx is {Stage:Manifestation.Bankai,Ending:false}&&
                ReleaseTitles.StageTitle(CurrentVisual,Manifestation.Bankai).Contains("fan concept")&&
                !player.Root.HasNode("Manifestation/Canon_Kyoka_Veil_00"),"Actual separate fan stage, no invented canon reveal");
            ClearAudio();energy=41;ActivateRelease();Silent("blocked third V");
            Need(release.Bankai&&release.Remaining==ReleaseState.Duration&&energy==41,"Rejected third V preserves clock and SP");
            ActualAttack(11,true);ActualAttack(12,true);

            async Task Fold()
            {
                ClearAudio();float remaining=release.Remaining;time+=remaining+.02f;TickRelease(remaining+.02f);
                Hear("bfa1e9b884564ecec133e8c9c6a4b75f874f5a494cba56734ba2d5d330e7bd8c",-13,"original actual expiry cue",.67f);
                Need(!Released,"Actual release expires");
                ClearAudio();await PoseTicks(65);
                Need(player.RegaliaFx==null&&!player.Root.HasNode("Manifestation"),"Actual expiry cleanup");
                Silent("no expiry replay");
            }
            await Fold();

            // Same hydration path as the remote visual snapshot: age is
            // already eight seconds, without a local accepted V.
            ClearAudio();replica=new Actor(worldActors,1,"Late Kyoka",look:Look.Default(1));
            replica.WearRelease(shikai,8);replica.AdvanceRelease(dt);replica.Pose(time,dt,false);
            var oldVeil=replica.Root.GetNode<MeshInstance3D>("Manifestation/Canon_Kyoka_Veil_00");
            Need(!oldVeil.Visible,"Late presentation does not replay reflection");
            Silent("late snapshot does not emit local activation");
            replica.Root.QueueFree();replica=null;await Frames(2);
            release.Land(true,false,false,false);energy=37;ClearAudio();ActivateRelease();
            var reused=Hear(baseline?oldShikai:newShikai,-7,"real repeated Shikai V after fold");
            Need(reused.Stream!.GetInstanceId()==firstId&&Released&&!release.Bankai&&release.Remaining==ReleaseState.Duration&&energy==100,
                "Same prewarmed actual release resource reused");
            await Fold();
            GD.Print("KYOKA REVEAL AUDIO COMPLETE actual blocked/admitted two Shikai, both stages/4 attacks, two folds, late visual and protected owner");
        }
        catch(Exception ex){GD.PushError(ex.ToString());exitCode=1;}
        finally
        {
            if(replica!=null&&GodotObject.IsInstanceValid(replica.Root))replica.Root.QueueFree();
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
