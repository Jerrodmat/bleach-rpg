using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    bool SculptedHair(int style,Material hair,Material sheen,Material cloth,Material metal)
    {
        string id=$"Hair{style:D2}";
        if((HeroAtelierMesh(id+"Crown")??Sculpt(id+"Crown")) is not Mesh crown ||
           (HeroAtelierMesh(id+"Back")??Sculpt(id+"Back")) is not Mesh back ||
           Sculpt(id+"Glint") is not Mesh glint)return false;

        bool hero=race==1&&style==12;
        if(hero)glint=heroCutV5?SculptGaleV5():ReaperGale(heroPortraitV3||heroCutV4); // Original angular Gale silhouette.
        bool strand6=HeroHairV6Active,frost7=HeroHairFrostV7Active,ribbon9=HeroHairRibbonV9Active,wild10=HeroHairWildV10Active;
        if(wild10){crown=HeroHairWildV10Fit("Crown");glint=HeroHairWildV10Fit("Glint");back=HeroHairWildV10Fit("Back");}
        else if(ribbon9){crown=HeroHairRibbonV9Fit("Crown");glint=HeroHairRibbonV9Fit("Glint");back=HeroHairRibbonV9Fit("Back");ribbonTailV9Applied=true;}
        else if(frost7){crown=HeroHairFrostV7Fit("Crown");glint=HeroHairFrostV7Fit("Glint");back=HeroHairFrostV7Fit("Back");}
        else if(strand6){crown=HeroHairV6Fit(style,"Crown");glint=HeroHairV6Fit(style,"Glint");back=HeroHairV6Fit(style,"Back");}
        else{crown=HeroCutHair(style,"Crown",crown);glint=HeroCutHair(style,"Glint",glint);back=HeroCutHair(style,"Back",back);}
        if(hair is ShaderMaterial hairPaint){ApplyHeroPaint(hairPaint,2);HeroCutPaint(hairPaint);}
        if(sheen is ShaderMaterial sheenPaint){ApplyHeroPaint(sheenPaint,2);HeroCutPaint(sheenPaint);}
        crownLocks=Part(head,wild10?HeroHairWildV10Paint(hair):ribbon9?HeroHairRibbonV9Paint(hair):frost7?HeroHairFrostV7Paint(hair):strand6?HeroHairV6Paint(hair):hair,FittedLocks(wild10?style+10000:ribbon9?style+9000:frost7?style+7000:strand6?style+6000:heroCutV4?style+4000:heroAtelier2?style+2000:style,crown,false),default);
        Material glintPaint=hero?hair:sheen;
        if(wild10)glintPaint=HeroHairWildV10Paint(glintPaint);
        else if(ribbon9)glintPaint=HeroHairRibbonV9Paint(glintPaint);
        else if(frost7)glintPaint=HeroHairFrostV7Paint(glintPaint);
        else if(strand6)glintPaint=HeroHairV6Paint(glintPaint);
        if(heroCutV5&&glintPaint is ShaderMaterial strandPaint){
            // This single material owner carries the actual strand UV.
            // Other crown, nape and saved styles retain their old paint.
            var strand=(ShaderMaterial)strandPaint.Duplicate();
            strand.SetShaderParameter("hero_cut_v5_lock",true);
            strand.NextPass=Stroke(.94f);
            glintPaint=strand;
        }
        forelock=Part(head,glintPaint,FittedLocks(wild10?style+10000:ribbon9?style+9000:frost7?style+7000:strand6?style+6000:heroCutV5?style+5000:heroCutV4?style+4000:heroPortraitV3?style+3000:hero?style+1000:style,glint,true),default);
        if(hero && hair is ShaderMaterial ink)ink.NextPass=Stroke(heroCutV4?.94f:1.16f);
        Part(fringe,wild10?HeroHairWildV10Paint(hair):ribbon9?HeroHairRibbonV9Paint(hair):frost7?HeroHairFrostV7Paint(hair):strand6?HeroHairV6Paint(hair):hair,back,default).Name="Nape";
        if(style is 1 or 8 or 10)TieHair(style,hair,cloth,metal);
        if(style==6){
            for(int i=-1;i<=1;i++)
                Part(head,metal,Shape(new(.056f,0,0),new(.035f,.016f,.019f),new(-.058f,.011f,.014f)),
                    new(.10f+.023f*i,.197f,-.157f),new(30,0,25));
        }
        return true;
    }


    // Art benchmark: wider, sharply tapered drawn locks over the old Gale
    // crown. Keep them on the existing head/face and blend-shape pipeline.
    // All strokes and the five-point cross-sections are original geometry.
    static ArrayMesh? reaperGale, protagonistGale;
    static Mesh ReaperGale(bool portraitV3=false)
    {
        var cached=portraitV3?protagonistGale:reaperGale;
        if(cached!=null && GodotObject.IsInstanceValid(cached))return cached;
        using var st=new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        st.SetSmoothGroup(uint.MaxValue);
        void Triangle(Vector3 a,Vector3 b,Vector3 c)
        {
            st.AddVertex(a);st.AddVertex(b);st.AddVertex(c);
        }
        void Lock(params (Vector3 P,float W,float D)[] knots)
        {
            Vector3[] Section((Vector3 P,float W,float D) v)
            {
                var p=v.P;float w=v.W,d=v.D;
                return [p-Vector3.Right*w,p+new Vector3(-w*.23f,0,-d),
                    p+Vector3.Right*w,p+Vector3.Back*d*.30f];
            }
            for(int n=1;n<knots.Length;n++)
            {
                var a=Section(knots[n-1]);var b=Section(knots[n]);
                for(int i=0;i<4;i++)
                {
                    int k=(i+1)%4;
                    if(a[i]!=a[k])Triangle(a[i],a[k],b[i]);
                    if(b[i]!=b[k])Triangle(a[k],b[k],b[i]);
                }
            }
        }
        if(portraitV3)
        {
            // Shorter, rear-swept major crest. Keep the same seven lock
            // paths and cross-section topology; existing hair blend keys,
            // actual skull-space shadow and neck motion remain authoritative.
            Lock((new(-0.076f,0.264f,-0.065f),0.019f,0.012f),
                 (new(-0.105f,0.215f,-0.172f),0.064f,0.028f),
                 (new(-0.152f,0.086f,-0.217f),0.032f,0.018f),
                 (new(-0.17f,-0.07f,-0.192f),0f,0f));
            Lock((new(-0.043f,0.277f,-0.037f),0.026f,0.015f),
                 (new(-0.03f,0.213f,-0.215f),0.072f,0.032f),
                 (new(0.041f,0.124f,-0.263f),0.038f,0.019f),
                 (new(0.049f,0.047f,-0.237f),0f,0f));
            Lock((new(0.021f,0.286f,-0.031f),0.019f,0.012f),
                 (new(0.073f,0.227f,-0.206f),0.059f,0.025f),
                 (new(0.135f,0.154f,-0.226f),0.047f,0.02f),
                 (new(0.198f,0.086f,-0.185f),0f,0f));
            Lock((new(0.07f,0.249f,0.006f),0.026f,0.017f),
                 (new(0.143f,0.186f,-0.13f),0.054f,0.023f),
                 (new(0.187f,0.068f,-0.149f),0.035f,0.018f),
                 (new(0.188f,-0.048f,-0.14f),0f,0f));
            Lock((new(-0.072f,0.217f,0.025f),0.047f,0.033f),
                 (new(-0.124f,0.28f,0.066f),0.061f,0.032f),
                 (new(-0.191f,0.323f,0.143f),0f,0f));
            Lock((new(-0.006f,0.229f,0.071f),0.059f,0.04f),
                 (new(0.016f,0.3f,0.092f),0.06f,0.034f),
                 (new(0.058f,0.356f,0.22f),0f,0f));
            Lock((new(0.056f,0.225f,0.085f),0.049f,0.029f),
                 (new(0.139f,0.281f,0.137f),0.055f,0.029f),
                 (new(0.215f,0.315f,0.219f),0f,0f));
            st.GenerateNormals();
            return protagonistGale=st.Commit();
        }
        // Long asymmetrical strokes follow a deliberate side part. Do not hide
        // the eyes: center forelock ends above/between the inner brow lines.
        Lock((new(-.076f,.264f,-.065f),.019f,.012f),
             (new(-.103f,.219f,-.172f),.058f,.027f),
             (new(-.151f,.086f,-.217f),.038f,.018f),
             (new(-.172f,-.098f,-.192f),0,0));
        Lock((new(-.043f,.277f,-.037f),.026f,.015f),
             (new(-.021f,.197f,-.223f),.062f,.025f),
             (new(.031f,.089f,-.257f),.039f,.016f),
             (new(.011f,.026f,-.235f),0,0));
        Lock((new(.021f,.286f,-.031f),.019f,.012f),
             (new(.071f,.219f,-.216f),.052f,.026f),
             (new(.120f,.139f,-.226f),.036f,.015f),
             (new(.170f,.071f,-.193f),0,0));
        Lock((new(.070f,.249f,.006f),.026f,.017f),
             (new(.142f,.169f,-.137f),.051f,.022f),
             (new(.182f,.041f,-.149f),.037f,.019f),
             (new(.175f,-.083f,-.141f),0,0));
        // Broad angular crown spikes have a smaller number of intentional
        // silhouettes than the fine procedural clumps underneath the cap.
        Lock((new(-.072f,.217f,.025f),.047f,.033f),
             (new(-.124f,.300f,.018f),.055f,.032f),
             (new(-.207f,.377f,.061f),0,0));
        Lock((new(-.006f,.229f,.071f),.059f,.040f),
             (new(.001f,.326f,.063f),.052f,.032f),
             (new(-.057f,.405f,.131f),0,0));
        Lock((new(.056f,.225f,.085f),.049f,.029f),
             (new(.121f,.292f,.091f),.047f,.027f),
             (new(.197f,.348f,.141f),0,0));
        st.GenerateNormals();
        return reaperGale=st.Commit();
    }

    // Tip heights in millimetres, from temple to temple. The eyes sit near zero.
    // Vary the width and angle of adjacent locks to break up the highlight band.
    void CutFringe(int style,Material hair,Material sheen)
    {
        System.ReadOnlySpan<int> tips=style switch{
            0=>[-101,19,44,11,-29,66,28,51,-75],
            1=>[-160,45,89,113,122,77,98,18,-118],
            2=>[-222,-14,47,59,50,65,76,15,-186],
            3=>[-311,12,57,83,113,48,20,-9,-324],
            4=>[-92,21,51,89,53,102,76,12,-75],
            7=>[-47,54,99,74,115,89,81,62,-49],
            8=>[-205,-63,53,92,118,97,33,13,-171],
            9=>[-111,18,-55,-14,42,75,107,84,-67],
            10=>[-151,9,56,67,16,56,74,12,-152],
            _=>[-300,-46,48,81,99,114,44,-9,-340]
        };
        float part=style switch{0=>.102f,2=>-.043f,3=>-.076f,7=>-.066f,9=>.134f,11=>.072f,_=>0};
        for(int i=0;i<tips.Length;i++){
            float n=(i-4)*.25f, tip=tips[i]*.001f;
            float x=.182f*n, root=.091f*n+part*.69f;
            float width=(i%3==1?.042f:.057f);
            float curve=style switch{
                0 or 9=>.031f, 7=>-.02f, 10=>.004f*n, _=>-.024f*n
            };
            float ridge=.212f-.069f*n*n;
            float bend=Mathf.Lerp(.155f,tip,.52f);
            float endDepth=ridge+(i%2==0?.012f:0);
            var lockMesh=Profile(12,
                new(.257f,0,0,-.016f,root*.62f),
                new(.217f,width,.043f,-.117f+.034f*n*n,root),
                new(.161f,width*1.15f,.043f,-ridge+.024f,Mathf.Lerp(root,x,.48f)+curve*.45f),
                new(bend,width*.68f,.025f,-endDepth,Mathf.Lerp(root,x,.83f)+curve),
                new(tip,0,0,-endDepth+.006f,x));
            Part(head,i==3?sheen:hair,lockMesh,default);
        }
    }

    void BackLayers(int style,Material hair,Material sheen)
    {
        // Fan around the nape, leaving the ears visible on tied and cropped styles.
        bool gathered=style is 1 or 8 or 10;
        float length=style switch{2=>.283f,3=>.61f,4=>.222f,7=>.107f,9=>.188f,11=>.695f,_=>gathered?.127f:.177f};
        float flare=style switch{0=>.33f,4=>.398f,2=>.192f,7=>.215f,11=>.344f,_=>gathered?.158f:.262f};
        float sweep=style switch{0=>-.109f,9=>-.07f,4=>.078f,_=>.023f};
        int count=gathered||style==7?5:7;
        for(int i=-count;i<=count;i++){
            float n=(float)i/count;
            float a=n*(gathered?1.38f:1.825f);
            float end=length*(1+.124f*Mathf.Cos(i*2.6f)-.14f*n*n);
            // Pull longer strands behind the shoulder as they fall.
            float trail=length>.4f?.155f:0;
            var layer=style==11
                ? Profile(12,new(.239f,0,0,.04f),new(.146f,.076f,.055f,.179f),
                    new(.011f,.075f,.061f,.227f),new(-.145f,.069f,.047f,.264f,.046f),
                    new(-.31f,.062f,.052f,.227f,-.036f),new(-.465f,.05f,.038f,.319f,.052f),
                    new(-end,0,0,.354f,-.044f))
                : Profile(12,new(.238f,0,0,.034f),new(.16f,.075f,.05f,.154f),
                    new(.056f,.071f,.049f,.194f),new(-end*.48f,.056f,.039f,.193f+(.32f*(flare-.19f)),sweep*.24f),
                    new(-end,0,0,flare+.014f*Mathf.Cos(i*3),sweep));
            var lockNode=Part(fringe,i is -2 or 4?sheen:hair,layer,default,new(0,Mathf.RadToDeg(a),0));
            if(trail>0)lockNode.RotateX(-trail);
        }
        if(style is 0 or 4 or 7){
            var crest=Profile(12,new(.134f,0,0,.176f,.055f),new(.061f,.052f,.074f,.063f,.018f),
                new(.012f,.068f,.082f),new(-.077f,0,0,-.046f));
            for(int i=-3;i<=3;i++){
                float h=style switch{4=>1.31f,7=>.46f,_=>.76f};
                var tuft=Part(head,hair,crest,new(.049f*i,.224f-.006f*i*i,.011f),
                    new(0,i*16,style==4?-i*9:24));
                tuft.Scale=new(1,h*(1+.19f*Mathf.Sin(i*4)),h);
            }
        }
    }

    void TieHair(int style,Material hair,Material cloth,Material metal)
    {
        bool twin=style==10;
        var knot=new SphereMesh{Radius=twin?.091f:.119f,Height=twin?.197f:.232f,RadialSegments=24,Rings=12};
        var band=new TorusMesh{InnerRadius=.071f,OuterRadius=.094f,Rings=24,RingSegments=10};
        for(int side=twin?-1:1;side<=1;side+=2){
            Vector3 center=twin?new(.184f*side,.211f,.036f):new(0,.227f,.167f);
            var gathered=Part(head,hair,knot,center);
            if(style==8){
                gathered.Scale=new(.63f,.62f,.71f);
                // Pull the crown into the narrow band, keeping a continuous
                // silhouette even when the tail lifts parallel to the ground.
                Part(head,hair,Profile(14,new(.036f,0,0),new(.005f,.057f,.058f,-.006f),
                    new(-.055f,.083f,.076f,-.048f),new(-.128f,.116f,.087f,-.07f),
                    new(-.16f,0,0,-.094f)),center);
            }
            var inset=style==8?Vector3.Zero:twin?new Vector3(.031f*side,.042f,0):new Vector3(0,.043f,.044f);
            var tie=Part(head,cloth,band,center-inset,
                new(twin?0:48,0,twin?-side*42:0));
            Part(tie,metal,band,new(0,.012f,0)).Scale=new(1.03f,.34f,1.03f);
            if(twin){
                Link(head,metal,center+new Vector3(-.094f*side,-.072f,0),center+new Vector3(.107f*side,.082f,0),.009f);
                continue;
            }
            float drop=style==8?.595f:.123f;
            // Anchor at the actual tie. A pivot at the head centre would
            // pull the tail out of its band when the character dashes.
            ponytail=new Node3D{Position=center};
            head.AddChild(ponytail);
            tailLocks=new MeshInstance3D[5];
            bool ribbon9=style==8&&ribbonTailV9Applied;
            Material tailPaint=ribbon9?HeroHairRibbonV9Paint(hair):hair;
            for(int i=-2;i<=2;i++){
                // Offset the ends in depth as well as width. Leave a few
                // thin breaks in the silhouette even in a strict profile.
                float offset=style==8?i switch{-2=>.142f,-1=>-.053f,1=>.067f,2=>.106f,_=>0}:0;
                float length=.129f+drop*(1-.056f*i*i);
                Mesh tail=ribbon9?HeroHairRibbonV9Meshes.Value![$"Hair08Tail{i+2}"]:Profile(12,new(.073f,0,0,.023f),new(.021f,.063f,.074f,.08f),
                    new(-.099f,.064f,.066f,.158f),new(-length*.56f,.045f,.046f,.186f+offset*.46f),
                    new(-length*.8f,.026f,.028f,.22f+offset*.95f,.035f),
                    new(-length,0,0,.29f+offset,.058f));
                tailLocks[i+2]=Part(ponytail,tailPaint,tail,default,new(0,i*14,0));
            }
            if(style==8){
                var ribbon=Profile(8,new(.061f,0,0),new(.022f,.031f,.011f,.021f),
                    new(-.152f,.022f,.009f,.127f),new(-.38f,.029f,.007f,.237f),new(-.436f,0,0,.314f));
                bowEnds=new Node3D{Position=center};
                head.AddChild(bowEnds);
                foreach(int s in new[]{-1,1})
                    Part(bowEnds,cloth,ribbon,new Vector3(s*.066f,0,0),new(0,s*26,s*11));
            }
        }
    }
}
