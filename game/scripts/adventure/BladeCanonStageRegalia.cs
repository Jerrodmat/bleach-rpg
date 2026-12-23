using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // Original cosmetic geometry for the existing, explicitly selected
    // Shikai/Bankai pair. Follow animated visual joints while keeping all
    // meshes owned by the disposable manifestation root, not the actor rig.
    readonly List<(Node3D Part,Node3D Joint)> canonStageParts=[];

    void CanonMountedPart(Forge forge,Node3D joint,string partName)
    {
        var part=forge.Mount(root);
        part.Name=partName;
        canonStageParts.Add((part,joint));
    }

    void MoveCanonStageParts(float open)
    {
        foreach(var (part,joint) in canonStageParts)
        {
            if(!GodotObject.IsInstanceValid(part) || !GodotObject.IsInstanceValid(joint))continue;
            // Build from the live joint transform every time. Never parent
            // anything to a collision body or change root/weapon transforms.
            part.GlobalTransform=joint.GlobalTransform *
                new Transform3D(Basis.Identity.Scaled(Vector3.One*Mathf.Max(.001f,open)),Vector3.Zero);
        }
    }

    static void CanonGrip(Forge sword,float reach,Color dark,Color wrap)
    {
        sword.Stroke(Vector3.Down*reach,Vector3.Up*.15f,.045f,.049f,dark,dark.Lightened(.21f),Vector3.Right);
        for(int i=0;i<5;i++)
            sword.Arc(Vector3.Up*(.09f-i*reach*.19f),Vector3.Right*.051f,Vector3.Back*.050f,.010f,wrap,count:10);
        sword.Stroke(new(0,.13f,-.115f),new(0,.15f,.115f),.034f,.027f,dark,wrap,Vector3.Right);
    }

    void SpineWhipShikai(Forge sword)
    {
        // Zabimaru: visible separated saw sections and short living chain.
        // The shape follows the existing weapon socket; it is not a hitbox.
        var dark=new Color("272831");
        var steel=new Color("64707a");
        var pale=new Color("ede4d3");
        var red=new Color("83383a");
        CanonGrip(sword,.30f,dark,red);
        for(int i=0;i<7;i++)
        {
            float t=i/6f, y=.17f+i*.175f, z=.40f*t*t;
            var a=new Vector3(0,y,z);
            var b=new Vector3(0,y+.115f,z+.022f+.033f*t);
            var c=new Vector3(0,y+.154f,z+.105f);
            sword.Stroke(a,b,.085f-.023f*t,.101f-.034f*t,dark,steel,Vector3.Right);
            sword.Stroke(b,c,.101f-.034f*t,0,steel,pale,Vector3.Right);
            sword.Stroke(a+new Vector3(0,.025f,-.043f),b+new Vector3(0,0,-.074f),
                .022f,.018f,pale,pale,Vector3.Right);
            if(i<6)
                sword.Stroke(b,new(0,y+.175f,.40f*((i+1)/6f)*((i+1)/6f)),.027f,.027f,dark,red,Vector3.Right);
        }
        var tip=new Vector3(0,1.43f,.48f);
        sword.Stroke(new(0,1.27f,.42f),tip,.071f,0,steel,pale,Vector3.Right);
    }

    void SpineWhipTrueBankai(Forge sword)
    {
        // Sōō Zabimaru: serpent-jaw blade on the weapon hand; separate
        // skeletal baboon-arm mass follows the opposite animated shoulder.
        // This deliberately is not the giant legacy Hihiō chain serpent.
        var dark=new Color("2a1d22");
        var red=new Color("7f3035");
        var ivory=new Color("e9d7b8");
        var shade=new Color("a58967");
        var pale=new Color("fff2d6");
        CanonGrip(sword,.28f,dark,red);
        sword.Stroke(new(0,.10f,0),new(0,.31f,.015f),.107f,.151f,shade,ivory,Vector3.Right);
        sword.Stroke(new(0,.31f,.015f),new(0,.56f,.085f),.151f,.126f,ivory,pale,Vector3.Right);
        // Skull snout, separated upper/lower cutting jaws and black mouth.
        sword.Stroke(new(0,.39f,.028f),new(0,.67f,.15f),.09f,.075f,dark,shade,Vector3.Right);
        sword.Stroke(new(0,.58f,.115f),new(0,.91f,.225f),.087f,.062f,shade,ivory,Vector3.Right);
        sword.Stroke(new(0,.91f,.225f),new(0,1.35f,.36f),.062f,0,ivory,pale,Vector3.Right);
        sword.Stroke(new(0,.54f,-.062f),new(0,.76f,-.22f),.087f,.104f,shade,ivory,Vector3.Right);
        sword.Stroke(new(0,.76f,-.22f),new(0,1.13f,-.25f),.104f,.023f,ivory,pale,Vector3.Right);
        sword.Stroke(new(0,1.13f,-.25f),new(0,1.24f,-.165f),.023f,0,ivory,pale,Vector3.Right);
        for(int i=0;i<4;i++)
        {
            float y=.70f+.115f*i;
            sword.Stroke(new(0,y,-.14f+.02f*i),new(0,y+.064f,-.022f+.025f*i),
                .042f,0,ivory,pale,Vector3.Right);
        }
        // Two inset ribs keep the pale jaws readable from both chase sides.
        foreach(int side in new[]{-1,1})
        {
            sword.Stroke(new(.056f*side,.31f,.02f),new(.093f*side,.57f,.09f),.028f,.039f,dark,red,Vector3.Right);
            sword.Stroke(new(.093f*side,.57f,.09f),new(.047f*side,.70f,.13f),.039f,0,shade,ivory,Vector3.Right);
        }
        var arm=new Forge();
        // Coordinates are left-arm-local: the actual visual limb runs along
        // -Y, and the shoulder pivot/body animations remain authoritative.
        arm.Stroke(new(0,-.03f,0),new(0,-.19f,-.01f),.115f,.181f,dark,shade);
        arm.Stroke(new(0,-.19f,-.01f),new(0,-.34f,-.055f),.181f,.194f,shade,ivory);
        arm.Stroke(new(0,-.34f,-.055f),new(0,-.56f,-.124f),.194f,.132f,ivory,pale);
        arm.Stroke(new(0,-.56f,-.124f),new(0,-.67f,-.13f),.132f,.115f,shade,ivory);
        foreach(float y in new[]{-.22f,-.36f,-.50f})
            arm.Arc(new(0,y,-.05f),Vector3.Right*.176f,Vector3.Back*.143f,.018f,red,count:12);
        for(int i=0;i<4;i++)
        {
            float x=(i-1.5f)*.087f;
            var basePoint=new Vector3(x,-.57f,-.17f);
            var knuckle=new Vector3(x*1.25f,-.71f,-.19f);
            var claw=new Vector3(x*1.20f,-.825f,-.265f);
            arm.Stroke(basePoint,knuckle,.043f,.056f,shade,ivory);
            arm.Stroke(knuckle,claw,.056f,0,ivory,pale);
        }
        arm.Stroke(new(-.13f,-.48f,-.09f),new(-.211f,-.64f,-.23f),.062f,0,shade,ivory);
        CanonMountedPart(arm,actor.Rig.LeftArmPivot,"Canon_Soo_BaboonArm");
    }

    void WildCleaverShikai(Forge sword)
    {
        // Nozarashi: long, massive butcher edge with an open steel silhouette.
        var dark=new Color("282734");
        var steel=new Color("69747a");
        var pale=new Color("f5e5cd");
        CanonGrip(sword,.49f,dark,new Color("a37e56"));
        var a=new Vector3(0,.12f,0);
        var b=new Vector3(0,.52f,.015f);
        var c=new Vector3(0,1.00f,.12f);
        var d=new Vector3(0,1.35f,.20f);
        var tip=new Vector3(0,1.70f,.43f);
        sword.Stroke(a,b,.095f,.247f,dark,steel,Vector3.Right);
        sword.Stroke(b,c,.247f,.272f,steel,pale,Vector3.Right);
        sword.Stroke(c,d,.272f,.186f,steel,pale,Vector3.Right);
        sword.Stroke(d,tip,.186f,0,steel,pale,Vector3.Right);
        sword.Stroke(b+Vector3.Back*.218f,c+Vector3.Back*.246f,.033f,.031f,pale,pale,Vector3.Right);
        sword.Stroke(c+Vector3.Back*.246f,d+Vector3.Back*.163f,.031f,.026f,pale,pale,Vector3.Right);
        sword.Stroke(d+Vector3.Back*.163f,tip,.026f,0,pale,pale,Vector3.Right);
    }

    void WildCleaverUnnamedBankai(Forge sword)
    {
        // The manga shows a Bankai but does not give it a name. Small red
        // berserker horns and broken-looking edge are cosmetic, not a
        // new race/status. No skin/material mutation on the persistent rig.
        var dark=new Color("230e19");
        var iron=new Color("49404a");
        var crimson=new Color("9c2931");
        var red=new Color("d04a42");
        var edgeSteel=new Color("e9d9cd");
        CanonGrip(sword,.36f,dark,crimson);
        var a=new Vector3(0,.11f,0);
        var b=new Vector3(0,.43f,-.025f);
        var c=new Vector3(0,.81f,.065f);
        var d=new Vector3(0,1.04f,.12f);
        var stump=new Vector3(0,1.20f,-.065f);
        sword.Stroke(a,b,.126f,.235f,dark,iron,Vector3.Right);
        sword.Stroke(b,c,.235f,.258f,iron,red,Vector3.Right);
        sword.Stroke(c,d,.258f,.179f,dark,crimson,Vector3.Right);
        // End on a jagged, short fracture instead of a second long sword.
        sword.Stroke(d,stump,.179f,.064f,iron,red,Vector3.Right);
        sword.Stroke(new(0,1.02f,.185f),new(0,1.15f,.286f),.092f,0,dark,crimson,Vector3.Right);
        sword.Stroke(new(0,1.105f,-.202f),new(0,1.285f,-.135f),.087f,0,iron,edgeSteel,Vector3.Right);
        sword.Stroke(b+Vector3.Back*.205f,c+Vector3.Back*.225f,.032f,.037f,red,edgeSteel,Vector3.Right);
        sword.Stroke(c+Vector3.Back*.225f,new(0,1.08f,.244f),.037f,0,crimson,edgeSteel,Vector3.Right);

        var horns=new Forge();
        foreach(int side in new[]{-1,1})
        {
            var brow=new Vector3(.17f*side,.155f,-.17f);
            var middle=new Vector3(.20f*side,.38f,-.203f);
            var tip=new Vector3(.26f*side,.49f,-.286f);
            horns.Stroke(brow,middle,.075f,.046f,dark,crimson);
            horns.Stroke(middle,tip,.046f,0,crimson,red);
            // Two lean brow streaks, not a full opaque Hollow mask.
            horns.Stroke(new(.19f*side,.10f,-.265f),new(.23f*side,.01f,-.272f),
                .021f,.012f,crimson,red);
            horns.Stroke(new(.23f*side,.01f,-.272f),new(.19f*side,-.09f,-.269f),
                .012f,0,dark,crimson);
        }
        CanonMountedPart(horns,actor.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot"),"Canon_Nozarashi_Horns");
        foreach(int side in new[]{-1,1})
        {
            var streaks=new Forge();
            // Narrow emissive-pressure-like color marks over the existing sleeve.
            streaks.Stroke(new(.076f*side,-.16f,-.134f),new(.09f*side,-.37f,-.126f),
                .026f,.031f,dark,crimson);
            streaks.Stroke(new(.09f*side,-.37f,-.126f),new(.049f*side,-.55f,-.158f),
                .031f,0,crimson,red);
            CanonMountedPart(streaks,side<0?actor.Rig.LeftArmPivot:actor.Rig.RightArmPivot,
                side<0?"Canon_Nozarashi_LeftPressure":"Canon_Nozarashi_RightPressure");
        }
    }
}
