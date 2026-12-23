using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

// Original two-world threshold language. No attack, impact, UI reward,
// looping or timing authority. Both PCM resources are scene prewarmed.
internal static class InkRealmGateCue
{
    static readonly int[] SenAirK=[0,2205,13230,26460,39690],SenAirW=[0,100,60,22,0];
    static readonly int[] SenBellK=[0,6615,7938,17640,39690],SenBellW=[0,0,100,55,0];
    static readonly int[] GargAirK=[0,1764,8820,22050,28665,46305],GargAirW=[0,45,100,70,0,0];
    static readonly int[] GargVoidK=[0,4410,13230,17640,33075,46305],GargVoidW=[0,0,85,100,28,0];
    static readonly int[] GargPortalK=[0,12348,14553,30870,46305],GargPortalW=[0,0,100,40,0];
    static int At(byte[] data,int i)=>i>=0&&i<data.Length/2?
        BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(i*2,2)):0;
    static int Pace(byte[] data,int i,int delay,int num,int den)
    {
        int t=i-delay;if(t<0)return 0;
        int index=t*num/den,rem=t*num%den;
        return (At(data,index)*(den-rem)+At(data,index+1)*rem)/den;
    }
    static int Env(int i,int[] knots,int[] weights)
    {
        for(int k=0;k<knots.Length-1;k++)if(i<knots[k+1])
            return weights[k]+(weights[k+1]-weights[k])*(i-knots[k])/(knots[k+1]-knots[k]);
        return weights[^1];
    }
    internal static byte[] Compose(bool garganta,byte[] wood22k,byte[] chime,byte[] portal,byte[] charge,byte[] pull)
    {
        if(wood22k.Length!=17640||chime.Length!=31752||portal.Length!=57330||charge.Length!=64386||pull.Length!=46746)
            return portal;
        int n=garganta?46305:39690,cap=garganta?19660:18022;
        int[] raw=new int[n];int peak=0,lp0=0,lp1=0;
        for(int i=0;i<n;i++)
        {
            int sample;
            if(!garganta)
            {
                // A short real brushing wood rhythm (22.05k interpolated
                // to 44.1k), then pale pressure air and a softened bell.
                int brush=Pace(wood22k,i,0,1,2),air=Pace(portal,i,3087,3,4);
                lp0+=(air-lp0)/5;
                int bell=Pace(chime,i,6615,1,2);lp1+=(bell-lp1)/3;
                int a=Env(i,SenAirK,SenAirW),b=Env(i,SenBellK,SenBellW);
                sample=(85*brush+a*(45*lp0+18*(air-lp0))/100+b*(52*bell+22*lp1)/100)/100;
            }
            else
            {
                // The spiritual tear has no doors: the dark reishi air
                // draws inward, then slower resonance decays on arrival.
                int air=At(charge,28665-i);lp0+=(air-lp0)/9;
                int inward=Pace(pull,i,4410,1,2);lp1+=(inward-lp1)/6;
                int p=Pace(portal,i,12348,2,3);
                int a=Env(i,GargAirK,GargAirW),b=Env(i,GargVoidK,GargVoidW),c=Env(i,GargPortalK,GargPortalW);
                sample=(a*(70*lp0+20*(air-lp0))/100+b*(62*lp1+18*(inward-lp1))/100+c*24*p/100)/100;
            }
            if(i<882)sample=sample*i/882;
            if(i>=n-4410)sample=(int)((long)sample*(n-1-i)/4409);
            raw[i]=sample;peak=Math.Max(peak,Math.Abs(sample));
        }
        if(peak==0)return portal;
        var pcm=new byte[n*2];
        for(int i=0;i<n;i++)BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i*2,2),(short)((long)raw[i]*cap/peak));
        return pcm;
    }
}
