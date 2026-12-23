using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

// Original paired spirit-pressure attack and restrained spectral pack wash.
// The two nearly simultaneous muzzle colors are one PCM contact, never
// delayed shots, animal voices, additional hit events or per-victim audio.
internal static class InkLosLobosCue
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
    internal static byte[] Compose(byte[] old,byte[] maw,bool peak)
    {
        int n=peak?33957:31311;
        if(old.Length!=n*2||maw.Length<4||maw.Length%2!=0)return old;
        int max=0,slow=0,body=0,edge=0,ghost=0,polish=0;
        uint rng=peak?0x57A22171u:0x10510B05u;
        var raw=new int[n];
        for(int i=0;i<n;i++)
        {
            rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;
            int noise=(int)(rng>>16)-32768;
            slow+=(noise-slow)/73;body+=(noise-body)/13;edge+=(noise-edge)/3;
            // Two overlapping pressure colors in the admitted onset,
            // merged by .035s. Not later target/shot timing.
            int left=Env(i,147,294,1323),right=Env(i-397,132,308,1147);
            int snap=((edge-body)*left*9+(body-slow)*right*13)/100;
            // Existing original Hollow pressure is slowed and band-limited,
            // never played independently or as an actual animal sound.
            int a=Math.Max(0,i-1323)*3/5+1764;
            int rem=Math.Max(0,i-1323)*3%5;
            int m=(At(maw,a)*(5-rem)+At(maw,a+1)*rem)/5;
            ghost+=(m-ghost)/11;
            int plume=Env(i-1323,2646,10584,peak?30429:27783);
            int drift=Env(i-2205,2646,13230,n-2206);
            int swell=(ghost*19+(body-slow)*38+slow*63)*plume/100;
            int air=(edge-body)*drift*7/100;
            polish+=(swell-polish)/3;
            int oldWeight=i<2646?100:Math.Max(45,100-(i-2646)/100);
            int result=oldWeight*At(old,i)+snap+polish+air;
            const int fade=2646;
            if(i>=n-fade)result=(int)((long)result*(n-1-i)/(fade-1));
            raw[i]=result;max=Math.Max(max,Math.Abs(result));
        }
        if(max==0)return old;
        var pcm=new byte[n*2];
        const int targetPeak=22937;
        for(int i=0;i<n;i++)
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i*2,2),(short)((long)raw[i]*targetPeak/max));
        return pcm;
    }
}
