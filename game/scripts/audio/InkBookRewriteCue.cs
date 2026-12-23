using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

// Original tactile paper/record texture for a qualified real Rewrite.
// Same single admitted cut, subsequent symbolic leaf fold only, no hit,
// rewind, extra gameplay action or secondary playback.
internal static class InkBookRewriteCue
{
    static int At(byte[] pcm,int i)=>i>=0&&i<pcm.Length/2?
        BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(i*2,2)):0;
    static int Env(int a,int rise,int steady,int end)
    {
        if(a<=0||a>=end)return 0;
        if(a<rise)return a*100/rise;
        if(a<steady)return 100;
        return (end-a)*100/(end-steady);
    }
    static int Tri(int phase)
    {
        int x=phase&65535;
        return x<16384?x:x<49152?32768-x:x-65536;
    }
    internal static byte[] Compose(byte[] old,byte[] page,bool peak)
    {
        int n=peak?28224:25578;
        if(old.Length!=n*2||page.Length<4||page.Length%2!=0)return old;
        uint rng=peak?0xB00CE5A2u:0xB00CE5A1u;
        int low=0,paper=0,flutter=0,reverse=0,phase=0,max=0;
        var raw=new int[n];
        for(int i=0;i<n;i++)
        {
            rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;int noise=(int)(rng>>16)-32768;
            low+=(noise-low)/42;paper+=(noise-paper)/5;
            flutter+=(Math.Abs(paper-low)-flutter)/59;
            // Original paired leaves appear at .080/.161s, then bookmark
            // branch at .215/.255s. These are gradual paper folds.
            int first=Env(i-3528,1764,3528,15435);
            int second=Env(i-7056,1764,3969,peak?20286:17640);
            int reversed=At(page,13230-Math.Max(0,i-7056)*4/5);
            reverse+=(reversed-reverse)/7;
            int grain=(paper-low)*(22+flutter%15);
            int leaves=(grain*first+(grain/2+reverse*20)*second)/100;
            int glint=Env(i-11246,1323,2205,peak?10349:8379);
            phase=(phase+1670+Math.Max(0,i-11246)/42)&65535;
            int bookmark=Tri(phase)*10*glint/100;
            int weight=i<2205?100:Math.Max(37,100-(i-2205)/90);
            int result=weight*At(old,i)+leaves+bookmark;
            const int fade=2205;
            if(i>=n-fade)result=(int)((long)result*(n-1-i)/(fade-1));
            raw[i]=result;max=Math.Max(max,Math.Abs(result));
        }
        if(max==0)return old;
        var pcm=new byte[n*2];const int cap=22937;
        for(int i=0;i<n;i++)BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i*2,2),(short)((long)raw[i]*cap/max));
        return pcm;
    }
}
