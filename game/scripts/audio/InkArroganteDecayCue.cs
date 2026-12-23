using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

// Original Respira-like dry erosion texture. One existing, immediate
// ordinary finale voice; the visual ash tail is not a poison tick,
// second contact, separate gameplay event or copied show recording.
internal static class InkArroganteDecayCue
{
    static int At(byte[] pcm,int i)=>i>=0&&i<pcm.Length/2?
        BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(i*2,2)):0;
    static int Env(int age,int rise,int steady,int end)
    {
        if(age<=0||age>=end)return 0;
        if(age<rise)return age*100/rise;
        if(age<steady)return 100;
        return (end-age)*100/(end-steady);
    }
    internal static byte[] Compose(byte[] old,bool peak)
    {
        int n=peak?38367:35721;
        if(old.Length!=n*2)return old;
        uint rng=peak?0xA5A39E25u:0xA5A39E21u;
        int slow=0,body=0,grain=0,rough=0,drift=0,max=0;
        var raw=new int[n];
        for(int i=0;i<n;i++)
        {
            rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;
            int noise=(int)(rng>>16)-32768;
            slow+=(noise-slow)/83;
            body+=(noise-body)/14;
            grain+=(noise-grain)/4;
            rough+=(Math.Abs(grain-body)-rough)/43;
            drift+=(Math.Abs(noise)-drift)/267;
            // Ash flakes arrive after .14 of the actual .98s visual;
            // a continuous brittle wash emerges through their birth, never
            // a repeated peak or a detached sound.
            int dust=Env(i-3528,2646,13230,peak?32634:29988);
            int decay=Env(i-2205,3969,13230,n-2206);
            int splinter=(grain-body)*(12+rough%21)*dust/100;
            int hollow=(slow*84+(body-slow)*27)*decay/100;
            int abrasion=(splinter+hollow)*(90+drift%19)/100;
            int oldWeight=i<2646?100:Math.Max(30,100-(i-2646)/95);
            int mixed=oldWeight*At(old,i)+abrasion;
            const int fade=3528;
            if(i>=n-fade)mixed=(int)((long)mixed*(n-1-i)/(fade-1));
            raw[i]=mixed;max=Math.Max(max,Math.Abs(mixed));
        }
        if(max==0)return old;
        var pcm=new byte[n*2];
        const int targetPeak=22937;
        for(int i=0;i<n;i++)
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i*2,2),(short)((long)raw[i]*targetPeak/max));
        return pcm;
    }
}
