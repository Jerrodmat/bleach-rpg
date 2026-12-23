using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

// Original five contiguous blade-edge washes, not five impact events.
// Prewarm from the immutable V3 Claw/Slash source. The existing synchronous
// accepted Desgarron cast still owns exactly one ordinary PCM voice.
internal static class InkDesgarronCue
{
    static readonly int[] Starts=[2893,3435,3978,4520,5062];
    static int At(byte[] pcm,int i)=>i>=0&&i<pcm.Length/2?
        BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(i*2,2)):0;
    static int ReadLinear(byte[] pcm,int index,int divisor)
    {
        int j=index/divisor,f=index%divisor;
        return (At(pcm,j)*(divisor-f)+At(pcm,j+1)*f)/divisor;
    }
    static int Env(int age,int rise,int steady,int end)
    {
        if(age<=0||age>=end)return 0;
        if(age<rise)return age*100/rise;
        if(age<steady)return 100;
        return (end-age)*100/(end-steady);
    }
    internal static byte[] Compose(byte[] old,byte[] slash,bool peak)
    {
        int n=peak?27342:24696;
        if(old.Length!=n*2||slash.Length<4||slash.Length%2!=0)return old;
        int[] raw=new int[n];int max=0,low=0,middle=0,edge=0,body=0;
        uint rng=peak?0xD35A4405u:0xD35A4401u;
        for(int i=0;i<n;i++)
        {
            rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;
            int noise=(int)(rng>>16)-32768;
            low+=(noise-low)/53;middle+=(noise-middle)/8;edge+=(noise-edge)/3;
            body+=(Math.Abs(middle-low)-body)/127;
            int branches=0;
            // Timings follow the existing five white trailing brushes' birth
            // .08+i*.015 of .82 sec. Overlapping gentle envelopes avoid
            // implying repeated damage or introducing more hit transients.
            for(int k=0;k<Starts.Length;k++)
            {
                int age=i-Starts[k];
                if(age<=0)continue;
                int e=Env(age,1323,3087,13230+(peak?1764:0));
                int blade=ReadLinear(slash,(age+882)*(6+k%3),7);
                branches+=(blade*(13+(k&1)*3)+(edge-middle)*8)*e/100;
            }
            int wash=Env(i-1764,2205,6615,peak?17199:15435);
            int pressure=Env(i-882,2205,3969,peak?13230:11466);
            int air=(middle-low)*(30+body%22)*wash/100;
            int under=low*(peak?34:22)*pressure/100;
            int weight=i<2205?100:Math.Max(43,100-(i-2205)/92);
            int sample=weight*At(old,i)+branches+air+under;
            if(i>=n-2646)sample=(int)((long)sample*(n-1-i)/2645);
            raw[i]=sample;max=Math.Max(max,Math.Abs(sample));
        }
        if(max==0)return old;
        var pcm=new byte[n*2];
        for(int i=0;i<n;i++)
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i*2,2),(short)((long)raw[i]*22937/max));
        return pcm;
    }
}
