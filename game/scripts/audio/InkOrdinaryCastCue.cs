using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

// Original ordinary ranged threat language: two short resource families,
// each with actual ignition and visual discharge cues. No body impact,
// spoken anime sample, independently scheduled sound, or gameplay clock.
internal static class InkOrdinaryCastCue
{
    static readonly int[] BalaInK=[0,441,4410,13230,21168,26460],BalaInW=[0,58,100,78,28,0];
    static readonly int[] BalaEdgeK=[0,220,882,2646,4851,26460],BalaEdgeW=[0,100,90,46,0,0];
    static readonly int[] BalaOutK=[0,132,1764,5292,8820,11466],BalaOutW=[0,100,80,36,14,0];
    static readonly int[] HadoInK=[0,441,3528,10584,21168,27342],HadoInW=[0,65,100,80,25,0];
    static readonly int[] HadoOutK=[0,132,1764,5292,10584,13230],HadoOutW=[0,100,90,44,18,0];
    static int At(byte[] data,int i)=>i>=0&&i<data.Length/2?
        BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(i*2,2)):0;
    static int Pace(byte[] data,int i,int offset,int num,int den)
    {
        if(i<0)return 0;
        int index=i*num/den+offset,rem=i*num%den;
        return (At(data,index)*(den-rem)+At(data,index+1)*rem)/den;
    }
    static int Env(int i,int[] k,int[] w)
    {
        for(int j=0;j<k.Length-1;j++)if(i<k[j+1])return w[j]+(w[j+1]-w[j])*(i-k[j])/(k[j+1]-k[j]);
        return w[^1];
    }
    internal static byte[] Compose(int family,byte[] charge,byte[] pull,byte[] sonic,byte[] mirror,byte[] needle,byte[] slash)
    {
        if(charge.Length!=64386||pull.Length!=46746||sonic.Length!=52038||mirror.Length!=46746||needle.Length!=26460||slash.Length!=20728)
            return family%2==0?charge:sonic;
        int n=family switch{0=>26460,1=>11466,2=>27342,_=>13230};
        int cap=family switch{0=>19660,1=>21900,2=>19004,_=>20971};
        int[] raw=new int[n];int peak=0,l0=0,l1=0,l2=0;
        for(int i=0;i<n;i++)
        {
            int z;
            switch(family)
            {
                case 0:
                {
                    // An audible soft pressure ignition, drawing inward
                    // around the actual Pulse; the old late Charge air
                    // never covers the first pressure marker by itself.
                    int a=At(pull,19000-i);l0+=(a-l0)/7;
                    int b=Pace(charge,i-2205,13230,3,4);l1+=(b-l1)/6;
                    int c=Pace(sonic,i,882,1,1);l2+=(c-l2)/6;
                    int w=Env(i,BalaInK,BalaInW),e=Env(i,BalaEdgeK,BalaEdgeW);
                    z=w*(85*l0+24*(a-l0)+56*l1+18*(b-l1))/10000+e*(62*l2+25*(c-l2))/10000;
                    break;
                }
                case 1:
                {
                    // The compressed Bala release travels out, not a
                    // rounded body hit. Its separate actual Hurt is intact.
                    int a=Pace(sonic,i,882,4,3);l0+=(a-l0)/5;
                    int b=Pace(slash,i,2205,6,5);l1+=(b-l1)/4;
                    int c=Pace(pull,i-1323,1323,5,4);l2+=(c-l2)/7;
                    int w=Env(i,BalaOutK,BalaOutW);
                    z=w*(88*l0+52*(a-l0)+38*(b-l1)+30*l2)/10000;
                    break;
                }
                case 2:
                {
                    // A cooler spectral ignition for this game's fixed
                    // Hadō lane. No spoken incantation or generic UI note.
                    int a=Pace(mirror,i,2205,5,6);l0+=(a-l0)/4;
                    int b=Pace(charge,i-1764,14112,3,4);l1+=(b-l1)/4;
                    int c=Pace(needle,i-3528,882,3,5);l2+=(c-l2)/3;
                    int w=Env(i,HadoInK,HadoInW);
                    z=w*(52*l0+44*(a-l0)+28*l1+12*(b-l1)+20*l2+18*(c-l2))/10000;
                    break;
                }
                default:
                {
                    // Thin bright release travels down the authored lane;
                    // it is still real on a sidestep, without any hit cue.
                    int a=Pace(needle,i,882,5,4);l0+=(a-l0)/3;
                    int b=Pace(mirror,i-1323,1764,4,3);l1+=(b-l1)/4;
                    int c=Pace(slash,i,2205,4,3);l2+=(c-l2)/5;
                    int w=Env(i,HadoOutK,HadoOutW);
                    z=w*(56*l0+72*(a-l0)+36*l1+25*(b-l1)+30*(c-l2))/10000;
                    break;
                }
            }
            if(i>=n-2205)z=z*(n-1-i)/2204;
            raw[i]=z;peak=Math.Max(peak,Math.Abs(z));
        }
        if(peak==0)return family%2==0?charge:sonic;
        var pcm=new byte[n*2];
        for(int i=0;i<n;i++)BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i*2,2),(short)((long)raw[i]*cap/peak));
        return pcm;
    }
}
