using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // A grounded evade's physical bearing comes from measured local motion,
    // not the camera, key pressed, or an assumed forward root orientation.
    // This never controls the body's displacement or invulnerability.
    bool groundEvadeTracking;
    Vector3 groundEvadeDirection;
    int groundEvadeLead;
    float groundEvadeWeight;

    void BeginGroundEvadeGesture(Defense action)
    {
        groundEvadeTracking=action==Defense.Evade&&!beast&&!InAir&&!OnWall&&air<.08f;
        groundEvadeDirection=Vector3.Zero;
        groundEvadeWeight=0;
    }

    void UpdateGroundEvadeGesture(float dt)
    {
        groundEvadeWeight=0;
        if(defense!=Defense.Evade||InAir||OnWall||air>.08f)
        {
            groundEvadeTracking=false;
            return;
        }
        if(!groundEvadeTracking)return;
        if(Dashing)
        {
            var heading=new Vector3(LocalMotion.X,0,LocalMotion.Z);
            if(heading.LengthSquared()>.25f)
            {
                heading=heading.Normalized();
                if(groundEvadeDirection==Vector3.Zero)
                {
                    groundEvadeDirection=heading;
                    // Choose the outside support foot once. A locked orbit
                    // or steered Hirenkyaku can change bearing during the
                    // dash without swapping knees abruptly at mid-stride.
                    groundEvadeLead=Mathf.Abs(heading.X)>.28f
                        ?(heading.X>0?1:0):(heading.Z>0?1:0);
                }
                else if(heading.Dot(groundEvadeDirection)>.2f)
                    groundEvadeDirection=groundEvadeDirection.Lerp(heading,Ease(dt,20)).Normalized();
            }
        }
        if(groundEvadeDirection==Vector3.Zero)return; // pinned against a wall
        // Leave the original forward leap pose intact, and preserve the
        // existing authored defense exit. The catch can persist briefly
        // past Footwork.Duration, but any new action cancels it immediately.
        float sideBack=Ramp(Mathf.Max(Mathf.Abs(groundEvadeDirection.X),
            groundEvadeDirection.Z),.25f,.6f);
        groundEvadeWeight=sideBack*Ramp(defenseAge,0,.052f)*(1-Ramp(defenseAge,.16f,.275f));
    }

    void ShapeGroundEvadeLeg(int index,float sole,ref Vector3 target,out float toe)
    {
        bool lead=index==groundEvadeLead;
        int side=2*index-1;
        float chamber=Ramp(defenseAge,.015f,.07f)*(1-Ramp(defenseAge,.10f,.19f));
        float catchWeight=Ramp(defenseAge,.05f,.13f);
        // Reach out along actual displacement with the outside foot, then
        // catch on that sole. Trail with a compressed springing knee rather
        // than locking both feet into a forward/backward scissor in air.
        float span=lead?Mathf.Lerp(.24f,.37f,catchWeight):-.20f;
        float lift=lead?.055f*chamber*(1-catchWeight):.15f*chamber;
        var plant=new Vector3(side*.15f,sole+lift,0)+groundEvadeDirection*span;
        target=target.Lerp(plant,groundEvadeWeight);
        toe=groundEvadeWeight*(lead?-.10f:-.34f)*chamber*(lead?1-catchWeight:1);
    }
}
