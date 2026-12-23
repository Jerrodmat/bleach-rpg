using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

// Original Kyoka reveal. The physical sound belongs to the illustrated
// false reflection, not a literal sword break or damage/projectile. A
// single scene-prewarmed resource retains the previous .78s activation.
internal static class InkKyokaRevealCue
{
    const int Count=34398,FadeStart=30870,PeakCap=22937;
    static readonly int[] Knots=[0,7497,12348,23373,33516,Count];
    static readonly int[] Weights=[64,64,75,50,20,0];

    static int At(byte[] data,int i)=>i>=0&&i<data.Length/2?
        BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(i*2,2)):0;

    static int Pace(byte[] data,int i,int start,int num,int den)
    {
        int t=i-start;if(t<0)return 0;
        int index=t*num/den,rem=t*num%den;
        return (At(data,index)*(den-rem)+At(data,index+1)*rem)/den;
    }

    internal static byte[] Compose(byte[] mirror,byte[] crack,byte[] scatter,byte[] late)
    {
        if(mirror.Length!=Count*2||crack.Length!=13848||scatter.Length!=17640||late.Length!=7496)
            return mirror;
        var raw=new int[Count];int knot=0,peak=0;
        for(int i=0;i<Count;i++)
        {
            if(i>=Knots[knot+1])knot++;
            int w=Weights[knot]+(Weights[knot+1]-Weights[knot])*
                (i-Knots[knot])/(Knots[knot+1]-Knots[knot]);
            // Quiet original pressure draw, then the first visible reflection
            // (.17s). Distinct later physical cuts support shattering
            // dispersion, never a second impact or real weapon break.
            int sample=(w*At(mirror,i)+78*Pace(crack,i,7497,1,1)+
                68*Pace(scatter,i,12789,43,50)+40*Pace(late,i,21609,3,4))/100;
            if(i>=FadeStart)sample=(int)((long)sample*(Count-1-i)/(Count-1-FadeStart));
            raw[i]=sample;peak=Math.Max(peak,Math.Abs(sample));
        }
        if(peak==0)return mirror;
        var result=new byte[Count*2];
        for(int i=0;i<Count;i++)
        {
            int s=peak>PeakCap?(int)((long)raw[i]*PeakCap/peak):raw[i];
            BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(i*2,2),(short)s);
        }
        return result;
    }
}
