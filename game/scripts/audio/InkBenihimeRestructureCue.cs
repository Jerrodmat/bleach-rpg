using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

// Original, one prewarmed Bankai reconstruction cue. Initial cutting
// contact is unchanged in time; fine tension and sewing glints follow
// the existing red lattice. No second hit, healing or sound event.
internal static class InkBenihimeRestructureCue
{
    static int At(byte[] pcm,int i)=>i>=0&&i<pcm.Length/2?
        BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(i*2,2)):0;
    static int Env(int age,int rise,int sustain,int end)
    {
        if(age<=0||age>=end)return 0;
        if(age<rise)return age*100/rise;
        if(age<sustain)return 100;
        return (end-age)*100/(end-sustain);
    }
    static int Triangle(int phase)
    {
        int x=phase&65535;
        return x<16384?x:x<49152?32768-x:x-65536;
    }
    internal static byte[] Compose(byte[] old)
    {
        const int n=29106,fade=2205,targetPeak=22937;
        if(old.Length!=n*2)return old;
        int max=0,slow=0,edge=0,polish=0;
        uint rng=0xB3A1A73Du;
        var raw=new int[n];
        int[] phase=new int[3];
        // .18/.21/.24 of the real .74s lattice accent. No timer or second
        // playback; these are internal PCM thread articulations only.
        int[] starts=[5874,6853,7832];
        int[] increments=[1300,1670,2080]; // about .87/1.12/1.40kHz
        for(int i=0;i<n;i++)
        {
            rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;
            int noise=(int)(rng>>16)-32768;
            slow+=(noise-slow)/38;edge+=(noise-edge)/5;
            int weight=i<2205?100:Math.Max(40,100-(i-2205)/74);
            int thread=0;
            for(int k=0;k<3;k++)
            {
                int age=i-starts[k];
                if(age<=0||age>=9702)continue;
                int tension=Env(age,617,1323,9702);
                phase[k]=(phase[k]+increments[k]+age/48)&65535;
                int tonal=Triangle(phase[k])+Triangle(phase[k]*2+137*k)/5;
                thread+=(tonal*8+(edge-slow)*13)*tension/100;
            }
            // Small continuous cloth/pressure settling underneath the three
            // articulations, after initial visual cuts but without another
            // distinct impulse. This remains original filtered noise.
            int settle=Env(i-4851,2205,7938,17640);
            int rasp=(edge-slow)*11*settle/100 + slow*17*settle/100;
            polish+=(thread-polish)/3;
            int result=weight*At(old,i)+polish+rasp;
            if(i>=n-fade)result=(int)((long)result*(n-1-i)/(fade-1));
            raw[i]=result;max=Math.Max(max,Math.Abs(result));
        }
        if(max==0)return old;
        var pcm=new byte[n*2];
        for(int i=0;i<n;i++)
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i*2,2),(short)((long)raw[i]*targetPeak/max));
        return pcm;
    }
}
