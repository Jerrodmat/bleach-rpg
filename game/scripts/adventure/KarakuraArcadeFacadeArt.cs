using Godot;

namespace Adventure;

public partial class WorldArt
{
    // One deterministic core-owned draw batch. No scene nodes per pane,
    // no actual collision changes or additional animation/stream payload.
    internal static bool ArcadeFacadeArtEnabled = !OS.GetCmdlineUserArgs().Contains("classic-karakura-facades");
    ArcadeRelief? arcadeRelief;

    readonly record struct ArcadeFace(Vector3 Origin,Vector3 Across,Vector3 Normal,int Shop,int Side)
    {
        public Vector3 At(Vector3 p)=>Origin+Across*p.X+Vector3.Up*p.Y+Normal*p.Z;
    }

    sealed class ArcadeRelief
    {
        readonly List<Vector3> positions=[],normals=[];
        readonly List<Color> inks=[];
        readonly List<Vector2> tags=[];
        ArcadeFace face;
        public void Face(ArcadeFace f)=>face=f;
        static Color C(string str)=>new(str);
        public void Tri(Vector3 a,Vector3 b,Vector3 c,Color ca,Color cb,Color cc)
        {
            Vector3 av=face.At(a),bv=face.At(b),cv=face.At(c);
            var n=(cv-av).Cross(bv-av);
            if(n.LengthSquared()<1e-10f)return;
            // Outward paint faces the street; keep clockwise triangles and
            // a true bevel normal for the narrow dimensional window edges.
            if(n.Dot(face.Normal)<0){(bv,cv)=(cv,bv);(cb,cc)=(cc,cb);n=-n;}
            n=n.Normalized();
            positions.Add(av);positions.Add(bv);positions.Add(cv);
            normals.Add(n);normals.Add(n);normals.Add(n);
            inks.Add(ca);inks.Add(cb);inks.Add(cc);
            var tag=new Vector2(face.Shop,face.Side);
            tags.Add(tag);tags.Add(tag);tags.Add(tag);
        }
        public void Tri(Vector3 a,Vector3 b,Vector3 c,Color color)=>Tri(a,b,c,color,color,color);
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color lo,Color hi)
        {
            Tri(a,b,c,lo,lo,hi);Tri(a,c,d,lo,hi,hi);
        }
        public void Rect(float x,float y,float z,float w,float h,Color c,Color? top=null)
        {
            Vector3 a=new(x-w*.5f,y-h*.5f,z),b=new(x+w*.5f,y-h*.5f,z),
                d=new(x-w*.5f,y+h*.5f,z),e=new(x+w*.5f,y+h*.5f,z);
            Quad(a,b,e,d,c,top??c);
        }
        public void Band(Vector2 start,Vector2 end,float z,float half,Color c)
        {
            Vector2 n=(end-start).Orthogonal().Normalized()*half;
            Vector3 At(Vector2 p)=>new(p.X,p.Y,z);
            Quad(At(start-n),At(start+n),At(end+n),At(end-n),c,c);
        }
        public void Ellipse(float x,float y,float z,float rx,float ry,Color c,int n=8)
        {
            for(int i=0;i<n;i++){
                float a=Mathf.Tau*i/n,b=Mathf.Tau*(i+1)/n;
                Tri(new(x,y,z),new(x+rx*Mathf.Cos(a),y+ry*Mathf.Sin(a),z),
                    new(x+rx*Mathf.Cos(b),y+ry*Mathf.Sin(b),z),c);
            }
        }

        // A beveled actual frame, with an inward dark reveal and a pale
        // sloping edge. All depths are measured outward from existing walls.
        public void Frame(float x,float y,float w,float h,Color frame,Color light,Color bg,Color high)
        {
            Rect(x,y,.006f,w+.19f,h+.19f,C("303443"));
            Rect(x,y,.025f,w-.19f,h-.19f,bg,high);
            float l=x-w*.5f,r=x+w*.5f,b=y-h*.5f,t=y+h*.5f;
            const float z0=.042f,z1=.145f,e=.105f;
            Quad(new(l,b,z0),new(r,b,z0),new(r-e,b+e,z1),new(l+e,b+e,z1),frame,light);
            Quad(new(l,t,z0),new(l+e,t-e,z1),new(r-e,t-e,z1),new(r,t,z0),frame,frame.Darkened(.35f));
            Quad(new(l,b,z0),new(l+e,b+e,z1),new(l+e,t-e,z1),new(l,t,z0),frame,light);
            Quad(new(r,b,z0),new(r,t,z0),new(r-e,t-e,z1),new(r-e,b+e,z1),frame.Darkened(.20f),frame);
            // Small projecting sill and thinner vertical mullion.
            Rect(x,b-.014f,.151f,w+.24f,.067f,light);
            Rect(x,y,.147f,.064f,h-.21f,frame.Lightened(.12f));
        }

        public void Bake(StaticBody3D parent)
        {
            if(positions.Count==0)return;
            using var a=new Godot.Collections.Array();
            a.Resize((int)Mesh.ArrayType.Max);
            a[(int)Mesh.ArrayType.Vertex]=positions.ToArray();
            a[(int)Mesh.ArrayType.Normal]=normals.ToArray();
            a[(int)Mesh.ArrayType.Color]=inks.ToArray();
            a[(int)Mesh.ArrayType.TexUV2]=tags.ToArray();
            var mesh=new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,a);
            parent.AddChild(new MeshInstance3D{
                Name="Karakura_ArcadeFacadeArt",Mesh=mesh,
                MaterialOverride=new StandardMaterial3D{
                    VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,
                    Roughness=.88f,CullMode=BaseMaterial3D.CullModeEnum.Disabled},
                VisibilityRangeEnd=152,VisibilityRangeEndMargin=10,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
            });
        }
    }

    void ArcadeFacade(int index,int floors,string paint)
    {
        if(!ArcadeFacadeArtEnabled)return;
        var a=arcadeRelief??=new();
        Vector3 origin=_district*new Vector3(lotX,0,lotZ);
        Vector3 right=_district.X,forward=_district.Z;
        const float depth=7.09f;
        // Both corner side faces are now illustrated, not just the local
        // front that is perpendicular to the player's view at the crossing.
        var faces=new[]{
            new ArcadeFace(origin+forward*depth,right,forward,index,0),
            new ArcadeFace(origin-right*depth,forward,-right,index,1),
            new ArcadeFace(origin+right*depth,-forward,right,index,2)
        };
        Color cloth=new(paint);
        Color dusk=new("292d36"),sand=new("edd4a9"),wood=new("62493e"),cream=new("f4e5bd");
        Color inside=index switch{
            0=>new("52413c"),1=>new("354747"),2=>new("333c53"),
            3=>new("4a5341"),4=>new("384d42"),_=>new("343a51")};
        Color innerLight=index switch{
            0=>new("b8815c"),1=>new("ac957a"),2=>new("ad967b"),
            3=>new("bba16a"),4=>new("a99879"),_=>new("8990aa")};
        Color frame=cloth.Lerp(dusk,.48f);
        foreach(var f in faces)
        {
            a.Face(f);
            var bays=f.Side==0?new[]{-3.84f,3.84f}:new[]{-3.91f,0f,3.91f};
            foreach(float x in bays)
            {
                const float y=1.54f,w=3.25f,h=2.10f;
                a.Frame(x,y,w,h,frame,cloth.Lightened(.18f),inside,innerLight);
                // The warm poster-like backwall is behind a real relief
                // frame. Uneven side shadows and sloping reflected paint
                // create depth without transparency or a second room.
                a.Rect(x-.85f,y,.033f,.18f,1.86f,inside.Darkened(.27f));
                a.Rect(x+.85f,y,.033f,.13f,1.86f,inside.Darkened(.18f));
                a.Rect(x,y+.69f,.041f,2.75f,.19f,innerLight.Lightened(.09f));
                if(index==2)
                {
                    // Hotel lobby: paired warm curtains, a dark entry arch
                    // and low indoor foliage instead of retail shelves.
                    for(int s=-1;s<=1;s+=2)
                    {
                        a.Rect(x+s*.99f,y+.12f,.052f,.43f,1.64f,sand.Lerp(cloth,.17f));
                        a.Rect(x+s*1.16f,y+.12f,.064f,.09f,1.64f,wood);
                        a.Band(new(x+s*.81f,y-.58f),new(x+s*1.11f,y+.92f),.068f,.034f,wood.Lightened(.18f));
                    }
                    a.Rect(x,y+.03f,.061f,.85f,1.67f,new Color("282e3a"));
                    a.Rect(x,y+.38f,.075f,.68f,.62f,new Color("677283"),sand);
                    a.Rect(x,y-.66f,.083f,1.00f,.16f,wood);
                }
                else
                {
                    for(int row=0;row<2;row++)
                    {
                        float sy=y-.57f+row*.78f;
                        a.Rect(x,sy-.09f,.096f,2.84f,.12f,wood);
                        a.Rect(x,sy-.025f,.109f,2.84f,.035f,sand);
                        for(int n=-1;n<=1;n+=2)
                            ArcadeProduct(a,index,x+n*.84f,sy,.075f,cloth,cream);
                    }
                }
                // Painted refracted sky bands are deliberately thin and
                // low contrast. They never wash out the objects or turn
                // every glass bay into the same blank blue rectangle.
                a.Band(new(x-.90f,y+.75f),new(x-1.29f,y+.20f),.124f,.026f,new Color("aac1c5"));
                a.Band(new(x+.80f,y+.76f),new(x+.46f,y+.19f),.124f,.016f,new Color("c1c9bf"));

                // Fabric awning/valance with scalloped bottom, inside the
                // existing eaves. Distinct colors belong to each address.
                for(int n=0;n<6;n++)
                {
                    float l=x-1.65f+n*.55f,r=l+.55f;
                    var c=n%2==0?cloth:cloth.Lerp(cream,index is 1 or 3 or 4?.43f:.12f);
                    a.Quad(new(l,2.78f,.047f),new(r,2.78f,.047f),new(r,2.61f,.252f),new(l,2.61f,.252f),c.Darkened(.14f),c);
                    a.Quad(new(l,2.61f,.252f),new(r,2.61f,.252f),new(r,2.48f,.257f),new(l,2.48f,.257f),c,c.Darkened(.16f));
                    a.Tri(new(l,2.48f,.257f),new(r,2.48f,.257f),new((l+r)*.5f,2.42f,.257f),c.Darkened(.08f));
                }
            }
            // Real small hand-painted paper notice and a distinct graphic
            // shop emblem on the fascia, away from existing kana lettering.
            float poster=f.Side==0?-.96f:-5.72f;
            a.Rect(poster,1.37f,.12f,.44f,.71f,dusk);
            a.Rect(poster,1.37f,.133f,.38f,.64f,cream);
            a.Rect(poster,1.54f,.141f,.28f,.16f,cloth);
            for(int n=0;n<3;n++)a.Rect(poster-.024f,1.37f-n*.085f,.143f,n==1?.19f:.28f,.024f,wood);
            a.Ellipse(-5.21f,4.23f,.139f,.54f,.53f,frame,12);
            a.Ellipse(-5.21f,4.23f,.149f,.46f,.45f,cream,12);
            ArcadeProduct(a,index,-5.21f,4.02f,.157f,cloth,cream);

            // Selective curtains, mullions and a little warm interior on
            // upper glass, rather than multiplying the same distant window.
            for(int floor=1;floor<Math.Min(floors,3);floor++)
            {
                float height=3.3f*floor+3.1f;
                float offset=f.Side==0?2.42f:2.25f;
                float x=(index+floor+f.Side)%2==0?-offset:offset;
                a.Frame(x,height,1.81f,1.72f,frame,cloth.Lightened(.17f),inside,innerLight);
                for(int side=-1;side<=1;side+=2)
                {
                    var curtain=cloth.Lerp(cream,.68f);
                    a.Quad(new(x+side*.74f,height+.74f,.055f),new(x+side*.22f,height+.74f,.055f),
                        new(x+side*.44f,height-.72f,.071f),new(x+side*.76f,height-.72f,.071f),curtain.Darkened(.18f),curtain);
                    a.Band(new(x+side*.59f,height+.69f),new(x+side*.61f,height-.67f),.078f,.022f,curtain.Darkened(.24f));
                }
                a.Rect(x,height+.45f,.10f,.49f,.06f,sand);
                a.Band(new(x+.27f,height+.68f),new(x-.21f,height-.22f),.123f,.021f,new Color("a8bdc4"));
            }
        }
    }

    static void ArcadeProduct(ArcadeRelief a,int index,float x,float y,float z,Color cloth,Color cream)
    {
        var wood=new Color("93653f");
        var dark=new Color("252b36");
        switch(index)
        {
            case 0: // ramen bowl, broth and pair of chopsticks
                a.Ellipse(x,y+.16f,z,.27f,.14f,cream,8);
                a.Rect(x,y+.13f,z+.008f,.37f,.085f,cloth);
                a.Band(new(x+.075f,y+.21f),new(x+.22f,y+.39f),z+.011f,.013f,wood);
                a.Band(new(x+.127f,y+.21f),new(x+.25f,y+.36f),z+.013f,.013f,wood);
                break;
            case 1: // café cup and saucer
                a.Ellipse(x,y+.06f,z,.25f,.043f,cream,8);
                a.Rect(x-.04f,y+.20f,z+.008f,.29f,.25f,cream);
                a.Ellipse(x+.13f,y+.21f,z+.01f,.11f,.10f,cream,8);
                a.Ellipse(x+.13f,y+.21f,z+.017f,.051f,.055f,dark,8);
                a.Rect(x-.04f,y+.33f,z+.017f,.29f,.048f,wood);
                break;
            case 2: // brass hotel key emblem
                a.Ellipse(x-.05f,y+.25f,z,.13f,.13f,wood,8);
                a.Ellipse(x-.05f,y+.25f,z+.008f,.064f,.064f,cream,8);
                a.Band(new(x+.04f,y+.19f),new(x+.25f,y+.06f),z+.01f,.044f,wood);
                a.Rect(x+.24f,y+.007f,z+.012f,.061f,.12f,wood);
                break;
            case 3: // amber bread loaf with scoring
                a.Ellipse(x,y+.15f,z,.31f,.14f,new Color("e0a45e"),10);
                for(int j=-1;j<=1;j++)a.Band(new(x+j*.13f-.03f,y+.07f),new(x+j*.13f+.04f,y+.22f),z+.015f,.018f,cream);
                break;
            case 4: // tied flower bouquet and paired leaves
                a.Rect(x,y+.07f,z,.23f,.14f,new Color("b67c6a"));
                var green=new Color("537d51");
                a.Band(new(x,y+.13f),new(x-.07f,y+.36f),z+.009f,.018f,green);
                a.Band(new(x,y+.13f),new(x+.08f,y+.32f),z+.009f,.018f,green);
                a.Tri(new(x,y+.16f,z+.009f),new(x-.21f,y+.24f,z+.009f),new(x-.13f,y+.15f,z+.009f),green);
                a.Ellipse(x-.09f,y+.37f,z+.013f,.097f,.074f,new Color("e5a8b7"),8);
                a.Ellipse(x+.10f,y+.32f,z+.013f,.075f,.071f,new Color("e7c064"),8);
                break;
            default: // record sleeve, black vinyl and a label ring
                a.Rect(x-.05f,y+.19f,z,.41f,.38f,cloth.Lightened(.22f));
                a.Ellipse(x+.04f,y+.20f,z+.009f,.16f,.16f,dark,12);
                a.Ellipse(x+.04f,y+.20f,z+.014f,.067f,.067f,cream,8);
                a.Ellipse(x+.04f,y+.20f,z+.017f,.021f,.021f,wood,6);
                break;
        }
    }

    void FinishArcadeFacades()
    {
        // The crossing block is built once for the current world. The
        // batching object is released immediately; no exterior cell owns it.
        arcadeRelief?.Bake(_solid);
        arcadeRelief=null;
    }
}
