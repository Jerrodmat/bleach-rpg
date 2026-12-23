using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

// Original deterministic water pressure and foam grains, prewarmed once.
// No downloaded audio, additional voice, hit, damage or clock. Same old
// initial contact and duration, but contrasting crest versus pressure fan.
internal static class InkHarribelWaterCue
{
    static int At(byte[] pcm,int i)=>i>=0&&i<pcm.Length/2?
        BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(i*2,2)):0;
    static int Envelope(int i,int begin,int rise,int fall,int end)
    {
        if(i<=begin||i>=end)return 0;
        if(i<rise)return (i-begin)*100/(rise-begin);
        if(i<fall)return 100;
        return (end-i)*100/(end-fall);
    }
    internal static byte[] Compose(byte[] old,bool rain,bool peak)
    {
        int n=old.Length/2,expected=peak?37044:34398;
        if(n!=expected||old.Length%2!=0)return old;
        var raw=new int[n];int max=0,slow=0,body=0,spray=0,drift=0;
        uint rng=rain?0xC45CA9A1u:0xF100D5A7u;
        for(int i=0;i<n;i++)
        {
            rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;
            int noise=(int)(rng>>16)-32768;
            slow+=(noise-slow)/48;
            body+=(noise-body)/8;
            spray+=(noise-spray)/2;
            drift+=(Math.Abs(noise)-drift)/319;
            int broad=Envelope(i,0,1764,7938,peak?32634:29988);
            int jet=Envelope(i,0,882,4851,peak?26460:24255);
            int oldWeight=i<2205?85:Math.Max(34,85-(i-2205)/147);
            int foam=Envelope(i,2205,5733,13230,n-1);
            // Rain's seven jets emerge in a closely knit fan, not seven hit
            // impulses. Small overlapping grain envelopes start gradually.
            int fans=0;
            if(rain)
                for(int k=0;k<7;k++)
                    fans+=Envelope(i,397*k,397*k+1323,397*k+3087,397*k+10584);
            int wave=rain?
                (body*30+(spray-body)*6+(noise-spray))*jet/100+
                (spray-body)*fans/48+((spray-body)*4+(body-slow)*6)*foam/100:
                (slow*88+(body-slow)*24)*broad/100+
                ((spray-body)*5+(body-slow)*9)*foam/100;
            // Gentle nonperiodic aeration, from the same deterministic
            // stream. The remainder is a decaying continuous wash.
            wave=wave*(rain?90+(drift%21):88+(drift%25))/100;
            int mixed=oldWeight*At(old,i)+wave;
            const int fade=2646;
            if(i>=n-fade)mixed=(int)((long)mixed*(n-1-i)/(fade-1));
            raw[i]=mixed;max=Math.Max(max,Math.Abs(mixed));
        }
        if(max==0)return old;
        var result=new byte[n*2];
        const int targetPeak=22937;
        for(int i=0;i<n;i++)
            BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(2*i,2),(short)((long)raw[i]*targetPeak/max));
        return result;
    }
}
