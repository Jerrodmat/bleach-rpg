using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    Node3D? demiHorn;
    MeshInstance3D? demiMark;

    void ClearDemiAnatomy()
    {
        if(GodotObject.IsInstanceValid(demiHorn))
        {
            demiHorn!.Hide();
            demiHorn.QueueFree();
            demiHorn.GetParent()?.RemoveChild(demiHorn);
        }
        if(GodotObject.IsInstanceValid(demiMark))
        {
            demiMark!.Hide();
            demiMark.QueueFree();
            demiMark.GetParent()?.RemoveChild(demiMark);
        }
        demiHorn=null;demiMark=null;
    }

    void ScaleDemiAnatomy(float open)
    {
        if(GodotObject.IsInstanceValid(demiHorn))demiHorn!.Scale=Vector3.One*Mathf.Max(.001f,open);
        if(GodotObject.IsInstanceValid(demiMark))demiMark!.Visible=open>.72f;
    }

    void DemiAnatomy()
    {
        // The single horn persists in the observed combined Bankai too.
        // This is not complete Hollowfication
        // or the anime's later two-horn Blood Chain. Keep the custom face.
        var head=actor.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot");
        var ivory=new Color("eee8d9");
        var clay=new Color("a69b8c");
        var white=new Color("fff9ec");
        var horn=new Forge();
        var foot=new Vector3(-.145f,.125f,-.11f);
        var knuckle=new Vector3(-.204f,.280f,-.145f);
        var bend=new Vector3(-.245f,.455f,-.195f);
        var taper=new Vector3(-.270f,.610f,-.285f);
        var tip=new Vector3(-.250f,.715f,-.377f);
        horn.Stroke(foot,knuckle,.096f,.091f,clay,ivory,Vector3.Back);
        horn.Stroke(knuckle,bend,.091f,.064f,ivory,white,Vector3.Back);
        horn.Stroke(bend,taper,.064f,.032f,ivory,white,Vector3.Back);
        horn.Stroke(taper,tip,.032f,0,ivory,white,Vector3.Back);
        horn.Stroke(knuckle+Vector3.Forward*.031f,bend+Vector3.Forward*.023f,.018f,.015f,white,white);
        horn.Stroke(bend+Vector3.Forward*.023f,tip,.015f,0,white,white);
        demiHorn=horn.Mount(head);
        demiHorn.Name="Canon_DemiHollow_SingleHorn";

        // Skin-following original ink strokes. Use the same actual face
        // projection as the avatar portrait; no hard-coded floating plane,
        // no eye overlay and no changes to the expression or saved dye.
        using var st=new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        int count=0;
        var black=new Color("11101a");
        void Tri(Vector2 a,Vector2 b,Vector2 c)
        {
            float ab=a.DistanceSquaredTo(b),bc=b.DistanceSquaredTo(c),ca=c.DistanceSquaredTo(a);
            if(Mathf.Max(ab,Mathf.Max(bc,ca))>.014f*.014f)
            {
                if(bc>ab&&bc>=ca)(a,b,c)=(b,c,a);
                else if(ca>ab&&ca>bc)(a,b,c)=(c,a,b);
                Vector2 mid=(a+b)*.5f;
                Tri(a,mid,c);Tri(mid,b,c);return;
            }
            if(actor.ProjectDemiMark(a,.010f) is not {} x ||
                actor.ProjectDemiMark(b,.010f) is not {} y ||
                actor.ProjectDemiMark(c,.010f) is not {} z)return;
            if((y-x).Cross(z-x).LengthSquared()<.000000001f)return;
            st.SetColor(black);
            st.AddVertex(x);st.AddVertex(y);st.AddVertex(z);
            count++;
        }
        void Mark(params Vector2[] points)
        {
            int[] indices=Geometry2D.TriangulatePolygon(points);
            for(int i=0;i<indices.Length;i+=3)
                Tri(points[indices[i]],points[indices[i+1]],points[indices[i+2]]);
        }
        // Tapered marks around the left forehead, temple and cheek. Preserve
        // the actual blinking iris and eyebrow/eyelid geometry.
        Mark(new(-.145f,.145f),new(-.117f,.158f),new(-.100f,.114f),
            new(-.086f,.071f),new(-.115f,.077f),new(-.139f,.104f));
        Mark(new(-.163f,.056f),new(-.145f,.075f),new(-.132f,.039f),
            new(-.151f,.009f),new(-.156f,-.019f),new(-.166f,.006f));
        Mark(new(-.155f,-.043f),new(-.126f,-.034f),new(-.139f,-.071f),
            new(-.110f,-.124f),new(-.084f,-.151f),new(-.127f,-.130f),new(-.151f,-.084f));
        if(count==0)return;
        demiMark=new MeshInstance3D
        {
            Name="Canon_DemiHollow_FacialInk",Mesh=st.Commit(),
            MaterialOverride=new StandardMaterial3D{
                VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                CullMode=BaseMaterial3D.CullModeEnum.Disabled},
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityRangeEnd=40
        };
        head.AddChild(demiMark);
    }
}
