using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // First angelic Ziliel / Jilliel appearance, authored original geometry.
    // No second bird form, intangibility, auto-hit, added beam trace or stat
    // change. Existing handheld gameplay focus and bow solver are retained.
    readonly record struct JillielPart(MeshInstance3D Part,int Side,int Tier);
    readonly List<JillielPart> jillielParts=[];

    void MountJilliel(SurfaceTool art,Node3D joint,string name,int side,int tier,Vector3 position)
    {
        var part=new MeshInstance3D{Name=name,Mesh=art.Commit(),Position=position,
            MaterialOverride=new StandardMaterial3D{
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                CullMode=BaseMaterial3D.CullModeEnum.Disabled,
                VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true},
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,VisibilityRangeEnd=48};
        joint.AddChild(part);jillielParts.Add(new(part,side,tier));
    }

    void ClearJilliel()
    {
        foreach(var item in jillielParts)
        {
            if(!GodotObject.IsInstanceValid(item.Part))continue;
            item.Part.Hide();item.Part.QueueFree();item.Part.GetParent()?.RemoveChild(item.Part);
        }
        jillielParts.Clear();
    }

    void MoveJilliel(float size,float speed)
    {
        foreach(var item in jillielParts)
        {
            var part=item.Part;
            if(!GodotObject.IsInstanceValid(part))continue;
            part.Scale=Vector3.One*size;
            float fold=1-Mathf.Min(1,size);
            if(item.Side==0)
            {
                if(item.Tier==0)part.Rotation=new(.14f,.25f*Mathf.Sin(clock*1.6f),0);
                continue;
            }
            float phase=Mathf.Sin(clock*2.75f+item.Tier*.44f+item.Side*.18f);
            part.Rotation=new(.055f*phase,-item.Side*(.10f+.07f*phase+.16f*speed+.31f*fold),
                -item.Side*(.51f+.43f*item.Tier+.058f*phase-.24f*fold));
        }
    }

    void JillielRegalia()
    {
        var upper=actor.Rig.UpperBodyPivot;
        var head=upper.GetNode<Node3D>("head_pivot");
        var shell=new Color("bae9ce");var white=new Color("f4fff1");
        var innerEdge=new Color("7bbd9d");var pale=new Color("d5f4dc");
        // Four distinct broad panels on each side. Three genuine open
        // apertures per panel are an economical stylization of the angelic
        // perforated wings, not a claim about canonical hole counts.
        // All aperture centers are empty through BOTH sides of the mesh.
        for(int s=-1;s<=1;s+=2)
        for(int tier=0;tier<4;tier++)
        {
            using var wing=new SurfaceTool();
            wing.Begin(Mesh.PrimitiveType.Triangles);
            const int around=24;
            const float begin=.30f,cell=.40f,thick=.035f;
            float Width(float y)=>.152f+.041f*Mathf.Sin(Mathf.Clamp((y-begin)/1.20f,0,1)*Mathf.Pi);
            for(int row=0;row<3;row++)
            {
                float cy=begin+(row+.5f)*cell;
                (Vector3 Outer,Vector3 Inner) At(int i,float z)
                {
                    float a=Mathf.Tau*(i%around)/around;
                    float x=Mathf.Cos(a),y=Mathf.Sin(a);
                    float q=Mathf.Max(Mathf.Abs(x),Mathf.Abs(y));
                    float yy=cy+y/q*(cell*.5f);
                    return(new Vector3(x/q*Width(yy),yy,z),new Vector3(x*.082f,cy+y*.108f,z));
                }
                for(int i=0;i<around;i++)
                {
                    var a=At(i,thick);var b=At(i+1,thick);
                    var c=At(i,-thick);var d=At(i+1,-thick);
                    UryuQuad(wing,a.Outer,b.Outer,b.Inner,a.Inner,i%3==0?white:shell);
                    UryuQuad(wing,c.Outer,c.Inner,d.Inner,d.Outer,pale);
                    UryuQuad(wing,a.Inner,b.Inner,d.Inner,c.Inner,innerEdge);
                    // Close the side rims. Joining adjacent cell strips is
                    // intentional; never cap or fill the open inner ring.
                    UryuQuad(wing,a.Outer,c.Outer,d.Outer,b.Outer,innerEdge);
                }
            }
            float low=Width(begin),high=Width(begin+3*cell);
            foreach(float z in new[]{thick,-thick})
            {
                UryuQuad(wing,new(-.036f,0,z),new(.036f,0,z),
                    new(low,begin,z),new(-low,begin,z),shell);
                UryuTri(wing,new(-high,begin+3*cell,z),new(high,begin+3*cell,z),
                    new(0,1.83f,z),white);
            }
            UryuQuad(wing,new(-.036f,0,thick),new(-low,begin,thick),
                new(-low,begin,-thick),new(-.036f,0,-thick),innerEdge);
            UryuQuad(wing,new(.036f,0,thick),new(.036f,0,-thick),
                new(low,begin,-thick),new(low,begin,thick),innerEdge);
            UryuQuad(wing,new(-high,1.50f,thick),new(-high,1.50f,-thick),
                new(0,1.83f,-thick),new(0,1.83f,thick),innerEdge);
            UryuQuad(wing,new(high,1.50f,thick),new(0,1.83f,thick),
                new(0,1.83f,-thick),new(high,1.50f,-thick),innerEdge);
            MountJilliel(wing,upper,$"Canon_Jilliel_{(s<0?"L":"R")}{tier}",s,tier,
                new(s*(.13f+.055f*tier),.50f-.10f*tier,.25f+.05f*tier));
        }

        // A simple hovering round crown with an actual hollow center,
        // deliberately different to Uryu's five-point star.
        using var halo=new SurfaceTool();halo.Begin(Mesh.PrimitiveType.Triangles);
        Vector3 Ring(int i,float r,float y)=>new(Mathf.Cos(Mathf.Tau*i/36)*r,y,Mathf.Sin(Mathf.Tau*i/36)*r);
        for(int i=0;i<36;i++)
        {
            var a=Ring(i,.35f,.022f);var b=Ring(i+1,.35f,.022f);
            var c=Ring(i,.30f,.022f);var d=Ring(i+1,.30f,.022f);
            var e=Ring(i,.35f,-.022f);var f=Ring(i+1,.35f,-.022f);
            var g=Ring(i,.30f,-.022f);var h=Ring(i+1,.30f,-.022f);
            UryuQuad(halo,a,b,d,c,white);UryuQuad(halo,e,g,h,f,pale);
            UryuQuad(halo,a,e,f,b,innerEdge);UryuQuad(halo,c,d,h,g,shell);
        }
        MountJilliel(halo,head,"Canon_Jilliel_Halo",0,0,new(0,.54f,.035f));

        // A pale, open-front ceremonial mantle, rather than a renamed
        // generic pair of floating wing crests. Keep the custom face, feet
        // and arms readable and preserve the original outfit underneath.
        using var robe=new SurfaceTool();robe.Begin(Mesh.PrimitiveType.Triangles);
        for(int i=0;i<12;i++)
        {
            float a=-1.20f+i*2.4f/12,b=-1.20f+(i+1)*2.4f/12;
            Vector3 P(float t,float y,float w,float d)=>new(Mathf.Sin(t)*w,y,Mathf.Cos(t)*d);
            var a0=P(a,.66f,.23f,.205f);var b0=P(b,.66f,.23f,.205f);
            var a1=P(a,.24f,.30f,.235f);var b1=P(b,.24f,.30f,.235f);
            var a2=P(a,-.48f,.40f,.29f);var b2=P(b,-.48f,.40f,.29f);
            UryuQuad(robe,a0,b0,b1,a1,i%2==0?white:pale);
            UryuQuad(robe,a1,b1,b2,a2,i%2==0?pale:shell);
        }
        MountJilliel(robe,upper,"Canon_Jilliel_Mantle",0,1,Vector3.Zero);
    }
}
