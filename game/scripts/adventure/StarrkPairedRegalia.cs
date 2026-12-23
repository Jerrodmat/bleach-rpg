using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Only an admitted named school cast can set this transient pose hint.
    // Ordinary core art assignments clear it through the existing Skill
    // setter. It is not a skill, attack gate or replicated/save flag.
    Vector3? wolfPresentationAim;
    internal bool WolfPairedCast=>wolfPresentationAim!=null&&Skill==1&&Swing>0&&RegaliaFx?.StarrkHeld==true;
    internal Vector3 StarrkAimDirection=>wolfPresentationAim??-Root.GlobalBasis.Z.Normalized();
    internal bool StarrkLeftOpen=>Skill is 1 or 4&&Swing>0&&currentMix>.08f&&!WolfPairedCast;
    internal float StarrkLeftGrip=>useSkeleton?limbs[0].Grip:1f;
    internal void CueStarrkNamedPose(Vector3 aim)
    {
        wolfPresentationAim=aim.LengthSquared()>.0001f?aim.Normalized():-Root.GlobalBasis.Z.Normalized();
    }

    internal Node3D MakeStarrkLeftPalm()
    {
        if(useSkeleton)
        {
            var mount=new BoneAttachment3D{Name="StarrkLeftPalm"};
            bones.AddChild(mount);mount.BoneIdx=limbs[0].Hand;
            mount.Transform=bones.GetBoneGlobalPose(limbs[0].Hand);
            return mount;
        }
        var classic=new Node3D{Name="StarrkLeftPalm",Position=new(0,-.239f,-.105f),
            Rotation=new(.23f,-.14f,.10f)};
        elbows[0].AddChild(classic);return classic;
    }

    static Key StarrkKey(Vector3 torso,Vector3 hips,Vector3 right,Vector3 left,Vector2 bend,Vector3 grip)=>
        new(0,torso,hips,right,left,bend,grip);

    // Dedicated paired-held visual pose only. Reuse the exact Cast key
    // times (.044/.095/.181/.34) and unchanged actual recovery / contact.
    static readonly Key[] StarrkPairMotion=Cast(
        StarrkKey(new(-4,12,-3),new(-5,0,-12),new(8,-12,34),new(12,11,-35),new(28,35),new(-13,-34,0)),
        StarrkKey(new(-12,-8,3),new(-11,5,-22),new(43,-7,20),new(44,7,-20),new(31,32),new(-8,-14,0)),
        StarrkKey(new(-8,1,0),new(-9,16,-31),new(83,-3,9),new(83,3,-9),new(10,10),Vector3.Zero),
        StarrkKey(new(3,0,2),new(-10,12,-24),new(77,-5,15),new(76,5,-15),new(19,20),new(5,-6,0)),
        StarrkKey(new(-4,12,-3),new(-5,0,-12),new(8,-12,34),new(12,11,-35),new(28,35),new(-13,-34,0)));
}

internal sealed partial class ReleaseRegalia
{
    Node3D? starrkPalm;
    MeshInstance3D? starrkRight,starrkLeft;
    Vector3 starrkLeftScale=Vector3.One;
    float starrkGrowth;
    internal bool StarrkHeld=>starrkPalm!=null&&starrkLeft!=null&&starrkRight!=null;
    internal Node3D? StarrkTracePart=>starrkRight;

    // Two original matched spectral props. This is a solid anime-inspired
    // outer silhouette with a glowing soul crest, not a functioning weapon
    // model, no mechanisms, ballistics or physical components.
    MeshInstance3D StarrkProp(Node3D parent,string name,float growth)
    {
        var m=new BenihimeSkin();
        var ink=new Color("212831");var shade=new Color("535662");
        var ivory=new Color("e9e8d9");var white=new Color("fdf9eb");
        var ice=new Color("83ddff");var blue=new Color("326688");
        BenihimeSkin.Section R(float y,float w,float d,float x=0,float z=0)=>
            new(y*growth,w*growth,d*growth,x*growth,z*growth);
        Vector3 V(float x,float y,float z)=>new(x*growth,y*growth,z*growth);
        // A dark compact grip through the actual palm. Broad angular pale
        // shell above it, offset like the authored Los Lobos profile.
        m.Loft(ink,10,R(-.17f,.034f,.039f),R(-.115f,.043f,.044f),R(.06f,.046f,.049f),
            R(.14f,.050f,.048f));
        m.Loft(ivory,8,R(.073f,.055f,.058f,.025f),R(.17f,.107f,.089f,.053f),
            R(.31f,.123f,.097f,.063f),R(.53f,.100f,.079f,.068f),
            R(.65f,.070f,.064f,.075f));
        // Fitted dark stripe and a compact pale/blue spirit crest. Keep
        // broad solid shape recognizable without microscopic mechanical detail.
        m.Loft(shade,8,R(.16f,.043f,.034f,.060f,.072f),R(.33f,.073f,.041f,.067f,.079f),
            R(.55f,.047f,.027f,.073f,.065f));
        m.Loft(ice,8,R(.635f,.064f,.059f,.075f),R(.680f,.076f,.068f,.075f),
            R(.72f,.021f,.024f,.075f));
        for(int s=-1;s<=1;s+=2)
        {
            m.Bar(V(.145f,.21f,s*.052f),V(.155f,.46f,s*.055f),.015f*growth,.012f*growth,white);
            m.Bar(V(.155f,.46f,s*.055f),V(.110f,.615f,s*.045f),.014f*growth,.008f*growth,blue);
        }
        return m.Mount(parent,name);
    }

    void StarrkPairedRegalia(float growth)
    {
        starrkGrowth=growth;
        starrkRight=StarrkProp(weapon,"Canon_StarrkRight",growth);
        starrkPalm=actor.MakeStarrkLeftPalm();
        starrkLeft=StarrkProp(starrkPalm,"Canon_StarrkLeft",growth);
        starrkLeft.Position=new(-.024f,-.062f,.003f);
        // The model's long local Y follows the native hand's forward axis.
        // Both props retain the same raw geometry; only their true grip
        // frames and original build-fitting visual scale differ.
        starrkLeft.Rotation=new(-Mathf.Pi/2,0,0);
        var right=actor.Rig.WeaponSocket.GlobalBasis;
        var left=starrkLeft.GlobalBasis;
        starrkLeftScale=new(Mathf.Clamp(right.X.Length()/Mathf.Max(.01f,left.X.Length()),.45f,3f),
            Mathf.Clamp(right.Y.Length()/Mathf.Max(.01f,left.Y.Length()),.45f,3f),
            Mathf.Clamp(right.Z.Length()/Mathf.Max(.01f,left.Z.Length()),.45f,3f));
        RefreshStarrk();
    }

    void MoveStarrk(float size)
    {
        if(starrkLeft==null)return;
        starrkLeft.Scale=starrkLeftScale*Mathf.Max(.001f,size);
        RefreshStarrk();
    }

    internal void RefreshStarrk()
    {
        if(starrkLeft==null||starrkPalm==null)return;
        starrkLeft.Visible=!actor.StarrkLeftOpen;
        // In classic fallback, the actual elbow/palm parent still owns
        // this prop. Skeletal rigs get the same direction through native
        // AnimateHand rather than an independent floating mesh.
        if(starrkPalm is not BoneAttachment3D&&starrkPalm.GetParent() is Node3D joint)
        {
            var direction=(joint.GlobalBasis.Inverse()*actor.StarrkAimDirection).Normalized();
            starrkPalm.Quaternion=actor.WolfPairedCast&&direction.LengthSquared()>.01f?
                new Quaternion(Vector3.Forward,direction):Quaternion.FromEuler(new(.23f,-.14f,.10f));
        }
    }

    internal bool TryStarrkTrace(out Vector3 start,out Vector3 tip)
    {
        start=tip=default;
        if(!GodotObject.IsInstanceValid(starrkRight)||!starrkRight!.IsVisibleInTree())return false;
        start=starrkRight.ToGlobal(Vector3.Zero);
        tip=starrkRight.ToGlobal(new(.075f*starrkGrowth,.719f*starrkGrowth,0));
        return true;
    }

    void ClearStarrk()
    {
        void Remove(Node3D? n)
        {
            if(!GodotObject.IsInstanceValid(n))return;
            n!.Hide();n.QueueFree();n.GetParent()?.RemoveChild(n);
        }
        Remove(starrkPalm);Remove(starrkRight);
        starrkPalm=null;starrkLeft=null;starrkRight=null;starrkGrowth=0;starrkLeftScale=Vector3.One;
    }
}
