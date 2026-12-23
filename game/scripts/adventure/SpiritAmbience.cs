using Godot;
using Synthesis = Adventure.TownAmbience;

namespace Adventure;

public partial class WorldArt
{
    SpiritAmbience? spiritAudio;

    internal void StartSpiritAudio()
    {
        if (region is not (1 or 2) || spiritAudio != null) return;
        spiritAudio = new SpiritAmbience { Realm = region };
        AddChild(spiritAudio);
    }

    internal void TickSpiritAudio(Vector3 listener) => spiritAudio?.Tick(listener);
}

// One wind bed and two spatial sources. Clips are synthesized once on realm
// entry. The local clock moves only while the expedition is actually ticking.
public partial class SpiritAmbience : Node3D
{
    internal int Realm { get; init; }
    readonly Random calls = new(923);
    readonly AudioStreamPlayer wind = new(), texture=new();
    AudioStreamPlayer3D near = null!, far = null!;
    float seconds, nextCall = 3.1f, nextResonance = 6.8f;
    ulong lastTick;
    bool paused;

    public override void _Ready()
    {
        bool sand = Realm == 2;
        Bed(wind,sand?"DuneAir":"CourtAir",sand?RealmAtmosphereSynth.Bed.DuneAir:RealmAtmosphereSynth.Bed.CourtAir);
        Bed(texture,sand?"DuneHollow":"CourtSilk",sand?RealmAtmosphereSynth.Bed.DuneHollow:RealmAtmosphereSynth.Bed.CourtSilk);
        if (sand)
        {
            near=Voice(RealmAtmosphereSynth.StoneEcho(),-29,84);
            far=Voice(RealmAtmosphereSynth.BoneWind(),-26,128);
            near.Name="DuneEcho";far.Name="BoneWind";
        }
        else
        {
            near = Voice(Synthesis.Bake(1.07f, t => Synthesis.Chirp(t,1545,625) + Synthesis.Chirp(t-.25f,1850,-331) +
                .6f*Synthesis.Chirp(t-.72f,1350,270)), -26, 47);
            far=Voice(RealmAtmosphereSynth.Bronze(),-21,221);
            near.Name="CourtBird";far.Name="TempleBronze";
        }
        far.Position = RealmVisits.For(Realm)[1].Point + Vector3.Up*9;
        lastTick = Engine.GetPhysicsFrames();
    }

    void Bed(AudioStreamPlayer player,string label,RealmAtmosphereSynth.Bed bed)
    {
        player.Name=label;
        player.Stream=RealmAtmosphereSynth.Stream(bed);
        player.VolumeDb=-64;
        AddChild(player);
        player.Play();
    }

    AudioStreamPlayer3D Voice(AudioStreamWav sound, float db, float radius)
    {
        var source = new AudioStreamPlayer3D
        {
            Stream = sound, VolumeDb = db, MaxDistance = radius, PanningStrength = .78f,
            AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.Disabled
        };
        AddChild(source);
        return source;
    }

    internal void Tick(Vector3 listener)
    {
        lastTick = Engine.GetPhysicsFrames();
        if (paused) Pause(false);
        seconds += (float)GetPhysicsProcessDeltaTime();
        var sites = RealmVisits.For(Realm);
        bool sand = Realm == 2;
        float shelter = 1 - Mathf.SmoothStep(12,59,listener.DistanceTo(sites[2].Point));
        float high = Mathf.SmoothStep(4,32,listener.Y);
        float dt=(float)GetPhysicsProcessDeltaTime();
        wind.VolumeDb=RealmAtmosphereSynth.ApproachDb(wind.VolumeDb,
            (sand?-24:-23)+1.7f*Synthesis.Wave(.077f,seconds)+3*high-5*shelter,dt);
        bool sensing=sand&&Input.IsKeyPressed(Key.Q);
        float textureDb=(sand?-34:-32)+1.5f*high-(sand?7:3)*shelter;
        texture.VolumeDb=RealmAtmosphereSynth.ApproachDb(texture.VolumeDb,
            sensing?-65:textureDb,dt,sensing?80:18);
        // Keep ambient notes out of the crystal puzzle while sensing.
        if (sensing)
        {
            if (near.Playing) near.Stop();
            if (far.Playing) far.Stop();
            nextCall = MathF.Max(nextCall,seconds+3);
            nextResonance = MathF.Max(nextResonance,seconds+4);
            return;
        }
        if (seconds >= nextResonance)
        {
            if (listener.DistanceTo(far.Position) < far.MaxDistance)
            {
                far.Play();
                nextResonance = seconds + calls.Next(25,49);
            }
            else nextResonance = seconds + 2;
        }
        if (seconds < nextCall) return;
        if (sand)
        {
            var closest = sites[0];
            foreach (var site in sites)
                if (site.Point.DistanceSquaredTo(listener) < closest.Point.DistanceSquaredTo(listener)) closest=site;
            near.Position = closest.Point + Vector3.Up*1.6f;
            if (near.Position.DistanceTo(listener) > 76) { nextCall = seconds + 2; return; }
            near.PitchScale = closest == sites[0] ? 1 : closest == sites[1] ? .84f : 1.23f;
        }
        else
        {
            float angle = calls.NextSingle()*MathF.Tau;
            near.Position = new(listener.X + 15*MathF.Cos(angle),6,listener.Z + 15*MathF.Sin(angle));
            near.PitchScale = .86f + calls.NextSingle()*.31f;
        }
        near.Play();
        nextCall = seconds + calls.Next(10,23);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!paused && Engine.GetPhysicsFrames() > lastTick+2) Pause(true);
    }

    void Pause(bool value) => paused = wind.StreamPaused = texture.StreamPaused = near.StreamPaused = far.StreamPaused = value;

    public override void _ExitTree()
    {
        wind.Stop();
        texture.Stop();
        near.Stop();
        far.Stop();
        wind.Stream=texture.Stream=near.Stream=far.Stream=null;
    }
}
