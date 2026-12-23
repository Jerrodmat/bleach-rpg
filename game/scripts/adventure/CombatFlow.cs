namespace Adventure;

// Tempo is a duration multiplier. Lower values mean shorter windups and recovery.
public readonly record struct Kendo(string Name,string Description,int Damage,int Tempo,float Range,float Parry)
{
    public static readonly Kendo[] Styles=[
        new("Two-handed","Brace the hilt with both hands for heavy cuts. Longer recovery leaves you open.",125,120,3.5f,.16f),
        new("One-handed","Rapid wrist cuts leave the other arm free. Less damage and shorter reach.",85,83,3.25f,.16f),
        new("Thrust","Step in behind the point for the longest reach. Slower recovery and a tighter parry.",100,108,4.4f,.12f),
        new("High guard","Strike down from above for peak damage. Slowest start and shortest parry window.",140,135,3.3f,.10f),
        new("Low guard","Catch incoming blows with a rising edge. Forgiving parries cost some attack power.",89,100,3.5f,.23f)
    ];

    public static bool Valid(int index)=>index>=0&&index<Styles.Length;
    public static float Window(int form,int style)=>form==1?Styles[style].Parry:.16f;
}

// Times are simulation seconds. Advance is signed travel toward the target in metres.
public readonly record struct AttackBeat(string Name,float Contact,float Recovery,float Advance,float Range)
{
    // Keys are authored to the millisecond, while Godot ticks at 60 Hz.
    public const float KeyTolerance=.00051f;
    public static AttackBeat For(int form,int step) => (form,step) switch
    {
        (1,1) => new("Draw cut", .133f, .30f, .62f, 3.5f),
        (1,2) => new("Rising tide", .15f, .333f, .37f, 3.5f),
        (1,3) => new("Sky cleaver", .267f, .517f, 1.65f, 3.5f),
        (2,1) => new("Quickshot", .15f, .283f, 0, 18),
        (2,2) => new("Slip shot", .183f, .35f, -1.25f, 18),
        (2,3) => new("Star piercer", .317f, .533f, 0, 18),
        (3,1) => new("Hook", .117f, .25f, .76f, 3.5f),
        (3,2) => new("Back rake", .10f, .233f, .56f, 3.5f),
        (3,3) => new("Fang dive", .25f, .55f, 2.35f, 3.5f),
        (4,1) => new("Snap jab", .10f, .217f, .81f, 3.25f),
        (4,2) => new("Body hook", .133f, .267f, .41f, 3.25f),
        (4,3) => new("Chain driver", .233f, .50f, 1.87f, 3.25f),
        (5,1) => new("Scythe cut", .167f, .333f, .56f, 3.9f),
        (5,2) => new("White fang", .117f, .25f, 1.34f, 3.9f),
        (5,3) => new("Sever", .283f, .55f, 1.72f, 3.9f),
        _ => new("Strike",step switch {1=>.109f,2=>.125f,_=>.183f},
            step switch {1=>.245f,2=>.29f,_=>.43f},0,3.5f)
    };

    // Ground styles change the blade's reach and footwork as well as its clock.
    public static AttackBeat Sword(int style,int step){
        var art=Kendo.Styles[style];
        var (name,travel)=(style,step) switch{
            (0,1)=>("Stone split",.68f),(0,2)=>("Return cut",.48f),(0,_)=>("Iron fall",1.6f),
            (1,1)=>("Swift edge",.51f),(1,2)=>("Flicker",.36f),(1,_)=>("Gale cut",1.18f),
            (2,1)=>("Needle",1.22f),(2,2)=>("Second point",.78f),(2,_)=>("Long reach",2.35f),
            (3,1)=>("High cut",.61f),(3,2)=>("Crown break",.55f),(3,_)=>("Thunderhead",1.52f),
            (_,1)=>("Reed sweep",.42f),(_,2)=>("Rising guard",.33f),_=>("Undertow",1.15f)
        };
        var basis=For(1,step);
        float Frames(float seconds)=>System.MathF.Round(seconds*art.Tempo*.6f)/60f;
        return new(name,Frames(basis.Contact),Frames(basis.Recovery),travel,art.Range);
    }

    public static AttackBeat Counter(int form)=>form switch{
        1=>new("Flash cut",.167f,.4f,5.8f,8),
        2=>new("Mirror bolt",.183f,.417f,-.56f,18),
        3=>new("Jawbreaker",.15f,.35f,5.4f,8),
        4=>new("Rebound",.133f,.317f,5.25f,8),
        5=>new("Red riposte",.183f,.433f,6.15f,8),
        _=>new("Palm reversal",.133f,.34f,4.6f,8)
    };

    public static AttackBeat Air(int form,int step) => (form,step) switch
    {
        (1,1) => new("Cloud split",.117f,.25f,.85f,3.5f),
        (1,2) => new("Half moon",.133f,.267f,.53f,3.5f),
        (1,_) => new("Falling star",.217f,.41f,1.32f,3.5f),
        (2,1) => new("Updraft",.117f,.25f,0,18),
        (2,2) => new("Crosswind",.133f,.267f,-.84f,18),
        (2,_) => new("Comet shot",.2f,.4f,-.44f,18),
        (3,1) => new("Snatch",.1f,.217f,.98f,3.5f),
        (3,2) => new("Tear",.1f,.217f,.55f,3.5f),
        (3,_) => new("Crater",.183f,.383f,1.46f,3.5f),
        (4,1) => new("Sky hook",.1f,.20f,.78f,3.25f),
        (4,2) => new("Backfist",.117f,.25f,.42f,3.25f),
        (4,_) => new("Drop hammer",.2f,.4f,1.14f,3.25f),
        (5,1) => new("Wing cut",.133f,.267f,.61f,3.9f),
        (5,2) => new("Talon",.117f,.233f,.95f,3.9f),
        (5,_) => new("Execution",.233f,.45f,1.64f,3.9f),
        (_,1) => new("Lift",.1f,.217f,.65f,3.5f),
        (_,2) => new("Air jab",.1f,.217f,.4f,3.5f),
        _ => new("Hammer fist",.183f,.383f,.9f,3.5f)
    };

    public float Travel(float age)
    {
        float t=System.Math.Clamp((age/Contact-.24f)/.76f,0,1);
        return Advance*t*t*(3-2*t);
    }
}

/// <summary>Local PvE attack rhythm, measured in simulation seconds. Pausing stops these clocks.</summary>
public sealed class CombatFlow
{
    public bool Aerial { get; private set; }
    public AttackBeat Beat { get; private set; }
    public float Started { get; private set; }
    public bool Attacking { get; private set; }
    public bool Countering { get; private set; }
    public int DamageScale { get; private set; }=100;
    public bool Confirmed { get; private set; }
    public bool AirSpent { get; private set; }

    bool newFlight=true;
    public void Land() => (AirSpent,newFlight)=(false,true);
    public void StartLaunch()
    {
        newFlight=true;
        CounterUntil=0;
    }
    public void Confirm() => Confirmed=Attacking;

    public void Cancel()
    {
        ClearBuffered();
        Attacking=Confirmed=Countering=false;
    }

    // Core inputs keep their existing behavior. A newer distinct command
    // may discard an optional hotbar technique without resetting the beat.
    public void ClearBuffered() => BufferedSlot=-1;
    public void DropTechnique()
    {
        if(BufferedSlot>4)ClearBuffered();
    }

    public bool CanLink(float now) => Confirmed && now<Started+Beat.Recovery &&
        now+AttackBeat.KeyTolerance>=Started+Beat.Contact+.033f;
    public bool CanBufferLink(float now) => Attacking && Started+Beat.Contact+.033f-now<=.15f;

    public int Step { get; private set; }
    public float ChainUntil { get; private set; }
    public float CounterUntil { get; private set; }
    public float GuardUntil { get; private set; }
    public float NextParry { get; private set; }
    public int BufferedSlot { get; private set; } = -1;
    private float expires;

    public void Queue(int slot, float now)
    {
        BufferedSlot = slot;
        expires = now + .16f;
    }

    public int Take(float now) => Take(now, 0f);

    // FollowUp samples readiness once per 60 Hz physics tick. An input accepted
    // at the outer edge of the existing 160 ms buffer can first become legal
    // on the next tick after expiry. Allow at most that one dispatch tick;
    // other consumers and the buffer acceptance window remain strict.
    public int TakeOnPhysicsTick(float now) => Take(now, 1f / 60f);

    private int Take(float now, float dispatchGrace)
    {
        int slot = now <= expires + dispatchGrace ? BufferedSlot : -1;
        BufferedSlot = -1;
        return slot;
    }

    public bool RaiseGuard(float now,float window=.16f)
    {
        if (now < NextParry) return false;
        GuardUntil = now + window;
        NextParry = now + .6f;
        return true;
    }

    public bool TryParry(float now, bool holding)
    {
        if (!holding || GuardUntil <= now) return false;
        GuardUntil = 0;
        RewardTiming(now);
        return true;
    }

    public void RewardTiming(float now) => CounterUntil = now + 1.15f;

    public (int PowerPercent, float Recovery, bool Counter) Strike(float now,int form=0,bool airborne=false,int style=0)
    {
        bool counter = Countering = now < CounterUntil;
        CounterUntil = 0;
        bool continuing=airborne==Aerial && now<ChainUntil && !(airborne&&newFlight);
        Step = counter ? 3 : continuing ? Step % 3 + 1 : 1;
        if(airborne)newFlight=false;
        Aerial=airborne;
        if(airborne&&Step==3)AirSpent=true;
        Started=now;
        Confirmed=false;
        Attacking=true;
        ChainUntil = now + .95f;
        bool sword=form==1&&!airborne&&!counter;
        DamageScale=sword?Kendo.Styles[style].Damage:100;
        Beat=counter?AttackBeat.Counter(form):airborne?AttackBeat.Air(form,Step):
            sword?AttackBeat.Sword(style,Step):AttackBeat.For(form,Step);
        int power=counter?320:Step switch{1=>85,2=>105,_=>175};
        return (power,Beat.Recovery,counter);
    }
}
