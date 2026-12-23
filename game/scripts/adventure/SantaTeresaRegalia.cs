using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    internal Node3D MakeSantaLeftPalm()
    {
        if(useSkeleton)
        {
            var mount=new BoneAttachment3D{Name="SantaLeftPalm"};
            bones.AddChild(mount);mount.BoneIdx=limbs[0].Hand;
            mount.Transform=bones.GetBoneGlobalPose(limbs[0].Hand);
            return mount;
        }
        var classic=new Node3D{Name="SantaLeftPalm",
            Position=new(0,-.239f,-.105f),Rotation=new(.23f,-.14f,.10f)};
        elbows[0].AddChild(classic);return classic;
    }

    // Read the existing pose only: the auxiliary arms never attack, modify
    // IK, trigger a swing, change contact or acquire a gameplay target.
    internal bool SantaLeftOpen=>Skill is 1 or 4&&Swing>0&&currentMix>.08f;
    internal (Quaternion Shoulder,float Bend) SantaAuxPose(int side,int tier)
    {
        var arm=side<0?Rig.LeftArmPivot:Rig.RightArmPivot;
        var live=(arm.Basis*Vector3.Down).Normalized();
        float weight=Mathf.Clamp(currentMix+wind*.40f+block*.45f,0,1);
        var guard=new Vector3(side*(tier==0?.94f:.65f),tier==0?-.23f:-.67f,tier==0?.22f:.17f).Normalized();
        var action=new Vector3(side*.75f+live.X*.22f,
            live.Y*.65f+(tier==0?.14f:-.43f),live.Z*.78f-.25f).Normalized();
        var direction=guard.Lerp(action,weight).Normalized();
        float bend=Mathf.Clamp(elbows[side<0?0:1].Rotation.X,-.12f,1.5f);
        return(new Quaternion(Vector3.Down,direction),Mathf.Lerp(tier==0?.55f:.36f,
            .20f+bend*.72f,weight));
    }
}

internal sealed partial class ReleaseRegalia
{
    sealed record SantaArm(Node3D Root,Node3D Elbow,Node3D Grip,
        MeshInstance3D UpperMesh,MeshInstance3D ForeMesh,MeshInstance3D Scythe,int Side,int Tier);
    readonly List<SantaArm> santaArms=[];
    Node3D? santaLeftPalm;
    MeshInstance3D? santaLeftScythe,santaPrimary;
    internal bool SantaTeresaVisible=>santaLeftPalm!=null;

    // Original solid, broad curved scythe. Six successive cross-sections
    // give the blade one connected faceted volume and actual sharpened
    // edge. Staff uses the existing native grip axis.
    MeshInstance3D SantaScythe(Node3D parent,string name)
    {
        var m=new BenihimeSkin();
        var handle=new Color("25232b");var band=new Color("9a8d79");
        var steel=new Color("d0d3cc");var white=new Color("f4f2df");var edgeColor=new Color("777e81");
        m.Bar(new(0,-.68f,0),new(0,.945f,0),.033f,.037f,handle);
        m.Bar(new(0,-.72f,0),new(0,-.62f,0),.041f,.041f,band);
        m.Bar(new(0,.77f,0),new(0,.96f,0),.058f,.048f,band);
        (Vector2 Outer,Vector2 Inner,float Depth)[] sections=
        [
            (new(-.075f,.91f),new(-.062f,.77f),.027f),
            (new(.165f,1.025f),new(.108f,.75f),.053f),
            (new(.445f,.99f),new(.225f,.65f),.055f),
            (new(.665f,.79f),new(.365f,.51f),.045f),
            (new(.716f,.52f),new(.49f,.365f),.030f),
            (new(.59f,.255f),new(.579f,.287f),.004f)
        ];
        Vector3 P(int row,int point)
        {
            var s=sections[row];var mid=s.Outer.Lerp(s.Inner,.43f);
            return point switch
            {
                0=>new(s.Outer.X,s.Outer.Y,0),1=>new(mid.X,mid.Y,s.Depth),
                2=>new(s.Inner.X,s.Inner.Y,0),_=>new(mid.X,mid.Y,-s.Depth)
            };
        }
        for(int row=0;row<sections.Length-1;row++)
        for(int face=0;face<4;face++)
        {
            int next=(face+1)%4;
            m.Quad(P(row,face),P(row,next),P(row+1,next),P(row+1,face),
                face is 0 or 3?white:face==1?steel:edgeColor);
        }
        m.Quad(P(0,0),P(0,1),P(0,2),P(0,3),edgeColor);
        int last=sections.Length-1;
        m.Quad(P(last,0),P(last,1),P(last,2),P(last,3),white);
        return m.Mount(parent,name);
    }

    void SantaTeresa()
    {
        // Canon first release has four arms. The game's already-existing
        // advanced release gives six, inspired by Nnoitra's later six-arm
        // display rather than claiming a canon Segunda Etapa.
        santaPrimary=SantaScythe(weapon,"Canon_SantaPrimary");
        santaLeftPalm=actor.MakeSantaLeftPalm();
        santaLeftScythe=SantaScythe(santaLeftPalm,"Canon_SantaLeftScythe");
        santaLeftScythe.Position=new(-.025f,-.067f,0);
        santaLeftScythe.Rotation=new(Mathf.Pi/2,0,Mathf.Pi);
        var torso=actor.Rig.UpperBodyPivot;
        var ivory=new Color("e0dacc");var shade=new Color("a9a59d");var black=new Color("25242d");
        float width=actor.Rig.RightArmPivot.Position.X;
        for(int tier=0;tier<(Peak?2:1);tier++)
        for(int side=-1;side<=1;side+=2)
        {
            string suffix=(side<0?"L":"R")+tier;
            // Independent shoulders begin inside the real chest sides.
            // Extra arms form a connected hierarchy and distinct height.
            var pivot=new Node3D{Name="SantaShoulder_"+suffix,
                Position=new(side*width*.83f,tier==0?.365f:.185f,tier==0?.075f:.10f)};
            torso.AddChild(pivot);
            var bicep=new BenihimeSkin();
            bicep.Loft(ivory,12,new(.055f,.085f,.085f),new(.01f,.116f,.111f),
                new(-.10f,.101f,.092f),new(-.23f,.078f,.076f),new(-.30f,.076f,.072f));
            bicep.Bar(new(side*.072f,.012f,-.067f),new(side*.066f,-.19f,-.071f),.023f,.014f,shade);
            var upper=bicep.Mount(pivot,"Canon_SantaUpper_"+suffix);
            var elbow=new Node3D{Name="SantaElbow_"+suffix,Position=new(0,-.285f,0)};
            pivot.AddChild(elbow);
            var lower=new BenihimeSkin();
            lower.Loft(ivory,12,new(.050f,.076f,.073f),new(-.01f,.079f,.076f),
                new(-.10f,.089f,.085f),new(-.22f,.065f,.063f),new(-.26f,.055f,.053f));
            // Dark wrist band and a broad closed fist, molded around the
            // grip instead of a disconnected rod or independent float.
            lower.Loft(black,10,new(-.267f,.064f,.061f),new(-.237f,.068f,.066f),new(-.216f,.065f,.064f));
            lower.Loft(ivory,10,new(-.355f,.040f,.049f),new(-.331f,.066f,.068f),
                new(-.28f,.064f,.072f),new(-.255f,.048f,.049f));
            for(int f=0;f<3;f++)
            {
                float z=-.035f+f*.035f;
                lower.Bar(new(side*.049f,-.33f,z),new(side*.064f,-.282f,z),.009f,.007f,shade);
            }
            var fore=lower.Mount(elbow,"Canon_SantaForearm_"+suffix);
            var grip=new Node3D{Name="SantaGrip_"+suffix,Position=new(0,-.313f,0),
                Rotation=new(.73f,0,side<0?Mathf.Pi:0)};
            elbow.AddChild(grip);
            var edge=SantaScythe(grip,"Canon_SantaScythe_"+suffix);
            edge.Scale=Vector3.One*(tier==0?.80f:.72f);
            santaArms.Add(new(pivot,elbow,grip,upper,fore,edge,side,tier));
        }
        RefreshSantaTeresa();
    }

    internal void RefreshSantaTeresa()
    {
        if(santaLeftScythe==null)return;
        // Preserve the ordinary open-palm Cero/Bala gestures. The left
        // auxiliary weapon is not displayed during that real palm cast.
        santaLeftScythe.Visible=!actor.SantaLeftOpen;
        foreach(var a in santaArms)
        {
            var pose=actor.SantaAuxPose(a.Side,a.Tier);
            a.Root.Quaternion=pose.Shoulder;
            a.Elbow.Rotation=Vector3.Right*pose.Bend;
        }
    }

    void ScaleSantaTeresa(float size)
    {
        foreach(var a in santaArms)a.Root.Scale=Vector3.One*Mathf.Max(.001f,size);
        if(santaLeftScythe!=null)santaLeftScythe.Scale=Vector3.One*Mathf.Max(.001f,size);
    }

    void ClearSantaTeresa()
    {
        void Remove(Node3D? n)
        {
            if(!GodotObject.IsInstanceValid(n))return;
            n!.Hide();n.QueueFree();n.GetParent()?.RemoveChild(n);
        }
        foreach(var a in santaArms)Remove(a.Root);
        santaArms.Clear();
        Remove(santaLeftPalm);Remove(santaPrimary);
        santaLeftPalm=null;santaLeftScythe=null;santaPrimary=null;
    }
}
