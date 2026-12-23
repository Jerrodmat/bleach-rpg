using Godot;

namespace Adventure;

// Bake short original mono voices once per town. The engine handles the
// spatial mix and the same Master bus as the existing combat sounds.
public partial class TownAmbience : Node3D
{
    const int Rate = 16000;
    readonly Random calls = new(307);
    readonly AudioStreamPlayer breeze = new(), nightAir=new(), rainAir=new();
    AudioStreamPlayer3D water = null!, train = null!, bell = null!, bird = null!, cicada = null!;
    float nextBird = 2, nextCicada = 13, lastTime;
    bool approaching, paused;
    ulong lastTick;

    public override void _Ready()
    {
        Bed(breeze,"TownAir",RealmAtmosphereSynth.Bed.TownAir);
        Bed(nightAir,"TownNight",RealmAtmosphereSynth.Bed.TownNight);
        Bed(rainAir,"TownRain",RealmAtmosphereSynth.Bed.TownRain);
        water = Voice(RiverCurrentAudio.Stream(), -65, 78);
        water.Name="RiverCurrent";
        train = Voice(Wheels(), -16, 156);
        bell = Voice(Bake(2.7f, t => Chime(t, 830) + Chime(t-.45f, 622) +
            Chime(t-1.2f, 830) + Chime(t-1.65f, 622)), -20, 128);
        bird = Voice(Bake(.96f, t => Chirp(t, 1950, 910) + Chirp(t-.2f, 2600, -730) +
            Chirp(t-.68f, 2080, 760)), -26, 56);
        cicada = Voice(Bake(3.2f, t => {
            float pulse = .5f + .5f*Wave(43, t);
            float envelope = MathF.Sin(MathF.PI*t/3.2f) * (.6f + .4f*Wave(1.7f, t));
            return envelope * pulse * (.35f*Wave(3720,t) + .3f*Wave(3786,t) + .25f*Wave(3914,t));
        }), -28, 58);
        lastTick=Engine.GetPhysicsFrames();
    }

    void Bed(AudioStreamPlayer player,string name,RealmAtmosphereSynth.Bed bed)
    {
        player.Name=name;
        player.Stream=RealmAtmosphereSynth.Stream(bed);
        player.VolumeDb=-64;
        AddChild(player);
        player.Play();
    }

    AudioStreamPlayer3D Voice(AudioStreamWav clip, float db, float radius)
    {
        var player = new AudioStreamPlayer3D {
            Stream = clip, VolumeDb = db, MaxDistance = radius, PanningStrength = .7f,
            AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.Disabled
        };
        AddChild(player);
        return player;
    }

    public void Tick(float worldTime, Vector3 listener, Vector3 trainPosition,float localTime)
    {
        lastTick = Engine.GetPhysicsFrames();
        if (paused) Pause(false);
        if (worldTime < lastTime-1) { nextBird = worldTime+2; nextCicada = worldTime+13; }
        lastTime = worldTime;
        var phase=TownPlan.Sky(localTime);
        float dt=(float)GetPhysicsProcessDeltaTime();
        // Blend the actual local clock and weather; no synthetic weather
        // state, and no hard audio jump when the player waits for night.
        breeze.VolumeDb=RealmAtmosphereSynth.ApproachDb(breeze.VolumeDb,
            -22-3*phase.Night+phase.Rain+1.1f*Wave(.095f,worldTime),dt);
        nightAir.VolumeDb=RealmAtmosphereSynth.ApproachDb(nightAir.VolumeDb,
            Mathf.Lerp(-64,-28,phase.Night)-phase.Rain*5,dt);
        rainAir.VolumeDb=RealmAtmosphereSynth.ApproachDb(rainAir.VolumeDb,
            Mathf.Lerp(-64,-22,phase.Rain),dt);
        water.Position = WorldArt.RiverSurfaceNearest(listener);
        // Stay at the same near-water ceiling. Fade with real distance
        // from the continuous surface, including elevation, before the
        // existing engine's cutoff. The same loop remains alive at range.
        float waterDb=Mathf.Lerp(-23,-65,Mathf.SmoothStep(5,72,listener.DistanceTo(water.Position)));
        water.VolumeDb=RealmAtmosphereSynth.ApproachDb(water.VolumeDb,waterDb,dt);
        train.Position = trainPosition;
        if (!water.Playing) water.Play();
        if (!train.Playing) train.Play();
        // Use the actual nearest train, including after a party clock correction.
        float approach = Mathf.Clamp((listener.Z-trainPosition.Z)/60, -1, 1);
        train.PitchScale = 1 + .055f*approach;
        bool arriving = trainPosition.Z is >= -112 and < -24;
        if (arriving && !approaching)
        {
            bell.Position = new(trainPosition.X, 5, 0);
            bell.Play();
        }
        approaching = arriving;
        if (worldTime >= nextBird && phase.Night<.2f && phase.Rain<.25f)
        {
            Sing(bird, listener);
            nextBird = worldTime + calls.Next(7, 17);
        }
        if (worldTime >= nextCicada && phase.Rain<.3f && phase.Night<.3f)
        {
            Sing(cicada, listener);
            nextCicada = worldTime + calls.Next(19, 36);
        }
    }

    void Sing(AudioStreamPlayer3D voice, Vector3 listener)
    {
        float angle = calls.NextSingle() * MathF.Tau;
        voice.Position = listener + new Vector3(MathF.Cos(angle)*14, 5, MathF.Sin(angle)*14);
        voice.PitchScale = .86f + calls.NextSingle()*.27f;
        voice.Play();
    }

    // Solo menus stop Expedition's world tick without pausing the scene tree.
    public override void _PhysicsProcess(double delta)
    {
        if (!paused && Engine.GetPhysicsFrames() > lastTick+2) Pause(true);
    }

    public override void _ExitTree()
    {
        // Release looping town voices when leaving for another realm or quitting.
        foreach(var layer in new[]{breeze,nightAir,rainAir}){layer.Stop();layer.Stream=null;}
        foreach (var voice in new[]{water,train,bell,bird,cicada})
        {
            voice.Stop();
            voice.Stream = null;
        }
    }

    void Pause(bool value)
    {
        paused = breeze.StreamPaused = nightAir.StreamPaused = rainAir.StreamPaused = water.StreamPaused = train.StreamPaused =
            bell.StreamPaused = bird.StreamPaused = cicada.StreamPaused = value;
    }

    internal static float Wave(float hz, float t) => MathF.Sin(MathF.Tau*hz*t);

    static float Chime(float t, float hz) => t < 0 ? 0 :
        MathF.Min(1, 120*t)*MathF.Exp(-5*t)*(.58f*Wave(hz,t) + .18f*Wave(hz*2.015f,t));

    internal static float Chirp(float t, float hz, float sweep) => t is < 0 or > .16f ? 0 :
        MathF.Sin(MathF.PI*t/.16f)*(.55f*Wave(hz+sweep*t/.32f,t) + .1f*Wave(2*hz+sweep*t/.16f,t));

    internal static AudioStreamWav Noise(float length, float high, float low, int seed)
    {
        var random = new Random(seed);
        float fast = 0, slow = 0;
        return Bake(length, t => {
            fast += (random.NextSingle()*2-1-fast)*high;
            slow += (fast-slow)*low;
            return (fast-slow) * (.77f + .13f*Wave(.53f,t) + .09f*Wave(1.24f,t));
        }, true);
    }

    static AudioStreamWav Wheels()
    {
        var random = new Random(177);
        float rumble = 0;
        return Bake(56f/23, t => {
            float noise = random.NextSingle()*2-1;
            rumble += (noise-rumble)*.064f;
            // Two bogies per 14 m carriage rolling over a rail joint.
            float phase = t % (14f/23);
            float hit = phase < 8f/23 ? phase : phase-8f/23;
            float clack = MathF.Exp(-40*hit)*(.25f*noise + .27f*Wave(418,hit));
            return rumble + .13f*Wave(76,t) + .07f*Wave(152,t) + .04f*Wave(305,t) + clack;
        }, true);
    }

    internal static AudioStreamWav Bake(float seconds, Func<float,float> sample, bool loop = false)
    {
        int frames = (int)(Rate*seconds);
        byte[] pcm = new byte[frames*2];
        for (int i=0; i<frames; i++)
        {
            float fade = Math.Min(1, Math.Min(i,frames-1-i)/(Rate*.005f));
            short value = (short)(Math.Clamp(sample((float)i/Rate),-1,1)*fade*32760);
            pcm[2*i] = (byte)value;
            pcm[2*i+1] = (byte)(value>>8);
        }
        return new AudioStreamWav {
            Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Data = pcm,
            LoopMode = loop ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled,
            LoopEnd = frames
        };
    }
}
