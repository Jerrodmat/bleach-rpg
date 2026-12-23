using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

// Original bronze-toll acoustic identity: one existing real phase impact,
// actual embedded CC0 struck-metal clapper and damped inharmonic modes.
// These are the three real timing beats, not invented attacks or a loop.
internal static class InkTollBellCue
{
    static readonly int[] Quarter=
    [
        0,804,1608,2410,3212,4011,4808,5602,6393,7179,7962,8739,9512,10278,11039,11793,
        12539,13279,14010,14732,15446,16151,16846,17530,18204,18868,19519,20159,20787,21403,
        22005,22594,23170,23731,24279,24811,25329,25832,26319,26790,27245,27683,28105,
        28510,28898,29268,29621,29956,30273,30571,30852,31113,31356,31580,31785,31971,
        32137,32285,32412,32521,32609,32678,32728,32757,32767
    ];
    static readonly int[] Frequencies=[218,436,522,654,872,1308,1831],Weights=[22,45,20,15,14,10,7],
        Decays=[4400,3800,3000,2200,1500,850,500],Starts=[0,13,41,2,29,51,17],
        Lengths=[19845,15266,11674],Ratios=[80,104,136];
    static int Point(int i)
    {
        i&=255;
        return i<64?Quarter[i]:i<128?Quarter[128-i]:i<192?-Quarter[i-128]:-Quarter[256-i];
    }
    static int Sin(int phase)
    {
        int p=phase>>16,f=phase&65535;
        return (Point(p)*(65536-f)+Point(p+1)*f)/65536;
    }
    static int At(ReadOnlySpan<short> a,int i)=>i>=0&&i<a.Length?a[i]:0;
    static int Linear(ReadOnlySpan<short> a,int loc,int den)
    {
        int j=loc/den,f=loc%den;
        return (At(a,j)*(den-f)+At(a,j+1)*f)/den;
    }
    internal static byte[]? Compose(int beat)
    {
        if(beat<0||beat>=Lengths.Length)return null;
        ReadOnlySpan<short> anvil=InkFoley.TollBellAnvil;
        if(anvil.Length!=7056)return null;
        int n=Lengths[beat],ratio=Ratios[beat],max=0,prev=0;
        int[] raw=new int[n],amp=new int[Frequencies.Length],phase=new int[amp.Length],
            d=new int[amp.Length],step=new int[amp.Length];
        for(int k=0;k<amp.Length;k++)
        {
            amp[k]=65536;phase[k]=Starts[k]<<16;d[k]=Decays[k]*100/ratio;
            step[k]=(int)(((long)Frequencies[k]*ratio*16777216+2205000)/4410000);
        }
        for(int i=0;i<n;i++)
        {
            int v=0;
            // Continuous modal phase, separate decay per bell mode. The
            // existing rising .80,1.04,1.36 progression selects tuning.
            for(int k=0;k<amp.Length;k++)
            {
                v+=(int)((long)Sin(phase[k])*Weights[k]*amp[k]/65536);
                phase[k]=(phase[k]+step[k])&0xffffff;
                amp[k]=Math.Max(0,amp[k]-Math.Max(1,amp[k]/d[k]));
            }
            int direct=Linear(anvil,i*ratio,200);
            int age=i*ratio/100;
            int steelWeight=age<900?72:Math.Max(10,72-(age-900)/60);
            int result=v+direct*steelWeight;
            if(i<132)result=(int)((long)result*i/132);
            int fade=n/6;
            if(i>=n-fade)result=(int)((long)result*(n-1-i)/(fade-1));
            raw[i]=i<n-1?(result*3+prev)/4:0;
            prev=result;max=Math.Max(max,Math.Abs(raw[i]));
        }
        if(max==0)return null;
        var pcm=new byte[n*2];
        for(int i=0;i<n;i++)
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i*2,2),
                (short)((long)raw[i]*23000*13/(10L*max+3L*Math.Abs(raw[i]))));
        return pcm;
    }
}
