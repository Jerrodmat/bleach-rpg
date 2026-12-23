using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    readonly List<Node3D> rimeFlowers=[];
    Vector3? rimeOriginalScale;
    float rimeJointOpen;
    internal void RefreshRimeJoints()
    {
        if(Visual.IsRimeComplete)MoveCanonStageParts(rimeJointOpen);
    }

    // The ordinary default stays cosmetic and never drops flowers. On the
    // selected completion path these nodes track the pre-completion Bankai
    // presentation clock; readiness is owned exclusively by ReleaseState.
    void UpdateRimeFlowers()
    {
        if(!Visual.IsRimePath || Visual.IsRimeComplete)return;
        int visible=ReleaseState.RimeFlowersAtAge(clock);
        for(int i=0;i<rimeFlowers.Count;i++)
            if(GodotObject.IsInstanceValid(rimeFlowers[i]))
                rimeFlowers[i].Visible=i<visible;
    }

    void GrowRimeStature()
    {
        if(rimeOriginalScale.HasValue)return;
        var rig=actor.Rig.VisualRoot;
        rimeOriginalScale=rig.Scale;
        // Uniform scaling about the rig's ground origin keeps the animated
        // wrist and all skeletal joints together. Never scale Actor.Root,
        // the CharacterBody or collision. Original avatar proportions remain.
        rig.Scale=rimeOriginalScale.Value*1.10f;
    }

    void RestoreRimeStature()
    {
        if(rimeOriginalScale is not {} original)return;
        if(GodotObject.IsInstanceValid(actor.Rig.VisualRoot))
            actor.Rig.VisualRoot.Scale=original;
        rimeOriginalScale=null;
    }

    // Original compact mature-inspired ice armor. The canonical complete
    // Bankai changes physique; these shapes adapt that idea to a custom
    // avatar rather than reproducing a specific manga panel or copied model.
    void CompleteDaiguren(Forge sword,Color deep,Color ice,Color frost)
    {
        GrowRimeStature();
        var blue=new Color("355d87");
        var white=new Color("ecf7fa");

        // Retain the existing sealed sword trace and actual hand socket.
        // Ice ridge flows up the blade but leaves the lower grip unobstructed.
        CanonGrip(sword,.27f,new Color("20394c"),ice);
        sword.Stroke(new(0,.16f,0),new(0,.63f,0),.063f,.079f,deep,ice,Vector3.Right);
        sword.Stroke(new(0,.63f,0),new(0,1.25f,.035f),.079f,.049f,ice,frost,Vector3.Right);
        sword.Stroke(new(0,1.25f,.035f),new(0,1.55f,.10f),.049f,0,ice,frost,Vector3.Right);
        foreach(int side in new[]{-1,1})
        {
            var hilt=new Vector3(.09f*side,.19f,0);
            var ridge=new Vector3(.17f*side,.37f,.015f);
            sword.Stroke(hilt,ridge,.05f,.073f,deep,ice);
            sword.Stroke(ridge,new(.054f*side,.68f,.035f),.073f,0,ice,frost);
        }

        for(int side=0;side<2;side++)
        {
            int sign=2*side-1;
            // Armor lives in the actual arm's scaled joint space. Stop before
            // the palm so the default two-handed JoinGrip solver remains valid.
            var arm=new Forge();
            var upper=new Vector3(.035f*sign,-.015f,.018f);
            var wrist=new Vector3(.032f*sign,-.176f,-.043f);
            arm.Stroke(upper,new(.077f*sign,-.075f,.034f),.102f,.135f,blue,ice);
            arm.Stroke(new(.077f*sign,-.075f,.034f),wrist,.135f,.080f,ice,white);
            arm.Stroke(new(.08f*sign,-.082f,.117f),wrist+Vector3.Back*.07f,.032f,0,white,frost);
            arm.Stroke(upper,new(.185f*sign,-.049f,.057f),.049f,0,ice,frost);
            CanonMountedPart(arm,actor.RimeElbow(side),$"Canon_CompleteDaiguren_Gauntlet_{side}");

            // Scale is inherited from the real animated knee. Open ankle
            // and foot are left free, so IK and floor contacts are unchanged.
            var shin=new Forge();
            var knee=new Vector3(.018f*sign,-.026f,.020f);
            var ridge=new Vector3(.035f*sign,-.105f,-.04f);
            var ankle=new Vector3(.018f*sign,-.23f,-.025f);
            shin.Stroke(knee,ridge,.099f,.127f,blue,ice);
            shin.Stroke(ridge,ankle,.127f,.068f,ice,white);
            shin.Stroke(ridge+Vector3.Forward*.092f,ankle+Vector3.Forward*.048f,.031f,0,white,frost);
            CanonMountedPart(shin,actor.RimeKnee(side),$"Canon_CompleteDaiguren_Shin_{side}");

            // Compact, upward shoulder blades rather than the broad ice
            // wings of ordinary Daiguren; preserve a human silhouette.
            var mantle=new Forge();
            var basePoint=new Vector3(.010f*sign,-.065f,.075f);
            var mid=new Vector3(.125f*sign,.048f,.095f);
            var tip=new Vector3(.205f*sign,.20f,.14f);
            mantle.Stroke(basePoint,mid,.12f,.16f,blue,ice);
            mantle.Stroke(mid,tip,.16f,0,ice,white);
            mantle.Stroke(mid+Vector3.Back*.055f,tip,.035f,0,frost,frost);
            mantle.Stroke(basePoint,new(.155f*sign,-.14f,.12f),.085f,0,ice,white);
            CanonMountedPart(mantle,side==0?actor.Rig.LeftArmPivot:actor.Rig.RightArmPivot,
                $"Canon_CompleteDaiguren_Shoulder_{side}");
        }
        var crest=new Forge();
        foreach(int side in new[]{-1,1})
        {
            var root=new Vector3(.20f*side,.06f,.16f);
            var middle=new Vector3(.29f*side,.27f,.21f);
            var tip=new Vector3(.17f*side,.49f,.24f);
            crest.Stroke(root,middle,.087f,.12f,blue,ice);
            crest.Stroke(middle,tip,.12f,0,ice,frost);
            crest.Stroke(middle+Vector3.Back*.053f,tip,.028f,0,frost,frost);
        }
        CanonMountedPart(crest,actor.Rig.UpperBodyPivot,"Canon_CompleteDaiguren_Mantle");
    }
}
