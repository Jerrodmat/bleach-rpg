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
    }

    public void Play(AnimeSfxKind kind, float pitchScale = 1.0f, float volumeDb = -5.0f)
    {
        if (!_streams.TryGetValue(kind, out AudioStreamWav? stream) || _pool.Count == 0)
            return;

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
        return Bake(0.24f, (t, dur) =>
        {
            float p = t / dur;
            float env = MathF.Exp(-t * 14f);
            float snap = MathF.Sin(MathF.Tau * (140f + 2200f * p * p) * t) * 0.55f;
            float air = (float)(rng.NextDouble() * 2.0 - 1.0) * MathF.Exp(-t * 22f) * 0.45f;
            float sub = MathF.Sin(MathF.Tau * 75f * t) * MathF.Exp(-t * 18f) * 0.5f;
            return (snap + air + sub) * env * 0.85f;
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
