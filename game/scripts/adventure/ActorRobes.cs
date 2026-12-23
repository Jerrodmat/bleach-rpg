using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    // Smooth, two-sided fabric panels. The second UV axis weights movement toward the free edge.
    static ArrayMesh ClothGrid(int columns,int rows,Func<float,float,Vector3> point,int handedness=0,Func<float,float>? clothV=null){
        var st=new SurfaceTool();st.Begin(Mesh.PrimitiveType.Triangles);
        for(int j=0;j<=rows;j++)for(int i=0;i<=columns;i++){
            float u=(float)i/columns,v=(float)j/rows;
            var tangent=point(Mathf.Min(u+.001f,1),v)-point(Mathf.Max(0,u-.001f),v);
            var down=point(u,Mathf.Min(v+.001f,1))-point(u,Mathf.Max(0,v-.001f));
            // A crossed arm can finish on the far side of the body. Keep the
            // pattern's handedness through fitting and skinning in UV2.
            if(handedness!=0)st.SetUV2(new(handedness>0?1:0,0));
            st.SetNormal(down.Cross(tangent).Normalized());st.SetUV(new(u,clothV?.Invoke(v)??v));st.AddVertex(point(u,v));
        }
        for(int j=0;j<rows;j++)for(int i=0;i<columns;i++){
            int a=j*(columns+1)+i,b=a+columns+1;
            st.AddIndex(a);st.AddIndex(b);st.AddIndex(a+1);
            st.AddIndex(b);st.AddIndex(b+1);st.AddIndex(a+1);
        }
        return st.Commit();
    }
    ShaderMaterial? haori, hakama;
    // Experimental original pattern: this does not become appearance data.
    internal static bool AcademyTailorV2Enabled=OS.GetCmdlineUserArgs().Contains("academy-tailor-v2");
    bool academyTailorV2;

    static float AcademyKnife(float phase)
    {
        float f=Mathf.PosMod(phase,Mathf.Tau)/Mathf.Tau;
        return Mathf.SmoothStep(.035f,.255f,f)*(1-Mathf.SmoothStep(.285f,.94f,f));
    }

    void Robes(int outfit,Material coat,Material trim,Material bone){
        var upper=Rig.UpperBodyPivot;
        bool sea=outfit==4;
        bool academy=outfit==Look.Academy;
        // Keep classic fallback, other origins, and Hero Atelier's Dusk
        // wardrobe unchanged. Mixed actors have independent materials.
        academyTailorV2=academy&&race==1&&useSkeleton&&!heroCutV4&&AcademyTailorV2Enabled;
        bool dusk=outfit==7 || academy;
        // Shihakushō is the chosen outfit, not the chosen haircut. Keep its
        // broad pleats, sleeves and plain overlapping lapels on every build.
        bool inkHero=race==1&&outfit==7;
        heroUniformSculpt=race==1&&(outfit==7||academy)&&HeroUniformSculptEnabled;
        heroWardrobe6=HeroWardrobe6Enabled&&heroCutV4&&heroUniformSculpt&&useSkeleton&&!heroAtelier2&&dusk;
        heroBattleCutV8=HeroBattleCutV8Enabled&&heroCutV4&&heroUniformSculpt&&useSkeleton&&!heroAtelier2&&dusk;
        Color piping=new("fdf8e8");
        Color mint=sea?new("79bfaf"):new("d0e6df");
        if(trim is ShaderMaterial material){
            var color=material.GetShaderParameter("pigment").AsColor();
            piping=color;
            mint=mint.Lerp(color,sea?.35f:.22f);
        }
        var baseColor=((ShaderMaterial)coat).GetShaderParameter("pigment").AsColor();
        hakama=Silk(academy?piping:baseColor,3);
        hakama.SetShaderParameter("leg_scale",Rig.VisualRoot.GetChild<Node3D>(0).Scale);
        hakama.SetShaderParameter("reaper_uniform",inkHero);
        hakama.SetShaderParameter("manga_fold_ink",inkHero);
        haori=dusk?Silk(baseColor.Lerp(new Color("45536f"),.29f),7):Silk(new("faf8f5"),1);
        haori.SetShaderParameter("piping",piping);
        var robeSleeve=Silk(baseColor,4);
        robeSleeve.SetShaderParameter("piping",dusk?piping:mint);
        robeSleeve.SetShaderParameter("reaper_uniform",inkHero);
        robeSleeve.SetShaderParameter("manga_fold_ink",inkHero);
        ApplyHeroPaint(hakama,3);ApplyHeroPaint(robeSleeve,3);
        HeroCutPaint(hakama);HeroCutPaint(robeSleeve);
        if(heroWardrobe6){
            hakama.SetShaderParameter("hero_wardrobe_detail",2);
            robeSleeve.SetShaderParameter("hero_wardrobe_detail",2);
        }
        if(heroBattleCutV8)hakama.SetShaderParameter("hero_battle_cut_v8",true);
        if(academyTailorV2)
        {
            hakama.SetShaderParameter("academy_tailor_v2",true);
            robeSleeve.SetShaderParameter("academy_tailor_v2",true);
        }
        if(academy && piping==new Color(Look.Dyes[7]) && trim is ShaderMaterial accent){
            // Hold the blue of the starter uniform in bright sunlight.
            // Other dyes and the wardrobe's palette indices stay untouched.
            accent.SetShaderParameter("academy_blue",true);
            hakama.SetShaderParameter("academy_blue",true);
            robeSleeve.SetShaderParameter("academy_blue",true);
        }
        var belt=Dye(new Color("edece7"));
        var fold=Dye(new Color("c1bcbb"));
        var line=Dye(new Color("383848"));
        var scarfTrim=Dye(mint);

        TieObi(upper,belt,fold,piping);
        // Extend the hakama under the sash to cover the pale kosode hem.
        if(academy)Part(upper,trim,Shape(new(.078f,.253f,.19f),new(.032f,.284f,.22f),
            new(-.046f,.311f,.219f),new(-.1f,.298f,.184f),new(-.145f,.168f,.1f),
            new(-.15f,0,0)),default).Name="AcademySash";
        if(outfit==7&&!inkHero)ShoulderMantle(upper,haori);
        for(int i=0;i<2;i++){
            int s=2*i-1;
            tails[i].Hide();ribbons[i].Hide();
            var arm=i==0?Rig.LeftArmPivot:Rig.RightArmPivot;
            var thigh=Rig.VisualRoot.GetChild<MeshInstance3D>(i);
            if(academy)thigh.MaterialOverride=trim;
            // The inside of each leg narrows toward the inseam to prevent
            // mirrored ridges fighting across the front of the hakama.
            Vector3 PantsPoint(float u,float t){
                float a=u*Mathf.Tau;
                float gather=Mathf.Sin(Mathf.Pi*t);
                // Straight through the hip and thigh. Let the pleats fan
                // only below the knee to make the stride legible.
                float flare=Mathf.Pow(t,1.17f)+.09f*gather;
                // Pressed pleats begin under the wrap and open up below
                // the knee. Offset the front ridges from the inseam.
                float phase=(inkHero?6:8)*a+.33f*Mathf.Sin(3*a)+.24f*t;
                float crease=Mathf.Pow(.5f+.5f*Mathf.Cos(phase),3)*(.19f+.81f*t);
                float diagonal=t+.072f*Mathf.Cos(a+s*.4f);
                float tuck=.015f*gather*Mathf.Sin(22*diagonal)*(1-Mathf.SmoothStep(.36f,.77f,t));
                if(academyTailorV2)
                {
                    // Six pressed, asymmetric knife pleats replace the round
                    // eight-channel bellows below the waist. Keep the seat
                    // and the inner seams anchored; only the broad outer
                    // panels gain volume. Same grid, indices and cloth UVs.
                    float pressed=Mathf.SmoothStep(.14f,.47f,t);
                    float knife=AcademyKnife(6*a+.33f*Mathf.Sin(3*a)+.24f*t)*(.19f+.81f*t);
                    crease=Mathf.Lerp(crease,knife,pressed);
                    tuck*=1-.7f*pressed;
                }
                if(heroCutV4)
                {
                    // Wide asymmetric pressed planes open from the fixed
                    // hip. A raised inner fold and broad outer plane read
                    // clearly without a bundle of cylindrical channels.
                    float pressed=Mathf.SmoothStep(.08f,.41f,t);
                    crease=Mathf.Lerp(crease,HeroCutKnife(HeroCutPleatPhase(a,t,s))*(.19f+.81f*t),pressed);
                    tuck*=1-.88f*pressed;
                }
                float radius=.166f+(inkHero?.205f:sea?.159f:.179f)*flare-(inkHero?.065f:.052f)*crease+tuck;
                float side=Mathf.Cos(a);
                float seam=1-.30f*Mathf.Max(0,-s*side)*flare;
                float length=(sea?.709f:.753f)+.022f*Mathf.Sin(3*a)-.017f*crease;
                float depth=.162f+.162f*flare-.05f*crease+tuck;
                if(academyTailorV2)
                {
                    float ease=Mathf.SmoothStep(.15f,.67f,t);
                    float outer=Mathf.Max(0,s*side);
                    // Broad hanging cloth, not extra fabric between the legs.
                    radius+=ease*(.034f*outer+.012f);
                    depth+=ease*(.021f+.012f*Mathf.Abs(Mathf.Sin(a)));
                }
                if(heroCutV4)
                {
                    var ease=HeroCutHakamaEase(a,t,s);
                    radius+=ease.X;depth+=ease.Y;
                    // Keep the original lowest hem bound, avoiding the
                    // sole; less regular scalloping reads like woven cloth.
                    length-=.008f*Mathf.SmoothStep(.4f,1,t)*Mathf.Abs(Mathf.Cos(a));
                }
                if(heroWardrobe6){
                    // Raised pressed edge in the broad outer planes. Taper
                    // to the original seat and outer hem so fit is unchanged.
                    float press=Mathf.SmoothStep(.13f,.36f,t)*(1-Mathf.SmoothStep(.68f,.89f,t));
                    float f=Mathf.PosMod(HeroCutPleatPhase(a,t,s),Mathf.Tau)/Mathf.Tau;
                    float knife=WardrobeBell((f-.095f)/.041f)-.42f*WardrobeBell((f-.31f)/.062f);
                    radius+=.007f*press*knife;
                    depth+=.006f*press*knife;
                }
                var point=new Vector3(radius*side*seam+s*.018f*t,.068f-length*t,depth*Mathf.Sin(a));
                if(heroBattleCutV8){
                    point.X=HeroBattleInnerX(point.X,a,t,s);
                    point.Y+=HeroBattleHemLift(a,t,s);
                }
                return point;
            }
            Vector3 PantsFit(float u,float v)
            {
                if(!heroWardrobe6)return PantsPoint(u,v);
                if(v<=.9f)return PantsPoint(u,v/.9f);
                return WardrobeHem(PantsPoint(u,1),(v-.9f)*10,s);
            }
            // Preserve physical panel UVs through the turnover as the
            // existing sleeve construction does, so cloth motion/pleats stay
            // in phase at the actual exterior lip instead of an open plane.
            var pants=ClothGrid(96,30,PantsFit,s,heroWardrobe6?
                v=>v<=.9f?v/.9f:1-.035f*((v-.9f)*10):null);
            trouser[i]=Part(thigh,hakama,pants,default);
            knees[i].GetChild<MeshInstance3D>(0).MaterialOverride=belt;
            ((MeshInstance3D)knees[i]).MaterialOverride=belt;
            for(int k=0;k<3;k++)Part(knees[i],line,Shape(new(0,.094f,.107f),new(-.019f,.094f,.107f)),
                new(0,-.233f-k*.034f,.004f),new(0,0,k%2==0?12:-12));
            if(!heroUniformSculpt)Part(knees[i],line,Shape(new(-.38f,.113f,.189f,-.074f),new(-.41f,.113f,.189f,-.074f)),default);
            // Cover the fitted undersleeve, including its contrasting cuff.
            foreach(var item in arm.GetChildren())
                if(item is MeshInstance3D m && m.MaterialOverride==trim)m.Hide();
            Vector3 SleevePoint(float u,float t){
                float angle=u*Mathf.Tau;
                float hem=Mathf.Pow(t,1.52f);
                float dart=t+.26f*Mathf.Sin(angle-.47f*s);
                float crease=.012f*Mathf.Cos(angle*5+t*2)*t+.009f*Mathf.Sin(dart*17)*Mathf.Sin(t*Mathf.Pi);
                float cap=.025f*(1-Mathf.SmoothStep(0,.16f,t));
                float w=.124f-cap+(inkHero?.115f:sea?.067f:.081f)*hem+crease;
                float depth=.13f-cap+(inkHero?.18f:.146f)*hem+crease;
                float back=Mathf.Sin(angle);
                // Cut the underside lower than the wrist-facing edge so the
                // hand can flex forward without passing through the cuff.
                float y=.071f-.524f*t-.145f*hem*back-.036f*s*Mathf.Cos(angle)*(1-t);
                if(heroUniformSculpt)
                {
                    // Broad, pressed folds fall into a pronounced back corner.
                    // Leave the leading/front wrist opening in the original place.
                    float backFall=Mathf.Pow(Mathf.Max(0,back),2);
                    float edge=Mathf.Pow(Mathf.Abs(Mathf.Cos(angle)),3);
                    float cut=academy?.68f:1;
                    w+=cut*hem*(.041f*edge+.018f*backFall);
                    y-=cut*hem*(.111f*backFall+.025f*edge);
                    depth+=cut*hem*.049f*backFall;
                }
                if(academyTailorV2)
                {
                    // Sew a broad, diagonal drape into the rear sleeve only.
                    // Leave the front wrist opening and shoulder cap exactly
                    // as before; taper toward the existing turned cuff.
                    float hang=Mathf.Pow(Mathf.Max(0,back),2);
                    float outer=Mathf.Max(0,s*Mathf.Cos(angle));
                    float pressed=Mathf.SmoothStep(.15f,.68f,t);
                    float fan=AcademyKnife(3*angle+.45f*t+s*.42f);
                    float panel=pressed*hang;
                    w+=panel*(.022f+.034f*outer-.018f*fan);
                    depth+=panel*(.035f-.022f*fan);
                    y-=panel*(.045f+.021f*outer);
                }
                if(heroCutV4)
                {
                    // Reshape the free middle/rear panel around three large
                    // tension folds. Taper exactly to the existing complete
                    // shoulder cap and actual turned cuff, including wrist
                    // facing edge. The far/back cloth makes an angular wing
                    // from the elbow without changing its mouth clearance.
                    float drape=Mathf.SmoothStep(.10f,.44f,t)*(1-Mathf.SmoothStep(.78f,1,t));
                    float outer=Mathf.Max(0,s*Mathf.Cos(angle));
                    float rear=Mathf.Pow(Mathf.Max(0,back),2);
                    float plane=HeroCutKnife(3*angle+.26f*t+s*.19f);
                    w+=drape*(.038f*outer+.036f*rear-.022f*plane*rear);
                    depth+=drape*(.055f*rear-.016f*plane*rear);
                    y-=drape*(.038f*rear+.022f*outer);
                }
                var point=new Vector3(w*Mathf.Cos(angle)+s*.014f*hem,y,depth*back+.102f*hem);
                return heroBattleCutV8?HeroBattleSleeve(point,angle,t,s):point;
            }
            Vector3 CuffedPoint(float u,float t)
            {
                if(t<=.8f)return SleevePoint(u,t/.8f);
                // The same mesh folds back at the hem. No floating ring or
                // second material; the UV and normal continue through the turn.
                Vector3 edge=SleevePoint(u,1);
                float f=(t-.8f)*5;
                float inward=Mathf.SmoothStep(0,.55f,f);
                edge.X=Mathf.Lerp(edge.X,s*.014f,.078f*inward);
                edge.Z=Mathf.Lerp(edge.Z,.102f,.081f*inward);
                edge.Y+=.046f*Mathf.SmoothStep(.20f,1,f);
                return heroWardrobe6?WardrobeCuff(edge,u,f,s):edge;
            }
            var sleeve=heroUniformSculpt
                ? ClothGrid(48,30,CuffedPoint,s,t=>t<=.8f?t/.8f:1-.035f*((t-.8f)*5))
                : ClothGrid(48,24,SleevePoint,s);
            Part(arm,robeSleeve,sleeve,default,new(15,0,0)).Name="Sleeve";
            // An overlapping dark lapel ends under the sash. Only the narrow
            // neckline lining remains visible above the point of the V.
            Vector3 Lapel(float u,float t){
                float path=t;
                float width=.061f*(u-.5f);
                if(dusk){
                    // Tuck the inside fold under the visible diagonal at the V.
                    if(s<0)t*=.426f;
                    float bend=Mathf.SmoothStep(0,.197f,t);
                    float center=.108f-.254f*t+.021f*Mathf.Sin(t*Mathf.Pi);
                    float drop=.75f-.617f*t-.028f*u*(1-bend);
                    float depth=-.092f-.13f*bend+.044f*t*t-.008f*s;
                    depth+=s<0?.044f*Mathf.SmoothStep(.377f,.426f,t):.051f*Mathf.SmoothStep(.865f,1,t);
                    // Return the outer edge to the chest so the lapel has
                    // thickness in profile, even as the torso twists.
                    float outer=Mathf.Max(0,u-1);
                    var foldPoint=new Vector3(s*(center+width),drop,depth+.022f*Mathf.Min(u,1)*(1-bend)+outer*.086f
                        -.006f*Mathf.Sin(Mathf.Pi*Mathf.Clamp(u,0,1)));
                    return heroWardrobe6?WardrobeLapel(foldPoint,u,path,s):foldPoint;
                }
                float x=s*(.108f-.246f*t+width);
                return new(x,.636f-.472f*t,-.211f+.041f*t*t+.16f*x*x-.007f*s);
            }
            var collar=ClothGrid(heroWardrobe6?16:8,32,(u,t)=>Lapel(dusk?u*1.6f:u,t));
            var collarPaint=Dye(baseColor.Lightened(i==0?.045f:.094f));
            if(heroWardrobe6)collarPaint.SetShaderParameter("hero_wardrobe_detail",1);
            Part(upper,collarPaint,collar,default);

            if(dusk){
                // Exposed kosode, with a strip of contrasting lining along each fold.
                Part(upper,trim,ClothGrid(2,32,(u,t)=>Lapel(inkHero?-.58f+.58f*u:-.29f+.29f*u,t)),default);
                continue;
            }
            // Continuous haori from the raised shoulder seam to a split swept hem.
            var panel=ClothGrid(56,40,(u,t)=>{
                float waist=Mathf.SmoothStep(.025f,.35f,t);
                float skirt=Mathf.SmoothStep(.315f,1,t);
                float cape=Mathf.SmoothStep(.34f,.82f,t);
                float open=.31f+.11f*waist+.97f*cape;
                float a=Mathf.Lerp(open,Mathf.Pi-.064f*skirt,u);
                float front=Mathf.Cos(a);
                // Ease over the moving sleeve cap, then narrow through
                // the ribcage. Keep the shoulder seam matched to the yoke.
                float shoulder=.077f*(1-Mathf.SmoothStep(.044f,.19f,t));
                float w=.351f+shoulder-.066f*waist+(sea?.42f:.54f)*skirt;
                float d=.243f-.026f*waist+.249f*skirt;
                float folds=(.009f+.016f*skirt)*Mathf.Sin(u*31.4f+.7f*t);
                float edge=Mathf.Sin(a);
                float drop=(sea?1.295f:1.505f)*t+.058f*Mathf.Abs(front)*(1-t);
                float y=.674f-drop+.046f*skirt*front+.062f*skirt*Mathf.Sin(a*3.4f);
                return new Vector3(s*edge*(w+folds),y,-(d+folds)*front+.135f*skirt);
            },s);
            Part(upper,haori,panel,default);
            // Sloping shoulder yoke bridges the top of the sleeve to the collar.
            var yoke=ClothGrid(20,8,(u,t)=>{
                float a=Mathf.Lerp(.31f,Mathf.Pi,u);
                float w=.174f+.254f*t;
                float d=.153f+.09f*t;
                float y=.727f-.053f*t-.058f*Mathf.Abs(Mathf.Cos(a))*t+.041f*Mathf.Sin(t*Mathf.Pi);
                return new Vector3(s*w*Mathf.Sin(a),y,-d*Mathf.Cos(a));
            });
            Part(upper,belt,yoke,default);
        }
        if(dusk)return;
        // The folds sag across the collarbones instead of intersecting the jaw.
        var neck=ClothGrid(64,22,(u,t)=>{
            float a=u*Mathf.Tau;
            float sag=.043f*Mathf.Max(0,Mathf.Cos(a));
            float fold=.013f*Mathf.Cos(15*t+3.1f*Mathf.Sin(a-.62f))*Mathf.Abs(Mathf.Cos(a));
            float radius=.225f+.036f*Mathf.Sin(t*Mathf.Pi*.84f)+fold;
            return new Vector3(radius*Mathf.Sin(a),.742f-.15f*t-sag*(.49f+t)+.023f*Mathf.Sin(2*a+t),
                -.018f-radius*Mathf.Cos(a)-.036f*Mathf.Cos(a));
        });
        Part(upper,Silk(mint,5),neck,default);
        if(!sea){
            var silkTail=Silk(mint,2);
            Part(upper,silkTail,ClothGrid(8,54,(u,t)=>{
                float k=u-.5f;
                return new Vector3(.091f+1.31f*t+.038f*k,.635f+.123f*Mathf.Sin(7.9f*t)+k*(.17f-.059f*t)+.08f*t,
                    .141f+.38f*t+.073f*Mathf.Sin(t*7)+.035f*Mathf.Sin(u*4+t*8));
            }),default);
        }else{
            Part(upper,scarfTrim,Shape(new(0,.064f,.035f),new(-.143f,.042f,.027f,-.033f,.016f),
                new(-.231f,.058f,.025f,-.021f,.041f),new(-.424f,.069f,.016f,-.051f,.072f),
                new(-.467f,.076f,.011f,-.069f,.1f),new(-.503f,0,0,-.073f,.161f)),
                new(-.092f,.606f,-.282f),new(0,0,4));
        }
    }
    void TieObi(Node3D upper,Material linen,Material shade,Color piping){
        // A fitted foundation, with opposing tension arcs from the knot
        // to the small of the back. The outer strip hides the join.
        Part(upper,shade,Shape(new(.188f,.217f,.16f),new(.166f,.233f,.174f),
            new(.121f,.237f,.18f),new(.067f,.251f,.187f),new(.058f,.241f,.18f)),default);
        var obiEnds=Silk(new Color("f6f3e8"),6);
        obiEnds.SetShaderParameter("piping",piping);
        Material wrapPaint=linen;
        if(heroWardrobe6){
            obiEnds.SetShaderParameter("hero_wardrobe_detail",3);
            if(linen is ShaderMaterial silk)wrapPaint=WardrobePaint(silk,3);
        }
        foreach(int s in new[]{-1,1}){
            var wrap=ClothGrid(48,6,(u,t)=>{
                float theta=u*Mathf.Tau;
                float y=.124f+.065f*(.5f-t)+s*(.021f+.018f*Mathf.Sin(theta));
                float radius=(.185f-y)*.167f+.005f*Mathf.Sin(Mathf.Pi*t)+s*.003f;
                if(heroWardrobe6){
                    // Raised linen selvedge and diagonal tension, no extra
                    // wraps or alteration to the waist underneath.
                    float edge=.0038f*(WardrobeBell((t-.12f)/.08f)+WardrobeBell((t-.87f)/.08f));
                    float tension=.0028f*WardrobeBell((t-.48f-.17f*Mathf.Sin(theta+s*.4f))/.12f);
                    radius+=edge+tension;
                }
                return new Vector3((.237f+radius)*Mathf.Sin(theta),y,
                    -(.178f+radius)*Mathf.Cos(theta));
            });
            Part(upper,wrapPaint,wrap,default);
            // Angled ends sit on separate depth planes. Only the trailing
            // part is free to move, so the knot cannot detach in a turn.
            var ribbon=ClothGrid(10,24,(u,t)=>{
                float k=u-.5f;
                float x=s*(.022f+.086f*t+.017f*Mathf.Sin(t*5))+.056f*k;
                float y=.119f-(s<0?.29f:.191f)*t+.043f*s*k*t;
                float z=-.224f-.012f*s-.036f*Mathf.Sin(3.1f*t)-.01f*Mathf.Sin(u*6+t);
                return new Vector3(x,y,z);
            },s);
            Part(upper,obiEnds,ribbon,default);
            Part(upper,linen,Shape(new(.033f,0,0),new(.029f,.036f,.025f),
                new(-.041f,.037f,.026f),new(-.048f,0,0)),new(.036f*s,.124f,-.206f),new(0,0,54*s));
        }
        Part(upper,shade,Shape(new(.048f,.016f,.015f),new(.036f,.046f,.04f),
            new(-.035f,.046f,.037f),new(-.044f,.015f,.018f)),new(0,.124f,-.218f),new(0,0,-17));
        Part(upper,linen,Shape(new(.044f,.023f,.019f),new(.028f,.04f,.031f),
            new(-.036f,.036f,.036f),new(-.047f,.022f,.022f)),new(0,.127f,-.236f),new(0,0,18));
    }

    static void ShoulderMantle(Node3D upper,Material silk){
        // One open panel on the off-hand side. It passes behind the armhole
        // and widens below the elbow, clear of the scabbard and sword hand.
        var mantle=ClothGrid(36,48,(u,v)=>{
            // Six rows turn over the top of the shoulder. The inner edge
            // disappears into the back of the raised neckline.
            float cap=Mathf.Max(0,1-v*8);
            float t=Mathf.Max(0,(v*8-1)/7);
            float flare=Mathf.SmoothStep(.28f,.91f,t);
            float shoulder=1-Mathf.SmoothStep(0,.20f,t);
            float angle=Mathf.Lerp(.65f+1.22f*(1-shoulder)-.46f*flare,3.50f-.22f*t,u);
            float fold=.025f*Mathf.Sin(19*u+2*t)*(.19f+flare);
            float w=.335f+.046f*shoulder+.467f*flare+fold;
            float d=.229f+.231f*flare+fold;
            float x=-w*Mathf.Sin(angle)-.16f*flare;
            float y=.667f-.031f*Mathf.Cos(angle)-t*(1.247f+.185f*Mathf.Sin(Mathf.Pi*u))+.05f*flare*Mathf.Sin(12*u);
            float z=-d*Mathf.Cos(angle)+.195f*flare;
            var collar=new Vector3(-.092f*Mathf.Sin(angle),.712f,-.109f*Mathf.Cos(angle));
            return new Vector3(x,y,z).Lerp(collar,cap)+Vector3.Up*(.019f*Mathf.Sin(Mathf.Pi*cap));
        },-1);
        Part(upper,silk,mantle,default).Name="ShoulderMantle";
    }

    void LayeredHair(int style,Material hair,Material sheen,Material metal){
        bool longHair=style==6;
        for(int i=-8;i<=8;i++){
            float a=i*.231f;
            float length=longHair?.48f+.084f*Mathf.Sin(3*i):.25f+.039f*Mathf.Cos(2*i);
            var strand=Profile(12,new(.238f,0,0,-.086f),new(.168f,.074f,.053f,.011f),
                new(.051f,.074f,.058f,.068f),new(-length*.47f,.048f,.046f,.115f),
                new(-length,0,0,.175f+.043f*Mathf.Sin(i),.078f));
            Part(fringe,i%6==1?sheen:hair,strand,new(.135f*Mathf.Sin(a),.016f,.135f*Mathf.Cos(a)),
                new(longHair?-5:-24,Mathf.RadToDeg(a),longHair?7:-18));
        }
        // End each fringe lock in a sharp tip, with its root buried under the crown.
        for(int i=-5;i<=5;i++){
            float n=i/5f;
            float start=longHair?n*.11f:-.107f+n*.067f;
            float finish=longHair?n*.187f:n*.169f+.023f;
            float tip=longHair?.145f-.249f*Mathf.Abs(n):.115f-.161f*Mathf.Abs(n);
            if(i==1||i==-4)tip-=i==1?.085f:.054f;
            if(Mathf.Abs(i) is 2 or 3)tip=Mathf.Max(tip,.022f);
            var fringeLock=Profile(12,new(.236f,0,0,-.032f,start),new(.214f,.046f,.037f,-.135f,start*.87f),
                new(.17f,.064f,.041f,-.19f+n*n*.059f,Mathf.Lerp(start,finish,.36f)),
                new(Mathf.Lerp(.15f,tip,.44f),.042f,.028f,-.223f+n*n*.071f,Mathf.Lerp(start,finish,.79f)),
                new(tip,0,0,-.224f+n*n*.072f,finish));
            Part(head,i==-3?sheen:hair,fringeLock,default);
        }
        if(!longHair){
            for(int i=-4;i<=4;i++)
                Part(head,hair,Shape(new(.095f,0,0,.2f,.046f),new(.027f,.073f,.081f,.066f),new(-.054f,.076f,.066f)),
                    new(.039f*i,.194f-.004f*i*i,.009f),new(0,i*13,0));
        }else{
            for(int i=-1;i<=1;i++)
                Part(head,metal,Shape(new(.056f,0,0),new(.035f,.016f,.019f),new(-.058f,.011f,.014f)),new(.10f+.023f*i,.197f,-.157f),new(30,0,25));
        }
    }
}

