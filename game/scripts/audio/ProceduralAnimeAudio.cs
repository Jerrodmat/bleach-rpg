using Godot;
using System;
using System.Collections.Generic;
using System.IO;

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
/// Original layered combat sound synthesis, prewarmed 16-bit PCM. Existing game
/// cues and pooled voices are retained. No external recordings, playback clocks,
/// game-state changes or third-party audio dependencies.
/// </summary>
public partial class ProceduralAnimeAudio : Node
{
    readonly record struct SoundKey(InkSoundSynth.Voice Voice,bool Peak,bool Release,bool Finisher,int HollowBand);
    static readonly Dictionary<SoundKey,byte[]> BakedPcm=new();
    const string BankPath="res://audio/ink-v3.dat";
    static bool bankChecked;
    readonly Dictionary<AnimeSfxKind,AudioStreamWav> _streams=new();
    readonly Dictionary<SoundKey,AudioStreamWav> _signatureStreams=new();
    readonly Dictionary<InkSoundSynth.Voice,AudioStreamWav> _stepStreams=new();
    readonly Dictionary<InkSoundSynth.Voice,AudioStreamWav> _basicStreams=new();
    AudioStreamWav? _nightDemi,_nightReforged,_quincyRoyalPeak,_granReyDischarge,_nightJujisho,_nightDemiFinale;
    readonly AudioStreamWav?[] _tollBells=new AudioStreamWav?[3];
    readonly AudioStreamWav[] _guardianVictories=new AudioStreamWav[3];
    readonly AudioStreamWav?[] _groundFootfalls=new AudioStreamWav?[4];
    readonly AudioStreamWav?[] _guardPressureTells=new AudioStreamWav?[3];
    readonly AudioStreamWav?[] _guardianProjectiles=new AudioStreamWav?[3];
    AudioStreamWav? _mawRoar,_mawRasp,_benihimeWardContact,_sooFinale,_zankaActivation,_orchidTorrent,_rimeHoldFinale,_hakkaFrostFinale;
    AudioStreamWav? _benihimeRestructure,_orchidBankaiReveal;
    readonly AudioStreamWav?[] _shinsoStroke=new AudioStreamWav?[4];
    readonly AudioStreamWav?[] _bookRewrite=new AudioStreamWav?[2];
    readonly AudioStreamWav?[] _antithesisExchange=new AudioStreamWav?[2];
    readonly AudioStreamWav?[] _nozarashiCleaverFinale=new AudioStreamWav?[2];
    readonly AudioStreamWav?[] _arroganteDecayFinale=new AudioStreamWav?[2];
    readonly AudioStreamWav?[] _wolfPackFinale=new AudioStreamWav?[2];
    readonly AudioStreamWav?[] _desgarronFinale=new AudioStreamWav?[2];
    readonly AudioStreamWav?[] _harribelWaterFinale=new AudioStreamWav?[4];
    readonly AudioStreamWav?[] _evolution=new AudioStreamWav?[5];
    AudioStreamWav? _reiatsuSuppress,_reiatsuBurst,_guardianCeroIgnition,_kyokaReveal;
    AudioStreamWav? _senkaimonGate,_gargantaGate;
    AudioStreamWav? _acceptedBladeContact;
    readonly AudioStreamWav?[] _acceptedCounters=new AudioStreamWav?[4];
    readonly AudioStreamWav?[] _ordinaryThreats=new AudioStreamWav?[3];
    readonly AudioStreamWav?[] _ordinaryFieldCasts=new AudioStreamWav?[4];
    AudioStreamWav? _beamStruggle,_beamStruggleCollapse;
    internal readonly record struct BeamStruggleLease(int Voice,ulong Sequence);
    const int PoolSize=8;
    readonly List<AudioStreamPlayer> _pool=new();
    // Metadata is fixed to the existing eight voices; no allocations per cue.
    readonly bool[] _protectedVoice=new bool[PoolSize];
    readonly ulong[] _voiceOrder=new ulong[PoolSize];
    ulong _voiceSequence;
    int _poolIndex;
    static readonly string[] SignatureSchools=["Night Arc","Orchid Rain","Winter Veil","Spine Whip",
        "Red Loom","Still Mirror","Viper Reed","Ember Compass","Rime Crown"];
    static readonly InkSoundSynth.Voice[] GenericVoices=[
        InkSoundSynth.Voice.Slash, InkSoundSynth.Voice.Clash, InkSoundSynth.Voice.Parry,
        InkSoundSynth.Voice.FlashStep, InkSoundSynth.Voice.Charge, InkSoundSynth.Voice.Beam,
        InkSoundSynth.Voice.Release, InkSoundSynth.Voice.Chime, InkSoundSynth.Voice.Impact,
        InkSoundSynth.Voice.Portal];

    public override void _Ready()
    {
        LoadPrebakedBank();
        for(int i=0;i<PoolSize;i++)
        {
            var player=new AudioStreamPlayer{Name=$"sfx_voice_{i}",VolumeDb=-6f};
            AddChild(player);_pool.Add(player);
        }
        foreach(AnimeSfxKind kind in Enum.GetValues<AnimeSfxKind>())
            _streams[kind]=Build(new(GenericVoices[(int)kind],false,false,false,0));
        // Three short first-clear reward motifs on the existing ordinary pool.
        for(int i=0;i<_guardianVictories.Length;i++)
            _guardianVictories[i]=new AudioStreamWav
            {Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
                Data=InkGuardianVictoryCue.Compose(i)};
        // Three prewarmed actual Returning Toll bronze-note voices.
        for(int i=0;i<_tollBells.Length;i++)
            if(InkTollBellCue.Compose(i) is {} pcm)
                _tollBells[i]=new AudioStreamWav
                {Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,Data=pcm};
        // Four short ordinary native-footfall PCM resources, not a loop.
        for(int i=0;i<_groundFootfalls.Length;i++)
            _groundFootfalls[i]=new AudioStreamWav
            {Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
                Data=InkGroundFootfallCue.Compose(i)};
        // All named signature material families are baked up front. Each has
        // a normal, finale and release for ordinary/advanced forms; shared
        // material families avoid generating redundant clips for 209 schools.
        foreach(InkSoundSynth.Voice voice in Enum.GetValues<InkSoundSynth.Voice>())
        {
            // All movement and faction-specific physical basic one-shots are
            // in the production v3 prewarmed bank. No input-frame allocation.
            if(InkSoundSynth.IsStepVariant(voice))
            {
                _stepStreams[voice]=Build(new(voice,false,false,false,0));
                continue;
            }
            if(InkSoundSynth.IsCinematicBasic(voice))
            {
                _basicStreams[voice]=Build(new(voice,false,false,false,0));
                continue;
            }
            if((int)voice<=(int)InkSoundSynth.Voice.Portal)continue;
            bool hollow=(int)voice>=(int)InkSoundSynth.Voice.HollowClaw&&(int)voice<=(int)InkSoundSynth.Voice.HollowPull;
            foreach(int band in hollow?new[]{0,3,5}:new[]{0})
                for(int n=0;n<6;n++)
                {
                    bool peak=(n&1)!=0;
                    int mode=n/2;
                    SoundKey key=new(voice,peak,mode==2,mode==1,band);
                    _signatureStreams[key]=Build(key);
                }
        }
        // Fixed-size scene resources; the pinned bank stays
        // immutable and the accepted activation does no mixing/allocation.
        _nightDemi=BuildNightArcFusion(false);
        _nightReforged=BuildNightArcFusion(true);
        var mirrorFoley=InkKyokaMirrorPcm.Decode();
        _kyokaReveal=new AudioStreamWav
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
            Data=InkKyokaRevealCue.Compose(_signatureStreams[new(InkSoundSynth.Voice.Mirror,false,true,false,0)].Data,
                mirrorFoley.Crack,mirrorFoley.Scatter,mirrorFoley.Late)
        };
        byte[] getsugaOpen=_signatureStreams[new(InkSoundSynth.Voice.Getsuga,false,false,false,0)].Data;
        byte[] getsugaEnd=_signatureStreams[new(InkSoundSynth.Voice.Getsuga,false,false,true,0)].Data;
        byte[] swordWind=_streams[AnimeSfxKind.SwordSlash].Data;
        byte[] ceroDischarge=_signatureStreams[new(InkSoundSynth.Voice.ArrancarBeam,false,false,false,0)].Data;
        byte[] hollowPressure=_signatureStreams[new(InkSoundSynth.Voice.HollowVoid,true,false,true,5)].Data;
        _nightJujisho=new AudioStreamWav
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
            Data=InkNightArcFinaleCue.Compose(false,getsugaOpen,getsugaEnd,swordWind,ceroDischarge,hollowPressure)
        };
        _nightDemiFinale=new AudioStreamWav
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
            Data=InkNightArcFinaleCue.Compose(true,getsugaOpen,getsugaEnd,swordWind,ceroDischarge,hollowPressure)
        };
        var fate=_signatureStreams[new(InkSoundSynth.Voice.QuincyFate,true,true,false,0)];
        var choir=_signatureStreams[new(InkSoundSynth.Voice.QuincyChoir,true,true,false,0)];
        _quincyRoyalPeak=new AudioStreamWav
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
            Data=InkReleaseFusion.ComposeRoyal(fate.Data,choir.Data)
        };
        var beam=_signatureStreams[new(InkSoundSynth.Voice.ArrancarBeam,true,false,true,0)];
        var pressure=_signatureStreams[new(InkSoundSynth.Voice.HollowVoid,true,false,true,5)];
        _granReyDischarge=new AudioStreamWav
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
            Data=InkReleaseFusion.ComposeGranRey(beam.Data,pressure.Data)
        };
        byte[] charge=_streams[AnimeSfxKind.CeroCharge].Data;
        _guardianCeroIgnition=new AudioStreamWav
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
            Data=InkGuardianCeroIgnition.Compose(charge)
        };
        for(int family=0;family<_guardPressureTells.Length;family++)
            _guardPressureTells[family]=new AudioStreamWav
            {
                Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
                Data=InkGuardPressureSynth.Render(charge,family)
            };
        byte[] bowSnap=_basicStreams[InkSoundSynth.Voice.BasicBow].Data;
        byte[] reishiArrow=_signatureStreams[new(InkSoundSynth.Voice.QuincyArrow,false,false,false,0)].Data;
        byte[] reishiRain=_signatureStreams[new(InkSoundSynth.Voice.QuincyStorm,false,false,false,0)].Data;
        byte[] reishiChoir=_signatureStreams[new(InkSoundSynth.Voice.QuincyChoir,false,false,false,0)].Data;
        for(int family=0;family<_guardianProjectiles.Length;family++)
            _guardianProjectiles[family]=new AudioStreamWav
            {
                Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
                Data=InkGuardianProjectileCue.Compose(family,bowSnap,reishiArrow,reishiRain,reishiChoir)
            };
        _mawRoar=BuildMawWarning(true);
        _mawRasp=BuildMawWarning(false);
        _benihimeWardContact=new AudioStreamWav
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
            Data=InkReleaseFusion.ComposeBenihimeWard(_streams[AnimeSfxKind.HitImpact].Data,
                _signatureStreams[new(InkSoundSynth.Voice.Stitch,false,false,false,0)].Data,
                _signatureStreams[new(InkSoundSynth.Voice.FullbringShield,false,false,false,0)].Data)
        };
        _benihimeRestructure=new AudioStreamWav
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
            Data=InkBenihimeRestructureCue.Compose(
                _signatureStreams[new(InkSoundSynth.Voice.Stitch,true,false,true,0)].Data)
        };
        _sooFinale=new AudioStreamWav
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
            Data=InkReleaseFusion.ComposeSooFinale(
                _signatureStreams[new(InkSoundSynth.Voice.Bone,true,false,true,0)].Data,
                _streams[AnimeSfxKind.HitImpact].Data,
                _signatureStreams[new(InkSoundSynth.Voice.Flame,true,false,false,0)].Data)
        };
        _zankaActivation=new AudioStreamWav
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
            Data=InkReleaseFusion.ComposeZankaActivation(
                _signatureStreams[new(InkSoundSynth.Voice.Flame,true,true,false,0)].Data,
                _streams[AnimeSfxKind.BankaiBurst].Data)
        };
        _orchidBankaiReveal=new AudioStreamWav
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
            Data=InkOrchidBankaiRevealCue.Compose(
                _signatureStreams[new(InkSoundSynth.Voice.Petals,true,true,false,0)].Data)
        };
        _orchidTorrent=new AudioStreamWav
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
            Data=InkReleaseFusion.ComposeOrchidTorrent(
                _signatureStreams[new(InkSoundSynth.Voice.Petals,true,false,true,0)].Data,
                _streams[AnimeSfxKind.SwordSlash].Data)
        };
        _rimeHoldFinale=new AudioStreamWav
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
            Data=InkReleaseFusion.ComposeRimeHold(
                _signatureStreams[new(InkSoundSynth.Voice.IceDragon,true,false,true,0)].Data,
                InkIceCrackPcm.Decode(),
                _signatureStreams[new(InkSoundSynth.Voice.Frost,true,false,false,0)].Data)
        };
        _hakkaFrostFinale=new AudioStreamWav
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
            Data=InkHakkaFrostCue.Compose(
                _signatureStreams[new(InkSoundSynth.Voice.Frost,true,false,true,0)].Data,
                InkHakkaIcePcm.Decode(),
                _signatureStreams[new(InkSoundSynth.Voice.Frost,false,false,false,0)].Data)
        };
        // Four exact Shinsō/Kamishini steel timing resources, ordinary voice.
        for(int i=0;i<_shinsoStroke.Length;i++)
        {
            bool peak=(i&1)!=0,finisher=i>=2;
            _shinsoStroke[i]=new AudioStreamWav
            {
                Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
                Data=InkShinsoStrokeCue.Compose(
                    _signatureStreams[new(InkSoundSynth.Voice.Needle,peak,false,finisher,0)].Data,
                    _streams[AnimeSfxKind.SwordSlash].Data,peak,finisher)
            };
        }
        // Four distinct authored water finals; original V3 and other water
        // family cues remain immutable. Prewarm at scene load only.
        for(int i=0;i<_harribelWaterFinale.Length;i++)
        {
            bool peak=(i&1)!=0;
            _harribelWaterFinale[i]=new AudioStreamWav
            {
                Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
                Data=InkHarribelWaterCue.Compose(_signatureStreams[new(InkSoundSynth.Voice.ArrancarWater,peak,false,true,0)].Data,
                    i>=2,peak)
            };
        }
        // Existing single admitted Pantera finale carries its original
        // overlapping blade-edge wash; all other Claw family stays pinned.
        for(int i=0;i<_desgarronFinale.Length;i++)
            _desgarronFinale[i]=new AudioStreamWav
            {
                Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
                Data=InkDesgarronCue.Compose(_signatureStreams[new(InkSoundSynth.Voice.ArrancarClaw,i!=0,false,true,0)].Data,
                    _streams[AnimeSfxKind.SwordSlash].Data,i!=0)
            };
        for(int i=0;i<_arroganteDecayFinale.Length;i++)
            _arroganteDecayFinale[i]=new AudioStreamWav
            {
                Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
                Data=InkArroganteDecayCue.Compose(_signatureStreams[new(InkSoundSynth.Voice.ArrancarDecay,i!=0,false,true,0)].Data,i!=0)
            };
        byte[] wolfPressure=_signatureStreams[new(InkSoundSynth.Voice.HollowMaw,false,false,false,5)].Data;
        for(int i=0;i<_wolfPackFinale.Length;i++)
            _wolfPackFinale[i]=new AudioStreamWav
            {
                Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
                Data=InkLosLobosCue.Compose(_signatureStreams[new(InkSoundSynth.Voice.ArrancarSonic,i!=0,false,true,0)].Data,
                    wolfPressure,i!=0)
            };
        byte[] pressureReveal=_streams[AnimeSfxKind.BankaiBurst].Data;
        byte[] pressureAir=_streams[AnimeSfxKind.CeroCharge].Data;
        byte[] inwardPressure=_signatureStreams[new(InkSoundSynth.Voice.HollowPull,false,false,false,0)].Data;
        byte[] shockPressure=_streams[AnimeSfxKind.HitImpact].Data;
        for(int i=0;i<_bookRewrite.Length;i++)
            _bookRewrite[i]=new AudioStreamWav
            {
                Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
                Data=InkBookRewriteCue.Compose(_signatureStreams[new(InkSoundSynth.Voice.FullbringPage,i!=0,false,true,0)].Data,
                    _signatureStreams[new(InkSoundSynth.Voice.FullbringPage,i!=0,false,false,0)].Data,i!=0)
            };
        for(int i=0;i<_antithesisExchange.Length;i++)
            _antithesisExchange[i]=new AudioStreamWav
            {
                Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
                Data=InkAntithesisExchangeCue.Compose(_signatureStreams[new(InkSoundSynth.Voice.QuincyFate,i!=0,false,true,0)].Data,
                    _signatureStreams[new(InkSoundSynth.Voice.QuincyFate,i!=0,false,false,0)].Data,i!=0)
            };
        for(int i=0;i<_nozarashiCleaverFinale.Length;i++)
            _nozarashiCleaverFinale[i]=new AudioStreamWav
            {
                Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
                Data=InkNozarashiCleaverCue.Compose(_signatureStreams[new(InkSoundSynth.Voice.Bone,i!=0,false,true,0)].Data,
                    swordWind,shockPressure,i!=0)
            };
        _beamStruggle=new AudioStreamWav
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
            Data=InkBeamStruggleCue.Struggle(_streams[AnimeSfxKind.BeamRoar].Data)
        };
        _beamStruggleCollapse=new AudioStreamWav
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
            Data=InkBeamStruggleCue.Collapse(inwardPressure,pressureAir)
        };
        byte[] fieldSonic=_signatureStreams[new(InkSoundSynth.Voice.ArrancarSonic,false,false,false,0)].Data;
        byte[] fieldMirror=_signatureStreams[new(InkSoundSynth.Voice.Mirror,false,false,false,0)].Data;
        byte[] fieldNeedle=_signatureStreams[new(InkSoundSynth.Voice.Needle,false,false,false,0)].Data;
        for(int family=0;family<_ordinaryFieldCasts.Length;family++)
            _ordinaryFieldCasts[family]=new AudioStreamWav
            {
                Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
                Data=InkOrdinaryCastCue.Compose(family,pressureAir,inwardPressure,fieldSonic,fieldMirror,fieldNeedle,swordWind)
            };
        byte[] ordinaryClaw=_basicStreams[InkSoundSynth.Voice.BasicClaw].Data;
        byte[] ordinaryEdge=_signatureStreams[new(InkSoundSynth.Voice.HollowClaw,false,false,false,0)].Data;
        byte[] ordinaryMaw=_signatureStreams[new(InkSoundSynth.Voice.HollowMaw,false,false,false,0)].Data;
        for(int family=0;family<_ordinaryThreats.Length;family++)
            _ordinaryThreats[family]=new AudioStreamWav
            {
                Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
                Data=InkOrdinaryThreatCue.Compose(family,ordinaryClaw,ordinaryEdge,ordinaryMaw,inwardPressure)
            };
        static AudioStreamWav AcceptedClip(byte[] pcm)=>new()
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,Data=pcm
        };
        _acceptedBladeContact=AcceptedClip(InkAcceptedContactCue.Blade(swordWind,shockPressure));
        _acceptedCounters[0]=AcceptedClip(InkAcceptedContactCue.Counter(_acceptedBladeContact.Data,shockPressure));
        _acceptedCounters[1]=AcceptedClip(InkAcceptedContactCue.Counter(_basicStreams[InkSoundSynth.Voice.BasicArrowImpact].Data,shockPressure));
        _acceptedCounters[2]=AcceptedClip(InkAcceptedContactCue.Counter(_basicStreams[InkSoundSynth.Voice.BasicClawImpact].Data,shockPressure));
        _acceptedCounters[3]=AcceptedClip(InkAcceptedContactCue.Counter(_basicStreams[InkSoundSynth.Voice.BasicFistImpact].Data,shockPressure));
        byte[] gateWood=InkRealmWoodPcm.Decode(),gateBell=_streams[AnimeSfxKind.KidoChime].Data,
            gatePortal=_streams[AnimeSfxKind.GargantaTear].Data;
        _senkaimonGate=new AudioStreamWav
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
            Data=InkRealmGateCue.Compose(false,gateWood,gateBell,gatePortal,pressureAir,inwardPressure)
        };
        _gargantaGate=new AudioStreamWav
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
            Data=InkRealmGateCue.Compose(true,gateWood,gateBell,gatePortal,pressureAir,inwardPressure)
        };
        _reiatsuSuppress=new AudioStreamWav
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
            Data=InkReiatsuCue.Compose(false,pressureReveal,pressureAir,inwardPressure,shockPressure)
        };
        _reiatsuBurst=new AudioStreamWav
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
            Data=InkReiatsuCue.Compose(true,pressureReveal,pressureAir,inwardPressure,shockPressure)
        };
        byte[] Material(InkSoundSynth.Voice voice,bool peak,bool release,bool finale,int band)=>
            _signatureStreams[new(voice,peak,release,finale,band)].Data;
        for(int stage=1;stage<=_evolution.Length;stage++)
        {
            var (main,accent)=stage switch
            {
                1=>(Material(InkSoundSynth.Voice.HollowClaw,false,true,false,0),
                    _basicStreams[InkSoundSynth.Voice.BasicClawImpact].Data),
                2=>(Material(InkSoundSynth.Voice.HollowMaw,false,true,false,0),
                    Material(InkSoundSynth.Voice.Bone,true,true,false,0)),
                3=>(Material(InkSoundSynth.Voice.HollowMaw,true,true,false,3),
                    Material(InkSoundSynth.Voice.HollowMaw,true,true,false,5)),
                4=>(Material(InkSoundSynth.Voice.HollowClaw,true,true,false,3),
                    Material(InkSoundSynth.Voice.HollowClaw,true,false,true,3)),
                _=>(Material(InkSoundSynth.Voice.HollowVoid,true,true,false,5),
                    Material(InkSoundSynth.Voice.HollowPull,true,true,false,5))
            };
            _evolution[stage-1]=new AudioStreamWav
            {
                Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=InkSoundSynth.SampleRate,Stereo=false,
                Data=InkEvolutionCue.Compose(stage,main,accent)
            };
        }
    }

    static AudioStreamWav BuildMawWarning(bool teeth)=>new()
    {
        Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=22050,Stereo=false,
        Data=InkMawRoarPcm.Decode(teeth)
    };

    AudioStreamWav BuildNightArcFusion(bool reforged)
    {
        var wind=_signatureStreams[new(InkSoundSynth.Voice.Getsuga,reforged,true,false,0)];
        var pressure=_signatureStreams[new(InkSoundSynth.Voice.HollowVoid,true,true,false,5)];
        return new AudioStreamWav
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,
            MixRate=InkSoundSynth.SampleRate,Stereo=false,
            Data=InkReleaseFusion.Compose(wind.Data,pressure.Data,reforged)
        };
    }

    // Static PCM caching avoids re-synthesizing the same sound banks when
    // returning to a character or scene. Godot stream resources remain local to
    // the actual scene, and the cache contains only immutable generated bytes.
    static void LoadPrebakedBank()
    {
        if(bankChecked)return;
        bankChecked=true;
        // AudioStreamWav resources are still constructed scene-locally by Build.
        // V3 contains offline-mixed original design and CC0 recorded foley.
        // V2 remains an independent historical reference, not a runtime bank.
        if(!Godot.FileAccess.FileExists(BankPath))
        {
            GD.Print("Ink audio: no pre-baked bank; synthesizing development fallback.");
            return;
        }
        byte[] bytes=Godot.FileAccess.GetFileAsBytes(BankPath);
        if(bytes.Length<=0||bytes.Length>InkSoundBank.MaxBankBytes)
        {
            GD.PushWarning("Ink audio bank unreadable or oversized; using synthesis fallback.");
            return;
        }
        using var input=new MemoryStream(bytes,writable:false);
        if(!InkSoundBank.TryReadCinematic(input,out var bank))
        {
            GD.PushWarning("Ink audio bank invalid or stale; using synthesis fallback.");
            return;
        }
        foreach(var entry in bank)
        {
            var k=entry.Key;
            BakedPcm[new SoundKey(k.Voice,k.Peak,k.Release,k.Finisher,k.HollowBand)]=entry.Value;
        }
        GD.Print($"Ink audio: loaded {bank.Count} pre-baked PCM cues.");
    }

    static AudioStreamWav Build(SoundKey key)
    {
        if(!BakedPcm.TryGetValue(key,out byte[]? pcm))
        {
            pcm=InkCinematicSynth.Render(key.Voice,key.Peak,key.Release,key.Finisher,key.HollowBand).Pcm;
            BakedPcm[key]=pcm;
        }
        return new AudioStreamWav
        {
            Format=AudioStreamWav.FormatEnum.Format16Bits,
            MixRate=InkSoundSynth.SampleRate,
            Stereo=false,
            Data=pcm
        };
    }

    // Actual first story guardian clear owns one ordinary resolving
    // motif, not a second attack/hit or protected transformation voice.
    internal void PlayGuardianFirstClear(int realm)
    {
        if(_pool.Count!=0&&realm>=0&&realm<_guardianVictories.Length)
            PlayStream(_guardianVictories[realm],1,-11f);
    }

    // One phase-level bell instead of the former simultaneous generic
    // body hit and chime. Real Hurt/guard/parry remains an independent owner.
    internal bool PlayReturningTollBell(int beat)
    {
        if(_pool.Count==0||beat<0||beat>=_tollBells.Length||_tollBells[beat] is not {} clip)return false;
        PlayStream(clip,1,-5);
        return true;
    }

    internal void PlayGroundFootfall(bool granular,bool right,bool sprint,bool guard)
    {
        if(_pool.Count==0||_groundFootfalls[(granular?2:0)+(right?1:0)] is not {} clip)return;
        // The existing ordinary pool cannot evict protected releases.
        // At a dense mix, do not steal an already audible combat transient
        // just to report a low-priority sole. No new pool or voice.
        bool free=false;foreach(var p in _pool)if(!p.Playing){free=true;break;}
        if(!free)return;
        PlayStream(clip,guard?.92f:sprint?1.08f:1f,guard?-23:sprint?-16:-19);
    }

    public void Play(AnimeSfxKind kind,float pitchScale=1f,float volumeDb=-5f)
    {
        if(_pool.Count>0&&_streams.TryGetValue(kind,out AudioStreamWav? stream))
            PlayStream(stream,pitchScale,volumeDb,kind is AnimeSfxKind.CeroCharge or AnimeSfxKind.BankaiBurst);
    }

    // One actual ordinary pool slot; no additional player, protected
    // flag or voice stealing policy. The exact sequence is a lease, not
    // permission to stop whichever sound later reuses this player.
    internal BeamStruggleLease? PlayBeamStruggle()
    {
        if(_beamStruggle==null){Play(AnimeSfxKind.BeamRoar,1,-8);return null;}
        int index=PlayStream(_beamStruggle,1f,-8f);
        return index>=0?new BeamStruggleLease(index,_voiceOrder[index]):null;
    }
    internal void StopBeamStruggle(BeamStruggleLease? lease)
    {
        if(lease is not {} owner||owner.Voice<0||owner.Voice>=_pool.Count||
            _voiceOrder[owner.Voice]!=owner.Sequence||_pool[owner.Voice].Stream!=_beamStruggle)return;
        _pool[owner.Voice].Stop();
        _pool[owner.Voice].Stream=null;
    }
    internal void PlayBeamStruggleCollapse()
    {
        if(_pool.Count!=0&&_beamStruggleCollapse!=null)PlayStream(_beamStruggleCollapse,1f,-12f);
    }

    // Real ordinary field ignition/discharge only; existing ordinary pool
    // budget, never a protected boss warning or a body-contact substitute.
    internal void PlayOrdinaryCast(bool hado,bool discharge)
    {
        int family=(hado?2:0)+(discharge?1:0);
        if(_pool.Count==0||_ordinaryFieldCasts[family] is not {} stream)return;
        PlayStream(stream,1f,family switch{0=>-12f,1=>-9f,2=>-13f,_=>-10f});
    }

    // Quiet ordinary near threat. The existing regular pool cannot steal a
    // protected boss tell, Bankai release, or other committed long cue.
    internal void PlayOrdinaryThreat(int family)
    {
        if(_pool.Count==0||family<0||family>=_ordinaryThreats.Length||_ordinaryThreats[family] is not {} stream)return;
        PlayStream(stream,1f,family==0?-12f:-13f);
    }

    // Successful solo gate travel owns exactly one ordinary transition.
    // This is deliberately not a generic scene load or combat tear cue.
    internal void PlayRealmGate(bool garganta)
    {
        var stream=garganta?_gargantaGate:_senkaimonGate;
        if(_pool.Count!=0&&stream!=null)PlayStream(stream,1f,garganta?-10f:-12f);
    }

    // Same original categories: concealment ordinary and an actual
    // pressure burst committed/protected. No cue on an expiry or failure.
    internal bool PlayReiatsu(bool burst)
    {
        var stream=burst?_reiatsuBurst:_reiatsuSuppress;
        if(_pool.Count==0||stream==null)return false;
        PlayStream(stream,burst?1.36f:.68f,burst?-10f:-12f,burst);
        return true;
    }

    // Same one committed Choir warning voice, original pitch and gain.
    // No effect on the generic Charge or the separate actual discharge.
    internal bool PlayGuardianCeroTell()
    {
        if(_pool.Count==0||_guardianCeroIgnition==null)return false;
        PlayStream(_guardianCeroIgnition,.60f,-7.5f,true);
        return true;
    }

    // One real guard-pressure commitment owns a sustained tell. Protect
    // the accepted warning from ordinary hit/step voice stealing.
    internal bool PlayGuardPressureTell(int family)
    {
        if(_pool.Count==0||family<0||family>=_guardPressureTells.Length||
            _guardPressureTells[family] is not {} stream)return false;
        PlayStream(stream,1f,family switch{0=>-10.25f,1=>-11.5f,_=>-11.25f},true);
        return true;
    }

    // The already committed projectile reaches its real discharge frame.
    // Its separate actual Hurt/guard cue is still owned by the hit path.
    internal bool PlayGuardianProjectile(int family)
    {
        if(_pool.Count==0||family<0||family>=_guardianProjectiles.Length||
            _guardianProjectiles[family] is not {} stream)return false;
        PlayStream(stream,.95f,-6);
        return true;
    }

    // The real once-per-survivor Maw Basin commitment is a creature
    // call, never a second beam crash before the actual impact.
    internal bool PlayMawWarning(bool teeth)
    {
        var stream=teeth?_mawRoar:_mawRasp;
        if(_pool.Count==0||stream==null)return false;
        PlayStream(stream,1f,teeth?-9f:-10.25f,true);
        return true;
    }

    internal bool PlayBenihimeWardContact()
    {
        if(_pool.Count==0||_benihimeWardContact==null)return false;
        // Same ordinary voice, gain and pitch as the original body contact.
        PlayStream(_benihimeWardContact,1f,-5f);
        return true;
    }

    public void PlayMovementStep(int form,bool secondKick)
    {
        if(_pool.Count==0)return;
        if(form==1){Play(AnimeSfxKind.ShunpoZip);return;}
        var (voice,pitch,volume)=form switch
        {
            2=>(InkSoundSynth.Voice.StepReishi,1f,-9f),
            3=>(InkSoundSynth.Voice.StepSonido,.94f,-5f),
            5=>(InkSoundSynth.Voice.StepSonido,1.02f,-6f),
            4=>(InkSoundSynth.Voice.StepBringer,secondKick?1.06f:.96f,secondKick?-8f:-9f),
            _=>(InkSoundSynth.Voice.StepDodge,1f,-10f)
        };
        if(_stepStreams.TryGetValue(voice,out var stream))PlayStream(stream,pitch,volume);
    }

    // A real travel-speed crossing or enemy pursuit owns this one-shot.
    // Do not re-use the Soul Reaper zip for another origin's acceleration.
    // Preserve the caller's timing and Soul Reaper mix; relative trims
    // level-match the existing v3 dry movement families approximately.
    internal void PlayTraversalAccent(int origin,float pitch,float volume)
    {
        if(origin==1){Play(AnimeSfxKind.ShunpoZip,pitch,volume);return;}
        var (voice,ratio,trim)=origin switch
        {
            2=>(InkSoundSynth.Voice.StepReishi,1f,-2f),
            3=>(InkSoundSynth.Voice.StepSonido,.94f,-1.5f),
            5=>(InkSoundSynth.Voice.StepSonido,1.02f,-1.5f),
            4=>(InkSoundSynth.Voice.StepBringer,.96f,1.25f),
            _=>(InkSoundSynth.Voice.StepDodge,1f,0f)
        };
        if(_pool.Count>0&&_stepStreams.TryGetValue(voice,out var stream))
            PlayStream(stream,pitch*ratio,volume+trim);
    }

    internal bool PlayHollowEvolution(int stage)
    {
        if(_pool.Count==0||stage is <1 or >5||_evolution[stage-1] is not {} stream)return false;
        // Same protected, accepted reveal owner and original -8dB gain.
        // Stage-specific rendered lengths follow existing visual durations.
        PlayStream(stream,1f,-8f,true);
        return true;
    }

    internal bool PlayZankaActivation()
    {
        if(_pool.Count==0||_zankaActivation==null)return false;
        // One committed V activation; keep existing pitch, volume and protection.
        PlayStream(_zankaActivation,1f,-7f,true);
        return true;
    }

    internal bool PlayHakkaFrostFinale()
    {
        if(_pool.Count==0||_hakkaFrostFinale==null)return false;
        PlayStream(_hakkaFrostFinale,1f,-5f); // existing ordinary finale
        return true;
    }

    internal bool PlayRimeHoldFinale()
    {
        if(_pool.Count==0||_rimeHoldFinale==null)return false;
        PlayStream(_rimeHoldFinale,1f,-5f);
        return true;
    }

    internal bool PlayOrchidBankaiReveal()
    {
        if(_pool.Count==0||_orchidBankaiReveal==null)return false;
        PlayStream(_orchidBankaiReveal,1f,-7f,true);
        return true;
    }

    internal bool PlayOrchidTorrent()
    {
        if(_pool.Count==0||_orchidTorrent==null)return false;
        PlayStream(_orchidTorrent,1f,-5f); // ordinary existing finale voice, not a release
        return true;
    }

    internal bool PlaySooFinale()
    {
        if(_pool.Count==0||_sooFinale==null)return false;
        PlayStream(_sooFinale,1f,-5f); // existing ordinary finale, not a protected release
        return true;
    }

    public void PlayNightArc(bool bankai,bool release)=>PlaySchoolSignature("Night Arc",bankai,release,false);

    internal bool PlayNightArcFusion(bool demi,bool reforged)
    {
        var stream=reforged?_nightReforged:demi?_nightDemi:null;
        if(_pool.Count==0||stream==null)return false;
        PlayStream(stream,1f,-6f,true); // Exactly one committed/priority activation.
        return true;
    }

    // Both use the existing ordinary finale voice and exact previous
    // gain/pitch. No extra dispatch when the visible second edge arrives.
    internal bool PlayNightArcTwinFinale(bool demi)
    {
        var stream=demi?_nightDemiFinale:_nightJujisho;
        if(_pool.Count==0||stream==null)return false;
        PlayStream(stream,demi?.94f:1f,demi?-8f:-5f);
        return true;
    }

    internal bool PlayShinsoStroke(bool peak,bool finisher)
    {
        if(_pool.Count==0||_shinsoStroke[(finisher?2:0)+(peak?1:0)] is not {} clip)return false;
        PlayStream(clip,1f,finisher?-5f:-7f);
        return true;
    }

    public void PlaySchoolSignature(string name,bool bankai,bool release,bool finisher)
    {
        if(Array.IndexOf(SignatureSchools,name)<0||_pool.Count==0)return;
        // Only the actual Shikai reveal owns the first reflection's
        // synchronized acoustic fracture. Existing attacks, Recall and
        // the explicitly fan-only peak remain on their original cues.
        if(name=="Still Mirror"&&!bankai&&release&&!finisher&&_kyokaReveal!=null)
        {
            PlayStream(_kyokaReveal,1f,-7f,true);
            return;
        }
        // True Bankai restructuring: the closure texture belongs inside
        // one existing admitted cast, never a later hit or heal event.
        if(name=="Red Loom"&&bankai&&!release&&finisher&&_benihimeRestructure!=null)
        {
            PlayStream(_benihimeRestructure,1f,-5f);
            return;
        }
        var key=new SoundKey(InkSoundSynth.ForSchool(name),bankai,release,finisher&&!release,0);
        if(!_signatureStreams.TryGetValue(key,out var stream))return;
        float volume=name=="Night Arc"?(release?-6f:-5f):(release?-7f:finisher?-5f:-7f);
        PlayStream(stream,1f,volume,release);
    }

    // Hornet Moon's stinger and peak discharge share the audited original
    // material bank. A heavy blast is not a louder chime or a pitch-shifted
    // thin needle; the bank already owns a pressure-heavy explosive family.
    // No new key, PCM, stream allocation or delayed second sound.
    internal bool PlayHornetSignature(bool bankai,bool release,bool finisher)
    {
        if(_pool.Count==0)return false;
        bool finale=finisher&&!release;
        var voice=bankai&&(release||finale)?InkSoundSynth.Voice.QuincyBlast:InkSoundSynth.Voice.Needle;
        var key=new SoundKey(voice,bankai,release,finale,0);
        if(!_signatureStreams.TryGetValue(key,out var stream))return false;
        float volume=release?(bankai?-6.5f:-8.5f):finale?(bankai?-5.5f:-7.5f):-8.5f;
        PlayStream(stream,1f,volume,release);
        return true;
    }

    /// <summary>
    /// Every valid faction has a safe generic sound, even if a school isn't in
    /// the named signature bank. Use this with the corresponding authoritative
    /// presentation cue; avoid also emitting the old generic chime for that hit.
    /// </summary>
    public bool HasFactionSignature(int form,string? schoolName)=>form is >=2 and <=5;

    // Uryu's crystalline mirror-vanes expand at each actual V. The
    // royal game's original high manifestation widens its darker Fate
    // material instead of repeating the exact Final Form sample.
    internal bool PlayFeaturedQuincyActivation(string? schoolName,bool finalForm,bool vollstandig)
    {
        if(_pool.Count==0)return false;
        if(schoolName=="Forked Future"&&vollstandig&&_quincyRoyalPeak!=null)
        {
            PlayStream(_quincyRoyalPeak,1f,-7f,true);
            return true;
        }
        if(schoolName!="Polar Shift")return false;
        var family=vollstandig?InkSoundSynth.Voice.QuincyChoir:InkSoundSynth.Voice.QuincyArrow;
        var key=new SoundKey(family,finalForm||vollstandig,true,false,0);
        if(!_signatureStreams.TryGetValue(key,out var stream))return false;
        // Match original Fate release RMS (within .15dB in pinned V3):
        // a smaller bow transient, stronger crystalline wings at the top.
        PlayStream(stream,1f,vollstandig?-6.5f:finalForm?-8f:-8.5f,true);
        return true;
    }

    // Only the existing admitted, qualified same-target Rewrite callsite.
    internal bool PlayBookRewrite(bool peak)
    {
        var clip=_bookRewrite[peak?1:0];
        if(_pool.Count==0||clip==null)return false;
        PlayStream(clip,1f,-5.5f);
        return true;
    }

    // Only the real applied wound-return transaction calls this ordinary cue.
    internal bool PlayAntithesisExchange(bool peak)
    {
        var clip=_antithesisExchange[peak?1:0];
        if(_pool.Count==0||clip==null)return false;
        PlayStream(clip,1f,-5.5f);
        return true;
    }

    // Only called by the real admitted solo Wolf finale after actual
    // confirmation, never by each visual wolf or by practice/guest.
    internal bool PlayWolfPackFinale(bool peak)
    {
        var clip=_wolfPackFinale[peak?1:0];
        if(_pool.Count==0||clip==null)return false;
        PlayStream(clip,1f,-5.5f);
        return true;
    }

    public bool PlayFactionSignature(int form,string? schoolName,bool peak,bool release,bool finisher,int hollowStage=0)
    {
        if(!HasFactionSignature(form,schoolName)||_pool.Count==0)return false;
        int stage=form==3?Math.Clamp(hollowStage,0,5):0;
        // Three pre-baked body/pressure bands, with subtle per-stage playback
        // pitch to distinguish all six Hollow ranks without first-hit synthesis.
        int band=form==3?(stage<2?0:stage<5?3:5):0;
        float pitch=form==3?stage switch {0=>1.09f,1=>1.02f,2=>1.08f,3=>1f,4=>.90f,_=>.96f}:1f;
        // Segunda Black Antlers' accepted finale is the instant-contact
        // Lanza del Relámpago, not the long Cero Oscuras beam shared by
        // the base family. Select the already prewarmed lance transient.
        // Keep both release cues, the opener, and Dark Pinion unchanged.
        // Actual admitted Harribel finale only: broad target-local crest
        // versus narrow pressure fan. Keep one ordinary cast owner.
        if(form==5&&!release&&finisher&&(schoolName is "Flood Shark" or "Rain Shark")&&
            _harribelWaterFinale[(schoolName=="Rain Shark"?2:0)+(peak?1:0)] is {} water)
        {
            PlayStream(water,1f,-5.5f);
            return true;
        }
        // CastTechnique has already validated release, resources, cooldown
        // and a real open target before its existing single audio dispatch.
        // Only the true Desgarron finale, never Sky Panther's dart volley or
        // ordinary claws, chooses this prewarmed alternate.
        if(form==5&&!release&&finisher&&schoolName=="Blue Prowler"&&
            _desgarronFinale[peak?1:0] is {} desgarron)
        {
            PlayStream(desgarron,1f,-5.5f);
            return true;
        }
        // Ash of Ages keeps the same admitted ordinary cast owner and
        // instant contact; dry erosion belongs inside this one PCM.
        if(form==5&&!release&&finisher&&schoolName=="Grey Breath"&&
            _arroganteDecayFinale[peak?1:0] is {} decay)
        {
            PlayStream(decay,1f,-5.5f);
            return true;
        }
        var family=InkSoundSynth.ForFactionCue(form,schoolName,peak,release,finisher);
        var key=new SoundKey(family,peak,release,finisher&&!release,band);
        if(!_signatureStreams.TryGetValue(key,out var stream))return false;
        PlayStream(stream,pitch,release?-7f:finisher?-5.5f:-7f,release);
        return true;
    }

    // Actual basic attack entry and contact each own exactly one prewarmed
    // cue. A whiff does not play any contact sound. Preserve existing pool,
    // pitch progression and existing confirmed-counter accent semantics.
    // Accepted Arrancar piercing core art only. Bala's small pressure
    // burst, ordinary Cero's sustained roar, and the larger Gran Rey
    // pressure front share the same original single discharge boundary.
    // It remains an ordinary combat voice, not a protected release/reveal.
    internal void PlayArrancarPiercing(bool cero,bool granRey)
    {
        if(_pool.Count==0)return;
        if(cero&&granRey&&_granReyDischarge!=null)
        {
            PlayStream(_granReyDischarge,1f,-9f);
            return;
        }
        var family=cero?InkSoundSynth.Voice.ArrancarBeam:InkSoundSynth.Voice.ArrancarSonic;
        if(_signatureStreams.TryGetValue(new(family,false,false,false,0),out var stream))
            PlayStream(stream,1f,cero?-8f:-8.5f);
        else Play(AnimeSfxKind.BeamRoar,1,-9);
    }

    static InkSoundSynth.Voice BasicWindupMaterial(int form,bool panteraClaw)=>form switch
    {
        2=>InkSoundSynth.Voice.BasicBow,3=>InkSoundSynth.Voice.BasicClaw,
        5 when panteraClaw=>InkSoundSynth.Voice.BasicClaw,
        0 or 4=>InkSoundSynth.Voice.BasicFist,_=>InkSoundSynth.Voice.Slash
    };

    void PlayPhysicalWindup(int form,bool panteraClaw,float pitch,float gain)
    {
        var voice=BasicWindupMaterial(form,panteraClaw);
        if(voice==InkSoundSynth.Voice.Slash){Play(AnimeSfxKind.SwordSlash,pitch,gain);return;}
        if(_pool.Count>0&&_basicStreams.TryGetValue(voice,out var stream))PlayStream(stream,pitch,gain);
    }

    public void PlayBasicWindup(int form,int step,bool panteraClaw=false)
    {
        float pitch=(form==3?.83f:1.1f)*(step==3?.8f:1);
        PlayPhysicalWindup(form,panteraClaw,pitch,-7);
    }

    // The cinematic exchange has its own authored windup pitch and level.
    // It still animates each origin's real basic weapon, not a generic sword.
    internal void PlayAirExchangeWindup(int form,int step,bool panteraClaw)
    {
        PlayPhysicalWindup(form,panteraClaw,step==3?.78f:1.2f,-8);
    }
    static InkSoundSynth.Voice BasicContactMaterial(int form,bool panteraClaw)=>form switch
    {
        2=>InkSoundSynth.Voice.BasicArrowImpact,3=>InkSoundSynth.Voice.BasicClawImpact,
        5 when panteraClaw=>InkSoundSynth.Voice.BasicClawImpact,
        0 or 4=>InkSoundSynth.Voice.BasicFistImpact,_=>InkSoundSynth.Voice.Impact
    };
    // Existing callers (including party prediction) keep the legacy bank cue.
    public void PlayBasicContact(int form,int step,bool panteraClaw=false)
    {
        float pitch=step==3?.78f:1.1f;
        var voice=BasicContactMaterial(form,panteraClaw);
        if(voice==InkSoundSynth.Voice.Impact){Play(AnimeSfxKind.HitImpact,pitch,-9);return;}
        if(_pool.Count>0&&_basicStreams.TryGetValue(voice,out var stream))PlayStream(stream,pitch,-9);
    }

    internal void PlayAcceptedBasicContact(int form,int step,bool panteraClaw,bool counter)
    {
        if(_pool.Count==0)return;
        var voice=BasicContactMaterial(form,panteraClaw);
        int family=voice switch
        {
            InkSoundSynth.Voice.BasicArrowImpact=>1,InkSoundSynth.Voice.BasicClawImpact=>2,
            InkSoundSynth.Voice.BasicFistImpact=>3,_=>0
        };
        if(counter&&_acceptedCounters[family] is {} counterClip)
            PlayStream(counterClip,1f,-2f);
        else if(family==0&&_acceptedBladeContact is {} blade)
            PlayStream(blade,step==3?.78f:1.1f,-9f);
        else PlayBasicContact(form,step,panteraClaw);
    }

    bool PlayMaterial(InkSoundSynth.Voice voice,bool peak,bool release,bool finale,int band,float volume)
    {
        var k=new SoundKey(voice,peak,release,finale&&!release,band);
        if(_pool.Count==0||!_signatureStreams.TryGetValue(k,out var stream))return false;
        PlayStream(stream,1f,volume,release);return true;
    }

    // Secondary Zanpakuto use existing material families by their actual
    // catalog motif. The nine already named cues and Hornet stay on their
    // dedicated dispatch routes. No invented lore or extra overlapping voice.
    internal bool PlaySwordSecondary(string name,string motif,bool peak,bool release,bool finisher)
    {
        // The actual admitted Nozarashi finale is a steel cleaver, not
        // the shared Bone family voiced for Sōō's articulated skeleton.
        // Keep one ordinary existing owner, unchanged awakenings/openers.
        if(name=="Wild Cleaver"&&!release&&finisher&&_nozarashiCleaverFinale[peak?1:0] is {} cleaver&&_pool.Count!=0)
        {
            PlayStream(cleaver,1f,-5.5f);
            return true;
        }
        var v=InkSoundSynth.ForSwordSecondary(name,motif,peak);
        return PlayMaterial(v,peak,release,finisher,0,release?-7f:finisher?-5.5f:-8f);
    }
    internal void PlayCoreArt(int form,int slot,bool peak,int stage)
    {
        if(form<=0){Play(slot==3?AnimeSfxKind.KidoChime:slot==2?AnimeSfxKind.HitImpact:AnimeSfxKind.BeamRoar,1,-8);return;}
        if(slot==3)
        {
            var ward=form switch
            {
                1=>InkSoundSynth.Voice.Mirror,2=>InkSoundSynth.Voice.QuincyChoir,
                3=>InkSoundSynth.Voice.HollowPull,4=>InkSoundSynth.Voice.FullbringShield,
                _=>InkSoundSynth.Voice.ArrancarArmor
            };
            int band=form==3?(stage<2?0:stage<5?3:5):0;
            PlayMaterial(ward,peak,false,false,band,-9);return;
        }
        var voice=form switch
        {
            1=>slot switch {1=>InkSoundSynth.Voice.Getsuga,2=>InkSoundSynth.Voice.Stitch,_=>InkSoundSynth.Voice.Flame},
            2=>slot switch {1=>InkSoundSynth.Voice.QuincyArrow,2=>InkSoundSynth.Voice.QuincyStorm,_=>InkSoundSynth.Voice.QuincyBlast},
            3=>slot switch {1=>InkSoundSynth.Voice.HollowMaw,2=>InkSoundSynth.Voice.HollowClaw,_=>InkSoundSynth.Voice.HollowVoid},
            4=>slot switch {1=>InkSoundSynth.Voice.FullbringFist,2=>InkSoundSynth.Voice.FullbringBoot,_=>InkSoundSynth.Voice.FullbringSword},
            _=>slot switch {1=>InkSoundSynth.Voice.ArrancarLance,2=>InkSoundSynth.Voice.ArrancarClaw,_=>InkSoundSynth.Voice.ArrancarBeam}
        };
        int hollowBand=form==3?(stage<2?0:stage<5?3:5):0;
        PlayMaterial(voice,peak,false,slot==4,hollowBand,slot==4?-6f:-8f);
    }

    int SelectVoice(bool committed)
    {
        // Retain the original round-robin order when voices are idle. A
        // stopped player may still have a Stream resource, so use actual
        // playback state, not Stream!=null. Don't cut a long cue just
        // because the cursor wrapped while a different player was free.
        for(int offset=0;offset<_pool.Count;offset++)
        {
            int at=(_poolIndex+offset)%_pool.Count;
            if(!_pool[at].Playing)return at;
        }
        // At true saturation recycle the oldest ordinary transient first.
        // A committed release or hostile charge must survive ordinary hits
        // and steps; short generic effects keep their original dispatch.
        int oldest=-1;
        for(int i=0;i<_pool.Count;i++)
            if(!_protectedVoice[i]&&(oldest<0||_voiceOrder[i]<_voiceOrder[oldest]))oldest=i;
        if(oldest>=0)return oldest;
        // Eight simultaneous protected cues is a hard ceiling, not a ninth
        // voice. Only a newer committed cue may supersede the oldest one.
        // An ordinary cue here is handled silently; no fallback duplicate.
        if(!committed)return -1;
        for(int i=0;i<_pool.Count;i++)
            if(oldest<0||_voiceOrder[i]<_voiceOrder[oldest])oldest=i;
        return oldest;
    }

    int PlayStream(AudioStreamWav stream,float pitchScale,float volumeDb,bool committed=false)
    {
        int index=SelectVoice(committed);
        if(index<0)return -1;
        var voice=_pool[index];
        _poolIndex=(index+1)%_pool.Count;
        _protectedVoice[index]=committed;
        _voiceOrder[index]=++_voiceSequence;
        // Keep the requested mix on sparse cues; progressively lower only the
        // incoming voice during dense effects. This avoids a global compressor
        // or mutating already-playing tails, and keeps the authored pool cap.
        int overlapping=0;
        foreach(var active in _pool)
            if(active!=voice&&active.Playing)overlapping++;
        float headroom=overlapping switch {>=6=>-6f,>=4=>-4f,>=2=>-2f,_=>0f};
        voice.Stream=stream;
        voice.PitchScale=Math.Clamp(pitchScale,.05f,4f);
        voice.VolumeDb=volumeDb+headroom;
        voice.Play();
        return index;
    }
}
