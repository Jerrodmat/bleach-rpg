using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

// One original prewarmed sound for a real positive wound exchange.
// Both pitch contours are simultaneous sides of one completed transaction;
// no second projectile, heal, sound event or damage clock.
internal static class InkAntithesisExchangeCue
{
    static int At(byte[] pcm,int i)=>i>=0&&i<pcm.Length/2?
        BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(i*2,2)):0;
    static int Env(int age,int rise,int steady,int end)
    {
        if(age<=0||age>=end)return 0;
        if(age<rise)return age*100/rise;
        if(age<steady)return 100;
        return (end-age)*100/(end-steady);
    }
    static int Tri(int p)
    {
        int x=p&65535;
        return x<16384?x:x<49152?32768-x:x-65536;
    }
    internal static byte[] Compose(byte[] old,byte[] opener,bool peak)
    {
        int n=peak?37044:34398;
        if(old.Length!=n*2||opener.Length<4||opener.Length%2!=0)return old;
        var raw=new int[n];int max=0,up=0,down=0,low=0,glass=0,air=0;
        uint rng=peak?0xA171A635u:0xA171A631u;
        for(int i=0;i<n;i++)
        {
            rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;int noise=(int)(rng>>16)-32768;
            low+=(noise-low)/46;glass+=(noise-glass)/4;
            // Opposed curved energy lanes. The contours cross about .20s
            // as a continuous, quiet reishi wash, not new attacks.
            int age=Math.Max(0,i-1764);
            int motion=Math.Min(age,13230);
            up=(up+990+motion/11)&65535;
            down=(down+2200-motion/11)&65535;
            int lens=Env(i-1764,1764,6615,peak?27783:25137);
            int draw=Env(i-3528,3528,11025,peak?29106:26460);
            int melody=(Tri(up)*17+Tri(down)*15+(Tri(up*2)+Tri(down*2)))*lens/100;
            // Original fate material in reverse, gently filtered, creates
            // the opposite travel cue beneath the actual early attack.
            int reversed=At(opener,15435-Math.Max(0,i-3528)*3/5);
            air+=(reversed-air)/8;
            int inversion=(air*40+(glass-low)*9)*draw/100;
            int oldWeight=i<2646?100:Math.Max(35,100-(i-2646)/110);
            int result=oldWeight*At(old,i)+melody+inversion;
            const int fade=3528;
            if(i>=n-fade)result=(int)((long)result*(n-1-i)/(fade-1));
            raw[i]=result;max=Math.Max(max,Math.Abs(result));
        }
        if(max==0)return old;
        var pcm=new byte[n*2];const int cap=22937;
        for(int i=0;i<n;i++)
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i*2,2),(short)((long)raw[i]*cap/max));
        return pcm;
    }
}
