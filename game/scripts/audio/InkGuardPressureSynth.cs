using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

/// <summary>Original, deterministic non-contact guard-pressure warnings.
/// The existing original V3 pressure bed is filtered, stretched and layered
/// with phase-continuous, rising textured tones. No attack/crash sample,
/// external audio, new bank, or impact timing. Prewarm once per scene.</summary>
internal static class InkGuardPressureSynth
{
    readonly record struct Ramp(int From,int To);
    readonly record struct Recipe(int Count,Ramp A,Ramp B,Ramp C,Ramp Pulse,int LowPass,
        int HighWeight,int LowWeight,int AWeight,int BWeight,int CWeight,int PulseFloor);
    static Recipe Design(int family)=>family switch
    {
        // Licht Regen: bright, sparse rising reishi shimmer.
        0=>new(47628,new(980,1560),new(1470,2380),new(1975,3100),new(3300,7400),28,44,7,23,17,8,500),
        // Bakudo: mid-register, increasingly tight spiritual vibration.
        1=>new(48951,new(290,510),new(440,705),new(875,1220),new(5300,11400),66,14,54,25,17,10,420),
        // Tremor: accelerating, low pressure pulses with audible upper harmonic.
        _=>new(49833,new(65,91),new(104,148),new(260,370),new(2200,6200),20,14,72,42,18,29,260)
    };
    static int Tri(uint phase)
    {
        int p=(int)(phase>>16);
        return p<32768?p*2-32768:98303-p*2;
    }
    static uint Advance(uint phase,Ramp f,int index,int end,bool milli=false)
    {
        int hz=f.From+(f.To-f.From)*index/end;
        ulong divisor=milli?44100000UL:44100UL;
        return unchecked(phase+(uint)(((ulong)hz<<32)/divisor));
    }
    static int Sample(byte[] pcm,int index,int end,int size)
    {
        long pos=(long)index*(size-1);
        int at=(int)(pos/end),frac=(int)(pos%end);
        int a=BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(at*2,2));
        if(at==size-1)return a;
        int b=BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan((at+1)*2,2));
        return a+(int)((long)(b-a)*frac/end);
    }
    internal static byte[] Render(byte[] charge,int family)
    {
        if(charge.Length<4||(charge.Length&1)!=0)return charge;
        var r=Design(family);int n=r.Count,end=n-1,size=charge.Length/2;
        var raw=new int[n];int lp=0,sa=0,sb=0,sc=0,peak=0;
        uint pa=0,pb=0,pc=0,pm=0;
        for(int i=0;i<n;i++)
        {
            int source=Sample(charge,i,end,size);
            lp+=(source-lp)*r.LowPass/1024;
            pa=Advance(pa,r.A,i,end);pb=Advance(pb,r.B,i,end);
            pc=Advance(pc,r.C,i,end);pm=Advance(pm,r.Pulse,i,end,true);
            sa+=(Tri(pa)-sa)*260/1024;sb+=(Tri(pb)-sb)*260/1024;sc+=(Tri(pc)-sc)*260/1024;
            int pulse=r.PulseFloor+(1024-r.PulseFloor)*((Tri(pm)+32768)/64)/1024;
            int rise=550+474*i/end;
            // 40ms soft onset, 80ms smooth retirement before the real hit.
            int env=Math.Min(1024,Math.Min(i*1024/1764,(end-i)*1024/3528));
            int tone=(int)(((long)r.AWeight*sa+(long)r.BWeight*sb+(long)r.CWeight*sc)*pulse/1024);
            int sample=(int)(((long)r.HighWeight*(source-lp)+(long)r.LowWeight*lp+(long)tone*rise/1024)*env/1024);
            raw[i]=sample;peak=Math.Max(peak,Math.Abs(sample));
        }
        if(peak==0)return charge;
        var result=new byte[n*2];
        for(int i=0;i<n;i++)
            BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(i*2,2),(short)((long)raw[i]*18500/peak));
        return result;
    }
}
