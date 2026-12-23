using System;

namespace BleachRpg.GodotGame.Audio;

/// <summary>
/// Deterministic, original game-audio synthesis. No sampled show audio or external
/// codecs. A voice owns its material, attack, body, pressure and tail instead of
/// re-pitching one generic sine. PCM is generated before gameplay.
/// </summary>
internal static class InkSoundSynth
{
    internal const int SampleRate=44100;
    internal enum Voice
    {
        Slash,Clash,Parry,FlashStep,Charge,Beam,Release,Chime,Impact,Portal,
        Getsuga,Petals,Frost,Bone,Stitch,Mirror,Needle,Flame,IceDragon,
        HollowClaw,HollowMaw,HollowVoid,HollowAcid,HollowPull,
        ArrancarClaw,ArrancarWater,ArrancarBeam,ArrancarLance,ArrancarDecay,ArrancarSonic,ArrancarArmor,
        QuincyArrow,QuincyFate,QuincyBlast,QuincyGun,QuincyStorm,QuincyChoir,
        FullbringFist,FullbringShield,FullbringSword,FullbringPage,FullbringBoot,FullbringArcade,FullbringWatch,FullbringChance,
        StepReishi,StepSonido,StepBringer,StepDodge,
        BasicBow,BasicClaw,BasicFist,BasicArrowImpact,BasicClawImpact,BasicFistImpact
    }
    // Appended movement-only voices must not change existing bank key/seed indices.
    internal static bool IsStepVariant(Voice voice)=>voice is Voice.StepReishi or Voice.StepSonido or Voice.StepBringer or Voice.StepDodge;
    internal static bool IsCinematicBasic(Voice v)=>v is Voice.BasicBow or Voice.BasicClaw or Voice.BasicFist or
        Voice.BasicArrowImpact or Voice.BasicClawImpact or Voice.BasicFistImpact;
    enum Texture { Wind,Steel,Clear,Gravel,Thread,Glass,Heat,Frost,Void,Water,Electric,Reverse,Digital }
    readonly record struct Recipe(float Duration,float Windup,float BodyHz,float EdgeHz,float Air,float Metal,float Body,float Snap,float Decay,float Tremolo,Texture Material,float Ceiling=.70f);
    internal readonly record struct Clip(byte[] Pcm,float Peak,float Rms,float Duration);
    static Recipe R(float duration,float windup,float bodyHz,float edgeHz,float air,float metal,float body,float snap,float decay,float pulse,Texture texture,float ceiling=.70f)
        =>new(duration,windup,bodyHz,edgeHz,air,metal,body,snap,decay,pulse,texture,ceiling);

    static Recipe Base(Voice voice)=>voice switch
    {
        Voice.Slash=>R(.205f,.018f,123,1830,.54f,.19f,.19f,.37f,17,0,Texture.Wind,.67f),
        Voice.Clash=>R(.49f,.001f,112,2190,.14f,.58f,.32f,.67f,13,0,Texture.Steel,.78f),
        Voice.Parry=>R(.39f,.001f,115,2920,.08f,.63f,.23f,.55f,14,0,Texture.Clear,.77f),
        Voice.FlashStep=>R(.19f,.007f,105,2700,.56f,.19f,.33f,.29f,26,0,Texture.Wind,.69f),
        Voice.Charge=>R(.73f,.03f,91,610,.20f,.40f,.32f,.14f,6,16,Texture.Void,.66f),
        Voice.Beam=>R(.82f,.014f,49,440,.67f,.31f,.60f,.44f,7,21,Texture.Void,.78f),
        Voice.Release=>R(.95f,.12f,51,610,.48f,.38f,.63f,.39f,7,11,Texture.Void,.76f),
        Voice.Chime=>R(.36f,.003f,175,1080,.05f,.68f,.12f,.12f,17,0,Texture.Clear,.59f),
        Voice.Impact=>R(.185f,.002f,69,970,.19f,.06f,.70f,.55f,24,0,Texture.Gravel,.73f),
        Voice.Portal=>R(.65f,.065f,64,970,.38f,.35f,.40f,.28f,8,15,Texture.Reverse,.69f),
        Voice.Getsuga=>R(.53f,.015f,81,1720,.53f,.30f,.45f,.42f,11,0,Texture.Wind,.76f),
        Voice.Petals=>R(.55f,.019f,136,2410,.37f,.53f,.11f,.22f,11,37,Texture.Clear,.62f),
        Voice.Frost=>R(.52f,.024f,146,3020,.17f,.47f,.13f,.17f,10,13,Texture.Frost,.58f),
        Voice.Bone=>R(.51f,.013f,94,1160,.31f,.18f,.48f,.42f,13,22,Texture.Gravel,.70f),
        Voice.Stitch=>R(.48f,.012f,124,1540,.26f,.46f,.28f,.32f,14,31,Texture.Thread,.68f),
        Voice.Mirror=>R(.53f,.055f,134,1920,.14f,.60f,.19f,.20f,11,9,Texture.Reverse,.62f),
        Voice.Needle=>R(.30f,.004f,109,3030,.36f,.24f,.24f,.52f,27,0,Texture.Steel,.72f),
        Voice.Flame=>R(.64f,.018f,61,720,.75f,.11f,.49f,.35f,8,17,Texture.Heat,.76f),
        Voice.IceDragon=>R(.68f,.03f,86,1870,.43f,.39f,.40f,.44f,10,11,Texture.Frost,.74f),
        Voice.HollowClaw=>R(.38f,.009f,81,920,.53f,.12f,.49f,.45f,15,11,Texture.Gravel,.73f),
        Voice.HollowMaw=>R(.63f,.028f,55,460,.55f,.19f,.63f,.36f,9,18,Texture.Gravel,.75f),
        Voice.HollowVoid=>R(.63f,.048f,57,680,.39f,.25f,.59f,.31f,8,16,Texture.Void,.74f),
        Voice.HollowAcid=>R(.46f,.021f,92,1000,.42f,.20f,.36f,.31f,13,23,Texture.Water,.68f),
        Voice.HollowPull=>R(.53f,.04f,72,890,.27f,.32f,.47f,.30f,11,14,Texture.Reverse,.70f),
        Voice.ArrancarClaw=>R(.44f,.010f,79,1560,.49f,.21f,.42f,.49f,15,23,Texture.Gravel,.74f),
        Voice.ArrancarWater=>R(.66f,.025f,74,1260,.55f,.23f,.46f,.35f,9,11,Texture.Water,.72f),
        Voice.ArrancarBeam=>R(.79f,.030f,47,560,.57f,.31f,.62f,.35f,7,21,Texture.Void,.77f),
        Voice.ArrancarLance=>R(.50f,.009f,71,2050,.32f,.34f,.51f,.48f,14,0,Texture.Steel,.74f),
        Voice.ArrancarDecay=>R(.69f,.045f,57,450,.48f,.10f,.52f,.23f,8,7,Texture.Heat,.69f),
        Voice.ArrancarSonic=>R(.59f,.02f,67,1160,.30f,.30f,.50f,.38f,9,24,Texture.Void,.73f),
        Voice.ArrancarArmor=>R(.51f,.010f,67,1150,.22f,.22f,.65f,.48f,12,8,Texture.Gravel,.76f),
        Voice.QuincyArrow=>R(.34f,.006f,117,2970,.31f,.49f,.22f,.49f,22,0,Texture.Electric,.71f),
        Voice.QuincyFate=>R(.66f,.042f,56,1310,.18f,.55f,.51f,.31f,9,7,Texture.Reverse,.71f),
        Voice.QuincyBlast=>R(.50f,.007f,69,1650,.38f,.23f,.56f,.61f,15,0,Texture.Electric,.75f),
        Voice.QuincyGun=>R(.36f,.004f,87,2410,.28f,.25f,.50f,.57f,23,0,Texture.Electric,.74f),
        Voice.QuincyStorm=>R(.56f,.015f,77,1960,.42f,.43f,.37f,.44f,12,29,Texture.Electric,.72f),
        Voice.QuincyChoir=>R(.64f,.038f,111,1790,.15f,.60f,.36f,.23f,8,9,Texture.Clear,.68f),
        Voice.FullbringFist=>R(.32f,.006f,63,1080,.27f,.12f,.70f,.56f,19,0,Texture.Gravel,.74f),
        Voice.FullbringShield=>R(.56f,.023f,121,1830,.17f,.58f,.22f,.28f,11,11,Texture.Clear,.64f),
        Voice.FullbringSword=>R(.42f,.012f,97,1830,.39f,.31f,.43f,.47f,16,0,Texture.Steel,.71f),
        Voice.FullbringPage=>R(.46f,.026f,129,1570,.34f,.43f,.21f,.27f,14,14,Texture.Reverse,.64f),
        Voice.FullbringBoot=>R(.30f,.006f,95,1420,.45f,.17f,.51f,.51f,23,14,Texture.Wind,.70f),
        Voice.FullbringArcade=>R(.40f,.006f,102,1810,.12f,.42f,.31f,.29f,16,32,Texture.Digital,.66f),
        Voice.FullbringWatch=>R(.45f,.018f,115,2070,.13f,.38f,.29f,.34f,13,19,Texture.Thread,.61f),
        Voice.FullbringChance=>R(.40f,.011f,139,1850,.16f,.52f,.25f,.37f,14,16,Texture.Glass,.64f),
        // Original, short, deliberately unbanked movement cues: crystal glide,
        // pressure displacement, material kick and ordinary fabric/air.
        Voice.StepReishi=>R(.205f,.005f,156,2200,.24f,.57f,.13f,.21f,13,34,Texture.Clear,.60f),
        Voice.StepSonido=>R(.185f,.012f,58,840,.40f,.23f,.58f,.50f,21,0,Texture.Void,.70f),
        Voice.StepBringer=>R(.164f,.006f,92,1230,.31f,.24f,.55f,.57f,24,17,Texture.Gravel,.66f),
        Voice.StepDodge=>R(.144f,.002f,110,870,.48f,.04f,.24f,.24f,23,0,Texture.Wind,.55f),
        _=>R(.38f,.01f,91,1200,.31f,.27f,.41f,.31f,14,0,Texture.Wind)
    };

    internal static Voice ForSchool(string name)=>name switch
    {
        "Night Arc"=>Voice.Getsuga, "Orchid Rain"=>Voice.Petals, "Winter Veil"=>Voice.Frost,
        "Spine Whip"=>Voice.Bone, "Red Loom"=>Voice.Stitch, "Still Mirror"=>Voice.Mirror,
        "Viper Reed"=>Voice.Needle, "Ember Compass"=>Voice.Flame, "Rime Crown"=>Voice.IceDragon,
        _=>Voice.Slash
    };
    internal static Voice ForFaction(int form,string? schoolName)=>form switch
    {
        2=>schoolName switch
        {
            "Polar Shift" or "Forked Future" or "Broken Scales" or "Stolen Face" or
                "Stolen Memory" or "Absent Star"=>Voice.QuincyFate,
            "Blast Seed" or "Meteor Sketch"=>Voice.QuincyBlast,
            "White Barrel" or "Wind Pistol"=>Voice.QuincyGun,
            "Sky Circuit" or "Silver Circuit"=>Voice.QuincyStorm,
            "Silver Kite"=>Voice.QuincyArrow,
            "White Choir"=>Voice.QuincyChoir,
            "Great Voice"=>Voice.ArrancarSonic, // open sound-pressure fronts, not arrows
            "Cinder Finger"=>Voice.Flame, // actual Burner jets
            _=>Voice.QuincyArrow
        },
        3=>schoolName switch
        {
            "Caustic Coil"=>Voice.HollowAcid,
            "Deep Angler" or "Golden Cage"=>Voice.HollowPull,
            "Choir Maw" or "Broken Horn" or "Screech Nest"=>Voice.HollowMaw,
            "Rift Stalker"=>Voice.HollowVoid,
            _=>Voice.HollowClaw
        },
        4=>schoolName switch
        {
            "Flower Pins" or "Four Petals" or "Pocket Room"=>Voice.FullbringShield,
            "Cross Pendant" or "Empty Pendant" or "Worn Badge" or "Black Badge"=>Voice.FullbringSword,
            "Folded Page"=>Voice.FullbringPage,
            "Storm Boots" or "Loose Laces"=>Voice.FullbringBoot,
            "Arcade Pad"=>Voice.FullbringArcade,
            "Brass Watch"=>Voice.FullbringWatch,
            "Lucky Charm"=>Voice.FullbringChance,
            _=>Voice.FullbringFist
        },
        5=>schoolName switch
        {
            "Flood Shark" or "Rain Shark" or "Leaping Whale"=>Voice.ArrancarWater,
            "Dark Pinion" or "Black Antlers" or "Royal Scar" or "Cannon Arm"=>Voice.ArrancarBeam,
            "Jade Lancer" or "Mantid Guard"=>Voice.ArrancarLance,
            "Grey Breath"=>Voice.ArrancarDecay,
            "Many Eyes" or "Paired Suns" or "Twin Flare" or "Echo Step" or "Pulse Hunter" or
                "Cricket Wings" or "Wolf Arsenal"=>Voice.ArrancarSonic,
            "Steel Skin" or "Tusk Wall"=>Voice.ArrancarArmor,
            "Pink Marionette"=>Voice.Stitch,
            "Lava Horn" or "Fire Eater"=>Voice.Flame,
            _=>Voice.ArrancarClaw
        },
        _=>Voice.Slash
    };

    // Actual Cero finale geometry uses the sustained pressure beam. Keep the
    // earlier short paired projectile cues and previous Lanza transient.
    internal static Voice ForFactionCue(int form,string? schoolName,bool peak,bool release,bool finisher)
    {
        if(form==5&&finisher&&!release)
        {
            if(schoolName=="Black Antlers"&&peak)return Voice.ArrancarLance;
            if(schoolName is "Paired Suns" or "Twin Flare")return Voice.ArrancarBeam;
        }
        return ForFaction(form,schoolName);
    }

    // Material choices from the actual named school attacks (not extra cues
    // or a new bank). Keep the former motif fallback for all other schools.
    internal static Voice ForSwordSecondary(string name,string motif,bool peak)=>name switch
    {
        "Gold Miasma"=>peak?Voice.HollowAcid:Voice.Needle, // poison haze vs three-pronged Shikai
        "Gilt Strings"=>peak?Voice.QuincyChoir:Voice.Stitch, // conducting rings vs whip chord
        "Mute Bell"=>peak?Voice.Mirror:Voice.QuincyChoir, // dark boundary vs ringing stem
        "Fate Shuttle"=>Voice.Stitch, // woven and tensioned threads
        "Static Palm" or "Thunder Veil" or "Storm Catcher" or "Storm Cat"=>Voice.QuincyStorm,
        "Blast Cuffs"=>Voice.QuincyBlast,
        _=>motif switch
        {
            "Petal"=>Voice.Petals,"Frost"=>Voice.Frost,"Flame"=>Voice.Flame,
            "Chain" or "Fang" or "Bone"=>Voice.Bone,
            "Glass" or "Shadow"=>Voice.Mirror,"Thorn"=>Voice.Stitch,
            "Needle"=>Voice.Needle,"Tide"=>Voice.ArrancarWater,
            _=>Voice.Getsuga
        }
    };

    static float Smooth(float x)
    {
        x=Math.Clamp(x,0f,1f);return x*x*(3f-2f*x);
    }
    static float Exp(float x)=>MathF.Exp(Math.Clamp(x,-80f,0f));
    static float Bell(float p)=>MathF.Sin(MathF.PI*Math.Clamp(p,0f,1f));
    static float Osc(float phase)=>MathF.Sin(phase);
    static float StepPhase(float phase,float hz)=>(phase+MathF.Tau*hz/SampleRate)%MathF.Tau;
    // Resonant modes receive independent accumulated phases. Evaluating a sweep
    // as sin(freq(t)*t) incorrectly adds chirps at transitions.
    internal static Clip Render(Voice voice,bool peak=false,bool release=false,bool finisher=false,int hollowStage=0)
    {
        Recipe p=Base(voice);
        bool isGeneric=(int)voice<=(int)Voice.Portal || IsStepVariant(voice);
        bool genericCharge=voice==Voice.Charge;
        int stage=Math.Clamp(hollowStage,0,5);
        float stageWeight=stage/5f;
        float weight=peak?1.18f:1f;
        float duration=p.Duration;
        float lead=p.Windup;
        if(!isGeneric)
        {
            duration+=release?(peak?.35f:.25f):finisher?.12f:0;
            if(peak)duration+=.06f;
            lead=release?(peak?.125f:.09f):lead;
        }
        // True Soo Zabimaru hits compactly and with physical weight. Its short
        // release is not portrayed as a huge rattling Hihio skeleton.
        if(voice==Voice.Bone && peak)
        {
            p=p with {Air=.20f,Metal=.15f,Body=.65f,Snap=.45f,Decay=17,Tremolo=0,Ceiling=.69f};
            duration=release?.61f:finisher?.49f:.39f;
        }
        // Zanka no Tachi's concentrated blade should sound drier/less fiery.
        if(voice==Voice.Flame && peak)
        {
            p=p with {Air=.32f,Metal=.09f,Body=.53f,Snap=.46f,Decay=15,Tremolo=0,Ceiling=.72f};
            duration=release?.81f:finisher?.59f:.48f;
        }
        if((int)voice>=(int)Voice.HollowClaw && (int)voice<=(int)Voice.HollowPull)
        {
            p=p with {BodyHz=p.BodyHz*(1-.25f*stageWeight),EdgeHz=p.EdgeHz*(1-.24f*stageWeight),
                Body=p.Body*(.85f+.35f*stageWeight),Air=p.Air*(.85f+.18f*stageWeight),Decay=p.Decay*(1-.15f*stageWeight)};
            duration+=release?.17f*stageWeight:.06f*stageWeight;
        }
        int count=Math.Max(1,(int)MathF.Round(SampleRate*duration));
        var samples=new float[count];
        var random=new Random(1775+(int)voice*131+(peak?37:0)+(release?53:0)+(finisher?71:0)+stage*23);
        float low=0,mid=0,fast=0,subphase=0,edgephase=0,edge2=0,edge3=0,modphase=0,peakAbs=0;
        // Preserve the narrow sword and bow contact without extreme high-frequency
        // sample jumps. A light 7.6 kHz one-pole blend affects only the bright offenders.
        bool brightTransient=voice is Voice.Needle or Voice.QuincyArrow or Voice.QuincyGun;
        float deEdge=0;
        float bodyHz=p.BodyHz/(peak?1.19f:1),highHz=p.EdgeHz/(peak?1.10f:1);
        float gain=p.Ceiling;
        for(int i=0;i<count;i++)
        {
            float t=i/(float)SampleRate,x=t/duration,hit=MathF.Max(0,t-lead);
            float n=2*random.NextSingle()-1;
            low+=(n-low)*.027f;mid+=(n-mid)*.21f;fast+=(n-fast)*.67f;
            float air=(mid-low)*1.85f,crack=(fast-mid)*2.05f,gravel=low*2.0f;
            bool landed=t>=lead;
            float envelope=landed?Smooth(hit*420f)*Exp(-p.Decay*hit/weight):0f;
            float energyTail=landed?Smooth(hit*120f)*Exp(-p.Decay*hit*.48f/weight):0f;
            float transient=landed?Smooth(hit*1300f)*Exp(-hit*90f):0f;
            float wind=t<lead&&lead>.0001f?Bell(t/lead):0f;
            float flutter=p.Tremolo>0?.68f+.32f*MathF.Sin(MathF.Tau*p.Tremolo*hit):1f;
            float bodySweep=bodyHz+(bodyHz*.84f+(finisher?30f:0))*Exp(-hit*29f);
            float edgeSweep=highHz*(.72f+.68f*Exp(-hit*23f));
            if(t<lead)edgeSweep=highHz*(.45f+.70f*Smooth(t/MathF.Max(lead,.001f)));
            if(p.Material==Texture.Reverse)edgeSweep=highHz*(.54f+.59f*Smooth(x));
            if(p.Material==Texture.Frost)edgeSweep*=1+.033f*MathF.Sin(MathF.Tau*7f*t);
            if(genericCharge)
            {
                edgeSweep=highHz*(.46f+2.34f*x*x);
                bodySweep=bodyHz*(.75f+1.10f*x);
            }
            subphase=StepPhase(subphase,bodySweep);
            edgephase=StepPhase(edgephase,edgeSweep);
            edge2=StepPhase(edge2,edgeSweep*(p.Material==Texture.Clear?1.5f:1.71f));
            edge3=StepPhase(edge3,edgeSweep*(p.Material==Texture.Clear?2.0f:2.47f));
            modphase=StepPhase(modphase,73f+edgeSweep*.045f);
            float bass=(Osc(subphase)+.20f*Osc(2*subphase))*.83f;
            float edge=(Osc(edgephase+.20f*Osc(modphase))+.47f*Osc(edge2)+.25f*Osc(edge3))*.58f;
            float timbre=p.Material switch
            {
                Texture.Wind=>.83f*air+.17f*crack,
                Texture.Steel=>.39f*air+.61f*crack,
                Texture.Clear=>.74f*air+.26f*crack,
                Texture.Gravel=>.54f*air+.31f*gravel+.15f*crack,
                Texture.Thread=>.42f*air+.58f*crack,
                Texture.Glass=>.31f*air+.69f*crack,
                Texture.Heat=>.64f*air+.31f*gravel+.05f*crack,
                Texture.Frost=>.38f*air+.62f*crack,
                Texture.Void=>.53f*air+.39f*gravel+.08f*crack,
                Texture.Water=>.62f*air+.23f*gravel+.15f*crack,
                Texture.Electric=>.34f*air+.66f*crack,
                Texture.Reverse=>.69f*air+.31f*crack,
                _=>.40f*air+.60f*crack
            };
            float glints=p.Tremolo>0?MathF.Pow(MathF.Abs(MathF.Sin(MathF.Tau*p.Tremolo*hit*.5f)),4f):0;
            if(p.Material is Texture.Gravel or Texture.Thread or Texture.Frost)
                timbre *= .65f+glints*.65f;
            if(p.Material==Texture.Digital)
                edge*=.52f+.48f*MathF.Sign(Osc(modphase)*Osc(edgephase));
            if(p.Material is Texture.Heat or Texture.Electric)
                timbre*=.73f+.27f*flutter;
            // Bespoke moving-noise layer, firm contact, independent body envelope,
            // and quieter resonant tail. Finisher weight never means clipping.
            float pre=wind*(timbre*p.Air*.42f+edge*p.Metal*.24f+bass*p.Body*.14f);
            float core=envelope*(timbre*p.Air*flutter+edge*p.Metal*(.64f+.36f*flutter)+bass*p.Body*weight);
            float snap=transient*(crack*.68f+edge*.32f)*p.Snap;
            float tail=energyTail*(edge*p.Metal*.25f+timbre*p.Air*.14f+bass*p.Body*.10f);
            if(p.Material==Texture.Water)
                tail+=energyTail*.14f*Osc(modphase+Osc(edgephase)*1.6f);
            if(p.Material==Texture.Clear || p.Material==Texture.Frost || p.Material==Texture.Glass)
                tail+=energyTail*.16f*p.Metal*Osc(edge3)*(.36f+.64f*flutter);
            if(genericCharge)
            {
                float rise=Smooth(x);
                core=(edge*p.Metal+air*p.Air+bass*p.Body)*rise*(.74f+.26f*flutter);
                pre=tail=snap=0;
            }
            // Always fade both endpoints to zero. Remove hard discontinuities
            // even for highly transient clangs and pitch-shifted playback.
            float fade=Smooth(t*(voice==Voice.Chime?240f:650f))*Smooth((duration-t)*55f);
            float raw=(pre+core+snap+tail)*fade;
            if(brightTransient)
            {
                // alpha = 1 - exp(-2*pi*7600/44100), rounded; blend leaves the original
                // snap partly intact and the low-body signal essentially untouched.
                deEdge+=(raw-deEdge)*.661f;
                raw=.35f*raw+.65f*deEdge;
            }
            // Gentle bounded saturation, before measured per-cue peak normalization.
            float shaped=raw/(1+.19f*MathF.Abs(raw));
            samples[i]=shaped;
            peakAbs=MathF.Max(peakAbs,MathF.Abs(shaped));
        }
        // Normalize to a conservative peak while leaving per-material dynamics
        // and softer canonical forms audible. No clipping or per-sample truncation.
        float scaled=peakAbs>.0001f?MathF.Min(gain/peakAbs,3.1f):1f;
        var pcm=new byte[count*2];
        const float knee=.50f, shoulder=.16f;
        double total=0;
        float measured=0,previous=0;
        for(int i=0;i<count;i++)
        {
            float target=samples[i]*scaled;
            // Rounded soft slew knee. Below half-scale per-sample change, preserve
            // the exact waveform. Above it the derivative smoothly approaches .66
            // full scale per sample (~21,626 PCM counts), not a clipped level.
            // It always moves towards target without overshoot, so cannot add peaks.
            float delta=target-previous, magnitude=MathF.Abs(delta);
            if(magnitude>knee)
                delta=MathF.Sign(delta)*(knee+shoulder*(1f-MathF.Exp(-(magnitude-knee)/shoulder)));
            float v=previous+delta;
            if(i==0 || (i==count-1 && MathF.Abs(previous)<=knee))v=0f;
            int quantized=(int)MathF.Round(v*32767f);
            short value=(short)Math.Clamp(quantized,-32767,32767);
            pcm[2*i]=(byte)(value&255);
            pcm[2*i+1]=(byte)((value>>8)&255);
            previous=value/32767f;
            float normalized=value/32768f;
            measured=MathF.Max(measured,MathF.Abs(normalized));
            total+=normalized*normalized;
        }
        return new(pcm,measured,MathF.Sqrt((float)(total/count)),count/(float)SampleRate);
    }
}
