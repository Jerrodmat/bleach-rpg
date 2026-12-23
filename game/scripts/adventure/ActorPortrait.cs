using Godot;
using System;
namespace Adventure;

internal sealed partial class Actor
{
    // Face coordinates are projected onto the same cheek profile as the jaw.
    // The ink stays on the skin at a three-quarter angle as well as in profile.
    static readonly Ring[] MaleProfile = [
        new(.222f,0,0), new(.179f,.137f,.162f), new(.095f,.179f,.198f),
        new(.039f,.178f,.197f), new(-.013f,.176f,.193f,-.004f),
        new(-.047f,.172f,.188f,-.012f), new(-.082f,.159f,.181f,-.017f),
        new(-.132f,.149f,.158f,-.033f), new(-.163f,.132f,.143f,-.044f),
        new(-.208f,.068f,.087f,-.086f), new(-.23f,.031f,.043f,-.113f),
        new(-.234f,0,0,-.137f)
    ];
    // Keep the crown and temples aligned with the shared hair meshes.
    static readonly Ring[] FemaleProfile = [
        new(.222f,0,0), new(.179f,.137f,.162f), new(.095f,.179f,.198f),
        new(.039f,.178f,.197f), new(-.013f,.173f,.193f,-.004f),
        new(-.047f,.169f,.188f,-.012f), new(-.076f,.157f,.18f,-.017f),
        new(-.113f,.132f,.158f,-.034f), new(-.147f,.094f,.126f,-.057f),
        new(-.189f,.041f,.072f,-.099f), new(-.202f,.016f,.037f,-.12f),
        new(-.205f,0,0,-.137f)
    ];
    static Vector3 FacePoint(Ring[] profile,Vector2 xy,float lift)
    {
        float y=xy.Y;
        for(int i=1;i<profile.Length;i++){
            var a=profile[i-1];var b=profile[i];
            if(y<b.Y)continue;
            float t=(y-a.Y)/(b.Y-a.Y);
            float x=xy.X/Mathf.Max(.001f,Mathf.Lerp(a.W,b.W,t));
            return new(xy.X,y,Mathf.Lerp(a.Z,b.Z,t)-Mathf.Lerp(a.D,b.D,t)*Mathf.Sqrt(Mathf.Max(0,1-x*x))-lift);
        }
        return new(xy.X,y,profile[^1].Z-lift);
    }

    // Project the ink onto the exported topology, including the eye sockets,
    // bridge and lips. Cache the triangle bins across the HUD and all actors.
    sealed class FaceSurface(Mesh source)
    {
        const int Resolution=40;
        static int Cell(float x)=>Mathf.Clamp((int)((x+.25f)*2*Resolution),0,Resolution-1);
        readonly Vector3[] triangles=source.GetFaces();
        readonly List<int>?[] bins=new List<int>?[Resolution*Resolution];

        public FaceSurface Index(){
            for(int i=0;i<triangles.Length;i+=3){
                Vector3 a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                if(a.Z>0 && b.Z>0 && c.Z>0)continue;
                var min=a.Min(b).Min(c);var max=a.Max(b).Max(c);
                for(int y=Cell(min.Y);y<=Cell(max.Y);y++)
                    for(int x=Cell(min.X);x<=Cell(max.X);x++)
                        (bins[y*Resolution+x]??=[]).Add(i);
            }
            return this;
        }
        public Vector3 Project(Vector2 p,float lift){
            var candidates=bins[Cell(p.Y)*Resolution+Cell(p.X)];
            float depth=0;
            if(candidates!=null)foreach(int i in candidates){
                Vector3 a=triangles[i],b=triangles[i+1]-a,c=triangles[i+2]-a;
                float d=b.X*c.Y-c.X*b.Y;
                if(Mathf.Abs(d)<1e-12f)continue;
                float u=((p.X-a.X)*c.Y-(p.Y-a.Y)*c.X)/d;
                float v=((p.Y-a.Y)*b.X-(p.X-a.X)*b.Y)/d;
                if(u>=-.0001f && v>=-.0001f && u+v<=1.0001f)
                    depth=Mathf.Min(depth,a.Z+u*b.Z+v*c.Z);
            }
            return new(p.X,p.Y,depth-lift);
        }
    }
    static readonly FaceSurface?[] Masks=new FaceSurface?[2];

    // Fine channels in the mask echo the shape of the sockets. The light
    // lip beside each black groove keeps it legible on dark bone dyes.
    void MaskInk(Mesh mask,Material eyeGlow)
    {
        var surface=Masks[female?1:0]??=new FaceSurface(mask).Index();
        var deep=new Color("191422");
        var ivory=new Color("fff9df");
        var ember=(eyeGlow as StandardMaterial3D)?.AlbedoColor??spiritColor;
        using var st=new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        // Each knot is X, Y and half-width in millimetres. Sample along
        // the sculpt to avoid cutting a straight chord through the cheek.
        void Stroke(int side,Color tint,params Vector3[] knots){
            st.SetColor(tint);
            Vector3 Point(Vector3 p,float edge){
                var x=(p.X+edge*p.Z)*side;
                float y=p.Y<0&&female?p.Y*.78f:p.Y;
                return surface.Project(new Vector2(x,y)*.001f,.003f);
            }
            var a=Point(knots[0],-1);
            var b=Point(knots[0],1);
            for(int j=1;j<knots.Length;j++){
                int count=Mathf.Max(1,Mathf.CeilToInt(knots[j].DistanceTo(knots[j-1])/5));
                for(int k=1;k<=count;k++){
                    var p=knots[j-1].Lerp(knots[j],(float)k/count);
                    var c=Point(p,-1);
                    var d=Point(p,1);
                    if(a!=b){st.AddVertex(a);st.AddVertex(b);st.AddVertex(c);}
                    if(c!=d){st.AddVertex(b);st.AddVertex(d);st.AddVertex(c);}
                    a=c;b=d;
                }
            }
        }
        foreach(int s in new[]{-1,1}){
            Stroke(s,ember,new(43,182,0),new(29,154,4),new(22,127,0));
            if(female){
                Stroke(s,deep,new(132,161,0),new(65,126,5),new(38,88,3),new(18,59,0));
                Stroke(s,ivory,new(112,147,0),new(68,119,2),new(38,81,0));
                Stroke(s,deep,new(92,-31,0),new(71,-72,5),new(49,-115,3),new(37,-176,0));
                Stroke(s,ivory,new(79,-70,0),new(57,-110,2),new(42,-155,0));
                Stroke(s,deep,new(10,-89,0),new(20,-100,3),new(12,-115,0));
            }else{
                Stroke(s,deep,new(104,190,0),new(49,129,8),new(34,75,5),new(17,44,0));
                Stroke(s,ivory,new(94,168,0),new(58,125,2),new(41,77,0));
                Stroke(s,deep,new(85,-35,0),new(66,-88,7),new(52,-127,3),new(34,-206,0));
                Stroke(s,ivory,new(82,-61,0),new(65,-113,2),new(45,-179,0));
                Stroke(s,deep,new(21,-67,0),new(34,-103,6),new(16,-129,0));
                Stroke(s,deep,new(76,-145,0),new(62,-196,4),new(20,-268,0));
            }
        }
        var ink=Ink(Colors.White);
        ink.VertexColorUseAsAlbedo=true;
        ink.VertexColorIsSrgb=true;
        Part(head,ink,st.Commit(),new(0,0,-.17f));
    }

    static StandardMaterial3D Ink(Color color)=>new(){
        AlbedoColor=color,ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
        CullMode=BaseMaterial3D.CullModeEnum.Disabled
    };
    // Reuse the exact facial surface for temporary release markings, never
    // alter the portrait's actual material, expression mesh or saved dyes.
    Func<Vector2,float,Vector3>? demiFaceProject;
    internal Vector3? ProjectDemiMark(Vector2 point,float lift) => demiFaceProject?.Invoke(point,lift);
    readonly Node3D eyes=new();
    void Portrait(Color skinTone, Color iris, Color locks, Material metal,int mark=0)
    {
        var skin=Dye(skinTone,kind:2);
        var complexion=Dye(skinTone,kind:2);
        ShadeBangs(skin);
        if(heroFaceV7){
            skin.SetShaderParameter("hero_face_v7",true);
            if(heroFaceV7B){
                skin.SetShaderParameter("hero_face_v7b",true);
                skin.SetShaderParameter("hero_cut_v5_face",false);
            }
            skin.NextPass=Stroke(.69f);
        }
        var line=Ink(new Color("140f1c"));
        var contour=Ink(skinTone.Lerp(new Color("321f2c"),heroFaceV7?.40f:.64f));
        var blush=Ink(skinTone.Lerp(new Color("ad5243"),.12f));
        var underLid=Ink(new Color(heroFaceV7?"c2b9c7":"9890ad"));
        var highlight=Ink(skinTone.Lerp(Colors.White,.36f));
        var shadow=Ink(skinTone.Lerp(new Color("782e36"),.47f));
        var eyeShade=heroFaceV7?Ink(skinTone.Lerp(new Color("6c4657"),heroFaceV7C?.11f:.17f)):
            heroCutV5?Ink(skinTone.Lerp(new Color("533947"),.24f)):shadow;
        var lip=Ink(skinTone.Lerp(new Color(heroFaceV7?"57303c":"32131e"),heroFaceV7?.57f:.81f));
        var white=Ink(new Color("fff6f0"));
        var brow=Ink(locks.Lerp(new Color("1d1321"),heroFaceV7?(heroFaceV7B?(heroFaceV7C?(female?.75f:.78f):(female?.68f:.73f)):(female?.56f:.70f)):.78f));
        var pupil=Ink(iris.Lerp(new Color("090819"),.93f));
        var limbal=Ink(iris.Lerp(new Color("171326"),heroFaceV7?.63f:.74f));
        var jewel=Ink(iris);
        var irisShade=Ink(iris.Lerp(new Color("251e36"),.54f));
        var gleam=Ink(iris.Lerp(Colors.White,heroFaceV7?.46f:.58f));
        var vermilion=Ink(new Color("9e2932"));
        var profile=female?FemaleProfile:MaleProfile;
        var (skull,surface)=HeadForForm(skin);
        var earMesh=Sculpt("Ear");
        Vector3 Project(Vector2 p,float lift)=>surface?.Project(p,lift)??FacePoint(profile,p,lift);
        if(race==1)demiFaceProject=Project;
        if(race==2)almightyEyeProject=Project;
        Part(head,skin,skull??Profile(64,profile),default);
        // The neck narrows under the jaw, then opens into the collar.
        // Draw the shadow on the same curve so its corners meet the ears.
        static Vector3 Throat(float a,float depth,float lift=0){
            float waist=Mathf.Clamp((depth-.225f)/.14f,-1,1);
            float radius=.082f+.015f*waist*waist+lift;
            return new(radius*Mathf.Sin(a),-depth,.012f*waist-(radius+.008f)*Mathf.Cos(a));
        }
        var neck=Part(head,complexion,ClothGrid(36,12,(u,t)=>
            Throat((.5f-u)*Mathf.Tau,Mathf.Lerp(.093f,.365f,t))),default);
        var jawShade=Ink(skinTone.Lerp(new Color("70313d"),heroFaceV7?.26f:.40f));
        Part(neck,jawShade,ClothGrid(32,6,(u,t)=>{
            float a=(u-.5f)*Mathf.Pi*1.26f;
            float span=1-Mathf.Abs(2*u-1);
            float depth=.127f+(female?.119f:.137f)*span*(1.28f-.28f*span);
            return Throat(a,Mathf.Lerp(.127f,depth,t),.002f);
        }),default);
        if(female)neck.Scale=new(.82f,1,.88f);


        mangaEyes=MangaEyeArtEnabled;
        var drawing=new FacialDrawing(female,race,Project,mangaEyes:mangaEyes,portraitV3:HeroWideEye,faceV7:heroFaceV7,faceV7B:heroFaceV7B,faceV7C:heroFaceV7C);
        var region=StrokePart.Fixed;
        void Paint(Node3D anchor,Material mat,int side,float lift,params Vector2[] polygon)
        {
            var color=((StandardMaterial3D)mat).AlbedoColor;
            var kind=region==StrokePart.Iris?region:
                anchor==eyes?(mat==line?StrokePart.Lash:StrokePart.Eye):
                mat==brow?StrokePart.Brow:region;
            for(int i=0;i<polygon.Length;i++)polygon[i].X*=side;
            // Split long edges before projecting, so a thin brow or cheek mark
            // never cuts through the curved skin at its midpoint.
            void Triangle(Vector2 a,Vector2 b,Vector2 c)
            {
                float span=surface!=null && Mathf.Abs(a.X)<.023f && a.Y<-.03f?.006f:.014f;
                float ab=a.DistanceSquaredTo(b),bc=b.DistanceSquaredTo(c),ca=c.DistanceSquaredTo(a);
                if(Mathf.Max(ab,Mathf.Max(bc,ca))>span*span){
                    if(bc>ab&&bc>=ca)(a,b,c)=(b,c,a);
                    else if(ca>ab&&ca>bc)(a,b,c)=(c,a,b);
                    Vector2 mid=(a+b)*.5f;
                    Triangle(a,mid,c);
                    Triangle(mid,b,c);
                    return;
                }
                drawing.Add(a,lift,color,kind);
                drawing.Add(b,lift,color,kind);
                drawing.Add(c,lift,color,kind);
            }
            int[] index=Geometry2D.TriangulatePolygon(polygon);
            for(int i=0;i<index.Length;i+=3)
                Triangle(polygon[index[i]],polygon[index[i+1]],polygon[index[i+2]]);
        }
        void Oval(Material mat,int s,float lift,float x,float y,float w,float h)
        {
            Vector2[] p=new Vector2[20];
            for(int i=0;i<p.Length;i++)
                p[i]=new Vector2(x+w*Mathf.Cos(i*Mathf.Tau/p.Length),y+h*Mathf.Sin(i*Mathf.Tau/p.Length));
            Paint(eyes,mat,s,lift,p);
        }
        // Crop the iris under a sloping upper lid. A narrow wedge of reflected
        // light along the bottom keeps the selected dye readable at HUD size.
        void Iris(int s,float x,float y,float r)
        {
            region=StrokePart.Iris;
            // A dark upper third sits under the cast shadow of the lid.
            // Keep one strong reflection on the same side of both eyes.
            r*=race switch{0=>1.08f,1=>.97f,2=>1.02f,4=>1.13f,_=>.94f};
            float w=r*(female?.96f:1.03f);
            Vector2 P(float u,float v)=>new(x+u*w,y+v*r);
            Oval(limbal,s,.0037f,x,y,w,r);
            Oval(irisShade,s,.0042f,x,y,w*.81f,r*.89f);
            Paint(eyes,jewel,s,.0048f,P(-.81f,-.04f),P(-.48f,-.21f),P(.18f,-.26f),
                P(.81f,.02f),P(.7f,-.43f),P(.42f,-.69f),P(0,-.8f),P(-.44f,-.68f),P(-.73f,-.42f));
            if(race==5){
                // Echo the slit through the intact mask.
                Paint(eyes,pupil,s,.0054f,P(0,.87f),P(.32f,.09f),P(0,-.72f),P(-.32f,.09f));
            }else{
                float width=heroFaceV7?(heroFaceV7B?.42f:.44f):HeroWideEye?.42f:race switch{0=>.46f,1=>.36f,2=>.4f,_=>.51f};
                Oval(pupil,s,.0054f,x,y+.17f*r,w*width,r*.64f);
            }
            Paint(eyes,gleam,s,.0058f,P(-.63f,-.36f),P(-.16f,-.62f),P(.37f,-.52f),
                P(.62f,-.35f),P(.39f,-.68f),P(-.01f,-.78f),P(-.41f,-.69f));
            if(heroFaceV7){
                // Two quiet rounded reflections instead of a hard zigzag.
                // Both are still Iris strokes; all blink/gaze keys clip
                // them to the exact new painted aperture.
                Oval(white,s,.0064f,x-.35f*w*s,y+.28f*r,.23f*w,.19f*r);
                Oval(white,s,.0064f,x+.57f*w*s,y-.30f*r,.105f*w,.105f*r);
            }else if(race is 1 or 2 or 5){
                Paint(eyes,white,s,.0064f,P(-.76f*s,.23f),P(-.27f*s,.43f),
                    P(-.16f*s,.13f),P(-.45f*s,-.045f));
            }else Oval(white,s,.0064f,x-.4f*w*s,y+.18f*r,.27f*w,.24f*r);
            if(!heroFaceV7&&(female||race==4))Oval(white,s,.0064f,x+.59f*w*s,y-.32f*r,.117f*w,.13f*r);
            region=StrokePart.Fixed;
        }
        void HeroFace7Eye(int s)
        {
            // Authored graceful brow, one contiguous top lash and a
            // low-contrast crease along the actual recessed orbital plane.
            // Every silhouette/pigment is projected to the same new mesh.
            region=StrokePart.Brow;
            if(female)Paint(head,brow,s,.0028f,new(.025f,.047f),new(.041f,.055f),new(.068f,.062f),
                new(.097f,.065f),new(.119f,.062f),new(.138f,.052f),new(.116f,.057f),
                new(.094f,.060f),new(.068f,.057f),new(.041f,.049f),new(.028f,.042f));
            else Paint(head,brow,s,.0028f,new(.023f,.038f),new(.041f,.047f),new(.073f,.055f),
                new(.101f,.057f),new(.123f,.054f),new(.138f,.045f),new(.115f,.047f),
                new(.097f,.048f),new(.070f,.047f),new(.039f,.040f),new(.027f,.033f));
            region=StrokePart.Fold;
            Paint(head,eyeShade,s,.0017f,new(.040f,.016f),new(.069f,.030f),new(.099f,.033f),
                new(.124f,.022f),new(.098f,.030f),new(.069f,.027f),new(.043f,.013f));
            region=StrokePart.Fixed;
            Paint(eyes,white,s,.0024f,EyeWhiteShape(female,false,true,heroFaceV7C));
            // Thin upper-lid shadow is restricted near the aperture edge.
            float hi=heroFaceV7C?(female?.0185f:.014f):female?.022f:.017f;
            Paint(eyes,underLid,s,.003f,new(.031f,.001f),new(.062f,hi-.002f),
                new(.086f,hi),new(.113f,hi-.004f),new(.132f,.008f),
                new(.112f,hi-.011f),new(.084f,hi-.008f),new(.060f,hi-.010f),new(.038f,.001f));
            Iris(s,.077f,-.001f,heroFaceV7B?(female?.0195f:.0193f):(female?.0238f:.0215f));
            if(heroFaceV7C&&female)Paint(eyes,line,s,.007f,new(.021f,-.006f),new(.038f,.011f),new(.061f,.0205f),
                new(.086f,.0247f),new(.112f,.022f),new(.139f,.012f),new(.145f,.015f),
                new(.139f,.004f),new(.125f,.010f),new(.111f,.015f),new(.086f,.0177f),
                new(.061f,.0155f),new(.039f,.007f),new(.025f,-.006f));
            else if(heroFaceV7C)Paint(eyes,line,s,.007f,new(.021f,-.008f),new(.039f,.010f),new(.064f,.017f),
                new(.088f,.0195f),new(.113f,.018f),new(.138f,.011f),new(.142f,.011f),
                new(.137f,.003f),new(.123f,.007f),new(.111f,.011f),new(.088f,.0125f),
                new(.064f,.011f),new(.040f,.006f),new(.026f,-.007f));
            else if(female)Paint(eyes,line,s,.007f,new(.021f,-.006f),new(.038f,.012f),new(.061f,.024f),
                new(.086f,.029f),new(.112f,.025f),new(.139f,.012f),new(.145f,.015f),
                new(.139f,.004f),new(.125f,.011f),new(.111f,.018f),new(.086f,.022f),
                new(.061f,.019f),new(.039f,.008f),new(.025f,-.006f));
            else Paint(eyes,line,s,.007f,new(.021f,-.008f),new(.039f,.011f),new(.064f,.020f),
                new(.088f,.023f),new(.113f,.020f),new(.138f,.011f),new(.142f,.011f),
                new(.137f,.003f),new(.123f,.008f),new(.111f,.013f),new(.088f,.016f),
                new(.064f,.014f),new(.040f,.007f),new(.026f,-.007f));
            if(female)Paint(eyes,contour,s,.0035f,new(.035f,-.013f),new(.057f,-.021f),
                new(.084f,-.024f),new(.109f,-.019f),new(.129f,-.005f),
                new(.113f,-.022f),new(.084f,-.027f),new(.057f,-.024f),new(.039f,-.017f));
            else Paint(eyes,contour,s,.0035f,new(.036f,-.012f),new(.055f,-.018f),
                new(.083f,-.020f),new(.108f,-.016f),new(.129f,-.006f),
                new(.111f,-.019f),new(.083f,-.023f),new(.055f,-.021f),new(.039f,-.015f));
            // One fine lower-lid transition on skin, not a red cheek polygon.
            Paint(head,eyeShade,s,.0016f,new(.065f,-.034f),new(.090f,-.033f),new(.117f,-.024f),
                new(.091f,-.036f),new(.071f,-.036f));
            region=StrokePart.Fixed;
        }
        void FemaleEye(int s)
        {
            // Start with the natural brow, then lengthen the archer's tail
            // or lift the apex. The facial keys move the whole drawn stroke.
            Vector2[] arch=race switch{
                0=>[new(.022f,.022f),new(.03f,.031f),new(.078f,.048f),new(.103f,.049f),
                    new(.137f,.033f),new(.098f,.041f),new(.069f,.039f),new(.032f,.021f)],
                1=>[new(.019f,.022f),new(.038f,.036f),new(.105f,.06f),new(.135f,.054f),
                    new(.105f,.052f),new(.064f,.036f),new(.029f,.018f)],
                2=>[new(.021f,.029f),new(.037f,.038f),new(.096f,.054f),new(.12f,.054f),
                    new(.143f,.039f),new(.11f,.048f),new(.048f,.034f),new(.027f,.025f)],
                4=>[new(.024f,.027f),new(.045f,.041f),new(.083f,.056f),new(.103f,.055f),
                    new(.129f,.039f),new(.09f,.047f),new(.063f,.038f),new(.029f,.019f)],
                _=>[new(.025f,.024f),new(.044f,.037f),new(.112f,.058f),new(.136f,.055f),
                    new(.107f,.051f),new(.074f,.04f),new(.031f,.017f)]
            };
            Paint(head,brow,s,.0028f,arch);
            region=StrokePart.Fold;
            Paint(head,blush,s,.0017f,new(.023f,.017f),new(.089f,.041f),new(.135f,.037f),
                new(.121f,.015f),new(.045f,.001f));
            Paint(head,contour,s,.0027f,new(.027f,.003f),new(.058f,.023f),new(.099f,.034f),
                new(.119f,.032f),new(.094f,.03f),new(.062f,.019f));
            Paint(eyes,white,s,.0024f,EyeWhiteShape(true));
            Paint(eyes,underLid,s,.003f,new(.022f,-.01f),new(.058f,.011f),new(.121f,.018f),
                new(.123f,.003f),new(.091f,.004f),new(.057f,-.002f));
            Iris(s,.068f,-.005f,race==1?.0188f:.0205f);
            // A crescent lash with a wide outer heel, a fine inner point,
            // and a second, shorter flick separated by negative space.
            float tip=race switch{0=>.031f,1=>.039f,2=>.028f,4=>.035f,_=>.043f};
            Paint(eyes,line,s,.007f,MangaUpperLash(true,new(.019f,-.012f),new(.042f,.006f),new(.074f,.021f),
                new(.1f,.025f),new(.124f,.023f),new(.148f,tip),new(.135f,.014f),
                new(.149f,.017f),new(.112f,-.014f),new(.122f,.005f),new(.092f,.011f),
                new(.072f,.009f),new(.048f,.001f)));
            Paint(eyes,line,s,.007f,new(.101f,.02f),new(.122f,.035f),new(.116f,.019f));
            if(race is 0 or 4 or 5)
                Paint(eyes,line,s,.007f,new(.088f,.021f),new(.105f,.032f),new(.102f,.021f));
            Paint(eyes,contour,s,.0035f,new(.04f,-.02f),new(.069f,-.023f),new(.097f,-.018f),
                new(.119f,-.007f),new(.104f,-.018f),new(.08f,-.025f),new(.057f,-.025f));
            Paint(eyes,line,s,.006f,new(.092f,-.02f),new(.115f,-.009f),new(.126f,.002f),
                new(.117f,-.014f),new(.123f,-.019f),new(.112f,-.016f));
            Paint(head,blush,s,.0015f,new(.075f,-.036f),new(.131f,-.02f),new(.114f,-.038f),new(.096f,-.045f));
            Paint(head,highlight,s,.002f,new(.098f,-.039f),new(.114f,-.034f),new(.105f,-.04f));
        }
        void MaleEye(int s)
        {
            Vector2[] arch=race switch{
                0=>[new(.019f,.019f),new(.028f,.033f),new(.085f,.047f),new(.107f,.046f),
                    new(.139f,.032f),new(.105f,.037f),new(.077f,.036f),new(.032f,.018f)],
                1=>[new(.014f,.014f),new(.021f,.029f),new(.101f,.059f),new(.139f,.056f),
                    new(.092f,.046f),new(.043f,.022f),new(.031f,.02f),new(.03f,.016f)],
                2=>[new(.019f,.022f),new(.027f,.035f),new(.094f,.052f),new(.129f,.051f),
                    new(.144f,.046f),new(.103f,.044f),new(.056f,.034f)],
                4=>[new(.016f,.017f),new(.022f,.031f),new(.043f,.041f),new(.099f,.054f),
                    new(.133f,.042f),new(.091f,.042f),new(.036f,.022f),new(.027f,.017f)],
                _=>[new(.019f,.015f),new(.028f,.026f),new(.098f,.053f),new(.134f,.055f),
                    new(.108f,.048f),new(.048f,.026f),new(.024f,.011f)]
            };
            if(HeroWideEye)arch=[
                new(.014f,.025f),new(.023f,.043f),new(.059f,.051f),new(.107f,.061f),
                new(.143f,.057f),new(.114f,.046f),new(.072f,.043f),new(.042f,.032f),new(.026f,.026f)];
            Paint(head,brow,s,.0028f,arch);
            region=StrokePart.Fold;
            Paint(head,blush,s,.0017f,new(.022f,.014f),new(.090f,.043f),new(.137f,.036f),
                new(.119f,.016f),new(.032f,.001f));
            Paint(head,contour,s,.0027f,new(.03f,.005f),new(.065f,.023f),new(.112f,.029f),
                new(.072f,.019f));
            // The shadow at the bridge travels with the medial brow. A fixed
            // stroke here would float between the crease and the raised brow.
            region=StrokePart.Brow;
            var root=arch[0];
            Paint(head,shadow,s,.002f,root,root+new Vector2(.015f,.004f),
                root+new Vector2(.007f,-.005f),root+new Vector2(-.003f,-.01f));
            Paint(eyes,white,s,.0024f,EyeWhiteShape(false,HeroWideEye));
            Paint(eyes,underLid,s,.003f,new(.024f,-.011f),new(.07f,.009f),new(.13f,.015f),
                new(.115f,.001f),new(.071f,-.003f));
            Iris(s,HeroWideEye?.075f:.069f,HeroWideEye?-.003f:-.005f,HeroWideEye?.0173f:race==1?.0148f:.0162f);
            // Broken lower contour and an angular corner instead of a ring.
            Paint(eyes,line,s,.007f,MangaUpperLash(false,new(.02f,-.012f),new(.051f,.007f),new(.091f,.016f),
                new(.123f,.018f),new(.143f,.025f),new(.121f,.005f),new(.11f,.008f),
                new(.078f,.005f),new(.049f,-.001f)));
            if(!heroCutV5)Paint(eyes,line,s,.007f,new(.105f,-.014f),new(.127f,.011f),new(.14f,.019f),
                new(.121f,-.005f));
            if(HeroWideEye)
            {
                Paint(eyes,contour,s,.0035f,new(.028f,-.015f),new(.06f,-.020f),new(.093f,-.019f),
                    new(.124f,-.011f),new(.134f,.006f),new(.119f,-.015f),new(.093f,-.023f),new(.054f,-.023f));
                if(heroCutV5)
                    // Tapered under-eye plane on the actual reshaped cheek.
                    // Keep optional marks/scars and iris/lid morphs intact.
                    Paint(head,eyeShade,s,.0017f,new(.066f,-.031f),new(.123f,-.018f),
                        new(.107f,-.032f),new(.083f,-.036f));
                else Paint(head,shadow,s,.002f,new(.065f,-.041f),new(.13f,-.020f),new(.107f,-.045f),new(.083f,-.053f));
            }
            else
            {
                Paint(eyes,contour,s,.0035f,new(.035f,-.015f),new(.06f,-.018f),new(.092f,-.015f),
                    new(.115f,-.008f),new(.094f,-.019f),new(.053f,-.022f));
                Paint(head,shadow,s,.002f,new(.062f,-.029f),new(.123f,-.012f),new(.097f,-.026f));
            }
            if(heroCutV5)Paint(head,eyeShade,s,.002f,new(.083f,-.030f),new(.119f,-.018f),new(.101f,-.026f));
            else if(race is 1 or 2 or 5)
                Paint(head,contour,s,.0026f,new(.081f,-.033f),new(.12f,-.017f),new(.101f,-.028f));
        }
        foreach(int s in new[]{-1,1}){
            var ear=Part(head,complexion,earMesh??new SphereMesh{Radius=.032f,Height=.099f},new(.169f*s,-.041f,-.004f),new(0,-s*38,-s*17));
            Part(ear,shadow,new SphereMesh{Radius=.016f,Height=.058f},new(0,.004f,earMesh==null?-.018f:-.002f));
            Part(ear,complexion,new SphereMesh{Radius=.009f,Height=.037f},new(-s*.007f,-.005f,earMesh==null?-.026f:-.012f));
            Part(ear,metal,Shape(new(.008f,0,0),new(-.01f,.012f,.012f),new(-.054f,0,0)),new(0,-.039f,-.012f));

            if(heroFaceV7)HeroFace7Eye(s);else if(female)FemaleEye(s);else MaleEye(s);
            switch(mark){
                case 1 when s==1:
                    Paint(head,shadow,s,.006f,new(.132f,.105f),new(.105f,.032f),new(.096f,.03f));
                    Paint(head,shadow,s,.006f,new(.084f,-.027f),new(.095f,-.025f),new(.059f,-.102f));
                    break;
                case 2:
                    Paint(head,vermilion,s,.006f,new(.057f,-.06f),new(.136f,-.037f),new(.129f,-.052f));
                    Paint(head,vermilion,s,.006f,new(.077f,-.079f),new(.127f,-.059f),new(.12f,-.072f));
                    break;
                case 3 when s==-1:
                    Paint(head,line,s,.006f,new(.096f,-.039f),new(.102f,-.067f),new(.096f,-.101f),new(.089f,-.067f));
                    Paint(head,line,s,.006f,new(.069f,-.067f),new(.096f,-.061f),new(.124f,-.067f),new(.096f,-.073f));
                    Paint(head,jewel,s,.008f,new(.096f,-.055f),new(.1f,-.067f),new(.096f,-.079f),new(.092f,-.067f));
                    break;
                case 4:
                    Paint(head,line,s,.006f,new(.075f,-.024f),new(.088f,-.023f),new(.081f,-.073f),new(.072f,-.106f));
                    Paint(head,vermilion,s,.007f,new(.072f,-.093f),new(.079f,-.109f),new(.072f,-.127f),new(.066f,-.109f));
                    break;
            }
        }
        if(heroFaceV7){
            float center=HeroFaceLipY(female),w=female?.035f:.042f;
            Vector2 Mouth(float u,float v)=>new(w*u,center+v);
            region=StrokePart.Lip;
            Paint(head,blush,1,.0017f,Mouth(-1,0),Mouth(-.40f,.003f),Mouth(0,.001f),
                Mouth(.40f,.003f),Mouth(1,0),Mouth(.43f,-.008f),Mouth(-.43f,-.008f));
            Paint(head,lip,1,.003f,Mouth(-1,0),Mouth(-.42f,.0015f),Mouth(0,-.0008f),
                Mouth(.42f,.0015f),Mouth(1,0),Mouth(.45f,-.0028f),Mouth(0,-.0034f),Mouth(-.45f,-.0028f));
            region=StrokePart.LowerLip;
            Paint(head,eyeShade,1,.0017f,Mouth(-.38f,-.013f),Mouth(.38f,-.012f),
                Mouth(.15f,-.015f),Mouth(-.17f,-.015f));
        }else if(female){
            if(skull==null)Part(head,skin,Profile(28,new(.01f,0,0,.011f),new(-.035f,.009f,.012f,.005f),
                new(-.067f,.011f,.02f,-.002f),new(-.077f,.003f,.005f,.003f)),new(0,0,-.196f));
            region=StrokePart.Lip;
            Paint(head,blush,1,.002f,new(-.043f,-.118f),new(-.012f,-.116f),new(0,-.118f),
                new(.012f,-.116f),new(.042f,-.118f),new(.017f,-.131f),new(-.017f,-.131f));
            Paint(head,lip,1,.003f,new(-.043f,-.119f),new(-.012f,-.120f),new(.015f,-.120f),
                new(.043f,-.117f),new(.022f,-.123f),new(-.021f,-.123f));
            region=StrokePart.LowerLip;
            Paint(head,highlight,1,.003f,new(-.014f,-.127f),new(.008f,-.126f),new(.004f,-.130f));
            Paint(head,shadow,1,.002f,new(-.015f,-.136f),new(.015f,-.135f),new(.005f,-.139f));
        }else{
            // A continuous narrow bridge terminates in a sharp, asymmetric tip.
            if(skull==null)Part(head,skin,Profile(28,new(.022f,0,0,.011f),new(-.012f,.011f,.010f,.005f),
                new(-.051f,.014f,.023f,.005f),new(-.078f,.014f,.026f,-.004f),
                new(-.082f,.014f,.018f,-.004f),new(-.093f,.003f,.004f,.002f)),new(0,0,-.197f));
            region=StrokePart.Lip;
            if(HeroWideEye)
                Paint(head,lip,1,.003f,new(-.047f,-.125f),new(-.020f,-.120f),new(.002f,-.124f),
                    new(.024f,-.120f),new(.047f,-.125f),new(.018f,-.125f),new(-.022f,-.125f));
            else
                Paint(head,lip,1,.003f,new(-.054f,-.137f),new(-.023f,-.131f),new(.002f,-.132f),
                    new(.021f,-.131f),new(.053f,-.136f),new(.017f,-.135f),new(-.026f,-.135f));
            region=StrokePart.LowerLip;
            if(heroCutV5)Paint(head,eyeShade,1,.0017f,new(-.015f,-.142f),new(.018f,-.140f),new(.006f,-.144f));
            else if(HeroWideEye)Paint(head,shadow,1,.002f,new(-.020f,-.143f),new(.022f,-.140f),new(.010f,-.145f));
            else Paint(head,shadow,1,.002f,new(-.018f,-.152f),new(.022f,-.151f),new(.007f,-.156f));
        }
        region=StrokePart.Bite;
        float y=heroFaceV7?HeroFaceLipY(female):HeroWideEye?-.123f:female?-.12f:-.132f;
        float mouth=heroFaceV7?(female?.035f:.042f):HeroWideEye?.047f:female?.043f:.052f;
        float depth=heroFaceV7?(female?.032f:.038f):HeroWideEye?.044f:female?.041f:.046f;
        // Project a tapered mouth, broken tooth edge and tongue onto the
        // jaw. The drawing flattens to one fine line between syllables.
        Vector2 M(float u,float v)=>new(u*mouth,y+v*depth);
        Paint(head,Ink(new Color("391725")),1,.004f,M(-1,-.07f),M(-.45f,.15f),
            M(.03f,.12f),M(.48f,.14f),M(1,-.09f),M(.76f,-.62f),M(.42f,-.94f),
            M(-.01f,-1),M(-.48f,-.91f),M(-.79f,-.55f));
        Paint(head,white,1,.005f,M(-.88f,-.09f),M(-.39f,.074f),M(.48f,.063f),
            M(.9f,-.1f),M(.71f,-.32f),M(.59f,-.196f),M(-.5f,-.205f),M(-.72f,-.28f));
        Paint(head,underLid,1,.0056f,M(-.88f,-.09f),M(-.4f,.07f),M(-.68f,-.25f));
        Paint(head,Ink(new Color("b25463")),1,.005f,M(-.6f,-.71f),M(-.16f,-.53f),
            M(.17f,-.57f),M(.52f,-.75f),M(.28f,-.89f),M(-.38f,-.841f));
        var ink=Ink(Colors.White);
        ink.VertexColorUseAsAlbedo=true;
        ink.VertexColorIsSrgb=true;
        expression=Part(head,ink,drawing.Bake(),default);
    }
}



