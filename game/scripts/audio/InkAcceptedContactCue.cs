using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

// Original V3 source material, no added sampled asset, no gameplay-time
// synthesis. Metallic slash edge versus a rounded body hit; counter body
// and the physical weapon are now one authored transient, not two voices.
internal static class InkAcceptedContactCue
{
    static int At(byte[] data,int i)=>i>=0&&i<data.Length/2?
        BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(i*2,2)):0;
    static int Pace(byte[] data,int i,int offset,int num,int den)
    {
        if(i<0)return 0;
        int index=i*num/den+offset,rem=i*num%den;
        return (At(data,index)*(den-rem)+At(data,index+1)*rem)/den;
    }
    static byte[] Finish(int[] raw,int peak,int cap)
    {
        var pcm=new byte[raw.Length*2];
        for(int i=0;i<raw.Length;i++)
        {
            int sample=peak>cap?(int)((long)raw[i]*cap/peak):raw[i];
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i*2,2),(short)sample);
        }
        return pcm;
    }
    internal static byte[] Blade(byte[] slash,byte[] impact)
    {
        if(slash.Length!=20728||impact.Length!=18964)return impact;
        int n=impact.Length/2,peak=0,low=0;int[] raw=new int[n];
        for(int i=0;i<n;i++)
        {
            int edge=Pace(slash,i,2646,5,4);low+=(edge-low)/5;
            int bright=edge-low,env=Math.Min(Math.Max(0,3087-i),882);
            int sample=(85*At(impact,i)+(75*bright+20*low)*env/882)/100;
            if(i<176)sample=sample*i/176;
            if(i>=n-1764)sample=sample*(n-1-i)/1763;
            raw[i]=sample;peak=Math.Max(peak,Math.Abs(sample));
        }
        return Finish(raw,peak,23920);
    }
    // The old physical .78-pitched and generic .64-pitched body layers
    // overlap inside one prewarmed .336s material. The physical attack is
    // retained; low pressure supports it without competing for voice slots.
    internal static byte[] Counter(byte[] contact,byte[] impact)
    {
        if(contact.Length<4||(contact.Length&1)!=0||impact.Length!=18964)return contact;
        const int n=14816;int[] raw=new int[n];int peak=0,low=0;
        for(int i=0;i<n;i++)
        {
            int a=Pace(contact,i,0,39,50),b=Pace(impact,i,0,16,25);low+=(b-low)/4;
            int sample=(80*a+55*low+14*(b-low))/100;
            if(i<132)sample=sample*i/132;
            if(i>=n-1764)sample=sample*(n-1-i)/1763;
            raw[i]=sample;peak=Math.Max(peak,Math.Abs(sample));
        }
        return Finish(raw,peak,22500);
    }
}
