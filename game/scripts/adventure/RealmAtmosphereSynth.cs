using Godot;
using System;

namespace Adventure;

// Original environmental Foley only. No samples, music, model-generated
// audio, anime extraction or third-party assets. The cyclic filters are
// warmed on the same noise period, so the seam is another natural sample
// transition rather than a fade-out/restart every few seconds.
internal static class RealmAtmosphereSynth
{
    internal enum Bed { TownAir, TownNight, TownRain, CourtAir, CourtSilk, DuneAir, DuneHollow }
    internal const int Rate=24000,Seconds=12,Frames=Rate*Seconds;
    static readonly Dictionary<Bed,byte[]> Cached=new();
    internal static int CachedCount=>Cached.Count;

    internal static AudioStreamWav Stream(Bed bed)
    {
        if(!Cached.TryGetValue(bed,out var pcm))
            Cached[bed]=pcm=RealmAtmosphereBank.TryRead(bed)??RenderBed(bed);
        return new AudioStreamWav{
            Format=AudioStreamWav.FormatEnum.Format16Bits,Stereo=true,MixRate=Rate,Data=pcm,
            LoopMode=AudioStreamWav.LoopModeEnum.Forward,LoopBegin=0,LoopEnd=Frames
        };
    }

    static float[] Noise(int seed)
    {
        var rng=new Random(seed);
        var samples=new float[Frames];
        for(int i=0;i<samples.Length;i++)samples[i]=2*rng.NextSingle()-1;
        return samples;
    }

    // The first pass warms the one-pole state across all 12 s. At these
    // coefficients the initial-state contribution has decayed to zero; the
    // second pass therefore begins from the preceding periodic endpoint.
    static float[] Low(float[] raw,float alpha)
    {
        var filtered=new float[raw.Length];float value=0;
        foreach(float x in raw)value+=(x-value)*alpha;
        for(int i=0;i<raw.Length;i++)
        {value+=(raw[i]-value)*alpha;filtered[i]=value;}
        return filtered;
    }

    static float Cycle(float cycles,float phase)=>MathF.Sin(MathF.Tau*cycles*phase);
    static float SmoothPulse(float cycle)=>.5f+.5f*cycle;
    static float Sq(float x)=>x*x;

    static float[] Drops(int seed)
    {
        var data=new float[Frames];var rng=new Random(seed);
        // Tiny independent droplets. Every event wraps at the loop boundary;
        // neither channel resets its envelope at the seam.
        for(int n=0;n<145;n++)
        {
            int start=rng.Next(Frames),length=rng.Next(160,520);
            float hz=1750+rng.NextSingle()*2700,amp=.045f+rng.NextSingle()*.085f;
            for(int i=0;i<length;i++)
            {
                float t=(float)i/Rate;
                float env=MathF.Min(1,i/8f)*MathF.Exp(-i/(length*.19f))*(1-(float)i/length);
                float grain=(rng.NextSingle()*2-1)*.45f+.55f*Cycle(hz,t);
                data[(start+i)%Frames]+=amp*env*grain;
            }
        }
        return data;
    }

    static float[] Channel(Bed bed,float[] common,int seed,bool right)
    {
        var independent=Noise(seed);
        // Moderate stereo width; do not use hard-panned independent static.
        for(int i=0;i<Frames;i++)independent[i]=common[i]*.66f+independent[i]*.34f;
        var low=Low(independent,.0028f);
        var mid=Low(independent,.021f);
        var fast=Low(independent,.15f);
        var drops=bed==Bed.TownRain?Drops(seed+91):null;
        var result=new float[Frames];
        float side=right?.12f:0;
        for(int i=0;i<Frames;i++)
        {
            float phase=(float)i/Frames;
            float a=low[i]*7,b=(mid[i]-low[i])*3,c=(fast[i]-mid[i])*1.8f,
                fine=(independent[i]-fast[i])*.38f;
            float gust=.58f+.29f*Cycle(3,phase+side)+.13f*Cycle(7,phase);
            float flutter=.38f+.62f*Sq(SmoothPulse(Cycle(19,phase+side)));
            result[i]=bed switch
            {
                // Low urban mechanical murmur and air, never a musical note.
                Bed.TownAir=>.54f*a+.20f*b+.12f*c*gust+
                    .012f*Cycle(660,phase)+.007f*Cycle(1319,phase),
                // Discrete cicada-like night chirr with textured gaps.
                Bed.TownNight=>.11f*b+.08f*c+
                    Sq(SmoothPulse(Cycle(5,phase+side)))*Sq(SmoothPulse(Cycle(37,phase)))*
                    (.13f*Cycle(33619,phase)+.095f*Cycle(35407,phase)+.07f*fine),
                Bed.TownRain=>.09f*b+.32f*c+.43f*fine+drops![i],
                // Broad slow air and leaves fluttering across a cedar courtyard.
                Bed.CourtAir=>(.45f*a+.24f*b+.12f*c)*gust,
                Bed.CourtSilk=>(.19f*b+.35f*c+.18f*fine)*flutter+
                    .06f*b*SmoothPulse(Cycle(8,phase)),
                // The world's quiet grows around the player. Sand rises in
                // irregular long gusts rather than a constant harsh hiss.
                Bed.DuneAir=>(.48f*a+.23f*b+.09f*c+.09f*fine)*(.35f+.65f*gust),
                // Low pressure through porous bone, almost no recognizable pitch.
                _=>(.34f*a+.21f*b)*gust+
                    .014f*Cycle(793,phase)*Sq(SmoothPulse(Cycle(2,phase)))+
                    .009f*Cycle(1199,phase)*SmoothPulse(Cycle(3,phase+side))
            };
        }
        return result;
    }

    internal static byte[] RenderBed(Bed bed)
    {
        int seed=501+7919*(int)bed;
        var shared=Noise(seed);
        var left=Channel(bed,shared,seed+19,false);
        var right=Channel(bed,shared,seed+53,true);
        double squares=0;float peak=0;
        for(int i=0;i<Frames;i++)
        {
            squares+=left[i]*left[i]+right[i]*right[i];
            peak=MathF.Max(peak,MathF.Max(MathF.Abs(left[i]),MathF.Abs(right[i])));
        }
        float rms=(float)Math.Sqrt(squares/(Frames*2));
        float target=bed switch{
            Bed.TownAir=>.125f,Bed.TownNight=>.10f,Bed.TownRain=>.16f,
            Bed.CourtAir=>.11f,Bed.CourtSilk=>.085f,Bed.DuneAir=>.09f,_=>.06f};
        float gain=MathF.Min(target/MathF.Max(.0001f,rms),.72f/MathF.Max(.0001f,peak));
        byte[] pcm=new byte[Frames*4];
        for(int i=0;i<Frames;i++)
        {
            short l=(short)Math.Clamp(left[i]*gain*32760,-23588,23588);
            short r=(short)Math.Clamp(right[i]*gain*32760,-23588,23588);
            int at=i*4;pcm[at]=(byte)l;pcm[at+1]=(byte)(l>>8);
            pcm[at+2]=(byte)r;pcm[at+3]=(byte)(r>>8);
        }
        return pcm;
    }

    static float Wave(float hz,float t)=>Cycle(hz,t);
    static AudioStreamWav Mono(float length,Func<float,float> sample)
    {
        int frames=(int)(Rate*length);var pcm=new byte[frames*2];
        for(int i=0;i<frames;i++)
        {
            float fade=MathF.Min(1,MathF.Min(i,frames-1-i)/(Rate*.012f));
            short v=(short)(Math.Clamp(sample((float)i/Rate),-.72f,.72f)*fade*32760);
            pcm[2*i]=(byte)v;pcm[2*i+1]=(byte)(v>>8);
        }
        return new AudioStreamWav{Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=Rate,
            Stereo=false,LoopMode=AudioStreamWav.LoopModeEnum.Disabled,Data=pcm};
    }

    // A single original inharmonic temple strike: not a melody or a sampled
    // anime bell. High partials decay first; broad lower modes outlast them.
    internal static AudioStreamWav Bronze()
    {
        var random=new Random(651);
        return Mono(7.2f,t=>
        {
            float attack=MathF.Min(1,t*96);
            float body=.35f*Wave(116.8f,t)*MathF.Exp(-.58f*t)+
                .19f*Wave(281.3f,t)*MathF.Exp(-1.15f*t)+
                .12f*Wave(493.7f,t)*MathF.Exp(-1.75f*t)+
                .065f*Wave(727.2f,t)*MathF.Exp(-2.9f*t)+.035f*Wave(1438,t)*MathF.Exp(-6*t);
            return attack*(body+.07f*(random.NextSingle()*2-1)*MathF.Exp(-34*t));
        });
    }

    // Unvoiced desert reflections: no spoken phrases, musical cue or puzzle note.
    internal static AudioStreamWav StoneEcho()
    {
        var random=new Random(773);float slow=0,fast=0;
        return Mono(3.8f,t=>
        {
            float x=random.NextSingle()*2-1;
            fast+=(x-fast)*.09f;slow+=(fast-slow)*.013f;
            float env=MathF.Sin(MathF.PI*t/3.8f);
            return env*env*(.63f*(fast-slow)+.045f*Wave(313,t)*MathF.Exp(-1.3f*t)+
                .022f*Wave(573,t)*MathF.Exp(-2.1f*t));
        });
    }

    internal static AudioStreamWav BoneWind()
    {
        var random=new Random(777);float slow=0,fast=0;
        return Mono(7.5f,t=>
        {
            float x=random.NextSingle()*2-1;
            fast+=(x-fast)*.07f;slow+=(fast-slow)*.004f;
            float env=MathF.Sin(MathF.PI*t/7.5f);
            return env*env*(.45f*fast+.36f*slow+.027f*Wave(79.7f,t)*(.5f+.5f*Wave(.43f,t))+
                .012f*Wave(127.3f,t));
        });
    }

    internal static float ApproachDb(float current,float target,float dt,float rate=18f)=>
        Mathf.MoveToward(current,target,Mathf.Clamp(dt,0,.25f)*rate);
}
