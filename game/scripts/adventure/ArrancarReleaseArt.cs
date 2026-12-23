using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // Filled, controlled color masses and ink edges extend existing body shapes.
    // The collision capsule, animation data and save schema remain untouched.
    MeshInstance3D MaskSkin(Vector3[] boundary,Vector3 pin,Color shade,Color highlight)
    {
        using var st=new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for(int k=0;k<boundary.Length;k++)
        {
            var fold=shade.Lerp(highlight,.18f+.13f*Mathf.Sin(k*Mathf.Tau/boundary.Length));
            st.SetColor(highlight);st.AddVertex(pin);
            st.SetColor(fold);st.AddVertex(boundary[k]);
            st.SetColor(shade);st.AddVertex(boundary[(k+1)%boundary.Length]);
        }
        var shape=new MeshInstance3D
        {
            Mesh=st.Commit(),
            MaterialOverride=new StandardMaterial3D
            {
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                CullMode=BaseMaterial3D.CullModeEnum.Disabled,
                VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true
            },
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,VisibilityRangeEnd=48
        };
        root.AddChild(shape);
        return shape;
    }

    void PantherArmor()
    {
        var white=new Color("f5f5ee");
        var grey=new Color("a0b0bf");
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 P(float x,float y,float z=0)=>new(side*x,y,z);
            var plate=MaskSkin([P(.02f,.23f),P(.26f,.19f,-.02f),P(.32f,-.02f,.02f),
                P(.19f,-.19f,-.025f),P(.065f,-.13f,-.05f)],P(.15f,.045f,-.08f),grey,white);
            ornaments.Add((plate,new(0,1.35f,-.22f),MotionKind.Float,side));
            var fins=new Forge();
            for(int k=0;k<3;k++)
            {
                var basePoint=P(.06f+k*.035f,-.10f*k,.04f);
                var ridge=P(.16f+k*.05f,.085f-.10f*k,.10f+k*.04f);
                var tip=P(.36f+k*.04f,.21f-.10f*k,.26f);
                fins.Stroke(basePoint,ridge,.07f,.083f,grey,white);
                fins.Stroke(ridge,tip,.083f,0,white,edge);
            }
            Attach(fins,new(.33f*side,1.28f,.19f),MotionKind.Shield,side);
        }
    }

    void SharkArmor()
    {
        // A jaw-shaped white collar, black interior and pointed teeth.
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 P(float x,float y,float z=0)=>new(side*x,y,z);
            var collar=MaskSkin([P(.02f,.21f),P(.24f,.25f),P(.34f,.08f,.04f),
                P(.26f,-.15f,.055f),P(.14f,-.20f),P(.075f,-.08f)],P(.17f,.04f,-.08f),
                new Color("aebfce"),new Color("fffff4"));
            ornaments.Add((collar,new(0,1.52f,-.24f),MotionKind.Float,side));
            var teeth=new Forge();
            for(int i=0;i<4;i++)
            {
                var a=P(.10f+i*.047f,.205f-i*.041f);
                teeth.Stroke(a,a+P(.018f,-.115f,.00f),.023f,0,bone,Colors.White);
            }
            Attach(teeth,new(0,1.52f,-.32f),MotionKind.Float,side);
        }
    }

    void BatMembranes(bool second)
    {
        // Broad, scalloped membranes from bone joint to trailing edge.
        float span=second?2.15f:1.53f;
        float rise=second?.87f:.63f;
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 P(float x,float y,float z=0)=>new(side*x,y,z);
            var shoulder=Vector3.Zero;
            var elbow=P(span*.36f,rise*.65f,.05f);
            var apex=P(span*.62f,rise,.15f);
            // Ordered, non-overlapping narrow triangular patches, pinned at apex.
            Vector3[] contour=[shoulder,elbow,apex,P(span*.98f,rise*.38f,.24f),
                P(span*.88f,-.38f,.32f),P(span*.73f,-.12f,.28f),P(span*.62f,-.77f,.24f),
                P(span*.46f,-.41f,.21f),P(span*.32f,-.93f,.14f),
                P(span*.21f,-.48f,.12f),P(.045f,-.49f,.02f)];
            var dark=new Color(second?"080c15":"171423");
            var fold=new Color(second?"243a3d":"363342");
            var skin=MaskSkin(contour,P(span*.43f,.03f,.16f),dark,fold);
            var origin=new Vector3(.18f*side,1.58f,.24f);
            ornaments.Add((skin,origin,MotionKind.Flap,side));
            var ribs=new Forge();
            ribs.Stroke(shoulder,elbow,.065f,.105f,dark,fold);
            ribs.Stroke(elbow,apex,.105f,.07f,dark,fold);
            for(int i=3;i<contour.Length;i++)
            {
                if(i%2==0)ribs.Stroke(apex,contour[i],.038f,0,dark,fold);
                ribs.Stroke(contour[i-1],contour[i],.022f,.017f,dark,fold);
            }
            ribs.Stroke(apex,apex+P(.22f,.22f,.03f),.065f,0,
                second?dark:bone,second?fold:Colors.White);
            Attach(ribs,origin,MotionKind.Flap,side);
        }
    }

    void BatHide()
    {
        var dark=new Color("090e13");
        var green=new Color("167f69");
        var hide=MaskSkin([new(-.29f,.24f,0),new(.29f,.24f,0),new(.32f,-.10f,.02f),
            new(.17f,-.39f,.025f),new(-.17f,-.39f,.025f),new(-.32f,-.10f,.02f)],
            new(0,0,-.055f),dark,new Color("283432"));
        ornaments.Add((hide,new(0,1.36f,-.26f),MotionKind.Float,1));
        var mark=new Forge();
        for(int side=-1;side<=1;side+=2)
        {
            mark.Stroke(new(side*.12f,.19f,0),new(side*.075f,-.10f,-.015f),.029f,.018f,dark,green);
            mark.Stroke(new(side*.075f,-.10f,-.015f),new(side*.14f,-.32f,0),.018f,0,green,dark);
        }
        mark.Arc(new(0,.09f,-.025f),Vector3.Right*.075f,Vector3.Up*.075f,.012f,green,count:20);
        Attach(mark,new(0,1.36f,-.33f),MotionKind.Float,1);
    }
}
