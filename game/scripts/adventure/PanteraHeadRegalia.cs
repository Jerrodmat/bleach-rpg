using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // Pantera's old MaskHorns were two generic root-space ornaments. The
    // feline ears and cheek edges are anatomy, so this single cosmetic mesh
    // must be mounted on the actual animated head instead of floating above it.
    MeshInstance3D? panteraHead;

    void ClearPanteraHead()
    {
        if(panteraHead is {} part && GodotObject.IsInstanceValid(part))
        {
            // Unparent immediately so rewearing a school in the same frame
            // cannot collide with the old node name or leave a second mask.
            part.QueueFree();
            part.GetParent()?.RemoveChild(part);
        }
        panteraHead=null;
    }

    void ScalePanteraHead(float open)
    {
        if(GodotObject.IsInstanceValid(panteraHead))
            panteraHead!.Scale=Vector3.One*Mathf.Max(.001f,open);
    }

    void PanteraHead()
    {
        if(PanteraHeadV2Enabled && TryPanteraHeadV2())return;
        var ivory=new Color("f4f4eb");
        var shade=new Color("94a3b4");
        var dark=new Color("23394d");
        var blue=new Color("4db8e2");
        using var st=new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        void Tri(Vector3 a,Vector3 b,Vector3 c,Color tone)
        {
            st.SetColor(tone);
            st.AddVertex(a);st.AddVertex(b);st.AddVertex(c);
        }

        for(int sign=-1;sign<=1;sign+=2)
        {
            Vector3 P(float x,float y,float z)=>new(sign*x,y,z);
            // Faceted ears lean back above the scalp. The triangular,
            // swept cat profile replaces the generic blunt horn rods.
            var inner=P(.105f,.154f,.015f);
            var outer=P(.238f,.145f,.035f);
            var spike=P(.292f,.485f,.075f);
            var rear=P(.175f,.192f,.124f);
            var ridge=P(.215f,.260f,.008f);
            Tri(inner,ridge,spike,ivory);
            Tri(inner,outer,ridge,shade);
            Tri(ridge,outer,spike,ivory);
            Tri(inner,spike,rear,shade);
            Tri(rear,spike,outer,dark);
            Tri(inner,rear,outer,shade);
            // Inset dark/cyan accent is bounded by the ivory edge. The hair
            // and wardrobe are not recolored; custom head/eye art stays alive.
            var i0=P(.157f,.200f,.002f);
            var i1=P(.220f,.207f,.006f);
            var i2=P(.268f,.409f,.045f);
            Tri(i0,i1,i2,dark);
            Tri(P(.174f,.217f,-.002f),P(.206f,.223f,.002f),P(.252f,.368f,.030f),blue);

            // A small bone plate framing the outside of the cheek, never
            // enclosing the face or crossing the iris/mouth expression.
            var p0=P(.154f,-.047f,-.165f);
            var p1=P(.224f,-.043f,-.132f);
            var p2=P(.248f,-.097f,-.086f);
            var p3=P(.166f,-.173f,-.107f);
            var fold=P(.203f,-.098f,-.178f);
            Tri(p0,p1,fold,ivory);
            Tri(p1,p2,fold,shade);
            Tri(p2,p3,fold,ivory);
            Tri(p3,p0,fold,shade);
            Tri(p0,P(.153f,-.077f,-.180f),fold,dark);
            Tri(P(.174f,-.118f,-.182f),P(.197f,-.109f,-.184f),p3,blue);
        }
        panteraHead=new MeshInstance3D
        {
            Name="Canon_Pantera_FelineHead",
            Mesh=st.Commit(),
            MaterialOverride=new StandardMaterial3D
            {
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                CullMode=BaseMaterial3D.CullModeEnum.Disabled,
                VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true
            },
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityRangeEnd=48
        };
        // Genuine joint parenting follows even when the current Pose runs
        // AFTER the release Tick, during fast movement or a visual hitstop.
        actor.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot").AddChild(panteraHead);
    }
}
