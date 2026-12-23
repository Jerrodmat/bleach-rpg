using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // The Part 3 anime adds Uryu's reishi-wing scene (episode 30).
    // This is an original angular version for the existing playable peak,
    // not imported animation or a new move/power. Attach the wing roots to
    // the animated chest and the star ring to the actual head pivot.
    readonly List<(MeshInstance3D Part,int Side)> uryuPeakParts=[];

    void ClearUryuPeak()
    {
        foreach(var (part,_) in uryuPeakParts)
        {
            if(!GodotObject.IsInstanceValid(part))continue;
            part.QueueFree();
            part.GetParent()?.RemoveChild(part);
        }
        uryuPeakParts.Clear();
    }

    void MoveUryuPeak(float size,float speed)
    {
        foreach(var (part,side) in uryuPeakParts)
        {
            if(!GodotObject.IsInstanceValid(part))continue;
            part.Scale=Vector3.One*size;
            if(side==0)
            {
                // The halo rotates around the star's vertical axis, but
                // never drops through the hair or loses its joint anchor.
                part.Rotation=new(.20f,clock*.45f,0);
                continue;
            }
            float beat=Mathf.Sin(2.89f*clock+side*.18f);
            float fold=1-Mathf.Min(1,size);
            part.Rotation=new(.045f*beat,-side*(.11f+.13f*beat+.22f*speed+.88f*fold),
                side*(.055f*beat-.46f*fold));
        }
    }

    void MountUryuPeak(SurfaceTool art,Node3D joint,string name,int side,Vector3 anchor)
    {
        var part=new MeshInstance3D
        {
            Name=name,Mesh=art.Commit(),Position=anchor,
            MaterialOverride=new StandardMaterial3D
            {
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                CullMode=BaseMaterial3D.CullModeEnum.Disabled,
                VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true
            },
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,VisibilityRangeEnd=48
        };
        joint.AddChild(part);
        uryuPeakParts.Add((part,side));
    }

    static void UryuTri(SurfaceTool art,Vector3 a,Vector3 b,Vector3 c,Color tint)
    {
        if((b-a).Cross(c-a).LengthSquared()<.0000001f)return;
        art.SetColor(tint);
        art.AddVertex(a);art.AddVertex(b);art.AddVertex(c);
    }

    static void UryuQuad(SurfaceTool art,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint)
    {
        UryuTri(art,a,b,c,tint);
        UryuTri(art,a,c,d,tint);
    }

    void UryuPeakRegalia()
    {
        var azure=new Color("3699e3");
        var edgeBlue=new Color("a8ecff");
        var frost=new Color("edfaff");
        var deep=new Color("155698");
        // Six cut, long reishi arrow-feathers per wing. A folded diamond
        // cross-section catches white on the central ridge from either view,
        // while the dark contour and separated tips retain the silhouette.
        for(int side=-1;side<=1;side+=2)
        {
            using var wing=new SurfaceTool();
            wing.Begin(Mesh.PrimitiveType.Triangles);
            Vector3 P(float x,float y,float z)=>new(side*x,y,z);
            for(int i=0;i<6;i++)
            {
                float u=i/5f;
                var root=P(.025f+.055f*u,.08f-.29f*u,.015f);
                var wrist=P(.49f+.46f*u,.51f-.68f*u,.075f+.035f*u);
                var tip=P(.91f+.62f*u,.96f-1.58f*u,.16f+.10f*u);
                var axis=(tip-root).Normalized();
                var across=Vector3.Back.Cross(axis).Normalized();
                if(side<0)across=-across;
                float w=.12f-.046f*u;
                var outer=wrist+across*w;
                var inner=wrist-across*w;
                var ridge=wrist+Vector3.Back*.067f;
                var back=wrist+Vector3.Forward*.041f;
                UryuTri(wing,root,outer,ridge,azure);
                UryuTri(wing,outer,tip,ridge,frost);
                UryuTri(wing,tip,inner,ridge,edgeBlue);
                UryuTri(wing,inner,root,ridge,deep);
                UryuTri(wing,root,back,outer,edgeBlue);
                UryuTri(wing,outer,back,tip,azure);
                UryuTri(wing,tip,back,inner,frost);
                UryuTri(wing,inner,back,root,deep);
                // Inner ivory line is integral to the prism, not another
                // object or particle emitter. It stays behind the arms.
                var a=root.Lerp(ridge,.46f)+Vector3.Back*.004f;
                var b=tip.Lerp(ridge,.33f)+Vector3.Back*.004f;
                UryuTri(wing,a,b,ridge+across*.016f,frost);
            }
            // Small raised shoulder spine unifies the 6 vanes.
            var heel=P(.015f,.025f,0);
            var h1=P(.21f,.15f,.045f);
            var h2=P(.34f,.07f,.105f);
            var h3=P(.22f,-.20f,.065f);
            UryuTri(wing,heel,h1,h2,frost);
            UryuTri(wing,heel,h2,h3,azure);
            MountUryuPeak(wing,actor.Rig.UpperBodyPivot,
                side<0?"Canon_Uryu_LeftWing":"Canon_Uryu_RightWing",side,
                new(side*.17f,.50f,.225f));
        }

        // A hollow five-point reishi ring, not a filled badge in root-space.
        // The star ring above the head and rear wings are the usual form
        // language established in the official anime glossary.
        using var halo=new SurfaceTool();
        halo.Begin(Mesh.PrimitiveType.Triangles);
        Vector3 Ray(int i,float inner,float y)
        {
            float a=i*Mathf.Tau/10;
            float r=(i%2==0?.39f:.255f)*inner;
            return new(Mathf.Sin(a)*r,y,Mathf.Cos(a)*r);
        }
        for(int i=0;i<10;i++)
        {
            int j=(i+1)%10;
            var outerA=Ray(i,1,.022f);
            var outerB=Ray(j,1,.022f);
            var innerA=Ray(i,.80f,.022f);
            var innerB=Ray(j,.80f,.022f);
            var lowerA=Ray(i,1,-.022f);
            var lowerB=Ray(j,1,-.022f);
            var holeA=Ray(i,.80f,-.022f);
            var holeB=Ray(j,.80f,-.022f);
            UryuQuad(halo,outerA,outerB,innerB,innerA,frost);
            UryuQuad(halo,lowerA,holeA,holeB,lowerB,edgeBlue);
            UryuQuad(halo,outerA,lowerA,lowerB,outerB,azure);
            UryuQuad(halo,innerA,innerB,holeB,holeA,deep);
        }
        MountUryuPeak(halo,actor.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot"),
            "Canon_Uryu_StarRing",0,new(0,.48f,.015f));
    }
}
