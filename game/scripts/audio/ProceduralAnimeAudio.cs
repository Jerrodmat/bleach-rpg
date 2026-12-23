using Godot;

namespace BleachRpg.GodotGame.Audio;

public enum AnimeSfxKind
{
    SwordSlash,
    SwordClash,
    PerfectParry,
    ShunpoZip,
    CeroCharge,
    BeamRoar,
    BankaiBurst,
    KidoChime,
    HitImpact,
    GargantaTear
}

/// <summary>
/// $0 Zero-Asset Procedural Anime Combat SFX Synthesizer.
/// Synthesizes 16-bit 44.1kHz PCM AudioStreamWav buffers on startup using FM metallic bells,
/// filtered noise sweeps, and sub-bass drops so every sword clash, Shunpo blink, Cero beam,
/// and Bankai release sounds punchy out-of-the-box with zero external audio files.
/// </summary>
public partial class ProceduralAnimeAudio : Node
{
    private const int SampleRate = 44100;
    private readonly Dictionary<AnimeSfxKind, AudioStreamWav> _streams = new();
    private readonly List<AudioStreamPlayer> _pool = new();
    private int _poolIndex;
    private readonly AudioStreamWav[] _nightArc = new AudioStreamWav[4];

    public override void _Ready()
    {
        for (int i = 0; i < 8; i++)
        {
            var player = new AudioStreamPlayer { Name = $"sfx_voice_{i}", VolumeDb = -6.0f };
            AddChild(player);
            _pool.Add(player);
        }

        _streams[AnimeSfxKind.SwordSlash] = BuildSwordSlash();
        _streams[AnimeSfxKind.SwordClash] = BuildSwordClash();
        _streams[AnimeSfxKind.PerfectParry] = BuildPerfectParry();
        _streams[AnimeSfxKind.ShunpoZip] = BuildShunpoZip();
        _streams[AnimeSfxKind.CeroCharge] = BuildCeroCharge();
        _streams[AnimeSfxKind.BeamRoar] = BuildBeamRoar();
        _streams[AnimeSfxKind.BankaiBurst] = BuildBankaiBurst();
        _streams[AnimeSfxKind.KidoChime] = BuildKidoChime();
        _streams[AnimeSfxKind.HitImpact] = BuildHitImpact();
        _streams[AnimeSfxKind.GargantaTear] = BuildGargantaTear();
        for(int n=0;n<4;n++)_nightArc[n]=BuildNightArc((n&1)!=0,(n&2)!=0);
        for(int i=0;i<SignatureSchools.Length;i++)
        {
            var variants=new AudioStreamWav[4];
            for(int n=0;n<4;n++)variants[n]=BuildSchoolSignature(i,(n&1)!=0,(n&2)!=0);
            _schoolSignatures[SignatureSchools[i]]=variants;
        }
    }

    public void Play(AnimeSfxKind kind, float pitchScale = 1.0f, float volumeDb = -5.0f)
    {
        if (!_streams.TryGetValue(kind, out AudioStreamWav? stream) || _pool.Count == 0)
            return;

        PlayStream(stream,pitchScale,volumeDb);
    }

    public void PlayNightArc(bool bankai,bool release)
    {
        int index=(bankai?1:0)+(release?2:0);
        if(_pool.Count>0 && _nightArc[index]!=null)
            PlayStream(_nightArc[index],1f,release?-6f:-5f);
    }

    // Per-school original sonic silhouettes. Each material uses its own partials,
    // noisy transient, contour and decay; Bankai extends weight, not volume.
    static readonly string[] SignatureSchools = ["Orchid Rain","Winter Veil","Spine Whip",
        "Red Loom","Still Mirror","Viper Reed","Ember Compass","Rime Crown"];
    readonly Dictionary<string,AudioStreamWav[]> _schoolSignatures=new();
    public void PlaySchoolSignature(string name,bool bankai,bool release,bool finisher)
    {
        if(name=="Night Arc"){ PlayNightArc(bankai,release); return; }
        int index=(bankai?1:0)+(release?2:0);
        if(_pool.Count>0 && _schoolSignatures.TryGetValue(name,out var variants))
            PlayStream(variants[index],finisher&&!release?.94f:1f,release?-7f:finisher?-5f:-7f);
    }

    private static AudioStreamWav BuildSchoolSignature(int school,bool peak,bool release)
    {
        var rng=new Random(911+school*71+(peak?17:0)+(release?23:0));
        float lo=0,mi=0,phi=0,sub=0;
        float duration=release?(peak?1.07f:.71f):(peak?.74f:.47f);
        // Fundamental, shimmer, grain, body and attack are distinct materials:
        // petals, quiet frost, articulated bones, stitches, glass, blade extension,
        // flame pressure and ice fracture. No voice or imported anime sample.
        (float hz,float glass,float grit,float bass,float decay)=school switch
        {
            0=>(1730f,.46f,.18f,.10f,12f),
            1=>(1440f,.54f,.07f,.07f,8f),
            2=>(440f,.10f,.44f,.38f,10f),
            3=>(890f,.28f,.34f,.25f,13f),
            4=>(1160f,.63f,.09f,.10f,10f),
            5=>(2180f,.11f,.31f,.19f,20f),
            6=>(135f,.02f,.62f,.54f,7f),
            _=>(620f,.47f,.28f,.33f,7.5f)
        };
        return Bake(duration,(t,dur)=>
        {
            float p=t/dur;
            float n=(float)(rng.NextDouble()*2-1);
            lo+=.024f*(n-lo);mi+=.28f*(n-mi);
            float air=(mi-lo)*1.8f;
            float lead=release?.18f:.026f;
            float hit=MathF.Max(0,t-lead);
            float pulse=t>=lead?MathF.Min(1,hit*1200f)*MathF.Exp(-hit*decay*(peak?.74f:1f)):0;
            float freq=hz*(peak?.69f:1f)*(school==5?1.1f+1.65f*MathF.Exp(-hit*39f):.76f+.48f*MathF.Exp(-hit*20f));
            phi+=MathF.Tau*freq/SampleRate;
            sub+=MathF.Tau*((peak?43:72)+(school==6?85:45)*MathF.Exp(-hit*19f))/SampleRate;
            float flutter=school switch
            {
                0=>.42f+.58f*MathF.Pow(MathF.Abs(MathF.Sin(hit*108f)),3),
                1=>.83f+.17f*MathF.Sin(hit*43f),
                2=>.24f+.76f*MathF.Pow(MathF.Abs(MathF.Sin(hit*(peak?64f:91f))),8),
                3=>.35f+.65f*MathF.Abs(MathF.Sin(hit*83f)),
                4=>.67f+.33f*MathF.Sin(hit*24f),
                5=>MathF.Exp(-hit*15f),
                6=>.84f+.16f*MathF.Sin(hit*33f),
                _=>.42f+.58f*MathF.Abs(MathF.Sin(hit*51f))
            };
            float partial=(MathF.Sin(phi)+.57f*MathF.Sin(phi*1.71f)+.33f*MathF.Sin(phi*2.47f))*.48f;
            float ring=partial*glass*flutter;
            float grain=(school==6?lo*.6f+air:air)*grit*flutter;
            float body=MathF.Sin(sub)*bass*(peak?1.22f:1f);
            float snap=t>=lead?(n-mi)*MathF.Exp(-hit*(school==5?96f:65f))*.22f:0;
            float windup=release&&t<lead?MathF.Sin(t/lead*MathF.PI)*(.10f*air+.09f*MathF.Sin(phi)):0;
            float tail=(school==4||school==1||school==7)?MathF.Sin(phi*3.19f)*glass*.12f*MathF.Exp(-hit*4f)*MathF.Min(1,hit*130f):0;
            float fade=MathF.Min(1,t*1400f)*MathF.Min(1,(1-p)*13f);
            return (windup+pulse*(ring+grain+body)+snap+tail)*fade*.91f;
        });
    }

    void PlayStream(AudioStreamWav stream,float pitchScale,float volumeDb)
    {
        AudioStreamPlayer voice = _pool[_poolIndex];
        _poolIndex = (_poolIndex + 1) % _pool.Count;
        voice.Stream = stream;
        voice.PitchScale = pitchScale;
        voice.VolumeDb = volumeDb;
        voice.Play();
    }

    private static AudioStreamWav BuildSwordSlash()
    {
        var rng = new Random(101);
        return Bake(0.22f, (t, dur) =>
        {
            float env = MathF.Sin(MathF.PI * (t / dur)) * MathF.Exp(-t * 8f);
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            float sweep = MathF.Sin(MathF.Tau * (950f - 650f * (t / dur)) * t);
            return (noise * 0.55f + sweep * 0.45f) * env * 0.75f;
        });
    }

    private static AudioStreamWav BuildSwordClash()
    {
        var rng = new Random(202);
        return Bake(0.55f, (t, _) =>
        {
            // Rich inharmonic steel-blade FM clang
            float fastHit = MathF.Exp(-t * 45f) * (float)(rng.NextDouble() * 2.0 - 1.0) * 0.7f;
            float ringEnv = MathF.Exp(-t * 6.5f);
            float mod = MathF.Sin(MathF.Tau * 2410f * t) * 2.2f * MathF.Exp(-t * 14f);
            float steel =
                MathF.Sin(MathF.Tau * 1680f * t + mod) * 0.42f +
                MathF.Sin(MathF.Tau * 2890f * t) * 0.30f +
                MathF.Sin(MathF.Tau * 4320f * t) * 0.20f +
                MathF.Sin(MathF.Tau * 6150f * t) * 0.12f * MathF.Exp(-t * 16f);
            return (fastHit + steel * ringEnv) * 0.85f;
        });
    }

    private static AudioStreamWav BuildPerfectParry()
    {
        return Bake(0.45f, (t, _) =>
        {
            float env = MathF.Exp(-t * 7.5f);
            float chime = MathF.Sin(MathF.Tau * 2340f * t) * 0.5f
                        + MathF.Sin(MathF.Tau * 3510f * t) * 0.35f
                        + MathF.Sin(MathF.Tau * 5265f * t) * 0.25f;
            return chime * env * 0.8f;
        });
    }

    private static AudioStreamWav BuildShunpoZip()
    {
        var rng = new Random(303);
        float low=0,air=0,phase=0;
        return Bake(.24f,(t,dur)=>
        {
            // Original foley design: abrupt air displacement, narrow flutter
            // and a clean cutoff. A short low pressure hit follows the snap.
            float n=(float)(rng.NextDouble()*2.0-1.0);
            low+=.09f*(n-low);air+=.47f*(n-air);
            float hiss=(air-low)*2.1f;
            float p=t/dur, shape=MathF.Exp(-t*29f);
            phase+=MathF.Tau*(630f+2780f*MathF.Exp(-t*40f))/SampleRate;
            float snap=MathF.Sin(phase)*MathF.Exp(-t*50f);
            float puff=MathF.Sin(MathF.Tau*(70f*t+2.15f*(1-MathF.Exp(-t*24f))))*MathF.Exp(-t*27f);
            float cloth=hiss*MathF.Exp(-MathF.Abs(t-.041f)*32f);
            float fade=MathF.Min(1,t*1200f)*MathF.Min(1,(1-p)*16f);
            return (snap*.17f+puff*.42f+cloth*.4f+hiss*shape*.26f)*fade;
        });
    }

    // Night Arc has an independently authored sonic silhouette at each stage:
    // high, airy blade sweep for Shikai; low, gritty pressure cut for Bankai.
    // Attack and activation mix separate layers rather than stretching the
    // same generic chime. All sounds are generated from scratch in this file.
    private static AudioStreamWav BuildNightArc(bool peak,bool release)
    {
        var rng=new Random(412+(peak?13:0)+(release?91:0));
        float low=0,mid=0,phi=0,ring=0,sub=0;
        float duration=release?(peak?.98f:.73f):(peak?.68f:.45f);
        return Bake(duration,(t,dur)=>
        {
            float p=t/dur;
            float n=(float)(rng.NextDouble()*2-1);
            low+=.018f*(n-low);mid+=.24f*(n-mid);
            float air=(mid-low)*1.75f;
            float tick=n-mid;
            float lead=release?.19f:.035f;
            float hit=MathF.Max(0,t-lead);
            float before=release && t<lead ? MathF.Sin(t/lead*MathF.PI)*.17f:0;
            float envelope=t>=lead?MathF.Min(1,hit*900f)*MathF.Exp(-hit*(peak?6.9f:10f)):0;
            float pressure=t>=lead?MathF.Min(1,hit*270f)*MathF.Exp(-hit*(peak?7f:14f)):0;
            float decay=MathF.Exp(-hit*(peak?6.8f:9.8f));
            float hz=(peak?225f:790f)+(peak?620f:1550f)*decay;
            phi+=MathF.Tau*hz/SampleRate;
            ring+=MathF.Tau*(peak?910f:2110f)/SampleRate;
            sub+=MathF.Tau*((peak?42f:78f)+(peak?93f:54f)*MathF.Exp(-hit*18f))/SampleRate;
            float edge=(MathF.Sin(phi)*.36f+MathF.Sin(2.11f*phi+.6f*MathF.Sin(ring))*.18f);
            float sweep=air*(peak?.28f:.34f)+edge;
            float body=MathF.Sin(sub)*pressure*(peak?.56f:.26f);
            float metal=(MathF.Sin(ring)+.35f*MathF.Sin(ring*1.67f))*.12f*envelope;
            float transient=t>=lead?tick*MathF.Exp(-hit*73f)*.18f:0;
            float trail=air*pressure*.19f*(1-p)+low*pressure*.12f;
            float pre=before*(.7f*MathF.Sin(phi)+.3f*air);
            float fade=MathF.Min(1,t*1400f)*MathF.Min(1,(1-p)*12f);
            return (pre+sweep*envelope+body+metal+transient+trail)*fade*.86f;
        });
    }

    private static AudioStreamWav BuildCeroCharge()
    {
        return Bake(0.75f, (t, dur) =>
        {
            float p = t / dur;
            float freq = 220f + 980f * p * p;
            float tremolo = 0.75f + 0.25f * MathF.Sin(MathF.Tau * 28f * t);
            float tone = MathF.Sin(MathF.Tau * freq * t) * 0.55f + MathF.Sin(MathF.Tau * freq * 1.5f * t) * 0.30f;
            return tone * tremolo * p * 0.75f;
        });
    }

    private static AudioStreamWav BuildBeamRoar()
    {
        var rng = new Random(404);
        return Bake(0.85f, (t, dur) =>
        {
            float p = t / dur;
            float env = MathF.Min(1f, t * 25f) * (1f - p * 0.75f);
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            float bass = MathF.Sin(MathF.Tau * (95f - 30f * p) * t);
            float plasma = MathF.Sin(MathF.Tau * (380f + 90f * MathF.Sin(t * 40f)) * t);
            return (noise * 0.35f + bass * 0.45f + plasma * 0.25f) * env * 0.85f;
        });
    }

    private static AudioStreamWav BuildBankaiBurst()
    {
        var rng = new Random(505);
        return Bake(1.05f, (t, dur) =>
        {
            float p = t / dur;
            float subDrop = MathF.Sin(MathF.Tau * (115f * MathF.Exp(-t * 2.4f) + 36f) * t) * MathF.Exp(-t * 2.2f);
            float pressure = (float)(rng.NextDouble() * 2.0 - 1.0) * MathF.Exp(-t * 3.8f) * 0.35f;
            float aura = MathF.Sin(MathF.Tau * 520f * t) * MathF.Sin(MathF.Tau * 12f * t) * (1f - p) * 0.25f;
            return (subDrop * 0.75f + pressure + aura) * 0.90f;
        });
    }

    private static AudioStreamWav BuildKidoChime()
    {
        return Bake(0.40f, (t, _) =>
        {
            float env = MathF.Exp(-t * 6.0f);
            float chord = MathF.Sin(MathF.Tau * 880f * t) * 0.4f
                        + MathF.Sin(MathF.Tau * 1320f * t) * 0.35f
                        + MathF.Sin(MathF.Tau * 1760f * t) * 0.25f;
            return chord * env * 0.65f;
        });
    }

    private static AudioStreamWav BuildHitImpact()
    {
        var rng = new Random(606);
        return Bake(0.18f, (t, _) =>
        {
            float thud = MathF.Sin(MathF.Tau * (135f * MathF.Exp(-t * 24f) + 45f) * t) * MathF.Exp(-t * 18f);
            float crunch = (float)(rng.NextDouble() * 2.0 - 1.0) * MathF.Exp(-t * 32f) * 0.55f;
            return (thud * 0.75f + crunch) * 0.90f;
        });
    }

    private static AudioStreamWav BuildGargantaTear()
    {
        var rng = new Random(707);
        return Bake(0.65f, (t, dur) =>
        {
            float p = t / dur;
            float env = MathF.Sin(MathF.PI * p);
            float warp = MathF.Sin(MathF.Tau * (180f + 420f * MathF.Sin(p * MathF.PI)) * t);
            float staticTear = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.38f;
            return (warp * 0.52f + staticTear) * env * 0.80f;
        });
    }

    private static AudioStreamWav Bake(float durationSec, Func<float, float, float> sampleFn)
    {
        int sampleCount = Math.Max(1, (int)(SampleRate * durationSec));
        byte[] pcm = new byte[sampleCount * 2];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / SampleRate;
            float val = Math.Clamp(sampleFn(t, durationSec), -1f, 1f);
            short s16 = (short)(val * 32760f);
            pcm[i * 2] = (byte)(s16 & 0xFF);
            pcm[i * 2 + 1] = (byte)((s16 >> 8) & 0xFF);
        }

        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = SampleRate,
            Stereo = false,
            Data = pcm
        };
    }
}
