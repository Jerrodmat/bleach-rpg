using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    public int TravelStyle;
    public bool FastTravel, OnWall, Flying;
    float glide, flightLean;
    public Vector3 LocalWallNormal;
    float travelBlend;
    int activeTravelStyle;
    bool tilted;

    // The capsule stays upright. Orient the visible skeleton to the actual
    // direction of motion along the face, including a straight vertical climb.
    void AlignToSurface(float dt, bool guarding)
    {
        if (!OnWall && !tilted && !Flying && glide==0) return;
        var root = Rig.VisualRoot;
        Quaternion facing = Quaternion.Identity;
        Vector3 anchor = Vector3.Zero;
        bool sailing = Flying && !Dashing && !guarding && Swing<=0 && attackAge>.30f;
        glide = Mathf.MoveToward(glide,sailing?1:0,dt*(sailing?6:14));
        flightLean = 0;
        if (OnWall && LocalWallNormal.LengthSquared() > .01f)
        {
            var normal = LocalWallNormal.Normalized();
            var along = (LocalMotion + Vector3.Up * VerticalSpeed).Slide(normal);
            if (along.LengthSquared() < .01f) along = Vector3.Up.Slide(normal);
            if (along.LengthSquared() > .01f)
            {
                facing = Basis.LookingAt(along.Normalized(),normal).GetRotationQuaternion();
                anchor = Vector3.Up * .82f - normal * .335f;
            }
        }
        else if (glide>0)
        {
            // Pivot at the chest. A diving rider folds forward, while the
            // trailing leg and counter-rotating head follow the line of travel.
            float pace = Mathf.SmoothStep(1,FastTravel?16:22,LocalMotion.Length());
            float dive = Mathf.Clamp(-VerticalSpeed/22,-1,1);
            flightLean = glide * ((FastTravel?1.01f:.61f)*pace+.36f*dive*pace);
            float bank = turn * pace * (TravelStyle==2?.7f:.46f) * glide;
            facing = Quaternion.FromEuler(new(-flightLean,0,bank));
            var pivot = Vector3.Up*.92f;
            anchor = pivot - facing*pivot;
        }
        float blend = Ease(dt, OnWall ? 21 : 26);
        root.Quaternion = root.Quaternion.Slerp(facing,blend).Normalized();
        root.Position = root.Position.Lerp(anchor,blend);
        tilted = OnWall || glide>0 || root.Position.LengthSquared() > .000001f;
        if (!tilted)
        {
            root.Quaternion = Quaternion.Identity;
            root.Position = Vector3.Zero;
        }
    }

    Gait TravelGait(float dt, bool moving, bool guarding)
    {
        var gait = RunningForm;
        AlignToSurface(dt,guarding);
        if (beast) return gait;
        if (travelBlend < .01f) activeTravelStyle = TravelStyle;
        bool active = FastTravel && (moving || OnWall) && !guarding && !Dashing &&
            activeTravelStyle == TravelStyle;
        travelBlend = Mathf.Lerp(travelBlend, active ? 1 : 0, Ease(dt,active ? 13 : 27));
        if (travelBlend < .001f) { travelBlend = 0; return gait; }
        // Preserve some of each origin's natural gait. Stride frequency
        // saturates so extreme velocities never produce a strobing run cycle.
        var form = activeTravelStyle switch
        {
            1 => new Gait(18.6f,.25f,.77f,.058f,.45f,.27f,.79f,gait.Breath),
            2 => new Gait(15.8f,.21f,.42f,.088f,.52f,.31f,.83f,gait.Breath),
            3 => new Gait(19.4f,.33f,.35f,.026f,.34f,.11f,.61f,gait.Breath),
            4 => new Gait(12.6f,.27f,.08f,.014f,.21f,.045f,.12f,gait.Breath),
            _ => new Gait(15.2f,.25f,.23f,.023f,.31f,.085f,.32f,gait.Breath)
        };
        float weight = .86f * travelBlend;
        float Blend(float a,float b) => Mathf.Lerp(a,b,weight);
        return new(Blend(gait.Frequency,form.Frequency),Blend(gait.Planted,form.Planted),
            Blend(gait.Pitch,form.Pitch),Blend(gait.Rise,form.Rise),Blend(gait.Heel,form.Heel),
            Blend(gait.Twist,form.Twist),Blend(gait.Swing,form.Swing),gait.Breath);
    }

    void TravelArms(float walk, ref Vector3 right, ref Vector3 left, out Vector2 bends)
    {
        bends = default;
        if (travelBlend == 0) return;
        Vector3 r,l;
        switch (activeTravelStyle)
        {
            case 1: // Predatory. Both hands trail behind a low, driving shoulder.
                r = new(-1.05f+.24f*walk,.12f,.61f);
                l = new(-1.05f-.24f*walk,-.12f,-.61f);
                bends = new(.19f,.19f);
                break;
            case 2: // Acrobatic. Open the outside arm as the torso banks.
                r = new(-.24f+.57f*walk,.11f,1.02f-.28f*turn);
                l = new(-.24f-.57f*walk,-.11f,-1.02f-.28f*turn);
                bends = new(.5f+.22f*walk,.5f-.22f*walk);
                break;
            case 3: // Disciplined. Compact opposing arm drives.
                r = new(-.15f+.63f*walk,.04f,.25f);
                l = new(-.15f-.63f*walk,-.04f,-.25f);
                bends = new(1.08f+.13f*walk,1.08f-.13f*walk);
                break;
            case 4: // Effortless. Let the hands rest close to the hips.
                r = new(-.28f+.06f*walk,.26f,.16f);
                l = new(-.28f-.06f*walk,-.26f,-.16f);
                bends = new(.27f,.27f);
                break;
            default: // Elegant. One open hand, the other near the waist.
                r = new(-.62f+.14f*walk,-.15f,.48f);
                l = new(.09f-.29f*walk,-.26f,-.27f);
                bends = new(.17f,.88f);
                break;
        }
        // Leave clearance for the sword, mask claws and the bow's upper limb.
        if (race is 1 or 5)
        {
            r.Z = Mathf.Max(.45f,r.Z);
            r.X = Mathf.Min(-.26f,r.X);
            bends.X = Mathf.Min(.28f,bends.X);
        }
        if (race == 2) r.Z = Mathf.Max(.49f,r.Z);
        if (race == 3) { r.Z = Mathf.Max(.64f,r.Z); l.Z = Mathf.Min(-.64f,l.Z); }
        right = right.Lerp(r,travelBlend);
        left = left.Lerp(l,travelBlend);
    }
}
