using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Foot pivots are already solved separately from knee/shin pivots.
    // Expose their visual nodes for fitted Fullbring, not physics changes.
    internal Node3D FullbringFoot(int side)=>feet[side];
}

internal sealed partial class ReleaseRegalia
{
    enum FullbringMount { UpperArm, Forearm, Shin, Foot }
    readonly record struct FullbringLimb(MeshInstance3D Part,int Side,FullbringMount Mount);
    readonly List<FullbringLimb> fullbringLimbs=[];

    Node3D FullbringLimbJoint(int i,FullbringMount mount)=>mount switch
    {
        FullbringMount.UpperArm=>i==0?actor.Rig.LeftArmPivot:actor.Rig.RightArmPivot,
        FullbringMount.Forearm=>actor.SegundaForearm(i),
        FullbringMount.Shin=>actor.SegundaShin(i),
        _=>actor.FullbringFoot(i)
    };

    void MountFullbringLimb(BenihimeSkin sculpt,int side,FullbringMount mount,string name)
    {
        var joint=FullbringLimbJoint(side,mount);
        var part=sculpt.Mount(joint,name);
        fullbringLimbs.Add(new(part,side,mount));
    }

    void ClearFullbringLimbs()
    {
        foreach(var (part,_,_) in fullbringLimbs)
        {
            if(!GodotObject.IsInstanceValid(part))continue;
            part.Hide();part.QueueFree();part.GetParent()?.RemoveChild(part);
        }
        fullbringLimbs.Clear();
    }

    void ScaleFullbringLimbs(float size)
    {
        foreach(var (part,_,_) in fullbringLimbs)
            if(GodotObject.IsInstanceValid(part))part.Scale=Vector3.One*Mathf.Max(.001f,size);
    }

    // Chad: right armored defensive arm; Devil left stage retains the
    // already-awakened right arm visually. This is only the appearance of
    // the existing two school entries, not additional attacks or a new form.
    void ChadArmCanon(bool devil)
    {
        ChadArmor(1,false);
        if(devil)ChadArmor(0,true);
    }

    void ChadArmor(int side,bool devil)
    {
        var ink=new Color("20232c");var ridge=new Color("41404a");
        var red=new Color("a92a32");var lightRed=new Color("dc4f4e");
        var white=new Color("e9e5d5");var pale=new Color("b9b7ad");
        var upperPaint=devil?white:ink;
        var shoulder=new BenihimeSkin();
        shoulder.Loft(upperPaint,12,new(-.257f,.098f,.093f,0,-.02f),
            new(-.205f,.126f,.119f),new(-.107f,.151f,.143f),
            new(-.022f,.148f,.136f),new(.044f,.096f,.09f));
        // Banded outer contour follows shoulder; forearm remains a separate
        // solved pivot and the armor never stretches across a flexed joint.
        int s=side==0?-1:1;
        foreach(int k in new[]{-1,1})
        {
            shoulder.Quad(new(s*.105f,.027f,k*.04f),new(s*.149f,-.058f,k*.08f),
                new(s*.146f,-.154f,k*.085f),new(s*.105f,-.207f,k*.052f),devil?pale:red);
        }
        MountFullbringLimb(shoulder,side,FullbringMount.UpperArm,
            devil?"Canon_Chad_DevilLeftUpper":"Canon_Chad_GiantRightUpper");

        var forearm=new BenihimeSkin();
        if(!devil)
        {
            // Broad black shield-like outer arm, crimson ridges on solid
            // shell rather than a disconnected fist in front of the player.
            // End near the wrist so the real fingers can still animate.
            forearm.Loft(ink,14,new(-.285f,.084f,.094f,.015f,-.092f),
                new(-.235f,.145f,.130f,.040f,-.067f),
                new(-.175f,.208f,.153f,.060f,-.032f),
                new(-.068f,.238f,.151f,.075f,0),
                new(.035f,.178f,.137f,.056f,.018f),new(.108f,.077f,.09f,.045f,.035f));
            foreach(int k in new[]{-1,1})
            {
                var a=new Vector3(.16f,-.243f,k*.060f-.068f);
                var b=new Vector3(.27f,-.106f,k*.075f);
                var c=new Vector3(.24f,.042f,k*.09f+.02f);
                forearm.Bar(a,b,.033f,.040f,red);forearm.Bar(b,c,.040f,.020f,lightRed);
            }
            forearm.Quad(new(.125f,.068f,-.12f),new(.240f,-.055f,-.115f),
                new(.19f,-.222f,-.151f),new(.095f,-.155f,-.179f),ridge);
            // Pale/bone-like faceted shield seam at the wrist.
            forearm.Bar(new(.045f,-.257f,-.16f),new(.15f,-.222f,-.183f),.020f,.015f,white);
        }
        else
        {
            // Compact pale devil shell with a skull pattern on the actual
            // left arm, integrated into the gauntlet instead of a hovering
            // skull prop. Black inset eyes and crimson sweeping fins.
            forearm.Loft(white,16,new(-.296f,.080f,.087f,-.010f,-.105f),
                new(-.244f,.132f,.13f,-.03f,-.074f),
                new(-.173f,.179f,.152f,-.046f,-.046f),
                new(-.082f,.183f,.154f,-.05f,-.005f),
                new(.017f,.149f,.125f,-.038f,.01f),
                new(.085f,.079f,.079f,-.028f,.024f));
            forearm.Quad(new(-.17f,-.06f,-.151f),new(.065f,-.06f,-.151f),
                new(.049f,-.21f,-.193f),new(-.144f,-.23f,-.19f),pale);
            foreach(int k in new[]{-1,1})
            {
                float x=-.052f+k*.059f;
                forearm.Bar(new(x,-.102f,-.171f),new(x+k*.037f,-.074f,-.153f),.028f,.018f,ink);
                forearm.Bar(new(x,-.184f,-.201f),new(x,-.225f,-.184f),.015f,.013f,ink);
            }
            forearm.Bar(new(-.052f,-.14f,-.187f),new(-.052f,-.177f,-.202f),.019f,.009f,ink);
            for(int k=0;k<3;k++)
            {
                var a=new Vector3(-.161f,-.184f+k*.065f,.051f+k*.022f);
                var c=new Vector3(-.25f-k*.018f,-.055f+k*.072f,.14f+k*.045f);
                forearm.Bar(a,c,.043f,0,red);
            }
        }
        MountFullbringLimb(forearm,side,FullbringMount.Forearm,
            devil?"Canon_Chad_DevilLeftShell":"Canon_Chad_GiantRightShell");
    }

    void DirtyBootsCanon()
    {
        var dark=new Color("26232a");var leather=new Color("47383a");
        var mud=new Color("79543d");var dried=new Color("a07852");
        var metal=new Color("b8a99a");
        for(int i=0;i<2;i++)
        {
            // Shin and foot are independently authored. The sole stays
            // inside the existing original boot's y=-.12 contact plane.
            // The brown bands evoke dirt; no fake dirt meter or damage bonus.
            var shin=new BenihimeSkin();
            shin.Loft(dark,16,new(-.31f,.083f,.10f,0,.004f),
                new(-.24f,.101f,.109f,0,.012f),new(-.10f,.119f,.123f,0,.015f),
                new(.046f,.123f,.135f),new(.100f,.130f,.132f));
            shin.Loft(leather,16,new(.061f,.126f,.137f),new(.09f,.141f,.142f),
                new(.125f,.132f,.131f));
            for(int k=0;k<3;k++)
            {
                float y=-.20f+k*.102f;
                shin.Bar(new(-.085f,y,-.082f),new(.080f,y+.013f,-.112f),.018f,.018f,mud);
                shin.Bar(new(-.065f,y+.036f,-.105f),new(.064f,y-.012f,-.112f),.012f,.008f,dried);
            }
            shin.Bar(new(-.063f,.078f,-.125f),new(.063f,.078f,-.125f),.020f,.020f,metal);
            MountFullbringLimb(shin,i,FullbringMount.Shin,i==0?"Canon_DirtyBoot_LeftShin":"Canon_DirtyBoot_RightShin");

            var foot=new BenihimeSkin();
            foot.Loft(dark,18,new(-.117f,.104f,.181f,0,-.075f),
                new(-.106f,.116f,.185f,0,-.078f),
                new(-.075f,.12f,.188f,0,-.079f),
                new(-.030f,.104f,.157f,0,-.064f),
                new(.025f,.084f,.101f,0,-.018f),new(.071f,.077f,.089f,0,0));
            // Stained toe panels and lower kick surface; this is a layer of
            // leather geometry, not a ring detached from the grounded foot.
            for(int k=0;k<4;k++)
            {
                float z=-.25f+k*.04f;
                foot.Quad(new(-.094f,-.073f,z),new(.093f,-.073f,z+.01f),
                    new(.071f,-.099f,z+.018f),new(-.072f,-.099f,z+.013f),k%2==0?mud:leather);
            }
            for(int k=0;k<3;k++)
            {
                float z=-.15f+.036f*k;
                foot.Bar(new(-.052f,-.018f,z),new(.052f,-.025f,z+.014f),.012f,.013f,metal);
            }
            MountFullbringLimb(foot,i,FullbringMount.Foot,i==0?"Canon_DirtyBoot_LeftFoot":"Canon_DirtyBoot_RightFoot");
        }
    }
}
