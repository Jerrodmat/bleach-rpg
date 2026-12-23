using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

// Exact scene-prewarmed original audio for the actual Twin cross and
// Demi-Hollow crescent. Both are ONE accepted finale voice. The second
// acoustic edge follows the existing authored visual beat, not damage.
internal static class InkNightArcFinaleCue
{
    internal static byte[] Compose(bool demi,byte[] opener,byte[] finale,byte[] swish,byte[] beam,byte[] pressure)
    {
        if(opener.Length<4||finale.Length<4||swish.Length<4||beam.Length<4||pressure.Length<4||
            ((opener.Length|finale.Length|swish.Length|beam.Length|pressure.Length)&1)!=0)return finale;
        int n=demi?29988:finale.Length/2;
        const int fade=3528,targetPeak=22937;
        if(n<=fade)return finale;
        static int At(byte[] data,int i)=>i>=0&&i<data.Length/2?
            BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(2*i,2)):0;
        static int Pace(byte[] data,int i,int numerator,int denominator,int delay=0)
        {
            int t=i-delay;if(t<0)return 0;
            int index=t*numerator/denominator,rem=t*numerator%denominator;
            return (At(data,index)*(denominator-rem)+At(data,index+1)*rem)/denominator;
        }
        var raw=new int[n];int peak=0,low=0;
        for(int i=0;i<n;i++)
        {
            int sample;
            if(!demi)
            {
                // Actual cross: first bright horizontal draw, then the
                // heavier vertical edge 90ms later (visual starts ~12/102ms).
                sample=100*Pace(opener,i,6,5)+80*Pace(swish,i,6,5)+
                    100*Pace(finale,i,5,6,3969)+60*Pace(swish,i,10,11,3969);
            }
            else
            {
                // One directed Getsuga edge; concentrated Cero pressure
                // joins within 20ms at the existing crimson crescent core.
                // Muffled Hollow underbody never obscures the bright blade.
                low+=(At(pressure,i-882)-low)/4;
                sample=80*At(finale,i)+50*Pace(swish,i,5,4)+90*At(beam,i-882)+140*low;
            }
            if(i>=n-fade)sample=(int)((long)sample*(n-1-i)/(fade-1));
            raw[i]=sample;peak=Math.Max(peak,Math.Abs(sample));
        }
        if(peak==0)return finale;
        var result=new byte[2*n];
        for(int i=0;i<n;i++)
            BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(i*2,2),(short)((long)raw[i]*targetPeak/peak));
        return result;
    }
}
