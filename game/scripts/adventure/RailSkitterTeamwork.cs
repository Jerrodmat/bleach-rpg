using Godot;

namespace Adventure;

public partial class Expedition
{
    // Only a real grounded solo twin-skitter pack. The ordinary contract
    // scheduler has already denied this exact actor its next warning. Never
    // move a committed attacker, delay an eligible attack, or alter the old
    // damage, spacing, timing, recovery, or collision authority.
    bool TickSkitterFlank(Foe f,Vector3 sensed,float gap,Vector3 forward,float dt)
    {
        if(!ContractSoloChoice||contractEscort||writDuty!=null||duel||inDojo||
            j.OpeningActive||!ContractActive||contractPartySize!=1||f.ContractKind!=0||
            f.Hp<=0||life<=0||f.A.InAir||f.A.Flying||InFlight||f.Exposed||f.Stun>0||
            f.Windup>0||f.Warning!=null||f.Delay>0||gap<2.5f||gap>=f.Pattern.Reach*.8f||
            Mathf.Abs(sensed.Y-f.A.Pos.Y)>.6f||!sensed.IsEqualApprox(body.Position))return false;

        Foe? partner=null;
        foreach(var other in foes)
        {
            if(other==f||other.ContractKind<0||other.Hp<=0)continue;
            if(partner!=null||other.ContractKind!=0||other.ContractTier!=f.ContractTier)return false;
            partner=other;
        }
        if(partner==null||partner.A.InAir||partner.A.Flying||partner.Stun>0||
            partner.Windup<=0||partner.Warning==null||!Engaged(partner)||
            Mathf.Abs(partner.A.Pos.Y-f.A.Pos.Y)>.6f||
            !ContractThreat(partner,body.Position)||!ClearTownPath(partner.A.Pos,body.Position))return false;

        var a=f.A;
        var bearing=Flat(body.Position-partner.A.Pos).Normalized();
        if(bearing.IsZeroApprox()||forward.Dot(bearing)<=.42f)return false;
        var side=forward.Cross(Vector3.Up);
        // Move along whichever tangent widens the two real bearings. The
        // angle—not an invisible timer—ends the cooperation. No persistent
        // state or player-input prediction; a cleared warning stops it.
        float original=forward.Dot(bearing),best=original;
        float separation=a.Pos.DistanceSquaredTo(partner.A.Pos);
        Vector3 target=a.Pos;
        for(int i=0;i<2;i++)
        {
            int sign=(i==0?1:-1)*(f.WorldId%2==0?1:-1);
            var p=a.Pos+side*(sign*3.2f*dt);
            var toward=Flat(body.Position-p);
            if(toward.Length()>f.Pattern.Reach*.8f||
                Mathf.Abs(p.X)>=WorldArt.Limit||Mathf.Abs(p.Z)>=WorldArt.Limit||
                p.DistanceSquaredTo(partner.A.Pos)<separation)continue;
            float angle=toward.Normalized().Dot(bearing);
            if(angle>=best-.0001f||
                ContractThreat(partner,p)&&!ContractThreat(partner,a.Pos)||
                !ClearPhysicalMovementSegment(a.Pos,p)||!ClearTownPath(p,body.Position))continue;
            best=angle;target=p;
        }
        if(target==a.Pos)return false;
        var motion=(target-a.Pos)/dt;
        a.Pos=target;
        a.Root.Rotation=Vector3.Up*Facing(Flat(body.Position-a.Pos));
        a.LocalMotion=motion.Rotated(Vector3.Up,-a.Root.Rotation.Y);
        a.Tag.Text="FLANKING";
        a.Pose(time,dt,true);
        return true;
    }
}
