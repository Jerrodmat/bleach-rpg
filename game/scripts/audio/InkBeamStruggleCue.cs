using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

// Original four-second energy collision. Retain the prior initial Beam
// transient, then emerge into a quiet nonrepeating pressure field beneath
// the existing timed X feedback. No per-frame synthesis or show recording.
internal static class InkBeamStruggleCue
{
    const int StruggleCount=176400,CollapseCount=9702;
    static readonly int[] BedK=[0,8820,17640,33075,51408,79380,110250,141120,165375,StruggleCount];
    static readonly int[] BedW=[0,0,50,88,74,100,80,94,72,0];
    static readonly int[] FoldK=[0,176,1764,4410,7938,CollapseCount],FoldW=[0,100,75,48,12,0];
    static int At(byte[] data,int i)=>i>=0&&i<data.Length/2?
        BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(i*2,2)):0;
    static int Pace(byte[] data,int i,int offset,int num,int den)
    {
        int index=i*num/den+offset,rem=i*num%den;
        return (At(data,index)*(den-rem)+At(data,index+1)*rem)/den;
    }
    static int Env(int i,int[] k,int[] w)
    {
        for(int j=0;j<k.Length-1;j++)if(i<k[j+1])return w[j]+(w[j+1]-w[j])*(i-k[j])/(k[j+1]-k[j]);
        return w[^1];
    }
    static int Tri(int p)=>(p<16384?p:p<49152?32768-p:p-65536)*2;
    internal static byte[] Struggle(byte[] beam)
    {
        if(beam.Length!=72324)return beam;
        int[] raw=new int[StruggleCount];int peak=0,l0=0,l1=0,l2=0,l3=0,p0=0,p1=0,p2=0;
        uint rng=0xA35C1A57u;
        for(int i=0;i<raw.Length;i++)
        {
            rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;
            int x=(int)(rng>>16)-32768;
            l0+=(x-l0)/36;l1+=(x-l1)/10;l2+=(x-l2)/3;l3+=(x-l3)/410;
            // Slow pressure drift across three low inharmonic modes and
            // independent filtered noise. The field is not a reused loop.
            p0=(p0+89+l3/256)&65535;p1=(p1+143+l3/128)&65535;p2=(p2+237+l3/96)&65535;
            int tone=(1300*Tri(p0)+720*Tri(p1)+430*Tri(p2))/32768;
            int pressure=(14*l0+8*(l1-l0)+4*(l2-l1))/10+tone;
            int w=Env(i,BedK,BedW);
            // 320 rather than 100 deliberately seats the residual under
            // the existing score chime; no blanket volume increase.
            int sample=At(beam,i)+w*pressure/320;
            if(i>=raw.Length-4410)sample=(int)((long)sample*(raw.Length-1-i)/4409);
            raw[i]=sample;peak=Math.Max(peak,Math.Abs(sample));
        }
        var pcm=new byte[raw.Length*2];
        for(int i=0;i<raw.Length;i++)BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i*2,2),
            (short)(peak>25559?(int)((long)raw[i]*25559/peak):raw[i]));
        return pcm;
    }
    internal static byte[] Collapse(byte[] pull,byte[] charge)
    {
        if(pull.Length!=46746||charge.Length!=64386)return pull;
        int[] raw=new int[CollapseCount];int peak=0,l0=0,l1=0;
        for(int i=0;i<raw.Length;i++)
        {
            int a=At(pull,13230-i);l0+=(a-l0)/6;
            int b=Pace(charge,i,17640,3,2);l1+=(b-l1)/8;
            int w=Env(i,FoldK,FoldW);
            int sample=w*(88*l0+22*(a-l0)+50*l1+14*(b-l1))/10000;
            if(i>=raw.Length-1323)sample=sample*(raw.Length-1-i)/1322;
            raw[i]=sample;peak=Math.Max(peak,Math.Abs(sample));
        }
        if(peak==0)return pull;
        var pcm=new byte[raw.Length*2];
        for(int i=0;i<raw.Length;i++)BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i*2,2),(short)((long)raw[i]*18022/peak));
        return pcm;
    }
}
