namespace BleachRpg.GodotGame.Audio;

// Pure original short spiritual motifs. No sampled music, voices, audio
// generator, or gameplay/audio timer. Prewarm three finite PCM cues.
internal static class InkGuardianVictoryCue
{
    const int Rate=44100,Frames=31752;
    static readonly int[] Quarter=
    [
        0,804,1608,2410,3212,4011,4808,5602,6393,7179,7962,8739,9512,
         10278,11039,11793,12539,13279,14010,14732,15446,16151,16846,17530,18204,18868,
         19519,20159,20787,21403,22005,22594,23170,23731,24279,24811,25329,25832,26319,
         26790,27245,27683,28105,28510,28898,29268,29621,29956,30273,30571,30852,31113,
         31356,31580,31785,31971,32137,32285,32412,32521,32609,32678,32728,32757,32767
    ];
    static int Axis(int i)
    {
        int q=i>>6,k=i&63;
        return q switch{0=>Quarter[k],1=>Quarter[64-k],2=>-Quarter[k],_=>-Quarter[64-k]};
    }
    static int Wave(uint phase)
    {
        int i=(int)(phase>>24),a=Axis(i),b=Axis((i+1)&255);
        return a+(b-a)*(int)((phase>>16)&255)/256;
    }
    static uint Next(ref uint s)
    {
        s^=s<<13;s^=s>>17;s^=s<<5;return s;
    }
    static int At(int ms)=>ms*Rate/1000;
    static void Tone(int[] mix,int begin,int end,int hz,int amplitude,int attack,int power)
    {
        int start=At(begin),length=At(end)-start,rise=At(attack);
        uint phase=0,step=(uint)(((ulong)hz<<32)/Rate);
        for(int k=0;k<length;k++)
        {
            int env=Math.Min(1024,k*1024/rise);
            int remain=(length-1-k)*1024/length;
            for(int p=0;p<power;p++)env=env*remain/1024;
            mix[start+k]+=((Wave(phase)*amplitude/32768)*env/1024);
            phase=unchecked(phase+step);
        }
    }

    internal static byte[] Compose(int realm)
    {
        var mix=new int[Frames];
        void T(int a,int b,int hz,int gain,int rise=8,int decay=2)=>Tone(mix,a,b,hz,gain,rise,decay);
        switch(realm)
        {
            case 0:
                // Tollkeeper: bronze fifths rising to the resolved bell
                // octave, long lower resonance, quiet inharmonic clappers.
                T(0,620,174,9200);T(0,430,417,2800,5,3);T(0,240,741,1200,4,3);
                T(111,655,261,7700);T(111,500,628,2500,6,3);T(111,345,1111,850,4,3);
                T(218,720,349,10300,9,1);T(218,620,838,2000,7,3);T(218,430,1479,700,5,3);
                T(218,720,174,2300,19,2);
                break;
            case 1:
                // Warden Shino: bright seal fragments, three clean rising
                // pitches that settle into a single soft, luminous chord.
                T(0,390,294,7000,15,2);T(0,267,887,1800,7,3);T(0,205,1473,1100,5,3);
                T(85,530,370,8500,16,2);T(85,350,1114,1600,9,3);T(85,260,1853,850,6,3);
                T(174,720,440,9600,18,1);T(174,580,882,2300,14,2);T(174,385,1328,1200,7,3);
                T(228,720,294,4100,42,1);T(228,690,370,2600,35,2);
                break;
            default:
                // Bone Choir: original unvoiced spiritual breath resolving
                // into a wide low fifth and an airy octave, not a vocal
                // sample or the combat Choir Cero ignition.
                T(0,650,165,8400,42,1);T(0,520,331,2200,45,2);
                T(65,690,247,9300,37,1);T(65,620,497,2200,41,2);
                T(155,720,330,9200,42,1);T(155,700,333,1500,51,2);T(155,640,660,1400,35,2);
                T(215,720,165,2800,52,2);
                break;
        }
        uint state=0xAC35A700u+(uint)realm*0x139u;
        int fast=0,slow=0;int breath=realm==2?3200:realm==1?1550:1050;
        for(int i=0;i<Frames;i++)
        {
            int x=(int)(Next(ref state)&65535)-32768;
            fast+=(x-fast)/5;slow+=(fast-slow)/40;
            int rise=Math.Min(1024,i*1024/At(realm==2?55:24));
            int decay=(Frames-1-i)*1024/Frames;
            int env=rise*decay/1024;
            mix[i]+=((fast-slow)*breath/32768)*env/1024;
        }
        int peak=1;foreach(int q in mix)peak=Math.Max(peak,Math.Abs(q));
        var pcm=new byte[Frames*2];
        for(int i=0;i<Frames;i++)
        {
            int q=peak>21948?(int)((long)mix[i]*21948/peak):mix[i];
            short sample=(short)Math.Clamp(q,-21948,21948);
            pcm[i*2]=(byte)sample;pcm[i*2+1]=(byte)(sample>>8);
        }
        return pcm;
    }
}
