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
        bool missingAsset=OS.GetCmdlineUserArgs().Contains("kyoka-missing-asset-probe");
        bool expectedWater=KyokaWaterMirrorArt.Enabled&&!missingAsset;
        ulong firstWaterMesh=0,firstWaterMaterial=0;
        string Mode()=>expectedWater?"CANDIDATE":missingAsset?"MISSING_FALLBACK":"CONTROL";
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
        HashSet<ulong> FxBefore()=>worldActors.GetChildren().OfType<MeshInstance3D>().Select(m=>m.GetInstanceId()).ToHashSet();
        MeshInstance3D[] FxAfter(HashSet<ulong> before)=>worldActors.GetChildren().OfType<MeshInstance3D>()
            .Where(m=>!before.Contains(m.GetInstanceId())&&m.MaterialOverride is ShaderMaterial sh&&sh.Shader.Code.Contains("uniform float phase")).ToArray();
        bool Water(MeshInstance3D m)=>m.Name.ToString().StartsWith("Canon_Kyoka_WaterMirror");
        int PhysicsNodes()=>worldActors.FindChildren("*","CollisionObject3D",true,false).Count+
            worldActors.FindChildren("*","CollisionShape3D",true,false).Count;
        static float[] Vec(Vector3 v)=>[v.X,v.Y,v.Z];
        static float[] Ink(Color c)=>[c.R,c.G,c.B,c.A];
        static object Xf(Transform3D t)=>new{origin=Vec(t.Origin),basis=new[]{Vec(t.Basis.X),Vec(t.Basis.Y),Vec(t.Basis.Z)}};
        static object FxArrays(MeshInstance3D m)
        {
            Need(m.Mesh!=null&&m.Mesh.GetSurfaceCount()==1&&m.MaterialOverride is ShaderMaterial,"Actual finite visual mesh");
            using var a=m.Mesh!.SurfaceGetArrays(0);
            var pos=a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var colors=a[(int)Mesh.ArrayType.Color].AsColorArray();
            var uv=a[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var uv2=a[(int)Mesh.ArrayType.TexUV2];
            return new{world=Xf(m.GlobalTransform),vertices=pos.Select(Vec).ToArray(),colors=colors.Select(Ink).ToArray(),
                uv=uv.Select(v=>new[]{v.X,v.Y}).ToArray(),
                uv2=uv2.VariantType==Variant.Type.PackedVector2Array?uv2.AsVector2Array().Select(v=>new[]{v.X,v.Y}).ToArray():Array.Empty<float[]>(),
                shader=((ShaderMaterial)m.MaterialOverride!).Shader.Code};
        }
        string FxHash(MeshInstance3D[] fx)=>Sha(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(fx.Select(FxArrays).ToArray()));
        void LogFx(string label,MeshInstance3D[] fx,int physicsBefore)
        {
            Need(PhysicsNodes()==physicsBefore,"Same physics ownership "+label);
            Need(fx.All(m=>m.GetChildCount()==0&&m.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off),"Presentation-only direct mesh children "+label);
            int verts=fx.Sum(m=>m.Mesh!.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length);
            GD.Print($"KYOKA_WATER_FX {label} mode={Mode()} nodes={fx.Length} water={fx.Count(Water)} vertices={verts} hash={FxHash(fx)} physics={PhysicsNodes()}");
        }
        void State(string label)
        {
            string pcm=string.Join(",",Pool().Where(p=>p.Stream is AudioStreamWav).Select(p=>Sha(((AudioStreamWav)p.Stream!).Data)));
            string hp=string.Join(",",foes.Select(f=>f.Hp));
            string cds=string.Join(",",cooldown.Select(v=>v.ToString("R",System.Globalization.CultureInfo.InvariantCulture)));
            string extras=string.Join(",",extraCooldowns.Select(v=>v.ToString("R",System.Globalization.CultureInfo.InvariantCulture)));
            GD.Print($"KYOKA_WATER_STATE {label} released={Released} bankai={release.Bankai} remaining={release.Remaining:R} energy={energy:R} life={life:R} ward={ward:R} hp={hp} cooldown={cds} extra={extras} audio={pcm}");
        }
        void VisualCapture(string label,MeshInstance3D[] fx)
        {
            string path=Path.Combine(ProjectSettings.GlobalizePath("user://"),label+"-native-visual.json");
            var cameraPose=Xf(camera.GlobalTransform);
            File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(new{schema="actual-native-kyoka-water-v122",mode=Mode(),label,
                worldOrigin=Vec(body.Position),camera=cameraPose,fx=fx.Select(FxArrays).ToArray()}));
        }
        static float Smooth(float a,float b,float v)
        {
            float q=Mathf.Clamp((v-a)/Mathf.Max(.00001f,b-a),0,1);return q*q*(3-2*q);
        }
        void VerifyNativeWater(MeshInstance3D m,bool repeated)
        {
            Need(Sha(Godot.FileAccess.GetFileAsBytes("res://models/kyoka-water-mirror/KyokaWaterMirrorField.res"))==
              "96a5a2fd4fa4c0b2721b88a877ab85550c6cdfcdbf9947ed35c737c370077269","Exact private native candidate resource");
            var material=(ShaderMaterial)m.MaterialOverride!;
            Need(material.Shader.ResourcePath=="res://shaders/kyoka_water_mirror.gdshader"&&Mathf.IsEqualApprox(material.GetShaderParameter("phase").AsSingle(),0),"Actual phase-0 reveal shader");
            Need(m.GetChildCount()==0&&m.ExtraCullMargin==.75f&&m.GlobalPosition.IsEqualApprox(body.Position)&&
                m.GlobalTransform.Basis.Determinant()>.99f,"Actual no collider, proper basis, exact admitted origin");
            if(repeated)Need(m.Mesh!.GetInstanceId()==firstWaterMesh&&material.GetInstanceId()!=firstWaterMaterial,"Same immutable mesh, independent material lease");
            else{firstWaterMesh=m.Mesh!.GetInstanceId();firstWaterMaterial=material.GetInstanceId();}
            using var a=m.Mesh!.SurfaceGetArrays(0);
            var vs=a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var colors=a[(int)Mesh.ArrayType.Color].AsColorArray();
            var times=a[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var tags=a[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
            Need(vs.Length==1440&&colors.Length==1440&&times.Length==1440&&tags.Length==1440,"Actual 480 tris/complete color/timing/role arrays");
            float maxRadius=0,maxHeight=0,minHeight=100,lastVisible=0;
            for(int tick=0;tick<=180;tick++)
            {
                float phase=tick/180f;float fracture=Smooth(.189f,.78f,phase),water=Smooth(.02f,.62f,phase);
                for(int i=0;i<vs.Length;i++)
                {
                    var p=vs[i];float role=tags[i].X,angle=tags[i].Y;
                    float age=Mathf.Clamp((phase-times[i].X)/Mathf.Max(.025f,times[i].Y-times[i].X),0,1);
                    float fade=Smooth(0,role<.5f?.09f:.055f,age)*(1-Smooth(role<.5f?.43f:.37f,1,age));
                    float alpha=colors[i].A*fade;
                    if(tick==0||tick==180)Need(alpha==0,"Shader math at phase endpoints alpha zero");
                    if(alpha<=.01f)continue;
                    if(role<.5f)
                    {
                        p.X*=1+.5f*water;p.Z*=1+.5f*water;
                        p.Y+=.009f*Mathf.Sin(phase*12+new Vector2(p.X,p.Z).Length()*5);
                    }else{
                        var radial=new Vector3(Mathf.Cos(angle),0,-Mathf.Sin(angle));
                        p+=radial*fracture*(role<1.5f?.43f:.36f);
                        p.Y+=fracture*(role<1.5f?.22f:.29f);
                        float rot=(role<1.5f?.13f:.07f)*fracture,cs=Mathf.Cos(rot),sn=Mathf.Sin(rot);
                        float x=p.X,z=p.Z;p.X=x*cs-z*sn;p.Z=x*sn+z*cs;
                    }
                    maxRadius=Mathf.Max(maxRadius,new Vector2(p.X,p.Z).Length());
                    maxHeight=Mathf.Max(maxHeight,p.Y);minHeight=Mathf.Min(minHeight,p.Y);lastVisible=phase*.90f;
                }
            }
            Need(maxRadius<1.65f&&minHeight>0&&maxHeight<2.2f&&lastVisible<.90f,"Bounded shader math over actual native arrays");
            GD.Print($"KYOKA_WATER_NATIVE_ASSET mode={Mode()} repeated={repeated} verts={vs.Length} radius={maxRadius:F6} minY={minHeight:F6} maxY={maxHeight:F6} lastVisible={lastVisible:F6}");
        }
        async Task TrackRetirement(MeshInstance3D[] fx,string label)
        {
            float elapsed=0,maxPhase=0;var retired=new float[fx.Length];
            for(int frame=0;frame<240;frame++)
            {
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                elapsed+=(float)GetProcessDeltaTime();
                for(int i=0;i<fx.Length;i++)
                {
                    if(retired[i]>0)continue;
                    if(!GodotObject.IsInstanceValid(fx[i])||!fx[i].IsInsideTree())retired[i]=elapsed;
                    else if(fx[i].MaterialOverride is ShaderMaterial m)
                        maxPhase=Mathf.Max(maxPhase,m.GetShaderParameter("phase").AsSingle());
                }
                if(retired.All(v=>v>0))break;
            }
            Need(retired.All(v=>v>0)&&retired.Max()>=.83f&&retired.Max()<=1.03f&&maxPhase>.80f,
                "Actual process-delta visual lease retired at original .90s "+label);
            if(fx.Length==2)Need(retired.Min()>=.54f&&retired.Min()<=.73f,"Actual original short .61s mesh lease "+label);
            GD.Print($"KYOKA_WATER_RETIRE {label} mode={Mode()} processSeconds={string.Join(",",retired.Select(v=>v.ToString("F4")))} maxPhase={maxPhase:F4}");
        }
        Task FirstOrRepeatedVisual(HashSet<ulong> before,int physicsBefore,string label,bool repeated)
        {
            var fx=FxAfter(before);LogFx(label,fx,physicsBefore);VisualCapture(label,fx);
            Need(expectedWater?fx.Length==1&&fx.Count(Water)==1:fx.Length==2&&fx.Count(Water)==0,"Correct actual Shikai optional branch "+label);
            if(expectedWater)VerifyNativeWater(fx.Single(),repeated);
            return TrackRetirement(fx,label);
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

            var blockedBefore=FxBefore();int blockedPhysics=PhysicsNodes();
            ClearAudio();ActivateRelease();Silent("uncharged blocked first V");
            Need(!Released&&energy==37&&FxAfter(blockedBefore).Length==0&&PhysicsNodes()==blockedPhysics,"Blocked V unchanged/no visual");
            State("blocked_first");
            release.Land(true,false,false,false);
            var firstBefore=FxBefore();int firstPhysics=PhysicsNodes();
            ClearAudio();ActivateRelease();
            var firstVisualTask=FirstOrRepeatedVisual(firstBefore,firstPhysics,"first_shikai",false);
            State("first_shikai");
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
            await firstVisualTask;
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
                var attackBefore=FxBefore();int attackPhysics=PhysicsNodes();
                ClearAudio();CastTechnique(id);
                var attackFx=FxAfter(attackBefore);
                Need(attackFx.All(m=>!Water(m)),"No water activation FX from actual attacks");
                LogFx($"attack_{peakStage}_{id}",attackFx,attackPhysics);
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
                State($"attack_{peakStage}_{id}");
                GD.Print($"KYOKA ATTACK peak={peakStage} id={id} damage={100000-target.Hp} cost={art.Cost} cd={extraCooldowns[id]:F2}");
                ClearAudio();target.Hp=0;target.A.Root.Hide();ResetFlow();
            }
            ActualAttack(11,false);ActualAttack(12,false);
            var bankaiBefore=FxBefore();int bankaiPhysics=PhysicsNodes();
            energy=37;ClearAudio();ActivateRelease();
            Hear("b1d49b1a3a9bafbb4e4d2b040c35f2fb96ec2dbcd62ecdf14ca5b58e7e7112dd",-7,"unchanged actual fan Bankai");
            var bankaiFx=FxAfter(bankaiBefore);
            Need(bankaiFx.Length==2&&bankaiFx.All(m=>!Water(m)),"Actual fan Bankai unchanged original visual pair");
            LogFx("fan_bankai",bankaiFx,bankaiPhysics);State("fan_bankai");
            Need(Released&&release.Bankai&&energy==100&&release.Remaining==ReleaseState.Duration&&
                player.RegaliaFx is {Stage:Manifestation.Bankai,Ending:false}&&
                ReleaseTitles.StageTitle(CurrentVisual,Manifestation.Bankai).Contains("fan concept")&&
                !player.Root.HasNode("Manifestation/Canon_Kyoka_Veil_00"),"Actual separate fan stage, no invented canon reveal");
            var thirdBefore=FxBefore();int thirdPhysics=PhysicsNodes();
            ClearAudio();energy=41;ActivateRelease();Silent("blocked third V");
            Need(FxAfter(thirdBefore).Length==0&&PhysicsNodes()==thirdPhysics,"Blocked third V no visuals");
            State("blocked_third");
            Need(release.Bankai&&release.Remaining==ReleaseState.Duration&&energy==41,"Rejected third V preserves clock and SP");
            ActualAttack(11,true);ActualAttack(12,true);

            async Task Fold()
            {
                ClearAudio();float remaining=release.Remaining;time+=remaining+.02f;TickRelease(remaining+.02f);
                Hear("bfa1e9b884564ecec133e8c9c6a4b75f874f5a494cba56734ba2d5d330e7bd8c",-13,"original actual expiry cue",.67f);
                Need(!Released,"Actual release expires");
                State("expiry");
                ClearAudio();await PoseTicks(65);
                Need(player.RegaliaFx==null&&!player.Root.HasNode("Manifestation"),"Actual expiry cleanup");
                Silent("no expiry replay");
            }
            await Fold();

            // Same hydration path as the remote visual snapshot: age is
            // already eight seconds, without a local accepted V.
            var lateBefore=FxBefore();int latePhysics=PhysicsNodes();
            ClearAudio();replica=new Actor(worldActors,1,"Late Kyoka",look:Look.Default(1));
            replica.WearRelease(shikai,8);replica.AdvanceRelease(dt);replica.Pose(time,dt,false);
            var oldVeil=replica.Root.GetNode<MeshInstance3D>("Manifestation/Canon_Kyoka_Veil_00");
            Need(!oldVeil.Visible,"Late presentation does not replay reflection");
            Silent("late snapshot does not emit local activation");
            Need(FxAfter(lateBefore).All(m=>!Water(m)),"Late hydration no local water activation");
            State("late_snapshot");
            replica.Root.QueueFree();replica=null;await Frames(2);
            var repeatedBefore=FxBefore();int repeatedPhysics=PhysicsNodes();
            release.Land(true,false,false,false);energy=37;ClearAudio();ActivateRelease();
            var repeatedTask=FirstOrRepeatedVisual(repeatedBefore,repeatedPhysics,"repeated_shikai",true);
            State("repeated_shikai");
            var reused=Hear(baseline?oldShikai:newShikai,-7,"real repeated Shikai V after fold");
            Need(reused.Stream!.GetInstanceId()==firstId&&Released&&!release.Bankai&&release.Remaining==ReleaseState.Duration&&energy==100,
                "Same prewarmed actual release resource reused");
            await Fold();await repeatedTask;
            int winter=Array.FindIndex(j.Schools,s=>s.Name=="Winter Veil");
            Need(winter>=0&&j.Study(winter),"Actual non-Aizen school selected");
            release=new();release.Land(true,false,false,false);energy=37;guard=false;dodge=dash=ward=recovery=0;
            var winterBefore=FxBefore();int winterPhysics=PhysicsNodes();
            ClearAudio();ActivateRelease();
            Need(Released&&!release.Bankai&&energy==100&&release.Remaining==ReleaseState.Duration,"Actual non-Aizen Shikai admitted");
            var winterFx=FxAfter(winterBefore);
            Need(winterFx.Length>0&&winterFx.All(m=>!Water(m))&&Pool().Count(p=>p.Stream!=null)==1,"Actual non-Aizen original reveal/audio");
            LogFx("winter_shikai",winterFx,winterPhysics);State("winter_shikai");
            var winterPeakBefore=FxBefore();int winterPeakPhysics=PhysicsNodes();
            ClearAudio();energy=37;ActivateRelease();
            Need(Released&&release.Bankai&&energy==100&&release.Remaining==ReleaseState.Duration,"Actual non-Aizen Bankai admitted");
            var winterPeakFx=FxAfter(winterPeakBefore);
            Need(winterPeakFx.Length>0&&winterPeakFx.All(m=>!Water(m))&&Pool().Count(p=>p.Stream!=null)==1,"Actual non-Aizen Bankai original reveal/audio");
            LogFx("winter_bankai",winterPeakFx,winterPeakPhysics);State("winter_bankai");
            ClearAudio();
            GD.Print("KYOKA WATER NATIVE COMPLETE "+Mode());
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
