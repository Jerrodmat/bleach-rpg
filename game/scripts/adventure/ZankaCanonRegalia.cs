using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // Connected six-sided cross sections deliberately create a slim burnt
    // katana, not the larger fiery Shikai's outline or a recolored cleaver.
    // All positions are visual weapon-local; nowhere are they read as range.
    readonly record struct ZankaRib(float Y,float Center,float HalfWidth,float Thick);
    void ZankaNoTachiCanon(Forge grip)
    {
        var charcoal=new Color("27252b");
        var slate=new Color("39363a");
        var dark=new Color("15141a");
        var fissure=new Color("121015");
        var cooledAsh=new Color("56484a");
        var glint=new Color("af9080");
        CanonGrip(grip,.42f,dark,new Color("5e4c43"));

        // Subtle erosion alternates the thickness and edge width. Avoid
        // huge broken teeth or lightning; this remains a fully coherent
        // katana edge with minor blackened damage and a tapered point.
        ZankaRib[] ribs=[
            new(.145f,0,.061f,.020f),new(.255f,.006f,.066f,.021f),
            new(.365f,.010f,.065f,.020f),new(.403f,.014f,.057f,.019f),
            new(.463f,.018f,.066f,.020f),new(.596f,.024f,.064f,.019f),
            new(.729f,.034f,.061f,.017f),new(.768f,.036f,.053f,.017f),
            new(.822f,.041f,.060f,.017f),new(.964f,.056f,.054f,.016f),
            new(1.085f,.069f,.050f,.015f),new(1.125f,.075f,.044f,.014f),
            new(1.203f,.087f,.046f,.014f),new(1.354f,.108f,.033f,.011f),
            new(1.475f,.135f,.004f,.0025f)
        ];
        var vertices=new List<Vector3>();
        var colors=new List<Color>();
        var indices=new List<int>();
        void V(Vector3 p,Color c){vertices.Add(p);colors.Add(c);}
        void T(int a,int b,int c){indices.Add(a);indices.Add(b);indices.Add(c);}
        for(int i=0;i<ribs.Length;i++)
        {
            var r=ribs[i];
            Color shade=i%3==1?slate:charcoal;
            // X describes blade thickness, Z describes curved cutting plane.
            V(new(0,r.Y,r.Center-r.HalfWidth),dark);
            V(new(r.Thick,r.Y,r.Center-r.HalfWidth*.48f),shade);
            V(new(r.Thick,r.Y,r.Center+r.HalfWidth*.52f),i%4==2?cooledAsh:charcoal);
            V(new(0,r.Y,r.Center+r.HalfWidth),i%4==0?cooledAsh:slate);
            V(new(-r.Thick,r.Y,r.Center+r.HalfWidth*.52f),i%4==2?cooledAsh:charcoal);
            V(new(-r.Thick,r.Y,r.Center-r.HalfWidth*.48f),shade);
        }
        for(int i=0;i<ribs.Length-1;i++)
        for(int j=0;j<6;j++)
        {
            int a=6*i+j,b=6*i+(j+1)%6;
            T(a,b,a+6);T(b,b+6,a+6);
        }
        int head=6*(ribs.Length-1);
        for(int j=1;j<5;j++){T(0,j+1,j);T(head,head+j,head+j+1);}

        // Points sampled on the actual continuous flat part of the steel
        // face. Both sides of blade receive dark recessed-looking geometry,
        // placed 1.6mm outward to avoid z fighting. No emissive cracks.
        Vector3 Face(float y,float u,int side)
        {
            int i=0;
            while(i<ribs.Length-2&&y>ribs[i+1].Y)i++;
            var a=ribs[i];var b=ribs[i+1];
            float t=Mathf.Clamp((y-a.Y)/(b.Y-a.Y),0,1);
            float z=Mathf.Lerp(a.Center,b.Center,t)+Mathf.Lerp(a.HalfWidth,b.HalfWidth,t)*u;
            return new(side*(Mathf.Lerp(a.Thick,b.Thick,t)+.0016f),y,z);
        }
        void Scar(int side,float y0,float u0,float y1,float u1,float w,Color c)
        {
            int n=vertices.Count;
            V(Face(y0,u0-w,side),c);V(Face(y0,u0+w,side),c);
            V(Face(y1,u1+w*.46f,side),c);V(Face(y1,u1-w*.46f,side),c);
            T(n,n+1,n+2);T(n,n+2,n+3);
        }
        foreach(int s in new[]{-1,1})
        {
            // Fracture bands are broken, angular and offset. Every branch
            // lies within the flat face's -0.48 to +0.52 section.
            foreach(float y in new[]{.385f,.60f,.83f,1.08f,1.27f})
            {
                float u=s*.035f;
                Scar(s,y-.025f,-.33f,y+.002f,u,.041f,fissure);
                Scar(s,y+.002f,u,y+.055f,.16f,.046f,fissure);
                Scar(s,y+.029f,.089f,y+.071f,-.16f,.025f,fissure);
                Scar(s,y+.001f,u,y-.015f,.36f,.032f,fissure);
                // Short muted mineral edge facet alongside a fracture.
                Scar(s,y+.015f,.24f,y+.052f,.32f,.018f,cooledAsh);
            }
            // Tiny local metal glints: fragmented, nonemissive and well
            // inside the outline. Deliberately no orange flame ribbon.
            Scar(s,.234f,.39f,.317f,.41f,.011f,glint);
            Scar(s,.927f,.37f,.969f,.39f,.009f,glint);
        }
        using var data=new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex]=vertices.ToArray();
        data[(int)Mesh.ArrayType.Color]=colors.ToArray();
        data[(int)Mesh.ArrayType.Index]=indices.ToArray();
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data);
        var blade=new MeshInstance3D{
            Name="Canon_Zanka_CharredEdge",Mesh=mesh,
            MaterialOverride=new StandardMaterial3D{
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,
                CullMode=BaseMaterial3D.CullModeEnum.Disabled},
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityRangeEnd=48
        };
        weapon.AddChild(blade);

        // Tiny traces at floor level, not a ring of flames or a secondary
        // attack footprint. SchoolStudio expects one root-owned mesh.
        var ash=new Forge();
        for(int i=0;i<7;i++)
        {
            float a=i*2.399963f;
            float r=.29f+.039f*i;
            var p=new Vector3(Mathf.Cos(a)*r,.08f+.021f*(i%3),Mathf.Sin(a)*r);
            var q=p+new Vector3(.024f*Mathf.Sin(a),.051f+.009f*(i%2),.031f*Mathf.Cos(a));
            ash.Stroke(p,q,.012f,.003f,i%3==0?cooledAsh:charcoal,slate);
        }
        CanonMountedPart(ash,actor.Root,"Canon_Zanka_QuietAsh");
    }
}
