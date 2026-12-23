using Godot;
using System;
using System.Linq;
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
            float clock=0;
            async Task TownTick(float hour,int n)
            {
                world.LocalTimeOffset=(hour-14)*60-clock;
                for(int i=0;i<n;i++)
                {
                    clock+=1f/60;
                    world.TickTown(clock,new(0,0,8),true);await Wait(1);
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
            await Wait(6);
            Check(air.StreamPaused&&night.StreamPaused&&rain.StreamPaused,"actual world tick pause");
            await TownTick(14,1);
            Check(!air.StreamPaused&&!night.StreamPaused&&!rain.StreamPaused,"actual world tick resumes all beds");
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
