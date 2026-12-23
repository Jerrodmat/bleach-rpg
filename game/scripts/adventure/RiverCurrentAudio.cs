using Godot;

namespace Adventure;

// Original environmental sound. No recording or new voice; one scene-local
// looping river source with immutable PCM shared across scene re-entry.
internal static class RiverCurrentAudio
{
    internal const int Rate=24000,Frames=Rate*12;
    static byte[]? cached;
    static uint Next(ref uint seed)
    {
        seed^=seed<<13;seed^=seed>>17;seed^=seed<<5;
        return seed;
    }

    internal static AudioStreamWav Stream()=>new()
    {
        Format=AudioStreamWav.FormatEnum.Format16Bits,Stereo=false,MixRate=Rate,
        LoopMode=AudioStreamWav.LoopModeEnum.Forward,LoopBegin=0,LoopEnd=Frames,
        Data=cached??=Render()
    };

    // Warm the flow filters on one complete repeat before recording.
    // Irregular short, softly voiced surface ripples wrap across the same
    // seam; no artificial fade to silence or repeating playback restart.
    static byte[] Render()
    {
        var raw=new int[Frames];var mix=new int[Frames];
        uint state=0xB710CFE5;
        for(int i=0;i<Frames;i++)raw[i]=(int)(Next(ref state)&65535)-32768;
        int fast=0,mid=0,slow=0;
        for(int pass=0;pass<2;pass++)
        for(int i=0;i<Frames;i++)
        {
            int x=raw[i];
            fast+=(x-fast)/6;mid+=(x-mid)/31;slow+=(x-slow)/140;
            if(pass==0)continue;
            int flow=(fast-mid)*3+(mid-slow)*4+(x-fast)/10;
            mix[i]=flow*(256+Math.Clamp(slow/40,-50,50))/256;
        }

        state=0x4CE1DA47;
        for(int n=0;n<190;n++)
        {
            int begin=(int)(Next(ref state)%Frames),len=720+(int)(Next(ref state)%2140);
            int hz=430+(int)(Next(ref state)%950),glide=90+(int)(Next(ref state)%440);
            int weight=55+(int)(Next(ref state)%77);
            uint phase=Next(ref state);
            int ripple=0,body=0;
            for(int k=0;k<len;k++)
            {
                int at=(begin+k)%Frames,x=raw[at];
                ripple+=(x-ripple)/3;body+=(ripple-body)/17;
                phase=unchecked(phase+(uint)(((ulong)(hz+glide*k/len)<<32)/Rate));
                int triangle=Math.Abs((int)(phase>>16)-32768)-16384;
                int envelope=Math.Min(256,Math.Min(k*256/(len/7),(len-1-k)*256/(len*3/4)));
                envelope=envelope*envelope/256;
                int bubble=((ripple-body)*3+triangle)/4;
                mix[at]+=(bubble*envelope/256)*weight/256;
            }
        }

        // Retain ordinary ambience headroom rather than normalizing peaks
        // to full scale. One deterministic int-to-PCM conversion.
        long sum=0;int peak=0;
        foreach(int x in mix){sum+=(long)x*x;peak=Math.Max(peak,Math.Abs(x));}
        double gain=Math.Min(5242d/Math.Sqrt((double)sum/Frames),21948d/peak);
        var pcm=new byte[Frames*2];
        for(int i=0;i<Frames;i++)
        {
            short sample=(short)Math.Clamp((int)(mix[i]*gain),-21948,21948);
            pcm[i*2]=(byte)sample;pcm[i*2+1]=(byte)(sample>>8);
        }
        return pcm;
    }
}
