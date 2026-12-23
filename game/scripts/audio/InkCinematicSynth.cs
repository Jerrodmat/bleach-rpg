using System;

namespace BleachRpg.GodotGame.Audio;

/// <summary>
/// Original cinematic foley model, not a recording from any anime.
/// A stable v2 material bed is mixed with independent air pressure,
/// inharmonic struck metal, cloth/crack, sparse debris and timed bloom.
/// All PCM generated offline at 44.1 kHz; no runtime synthesis in a baked build.
/// </summary>
internal static class InkCinematicSynth
{
    const int Rate=InkSoundSynth.SampleRate;
    enum Family { Steel,Wind,Crystal,Pressure,Bone,Water,Heat,Thread,Glass,Digital }
    enum Kind { Slash,Clash,Parry,Impact,Bow,Claw,Fist,ArrowHit,ClawHit,FistHit,
        Shunpo,Reishi,Sonido,Bringer,Dodge,Charge,Beam,Portal,Signature }
    readonly record struct Design(Kind Kind,Family Family,float Start,float Duration,float Ceiling,float Bed,float Strength);
    static Design DesignFor(InkSoundSynth.Voice v,bool peak,bool release,bool finisher,float baseDuration)
    {
        return v switch
        {
            InkSoundSynth.Voice.Slash=>new(Kind.Slash,Family.Steel,.004f,.235f,.70f,.12f,1f),
            InkSoundSynth.Voice.Clash=>new(Kind.Clash,Family.Steel,.002f,.54f,.77f,.10f,1f),
            InkSoundSynth.Voice.Parry=>new(Kind.Parry,Family.Crystal,.002f,.42f,.75f,.11f,1f),
            InkSoundSynth.Voice.Impact=>new(Kind.Impact,Family.Bone,.002f,.215f,.74f,.12f,1f),
            InkSoundSynth.Voice.BasicBow=>new(Kind.Bow,Family.Crystal,.003f,.215f,.66f,0,1),
            InkSoundSynth.Voice.BasicClaw=>new(Kind.Claw,Family.Bone,.003f,.205f,.68f,0,1),
            InkSoundSynth.Voice.BasicFist=>new(Kind.Fist,Family.Wind,.003f,.165f,.61f,0,1),
            InkSoundSynth.Voice.BasicArrowImpact=>new(Kind.ArrowHit,Family.Crystal,.002f,.19f,.67f,0,1),
            InkSoundSynth.Voice.BasicClawImpact=>new(Kind.ClawHit,Family.Bone,.002f,.23f,.72f,0,1),
            InkSoundSynth.Voice.BasicFistImpact=>new(Kind.FistHit,Family.Bone,.002f,.19f,.72f,0,1),
            InkSoundSynth.Voice.FlashStep=>new(Kind.Shunpo,Family.Wind,.001f,.19f,.70f,.06f,1f),
            InkSoundSynth.Voice.StepReishi=>new(Kind.Reishi,Family.Crystal,.002f,.205f,.62f,.12f,1f),
            InkSoundSynth.Voice.StepSonido=>new(Kind.Sonido,Family.Pressure,.001f,.185f,.72f,.09f,1f),
            InkSoundSynth.Voice.StepBringer=>new(Kind.Bringer,Family.Bone,.001f,.164f,.67f,.09f,1f),
            InkSoundSynth.Voice.StepDodge=>new(Kind.Dodge,Family.Wind,.001f,.144f,.53f,.07f,.8f),
            InkSoundSynth.Voice.Charge=>new(Kind.Charge,Family.Pressure,.001f,.73f,.69f,.20f,1f),
            InkSoundSynth.Voice.Beam=>new(Kind.Beam,Family.Pressure,.013f,.82f,.78f,.18f,1f),
            InkSoundSynth.Voice.Release=>new(Kind.Signature,Family.Pressure,.11f,.95f,.77f,.23f,1.1f),
            InkSoundSynth.Voice.Portal=>new(Kind.Portal,Family.Pressure,.045f,.65f,.68f,.19f,1f),
            _=>new(Kind.Signature,VoiceFamily(v),release?(peak?.115f:.095f):
                v==InkSoundSynth.Voice.ArrancarBeam?.034f:
                v==InkSoundSynth.Voice.ArrancarLance?.003f:finisher?.012f:.008f,
                baseDuration,release||finisher?.76f:.69f,.27f,peak?1.13f:1f)
        };
    }

    static Family VoiceFamily(InkSoundSynth.Voice v)=>v switch
    {
        InkSoundSynth.Voice.Getsuga=>Family.Wind,
        InkSoundSynth.Voice.Petals or InkSoundSynth.Voice.Frost or InkSoundSynth.Voice.IceDragon or
        InkSoundSynth.Voice.QuincyArrow or InkSoundSynth.Voice.QuincyChoir or InkSoundSynth.Voice.FullbringShield=>Family.Crystal,
        InkSoundSynth.Voice.Bone or InkSoundSynth.Voice.HollowClaw or InkSoundSynth.Voice.HollowMaw or
        InkSoundSynth.Voice.ArrancarClaw or InkSoundSynth.Voice.ArrancarArmor or InkSoundSynth.Voice.FullbringFist or
        InkSoundSynth.Voice.FullbringBoot=>Family.Bone,
        InkSoundSynth.Voice.Stitch or InkSoundSynth.Voice.FullbringPage or InkSoundSynth.Voice.FullbringWatch=>Family.Thread,
        InkSoundSynth.Voice.Mirror or InkSoundSynth.Voice.FullbringChance=>Family.Glass,
        InkSoundSynth.Voice.Needle or InkSoundSynth.Voice.ArrancarLance or InkSoundSynth.Voice.FullbringSword=>Family.Steel,
        InkSoundSynth.Voice.Flame or InkSoundSynth.Voice.ArrancarDecay=>Family.Heat,
        InkSoundSynth.Voice.ArrancarWater or InkSoundSynth.Voice.HollowAcid=>Family.Water,
        InkSoundSynth.Voice.QuincyBlast or InkSoundSynth.Voice.QuincyGun or InkSoundSynth.Voice.QuincyStorm or
        InkSoundSynth.Voice.FullbringArcade=>Family.Digital,
        _=>Family.Pressure
    };

    struct Foleys
    {
        uint random;
        float sub,low,mid,high,edge,slideLow,slideHigh;
        public float Air,Paper,Crack,Grain,Pressure,Slide;
        internal Foleys(uint seed){this=default;random=seed==0?0xA341316Cu:seed;}
        internal void Tick(float sweep)
        {
            // Xorshift uses explicit uint wrap; no external random state.
            random^=random<<13;random^=random>>17;random^=random<<5;
            float n=(random>>8)*(2f/16777215f)-1;
            sub+=(n-sub)*.019f;low+=(n-low)*.067f;mid+=(n-mid)*.23f;
            high+=(n-high)*.48f;edge+=(n-edge)*.73f;
            Air=(high-low)*1.8f;Paper=(edge-mid)*1.9f;Crack=(edge-high)*2.1f;
            Grain=(mid-sub)*2.15f;Pressure=(low-sub)*3.4f+sub*2.1f;
            // Sliding band-pass for a pressure front rather than a sine chirp.
            slideLow+=(n-slideLow)*(.036f+.18f*sweep);
            slideHigh+=(n-slideHigh)*(.18f+.43f*sweep);
            Slide=(slideHigh-slideLow)*2.1f;
        }
    }
    static float Smooth(float x){x=Math.Clamp(x,0,1);return x*x*(3-2*x);}
    static float Decay(float x)=>MathF.Exp(-Math.Clamp(x,0,80));
    static float Hit(float t,float at,float decay,float rise=1700f)
    {
        float h=t-at;return h<=0?0:Smooth(h*rise)*Decay(h*decay);
    }
    static float Bell(float t,float start,float span)
    {
        float h=(t-start)/span;
        return h<=0||h>=1?0:MathF.Sin(MathF.PI*h);
    }
    // Closed form integrated pitch change (phase continuous), with a fast
    // physical excitation and lower-pressure body. Never evaluates f(t)*t.
    static float Drop(float t,float at,float high,float low,float speed,float decay)
    {
        float h=t-at;if(h<=0)return 0;
        float phase=MathF.Tau*(low*h+(high-low)*(1-Decay(speed*h))/speed);
        return Hit(t,at,decay,800)*MathF.Sin(phase);
    }
    static float Modal(float t,float at,float pitch,float decay,bool crystal=false)
    {
        float h=t-at;if(h<=0)return 0;
        // Nonharmonic impacts with independently damped modes approximate
        // struck blades/splinters instead of the v2 tuned oscillator stack.
        float q=MathF.Tau*pitch*h,gate=Smooth(h*1800);
        if(crystal)return gate*(.31f*MathF.Sin(q*1.0f)*Decay(h*decay*.64f)+
            .23f*MathF.Sin(q*1.81f)*Decay(h*decay*.93f)+
            .16f*MathF.Sin(q*2.37f)*Decay(h*decay*1.8f)+
            .10f*MathF.Sin(q*3.16f)*Decay(h*decay*2.8f));
        return gate*(.32f*MathF.Sin(q)*Decay(h*decay)+
            .26f*MathF.Sin(q*1.49f)*Decay(h*decay*1.4f)+
            .17f*MathF.Sin(q*2.27f)*Decay(h*decay*2.1f)+
            .12f*MathF.Sin(q*3.17f)*Decay(h*decay*3.2f));
    }
    static float Pressure(float t,float at,float weight,Foleys n,float decay=19)
    {
        return weight*(.64f*Drop(t,at,115,43,49,decay)+
            .29f*n.Pressure*Hit(t,at,decay*1.25f)+.30f*n.Grain*Hit(t,at,decay*2.6f));
    }
    static float Strike(float t,float at,Foleys n,float bright=1)
    {
        return bright*(.62f*n.Crack*Hit(t,at,112)+.32f*n.Paper*Hit(t,at+.004f,94)+
            .20f*n.Grain*Hit(t,at+.009f,51));
    }
    static float Debris(float t,float at,Foleys n,float baseHz,bool crystal)
    {
        float sum=0;
        for(int k=0;k<4;k++){
            float launch=at+k*.037f+(k%2)*.006f;
            sum+=(.17f*n.Paper*Hit(t,launch,92)+.29f*Modal(t,launch,baseHz*(1+.17f*k),26,crystal))*
                (1-.16f*k);
        }
        return sum;
    }
    static float Record(Family family,float t,float at)
    {
        float h=t-at;if(h<0)return 0;
        return family switch
        {
            Family.Steel=>.52f*InkFoley.Sample(InkFoley.Stem.Anvil,h,1.18f)+
                .30f*InkFoley.Sample(InkFoley.Stem.MetalSlide,h+.018f,1.34f),
            Family.Wind=>.63f*InkFoley.Sample(InkFoley.Stem.WhooshA,h,1.08f),
            Family.Crystal=>.32f*InkFoley.Sample(InkFoley.Stem.Anvil,h,1.78f)+
                .25f*InkFoley.Sample(InkFoley.Stem.MetalSlide,h,1.45f),
            Family.Bone=>.83f*InkFoley.Sample(InkFoley.Stem.Punch,h,.93f),
            Family.Thread=>.40f*InkFoley.Sample(InkFoley.Stem.MetalSlide,h,1.23f)+
                .28f*InkFoley.Sample(InkFoley.Stem.WhooshB,h,1.38f),
            Family.Glass=>.36f*InkFoley.Sample(InkFoley.Stem.Anvil,h,1.52f),
            Family.Digital=>.31f*InkFoley.Sample(InkFoley.Stem.MetalSlide,h,1.6f),
            Family.Heat or Family.Water=>.34f*InkFoley.Sample(InkFoley.Stem.WhooshA,h,.86f),
            _=>.38f*InkFoley.Sample(InkFoley.Stem.Punch,h,.78f)+
                .35f*InkFoley.Sample(InkFoley.Stem.WhooshB,h,.85f)
        };
    }
    static float Material(float t,float at,Family f,float weight,Foleys n)
    {
        float h=t-at;if(h<=0)return 0;
        return Record(f,t,at)+(f switch
        {
            Family.Steel=>.83f*Strike(t,at,n)+.70f*Modal(t,at,940,19)+.44f*Pressure(t,at,weight,n,27)+
                .22f*n.Slide*Hit(t,at+.021f,32),
            Family.Wind=>n.Slide*.94f*Bell(t,at,.145f)+.61f*Pressure(t,at,weight,n,17)+.54f*Strike(t,at,n),
            Family.Crystal=>.76f*Strike(t,at,n)+.59f*Modal(t,at,1560,14,true)+.52f*Debris(t,at+.021f,n,1810,true)+
                .28f*Pressure(t,at,weight,n,24),
            Family.Bone=>.86f*Pressure(t,at,weight,n,22)+.65f*Strike(t,at,n)+.27f*n.Grain*Hit(t,at+.022f,38)+
                .18f*Modal(t,at+.017f,580,37),
            Family.Heat=>1.03f*n.Slide*Hit(t,at,12,500)+.60f*Pressure(t,at,weight,n,15)+
                .42f*n.Grain*Hit(t,at+.011f,17)+.33f*Strike(t,at,n),
            Family.Water=>.78f*n.Grain*Bell(t,at,.19f)+.52f*Pressure(t,at,weight,n,16)+
                .32f*Drop(t,at+.017f,278,109,13,10)+.47f*n.Slide*Hit(t,at+.022f,15),
            Family.Thread=>.62f*n.Slide*Bell(t,at,.125f)+.61f*Strike(t,at,n)+.42f*Debris(t,at+.015f,n,1130,false)+
                .25f*Pressure(t,at,weight,n,25),
            Family.Glass=>.74f*Modal(t,at,1230,15,true)+.63f*Strike(t,at,n)+.34f*Debris(t,at+.022f,n,1420,true)+
                .31f*Drop(t,at,162,81,18,16),
            Family.Digital=>.78f*Strike(t,at,n)+.39f*Modal(t,at,1960,27,true)+.52f*Pressure(t,at,weight,n,23)+
                .30f*n.Paper*Hit(t,at+.014f,40)*(1+MathF.Sin(MathF.Tau*53*h))*.5f,
            _=>.96f*Pressure(t,at,weight,n,12)+.57f*n.Slide*Hit(t,at,13,420)+.55f*Strike(t,at,n)+
                .29f*Drop(t,at,174,64,21,10)
        });
    }

    static float Shape(Design d,InkSoundSynth.Voice voice,float t,float x,bool peak,bool release,bool finisher,int band,Foleys n)
    {
        float a=d.Start,weight=d.Strength*(finisher?1.13f:1f);
        switch(d.Kind)
        {
            case Kind.Slash:
                // Unpitched air leading a sharp edge scrape. The blade has
                // no fake hit sound until the real Contact dispatch occurs.
                return 1.05f*InkFoley.Sample(InkFoley.Stem.BladeSwish,t,1.02f)+
                    .45f*InkFoley.Sample(InkFoley.Stem.WhooshA,t,1.16f)+n.Slide*Bell(t,0,.137f)*.56f+
                    .16f*Modal(t,.055f,1120,43)+.16f*InkFoley.Sample(InkFoley.Stem.MetalSlide,t+.016f,1.45f);
            case Kind.Clash:
                return 1.16f*InkFoley.Sample(InkFoley.Stem.Anvil,t,.98f)+.33f*InkFoley.Sample(InkFoley.Stem.MetalSlide,t+.014f,1.11f)+
                    .63f*Strike(t,a,n)+.62f*Modal(t,a,914,10)+.72f*Pressure(t,a,1,n,36)+
                    .24f*Strike(t,.044f,n)+.28f*n.Slide*Hit(t,.012f,31);
            case Kind.Parry:
                return .83f*InkFoley.Sample(InkFoley.Stem.Anvil,t,1.77f)+.56f*Strike(t,a,n)+.87f*Modal(t,a,1790,13,true)+.53f*Pressure(t,a,.65f,n,34)+
                    .34f*Modal(t,.068f,2410,19,true);
            case Kind.Impact:
                return 1.05f*InkFoley.Sample(InkFoley.Stem.Punch,t,1.02f)+1.05f*Pressure(t,a,1,n,25)+.57f*Strike(t,a,n)+.21f*n.Grain*Hit(t,.018f,52);
            case Kind.Bow:
                return .57f*InkFoley.Sample(InkFoley.Stem.WhooshB,t,1.64f)+.48f*n.Slide*Bell(t,.002f,.106f)+.67f*Strike(t,.015f,n)+
                    .38f*Modal(t,.018f,1480,37,true)+.29f*Drop(t,.014f,294,132,55,38);
            case Kind.Claw:
                return .93f*InkFoley.Sample(InkFoley.Stem.WhooshA,t,1.16f)+.53f*n.Air*Bell(t,.004f,.121f)+.41f*n.Grain*Bell(t,.022f,.102f)+
                    .35f*n.Paper*(Hit(t,.036f,82)+.7f*Hit(t,.059f,71));
            case Kind.Fist:
                return .68f*InkFoley.Sample(InkFoley.Stem.WhooshB,t,1.50f)+.50f*n.Slide*Bell(t,.001f,.10f)+.35f*n.Grain*Bell(t,.012f,.062f);
            case Kind.ArrowHit:
                return .45f*InkFoley.Sample(InkFoley.Stem.Anvil,t,2.1f)+.53f*InkFoley.Sample(InkFoley.Stem.Punch,t,1.28f)+.72f*Strike(t,a,n)+.72f*Modal(t,a,1770,26,true)+.43f*Pressure(t,a,.65f,n,32);
            case Kind.ClawHit:
                return .81f*InkFoley.Sample(InkFoley.Stem.Punch,t,.91f)+.29f*InkFoley.Sample(InkFoley.Stem.MetalSlide,t,1.5f)+.89f*Pressure(t,a,1,n,24)+.52f*Strike(t,a,n)+
                    .49f*n.Grain*(Hit(t,.022f,59)+.56f*Hit(t,.046f,43));
            case Kind.FistHit:
                return 1.21f*InkFoley.Sample(InkFoley.Stem.Punch,t,.88f)+1.05f*Pressure(t,a,1,n,25)+.35f*Strike(t,a,n)+.26f*n.Grain*Hit(t,.012f,45);
            case Kind.Shunpo:
                return 1.11f*InkFoley.Sample(InkFoley.Stem.WhooshB,t,1.58f)+.74f*n.Slide*Bell(t,0,.097f)+.44f*n.Air*Hit(t,.012f,37)+
                    .45f*Pressure(t,.012f,.85f,n,38)+.22f*n.Paper*Hit(t,.025f,78);
            case Kind.Reishi:
                return .42f*InkFoley.Sample(InkFoley.Stem.WhooshA,t,1.45f)+.41f*n.Slide*Bell(t,0,.123f)+.57f*Modal(t,.006f,1630,20,true)+
                    .74f*Debris(t,.048f,n,2050,true)+.23f*n.Paper*Bell(t,.052f,.122f);
            case Kind.Sonido:
                // Hollow vacuum pulse: compressed fundamental + coarse air,
                // not the thinner Shunpo hiss or a digital teleport beep.
                return .53f*InkFoley.Sample(InkFoley.Stem.WhooshA,t,.92f)+.48f*InkFoley.Sample(InkFoley.Stem.Punch,t,.79f)+
                    .98f*Pressure(t,.009f,1.2f,n,28)+.58f*n.Grain*Hit(t,.009f,23)+
                    .42f*n.Slide*Bell(t,0,.098f)+.37f*Drop(t,.003f,97,35,34,27);
            case Kind.Bringer:
                return .91f*InkFoley.Sample(InkFoley.Stem.Punch,t,1.21f)+1.02f*Pressure(t,.003f,1,n,37)+.49f*Strike(t,.003f,n)+
                    .30f*n.Slide*Bell(t,.019f,.087f)+.28f*Pressure(t,.024f,.55f,n,40);
            case Kind.Dodge:
                return .63f*InkFoley.Sample(InkFoley.Stem.WhooshA,t,1.42f)+.49f*n.Slide*Bell(t,0,.114f)+.23f*n.Grain*Bell(t,.009f,.066f);
            case Kind.Charge:
                float rise=Smooth(x);
                return rise*(.60f*n.Slide*(.75f+.25f*MathF.Sin(MathF.Tau*13*t))+
                    .34f*Drop(t,0,37,91,3,.4f)+.37f*n.Pressure)+
                    .29f*n.Paper*Bell(t,.24f,.42f);
            case Kind.Beam:
                return 1.19f*Pressure(t,a,1,n,10)+.88f*n.Slide*Hit(t,a,8,320)+
                    .65f*Strike(t,a,n)+.24f*n.Grain*Hit(t,a+.033f,10);
            case Kind.Portal:
                return .86f*n.Slide*Bell(t,0,.17f)+.92f*Pressure(t,a,1,n,9)+
                    .36f*n.Grain*Hit(t,a+.013f,12)+.20f*Modal(t,a,540,12);
            default:
                break;
        }
        bool transformation=release||voice==InkSoundSynth.Voice.Release;
        // The actual projection starts only at the cast's intended contact
        // accent. Lanza is a short early hit; Cero Oscuras deliberately roars
        // after its .034s pressure onset. Neither is just another pitched chime.
        if(voice==InkSoundSynth.Voice.ArrancarLance&&!transformation)
            return .73f*InkFoley.Sample(InkFoley.Stem.Punch,t,1.37f)*Hit(t,0,33)+
                .25f*InkFoley.Sample(InkFoley.Stem.Anvil,t,1.7f)*Hit(t,0,65)+
                .96f*Strike(t,.003f,n)+1.06f*Pressure(t,.003f,weight,n,55)+
                .67f*Modal(t,.005f,1370,39)+.35f*n.Slide*Hit(t,.009f,70);
        if(voice==InkSoundSynth.Voice.ArrancarBeam&&!transformation)
            return 1.10f*Pressure(t,a,weight,n,9)+.92f*n.Slide*Hit(t,a,7,350)+
                .38f*Strike(t,a,n)+.22f*n.Grain*Hit(t,a+.047f,10);
        float core=Material(t,a,d.Family,weight*(1+.06f*band),n);
        if(transformation)
        {
            // Three readable beats: inward breath, body surge at ~.1 s,
            // distinctive pressure/metal/reishi unfold ~.30s, then bounded
            // falling tail. These match the current .13/.32/.87 art phases.
            float pre=n.Slide*Bell(t,0,a)*.54f+
                .24f*n.Pressure*Bell(t,0,a);
            float burst=.93f*core+.38f*Pressure(t,a,weight,n,13);
            float unfoldAt=peak?.30f:.27f;
            float unfold=Material(t,unfoldAt,d.Family,.63f*weight,n)*.57f+
                .25f*n.Slide*Bell(t,unfoldAt,.20f);
            if(d.Family is Family.Crystal or Family.Glass)
                unfold+=.27f*Debris(t,unfoldAt+.014f,n,1720,true);
            if(d.Family is Family.Pressure or Family.Bone)
                unfold+=.31f*Drop(t,unfoldAt,79,37,21,11);
            return pre+burst+unfold;
        }
        if(finisher)
            core+=.27f*Pressure(t,a+.016f,weight,n,23)+.20f*Strike(t,a+.020f,n);
        return core+.35f*n.Slide*Bell(t,0,.085f);
    }

    internal static InkSoundSynth.Clip Render(InkSoundSynth.Voice voice,bool peak=false,bool release=false,bool finisher=false,int hollowBand=0)
    {
        bool authoredBasic=InkSoundSynth.IsCinematicBasic(voice);
        // Keep the world/UI chime exactly as-is; transport/combat sounds
        // receive the newly authored physical layers.
        if(voice==InkSoundSynth.Voice.Chime)return InkSoundSynth.Render(voice);
        var foundation=authoredBasic?default:InkSoundSynth.Render(voice,peak,release,finisher,hollowBand);
        var d=DesignFor(voice,peak,release,finisher,foundation.Duration);
        int count=Math.Max(1,(int)MathF.Round(Rate*d.Duration));
        var samples=new float[count];
        var noise=new Foleys(unchecked(0x9E3779B9u+(uint)voice*7919u+
            (peak?37u:0)+(release?53u:0)+(finisher?71u:0)+(uint)(hollowBand*1297)));
        float max=0,filter=0,prevIn=0,dc=0;
        for(int i=0;i<count;i++)
        {
            float t=i/(float)Rate,x=t/d.Duration;
            noise.Tick(Smooth(t/.055f)*(1-Smooth((t-.055f)/.13f)));
            float v=Shape(d,voice,t,x,peak,release,finisher,hollowBand,noise);
            if(foundation.Pcm!=null&&i*2+1<foundation.Pcm.Length)
            {
                float bed=(short)(foundation.Pcm[i*2]|foundation.Pcm[i*2+1]<<8)/32768f;
                // Suppress v2's bright tone further for ordinary steel/steps.
                // Retain its low-level material identity for the named school.
                v+=bed*d.Bed;
            }
            // Remove DC, smooth the design's highest noise band without
            // flattening transient landmarks, and use bounded saturation.
            dc=.995f*dc+v-prevIn;prevIn=v;
            filter+=(dc-filter)*.74f;
            float raw=(.36f*dc+.64f*filter)*Smooth(t*1000f)*Smooth((d.Duration-t)*65f);
            float shaped=raw/(1+.28f*MathF.Abs(raw));
            samples[i]=shaped;max=MathF.Max(max,MathF.Abs(shaped));
        }
        float gain=max>.00001f?MathF.Min(d.Ceiling/max,5f):1;
        var pcm=new byte[count*2];
        double sum=0;float measured=0,previous=0;
        for(int i=0;i<count;i++)
        {
            float target=samples[i]*gain,delta=target-previous;
            // Same conservative .66 full-scale slew ceiling as the reviewed
            // v2 bank. This is NOT a threshold relaxation.
            float m=MathF.Abs(delta);
            if(m>.50f)delta=MathF.Sign(delta)*(.50f+.16f*(1-Decay((m-.50f)/.16f)));
            float sample=previous+delta;
            if(i==0||i==count-1)sample=0;
            short q=(short)Math.Clamp((int)MathF.Round(sample*32767),-32767,32767);
            pcm[i*2]=(byte)(q&255);pcm[i*2+1]=(byte)((q>>8)&255);
            previous=q/32767f;
            float f=q/32768f;sum+=f*f;measured=MathF.Max(measured,MathF.Abs(f));
        }
        return new(pcm,measured,MathF.Sqrt((float)(sum/count)),count/(float)Rate);
    }
}
