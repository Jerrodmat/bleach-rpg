using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // Original stage-specific visual geometry. These meshes live under the
    // same disposable weapon/root nodes as the rest of ReleaseRegalia.
    // No colliders, target extents, combat clocks, or release fields.
    Node3D SecondaryAttach(Forge forge,string name,Vector3 position,MotionKind motion,int side=1)
    {
        var part=forge.Mount(root);
        part.Name=name;
        ornaments.Add((part,position,motion,side));
        return part;
    }

    void IronRegentCanon(Forge sword)
    {
        var iron=new Color("252630");
        var slate=new Color("626776");
        var steel=new Color("b6c1cd");
        var cord=new Color("a63b38");
        var brightCord=new Color("eb7d59");
        var brass=new Color("cba87a");

        // Tenken retains a sword in the wielder's hand. A second, larger
        // warrior arm and sword follow the existing animated weapon socket.
        sword.Stroke(Vector3.Down*.29f,Vector3.Up*.15f,.043f,.046f,iron,slate,Vector3.Right);
        for(int i=0;i<5;i++)
            sword.Arc(Vector3.Up*(.10f-.067f*i),Vector3.Right*.047f,Vector3.Back*.046f,.009f,cord,count:10);
        sword.Stroke(new(0,.13f,-.125f),new(0,.15f,.125f),.039f,.033f,iron,brass,Vector3.Right);
        sword.Stroke(new(0,.14f,0),new(0,1.16f,.035f),.062f,.052f,slate,steel,Vector3.Right);
        sword.Stroke(new(0,1.16f,.035f),new(0,1.55f,.12f),.052f,0,slate,steel,Vector3.Right);

        // A single mesh keeps the huge sword and its armored hand together
        // as the player swings. The arm is offset from the normal blade,
        // deliberately a stylized partial manifestation, not a second hitbox.
        var hand=new Forge();
        float k=Peak?1.30f:1f;
        Vector3 V(float x,float y,float z=0)=>new(x*k,y*k,z*k);
        // The cropped shoulder/forearm enters from the outer side.
        hand.Stroke(V(.89f,-.67f,.14f),V(.56f,-.35f,.07f),.20f*k,.16f*k,iron,slate,Vector3.Back);
        hand.Stroke(V(.56f,-.35f,.07f),V(.53f,-.03f,.04f),.16f*k,.19f*k,iron,slate,Vector3.Back);
        for(int i=0;i<3;i++)
        {
            float y=-.31f+i*.10f;
            hand.Stroke(V(.38f,y,.10f),V(.69f,y+.04f,.10f),.055f*k,.038f*k,slate,brass);
        }
        hand.Stroke(V(.53f,-.15f,.04f),V(.60f,.15f,.02f),.185f*k,.13f*k,iron,slate);
        for(int i=0;i<4;i++)
        {
            float y=-.10f+i*.074f;
            hand.Stroke(V(.63f,y,.14f),V(.42f,y+.03f,.17f),.043f*k,.039f*k,slate,brass);
        }
        hand.Stroke(V(.53f,-.37f,0),V(.53f,.30f,0),.057f*k,.057f*k,iron,cord,Vector3.Right);
        hand.Stroke(V(.53f,.25f,-.21f),V(.53f,.25f,.21f),.062f*k,.050f*k,iron,brass,Vector3.Right);
        hand.Stroke(V(.53f,.31f,0),V(.53f,1.47f,.02f),.106f*k,.087f*k,slate,steel,Vector3.Right);
        hand.Stroke(V(.53f,1.47f,.02f),V(.53f,1.86f,.17f),.087f*k,0,slate,steel,Vector3.Right);
        hand.Stroke(V(.53f,.36f,.073f),V(.53f,1.48f,.083f),.021f*k,.016f*k,steel,steel,Vector3.Right);
        var giantArm=hand.Mount(weapon);
        giantArm.Name=Peak?"Canon_Kokujo_SwordArm":"Canon_Tenken_GiantSwordArm";

        if(!Peak)return;

        // Kokujo Tengen Myo'o: the recognizable armored giant form. This
        // is a cropped upper-body avatar offset to the chase-camera side,
        // not the later unarmored Dangai Joue and not a separate combatant.
        var avatar=new Forge();
        // Segmented chest silhouette and lamellar skirt.
        avatar.Stroke(new(0,.26f,0),new(0,.67f,0),.38f,.43f,iron,slate);
        avatar.Stroke(new(0,.67f,0),new(0,1.07f,0),.43f,.58f,iron,slate);
        avatar.Stroke(new(0,1.07f,0),new(0,1.36f,0),.58f,.32f,iron,slate);
        for(int i=0;i<5;i++)
        {
            float y=.25f+i*.115f;
            float w=.39f+.027f*i;
            avatar.Stroke(new(-w,y,.05f),new(w,y,.05f),.052f,.052f,slate,brass);
            avatar.Stroke(new(-w,y+.035f,.105f),new(w,y+.035f,.105f),.014f,.014f,cord,brightCord);
        }
        foreach(int side in new[]{-1,1})
        {
            var shoulder=new Vector3(.42f*side,1.23f,.06f);
            var outer=new Vector3(.74f*side,1.18f,.13f);
            avatar.Stroke(shoulder,outer,.18f,.24f,iron,slate);
            avatar.Stroke(outer,new(.83f*side,.85f,.17f),.24f,.16f,iron,brass);
            for(int i=0;i<3;i++)
                avatar.Stroke(shoulder+Vector3.Down*(.09f*i),
                    outer+Vector3.Down*(.15f*i)+new Vector3(.035f*side,0,.04f),
                    .055f,.065f,slate,brass);
            // Red lacing describes the armor rather than a halo.
            avatar.Stroke(new(.29f*side,1.20f,.15f),new(.49f*side,.80f,.19f),.039f,.031f,cord,brightCord);
            avatar.Stroke(new(.49f*side,.80f,.19f),new(.23f*side,.49f,.17f),.031f,.025f,cord,brightCord);
        }
        // High dark helmet, brow opening and contrasting vermilion mask.
        avatar.Stroke(new(0,1.33f,0),new(0,1.63f,0),.16f,.25f,iron,slate);
        avatar.Stroke(new(0,1.63f,0),new(0,1.91f,0),.25f,.10f,iron,slate);
        avatar.Stroke(new(-.27f,1.67f,-.10f),new(.27f,1.67f,-.10f),.077f,.077f,slate,brass);
        avatar.Stroke(new(0,1.35f,-.14f),new(0,1.59f,-.15f),.10f,.13f,cord,brightCord);
        avatar.Stroke(new(-.12f,1.62f,-.17f),new(-.032f,1.59f,-.17f),.022f,.016f,iron,brass);
        avatar.Stroke(new(.032f,1.59f,-.17f),new(.12f,1.62f,-.17f),.016f,.022f,iron,brass);
        avatar.Stroke(new(-.21f,1.64f,.12f),new(.21f,1.64f,.12f),.023f,.023f,cord,brightCord);
        foreach(int side in new[]{-1,1})
        {
            avatar.Stroke(new(.16f*side,1.78f,.035f),new(.34f*side,1.96f,.03f),.095f,.065f,brass,steel);
            avatar.Stroke(new(.34f*side,1.96f,.03f),new(.41f*side,2.12f,.01f),.065f,0,brass,steel);
        }
        // Backward offset, so this spectacle never changes the actor's
        // transform or the location of the player's strike trace.
        SecondaryAttach(avatar,"Canon_Kokujo_ArmoredAvatar",new(1.03f,.77f,.43f),MotionKind.Rise);
    }

    static void RimeCrownWingRidges(Forge wing,int side,Vector3 elbow,Vector3 wrist,
        Color deep,Color ice,Color frost)
    {
        // Existing Bankai wings remain the structural main silhouette.
        // Three broad, joined crystals sharpen the leading edge and tie the
        // pale feathers together; no independent moving pieces or extra fans.
        var leading=wrist+new Vector3(1.12f*side,.58f,.31f);
        var ridge=elbow.Lerp(wrist,.72f);
        wing.Stroke(elbow,ridge,.082f,.19f,deep,ice);
        wing.Stroke(ridge,leading,.19f,0,ice,frost);
        wing.Stroke(ridge+new Vector3(0,.14f,.04f),leading,.055f,0,frost,frost);
        for(int i=0;i<2;i++)
        {
            var heel=elbow.Lerp(wrist,.27f+.30f*i);
            var tip=heel+new Vector3(side*(.54f+.12f*i),.31f,.12f);
            wing.Stroke(heel,heel.Lerp(tip,.58f),.045f,.125f,deep,ice);
            wing.Stroke(heel.Lerp(tip,.58f),tip,.125f,0,ice,frost);
        }
    }

    static void RimeCrownTailFluke(Forge tail,Vector3 end,Color deep,Color ice,Color frost)
    {
        // The existing articulated tail now ends in a symmetrical crystal
        // fluke. Broad edges distinguish it from a generic energy ribbon.
        var stem=end+new Vector3(0,.15f,.18f);
        tail.Stroke(end,stem,.084f,.135f,deep,ice,Vector3.Up);
        foreach(int side in new[]{-1,1})
            BladeIceSpar(tail,stem,stem+new Vector3(.29f*side,.20f,.31f),.12f,deep,ice,frost);
        BladeIceSpar(tail,stem,stem+new Vector3(0,.27f,.40f),.12f,deep,ice,frost);
    }

    void RimeCrownPetalCrest()
    {
        // Three distinct four-petalled violet frost flowers are a cosmetic
        // emblem of the ordinary Daiguren release. They do NOT consume an
        // age gate, disappear on a timer, grant adulthood, or change stage.
        var purple=new Color("724abe");
        var lilac=new Color("c6a8ff");
        var blue=new Color("423776");
        var frost=new Color("e2fcff");
        for(int bloom=0;bloom<3;bloom++)
        {
            var flower=new Forge();
            float radius=bloom==1?.27f:.215f;
            for(int petal=0;petal<4;petal++)
            {
                float angle=Mathf.Tau*petal/4+(bloom==1?Mathf.Pi/4:0);
                var ray=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
                var mid=ray*radius*.53f+Vector3.Back*.04f;
                var tip=ray*radius+Vector3.Back*.018f;
                flower.Stroke(ray*.032f,mid,.025f,radius*.36f,blue,purple);
                flower.Stroke(mid,tip,radius*.36f,0,purple,lilac);
                flower.Stroke(mid+Vector3.Back*.027f,tip,.015f,0,lilac,frost);
            }
            flower.Arc(default,Vector3.Right*.043f,Vector3.Up*.043f,.015f,frost,count:10);
            float x=(bloom-1)*.56f;
            var part=SecondaryAttach(flower,$"Canon_Daiguren_FrostFlower_{bloom+1}",
                new(x,bloom==1?2.63f:2.44f,.66f),MotionKind.Float,bloom==0?-1:1);
            if(Visual.IsRimePath)rimeFlowers.Add(part);
        }
    }
}
