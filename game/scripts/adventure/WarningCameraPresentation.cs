using Godot;

namespace Adventure;

public partial class Expedition
{
    // This is presentation only. No new warning, combat state, enemy
    // target, damage query result consumed by gameplay, or input changes.
    float warningCameraWeight;

    float ImminentWarningCamera()
    {
        float strongest=ImminentSignatureCamera();
        foreach(var f in foes)
        {
            // Restrict to actual ordinary/contract/guardian warning planes.
            // Exclude raid signaled attacks, which own a separate hit path.
            // Bound LOS work to the final .60s of a real candidate warning.
            if(f.Hp<=0||f.IsRaid||f.Windup<=0||f.Windup>=.60f||
                !GodotObject.IsInstanceValid(f.Warning)||f.Warning!.IsQueuedForDeletion()||
                !f.Warning.Visible||Friendly(f))continue;
            float candidate=1-Mathf.SmoothStep(.14f,.60f,f.Windup);
            if(candidate<=strongest)continue;
            // Same exact spatial extents, height and occlusion test used
            // for the actual warning's counterplay elsewhere. Do not pan
            // merely because an enemy is nearby or a safe lane is adjacent.
            if(!InsideAttack(f))continue;
            strongest=candidate;
            if(strongest>=.999f)break;
        }
        return strongest;
    }

    // Actual shield phrases own a separate deadline and visible sigil. Use
    // the same closing curve and the exact existing authority geometry, not
    // the previous beat, a safe refuge, or merely nearby guardian proximity.
    float ImminentSignatureCamera()
    {
        if(Online||OnlineBusy||PartyJoined||PartyMembers.Count>1||duel||inDojo||
            j.OpeningActive||ContractActive||RaidActive||WarActive||Participating||life<=0)return 0;
        var f=Guardian;
        if(f==null||!f.SignatureLocked||!GodotObject.IsInstanceValid(f.Sigil)||
            f.Sigil!.IsQueuedForDeletion()||!f.Sigil.IsVisibleInTree())return 0;
        int beat=f.SignatureBeat;
        if(beat<0||beat>=SignatureProgress.Count(j.Realm))return 0;
        float left=f.SignatureUntil-time-SignatureProgress.Remaining(j.Realm,beat+1);
        if(left<=0||left>=.60f||!SignatureThreat(body.Position,f.A.Pos,beat))return 0;
        return 1-Mathf.SmoothStep(.14f,.60f,left);
    }

    float AdvanceWarningCamera(float dt,float precision)
    {
        // Respect explicit camera reduction and the separately controlled
        // duel/exchange camera. No lagged camera pressure crosses modes.
        if(!cinematic||duel||Participating)
        {
            warningCameraWeight=0;
            return 0;
        }
        if(dt<=0||!float.IsFinite(dt))return warningCameraWeight;
        float wanted=ImminentWarningCamera();
        // A live warning wins while it exists. Once it clears, a real
        // defensive/counter cut-in rapidly earns back dramatic framing.
        // Ordinary leaving the mark relaxes with a softer return.
        float rate=wanted>warningCameraWeight?28f:
            wanted<=.001f&&precision>.65f?34f:10f;
        warningCameraWeight=Mathf.Lerp(warningCameraWeight,wanted,1-Mathf.Exp(-Mathf.Min(.10f,dt)*rate));
        return warningCameraWeight;
    }
}
