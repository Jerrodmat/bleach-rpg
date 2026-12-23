using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

// One contiguous original steel extension and contraction, not a new
// second hit. Exact authored Shinso pose times, Bankai-only dust resonance.
internal static class InkShinsoStrokeCue
{
    static int At(byte[] pcm,int i)=>i>=0&&i<pcm.Length/2?
        BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(i*2,2)):0;
    static int Linear(byte[] pcm,int index,int divisor)
    {
        int j=index/divisor,f=index%divisor;
        return (At(pcm,j)*(divisor-f)+At(pcm,j+1)*f)/divisor;
    }
    static int Env(int i,int a,int b,int c,int d)
    {
        if(i<=a||i>=d)return 0;
        if(i<b)return (i-a)*100/(b-a);
        if(i<=c)return 100;
        return (d-i)*100/(d-c);
    }
    internal static byte[] Compose(byte[] old,byte[] slash,bool peak,bool finale)
    {
        int n=finale?(peak?21168:18522):(peak?15876:13230);
        if(old.Length!=n*2||slash.Length<4||slash.Length%2!=0)return old;
        // Rounded 44.1kHz sample locations from actual ShinsoBladeArt.Sample:
        // 14ms onset; Shikai 70/89/153ms, Bankai 47/71/114ms.
        const int start=617;
        int arrive=peak?2073:3087,hold=peak?3131:3925,end=peak?5027:6747;
        uint rng=0x5A1A5001u+(peak?1u:0u)+(finale?4u:0u);
        int[] raw=new int[n];int max=0,lo=0,mid=0,hi=0,returnLow=0,physical=0,prev=0;
        for(int i=0;i<n;i++)
        {
            rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;
            int noise=(int)(rng>>16)-32768;
            lo+=(noise-lo)/47;mid+=(noise-mid)/7;hi+=(noise-hi)/3;
            int v=Linear(old,i*(peak?9:7),5);
            physical+=(v-physical)/2;v=(v+physical*3)/4;
            int w=Env(i,0,265,hold,end);
            int e=Env(i,start,arrive-441,arrive+220,hold+441);
            int blade=Linear(slash,(Math.Max(0,i-start)+882)*(peak?6:5),5);
            int sustain=((mid-lo)*(finale?42:34)+(hi-mid)*13)*e/100;
            int r=Env(i,hold-176,hold+265,end-397,end);
            int rev=At(slash,3528-Math.Max(0,i-(hold-176))*(peak?8:6)/5);
            returnLow+=(rev-returnLow)/5;
            int retract=(returnLow*68+(rev-returnLow)*38+(mid-lo)*32)*r/100;
            // A quiet particulate wash only in the old Bankai's .062-.255s
            // visible steel dust. No poison audio or additional hit event.
            int dust=peak?Env(i,2734,4498,5645,11246):0;
            int dustGrain=((hi-mid)*8+(mid-lo)*17)*dust/100;
            int result=v*88*w/100+blade*48*e/100+sustain+retract+dustGrain;
            raw[i]=i<(peak?11246:end)?(result*2+prev)/3:0;
            prev=result;max=Math.Max(max,Math.Abs(raw[i]));
        }
        if(max==0)return old;
        // Fixed stage ceilings and a smooth rational saturation maintain
        // old whole-clip RMS without a louder or harder contact click.
        int cap=peak?(finale?22937:20800):(finale?21800:18400);
        var pcm=new byte[n*2];
        for(int i=0;i<n;i++)
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i*2,2),
                (short)((long)raw[i]*cap*17/(10L*max+7L*Math.Abs(raw[i]))));
        return pcm;
    }
}
