using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

// A physical steel draw becomes the existing shimmering Petals material.
// One prewarmed protected V, never sixteen contact sounds or a persistent loop.
internal static class InkOrchidBankaiRevealCue
{
    static readonly int[] Starts=[992,1469,1945,2421,2897,3374,3850,4326];
    static readonly int[] Fractures=[12502,12979,13455,13931,14407,14884,15360,15836];
    static int At(byte[] pcm,int i)=>i>=0&&i<pcm.Length/2?
        BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(i*2,2)):0;
    static int Linear(byte[] pcm,int loc,int den)
    {
        int j=loc/den,f=loc%den;
        return (At(pcm,j)*(den-f)+At(pcm,j+1)*f)/den;
    }
    static int At(ReadOnlySpan<short> a,int i)=>i>=0&&i<a.Length?a[i]:0;
    static int Linear(ReadOnlySpan<short> a,int loc,int den)
    {
        int j=loc/den,f=loc%den;
        return (At(a,j)*(den-f)+At(a,j+1)*f)/den;
    }
    static int Env(int i,int a,int b,int c,int d)
    {
        if(i<=a||i>=d)return 0;
        if(i<b)return (i-a)*100/(b-a);
        if(i<=c)return 100;
        return (d-i)*100/(d-c);
    }

    internal static byte[] Compose(byte[] old)
    {
        const int n=42336;
        if(old.Length!=n*2)return old;
        ReadOnlySpan<short> steel=InkFoley.RankRevealMetal;
        if(steel.Length!=5402)return old;
        int[] raw=new int[n];int max=0,low=0;
        for(int i=0;i<n;i++)
        {
            int rise=0,petal=0;
            // Each physical rise is one mirrored pair of swords, according
            // to the exact .025+.012*row of .90s phase in OrchidBankaiArt.
            // The original metal draw is smoothly overlapped, not a clang.
            for(int k=0;k<Starts.Length;k++)
            {
                int age=i-Starts[k];
                if(age>0)
                {
                    int e=Env(age,0,1764,5292,10121);
                    int a=Linear(steel,(age+441+k*137)*(9+k%4),20);
                    rise+=a*(16+k%3*2)*e/100;
                }
                // The same steel grain dissolves instead of a new attack.
                // .315+.012*row marks the real rank-to-petal transition.
                int t=i-Fractures[k];
                if(t>0)
                {
                    int e=Env(t,0,1323,3969,10584);
                    int a=Linear(steel,Math.Max(0,85000-(t+k*131)*(8+k%3)),20);
                    petal+=a*(8+k%2*2)*e/100;
                }
            }
            int w=Env(i,0,661,15435,22050);
            int original=At(old,i)*w*68/100;
            int t0=i-12502;
            int glow=Env(t0,0,5292,13230,26460);
            int q=Linear(old,(Math.Max(0,t0)+4410)*2,3);
            low+=(q-low)/6;
            int glint=(q-low)*70*glow/100+low*35*glow/100;
            int mix=original+rise+petal+glint;
            // Persistent streams take over .68-.90s, but no endless sound.
            if(i>=39690-3528)mix=(int)((long)mix*Math.Max(0,39690-i)/3528);
            raw[i]=mix;max=Math.Max(Math.Abs(mix),max);
        }
        if(max==0)return old;
        // Smooth rational saturation, no harder transient. Old whole-clip
        // RMS stays within .1dB using a lower 21,000/32768 peak ceiling.
        var pcm=new byte[n*2];
        for(int i=0;i<n;i++)
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i*2,2),
                (short)((long)raw[i]*21000*13/(10L*max+3L*Math.Abs(raw[i]))));
        return pcm;
    }
}
