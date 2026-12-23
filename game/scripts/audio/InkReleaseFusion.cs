using System;
using System.Buffers.Binary;

namespace BleachRpg.GodotGame.Audio;

/// <summary>Deterministic, scene-prewarmed original voicing for two solo
/// Night Arc stages, royal Quincy peak and Gran Rey Cero. Source PCM is pinned V3 material,
/// never a recording of the anime. All arithmetic is exact signed integer
/// PCM; no resynthesis, extra hit-time voice, new bank or audio timing clock.</summary>
internal static class InkReleaseFusion
{
    internal static byte[] Compose(byte[] wind,byte[] pressure,bool reforged)
    {
        // Demi: a predominantly inward Hollow-pressure collapse with a
        // familiar Getsuga air edge. Reforged: the wind leads the returning
        // pressure by 20ms, a less bass-heavy but still combined blade cue.
        return Mix(wind,pressure,reforged?76:48,reforged?50:90,reforged?882:0);
    }

    // Game-original royal Quincy peak: a magnetic Fate pressure front
    // precedes the widening reishi chord by 50ms. Not a canon Vollstandig.
    internal static byte[] ComposeRoyal(byte[] fate,byte[] choir)=>Mix(fate,choir,75,70,2205);

    // A real peak Cero contact starts the deep pressure and expanding beam
    // together, not another audible pre-charge after confirmed discharge.
    internal static byte[] ComposeGranRey(byte[] beam,byte[] pressure)=>Mix(beam,pressure,70,66,0);

    // One confirmed crimson shield contact, not a second cast or a second
    // physical impact. A low body transient under an immediate bright pane
    // fracture, with a short staggered crystalline resonance. Pinned V3,
    // integer PCM, prewarm once; no anime recording or additional asset.
    internal static byte[] ComposeBenihimeWard(byte[] impact,byte[] stitch,byte[] shield)
    {
        if(impact.Length<4 || stitch.Length<4 || shield.Length<4 ||
            (impact.Length&1)!=0 || (stitch.Length&1)!=0 || (shield.Length&1)!=0)return impact;
        const int n=13230,fade=3528,delay=441,targetPeak=20971; // .30s, 80ms, 10ms, .64FS
        var raw=new int[n];int peak=0;
        int At(byte[] data,int i)=>i>=0 && i<data.Length/2?
            BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(i*2,2)):0;
        for(int i=0;i<n;i++)
        {
            int sample=65*At(impact,i)+45*At(stitch,i)+85*At(shield,i-delay);
            if(i>=n-fade)sample=(int)((long)sample*(n-1-i)/(fade-1));
            raw[i]=sample;peak=Math.Max(peak,Math.Abs(sample));
        }
        if(peak==0)return impact;
        var result=new byte[2*n];
        for(int i=0;i<n;i++)
            BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(i*2,2),(short)((long)raw[i]*targetPeak/peak));
        return result;
    }

    // True Sōō finale: keep the actual immediate Bone contact. The same
    // single sound has a restrained pressure closure as its authored jaws
    // converge (~.20-.266s), then a muted heated tail. No new hit event,
    // delayed sound dispatch, gameplay clock, or external recording.
    internal static byte[] ComposeSooFinale(byte[] bone,byte[] impact,byte[] heat)
    {
        if(bone.Length<4 || impact.Length<4 || heat.Length<4 ||
            (bone.Length&1)!=0 || (impact.Length&1)!=0 || (heat.Length&1)!=0)return bone;
        const int n=27342,fade=3528,closure=8820,heatStart=9702,targetPeak=22937;
        var raw=new int[n];int peak=0,low=0;
        int At(byte[] data,int i)=>i>=0 && i<data.Length/2?
            BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(i*2,2)):0;
        for(int i=0;i<n;i++)
        {
            low+=(At(heat,i-heatStart)-low)/4; // fixed integer lowpass
            int sample=100*At(bone,i)+80*At(impact,i-closure)+35*low;
            if(i>=n-fade)sample=(int)((long)sample*(n-1-i)/(fade-1));
            raw[i]=sample;peak=Math.Max(peak,Math.Abs(sample));
        }
        if(peak==0)return bone;
        var result=new byte[2*n];
        for(int i=0;i<n;i++)
            BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(i*2,2),(short)((long)raw[i]*targetPeak/peak));
        return result;
    }

    // Zanka no Tachi: the great flame draws inward to the charred edge.
    // A brief reversed dry ember, delayed muted pressure and quiet ash.
    // Same .81s as old peak release, one already-authorized protected cue;
    // never an attack, global ambience duck or continuous pressure loop.
    internal static byte[] ComposeZankaActivation(byte[] flame,byte[] pressure)
    {
        if(flame.Length<4 || pressure.Length<4 || (flame.Length&1)!=0 ||
            (pressure.Length&1)!=0)return flame;
        int n=flame.Length/2;
        if(n<=8379+4410)return flame;
        const int drawWindow=8379,drawIn=1102,drawOut=882,pressureDelay=2646,
            ashStart=8379,ashIn=441,fade=4410,targetPeak=22937;
        int At(byte[] data,int i)=>i>=0 && i<data.Length/2?
            BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(i*2,2)):0;
        var raw=new int[n];int peak=0,low1=0,low2=0,ashLow=0;
        for(int i=0;i<n;i++)
        {
            low1+=(At(pressure,i-pressureDelay)-low1)/4;
            low2+=(low1-low2)/4;
            int draw=i<drawWindow?At(flame,drawWindow-1-i):0;
            if(i<drawIn)draw=(int)((long)draw*i/drawIn);
            if(i>=drawWindow-drawOut&&i<drawWindow)
                draw=(int)((long)draw*(drawWindow-1-i)/(drawOut-1));
            int air=At(flame,i-ashStart);ashLow+=(air-ashLow)/4;
            int ash=air-ashLow;
            if(i<ashStart+ashIn)ash=(int)((long)ash*Math.Max(i-ashStart,0)/ashIn);
            if(i>=ashStart)ash=(int)((long)ash*(n-1-i)/(n-1-ashStart));
            int sample=55*draw+100*low2+20*ash;
            if(i>=n-fade)sample=(int)((long)sample*(n-1-i)/(fade-1));
            raw[i]=sample;peak=Math.Max(peak,Math.Abs(sample));
        }
        if(peak==0)return flame;
        var result=new byte[2*n];
        for(int i=0;i<n;i++)
            BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(i*2,2),(short)((long)raw[i]*targetPeak/peak));
        return result;
    }

    // Kageyoshi is a torrent of blades, not a single chime. The existing
    // Petals front remains at cast; four soft, differently paced air/steel
    // textures continue through visible cloud travel and subdivision.
    // This is ONE pre-rendered cue, never four hits or branch-specific audio.
    internal static byte[] ComposeOrchidTorrent(byte[] petals,byte[] swish)
    {
        if(petals.Length<4 || swish.Length<4 || (petals.Length&1)!=0 ||
            (swish.Length&1)!=0)return petals;
        int n=petals.Length/2;const int fade=3528,targetPeak=20971;
        if(n<=fade)return petals;
        int At(byte[] data,int i)=>i>=0 && i<data.Length/2?
            BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(i*2,2)):0;
        int[] delay=[0,3969,8379,12348],weight=[35,35,42,32];
        int[] numerator=[6,5,7,4],denominator=[5,4,6,3];
        var raw=new int[n];int peak=0;
        for(int i=0;i<n;i++)
        {
            int sample=100*At(petals,i);
            for(int layer=0;layer<delay.Length;layer++)
            {
                int t=i-delay[layer];if(t<0)continue;
                int den=denominator[layer],at=t*numerator[layer]/den,rem=t*numerator[layer]%den;
                int foley=(At(swish,at)*(den-rem)+At(swish,at+1)*rem)/den;
                sample+=weight[layer]*foley;
            }
            if(i>=n-fade)sample=(int)((long)sample*(n-1-i)/(fade-1));
            raw[i]=sample;peak=Math.Max(peak,Math.Abs(sample));
        }
        if(peak==0)return petals;
        var result=new byte[2*n];
        for(int i=0;i<n;i++)
            BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(i*2,2),(short)((long)raw[i]*targetPeak/peak));
        return result;
    }

    // Confirmed one-use Complete Daiguren frozen hold. Original ice-dragon
    // onset, actual brittle ice foley at .03s and cold tail, all in one
    // prewarmed sound, never additional hits or a thaw-time sound.
    internal static byte[] ComposeRimeHold(byte[] ice,byte[] crack,byte[] frost)
    {
        if(ice.Length<4 || crack.Length<4 || frost.Length<4 ||
            (ice.Length&1)!=0 || (crack.Length&1)!=0 || (frost.Length&1)!=0)return ice;
        int n=ice.Length/2;const int fade=3528,targetPeak=22937;
        if(n<=fade)return ice;
        int At(byte[] data,int i)=>i>=0 && i<data.Length/2?
            BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(i*2,2)):0;
        var raw=new int[n];int peak=0;
        for(int i=0;i<n;i++)
        {
            int gain=100-Math.Min(40,Math.Max(0,i-1764)*40/6174);
            int tailAt=i-4410,tail=0;
            if(tailAt>=0)
            {
                int at=tailAt*3/5,rem=tailAt*3%5;
                tail=(At(frost,at)*(5-rem)+At(frost,at+1)*rem)/5;
            }
            int q=gain*At(ice,i)+80*At(crack,i-1323)+65*tail;
            if(i>=n-fade)q=(int)((long)q*(n-1-i)/(fade-1));
            raw[i]=q;peak=Math.Max(peak,Math.Abs(q));
        }
        if(peak==0)return ice;
        var result=new byte[2*n];
        for(int i=0;i<n;i++)
            BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(i*2,2),(short)((long)raw[i]*targetPeak/peak));
        return result;
    }

    static byte[] Mix(byte[] wind,byte[] pressure,int wg,int pg,int delay)
    {
        if(wind.Length<4 || pressure.Length<2 || (wind.Length&1)!=0 || (pressure.Length&1)!=0)
            return wind;
        int n=wind.Length/2,pn=pressure.Length/2;
        int fade=Math.Min(n,3528); // Quiet 80ms final taper, never a cut tail.
        var raw=new int[n];
        int windPeak=0,mixedPeak=0;
        for(int i=0;i<n;i++)
        {
            int w=BinaryPrimitives.ReadInt16LittleEndian(wind.AsSpan(i*2,2));
            int at=i-delay;
            int p=at>=0 && at<pn?BinaryPrimitives.ReadInt16LittleEndian(pressure.AsSpan(at*2,2)):0;
            int sample=w*wg+p*pg;
            if(i>=n-fade)sample=(int)((long)sample*(n-1-i)/(fade-1));
            raw[i]=sample;
            windPeak=Math.Max(windPeak,Math.Abs(w));
            mixedPeak=Math.Max(mixedPeak,Math.Abs(sample));
        }
        if(windPeak==0||mixedPeak==0)return wind;
        var result=new byte[wind.Length];
        for(int i=0;i<n;i++)
        {
            // Cap at the corresponding original Shikai/Bankai peak; match
            // its length and gain, not a second louder playback layer.
            short q=(short)((long)raw[i]*windPeak/mixedPeak);
            BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(i*2,2),q);
        }
        return result;
    }
}
