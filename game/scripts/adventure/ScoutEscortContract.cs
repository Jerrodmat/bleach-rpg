using Godot;
using BleachRpg.GodotGame.Audio;
using NVector3=System.Numerics.Vector3;

namespace Adventure;

public partial class Expedition
{
    bool contractEscort;
    ScoutEscortProgress? scoutEscort;
    Actor? escortActor;
    Node3D? escortRoot;
    readonly List<(int Side,int Leg,Node3D Mark)> escortMarks=[];
    string escortPause="";
    static Vector3 ScoutPoint(NVector3 p)=>new(p.X,p.Y,p.Z);
    static NVector3 ScoutPoint(Vector3 p)=>new(p.X,p.Y,p.Z);

    bool EscortHere=>scoutEscort is {Complete:false,Failed:false}&&escortActor!=null&&ContractActive&&
        !Online&&!OnlineBusy&&!PartyJoined&&body.Position.DistanceTo(escortActor.Pos)<ScoutEscortProgress.Interact&&
        ClearTownPath(body.Position,escortActor.Pos);
    bool ScoutEscortEnemy(Foe f)=>scoutEscort!=null&&contractEscort&&contractTier==ScoutEscortProgress.Tier&&
        contractStep==1&&contractDetour&&!Online&&!OnlineBusy&&!Guest&&f.ContractTier==contractTier&&f.ContractKind==11;

    string ScoutEscortPrompt()=>!EscortHere?"":scoutEscort!.Side==0?"E Choose a shelter route":
        scoutEscort.Holding?"E Scout · Follow":"E Scout · Wait";

    bool TryScoutEscortInteract()
    {
        if(!EscortHere||scoutEscort==null)return false;
        if(scoutEscort.Side!=0)
        {
            if(scoutEscort.ToggleHold())Notify(scoutEscort.Holding?"Scout holding here":"Scout following · Stay close");
            return true;
        }
        var page=Menu("The broken compass   /   Shelter lane",
            "The Pale Regent guards the crossing. Guide the scout left or right to three shelter markers. "+
            "Remain within 6.5 m on the ground. The scout waits at the red wave; break a spire to open its real safe gap, or draw the Regent away. Three hits force a retry. E orders the scout to wait or follow. The normal detour bounty is unchanged.");
        void Choose(int side)
        {
            Close();
            if(!EscortHere||scoutEscort==null||!scoutEscort.Choose(side))return;
            RefreshScoutArt();Notify("Scout following · Keep the marked route safe");
        }
        Button(page,"West shelter route",()=>Choose(-1));
        Button(page,"East shelter route",()=>Choose(1));
        Button(page,"Leave",Close);
        return true;
    }

    void ClearScoutEscort()
    {
        if(GodotObject.IsInstanceValid(escortRoot)){escortRoot!.Hide();escortRoot.QueueFree();}
        escortRoot=null;escortActor=null;scoutEscort=null;escortMarks.Clear();escortPause="";
    }

    void BuildScoutEscort(Vector3 center)
    {
        scoutEscort=new ScoutEscortProgress(ScoutPoint(center));
        escortRoot=new Node3D{Name="BrokenCompassEscort"};worldActors.AddChild(escortRoot);
        escortActor=new Actor(escortRoot,5,"Scout · E choose route",look:new Look(12,8,2,Pigment:2,Fabric:2,Accent:0,Mark:4));
        escortActor.Pos=ScoutPoint(scoutEscort.Position);
        escortActor.Rig.WeaponSocket.Hide();
        escortActor.Tag.VisibilityRangeBegin=0;escortActor.Tag.VisibilityRangeEnd=36;
        var moon=Glow(new Color("8be7ff"));var brass=Glow(new Color("ffd28c"));
        foreach(int side in new[]{-1,1})
        for(int leg=0;leg<ScoutEscortProgress.Legs;leg++)
        {
            var mark=new Node3D{Name=$"EscortLane{side}_{leg}",Position=ScoutPoint(scoutEscort.Point(side,leg))};
            escortRoot.AddChild(mark);escortMarks.Add((side,leg,mark));
            mark.AddChild(new MeshInstance3D{Mesh=new TorusMesh{InnerRadius=.76f,OuterRadius=.83f,Rings=24,RingSegments=6},
                MaterialOverride=leg==2?brass:moon,Position=Vector3.Up*.055f,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
            mark.AddChild(new MeshInstance3D{Mesh=new PrismMesh{Size=new(.16f,.33f,.14f)},
                MaterialOverride=leg==2?brass:moon,Position=Vector3.Up*.27f,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
            var caption=Actor.Label(mark,leg==2?"SHELTER":$"{(side<0?"WEST":"EAST")} · {leg+1}",1.7f,new Color("adf0ff"));
            caption.FontSize=26;caption.PixelSize=.0045f;caption.VisibilityRangeBegin=0;caption.VisibilityRangeEnd=24;
        }
        RefreshScoutArt();
    }

    bool ScoutThreat(Vector3 point)
    {
        foreach(var f in foes)
            if(ScoutEscortEnemy(f)&&f.Hp>0&&f.Windup>0&&ContractThreat(f,point)&&ClearTownPath(f.A.Pos,point)&&
                point.DistanceSquaredTo(mentorPos)>16&&!InsideRaid(point))return true;
        return false;
    }

    // Sight queries deliberately ignore <0.1m. Scout movement at 60Hz
    // is only 0.06m, so that shortcut would skip every actual movement
    // ray. Keep the original chest height/mask/body exclusion, but sweep
    // any nonzero physical step (including one that starts inside cover).
    bool ClearScoutStep(Vector3 from,Vector3 to)
    {
        if(duel||from==to)return true;
        using var ray=PhysicsRayQueryParameters3D.Create(from+Vector3.Up,to+Vector3.Up,1,[body.GetRid()]);
        ray.HitFromInside=true;
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
        return hit.Count==0;
    }

    // Called from the actual contract physics loop. Only the existing
    // committed warning may stop movement; its exact hit still resolves.
    void TickScoutEscort(float dt)
    {
        if(scoutEscort==null||escortActor==null||!scoutEscort.CanBeHit||panel!=null)return;
        Vector3 old=escortActor.Pos,next=ScoutPoint(scoutEscort.Candidate(dt));
        bool grounded=body.IsOnFloor()&&!InFlight&&!Flying&&!AirWalking;
        bool near=body.Position.DistanceTo(old)<=ScoutEscortProgress.Nearby;
        bool clear=ClearScoutStep(old,next)&&ClearTownPath(body.Position,old);
        bool threatened=ScoutThreat(old),safe=!threatened&&!ScoutThreat(next);
        escortPause=threatened?"Scout in wave · Break spire":scoutEscort.Holding?"Holding · E follow":
            !grounded||!near?"Stay close on the ground":!clear?"Path obstructed":
            !safe?"Wave ahead · Break spire or lure away":"Following";
        int before=scoutEscort.Arrived;
        bool moved=scoutEscort.Advance(dt,ScoutPoint(body.Position),grounded,clear,safe);
        if(moved)
        {
            escortActor.Pos=ScoutPoint(scoutEscort.Position);
            var step=escortActor.Pos-old;
            escortActor.Root.Rotation=Vector3.Up*Facing(step);
            escortActor.LocalMotion=Vector3.Forward*ScoutEscortProgress.Speed;
        }
        else escortActor.LocalMotion=Vector3.Zero;
        escortActor.Pose(time,dt,moved);
        if(before!=scoutEscort.Arrived)
        {
            Pulse(escortActor.Pos,.88f,cyan,.22f);
            audio.Play(AnimeSfxKind.KidoChime,1+.1f*scoutEscort.Arrived,-10);
            if(scoutEscort.Complete)Notify("Scout safe · Finish the Pale Regent to collect");
        }
        RefreshScoutArt();
    }

    void DamageScoutEscort()
    {
        if(scoutEscort==null||escortActor==null||!scoutEscort.Hit())return;
        Pulse(escortActor.Pos+Vector3.Up*.55f,1.15f,ember,.26f);
        audio.Play(AnimeSfxKind.HitImpact,.8f,-9);
        Notify(scoutEscort.Failed?"Scout driven back · Retry this wave":$"Scout hit · {scoutEscort.Integrity}/{ScoutEscortProgress.MaxIntegrity} protection");
        RefreshScoutArt();
    }

    string ScoutEscortStatus()=>scoutEscort==null?"":scoutEscort.Side==0?
        $"E Choose a shelter lane · {BearingTo(escortActor!.Pos)}":
        scoutEscort.Complete?"Scout safe · Defeat the Regent and collect":
        $"Scout {scoutEscort.Arrived}/{ScoutEscortProgress.Legs} shelters · {scoutEscort.Integrity}/{ScoutEscortProgress.MaxIntegrity} protection · {escortPause}" +
        $" · {BearingTo(body.Position.DistanceTo(escortActor!.Pos)>ScoutEscortProgress.Nearby?escortActor.Pos:ScoutPoint(scoutEscort.Next))}";

    void RefreshScoutArt()
    {
        if(scoutEscort==null||escortActor==null)return;
        foreach(var (side,leg,mark) in escortMarks)
            mark.Visible=scoutEscort.Side==0?leg==0:side==scoutEscort.Side&&(leg>=scoutEscort.Arrived||scoutEscort.Complete&&leg==ScoutEscortProgress.Legs-1);
        escortActor.Tag.Text=scoutEscort.Failed?"SCOUT · RETRY":scoutEscort.Complete?"SCOUT · SAFE":
            scoutEscort.Side==0?"Scout · E choose route":$"SCOUT · {scoutEscort.Integrity}/{ScoutEscortProgress.MaxIntegrity} · {escortPause}";
    }
}
