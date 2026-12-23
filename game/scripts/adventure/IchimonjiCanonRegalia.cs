using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // Calligraphy brush anatomy, not a sword with another colored trail.
    // The black release is a flattened wet brush-edge; the white Shin'uchi
    // is a larger round tuft with independent faceted bristle ridges.
    readonly record struct BrushRib(float Y,float XRadius,float ZRadius,float Z=0);

    sealed class BrushBody
    {
        readonly List<Vector3> vertices=[];
        readonly List<Color> colors=[];
        readonly List<int> indices=[];
        void V(Vector3 p,Color c){vertices.Add(p);colors.Add(c);}
        void T(int a,int b,int c){indices.Add(a);indices.Add(b);indices.Add(c);}
        static Vector3 P(BrushRib r,float angle,bool fluted,bool wide,float raise=0)
        {
            float rib=fluted?1+(wide?.065f:.105f)*Mathf.Cos((wide?6:8)*angle):1;
            return new(Mathf.Cos(angle)*(r.XRadius*rib+raise),r.Y,
                r.Z+Mathf.Sin(angle)*(r.ZRadius*rib+raise));
        }

        // Continuous indexed section mesh with closed cap fans. Tiny
        // nonzero end rings keep actual triangle areas nondegenerate.
        public void Loft(BrushRib[] rows,int sides,Color low,Color ridge,bool fluted=false,bool wide=false)
        {
            int first=vertices.Count;
            for(int row=0;row<rows.Length;row++)
            for(int i=0;i<sides;i++)
            {
                float a=Mathf.Tau*i/sides;
                float light=.25f+.40f*(1+Mathf.Cos(a+.62f))*.5f;
                if(fluted)light+=.25f*(1+Mathf.Cos((wide?6:8)*a))*.5f;
                V(P(rows[row],a,fluted,wide),low.Lerp(ridge,light));
            }
            for(int r=0;r<rows.Length-1;r++)
            for(int i=0;i<sides;i++)
            {
                int a=first+r*sides+i,b=first+r*sides+(i+1)%sides;
                T(a,b,a+sides);T(b,b+sides,a+sides);
            }
            int floor=vertices.Count;V(new(0,rows[0].Y,rows[0].Z),low);
            int last=first+(rows.Length-1)*sides;
            int top=vertices.Count;V(new(0,rows[^1].Y,rows[^1].Z),low);
            for(int i=0;i<sides;i++)
            {
                int j=(i+1)%sides;
                T(floor,first+j,first+i);T(top,last+i,last+j);
            }
        }

        // Actual relief ribbons taper down the tuft; no texture/emissive
        // substitute or separate per-hair particle nodes. Sample at the
        // same y positions as the solid body, slightly above its surface.
        public void Ridges(BrushRib[] rows,bool wide,Color low,Color highlight)
        {
            int n=wide?6:8;
            for(int i=0;i<n;i++)
            {
                float a=i*Mathf.Tau/n;
                for(int k=0;k<rows.Length-1;k++)
                {
                    float t=k/(float)(rows.Length-1),u=(k+1)/(float)(rows.Length-1);
                    float width=(wide?.095f:.14f)*(1-.83f*t),next=(wide?.095f:.14f)*(1-.83f*u);
                    // Small angular drift toward the nib rather than an
                    // array of perfectly mechanical straight grooves.
                    float b=a+.08f*Mathf.Sin(t*Mathf.Pi),c=a+.08f*Mathf.Sin(u*Mathf.Pi);
                    int baseIndex=vertices.Count;
                    V(P(rows[k],b-width,true,wide,.003f),low);
                    V(P(rows[k],b+width,true,wide,.003f),highlight);
                    V(P(rows[k+1],c+next,true,wide,.003f*(1-.8f*u)),highlight);
                    V(P(rows[k+1],c-next,true,wide,.003f*(1-.8f*u)),low);
                    T(baseIndex,baseIndex+1,baseIndex+2);T(baseIndex,baseIndex+2,baseIndex+3);
                }
            }
        }

        public MeshInstance3D Mount(Node3D parent,string name)
        {
            using var d=new Godot.Collections.Array();
            d.Resize((int)Mesh.ArrayType.Max);
            d[(int)Mesh.ArrayType.Vertex]=vertices.ToArray();
            d[(int)Mesh.ArrayType.Color]=colors.ToArray();
            d[(int)Mesh.ArrayType.Index]=indices.ToArray();
            var mesh=new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,d);
            var part=new MeshInstance3D{
                Name=name,Mesh=mesh,
                MaterialOverride=new StandardMaterial3D{
                    ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                    CullMode=BaseMaterial3D.CullModeEnum.Disabled,
                    VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true},
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,VisibilityRangeEnd=48
            };
            parent.AddChild(part);
            return part;
        }
    }

    void IchimonjiCanon(Forge handle)
    {
        var lacquer=new Color("24212a");
        var wood=new Color("574440");
        var brass=new Color("97805d");
        var binding=Peak?new Color("d6cdba"):new Color("514b55");
        var inkBlack=new Color("191820");
        var wetBlack=new Color("413d49");
        var paperIvory=new Color("fff1d8");
        var paleShadow=new Color("beb29c");
        // No fantasy tsuba or sword crosspiece. Narrow hand-held shaft
        // with subtle material bands; upper shaft/head continue seamlessly.
        handle.Stroke(Vector3.Down*.47f,Vector3.Down*.27f,.044f,.048f,wood,brass,Vector3.Right);
        handle.Stroke(Vector3.Down*.27f,Vector3.Up*.125f,.048f,.049f,lacquer,wood,Vector3.Right);
        handle.Arc(Vector3.Down*.425f,Vector3.Right*.045f,Vector3.Back*.046f,.009f,brass,count:14);
        for(int i=0;i<5;i++)
            handle.Arc(Vector3.Up*(.09f-i*.077f),Vector3.Right*.049f,Vector3.Back*.050f,.008f,binding,count:12);

        var brush=new BrushBody();
        // Solid circular lacquer shaft, narrow relative to the massive
        // tuft and actually round in cross section from rear/side.
        brush.Loft([new(.105f,.047f,.047f),new(.165f,.052f,.052f),
            new(.47f,.051f,.051f),new(.70f,.052f,.052f),
            new(.85f,.058f,.058f)],14,lacquer,wood);
        // Ferrule assembly: broad lower cuff, inset tie and upper cap.
        brush.Loft([new(.755f,.054f,.054f),new(.774f,.088f,.088f),
            new(.811f,.088f,.088f),new(.828f,.076f,.076f),
            new(.908f,.078f,.078f),new(.926f,.085f,.085f),
            new(.961f,.082f,.082f)],16,lacquer,brass);
        brush.Loft([new(.829f,.080f,.080f),new(.846f,.085f,.085f),
            new(.882f,.085f,.085f),new(.900f,.080f,.080f)],16,wood,binding);

        if(!Peak)
        {
            // The dark release reads as a broad, flattened calligraphic
            // nib: wet ink mass, very little thickness, leaning black tip.
            BrushRib[] darkRows=[
                new(.938f,.064f,.079f),new(1.005f,.080f,.119f,.005f),
                new(1.122f,.059f,.178f,.018f),new(1.272f,.053f,.183f,.027f),
                new(1.408f,.044f,.149f,.049f),new(1.536f,.031f,.091f,.085f),
                new(1.641f,.014f,.040f,.121f),new(1.69f,.004f,.011f,.133f)
            ];
            brush.Loft(darkRows,20,inkBlack,wetBlack,true,true);
            brush.Ridges(darkRows,true,inkBlack,wetBlack);
        }
        else
        {
            // Shin'uchi shifts geometry too: round washed calligraphy
            // tuft with splayed shoulders, scalloped sides, longer taper.
            BrushRib[] paleRows=[
                new(.939f,.077f,.080f),new(1.01f,.120f,.126f,.006f),
                new(1.119f,.155f,.156f,.014f),new(1.260f,.151f,.144f,.018f),
                new(1.407f,.116f,.111f,.036f),new(1.546f,.076f,.078f,.064f),
                new(1.675f,.039f,.046f,.077f),new(1.765f,.009f,.012f,.101f)
            ];
            brush.Loft(paleRows,24,paleShadow,paperIvory,true,false);
            brush.Ridges(paleRows,false,paleShadow,paperIvory);
        }
        brush.Mount(weapon,Peak?"Canon_Shirafude_WhiteBrush":"Canon_Ichimonji_BlackBrush");

        // Spare local ink dabs distinguish the two stages while staying
        // below ankle height. They are not a new attack, glyph or status.
        var mark=new Forge();
        Color pigment=Peak?paperIvory:inkBlack;
        Color fringe=Peak?paleShadow:wetBlack;
        foreach(int s in new[]{-1,1})
        {
            var a=new Vector3(.18f*s,.073f,.22f);
            var b=new Vector3(.31f*s,.081f,.32f);
            var c=new Vector3(.42f*s,.087f,.47f);
            mark.Stroke(a,b,.036f,.049f,pigment,fringe,Vector3.Up);
            mark.Stroke(b,c,.049f,.004f,pigment,fringe,Vector3.Up);
            mark.Stroke(a+new Vector3(.06f*s,0,.04f),c+new Vector3(.05f*s,0,.025f),
                .012f,.003f,fringe,fringe,Vector3.Up);
        }
        CanonMountedPart(mark,actor.Root,"Canon_Ichimonji_QuietInk");
    }
}
