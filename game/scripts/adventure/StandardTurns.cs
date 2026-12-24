using Godot;

namespace Adventure;

public partial class Expedition
{
    readonly bool standardTurns=OS.GetCmdlineUserArgs().Contains("--standard-turns");

    sealed partial class Foe
    {
        public int StandardPhase;
        public string? StandardEcho;
    }

    bool StandardDuel(Foe f)=>standardTurns && ContractSoloChoice && contractPartySize==1 &&
        ContractActive && f.ContractTier==contractTier && contractTier<100 && contractStep==2 &&
        j.Realm==1 && !contractEscort && writDuty==null && !contractRetry &&
        !duel && !inDojo && !Participating && !RaidActive && !WarActive && !j.OpeningActive &&
        f.ContractKind==7 && f.ContractGuardian && f.Hp>0 && life>0 &&
        body.IsOnFloor() && !Flying && !AirWalking && !WallRunning &&
        Mathf.Abs(body.Position.Y-f.Home.Y)<.25f && Mathf.Abs(f.A.Pos.Y-f.Home.Y)<.05f;

    // Only the first tell selects a phase. Paid damage during that tell
    // cannot switch the response. The banner clash path never selects a turn.
    void ReadStandardBeat(Foe f,bool second)
    {
        if(!standardTurns)return;
        if(!second)
        {
            f.StandardEcho=null;
            f.StandardPhase=0;
            if(StandardDuel(f) && ContractThreat(f,body.Position) && ClearTownPath(f.A.Pos,body.Position))
                f.StandardPhase=3L*f.Hp>2L*f.Max?1:3L*f.Hp>f.Max?2:3;
        }
        if(f.StandardPhase>=2)f.A.Tag.Text=ContractCall(f);
    }

    void EndStandardBeat(Foe f)
    {
        if(f.StandardPhase<2)return;
        f.StandardPhase=0;
        f.StandardEcho=null;
        f.A.Tag.Text=f.Exposed?"EXPOSED   +25%":FoeName(f);
    }

    // Validate the suggested short exit before changing the one original
    // Echo heading. The full path needs player width, support and clear sight.
    bool StandardExit(Vector3 from,Vector3 to)
    {
        if(!ClearFlightPath(from,to))return false;
        var space=GetWorld3D().DirectSpaceState;
        using var box=new BoxShape3D{Size=new(.94f,1.96f,from.DistanceTo(to)+.94f)};
        using var query=new PhysicsShapeQueryParameters3D{
            Shape=box,CollisionMask=1,Exclude=[body.GetRid()],
            Transform=new(Basis.LookingAt(Flat(to-from).Normalized(),Vector3.Up),
                (from+to)*.5f+Vector3.Up*1.05f)
        };
        var blocks=space.IntersectShape(query,1);
        if(blocks.Count>0)return false;
        for(int i=0;i<=5;i++)
        {
            var p=from.Lerp(to,i/5f);
            using var ray=PhysicsRayQueryParameters3D.Create(p+Vector3.Up*.2f,p-Vector3.Up*.2f,1,[body.GetRid()]);
            using var floor=space.IntersectRay(ray);
            if(floor.Count==0)return false;
        }
        return true;
    }

    // Only the ordinary first impact can call this, after its original
    // geometry was captured. Hits, banner breaks and clash replies stay stock.
    Vector3 StandardEchoAim(Foe f,Vector3 target)
    {
        if(!standardTurns || f.ContractKind!=7 || f.StandardPhase<2 || !StandardDuel(f) ||
            f.Broken || f.SecondBeat || f.Windup>0 || f.Warning!=null ||
            !target.IsEqualApprox(body.Position) || !Engaged(f) || ContractThreat(f,target))return target;

        var source=f.A.Pos;
        var first=Vector3.Forward.Rotated(Vector3.Up,f.ContractHeading);
        var offset=Flat(target-source);
        float gap=offset.Length();
        float side=offset.Dot(first.Cross(Vector3.Up));
        if(gap<4 || gap>f.Pattern.Reach || offset.Dot(first)<2.5f || Mathf.Abs(side)<=f.Pattern.Width ||
            !ClearFlightPath(source,target))return target;

        // Lead the side the player used in the middle third. Cut back
        // towards the first thrust in the final third. The player's current
        // body remains 1.1 m from the new axis, inside the 1.9 m half-width.
        bool lead=f.StandardPhase==2;
        float turn=Mathf.Sign(side)*(lead?1:-1);
        var forward=offset/gap;
        var lateral=forward.Cross(Vector3.Up);
        float sine=1.1f/gap;
        var dir=forward*Mathf.Sqrt(1-sine*sine)+lateral*(turn*sine);
        var end=source+dir*(f.Pattern.Depth*2-.5f);
        var escape=target-lateral*(turn*2.4f);
        var through=target+lateral*(turn*3.6f);
        if(!ClearFlightPath(source,end) || !ClearFlightPath(source,escape) ||
            !ClearFlightPath(source,through) || !StandardExit(target,escape) || !StandardExit(target,through))return target;
        bool Inside(Vector3 at)
        {
            var local=(at-source-dir*(f.Pattern.Depth-.5f)).Rotated(Vector3.Up,-Facing(dir));
            return f.Pattern.Contains(7,local.X,-local.Z,local.Y,false);
        }
        if(!Inside(target) || Inside(escape) || Inside(through))return target;
        f.StandardEcho=lead?"ECHO · TURN BACK":"ECHO · GO WIDE";
        return source+dir*gap;
    }
}
