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
    readonly AudioStreamPlayer wind = new();
    AudioStreamPlayer3D near = null!, far = null!;
    float seconds, nextCall = 3.1f, nextResonance = 6.8f;
    ulong lastTick;
    bool paused;

    public override void _Ready()
    {
        bool sand = Realm == 2;
        wind.Stream = sand ? Synthesis.Noise(6.2f,.127f,.009f,638) : Synthesis.Noise(5.7f,.083f,.021f,427);
        wind.VolumeDb = -24;
        AddChild(wind);
        wind.Play();
        if (sand)
        {
            near = Voice(Synthesis.Bake(2.85f, t => Ring(t,981) + .43f*Ring(t-.32f,1465)), -25, 84);
            // The wind across the open ribs forms a hollow, wavering fifth.
            far = Voice(Synthesis.Bake(5, t =>
            {
                float rise = MathF.Sin(t*MathF.PI/5);
                return rise*rise*(.22f*Synthesis.Wave(122,t) + .115f*Synthesis.Wave(183,t+.0009f*Synthesis.Wave(.63f,t)));
            }), -24, 128);
        }
        else
        {
            near = Voice(Synthesis.Bake(1.07f, t => Synthesis.Chirp(t,1545,625) + Synthesis.Chirp(t-.25f,1850,-331) +
                .6f*Synthesis.Chirp(t-.72f,1350,270)), -26, 47);
            // Slightly detuned bronze partials produce a slow beating decay.
            far = Voice(Synthesis.Bake(5.6f, t => MathF.Min(1,t*66)*MathF.Exp(-.95f*t)*
                (.37f*Synthesis.Wave(174,t) + .24f*Synthesis.Wave(175.1f,t) + .15f*Synthesis.Wave(397,t) +
                 .19f*MathF.Exp(-4*t)*Synthesis.Wave(661,t))), -18, 221);
        }
        far.Position = RealmVisits.For(Realm)[1].Point + Vector3.Up*9;
        lastTick = Engine.GetPhysicsFrames();
    }

    static float Ring(float t, float hz) => t < 0 ? 0 :
        MathF.Min(1,t*84)*MathF.Exp(-2.4f*t)*(.48f*Synthesis.Wave(hz,t)+.11f*Synthesis.Wave(2.71f*hz,t));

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
        wind.VolumeDb = (sand ? -20 : -23) + 2.5f*Synthesis.Wave(.077f,seconds) + 4*high - 7*shelter;
        // Keep ambient notes out of the crystal puzzle while sensing.
        if (sand && Input.IsKeyPressed(Key.Q))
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

    void Pause(bool value) => paused = wind.StreamPaused = near.StreamPaused = far.StreamPaused = value;

    public override void _ExitTree()
    {
        wind.Stop();
        near.Stop();
        far.Stop();
        wind.Stream = near.Stream = far.Stream = null;
    }
}
