using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Actual solved visual foot coordinates, in the same VisualRoot model
    // space Plant uses. No reparenting, bone scales or controller offsets.
    readonly Vector3[] swordAirFootCarry=new Vector3[2];
    readonly float[] swordAirToeCarry=new float[2];
    bool swordAirCarry;

    void CaptureSwordAirCarry(bool aerial,bool counter)
    {
        // Capture only when an actual present airborne Soul Reaper has
        // a prior posed foot silhouette. The original air blend already
        // handles a grounded takeoff; don't carry a ground foot into it.
        swordAirCarry=race==1&&!beast&&aerial&&!counter&&InAir&&air>.55f;
        if(!swordAirCarry)return;
        for(int i=0;i<2;i++)
        {
            swordAirFootCarry[i]=feet[i].Position;
            swordAirToeCarry[i]=feet[i].Rotation.X;
        }
    }

    void ShapeSwordAirLeg(int index,float visualAge,float mix,ref Vector3 floating,
        out float toe,out float handoff)
    {
        float contact=attackBeat.Contact,recovery=attackBeat.Recovery;
        float t=Mathf.Clamp(visualAge,0,recovery),span=recovery-contact;
        int side=2*index-1;
        bool front=index==(StrikeStep==2?1:0);
        bool falling=StrikeStep==3;

        // Weight gathers as the sword draws back, then uncoils to exactly
        // the old contact silhouette. Counterbalance after the contact.
        // Both envelopes vanish at Contact and Recovery; these are sampled
        // from the existing StrikeTiming result (including contact holds).
        float gather=Ramp(t,contact*.06f,contact*.36f)*(1-Ramp(t,contact*.46f,contact));
        float follow=Ramp(t,contact,contact+span*.26f)*(1-Ramp(t,contact+span*.52f,recovery));
        Vector3 anticipate,brake;
        if(falling)
        {
            // The overhead plunge briefly folds both legs, then lengthens
            // into the old contact key. Rear knee catches the descent as
            // the torso completes the downward cut, not another ground step.
            anticipate=new(side*.016f,front?.115f:.17f,front?.09f:-.12f);
            brake=new(side*.025f,front?.115f:.205f,front?.07f:-.10f);
            toe=mix*(front?.15f*gather-.20f*follow:-.13f*gather+.34f*follow);
        }
        else
        {
            // Horizontal air cuts load the rear knee inward, then reach
            // the forward leg through the arc and let the rear countercurl.
            // Reverse cut mirrors which leg leads without swapping it
            // instantaneously at the accepted link.
            anticipate=new(side*.016f,front?.10f:.145f,front?.075f:-.115f);
            brake=new(side*.024f,front?-.15f:.19f,front?-.12f:-.15f);
            toe=mix*(front?.23f*gather-.32f*follow:-.18f*gather+.22f*follow);
        }
        floating+=mix*(anticipate*gather+brake*follow);

        // Before the new stripe of upper-body keys reaches contact, carry
        // the actual preceding pose into the new leg configuration.
        // Duration is visual only, ≤90ms and always ends before Contact.
        handoff=swordAirCarry?1-Ramp(t,0,Mathf.Min(.09f,contact*.80f)):0;
        if(handoff>0)floating=floating.Lerp(swordAirFootCarry[index],handoff);
    }
}
