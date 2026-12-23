using Godot;

namespace Adventure;

public partial class Expedition
{
    // QA art-direction option, deliberately not a new persisted preference.
    // True target, mouse yaw, Forward, actor pose and attacks are never written.
    bool lockCompositionEnabled=OS.GetCmdlineUserArgs().Contains("lock-composition");
    readonly record struct LockShotFrame(Vector3 Lead,float Yaw);

    LockShotFrame LockShot(Vector3 aim,float tilt,float priority)
    {
        if(!lockCompositionEnabled||!cinematic||duel||panel!=null||Participating||
            Online||OnlineBusy||j.OpeningActive||Traveling||guard||zoom<4f||
            focus is not {Hp:>0} f||f.IsRaid||f==allyFocus||Friendly(f)||
            !f.A.Rig.VisualRoot.IsVisibleInTree())return default;
        // A true local release gather and reveal keeps its ordinary centered
        // silhouette. Never steer the action camera during an imminent attack.
        float age=ReleaseAge-releaseRevealAt;
        if(Released&&releaseRevealPower>=0&&age>=0&&age<.87f)return default;
        var delta=f.A.Pos-body.Position;
        var flat=Flat(delta);
        float gap=flat.Length();
        if(gap<1.75f||gap>11f||Mathf.Abs(delta.Y)>1.7f||
            flat.Dot(Forward)<.87f*gap)return default;
        // Favor a stable 28-33 degree orbit with a slight forward
        // lead, not a new yaw lock or a visual cut. Fade under existing
        // cinematic owners and just outside this close fighting band.
        float blend=Mathf.SmoothStep(1.75f,3f,gap)*(1-Mathf.SmoothStep(8f,11f,gap))*
            (1-Mathf.SmoothStep(.6f,1.7f,Mathf.Abs(delta.Y)))*
            (1-Mathf.SmoothStep(.06f,.30f,priority));
        if(blend<.001f)return default;
        float angle=.56f*blend;
        Vector3 lead=flat.Normalized()*Mathf.Min(gap*.25f,1.15f)*blend;
        // Bounded environment checks only for an enabled, qualified lock.
        // If the desired shoulder sightline is constrained, return ordinary
        // framing; PlaceCombatCamera still owns the authoritative live ray.
        Vector3 shifted=aim+lead;
        float radius=zoom+bossView*3.1f;
        var desired=shifted+(-Forward.Rotated(Vector3.Up,angle)*Mathf.Cos(tilt)+
            Vector3.Up*Mathf.Sin(tilt))*radius;
        if(!LockShotClear(shifted,desired)||
            !LockShotClear(desired,FocusVisualAnchor(f)))return default;
        return new(lead,angle);
    }

    bool LockShotClear(Vector3 from,Vector3 to)
    {
        if(from.DistanceSquaredTo(to)<.001f)return true;
        using var ray=PhysicsRayQueryParameters3D.Create(from,to,1,[body.GetRid()]);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
        return hit.Count==0;
    }
}
