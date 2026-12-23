using Godot;

namespace Adventure;

public partial class Expedition
{
    // Presentation only. A counter cut-in or exchange can translate the aim
    // and rotate the actual orbit substantially away from movement yaw.
    // Cull the foreground silhouette against the wall-resolved, placed orbit,
    // not against the player's movement axis.
    void UpdateOrbitVisibility(Foe foe,Vector3 aim)
    {
        var orbit=camera.Position-aim;
        var flatOrbit=Flat(orbit);
        float horizontal=flatOrbit.Length();
        bool blocksView=false;
        if(horizontal>.05f)
        {
            var axis=flatOrbit/horizontal;
            var offset=foe.A.Pos-aim;
            float behind=offset.Dot(axis);
            float gap=foe.Heavyweight?1.45f:.72f;
            blocksView=behind>.4f&&behind<horizontal+gap&&
                Mathf.Abs(offset.Dot(axis.Cross(Vector3.Up)))<gap&&
                Mathf.Abs(aim.Y+behind*orbit.Y/horizontal-foe.A.Pos.Y-
                    (foe.Heavyweight?2.8f:1.45f))<(foe.Heavyweight?2.85f:1.5f);
        }
        foe.A.Rig.VisualRoot.Visible=!blocksView;
        foe.A.Tag.Visible=!blocksView&&foe.Hp>0&&!(foe.IsRaid&&InRaid(body.Position));
    }
}
