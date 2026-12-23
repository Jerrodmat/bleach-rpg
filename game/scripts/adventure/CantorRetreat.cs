using Godot;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public Foe? CantorRetreatAlly;
        public Vector3 CantorRetreatGoal;
    }

    bool CantorRetreatOwner(Foe f)=>!Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1&&
        !duel&&!inDojo&&ContractActive&&!contractEscort&&writDuty==null&&
        f.ContractKind==9&&f.Hp>0&&!f.A.InAir&&!f.A.Flying&&foes.Contains(f);

    static bool CantorMeleeAlly(Foe f,Foe ally)=>ally!=f&&ally.Hp>0&&ally.ContractTier==f.ContractTier&&
        (ally.ContractKind is 0 or 2 or 5 or 8 or 10)&&!ally.A.InAir&&!ally.A.Flying;

    static void CancelCantorRetreat(Foe f)
    {
        if(f.CantorRetreatAlly==null)return;
        f.CantorRetreatAlly=null;
        f.CantorRetreatGoal=Vector3.Zero;
        f.A.LocalMotion=Vector3.Zero;
    }

    // The original light interruption owns .95 seconds. Choose a single
    // reachable side of a genuine living melee partner using the actual
    // contact position, not a later player input or a replacement warning.
    void BeginCantorRetreat(Foe f,Vector3 origin)
    {
        if(!CantorRetreatOwner(f)||!Engaged(f)||InFlight||origin.DistanceTo(f.A.Pos)>3.5f)return;
        float startGap=Flat(f.A.Pos-origin).Length(),best=float.PositiveInfinity;
        Foe? chosen=null;Vector3 goal=Vector3.Zero;
        foreach(var ally in foes)
        {
            if(!CantorMeleeAlly(f,ally)||ally.A.Pos.DistanceTo(f.A.Pos)>6||
                !ClearTownPath(f.A.Pos,ally.A.Pos))continue;
            var away=Flat(ally.A.Pos-origin).Normalized();
            if(away.IsZeroApprox())continue;
            var across=away.Cross(Vector3.Up);
            foreach(int sign in new[]{-1,1})
            {
                var p=Flat(ally.A.Pos)+Vector3.Up*f.A.Pos.Y+away*.8f+across*(1.1f*sign);
                float distance=f.A.Pos.DistanceTo(p);
                if(distance is <.4f or >4.5f||Flat(p-origin).Length()<startGap+.8f||
                    distance>=best||Mathf.Abs(p.X)>=WorldArt.Limit||Mathf.Abs(p.Z)>=WorldArt.Limit||
                    !ClearContractMovementSegment(f.A.Pos,p))continue;
                best=distance;goal=p;chosen=ally;
            }
        }
        if(chosen==null)return;
        f.CantorRetreatAlly=chosen;
        f.CantorRetreatGoal=goal;
        f.A.Tag.Text="FALLING BACK · SINGER";
    }

    // Normal ClearTownPath intentionally ignores very short sight
    // queries; Cantor's .057m recovery step and Jackal's eased rush
    // endpoints are under .1m. Every actual movement segment must still
    // be swept or a thin wall can be crossed. Preserve the same feet/chest heights, mask and body
    // exclusion, without that visibility-only distance shortcut.
    bool ClearContractMovementSegment(Vector3 from,Vector3 to)
    {
        if(from==to)return true;
        bool ClearAt(float height)
        {
            using var ray=PhysicsRayQueryParameters3D.Create(from+Vector3.Up*height,to+Vector3.Up*height,1,[body.GetRid()]);
            ray.HitFromInside=true;
            using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
            return hit.Count==0;
        }
        return ClearAt(1f)&&ClearAt(.13f);
    }

    bool TickCantorRetreat(Foe f,bool aggro,float dt)
    {
        if(f.CantorRetreatAlly is not {} ally)return false;
        if(!CantorRetreatOwner(f)||!aggro||f.Delay<=dt||!CantorMeleeAlly(f,ally)||!foes.Contains(ally))
        {
            CancelCantorRetreat(f);
            return false;
        }
        var a=f.A;
        var next=a.Pos.MoveToward(f.CantorRetreatGoal,3.4f*dt);
        if(!ClearContractMovementSegment(a.Pos,next))
        {
            CancelCantorRetreat(f);
            return false;
        }
        var motion=(next-a.Pos)/dt;
        a.Pos=next;
        var forward=Flat(body.Position-a.Pos);
        if(forward.LengthSquared()>.01f)a.Root.Rotation=Vector3.Up*Facing(forward);
        a.LocalMotion=motion.Rotated(Vector3.Up,-a.Root.Rotation.Y);
        f.Delay=Mathf.Max(0,f.Delay-dt); // no extension, original clock owns the whole retreat
        a.Tag.Text="FALLING BACK · SINGER";
        a.Pose(time,dt,motion.LengthSquared()>.01f);
        return true;
    }

    string? CantorRetreatHint()
    {
        var f=foes.Find(x=>x.CantorRetreatAlly is {} ally&&CantorRetreatOwner(x)&&
            CantorMeleeAlly(x,ally)&&x.Delay>0&&x.A.Pos.DistanceSquaredTo(body.Position)<12*12&&
            ClearTownPath(x.A.Pos,body.Position));
        return f==null?null:$"Dune Cantor · Falling behind ally · {f.Delay:0.0}s";
    }
}
