using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public bool LancerActualThreat;
        public Vector3 LancerCommitPlayer;
    }

    bool LancerBindOwner(Foe f)=>!Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1&&
        !duel&&!inDojo&&ContractActive&&!contractEscort&&writDuty==null&&
        f.ContractKind==5&&f.Hp>0&&!f.A.InAir&&!f.A.Flying&&foes.Contains(f);

    bool LancerBindGround(Foe f)=>LancerBindOwner(f)&&life>0&&!InFlight&&
        Mathf.Abs(body.Position.Y-f.A.Pos.Y)<=.6f&&Engaged(f)&&ClearTownPath(f.A.Pos,body.Position);

    // Each independent old commitment must have actually threatened the
    // grounded player at its real lock, never a projected/fake target.
    void WitnessLancerCommitment(Foe f)
    {
        if(f.ContractKind!=5)return;
        f.LancerActualThreat=LancerBindGround(f)&&f.Warning!=null&&f.Windup>0&&
            ContractThreat(f,body.Position);
        f.LancerCommitPlayer=body.Position;
    }

    Foe? LancerCrossPartner(Foe f,bool resolving=false)
    {
        if(!LancerBindOwner(f)||!f.LancerActualThreat||f.Warning==null||
            (resolving?f.Windup>0:f.Windup<=0))return null;
        var axis=Vector3.Forward.Rotated(Vector3.Up,f.ContractHeading);
        foreach(var other in foes)
        {
            if(other==f||!LancerBindOwner(other)||other.ContractTier!=f.ContractTier||
                !other.LancerActualThreat||other.Warning==null||other.Windup<=0)continue;
            var across=Vector3.Forward.Rotated(Vector3.Up,other.ContractHeading);
            if(axis.Dot(across)>-.7f||f.A.Pos.DistanceTo(other.A.Pos)<2.25f||
                !ContractThreat(f,other.A.Pos)||!ContractThreat(other,f.A.Pos)||
                !ClearTownPath(f.A.Pos,other.A.Pos))continue;
            return other;
        }
        return null;
    }

    bool LancerPhysicalExit(Foe f,Foe other)=>LancerBindGround(f)&&LancerBindGround(other)&&
        !ContractThreat(f,body.Position)&&!ContractThreat(other,body.Position)&&
        Flat(body.Position-f.LancerCommitPlayer).Length()>=1.4f&&
        Flat(body.Position-other.LancerCommitPlayer).Length()>=1.4f;

    // Ordinary first attack has already resolved under the old authority.
    // The second warning only is interrupted, with its existing .7 s
    // cancellation delay intact. No lancer receives damage or new exposure.
    void ResolveLancerBind(Foe first,Foe second)
    {
        if(!LancerBindOwner(first)||!LancerBindOwner(second)||!Engaged(second)||
            second.Windup<=0||second.Warning==null||!second.LancerActualThreat)return;
        ClearWarning(second);
        second.A.CancelStrike();
        second.A.Tag.Text="LANCES BOUND";
        var center=first.A.Pos.Lerp(second.A.Pos,.5f)+Vector3.Up*1.1f;
        HitSparks(center,Flat(second.A.Pos-first.A.Pos).Normalized(),true);
        audio.Play(AnimeSfxKind.SwordClash,.94f,-9);
        Notify("Crossed lances · Second thrust interrupted");
    }

    string? LancerCrossHint(Foe? next)
    {
        if(next!=null&&next.ContractKind!=5)return null;
        foreach(var first in foes)
        {
            if(LancerCrossPartner(first) is not {} second||first.Windup>second.Windup||
                !LancerBindGround(first)||!LancerBindGround(second))continue;
            if(next!=null&&next!=first&&next!=second)continue;
            return $"Crossed lances · {(LancerPhysicalExit(first,second)?"Hold both clear":"Step out of both lanes")} · {first.Windup:0.0}s";
        }
        return null;
    }
}
