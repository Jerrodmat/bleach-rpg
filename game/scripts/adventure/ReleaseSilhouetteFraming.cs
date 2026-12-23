using Godot;
using System;

namespace Adventure;

internal sealed partial class Actor
{
    // Actual solved rig anchors, not a fictional second humanoid. Used only
    // when an enabled giant-release camera event is active and otherwise safe.
    internal int ReleaseSilhouetteAnchors(Span<Vector3> points)
    {
        points[0]=feet[0].GlobalPosition;
        points[1]=feet[1].GlobalPosition;
        points[2]=head.GlobalPosition;
        points[3]=head.ToGlobal(Vector3.Up*.22f);
        points[4]=Rig.UpperBodyPivot.GlobalPosition;
        points[5]=Rig.WeaponSocket.GlobalPosition;
        return 6;
    }
}

internal sealed partial class ReleaseRegalia
{
    // Capture real, explicitly owned solid geometry during accepted V.
    // Exclude the shader aura lattice, particles, scenery and attack trails.
    // At most 12 references; no recursive scene walk during a frame.
    internal MeshInstance3D[] ReleaseSilhouetteMeshes()
    {
        if(Ending)return [];
        List<MeshInstance3D> parts=[];
        void Add(MeshInstance3D? part)
        {
            if(parts.Count<12&&GodotObject.IsInstanceValid(part)&&part!.Mesh!=null&&!part.IsQueuedForDeletion())parts.Add(part);
        }
        void Children(Node3D parent)
        {
            foreach(var n in parent.GetChildren())if(n is MeshInstance3D part)Add(part);
        }
        switch(Visual.Equipped?.Name)
        {
            case "Rime Crown" when Visual.Bankai&&!Visual.IsRimeComplete:
                foreach(var n in root.GetChildren())
                    if(n is MeshInstance3D m&&m.Name.ToString() is "Canon_Daiguren_LeftWing" or
                        "Canon_Daiguren_RightWing" or "Canon_Daiguren_Tail" or "Canon_Daiguren_DragonHead")Add(m);
                break;
            case "Red Loom" when Visual.Bankai&&benihime is {} avatar:
                Add(avatar.Body);Children(avatar.LeftSleeve);Children(avatar.RightSleeve);
                Children(avatar.LeftPalm);Children(avatar.RightPalm);
                break;
            case "White Barrel" when Visual.Vollstandig:
                foreach(var p in jillielParts)Add(p.Part);
                break;
            case "Giant Heart" when Visual.Vollstandig:
                foreach(var p in gerardParts)Add(p.Mesh);
                break;
            default:return [];
        }
        // Preserve the actual held blade or bow within the same frame.
        if(parts.Count>0)Children(weapon);
        return parts.ToArray();
    }

    internal int ReleaseSilhouettePoints(MeshInstance3D[] parts,Span<Vector3> points)
    {
        int count=actor.ReleaseSilhouetteAnchors(points);
        foreach(var m in parts)
        {
            if(!GodotObject.IsInstanceValid(m)||m.IsQueuedForDeletion()||
                !m.IsVisibleInTree()||m.Mesh is not {} mesh)continue;
            var b=mesh.GetAabb();
            var xform=m.GlobalTransform;
            for(int k=0;k<8;k++)
            {
                var point=b.Position+new Vector3((k&1)==0?0:b.Size.X,(k&2)==0?0:b.Size.Y,(k&4)==0?0:b.Size.Z);
                var world=xform*point;
                if(world.IsFinite())points[count++]=world;
            }
        }
        return count;
    }
}

public partial class Expedition
{
    bool releaseSilhouetteEnabled=OS.GetCmdlineUserArgs().Contains("release-silhouette-framing");
    ReleaseRegalia? releaseSilhouetteOwner;
    MeshInstance3D[]? releaseSilhouetteMeshes;
    Vector3 releaseSilhouetteLead;
    float releaseSilhouetteExtra;

    void ClearReleaseSilhouetteFraming()
    {
        releaseSilhouetteOwner=null;releaseSilhouetteMeshes=null;
        releaseSilhouetteLead=Vector3.Zero;releaseSilhouetteExtra=0;
    }

    void ArmReleaseSilhouetteFraming()
    {
        ClearReleaseSilhouetteFraming();
        if(!releaseSilhouetteEnabled||!cinematic||!Released||player.RegaliaFx is not {} owner||
            !ReleaseSilhouetteQuiet())return;
        var parts=owner.ReleaseSilhouetteMeshes();
        if(parts.Length<2)return;
        releaseSilhouetteOwner=owner;releaseSilhouetteMeshes=parts;
    }

    bool ReleaseSilhouetteQuiet()
    {
        if(!cinematic||duel||Online||OnlineBusy||PartyJoined||PartyMembers.Count>1||
            panel!=null||Participating||j.OpeningActive||guard||recovery>0||pending!=null||
            dodge>0||Flying||Traveling||WallRunning||AirWalking||player.LocalMotion.LengthSquared()>.04f||
            Flat(body.Velocity).LengthSquared()>.04f||Mathf.Abs(body.Velocity.Y)>.4f||
            MovementInput().LengthSquared()>.01f||
            time<impactAt+.24f||time<defendedAt+.46f||time<counterAt+.51f||
            kick>.001f||warningCameraWeight>.03f)return false;
        if(inDojo)return !dojoDuel;
        if(focus!=null||MovementCombat)return false;
        // An actual nearby/engaged foe or committed warning keeps ordinary
        // battle framing. Never use the reveal camera to hide counterplay.
        foreach(var f in foes)
        {
            if(f.Hp<=0||Friendly(f))continue;
            if(Engaged(f)||f.A.Pos.DistanceSquaredTo(body.Position)<144||
                f.Windup>0&&InsideAttack(f))return false;
        }
        return true;
    }

    static float ReleaseSilhouetteRadius(ReadOnlySpan<Vector3> points,Vector3 aim,Vector3 back,
        Vector3 right,Vector3 up,float tanX,float tanY,float screen)
    {
        float needed=0;
        foreach(var p in points)
        {
            var q=p-aim;
            float depth=q.Dot(back);
            needed=Mathf.Max(needed,depth+Mathf.Max(Mathf.Abs(q.Dot(right))/(tanX*screen),
                Mathf.Abs(q.Dot(up))/(tanY*screen)));
            needed=Mathf.Max(needed,depth+.08f);
        }
        return needed;
    }

    // Called after the original camera candidate is fully computed and
    // immediately before the original, authoritative collision arm. We
    // never rewrite yaw/Forward, tilt, FOV, zoom, root or combat authority.
    void FrameReleaseSilhouette(ref Vector3 aim,ref Vector3 end,float dt)
    {
        if(releaseSilhouetteOwner==null)return;
        var owner=releaseSilhouetteOwner;
        if(!releaseSilhouetteEnabled||!Released||!ReferenceEquals(owner,player.RegaliaFx)||
            owner.Ending||releaseRevealPower<0||!ReleaseSilhouetteQuiet()||releaseSilhouetteMeshes==null||
            dt<=0||!float.IsFinite(dt)||owner.RevealAge>=.87f)
        {
            ClearReleaseSilhouetteFraming();return;
        }
        float age=owner.RevealAge;
        if(age<=.13f)return;
        var axis=end-aim;
        float oldDistance=axis.Length();
        Vector2 size=camera.GetViewport().GetVisibleRect().Size;
        if(oldDistance<.1f||size.X<2||size.Y<2)return;
        var back=axis/oldDistance;
        var right=Vector3.Up.Cross(back).Normalized();
        var up=back.Cross(right).Normalized();
        if(right.LengthSquared()<.5f||up.LengthSquared()<.5f)return;
        float aspect=size.X/size.Y,t=Mathf.Tan(Mathf.DegToRad(camera.Fov*.5f));
        float tx=camera.KeepAspect==Camera3D.KeepAspectEnum.Height?t*aspect:t;
        float ty=camera.KeepAspect==Camera3D.KeepAspectEnum.Height?t:t/aspect;
        if(tx<.01f||ty<.01f||!float.IsFinite(tx+ty))return;
        Span<Vector3> points=stackalloc Vector3[102];
        int count=owner.ReleaseSilhouettePoints(releaseSilhouetteMeshes,points);
        if(count<=6)return;
        var posed=points[..count];
        float clip=ReleaseSilhouetteRadius(posed,aim,back,right,up,tx,ty,1)-oldDistance;
        // No framing change when the baseline is already inside the visible
        // viewport. The practical candidate is earned by actual crop.
        float weight=Mathf.SmoothStep(0,.26f,clip)*Mathf.SmoothStep(.13f,.25f,age)*
            (1-Mathf.SmoothStep(.54f,.87f,age));
        Vector3 wantedLead=Vector3.Zero;
        float wantedExtra=0;
        if(weight>.001f)
        {
            Vector2 lo=new(float.PositiveInfinity,float.PositiveInfinity);
            Vector2 hi=new(float.NegativeInfinity,float.NegativeInfinity);
            foreach(var point in posed)
            {
                var q=point-aim;
                var v=new Vector2(q.Dot(right),q.Dot(up));
                lo=lo.Min(v);hi=hi.Max(v);
            }
            var center=(lo+hi)*.5f;
            wantedLead=(right*center.X+up*center.Y).LimitLength(.55f)*weight;
            // Fit a conservative 78% frame; cap both camera motion and range.
            float need=ReleaseSilhouetteRadius(posed,aim+wantedLead,back,right,up,tx,ty,.78f);
            wantedExtra=Mathf.Clamp(need-oldDistance,0,2.4f)*weight;
        }
        // The same dt bound as the existing collision return. No instant
        // outward zoom, and ordinary camera resumes exactly after the reveal.
        float step=Mathf.Min(dt,.10f);
        releaseSilhouetteLead=releaseSilhouetteLead.MoveToward(wantedLead,6f*step);
        releaseSilhouetteExtra=Mathf.MoveToward(releaseSilhouetteExtra,wantedExtra,18f*step);
        if(releaseSilhouetteExtra<.0001f&&releaseSilhouetteLead.LengthSquared()<.0000001f)return;
        var shifted=aim+releaseSilhouetteLead;
        var desired=shifted+back*(oldDistance+releaseSilhouetteExtra);
        // Both the center shift and full proposed arm must be clear. In
        // a wall/occluder case retain the EXACT ordinary camera candidate;
        // its own PlaceCombatCamera ray is still run afterwards.
        if(!LockShotClear(aim,shifted)||!LockShotClear(shifted,desired))
        {
            ClearReleaseSilhouetteFraming();return;
        }
        aim=shifted;end=desired;
    }
}
