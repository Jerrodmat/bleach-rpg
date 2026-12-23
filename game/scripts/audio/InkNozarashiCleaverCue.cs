using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

// Original mass of the actual cleaver, one already admitted attack cue.
// No second impact, animation delay, damage, collision or camera change.
internal static class InkNozarashiCleaverCue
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
    internal static byte[] Compose(byte[] old,byte[] slash,byte[] impact,bool peak)
    {
        int n=peak?21609:27783;
        if(old.Length!=2*n||slash.Length<4||impact.Length<4)return old;
        uint rng=peak?0xE970BADAu:0xE970BACEu;
        int low=0,metal=0,gravel=0,body=0,max=0;
        var raw=new int[n];
        for(int i=0;i<n;i++)
        {
            rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;
            int noise=(int)(rng>>16)-32768;
            low+=(noise-low)/57;metal+=(noise-metal)/6;gravel+=(Math.Abs(metal-low)-gravel)/67;
            int blade=Env(i,441,3087,peak?5733:8379);
            int at=peak?i*5/4:i*4/5;
            int steel=At(slash,at)*blade/100;
            body+=(At(impact,i)-body)/5;
            int weight=i<1764?73:Math.Max(26,73-(i-1764)/85);
            // Actual synchronous cut carries the old material and original
            // body pressure together; the later low rubble is continuous
            // decay only, aligned to the existing fracture impression.
            int dust=Env(i-2646,2646,7938,n-2647);
            int rubble=((metal-low)*(9+gravel%14)+low*(peak?60:40))*dust/100;
            int result=weight*At(old,i)+steel*(peak?31:57)+body*(peak?85:45)+rubble;
            const int fade=2646;
            if(i>=n-fade)result=(int)((long)result*(n-1-i)/(fade-1));
            raw[i]=result;max=Math.Max(max,Math.Abs(result));
        }
        if(max==0)return old;
        var pcm=new byte[n*2];const int targetPeak=22937;
        for(int i=0;i<n;i++)
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i*2,2),(short)(peak?(long)raw[i]*targetPeak*17/(10L*max+7L*Math.Abs(raw[i])):(long)raw[i]*targetPeak/max));
        return pcm;
    }
}
