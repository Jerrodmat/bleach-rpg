using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Transient presentation-only identity. Only an admitted named art can
    // arm this while the correct existing Fullbring owner is active.
    int ginjoNamedArt;
    internal bool GinjoNamedCast=>ginjoNamedArt is 11 or 12&&Swing>0&&Skill is 1 or 2&&
        defense==Defense.None&&!Dashing&&RegaliaFx?.GinjoHeld==true;
    internal void CueGinjoNamedPose(int id)
    {
        ginjoNamedArt=id;
        RegaliaFx?.RefreshGinjo();
    }
    internal void ClearGinjoNamedPose()=>ginjoNamedArt=0;
    internal Node3D GinjoPalmParent=>useSkeleton?bones:elbows[1];

    internal Node3D MakeGinjoPalm()
    {
        if(useSkeleton)
        {
            var mount=new BoneAttachment3D{Name="GinjoRightPalm"};
            bones.AddChild(mount);
            mount.BoneIdx=limbs[1].Hand;
            mount.Transform=bones.GetBoneGlobalPose(limbs[1].Hand);
            return mount;
        }
        var classic=new Node3D{Name="GinjoRightPalm",Position=new(0,-.239f,-.105f),
            Rotation=new(.23f,.14f,-.10f)};
        elbows[1].AddChild(classic);
        return classic;
    }

    // Existing named art cue times only: .044/.095/.181/.34. These original
    // key poses carry the greatsword's actual grip, not an additional attack.
    static Key GinjoKey(Vector3 torso,Vector3 hips,Vector3 right,Vector3 left,Vector2 bend)=>
        new(0,torso,hips,right,left,bend);
    static readonly Key[] GinjoOpeningMotion=Cast(
        GinjoKey(new(-6,-22,4),new(-8,1,21),new(20,-10,24),new(24,2,-32),new(57,63)),
        GinjoKey(new(-21,-49,16),new(-23,2,30),new(-14,-7,70),new(49,-13,-24),new(77,55)),
        GinjoKey(new(-12,23,-12),new(-14,17,32),new(77,-9,20),new(-23,-15,-36),new(21,48)),
        GinjoKey(new(8,45,-16),new(-11,10,33),new(88,-27,-19),new(-14,12,-45),new(31,63)),
        GinjoKey(new(-6,-22,4),new(-8,1,21),new(20,-10,24),new(24,2,-32),new(57,63)));
    static readonly Key[] GinjoFinalMotion=Cast(
        GinjoKey(new(-6,-22,4),new(-8,1,21),new(20,-10,24),new(24,2,-32),new(57,63)),
        GinjoKey(new(14,-50,19),new(-16,-7,29),new(119,-15,42),new(61,-11,-49),new(49,61)),
        GinjoKey(new(-21,28,-15),new(-20,15,35),new(87,8,-15),new(-20,-14,-49),new(12,35)),
        GinjoKey(new(-9,52,-9),new(-17,17,29),new(62,-21,-45),new(-16,18,-22),new(38,59)),
        GinjoKey(new(-6,-22,4),new(-8,1,21),new(20,-10,24),new(24,2,-32),new(57,63)));
    Key[] GinjoMotion=>ginjoNamedArt==12?GinjoFinalMotion:GinjoOpeningMotion;
}

internal sealed partial class ReleaseRegalia
{
    MeshInstance3D? ginjoPendant,ginjoBlade;
    Node3D? ginjoPalm;
    float ginjoOpen;
    internal bool GinjoHeld=>!Ending&&ginjoPendant!=null&&ginjoPalm!=null&&ginjoBlade!=null;

    void GinjoScaffold(bool merged)
    {
        // Canon: a cross-shaped pendant becomes a greatsword; the second
        // existing school receives a distinct wider merged-style inlay.
        // Fullbring attunement highlights are game presentation, not Bankai.
        var silver=new Color("b8c2cd");var pale=new Color("e7e9e5");
        var dark=new Color("30313c");var black=new Color("171c29");
        var alloy=new Color("696f83");var glint=merged?new Color("eed48a"):new Color("b6adcc");
        var pendant=new BenihimeSkin();
        float w=merged?.047f:.043f,drop=merged?.115f:.099f;
        // Fitted necklace follows the chest surface, not a floating aura.
        foreach(int side in new[]{-1,1})
        {
            var prev=new Vector3(0,.028f,-.017f);
            Vector3[] path=[new(side*.055f,.061f,.001f),new(side*.092f,.106f,.019f),
                new(side*.103f,.145f,.039f),new(side*.086f,.175f,.063f)];
            foreach(var next in path){pendant.Bar(prev,next,.006f,.005f,silver);prev=next;}
        }
        pendant.Loft(dark,8,new(-drop,.016f,.011f),new(-drop+.012f,.022f,.016f),
            new(.048f,.021f,.014f),new(.059f,.016f,.011f));
        pendant.Bar(new(-w,-.012f,0),new(w,-.012f,0),.017f,.017f,silver);
        pendant.Bar(new(0,-drop+.024f,-.012f),new(0,.042f,-.013f),.010f,.010f,pale);
        pendant.Bar(new(-w+.008f,-.012f,-.013f),new(w-.008f,-.012f,-.013f),.010f,.010f,pale);
        if(merged)
            pendant.Loft(glint,8,new(-.040f,.012f,.006f,0,-.014f),
                new(-.012f,.022f,.010f,0,-.015f),new(.018f,.010f,.006f,0,-.014f));
        ginjoPendant=pendant.Mount(actor.Rig.UpperBodyPivot,"Canon_Ginjo_ChestPendant");
        ginjoPendant.Position=new(0,.455f,-.220f);

        ginjoPalm=actor.MakeGinjoPalm();
        var s=new BenihimeSkin();
        float tip=merged?1.64f:1.49f,wide=merged?.285f:.238f;
        // Long two-handed visual silhouette, adapted to the game's actual
        // right palm. A connected faceted cutting plane and a massive
        // cross-guard, not the previous slim rods/fork or a real weapon.
        s.Loft(black,8,new(-.27f,.045f,.036f),new(-.23f,.057f,.048f),
            new(.16f,.052f,.041f),new(.25f,.062f,.045f));
        for(int i=0;i<5;i++)
        {
            float y=-.17f+i*.064f;
            s.Bar(new(-.044f,y,-.033f),new(.044f,y+.025f,-.033f),.010f,.010f,alloy);
        }
        s.Loft(silver,4,new(.20f,.105f,.050f),new(.31f,wide*.91f,.074f),
            new(.42f,wide,.062f),new(.60f,wide*(merged?.86f:.96f),.058f),
            new(tip-.28f,wide*.90f,.055f),new(tip-.13f,wide*.59f,.041f),
            new(tip,.008f,.006f));
        // Substantial central fuller continuous with the blade, plus two
        // pale side bevels. Shared crossed motif, not two separate swords.
        s.Loft(alloy,4,new(.31f,wide*.41f,.074f),new(.45f,wide*.48f,.081f),
            new(tip-.28f,wide*.41f,.069f),new(tip-.10f,.018f,.030f));
        foreach(int side in new[]{-1,1})
        {
            s.Bar(new(side*.08f,.23f,0),new(side*(merged?.35f:.31f),.29f,0),.056f,.056f,dark);
            s.Bar(new(side*(merged?.35f:.31f),.29f,0),new(side*(merged?.39f:.34f),.354f,0),.056f,.028f,pale);
            s.Bar(new(side*wide*.91f,.31f,0),new(side*wide,.42f,0),.022f,.022f,pale);
            s.Bar(new(side*wide,.42f,0),new(side*wide*(merged?.86f:.96f),.60f,0),.022f,.020f,pale);
            s.Bar(new(side*wide*(merged?.86f:.96f),.60f,0),new(side*wide*.90f,tip-.28f,0),.020f,.018f,pale);
            s.Bar(new(side*wide*.90f,tip-.28f,0),new(side*wide*.59f,tip-.13f,0),.018f,.014f,pale);
            s.Bar(new(side*wide*.59f,tip-.13f,0),new(side*.008f,tip,0),.014f,.002f,pale);
            for(int face=-1;face<=1;face+=2)
            {
                float z=face*.080f;
                if(merged)
                {
                    // Split gold-black merged inlays diverge at the shoulder
                    // and converge into the same solid blade's central ridge.
                    s.Bar(new(0,.39f,z),new(side*.106f,.62f,z),.020f,.025f,black);
                    s.Bar(new(side*.106f,.62f,z),new(side*.088f,tip-.34f,face*.065f),.025f,.016f,black);
                    s.Bar(new(side*.088f,tip-.34f,face*.065f),new(0,tip-.16f,face*.040f),.016f,.008f,glint);
                }
                else
                    s.Bar(new(side*.026f,.40f,z),new(side*.026f,tip-.31f,face*.071f),.011f,.009f,glint);
            }
        }
        s.Loft(dark,8,new(.235f,.089f,.057f),new(.30f,.110f,.083f),
            new(.375f,.082f,.069f),new(.40f,.054f,.055f));
        s.Loft(glint,8,new(.262f,.057f,.084f),new(.308f,.069f,.096f),new(.352f,.041f,.079f));
        if(Visual.Progress>=Journey.AttunementGoal)
            s.Bar(new(0,.45f,-.087f),new(0,tip-.32f,-.074f),.011f,.007f,glint);
        ginjoBlade=s.Mount(ginjoPalm,"Canon_Ginjo_Greatsword");
        // The actual native hand's local Z runs along the closed knuckle
        // series. Seat the visual grip across those fingers, not the old
        // hidden generic weapon_socket or a free-floating world position.
        ginjoBlade.Position=new(.024f,-.062f,.003f);
        ginjoBlade.Rotation=new(-Mathf.Pi/2,0,0);
        ginjoBlade.Visible=false;
    }

    void MoveGinjo(float size)
    {
        ginjoOpen=Mathf.Max(.001f,size);
        if(ginjoPendant!=null)ginjoPendant.Scale=Vector3.One*ginjoOpen;
        if(ginjoBlade!=null)ginjoBlade.Scale=Vector3.One*ginjoOpen;
        RefreshGinjo();
    }

    internal void RefreshGinjo()
    {
        if(ginjoPendant==null||ginjoBlade==null)return;
        bool held=!Ending&&ginjoOpen>.55f&&actor.GinjoNamedCast;
        ginjoBlade.Visible=held;
        ginjoPendant.Visible=!held;
    }

    void ClearGinjo()
    {
        if(ginjoPalm==null&&ginjoPendant==null)return;
        actor.ClearGinjoNamedPose();
        void Remove(Node3D? node)
        {
            if(!GodotObject.IsInstanceValid(node))return;
            node!.Hide();node.QueueFree();node.GetParent()?.RemoveChild(node);
        }
        Remove(ginjoPendant);Remove(ginjoPalm);
        ginjoPendant=null;ginjoBlade=null;ginjoPalm=null;ginjoOpen=0;
    }
}
