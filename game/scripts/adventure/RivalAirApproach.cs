using Godot;

namespace Adventure;

public partial class Expedition
{
    bool RivalAirSolo(Foe f)=>RiftRivalEmpowered(f)&&!OnlineBusy&&!PartyJoined&&
        PartyMembers.Count<=1&&life>0&&f.Hp>0&&foes.Contains(f);

    // Only Ena's empowered solo phase, in the original local fight. This
    // is movement permission, never Heavyweight or a new attack. A normal
    // jump, close pursuit, far flight or cover cannot trigger the ascent.
    bool TickRivalAirApproach(Foe f,bool aggro,float dt)
    {
        if(f.InvasionRole!=RiftPhase.Rival||f.Windup>0||f.CastUntil>0)return false;
        var a=f.A;var start=a.Pos;var target=body.Position;
        float gap=Flat(target-start).Length(),height=target.Y-f.Home.Y;
        bool pursue=RivalAirSolo(f)&&aggro&&Flying&&height is >=4 and <=12&&
            gap is >=5 and <=12&&ClearTownPath(start,target);
        if(!f.RivalAirApproach&&!pursue)return false;
        // The original post-impact recovery is inviolate. RiftRivalMiss
        // is handled ahead of this hook and retains its stationary opening.
        if(f.Delay>0)
        {
            if(!f.RivalAirApproach)return false;
            f.Delay=Mathf.Max(0,f.Delay-dt);
            BossMotion(f,Vector3.Zero);
            a.Tag.Text="RECOVERING";
            a.Pose(time,dt,false);
            return true;
        }
        var goal=new Vector3(start.X,pursue?target.Y:f.Home.Y,start.Z);
        float vertical=goal.Y-start.Y;
        if(pursue&&Mathf.Abs(vertical)<=1.4f)
        {
            if(!f.RivalAirApproach)return false;
            BossMotion(f,Vector3.Zero);
            // Existing committed cast and exactly its old cost/shape/clock.
            // No phantom beam, horizontal warp or replacement damage path.
            if(TickCast(f,aggro,start.DistanceTo(target),dt))return true;
            a.Tag.Text="AERIAL CERO · RECOVER";
            a.Root.Rotation=Vector3.Up*Facing(Flat(target-start));
            a.Pose(time,dt,false);
            return true;
        }
        float step=AerialProgress.ChaseDistance(Mathf.Abs(vertical),dt,false);
        var next=start.MoveToward(goal,step);
        if(!ClearFlightPath(start,next))
        {
            if(!f.RivalAirApproach)return false;
            // A genuine reaction may have moved Ena above an obstruction.
            // Try a normal swept route toward her original open crossing,
            // not a vertical snap through the roof.
            if(!pursue)
            {
                var homeward=start.MoveToward(new Vector3(f.Home.X,start.Y,f.Home.Z),step);
                if(ClearFlightPath(start,homeward))next=homeward;
                else next=start;
            }
            else next=start;
        }
        if(!f.RivalAirApproach&&pursue&&next.DistanceSquaredTo(start)>.000001f)
        {
            f.RivalAirApproach=true;
            Pulse(start,.8f,GuardianAccent,.18f);
            audio.PlayTraversalAccent(a.MovementAudioForm,.88f,-12);
        }
        if(!f.RivalAirApproach)return false;
        a.Pos=next;
        BossMotion(f,(next-start)/dt);
        if(!pursue&&Mathf.IsEqualApprox(a.Pos.Y,f.Home.Y))
        {
            f.RivalAirApproach=false;
            BossMotion(f,Vector3.Zero);
            return false;
        }
        a.Tag.Text=pursue?"SONÍDO · MATCHING HEIGHT":"SONÍDO · DESCENDING";
        var forward=Flat(target-start);
        if(forward.LengthSquared()>.01f)a.Root.Rotation=Vector3.Up*Facing(forward);
        a.Pose(time,dt,false);
        return true;
    }
}
