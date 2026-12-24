using System;

namespace Adventure;

internal enum GuardianMove
{
    Arrow, Repulse, Rain, Volley,
    FlashCut, DrawCut, Binding, CrossCut,
    Pounce, Bite, Tremor, Cero, Skyfall
}

internal enum GuardianShape { Disc, Lane, Parallel, Cross }

// Width and depth are half-extents in metres. Aimed attacks commit to a
// point in space, so moving after the tell always works, even without i-frames.
internal readonly record struct GuardianAttack(GuardianMove Move, string Name, string Cue,
    GuardianShape Shape, float Width, float Depth, float Tell, int Damage, float Recovery)
{
    public const float Spacing = 3.6f;
    public bool Melee => Move is GuardianMove.Repulse or GuardianMove.DrawCut or GuardianMove.Bite;
    public bool Launcher => Melee || Move is GuardianMove.FlashCut or GuardianMove.Pounce;
    public bool GuardPressure => Move is GuardianMove.Rain or GuardianMove.Binding or GuardianMove.Tremor;
    public bool Rush => Move is GuardianMove.FlashCut or GuardianMove.Pounce or GuardianMove.Skyfall;
    public float Height => Move == GuardianMove.Tremor ? .7f : 2.25f;

    // Keep the authored, shape-specific escape cue first. Launcher and guard
    // pressure are secondary warnings, and must never replace the useful
    // movement/parry instruction or imply danger outside the committed mark.
    public string CounterplayCue(bool threatened, bool launcherReady)
    {
        if (!threatened) return "Safe";
        if (GuardPressure) return $"{Cue} · Guard hit −35 SP";
        if (Launcher && launcherReady) return $"{Cue} · Launcher";
        return Cue;
    }
    public bool Hits(float side, float forward, float height)
    {
        if (Math.Abs(height) > Height) return false;
        float x = Math.Abs(side), z = Math.Abs(forward);
        return Shape switch
        {
            GuardianShape.Lane => x <= Width && z <= Depth,
            GuardianShape.Parallel => Math.Min(x, Math.Abs(x - Spacing)) <= Width && z <= Depth,
            GuardianShape.Cross => Math.Min(x,z) <= Width && Math.Max(x,z) <= Depth,
            _ => x*x + z*z <= Width*Width
        };
    }

    public static GuardianAttack For(GuardianMove move) => move switch
    {
        GuardianMove.Arrow => new(move,"Heilig Pfeil","Sidestep",GuardianShape.Lane,1.15f,10,.94f,22,1.05f),
        GuardianMove.Repulse => new(move,"Reishi burst","Parry or back away",GuardianShape.Disc,4,0,1,18,1.15f),
        GuardianMove.Rain => new(move,"Licht Regen","Leave the circle",GuardianShape.Disc,2.75f,0,1.2f,22,1.35f),
        GuardianMove.Volley => new(move,"Threefold volley","Stand between lanes",GuardianShape.Parallel,.92f,10,1.35f,28,1.65f),
        GuardianMove.FlashCut => new(move,"Shunpo cut","Sidestep the blade",GuardianShape.Lane,1.45f,9,.95f,27,1.2f),
        GuardianMove.DrawCut => new(move,"Iai","Parry or disengage",GuardianShape.Disc,4.15f,0,1.02f,24,1.1f),
        GuardianMove.Binding => new(move,"Bakudō seal","Leave the seal",GuardianShape.Disc,3,0,1.25f,24,1.4f),
        GuardianMove.CrossCut => new(move,"Crosscut","Step diagonally",GuardianShape.Cross,1.45f,6,1.35f,34,1.65f),
        GuardianMove.Pounce => new(move,"Devouring leap","Leave the landing",GuardianShape.Disc,3.2f,0,1.16f,31,1.4f),
        GuardianMove.Bite => new(move,"Rending jaws","Parry or retreat",GuardianShape.Disc,4.4f,0,1.05f,28,1.2f),
        GuardianMove.Tremor => new(move,"Bone tremor","Jump the shock",GuardianShape.Disc,5,0,1.28f,28,1.55f),
        GuardianMove.Cero => new(move,"Choir Cero","Step out of the beam",GuardianShape.Lane,2.3f,10,1.48f,39,1.8f),
        GuardianMove.Skyfall => new(move,"Skyfall","Step out of the landing",GuardianShape.Disc,3.15f,0,1.06f,26,1.15f),
        _ => throw new ArgumentOutOfRangeException(nameof(move))
    };
}

// Per encounter only. A tapped guard is a parry attempt, not a reason to
// punish blocking. Answer each release once and never read a new input mid-tell.
internal struct GuardianMind
{
    public float Blocking { get; private set; }
    public bool Answered { get; private set; }
    public int Turns { get; private set; }
    public GuardianMove? Last { get; private set; }
    public TollOutcome Toll;
    bool choirLeapEscaped,tollRepulseParried,wardenSideEscaped,wardenMidrangeFlashCut;
    public bool ChoirGroundAnswer { get; private set; }
    public bool TollCloseAnswer { get; private set; }
    internal bool CountercurrentRead;

    // Only a live, grounded post-Lattice midrange lane can teach this
    // counter-pattern. The impact resolver owns the geometric observation.
    public void ObserveWardenFlashCut(bool lateralEscape)
    {
        if(Last==GuardianMove.FlashCut)
            wardenSideEscaped=wardenMidrangeFlashCut&&lateralEscape;
    }

    // The live impact resolver supplies an observed, freshly accepted parry.
    // It is not a guess from held RMB or a read of a future input.
    public void ObserveTollRepulse(bool precisionParry)
    {
        if(Last==GuardianMove.Repulse)tollRepulseParried=precisionParry;
    }

    // An observed miss, not a prediction of the player's current input.
    // Consumed by the very next committed turn, including a priority answer.
    public void ObserveChoirLeap(bool late,bool cleanGeometryEscape)
    {
        if(Last==GuardianMove.Pounce)
            choirLeapEscaped=late&&cleanGeometryEscape;
    }

    // Knockout can happen during a tell or before the first attack is ever
    // committed. Both discard the reply, only a committed attack owns a rig.
    public bool Reset()
    {
        bool committed = Last.HasValue;
        this = default;
        return committed;
    }

    // Once cover or distance breaks the reply it cannot be rearmed by
    // returning to view, even if there is still time left on the stagger.
    public bool KeepVolley(bool engaged, bool visible)
    {
        if (Toll == TollOutcome.Hit && (!engaged || !visible)) Toll = TollOutcome.Interrupted;
        return Toll == TollOutcome.Hit;
    }

    public void Observe(bool guarding, bool released, float dt)
    {
        Blocking = guarding ? Blocking + dt : 0;
        if (!released) Answered = false;
    }

    // The Choir must finish recovering from a missed leap before falling back.
    // A timed defense, block or release breaks the sequence at the opener.
    public bool ShouldRegroup(bool avoided, bool defended, bool released) =>
        Turns == 1 && !defended && !released && !Answered && (!avoided || Last == GuardianMove.Pounce);

    // Bow guardian can use the existing full lane distance beyond ordinary
    // close encounter range. Preview on a copy; never spend a turn/answer
    // or modify the player's observed guard/release in this range query.
    internal bool CanCommitAt(int realm,float gap,bool released,bool followUp=false,bool dive=false)
    {
        if(!float.IsFinite(gap) || gap<0)return false;
        if(gap<=16f)return true;
        if(realm!=0 || gap>19.5f || dive)return false;
        var preview=this;
        var attack=preview.Commit(realm,gap,released,followUp,dive);
        return (attack.Shape is GuardianShape.Lane or GuardianShape.Parallel) &&
            gap<=attack.Depth*2f-.5f;
    }

    public GuardianAttack Commit(int realm, float gap, bool released, bool followUp = false, bool dive = false,
        bool postSignature = false,bool allowTollCloseAnswer=true,bool allowWardenCrossAnswer=false,GuardianMove? wardenPhraseFinal=null)
    {
        bool pressure = Blocking >= .45f && !(Last is GuardianMove.Rain or GuardianMove.Binding or GuardianMove.Tremor);
        bool answer = Toll == TollOutcome.Hit || followUp || (released && !Answered);
        Answered |= released;
        Turns++;
        ChoirGroundAnswer=realm==2 && postSignature && choirLeapEscaped &&
            gap<=4.35f && !answer && !pressure && !dive;
        choirLeapEscaped=false;
        // A skilled close fighter broke the Quincy burst. Answer just once
        // with the existing narrow arrow lane. Any higher-priority or distant
        // commitment consumes this observation, never banks it for later.
        TollCloseAnswer=allowTollCloseAnswer&&realm==0&&tollRepulseParried&&gap<3.5f&&
            !answer&&!pressure&&!dive&&!released;
        tollRepulseParried=false;
        // Consume the witnessed cut-in once, on an actual commitment.
        // Never invert a priority Volley, close burst, dive or guard answer.
        bool rain = CountercurrentRead && realm == 0 && gap is >= 4.5f and <= 10f &&
            Last == GuardianMove.Arrow && !answer && !pressure && !released && !dive;
        CountercurrentRead = false;
        bool wardenMidrange=allowWardenCrossAnswer&&realm==1&&postSignature&&gap>=3.6f&&gap<6f;
        bool wardenCrossAnswer=wardenMidrange&&wardenSideEscaped&&!answer&&!pressure&&!dive;
        wardenSideEscaped=false; // any real next commitment consumes the observation
        Last = dive && !answer && !pressure && Last != GuardianMove.Skyfall ? GuardianMove.Skyfall : realm switch
        {
            0 => answer ? GuardianMove.Volley : pressure ? GuardianMove.Rain :
                TollCloseAnswer ? GuardianMove.Arrow :
                gap < 3.5f ? GuardianMove.Repulse : Last == GuardianMove.Arrow ? GuardianMove.Volley : GuardianMove.Arrow,
            1 => answer ? GuardianMove.CrossCut : pressure ? GuardianMove.Binding :
                postSignature&&wardenPhraseFinal is (GuardianMove.Binding or GuardianMove.DrawCut)?wardenPhraseFinal.Value:
                // After Prison Lattice, Warden Shino stops repeating the
                // same lane into a stand-off fighter. Use the existing seal
                // at their committed position; close and aerial responses
                // retain their normal priority and timing.
                postSignature && gap >= 6f && Last == GuardianMove.FlashCut ? GuardianMove.Binding :
                wardenCrossAnswer ? GuardianMove.CrossCut :
                gap < 3.6f && Last != GuardianMove.DrawCut ? GuardianMove.DrawCut : GuardianMove.FlashCut,
            2 => answer ? GuardianMove.Cero : pressure ? GuardianMove.Tremor :
                ChoirGroundAnswer ? GuardianMove.Tremor :
                gap < 3.8f && Last != GuardianMove.Bite ? GuardianMove.Bite :
                Last == GuardianMove.Pounce ? GuardianMove.Cero : GuardianMove.Pounce,
            _ => throw new ArgumentOutOfRangeException(nameof(realm))
        };
        wardenMidrangeFlashCut=wardenMidrange&&Last==GuardianMove.FlashCut;
        if (rain && Last == GuardianMove.Volley) Last = GuardianMove.Rain;
        return GuardianAttack.For(Last.Value);
    }
}
