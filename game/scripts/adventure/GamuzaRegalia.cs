using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // These are the already solved presentation joints. No new physics
    // legs, altered kinematics, movement, body hitbox or combat clock.
    readonly List<MeshInstance3D> gamuzaSkinLegs=[];
    internal (Node3D Thigh,Node3D Knee,Node3D Foot) GamuzaLeg(int side)=>(thighs[side],knees[side],feet[side]);
    internal MeshInstance3D[] GamuzaOriginalLegs()
    {
        if(useSkeleton)return gamuzaSkinLegs.Where(m=>GodotObject.IsInstanceValid(m)).ToArray();
        var found=new List<MeshInstance3D>();
        foreach(int side in new[]{0,1})
        foreach(var pivot in new[]{thighs[side],knees[side],feet[side]})
        {
            if(pivot is MeshInstance3D m)found.Add(m);
            found.AddRange(pivot.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>());
        }
        return found.Distinct().ToArray();
    }
}

internal sealed partial class ReleaseRegalia
{
    enum GamuzaJoint { Thigh,Shin,Foot }
    sealed record GamuzaFront(MeshInstance3D Mesh,Node3D Joint,int Side,GamuzaJoint Kind);
    sealed record GamuzaRear(Node3D Hip,Node3D Knee,Node3D Foot,
        MeshInstance3D Upper,MeshInstance3D Shin,MeshInstance3D Hoof,int Side);
    readonly List<GamuzaFront> gamuzaFront=[];
    readonly List<GamuzaRear> gamuzaRear=[];
    readonly List<(MeshInstance3D Mesh,uint Layers,GeometryInstance3D.ShadowCastingSetting Shadow)> gamuzaOriginal=[];
    Node3D? gamuzaPelvis;
    MeshInstance3D? gamuzaBody,gamuzaTail,gamuzaForehead,gamuzaHorns;
    bool gamuzaHidden;
    static readonly Color GamuzaBone=new("e5dfca"), GamuzaPale=new("f3edde"),
        GamuzaShade=new("a8998b"),GamuzaDark=new("454048"),GamuzaJade=new("83c0ae"),
        GamuzaFur=new("81746e");

    BenihimeSkin GamuzaUpper(bool rear)
    {
        var m=new BenihimeSkin();
        if(!rear)
        {
            // Articulated front thigh sleeve fits the existing native pivot.
            m.Loft(GamuzaBone,12,new(-.455f,.083f,.087f),new(-.355f,.110f,.105f),
                new(-.19f,.134f,.131f),new(-.035f,.166f,.157f),new(.055f,.143f,.147f));
            m.Loft(GamuzaShade,10,new(-.408f,.101f,.102f),
                new(-.365f,.119f,.115f),new(-.320f,.122f,.117f));
        }
        else
        {
            // Rounded back haunch follows the original mirrored hip/knee
            // solve, thicker at body connection than the narrow front leg.
            m.Loft(GamuzaFur,12,new(-.438f,.074f,.078f),new(-.314f,.116f,.122f),
                new(-.175f,.162f,.147f),new(-.035f,.184f,.177f),new(.068f,.168f,.161f));
            m.Bar(new(0,-.058f,-.178f),new(0,-.28f,-.122f),.025f,.013f,GamuzaBone);
        }
        return m;
    }
    BenihimeSkin GamuzaShin()
    {
        var m=new BenihimeSkin();
        m.Loft(GamuzaBone,12,new(-.310f,.057f,.065f,0,.013f),new(-.230f,.067f,.078f,0,.015f),
            new(-.100f,.087f,.096f,0,.010f),new(.006f,.111f,.114f),new(.055f,.103f,.105f));
        m.Bar(new(0,-.058f,-.112f),new(0,-.261f,-.060f),.018f,.010f,GamuzaShade);
        return m;
    }
    BenihimeSkin GamuzaHoof()
    {
        var m=new BenihimeSkin();
        // Existing visual foot sole is exactly -0.12 local; don't lengthen
        // it or alter planted IK. The broad cloven toe is the visible hoof.
        m.Loft(GamuzaDark,10,new(-.12f,.112f,.126f,0,-.047f),
            new(-.085f,.123f,.141f,0,-.052f),new(-.035f,.094f,.105f,0,-.013f),
            new(.035f,.069f,.081f));
        m.Loft(GamuzaShade,10,new(-.032f,.10f,.112f,0,-.012f),new(.005f,.086f,.096f),
            new(.045f,.073f,.084f));
        m.Bar(new(0,-.105f,-.174f),new(0,-.07f,-.182f),.011f,.010f,GamuzaBone);
        return m;
    }
    void MountGamuzaFront(int side,GamuzaJoint kind,Node3D joint,BenihimeSkin m,string suffix)
    {
        var part=m.Mount(joint,"Canon_Gamuza_Front"+(side==0?"L":"R")+suffix);
        gamuzaFront.Add(new(part,joint,side,kind));
    }

    void GamuzaCentaur()
    {
        foreach(var m in actor.GamuzaOriginalLegs())
            gamuzaOriginal.Add((m,m.Layers,m.CastShadow));
        var visual=actor.Rig.VisualRoot;
        gamuzaPelvis=new Node3D{Name="GamuzaConnectedPelvis"};
        visual.AddChild(gamuzaPelvis);
        // Model's longitudinal local Y is +Z after rotation. A real
        // connected chest/barrel/haunch continuous closed volume replaces
        // the four decorative rear spikes. Compact cosmetic extension:
        // does not increase player collision, reach or hurtbox.
        var body=new BenihimeSkin();
        body.Loft(GamuzaFur,16,new(-.238f,.184f,.176f,0,-.014f),new(-.105f,.265f,.248f,0,.015f),
            new(.082f,.337f,.281f,0,.041f),new(.315f,.350f,.301f,0,.058f),
            new(.576f,.332f,.277f,0,.075f),new(.80f,.304f,.244f,0,.057f),
            new(.988f,.230f,.208f,0,.043f),new(1.075f,.113f,.126f,0,.031f));
        // Pale bone carapace wraps the upper back/side, lower belly remains
        // warm antelope fur; genuinely dimensional long equine profile.
        body.Loft(GamuzaBone,12,new(-.19f,.185f,.119f,0,-.110f),
            new(.11f,.333f,.170f,0,-.109f),new(.60f,.319f,.159f,0,-.096f),
            new(.985f,.193f,.111f,0,-.100f));
        body.Bar(new(0,-.12f,-.237f),new(0,.53f,-.276f),.021f,.024f,GamuzaJade);
        for(int side=-1;side<=1;side+=2)
            body.Bar(new(side*.24f,.085f,-.115f),new(side*.228f,.94f,-.078f),
                .022f,.014f,GamuzaPale);
        gamuzaBody=body.Mount(gamuzaPelvis,"Canon_Gamuza_ConnectedBody");
        gamuzaBody.Rotation=new(Mathf.Pi/2,0,0);
        var tail=new BenihimeSkin();
        float tip=Peak?.36f:.31f;
        tail.Loft(GamuzaDark,10,new(0,.078f,.074f),
            new(.073f,.070f,.072f,.015f,-.013f),new(.15f,.068f,.064f,.040f,.025f),
            new(.244f,.055f,.056f,.057f,.064f),new(tip,.015f,.012f,.038f,.103f));
        gamuzaTail=tail.Mount(gamuzaPelvis,"Canon_Gamuza_Tail");
        gamuzaTail.Position=new(0,.09f,1.025f);gamuzaTail.Rotation=new(Mathf.Pi/2,0,0);
        for(int i=0;i<2;i++)
        {
            var (thigh,knee,foot)=actor.GamuzaLeg(i);
            MountGamuzaFront(i,GamuzaJoint.Thigh,thigh,GamuzaUpper(false),"Upper");
            MountGamuzaFront(i,GamuzaJoint.Shin,knee,GamuzaShin(),"Shin");
            MountGamuzaFront(i,GamuzaJoint.Foot,foot,GamuzaHoof(),"Hoof");

            string suffix=i==0?"L":"R";
            var hip=new Node3D{Name="GamuzaRearHip_"+suffix};gamuzaPelvis.AddChild(hip);
            var rearKnee=new Node3D{Name="GamuzaRearKnee_"+suffix};hip.AddChild(rearKnee);
            var rearFoot=new Node3D{Name="GamuzaRearFoot_"+suffix};rearKnee.AddChild(rearFoot);
            var upper=GamuzaUpper(true).Mount(hip,"Canon_Gamuza_Rear"+suffix+"Upper");
            var shin=GamuzaShin().Mount(rearKnee,"Canon_Gamuza_Rear"+suffix+"Shin");
            var hoof=GamuzaHoof().Mount(rearFoot,"Canon_Gamuza_Rear"+suffix+"Hoof");
            gamuzaRear.Add(new(hip,rearKnee,rearFoot,upper,shin,hoof,i));
        }
        GamuzaHead();
        RefreshGamuzaJoints();
    }

    void GamuzaHead()
    {
        var head=actor.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot");
        var brow=new BenihimeSkin();
        // Above iris/eyebrow expression only, not a replacement face.
        brow.Loft(GamuzaPale,12,new(.134f,.139f,.056f,0,-.147f),
            new(.170f,.188f,.063f,0,-.141f),new(.231f,.188f,.073f,0,-.102f),
            new(.276f,.116f,.049f,0,-.075f));
        gamuzaForehead=brow.Mount(head,"Canon_Gamuza_RamForehead");
        using var st=new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        void Tri(Vector3 a,Vector3 b,Vector3 c,Color tone)
        {st.SetColor(tone);st.AddVertex(a);st.AddVertex(b);st.AddVertex(c);}
        const int n=8;
        foreach(int side in new[]{-1,1})
        {
            Vector3 P(float x,float y,float z)=>new(side*x,y,z);
            var rows=new[]{P(.155f,.205f,-.060f),P(.285f,.331f,-.032f),
                P(.418f,.302f,.046f),P(.483f,.205f,.125f),
                P(.467f,.082f,.197f),P(.367f,.064f,.246f),
                P(.301f,.132f,.279f),P(.327f,Peak?.222f:.194f,.30f)};
            float[] widths=[.088f,.104f,.095f,.077f,.058f,.041f,.024f,.004f];
            var rings=new Vector3[rows.Length,n];
            for(int i=0;i<rows.Length;i++)
            {
                var axis=(rows[Math.Min(i+1,rows.Length-1)]-rows[Math.Max(0,i-1)]).Normalized();
                var x=axis.Cross(Vector3.Back).Normalized();if(x.LengthSquared()<.01f)x=Vector3.Right;
                var z=axis.Cross(x).Normalized();
                for(int j=0;j<n;j++)
                {
                    float a=j*Mathf.Tau/n;
                    rings[i,j]=rows[i]+(x*Mathf.Cos(a)+z*Mathf.Sin(a)*.79f)*widths[i];
                }
            }
            for(int i=0;i<rows.Length-1;i++)for(int j=0;j<n;j++)
            {
                int k=(j+1)%n;
                var tone=i%3==1?GamuzaShade:j%3==0?GamuzaPale:GamuzaBone;
                Tri(rings[i,j],rings[i,k],rings[i+1,k],tone);
                Tri(rings[i,j],rings[i+1,k],rings[i+1,j],tone);
            }
            int end=rows.Length-1;
            for(int j=1;j<n-1;j++)
            {
                Tri(rings[0,0],rings[0,j+1],rings[0,j],GamuzaShade);
                Tri(rings[end,0],rings[end,j],rings[end,j+1],GamuzaPale);
            }
        }
        gamuzaHorns=new MeshInstance3D{Name="Canon_Gamuza_RamHorns",Mesh=st.Commit(),
            MaterialOverride=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,CullMode=BaseMaterial3D.CullModeEnum.Disabled},
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,VisibilityRangeEnd=48};
        head.AddChild(gamuzaHorns);
    }

    internal void RefreshGamuzaJoints()
    {
        if(gamuzaPelvis==null)return;
        var l=actor.GamuzaLeg(0);var r=actor.GamuzaLeg(1);
        // Both foreleg hip positions already share the solved player gait.
        // This cosmetic connected rump follows their actual average.
        gamuzaPelvis.Position=(l.Thigh.Position+r.Thigh.Position)*.5f;
        foreach(var rear in gamuzaRear)
        {
            var src=actor.GamuzaLeg(1-rear.Side);
            int s=2*rear.Side-1;
            Vector3 Mirror(Vector3 v)=>new(-v.X,v.Y,v.Z);
            var thigh=Mirror(src.Knee.Position-src.Thigh.Position);
            var shin=Mirror(src.Foot.Position-src.Knee.Position);
            var hipPose=new Quaternion(Vector3.Down,thigh.Normalized());
            var shinPose=new Quaternion(Vector3.Down,shin.Normalized());
            rear.Hip.Position=new(s*.213f,0,.823f);
            rear.Hip.Quaternion=hipPose;
            rear.Knee.Position=Vector3.Down*thigh.Length();
            rear.Knee.Quaternion=hipPose.Inverse()*shinPose;
            rear.Foot.Position=Vector3.Down*shin.Length();
            var angles=src.Foot.Rotation;
            rear.Foot.Quaternion=shinPose.Inverse()*Quaternion.FromEuler(new(angles.X,-angles.Y,-angles.Z));
            rear.Upper.Scale=src.Thigh.Scale;
            rear.Shin.Scale=src.Knee.Scale;
            rear.Hoof.Scale=src.Foot.Scale;
        }
        if(gamuzaTail!=null)
        {
            float sway=(l.Foot.Position.Z-r.Foot.Position.Z)*.32f;
            gamuzaTail.Rotation=new(Mathf.Pi/2,.10f*Saturate(sway),.17f*Saturate(-sway));
            static float Saturate(float v)=>Mathf.Clamp(v,-1,1);
        }
    }

    void ShowGamuzaNativeLegs(bool show)
    {
        if(gamuzaHidden==!show)return;
        gamuzaHidden=!show;
        foreach(var (m,layers,shadow) in gamuzaOriginal)
        {
            if(!GodotObject.IsInstanceValid(m))continue;
            m.Layers=show?layers:0u;
            m.CastShadow=show?shadow:GeometryInstance3D.ShadowCastingSetting.Off;
        }
    }

    void MoveGamuza(float size)
    {
        if(gamuzaPelvis==null)return;
        float scale=Mathf.Max(.001f,size);
        gamuzaPelvis.Scale=Vector3.One*scale;
        foreach(var front in gamuzaFront)front.Mesh.Scale=Vector3.One*scale;
        if(gamuzaForehead!=null)gamuzaForehead.Scale=Vector3.One*scale;
        if(gamuzaHorns!=null)gamuzaHorns.Scale=Vector3.One*scale;
        // The exact original leg renderers and shadows return before fold
        // completes. The physical front joint nodes are never hidden.
        ShowGamuzaNativeLegs(size<.74f);
        RefreshGamuzaJoints();
    }

    void ClearGamuza()
    {
        ShowGamuzaNativeLegs(true);
        gamuzaOriginal.Clear();
        void Remove(Node3D? n)
        {
            if(!GodotObject.IsInstanceValid(n))return;
            n!.Hide();n.QueueFree();n.GetParent()?.RemoveChild(n);
        }
        foreach(var part in gamuzaFront)Remove(part.Mesh);
        gamuzaFront.Clear();gamuzaRear.Clear();
        Remove(gamuzaPelvis);Remove(gamuzaForehead);Remove(gamuzaHorns);
        gamuzaPelvis=null;gamuzaBody=null;gamuzaTail=null;gamuzaForehead=null;gamuzaHorns=null;gamuzaHidden=false;
    }
}
