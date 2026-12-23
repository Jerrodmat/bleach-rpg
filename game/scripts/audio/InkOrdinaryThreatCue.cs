using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

// Original ordinary Hollow inhales/brushes before actual nearby attack
// commitments. No new recordings, UI note, impact or gameplay clock.
internal static class InkOrdinaryThreatCue
{
    static int At(byte[] data,int i)=>i>=0&&i<data.Length/2?
        BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(i*2,2)):0;
    static int Pace(byte[] data,int i,int offset,int num,int den)
    {
        int index=i*num/den+offset,rem=i*num%den;
        return (At(data,index)*(den-rem)+At(data,index+1)*rem)/den;
    }
    static int Env(int i,int rise,int plateau,int tail,int tailLevel)
    {
        if(i<rise)return i*100/rise;
        if(i<plateau)return 100;
        if(i<tail)return 100-(i-plateau)*(100-tailLevel)/(tail-plateau);
        return tailLevel;
    }
    internal static byte[] Compose(int family,byte[] claw,byte[] edge,byte[] maw,byte[] pull)
    {
        if(claw.Length!=18080||edge.Length!=33516||maw.Length!=55566||pull.Length!=46746)return claw;
        int n=family switch{0=>9702,1=>8820,_=>13230},cap=family==1?19004:19660;
        int[] raw=new int[n];int peak=0,l0=0,l1=0;
        for(int i=0;i<n;i++)
        {
            int sample;
            if(family==0)
            {
                // An inward breath and low rushing pressure: same material
                // for the normal hunter and its actual forward lunge.
                int a=At(pull,13230-i);l0+=(a-l0)/5;
                int b=Pace(claw,i,2646,5,4);l1+=(b-l1)/6;
                int w=Env(i,221,2646,6615,18);
                sample=w*(82*l0+32*(a-l0)+44*l1+14*(b-l1))/10000;
            }
            else if(family==1)
            {
                // The short flank rake has a light, dry brushing edge and
                // softened bone undercurrent, not the attack's hit sound.
                int a=Pace(claw,i,1323,6,5);l0+=(a-l0)/4;
                int b=Pace(edge,i,2205,5,4);l1+=(b-l1)/7;
                int w=Env(i,176,2205,5292,15);
                sample=w*(30*l0+48*(a-l0)+62*l1+24*(b-l1))/10000;
            }
            else
            {
                // A broad, lower creature strain for the slower committed
                // Sentry sweep, not a rare Maw Basin roar or a hit.
                int a=Pace(maw,i,2205,3,4);l0+=(a-l0)/7;
                int b=Pace(pull,i,1323,4,5);l1+=(b-l1)/5;
                int w=Env(i,331,3969,9702,22);
                sample=w*(86*l0+34*(a-l0)+58*l1+14*(b-l1))/10000;
            }
            if(i>=n-2205)sample=sample*(n-1-i)/2204;
            raw[i]=sample;peak=Math.Max(peak,Math.Abs(sample));
        }
        if(peak==0)return claw;
        var result=new byte[n*2];
        for(int i=0;i<n;i++)BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(i*2,2),(short)((long)raw[i]*cap/peak));
        return result;
    }
}
