using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

// Five rare, accepted Hollow evolution reveals, not another combat sound
// or a generic Bankai burst. Original fixed integer V3 material fusions,
// prewarmed once; no sample allocation/resampling at actual menu acceptance.
internal static class InkEvolutionCue
{
    readonly record struct Recipe(int Samples,int Peak,int Main,int Accent,int Delay,
        int SpeedNumerator,int SpeedDenominator,int MainLow,int AccentLow);
    static Recipe For(int stage)=>stage switch
    {
        // Small -> Medium: sharp new claws and an opening body shell.
        1=>new(40793,21299,100,42,4410,1,1,1,1),
        // Medium -> Large: weightier body/bone growth.
        2=>new(43659,21954,100,65,6615,1,1,1,4),
        // Large -> Gillian: second, slower deep pressure voice in the mass.
        3=>new(46526,23592,100,85,5292,4,5,1,3),
        // Gillian -> Adjuchas: sharper, faster singular predatory material.
        4=>new(49392,22282,100,73,2646,5,4,1,1),
        // Adjuchas -> Vasto: condensed body pressure and brief inward draw.
        _=>new(52259,20316,100,45,0,1,1,3,1)
    };
    internal static byte[] Compose(int stage,byte[] main,byte[] accent)
    {
        if(stage is <1 or >5 || main.Length<4 || accent.Length<4 ||
            (main.Length&1)!=0 || (accent.Length&1)!=0)return main;
        var r=For(stage);
        const int fade=4410,reverse=12348,drawIn=1102,drawOut=882;
        int At(byte[] data,int i)=>i>=0 && i<data.Length/2?
            BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(i*2,2)):0;
        var raw=new int[r.Samples];int peak=0,loMain=0,loAccent=0;
        for(int i=0;i<r.Samples;i++)
        {
            int a=At(main,i),b;
            if(stage==5)
            {
                b=i<reverse?At(accent,reverse-1-i):0;
                if(i<drawIn)b=(int)((long)b*i/drawIn);
                if(i>=reverse-drawOut&&i<reverse)
                    b=(int)((long)b*(reverse-1-i)/(drawOut-1));
            }
            else
            {
                int at=i-r.Delay;
                b=at>=0?At(accent,at*r.SpeedNumerator/r.SpeedDenominator):0;
            }
            loMain+=(a-loMain)/r.MainLow;loAccent+=(b-loAccent)/r.AccentLow;
            int q=r.Main*loMain+r.Accent*loAccent;
            if(i>=r.Samples-fade)q=(int)((long)q*(r.Samples-1-i)/(fade-1));
            raw[i]=q;peak=Math.Max(peak,Math.Abs(q));
        }
        if(peak==0)return main;
        var pcm=new byte[2*r.Samples];
        for(int i=0;i<r.Samples;i++)
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i*2,2),(short)((long)raw[i]*r.Peak/peak));
        return pcm;
    }
}
