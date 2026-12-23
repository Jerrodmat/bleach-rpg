using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    int forniNamedArt;
    internal bool ForniNamedCast=>forniNamedArt is 11 or 12&&Skill==1&&Swing>0&&
        defense==Defense.None&&!Dashing&&RegaliaFx?.FornicarasOwned==true;
    internal void CueForniNamedPose(int id)
    {
        forniNamedArt=id;
        RegaliaFx?.RefreshFornicaras();
    }
    internal void ClearForniNamedPose()=>forniNamedArt=0;
    internal Node3D ForniPalmParent=>useSkeleton?bones:elbows[0];
    internal Node3D MakeForniPalm()
    {
        if(useSkeleton)
        {
            var palm=new BoneAttachment3D{Name="FornicarasLeftPalm"};
            bones.AddChild(palm);
            palm.BoneIdx=limbs[0].Hand;
            palm.Transform=bones.GetBoneGlobalPose(limbs[0].Hand);
            return palm;
        }
        var classic=new Node3D{Name="FornicarasLeftPalm",Position=new(0,-.239f,-.105f),
            Rotation=new(.23f,-.14f,.10f)};
        elbows[0].AddChild(classic);
        return classic;
    }
    static Key ForniKey(Vector3 torso,Vector3 hips,Vector3 right,Vector3 left,Vector2 bend,Vector3 grip)=>
        new(0,torso,hips,right,left,bend,grip);
    // Same existing admitted Shot animation key times. Instead of a
    // generic open palm attack, present the tiny puppet in the real left
    // hand; existing right-hand regalia/actual basic attacks remain intact.
    static readonly Key[] ForniOpeningMotion=Cast(
        ForniKey(new(-4,16,-6),new(-5,0,-17),new(12,-10,31),new(21,-18,-27),new(31,60),new(-19,-50,0)),
        ForniKey(new(-12,-15,11),new(-12,1,-26),new(-14,-8,37),new(37,8,-22),new(64,84),new(-11,-63,0)),
        ForniKey(new(-7,-26,7),new(-10,14,-31),new(-21,4,46),new(59,28,-25),new(44,76),new(-8,-81,0)),
        ForniKey(new(3,-18,9),new(-8,8,-23),new(7,-12,39),new(49,21,-31),new(38,79),new(-8,-60,0)),
        ForniKey(new(-4,16,-6),new(-5,0,-17),new(12,-10,31),new(21,-18,-27),new(31,60),new(-19,-50,0)));
    static readonly Key[] ForniFinalMotion=Cast(
        ForniKey(new(-4,16,-6),new(-5,0,-17),new(12,-10,31),new(21,-18,-27),new(31,60),new(-19,-50,0)),
        ForniKey(new(9,-35,14),new(-12,4,-24),new(-25,-19,49),new(75,7,-20),new(65,80),new(-26,-88,0)),
        ForniKey(new(-18,14,-9),new(-18,16,-35),new(30,-32,28),new(55,36,-27),new(38,93),new(-18,-49,0)),
        ForniKey(new(-3,23,-14),new(-11,10,-21),new(17,-16,32),new(46,16,-20),new(29,80),new(-13,-39,0)),
        ForniKey(new(-4,16,-6),new(-5,0,-17),new(12,-10,31),new(21,-18,-27),new(31,60),new(-19,-50,0)));
    Key[] ForniMotion=>forniNamedArt==12?ForniFinalMotion:ForniOpeningMotion;
}

internal sealed partial class ReleaseRegalia
{
    sealed record ForniLobe(Node3D Joint,MeshInstance3D Mesh,Vector3 Anchor,int Side,bool Lower);
    readonly List<ForniLobe> forniLobes=[];
    MeshInstance3D? forniBack,forniDoll;
    Node3D? forniPalm;
    float forniOpen;
    internal bool FornicarasOwned=>!Ending&&forniBack!=null&&forniPalm!=null&&forniDoll!=null&&forniLobes.Count==4;

    static readonly Color ForniIvory=new("ebdfd8"),ForniRose=new("d77eb5"),
        ForniPale=new("fff0ed"),ForniInk=new("432643"),ForniDeep=new("80506e");

    // Four fleshy petal lobes, each a closed 3D bent surface with depth
    // and organic tendrils, directly connected to actual torso/back.
    MeshInstance3D ForniPetal(Node3D joint,int side,bool lower,float grow)
    {
        var st=new SurfaceTool();st.Begin(Mesh.PrimitiveType.Triangles);
        void Tri(Vector3 a,Vector3 b,Vector3 c,Color col)
        {
            st.SetColor(col);st.AddVertex(a);st.SetColor(col);st.AddVertex(b);st.SetColor(col);st.AddVertex(c);
        }
        Vector3 P(float x,float y,float z)=>new(x*side*grow,y*grow,z*grow);
        Vector3[] body=lower?
            [P(0,0,0),P(.24f,-.16f,.08f),P(.54f,-.30f,.19f),P(.83f,-.45f,.34f),P(1.08f,-.55f,.42f),P(1.23f,-.48f,.47f)]:
            [P(0,0,0),P(.22f,.20f,.11f),P(.48f,.40f,.22f),P(.78f,.57f,.28f),P(1.00f,.76f,.37f),P(1.13f,.93f,.38f)];
        void Tube(Vector3[] route,float[] width,float[] depth,int sides,bool shell)
        {
            var rings=new Vector3[route.Length,sides];
            for(int j=0;j<route.Length;j++)
            {
                var axis=(route[Math.Min(j+1,route.Length-1)]-route[Math.Max(0,j-1)]).Normalized();
                var u=axis.Cross(Vector3.Back).Normalized();
                if(u.LengthSquared()<.01f)u=Vector3.Right;
                var v=u.Cross(axis).Normalized();
                if(v.Z<0)v=-v;
                for(int i=0;i<sides;i++)
                {
                    float a=Mathf.Tau*i/sides;
                    rings[j,i]=route[j]+u*Mathf.Cos(a)*width[j]*grow+v*Mathf.Sin(a)*depth[j]*grow;
                }
            }
            for(int row=0;row<route.Length-1;row++)for(int i=0;i<sides;i++)
            {
                int n=(i+1)%sides;
                var col=shell?(i>=sides/2?ForniRose:i%3==0?ForniPale:ForniIvory):
                    row==route.Length-2?ForniInk:i%2==0?ForniDeep:ForniRose;
                Tri(rings[row,i],rings[row,n],rings[row+1,n],col);
                Tri(rings[row,i],rings[row+1,n],rings[row+1,i],col);
            }
            int end=route.Length-1;
            for(int i=1;i<sides-1;i++)
            {
                Tri(rings[0,0],rings[0,i+1],rings[0,i],ForniIvory);
                Tri(rings[end,0],rings[end,i],rings[end,i+1],ForniDeep);
            }
        }
        Tube(body,[.084f,.150f,.245f,.235f,.152f,.062f],
            [.060f,.091f,.112f,.118f,.090f,.039f],10,true);
        // Two dark, tapering sensory extensions visibly join the end of
        // each fleshy lobe. They are not extra player limbs or hit zones.
        var end=body[^1];var axisEnd=(end-body[^2]).Normalized();
        var bend=axisEnd.Cross(Vector3.Back).Normalized();
        for(int s=-1;s<=1;s+=2)
        {
            Vector3[] tail=[end+bend*s*.032f*grow,end+axisEnd*.17f*grow+bend*s*.10f*grow+Vector3.Back*.038f*grow,
                end+axisEnd*.25f*grow+bend*s*.18f*grow+Vector3.Back*.078f*grow,
                end+axisEnd*.31f*grow+bend*s*.13f*grow+Vector3.Back*.12f*grow];
            Tube(tail,[.041f,.035f,.018f,.003f],[.032f,.027f,.015f,.003f],6,false);
        }
        var mesh=st.Commit();
        var part=new MeshInstance3D{Name="Canon_Fornicaras_"+(side<0?"Left":"Right")+(lower?"Low":"High"),
            Mesh=mesh,MaterialOverride=new StandardMaterial3D{
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,VertexColorUseAsAlbedo=true,
                VertexColorIsSrgb=true,CullMode=BaseMaterial3D.CullModeEnum.Disabled},
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,VisibilityRangeEnd=48};
        joint.AddChild(part);
        return part;
    }

    void FornicarasCanon()
    {
        var upper=actor.Rig.UpperBodyPivot;
        float grow=Peak?1.13f:1;
        // A fitted compact central attachment plate covers every lobe root,
        // following existing torso curves (the actual body remains visible).
        var back=new BenihimeSkin();
        back.Loft(ForniIvory,14,new(.13f,.115f,.075f,0,.168f),new(.23f,.197f,.109f,0,.182f),
            new(.38f,.247f,.123f,0,.193f),new(.54f,.232f,.111f,0,.177f),
            new(.65f,.145f,.083f,0,.155f),new(.69f,.081f,.059f,0,.13f));
        back.Loft(ForniDeep,10,new(.20f,.046f,.025f,0,.281f),new(.35f,.071f,.036f,0,.306f),
            new(.54f,.043f,.024f,0,.280f));
        forniBack=back.Mount(upper,"Canon_Fornicaras_Back");
        foreach(int side in new[]{-1,1})foreach(bool lower in new[]{false,true})
        {
            var anchor=new Vector3(side*(lower?.142f:.162f),lower?.27f:.53f,.265f);
            var joint=new Node3D{Name="FornicarasLobe"+(side<0?"L":"R")+(lower?"Low":"High"),Position=anchor};
            upper.AddChild(joint);
            forniLobes.Add(new(joint,ForniPetal(joint,side,lower,grow),anchor,side,lower));
        }

        // A stylized non-graphic spirit puppet held by the actual LEFT
        // palm only on real admitted named arts. No representation of
        // internal organs, body control, summoned copies, or extra impact.
        forniPalm=actor.MakeForniPalm();
        var doll=new BenihimeSkin();
        doll.Loft(ForniIvory,10,new(-.083f,.044f,.040f),new(-.035f,.057f,.052f),
            new(.061f,.060f,.049f),new(.109f,.045f,.039f));
        doll.Loft(ForniPale,12,new(.087f,.032f,.030f),new(.127f,.078f,.070f),
            new(.209f,.085f,.075f),new(.265f,.051f,.045f),new(.281f,.012f,.010f));
        foreach(int side in new[]{-1,1})
        {
            doll.Bar(new(side*.040f,.071f,0),new(side*.108f,.020f,-.008f),.032f,.024f,ForniIvory);
            doll.Bar(new(side*.108f,.020f,-.008f),new(side*.138f,-.026f,-.015f),.024f,.016f,ForniRose);
            doll.Bar(new(side*.028f,-.072f,0),new(side*.057f,-.163f,.016f),.034f,.024f,ForniIvory);
            doll.Bar(new(side*.057f,-.163f,.016f),new(side*.061f,-.190f,-.007f),.024f,.018f,ForniRose);
            // Small button eye and a gold/rose scarf-like seam, no gore.
            doll.Bar(new(side*.031f,.179f,-.070f),new(side*.031f,.198f,-.069f),.011f,.010f,ForniInk);
            doll.Bar(new(side*.039f,.092f,-.018f),new(side*.009f,.072f,-.048f),.015f,.009f,ForniRose);
        }
        for(int i=0;i<3;i++)
        {
            float y=-.037f+i*.038f;
            doll.Bar(new(-.019f,y,-.047f),new(.019f,y+.008f,-.046f),.006f,.006f,ForniDeep);
        }
        forniDoll=doll.Mount(forniPalm,"Canon_Fornicaras_Doll");
        forniDoll.Position=new(-.024f,-.067f,.003f);
        forniDoll.Rotation=new(-Mathf.Pi/2,0,0);
        forniDoll.Visible=false;
    }

    void MoveFornicaras(float size,float speed)
    {
        forniOpen=Mathf.Max(.001f,size);
        if(forniBack==null)return;
        forniBack.Scale=Vector3.One*forniOpen;
        if(forniDoll!=null)forniDoll.Scale=Vector3.One*forniOpen;
        foreach(var l in forniLobes)
        {
            l.Joint.Position=l.Anchor*forniOpen;
            l.Joint.Scale=Vector3.One*forniOpen;
            float pulse=Mathf.Sin(clock*2.9f+(l.Lower?1.3f:0));
            l.Joint.Rotation=new(.061f*pulse, l.Side*(.11f*pulse+.34f*speed+.82f*(1-size)),
                l.Side*((l.Lower?-.09f:.075f)*pulse+(l.Lower?.32f:-.32f)*(1-size)));
        }
        RefreshFornicaras();
    }
    internal void RefreshFornicaras()
    {
        if(forniDoll!=null)forniDoll.Visible=!Ending&&forniOpen>.55f&&actor.ForniNamedCast;
    }
    void ClearFornicaras()
    {
        if(forniBack==null&&forniPalm==null)return;
        actor.ClearForniNamedPose();
        void Remove(Node3D? n)
        {
            if(!GodotObject.IsInstanceValid(n))return;
            n!.Hide();n.QueueFree();n.GetParent()?.RemoveChild(n);
        }
        foreach(var l in forniLobes)Remove(l.Joint);
        forniLobes.Clear();Remove(forniBack);Remove(forniPalm);
        forniBack=null;forniPalm=null;forniDoll=null;forniOpen=0;
    }
}
