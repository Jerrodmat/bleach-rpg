using Godot;

namespace Adventure;

public partial class Expedition
{
    bool guardianRushActingEnabled=OS.GetCmdlineUserArgs().Contains("guardian-rush-acting");

    bool GuardianRushActingEligible(Foe f,GuardianAttack attack)=>
        guardianRushActingEnabled&&cinematic&&!Online&&!OnlineBusy&&!duel&&
        !PartyJoined&&PartyMembers.Count<=1&&f.Boss&&!f.IsRaid&&
        attack.Move is GuardianMove.FlashCut or GuardianMove.Pounce;
}

internal sealed partial class Actor
{
    readonly record struct GuardianRushActingFrame(Vector3 Torso,Vector3 Head,Vector3 Right,Vector3 Left)
    {
        internal bool Active=>Torso!=Vector3.Zero||Head!=Vector3.Zero||Right!=Vector3.Zero||Left!=Vector3.Zero;
    }
    GuardianRushActingFrame guardianRushActingFrame;

    internal void CueGuardianRushActing(GuardianMove move,float duration,float remaining,float travel,Vector3 actualSweep,float dt)
    {
        guardianRushActingFrame=default;
        if(move is not (GuardianMove.FlashCut or GuardianMove.Pounce)||duration<=travel||dt<=0||
            !float.IsFinite(duration+remaining+travel+dt)||remaining<=.085f)return;
        float age=duration-remaining;
        float departure=duration-travel;
        // A true committed stationary coil draws down before the original
        // rush begins. On the real swept frame, forward momentum gets its
        // own bounded physical read, but only from actual planar progress.
        float coil=Ramp(age,departure-.32f,departure-.12f)*
            (1-Ramp(age,departure-.045f,departure+.037f));
        float swept=actualSweep.LengthSquared()>0?new Vector2(actualSweep.X,actualSweep.Z).Length()/dt:0;
        float speed=float.IsFinite(swept)?Ramp(swept,2.5f,13f):0;
        float along=travel-remaining;
        float drive=Ramp(along,0,.045f)*(1-Ramp(along,travel-.145f,travel-.085f))*speed;
        if(coil<.001f&&drive<.001f)return;
        if(move==GuardianMove.FlashCut)
        {
            // Quiet draw-side shoulder coil, then the existing committed
            // cut leans through travel. Original keyed blade owns contact.
            guardianRushActingFrame=new(
                new Vector3(-.12f,.24f,.09f)*coil+new Vector3(-.29f,-.06f,-.035f)*drive,
                new Vector3(.035f,-.09f,-.025f)*coil+new Vector3(.065f,.02f,.01f)*drive,
                new Vector3(.27f,.18f,.19f)*coil+new Vector3(-.18f,-.08f,.08f)*drive,
                new Vector3(.19f,-.16f,-.25f)*coil+new Vector3(.12f,.07f,-.13f)*drive);
        }
        else
        {
            // The beast's mask dips into a wide gather before its actual
            // committed leap. Claws spread during true forward progress;
            // neither the parabola nor any hit or recovery is changed.
            guardianRushActingFrame=new(
                new Vector3(-.235f,-.07f,0)*coil+new Vector3(-.34f,.05f,0)*drive,
                new Vector3(-.09f,.035f,0)*coil+new Vector3(.075f,-.02f,0)*drive,
                new Vector3(.32f,.14f,.34f)*coil+new Vector3(.29f,-.09f,.24f)*drive,
                new Vector3(.37f,-.18f,-.36f)*coil+new Vector3(.30f,.11f,-.26f)*drive);
        }
    }
}
