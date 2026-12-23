using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

/// <summary>
/// Original hostile Cero warning ignition. Give the actual warning's first
/// frame an audible pressure cue, not a premature beam, hit, or another
/// voice. The last 0.46s of source charge remain bit-exact.
/// </summary>
internal static class InkGuardianCeroIgnition
{
    // 0.27s at 44.1k = 0.45s at the original committed .60 pitch.
    const int Count=11907,Offset=19845;
    static readonly int[] Times=[0,176,882,2381,5292,8379,Count];
    static readonly int[] Envelope=[0,1024,973,819,584,307,0];

    static int Tri(uint phase)
    {
        int p=(int)(phase>>16);
        return p<32768?p*2-32768:98303-p*2;
    }

    static uint Advance(uint phase,int from,int rise,int i)
    {
        int hz=from+rise*i/Count;
        return unchecked(phase+(uint)(((ulong)hz<<32)/44100UL));
    }

    internal static byte[] Compose(byte[] charge)
    {
        if((charge.Length&1)!=0||charge.Length/2<Offset+Count)return charge;
        // One fixed scene-prewarmed PCM resource; the original charge bank
        // remains unmodified for player/sandbox and other cue synthesis.
        byte[] result=(byte[])charge.Clone();
        int low=0,body=0,edge=0,knot=0;
        uint a=0,b=0;
        for(int i=0;i<Count;i++)
        {
            int source=BinaryPrimitives.ReadInt16LittleEndian(charge.AsSpan(2*(i+Offset),2));
            low+=(source-low)/5;
            a=Advance(a,280,235,i);b=Advance(b,620,338,i);
            body+=(Tri(a)-body)/3;edge+=(Tri(b)-edge)/3;
            if(i>=Times[knot+1])knot++;
            int env=Envelope[knot]+(Envelope[knot+1]-Envelope[knot])*
                (i-Times[knot])/(Times[knot+1]-Times[knot]);
            // Fast soft ignition, converging pressure tones and a darkened
            // crop of the SAME original non-contact Charge. Smoothly yield
            // to the unmodified rising growl; no crash transient here.
            int accent=(int)((long)(25*body+11*edge+32*(source-low)+23*low)*env/102400);
            int original=BinaryPrimitives.ReadInt16LittleEndian(charge.AsSpan(2*i,2));
            BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(2*i,2),
                (short)Math.Clamp(original+accent,short.MinValue,short.MaxValue));
        }
        return result;
    }
}
