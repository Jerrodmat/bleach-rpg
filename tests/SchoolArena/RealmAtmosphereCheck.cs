using Godot;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
namespace Adventure;

// Real WorldArt creation, realm disposal, weather clock, spiritual sensing and
// actual AudioStreamWav properties. Dummy audio verifies routing/transport
// state, not how the mix sounds on headphones.
public partial class RealmAtmosphereCheck : Node3D
{
    public override void _Ready()=>Callable.From(Run).CallDeferred();
    static void Check(bool yes,string why){if(!yes)throw new InvalidOperationException(why);}
    async Task Wait(int frames)
    {
        for(int i=0;i<frames;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
    }
    static short Pcm(byte[] data,int frame,int channel)
    {
        int i=frame*4+channel*2;return (short)(data[i]|data[i+1]<<8);
    }
    static void CheckClip(RealmAtmosphereSynth.Bed bed,AudioStreamWav clip)
    {
        int n=RealmAtmosphereSynth.Frames;var data=clip.Data;
        Check(clip.Stereo&&clip.MixRate==24000&&clip.Format==AudioStreamWav.FormatEnum.Format16Bits,
            "actual stereo PCM "+bed);
        Check(clip.LoopMode==AudioStreamWav.LoopModeEnum.Forward&&clip.LoopBegin==0&&clip.LoopEnd==n&&
            data.Length==n*4&&Math.Abs(clip.GetLength()-12)<.05,"native 12-second loop "+bed);
        double energy=0,difference=0;float peak=0,maxAdjacent=0,seam=0;
        for(int c=0;c<2;c++)
        {
            int prior=Pcm(data,0,c);
            seam=Mathf.Max(seam,Math.Abs(Pcm(data,n-1,c)-prior)/32768f);
            for(int i=0;i<n;i++)
            {
                int value=Pcm(data,i,c);
                float unit=value/32768f;
                energy+=unit*unit;peak=Mathf.Max(peak,Mathf.Abs(unit));
                if(i>0)maxAdjacent=Mathf.Max(maxAdjacent,Math.Abs(value-prior)/32768f);
                prior=value;
            }
        }
        for(int i=0;i<n;i++)difference+=Math.Abs(Pcm(data,i,0)-Pcm(data,i,1))/32768d;
        float rms=(float)Math.Sqrt(energy/(2*n));
        Check(rms is >.025f and <.17f&&peak<.73f&&difference/n>.003,"usable bounded stereo signal "+bed);
        Check(seam<=Mathf.Max(.03f,maxAdjacent*1.12f),"seam is a normal neighboring sample "+bed);
        GD.Print($"ATMOSPHERE {bed} rms={rms:F3} peak={peak:F3} seam={seam:F4} adjacent={maxAdjacent:F4}");
    }

    WorldArt MakeWorld(int realm)
    {
        var w=new WorldArt();AddChild(w);w.Build(realm,false);return w;
    }
    static AudioStreamPlayer Player(Node parent,string name)=>
        parent.GetChildren().OfType<AudioStreamPlayer>().Single(x=>x.Name.ToString()==name);
    static AudioStreamPlayer3D Positional(Node parent,string name)=>
        parent.GetChildren().OfType<AudioStreamPlayer3D>().Single(x=>x.Name.ToString()==name);
    async Task DisposeWorld(WorldArt world,Node ambience)
    {
        var layers=ambience.GetChildren().OfType<AudioStreamPlayer>().ToArray();
        var points=ambience.GetChildren().OfType<AudioStreamPlayer3D>().ToArray();
        RemoveChild(world); // same detachment as Expedition.Build on realm change
        Check(layers.All(x=>!x.Playing&&x.Stream==null)&&points.All(x=>!x.Playing&&x.Stream==null),
            "retired realm stops/releases every loop and positional voice");
        world.QueueFree();await Wait(3);
    }

    async void Run()
    {
        try
        {
            // All beds are rendered from the bundled source, no separate bank
            // or inaccessible recording can be required.
            Check(RealmAtmosphereSynth.CachedCount==0,"fresh ambient cache");
            foreach(var bed in Enum.GetValues<RealmAtmosphereSynth.Bed>())
            {
                var clip=RealmAtmosphereSynth.Stream(bed);CheckClip(bed,clip);
                var again=RealmAtmosphereSynth.Stream(bed);
                Check(!ReferenceEquals(clip,again)&&clip.Data.SequenceEqual(again.Data),"scene-local stream, exact cached PCM");
            }
            Check(RealmAtmosphereSynth.CachedCount==7&&
                RealmAtmosphereSynth.RenderBed(RealmAtmosphereSynth.Bed.DuneAir)
                    .SequenceEqual(RealmAtmosphereSynth.Stream(RealmAtmosphereSynth.Bed.DuneAir).Data),
                "deterministic local synthesis independent of any bank");

            var camera=new Camera3D{Position=new(0,4,8),Current=true};AddChild(camera);
            var world=MakeWorld(0);await Wait(2);
            var town=world.GetChildren().OfType<TownAmbience>().Single();
            var air=Player(town,"TownAir");var night=Player(town,"TownNight");var rain=Player(town,"TownRain");
            bool riverBaseline=OS.GetCmdlineUserArgs().Contains("river-baseline");
            var voices=town.GetChildren().OfType<AudioStreamPlayer3D>().ToArray();
            Check(voices.Length==5&&town.GetChildren().OfType<AudioStreamPlayer>().Count()==3,
                "original eight town atmosphere nodes, no new voice");
            var river=voices[0];
            Check(river.Stream is AudioStreamWav,"actual river spatial PCM");
            var current=(AudioStreamWav)river.Stream!;
            var currentData=current.Data;
            string Hash(AudioStreamWav w)=>Convert.ToHexString(SHA256.HashData(w.Data)).ToLowerInvariant();
            string riverHash=Hash(current);
            Check(current.Format==AudioStreamWav.FormatEnum.Format16Bits&&!current.Stereo&&
                current.LoopMode==AudioStreamWav.LoopModeEnum.Forward&&current.LoopBegin==0&&river.Playing&&
                river.MaxDistance==78&&Mathf.IsEqualApprox(river.PitchScale,1)&&
                river.AttenuationModel==AudioStreamPlayer3D.AttenuationModelEnum.Disabled&&
                Mathf.IsEqualApprox(river.PanningStrength,.7f),"actual old river transport and spatial budget");
            if(riverBaseline)
            {
                var old=TownAmbience.Noise(3.8f,.52f,.048f,89);
                Check(current.MixRate==16000&&current.LoopEnd==60800&&currentData.Length==121600&&
                    currentData.SequenceEqual(old.Data)&&Math.Abs(current.GetLength()-3.8)<.01&&
                    riverHash=="9a7f34aad9197dc3b4522c2b4846297d5432f182f95f2dd2254e5158344b2b5c",
                    "actual old generic noise loop, not simulated legacy");
            }
            else
            {
                Check(current.MixRate==24000&&current.LoopEnd==288000&&currentData.Length==576000&&
                    Math.Abs(current.GetLength()-12)<.01&&
                    riverHash=="0115b5af1cd1292589de2b237a4d9739b29c869495737793da9196b100cca725",
                    "exact new original warm cyclic river PCM");
                int Sample(int i)=>(short)(currentData[i*2]|currentData[i*2+1]<<8);
                long energy=0;int max=0,adjacent=0;
                for(int i=0;i<current.LoopEnd;i++)
                {
                    int q=Sample(i);energy+=(long)q*q;max=Math.Max(max,Math.Abs(q));
                    if(i>0)adjacent=Math.Max(adjacent,Math.Abs(q-Sample(i-1)));
                }
                int seam=Math.Abs(Sample(0)-Sample(current.LoopEnd-1));
                Check(max==21948&&seam==4105&&adjacent==12132&&seam<adjacent&&
                    Math.Sqrt((double)energy/current.LoopEnd)/32768 is >.15 and <.17,
                    "actual continuous seam, bounded uncompressed flow texture");
            }
            ulong currentId=current.GetInstanceId();
            var others=voices.Skip(1).ToArray();
            var otherIds=others.Select(p=>p.Stream!.GetInstanceId()).ToArray();
            var otherHashes=others.Select(p=>Hash((AudioStreamWav)p.Stream!)).ToArray();
            Check(otherHashes.SequenceEqual(new[]{
                "93103f4094e22469a6bc0d732bd3fca16f470d29839c352f86f501a9ccd2aa55",
                "32b1e878c4df3e7bfcc132425298e33602496bcb5c850dccae2b657319d96609",
                "204213f4547b4ca43f6f2209bade73c146f7c9804d347a24cdc521901ba140a4",
                "55b83dc2f93a62a5bab2a982e242810296a9f7c381411a0f7dee4eb65dec6de9"}),
                "exact actual OLD train, bell, bird and cicada source PCM hashes");
            Check(others.Select(p=>p.MaxDistance).SequenceEqual(new float[]{156,128,56,58})&&
                others.Select(p=>p.VolumeDb).SequenceEqual(new float[]{-16,-20,-26,-28})&&
                others.All(p=>p.AttenuationModel==AudioStreamPlayer3D.AttenuationModelEnum.Disabled&&
                    Mathf.IsEqualApprox(p.PanningStrength,.7f)), "actual other town positional voices unchanged");
            GD.Print($"RIVER {(riverBaseline?"OLD":"NEW")} raw={riverHash} loop={current.GetLength():F2}s range={river.MaxDistance} otherPCM={string.Join(",",otherHashes)}");
            float clock=0;
            int trainChecks=0,trainMoves=0;
            Vector3? lastNativeTrain=null;
            async Task TownTick(float hour,int n,Vector3? place=null)
            {
                var at=place??new Vector3(0,0,8);
                camera.Position=at+new Vector3(0,4,8);
                world.LocalTimeOffset=(hour-14)*60-clock;
                for(int i=0;i<n;i++)
                {
                    clock+=1f/60;
                    world.TickTown(clock,at,true);
                    if(place.HasValue)
                    {
                        // TickTown passes the actual train.Position to its
                        // ambience synchronously. The AnimatableBody3D
                        // can accept its physics-synchronized next pose
                        // during the subsequent frame; a static audio
                        // emitter correctly holds the sampled old pose
                        // until the next authoritative world tick.
                        var nativeTrain=world.RailTrainPosition;
                        float pitch=1+.055f*Math.Clamp((at.Z-nativeTrain.Z)/60,-1,1);
                        Check(others[0].Position.IsEqualApprox(nativeTrain)&&
                            Mathf.IsEqualApprox(others[0].PitchScale,pitch)&&
                            Mathf.IsEqualApprox(others[0].VolumeDb,-16),
                            $"actual independent synchronous train voice: source={others[0].Position} body={nativeTrain} pitch={others[0].PitchScale}/{pitch}");
                        trainChecks++;
                        if(lastNativeTrain is {} before&&!before.IsEqualApprox(nativeTrain))trainMoves++;
                        lastNativeTrain=nativeTrain;
                    }
                    await Wait(1);
                }
            }
            Check(air.Playing&&night.Playing&&rain.Playing,"native layered town transport");
            await TownTick(14,180);
            Check(air.VolumeDb>-27&&night.VolumeDb<-57&&rain.VolumeDb<-57,"actual daylight mix");
            await TownTick(20,180);
            Check(night.VolumeDb>-34&&rain.VolumeDb<-57,"actual night clock enters insect layer");
            GD.Print($"ATMOSPHERE Karakura night air={air.VolumeDb:F1} insects={night.VolumeDb:F1}");
            await TownTick(16.8f,180);
            Check(rain.VolumeDb>-29&&night.VolumeDb<-53,"actual rain clock crossfade");
            GD.Print($"ATMOSPHERE Karakura rain={rain.VolumeDb:F1} insects={night.VolumeDb:F1}");
            // The real streamed 38m water plane is the source geometry,
            // not a test proxy or an approximate centerline. Two neighboring
            // native blocks meet at the actual z=64 boundary.
            world.Stream(new(256,0,6),Vector3.Zero);await Wait(6);
            var a=world.GetNode<StaticBody3D>("Block_2_0").GetNode<MeshInstance3D>("Current");
            var b=world.GetNode<StaticBody3D>("Block_2_1").GetNode<MeshInstance3D>("Current");
            Check(a.Mesh is PlaneMesh{Size:var aSize}&&aSize==new Vector2(38,128)&&
                b.Mesh is PlaneMesh{Size:var bSize}&&bSize==aSize&&
                a.GlobalPosition.IsEqualApprox(new(256,-2.98f,0))&&
                b.GlobalPosition.IsEqualApprox(new(256,-2.98f,128)), "actual contiguous river planes");
            float center=a.GlobalPosition.X,half=((PlaneMesh)a.Mesh).Size.X*.5f,height=a.GlobalPosition.Y;
            var gains=new System.Collections.Generic.List<float>();
            foreach(var at in new Vector3[]{
                new(center-half-75,0,6),new(center-half-39,0,6),new(center-26,0,6),
                new(center,0,6),new(center,0,63),new(center,0,65),
                new(center,60,65),new(center,0,65),new(center+26,0,6),
                new(center+half+39,0,6),new(center+half+75,0,6)})
            {
                // All sampled x/z coordinates belong to the native map.
                // 60m altitude is inside the existing 100m flight ceiling.
                var projected=new Vector3(Math.Clamp(at.X,center-half,center+half),height,at.Z);
                var expected=riverBaseline?new Vector3(center,-2.8f,at.Z):projected;
                float t=Math.Clamp((at.DistanceTo(projected)-5)/67,0,1);
                float target=riverBaseline?-23:-23-42*t*t*(3-2*t);
                for(int n=0;n<150;n++)
                {
                    float previous=river.VolumeDb;
                    await TownTick(14,1,at);
                    float step=18*(float)world.GetPhysicsProcessDeltaTime();
                    float expectedGain=riverBaseline?-23:previous+Math.Clamp(target-previous,-step,step);
                    Check(Mathf.Abs(river.VolumeDb-expectedGain)<.015f&&river.Position.IsEqualApprox(expected)&&
                        river.Playing&&river.Stream!.GetInstanceId()==currentId&&
                        Mathf.IsEqualApprox(river.PitchScale,1),"actual fixed or smoothly approaching single native river owner");
                }
                Check(Mathf.Abs(river.VolumeDb-target)<.02f&&river.Stream!.GetInstanceId()==currentId,
                    $"actual converged river source gain and same loop: {river.VolumeDb}/{target}");
                Check(others.Select(p=>p.Stream!.GetInstanceId()).SequenceEqual(otherIds),
                    "other four native positional clips retained their exact resource IDs");
                gains.Add(river.VolumeDb);
                GD.Print($"RIVER {(riverBaseline?"OLD":"NEW")} at={at} source={river.Position} d={at.DistanceTo(projected):F2} gain={river.VolumeDb:F2}");
            }
            Check(riverBaseline?gains.All(g=>g==-23):
                gains[0]<=-64.9f&&gains[0]<gains[1]&&gains[1]<gains[2]&&gains[2]<gains[3]&&
                gains[3]==gains[4]&&gains[4]==gains[5]&&gains[6]<gains[5]-30&&
                gains[7]==gains[5]&&Mathf.IsEqualApprox(gains[8],gains[2])&&
                gains[8]>gains[9]&&gains[9]>gains[10]&&gains[10]<=-64.9f,
                "native approach, actual seam, altitude and symmetric retreat");
            Check(trainChecks==11*150&&trainMoves>100&&
                others.Select(p=>Hash((AudioStreamWav)p.Stream!)).SequenceEqual(otherHashes),
                "actual moving train source/pitch on all route ticks and other PCM unchanged");
            GD.Print($"RIVER TRAIN original synchronous source checks={trainChecks} actual moves={trainMoves}");
            await Wait(6);
            Check(air.StreamPaused&&night.StreamPaused&&rain.StreamPaused&&voices.All(p=>p.StreamPaused),
                "actual world tick pause, including existing river");
            await TownTick(14,1);
            Check(!air.StreamPaused&&!night.StreamPaused&&!rain.StreamPaused&&voices.All(p=>!p.StreamPaused)&&
                river.Playing&&river.Stream!.GetInstanceId()==currentId,
                "actual world tick resumes all beds and same river loop");
            await DisposeWorld(world,town);

            world=MakeWorld(1);await Wait(2);
            var court=world.GetChildren().OfType<SpiritAmbience>().Single();
            var courtAir=Player(court,"CourtAir");var silk=Player(court,"CourtSilk");
            var bronze=Positional(court,"TempleBronze");
            Check(bronze.Stream is AudioStreamWav bell&&bell.GetLength()>7&&!bell.Stereo&&
                bell.LoopMode==AudioStreamWav.LoopModeEnum.Disabled,"actual spatial temple bell");
            for(int i=0;i<180;i++){world.TickSpiritRealm(new(0,0,8));await Wait(1);}
            Check(courtAir.Playing&&silk.Playing&&courtAir.VolumeDb>-30&&silk.VolumeDb>-38,
                "actual courtyard layers");
            GD.Print($"ATMOSPHERE court air={courtAir.VolumeDb:F1} silk={silk.VolumeDb:F1}");
            await DisposeWorld(world,court);

            world=MakeWorld(2);await Wait(2);
            var dune=world.GetChildren().OfType<SpiritAmbience>().Single();
            var duneAir=Player(dune,"DuneAir");var hollow=Player(dune,"DuneHollow");
            var echo=Positional(dune,"DuneEcho");var bone=Positional(dune,"BoneWind");
            var point=RealmVisits.For(2)[0].Point;
            bool heard=false;
            for(int i=0;i<480;i++)
            {
                world.TickSpiritRealm(point);await Wait(1);
                heard|=echo.Playing||bone.Playing;
                if(i>180&&heard)break;
            }
            Check(duneAir.Playing&&hollow.Playing&&hollow.VolumeDb>-40&&heard,"actual exposed desert soundscape");
            Input.ParseInputEvent(new InputEventKey{Keycode=Key.Q,Pressed=true});
            for(int i=0;i<60;i++){world.TickSpiritRealm(point);await Wait(1);}
            Check(duneAir.Playing&&hollow.VolumeDb<=-63&&!echo.Playing&&!bone.Playing,
                "native Q keeps ambient notes out of puzzle");
            Input.ParseInputEvent(new InputEventKey{Keycode=Key.Q,Pressed=false});
            for(int i=0;i<180;i++){world.TickSpiritRealm(point);await Wait(1);}
            Check(hollow.VolumeDb>-41&&duneAir.Playing,"ambient layer returns naturally after sensing");
            GD.Print($"ATMOSPHERE Hueco air={duneAir.VolumeDb:F1} hollow={hollow.VolumeDb:F1}");
            await DisposeWorld(world,dune);
            GD.Print("WORLD-AUDIO01 COMPLETE 7 original 24k stereo cyclic beds, actual weather/realm/pause/Q lifecycle");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError("WORLD-AUDIO01 FAILED: "+ex);GetTree().Quit(1);}
        finally{Input.ParseInputEvent(new InputEventKey{Keycode=Key.Q,Pressed=false});}
    }
}
