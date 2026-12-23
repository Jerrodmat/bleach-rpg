using Godot;

namespace Adventure;

public partial class Expedition
{
    // Optional visual pass pending an actual rendered review. All authority,
    // attack dimensions, clocks, signals, rewards and replicated poses stay
    // on the established path whether this is on or off.
    readonly bool contractChampionActing=OS.GetCmdlineUserArgs().Contains("contract-champion-acting");

    bool ContractChampionActingEligible(Foe f)=>contractChampionActing&&cinematic&&
        !Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1&&!duel&&!inDojo&&!j.OpeningActive&&
        ContractActive&&!contractEscort&&writDuty==null&&!RaidActive&&!WarActive&&
        f.ContractGuardian&&f.ContractKind is 3 or 7 or 11;
}

internal sealed partial class Actor
{
    readonly record struct ChampionGesture(Vector3 Torso,Vector3 Head,Vector3 Right,Vector3 Left,Vector2 Elbows)
    {
        internal bool Active=>Torso.LengthSquared()+Head.LengthSquared()+Right.LengthSquared()+
            Left.LengthSquared()+Elbows.LengthSquared()>.00001f;

        internal ChampionGesture Blend(ChampionGesture other,float weight)=>new(
            Torso.Lerp(other.Torso,weight),Head.Lerp(other.Head,weight),Right.Lerp(other.Right,weight),
            Left.Lerp(other.Left,weight),Elbows.Lerp(other.Elbows,weight));

        internal ChampionGesture Scale(float s)=>new(Torso*s,Head*s,Right*s,Left*s,Elbows*s);
        internal ChampionGesture Mirror()=>new(
            new(Torso.X,-Torso.Y,-Torso.Z),new(Head.X,-Head.Y,-Head.Z),
            new(Left.X,-Left.Y,-Left.Z),new(Right.X,-Right.Y,-Right.Z),new(Elbows.Y,Elbows.X));
    }

    ChampionGesture championCue,championMemory;
    bool championQueued;

    internal void ClearContractChampionActing()
    {
        championCue=championMemory=default;
        championQueued=false;
    }

    internal void CueContractChampionActing(int kind,bool echo,bool broken,float duration,float remaining)
    {
        if(!beast||duration<=0||!float.IsFinite(duration+remaining)||kind is not (3 or 7 or 11))return;
        float p=Mathf.Clamp(1-remaining/duration,0,1);
        float ready=Ramp(p,0,.31f);
        float release=Ramp(p,.73f,1);
        ChampionGesture draw,impact;
        switch(kind)
        {
            case 3:
                // The Conductor braces the rail, then drives its long locked
                // line forward. Its real echo reverses the lead shoulder.
                draw=new(new(-.17f,.24f,.09f),new(.11f,-.16f,-.05f),
                    new(.62f,.22f,.68f),new(.86f,-.13f,-.47f),new(.74f,.91f));
                impact=new(new(-.39f,-.20f,-.06f),new(-.07f,.13f,.04f),
                    new(1.57f,-.19f,.19f),new(1.15f,.14f,-.34f),new(.08f,.23f));
                break;
            case 7:
                // The banner follows the twisting chest, with a clear
                // opposing draw/sweep on the second committed thrust.
                draw=new(new(-.14f,-.51f,.16f),new(.09f,.28f,-.06f),
                    new(.93f,.36f,.79f),new(.29f,-.13f,-.35f),new(.91f,.39f));
                impact=new(new(-.29f,.53f,-.12f),new(-.06f,-.30f,.04f),
                    new(1.35f,-.38f,-.24f),new(.70f,.21f,-.83f),new(.12f,.48f));
                break;
            default:
                // A low crown bow and both arms raised around the spires,
                // then a downward beat. A broken spire alters the posture,
                // not the still-live fractured wave or existing safe wedge.
                draw=new(new(.21f,0,broken?.20f:0),new(-.20f,0,broken?-.11f:0),
                    new(1.67f,.14f,.64f),new(broken?1.05f:1.58f,-.14f,-.64f),new(.76f,.76f));
                impact=new(new(-.51f,0,broken?.15f:0),new(.15f,0,broken?-.08f:0),
                    new(.46f,.16f,.22f),new(broken?.23f:.53f,-.16f,-.22f),new(.16f,.16f));
                break;
        }
        var goal=draw.Blend(impact,release).Scale(ready);
        championCue=echo?goal.Mirror():goal;
        championQueued=true;
    }

    ChampionGesture SampleContractChampionActing(float dt)
    {
        // Exactly one actual Pose tick owns the current warning sample.
        // A resolved attack may return to rest in ordinary recovery; a
        // canceled warning clears this sample immediately through ClearWarning.
        if(!championQueued&&!championMemory.Active)return default;
        var goal=championQueued?championCue:default;
        championMemory=championMemory.Blend(goal,1-Mathf.Exp(-Mathf.Max(0,dt)*(championQueued?31:18)));
        championQueued=false;championCue=default;
        if(!championMemory.Active)championMemory=default;
        return championMemory;
    }
}
