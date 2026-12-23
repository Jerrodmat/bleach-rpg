using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

// Actual Quincy guardian discharge, not a player contact or a second
// warning. Deterministic composition from pinned original V3 materials.
// The multiple projectile lanes share one native gameplay impact; the
// clusters below are a single sub-25ms acoustic attack, never extra hits.
internal static class InkGuardianProjectileCue
{
    internal static byte[] Compose(int family,byte[] bow,byte[] arrow,byte[] storm,byte[] choir)
    {
        if(family is <0 or >2 || bow.Length<4 || arrow.Length<4 || storm.Length<4 || choir.Length<4 ||
            ((bow.Length|arrow.Length|storm.Length|choir.Length)&1)!=0)return bow;
        int n=family switch{0=>13230,1=>15876,_=>23814};
        int fade=family switch{0=>1764,1=>2205,_=>3528};
        const int targetPeak=22937;
        static int At(byte[] data,int i)=>i>=0&&i<data.Length/2?
            BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(2*i,2)):0;
        static int Pace(byte[] data,int i,int numerator,int denominator,int delay=0,int offset=0)
        {
            int t=i-delay;
            if(t<0)return 0;
            int index=t*numerator/denominator+offset,rem=t*numerator%denominator;
            return (At(data,index)*(denominator-rem)+At(data,index+1)*rem)/denominator;
        }
        var raw=new int[n];int peak=0;
        for(int i=0;i<n;i++)
        {
            int sample;
            if(family==0) // single bow snap followed by reishi air edge
                sample=100*At(bow,i)+65*Pace(arrow,i,6,5,132);
            else if(family==1) // same simultaneous three-lane release
                sample=90*At(arrow,i)+50*Pace(bow,i,9,8)+47*Pace(bow,i,8,9,397)+43*Pace(bow,i,5,4,882);
            else // a bright shower and joined soft reishi shimmer
            {
                sample=100*At(storm,i)+32*Pace(bow,i,7,6)+28*Pace(arrow,i,6,5,220)+
                    35*Pace(bow,i,9,8,661)+24*Pace(arrow,i,8,9,1102);
                // Crop away the Choir's onset and ease in its slower tail.
                // No late per-arrow transient implying a second attack.
                int tail=Pace(choir,i,3,4,1764,1764);
                if(i<3528)tail=tail*Math.Max(i-1764,0)/1764;
                sample+=140*tail;
            }
            if(i>=n-fade)sample=(int)((long)sample*(n-1-i)/(fade-1));
            raw[i]=sample;peak=Math.Max(peak,Math.Abs(sample));
        }
        if(peak==0)return bow;
        var result=new byte[2*n];
        for(int i=0;i<n;i++)
            BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(i*2,2),(short)((long)raw[i]*targetPeak/peak));
        return result;
    }
}
