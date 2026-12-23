using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

// Original, scene-prewarmed Hakka finale. A quiet physical freeze snap
// happens at the existing cast, with a cold decaying crystalline tail.
// It does not play a second hit, apply freeze, select targets or start timers.
internal static class InkHakkaFrostCue
{
    internal static byte[] Compose(byte[] frostPeak,byte[] iceCrack,byte[] frostSoft)
    {
        if(frostPeak.Length<4||iceCrack.Length<4||frostSoft.Length<4||
            ((frostPeak.Length|iceCrack.Length|frostSoft.Length)&1)!=0)return frostPeak;
        const int n=37926,fade=4410,targetPeak=22937;
        const int contactHold=2205,contactFall=6615,tailStart=2646,tailFadeIn=1764,tailCrop=1764;
        static int At(byte[] data,int i)=>i>=0&&i<data.Length/2?
            BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(i*2,2)):0;
        int Pace(byte[] data,int i)
        {
            int t=i-tailStart;
            if(t<0)return 0;
            int index=t*3/5+tailCrop,rem=t*3%5;
            return (At(data,index)*(5-rem)+At(data,index+1)*rem)/5;
        }
        var raw=new int[n];int peak=0;
        for(int i=0;i<n;i++)
        {
            // Thin out the older synthetic attack after the first 50ms.
            int weight=i<=contactHold?80:Math.Max(30,80-50*(i-contactHold)/contactFall);
            int tail=Pace(frostSoft,i);
            if(i<tailStart+tailFadeIn)
                tail=tail*Math.Max(i-tailStart,0)/tailFadeIn;
            // Physical first crack and quiet glints never imply a later hit.
            int sample=weight*At(frostPeak,i)+100*At(iceCrack,i)+180*tail;
            if(i>=n-fade)sample=(int)((long)sample*(n-1-i)/(fade-1));
            raw[i]=sample;peak=Math.Max(peak,Math.Abs(sample));
        }
        if(peak==0)return frostPeak;
        var result=new byte[2*n];
        for(int i=0;i<n;i++)
            BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(i*2,2),(short)((long)raw[i]*targetPeak/peak));
        return result;
    }
}
