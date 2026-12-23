using Godot;

namespace Adventure;

// Salt Crown's authored ground wave. The existing Broken flag already
// opens a sixty-degree sector. Both the intact and fractured impact use
// the same authoritative radius and heading as the committed tell.
internal static class SaltCrownImpactArt
{
    static readonly Shader Paint=new(){Code="""
        shader_type spatial;
        render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
        uniform float phase=0.;
        void vertex() {
            VERTEX.xz*=mix(.1,1.0,smoothstep(0.,1.,phase));
        }
        void fragment() {
            ALBEDO=COLOR.rgb;
            EMISSION=COLOR.rgb*.18;
            ALPHA=COLOR.a*(1.-smoothstep(.57,1.,phase));
        }
        """};
    internal static void Draw(Node3D parent,Vector3 center,float heading,float radius,bool broken)
    {
        if(radius<=0||!float.IsFinite(radius))return;
        using var tool=new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        Color deep=new("954828"),gold=new("efc57c"),ivory=new("fff1c5");
        // Stay just outside the exact safe sector boundary to avoid painting
        // a danger triangle inside it due to floating point roundoff.
        float start=broken?Mathf.Pi/6+.001f:0;
        float stop=Mathf.Tau-start;
        int segments=broken?50:60;
        Vector3 At(float angle,float r,float y)=>Vector3.Forward.Rotated(Vector3.Up,angle)*r+Vector3.Up*y;
        void V(Vector3 p,Color c){tool.SetColor(c.SrgbToLinear());tool.AddVertex(p);}
        void Tri(Vector3 a,Vector3 b,Vector3 c,Color h){V(a,h);V(b,h);V(c,h);}
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color h){Tri(a,b,c,h);Tri(a,c,d,h);}
        for(int i=0;i<segments;i++)
        {
            float a=Mathf.Lerp(start,stop,i/(float)segments),b=Mathf.Lerp(start,stop,(i+1)/(float)segments);
            // A low broad sand-pressure band, a hard ivory outer edge, and
            // low original bone-like crests. Keep all vertices inside radius.
            Quad(At(a,radius*.72f,.09f),At(b,radius*.72f,.09f),
                At(b,radius*.94f,.12f),At(a,radius*.94f,.12f),new Color(deep,.61f));
            Quad(At(a,radius*.94f,.12f),At(b,radius*.94f,.12f),
                At(b,radius,.15f),At(a,radius,.15f),new Color(gold,.92f));
            if(i%2==0)
                Tri(At(a,radius*.87f,.15f),At(b,radius*.87f,.15f),
                    At((a+b)*.5f,radius*.965f,.48f+(i%3)*.07f),ivory);
        }
        var mat=new ShaderMaterial{Shader=Paint};mat.SetShaderParameter("phase",0f);
        var fx=new MeshInstance3D{Name="SaltCrown_Impact",Position=center,Rotation=Vector3.Up*heading,
            Mesh=tool.Commit(),MaterialOverride=mat,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            ExtraCullMargin=1};
        parent.AddChild(fx);
        var tween=fx.CreateTween();
        tween.TweenProperty(mat,"shader_parameter/phase",1f,.3f);
        tween.TweenCallback(Callable.From(fx.QueueFree));
    }
}
