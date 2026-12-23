using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // Tiburón's post-release greatblade. Original connected, swept shark
    // tooth geometry, with a flared hand guard and three recessed gill bands.
    // Uses the ordinary SpiritEdge hierarchy; it is not a second weapon,
    // tracer, skill, collision body or independently updated attachment.
    void TiburonBlade(bool rain,float growth)
    {
        var ivory=new Color("fff7e5");
        var flank=new Color("ccd8df");
        var shade=new Color("7f9eae");
        var dark=new Color("244556");
        var water=new Color(rain?"4acfff":"639baa");
        // y, left edge, right edge, raised face depth.
        // The three pairs of inset bands at .48/.515, .67/.705 and
        // .86/.895 physically recess both broad faces, not just decals.
        (float Y,float L,float R,float D,bool Gill)[] sections=
        [
            (-.20f,-.14f,.12f,.075f,false),
            (-.055f,-.195f,.18f,.12f,false),
            (.13f,-.145f,.16f,.116f,false),
            (.27f,-.235f,.255f,.103f,false),
            (.43f,-.34f,.325f,.093f,false),
            (.48f,-.343f,.32f,.035f,true),
            (.515f,-.343f,.315f,.035f,true),
            (.57f,-.337f,.31f,.092f,false),
            (.62f,-.327f,.30f,.09f,false),
            (.67f,-.32f,.29f,.033f,true),
            (.705f,-.315f,.28f,.033f,true),
            (.76f,-.30f,.265f,.087f,false),
            (.81f,-.289f,.25f,.082f,false),
            (.86f,-.276f,.235f,.030f,true),
            (.895f,-.265f,.225f,.030f,true),
            (.95f,-.25f,.210f,.076f,false),
            (1.10f,-.211f,.141f,.06f,false),
            (1.26f,-.16f,.07f,.045f,false),
            (1.40f,-.122f,-.015f,.024f,false),
            (1.51f,-.12f,-.115f,.003f,false)
        ];
        using var art=new SurfaceTool();
        art.Begin(Mesh.PrimitiveType.Triangles);
        var rings=new Vector3[sections.Length,6];
        for(int i=0;i<sections.Length;i++)
        {
            var s=sections[i];
            float y=s.Y<=.27f?s.Y:.27f+(s.Y-.27f)*(rain?.97f/1.24f:1);
            float left=s.L,right=s.R;
            float bevel=(right-left)*.19f;
            // Broad faces rise to two shoulder points; edge remains thin.
            // A slight diagonal at the shoulder corners reads as gills.
            float skew=s.Y>.32f && s.Y<1.0f?.018f:0;
            Vector3 P(float x,float h,float z)=>new(x*growth,h*growth,z*growth);
            rings[i,0]=P(left,y,0);
            rings[i,1]=P(left+bevel,y-skew,-s.D);
            rings[i,2]=P(right-bevel,y+skew,-s.D);
            rings[i,3]=P(right,y,0);
            rings[i,4]=P(right-bevel,y+skew,s.D);
            rings[i,5]=P(left+bevel,y-skew,s.D);
        }
        void Tri(Vector3 a,Vector3 b,Vector3 c,Color tint)
        {
            if((b-a).Cross(c-a).LengthSquared()<.000000000001f)return;
            art.SetColor(tint);art.AddVertex(a);art.AddVertex(b);art.AddVertex(c);
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint)
        {
            Tri(a,b,c,tint);Tri(a,c,d,tint);
        }

        for(int i=0;i<sections.Length-1;i++)
        {
            for(int j=0;j<6;j++)
            {
                int k=(j+1)%6;
                bool face=j is 1 or 4;
                bool groove=sections[i].Gill&&sections[i+1].Gill;
                bool slope=sections[i].Gill!=sections[i+1].Gill;
                Color paint=face
                    ? groove?water: slope?dark:ivory
                    : j is 0 or 5?flank:shade;
                // The recessed grooves remain surrounded by giant ivory
                // bevels; the edge does not become a saw or multiple blades.
                Quad(rings[i,j],rings[i,k],rings[i+1,k],rings[i+1,j],paint);
            }
        }
        for(int i=1;i<5;i++)
        {
            Tri(rings[0,0],rings[0,i+1],rings[0,i],shade);
            int end=sections.Length-1;
            Tri(rings[end,0],rings[end,i],rings[end,i+1],ivory);
        }
        var blade=new MeshInstance3D
        {
            Name="Canon_Tiburon_GilledTooth",
            Mesh=art.Commit(),
            MaterialOverride=new StandardMaterial3D
            {
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                CullMode=BaseMaterial3D.CullModeEnum.Disabled,
                VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true
            },
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,VisibilityRangeEnd=48
        };
        blade.SetMeta("canon_tiburon_tooth",true);
        weapon.AddChild(blade);
    }
}
