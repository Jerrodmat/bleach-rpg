using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

// Original pressure language, not a move/transform recording. Both
// resources are prewarmed once, at the existing actual R accepted cues.
internal static class InkReiatsuCue
{
    internal static byte[] Compose(bool burst,byte[] release,byte[] charge,byte[] pull,byte[] impact)
    {
        if(release.Length<4||charge.Length<4||pull.Length<4||impact.Length<4||
            ((release.Length|charge.Length|pull.Length|impact.Length)&1)!=0)return burst?release:pull;
        int n=burst?41895:8379,fade=burst?4410:3528,targetPeak=burst?21900:15360;
        static int At(byte[] data,int i)=>i>=0&&i<data.Length/2?
            BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(i*2,2)):0;
        static int Pace(byte[] data,int i,int num,int den,int delay=0,int offset=0)
        {
            int t=i-delay;if(t<0)return 0;
            int index=t*num/den+offset,rem=t*num%den;
            return (At(data,index)*(den-rem)+At(data,index+1)*rem)/den;
        }
        var raw=new int[n];int peak=0,low0=0,low1=0,low2=0;
        for(int i=0;i<n;i++)
        {
            int sample;
            if(!burst)
            {
                // Air folds inward, not the sharp forward movement zip.
                // A soft reverse crop of original pressure and pull noise,
                // darkened with small residual air edge, closes to silence.
                int a=At(charge,26019-i),b=Pace(pull,i,6,5);
                low0+=(a-low0)/5;low1+=(b-low1)/4;
                sample=80*low0+80*low1+30*(a-low0)+30*(b-low1);
                if(i<882)sample=(int)((long)sample*i/882);
            }
            else
            {
                // A short low shock and a spreading airy pressure decay,
                // never a separate release animation, hit or charging sound.
                int a=At(release,i);
                low0+=(At(impact,i)-low0)/8;
                low1+=(a-low1)/3;
                low2+=(Pace(charge,i,5,6,2205,4410)-low2)/5;
                int tail=low2;
                if(i<4851)tail=tail*Math.Max(0,i-2205)/2646;
                if(i>=9702)tail=tail*Math.Max(0,30870-i)/21168;
                sample=100*low0+70*low1+55*tail+40*(a-low1);
            }
            if(i>=n-fade)sample=(int)((long)sample*(n-1-i)/(fade-1));
            raw[i]=sample;peak=Math.Max(peak,Math.Abs(sample));
        }
        if(peak==0)return burst?release:pull;
        var result=new byte[2*n];
        for(int i=0;i<n;i++)
            BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(i*2,2),(short)((long)raw[i]*targetPeak/peak));
        return result;
    }
}
