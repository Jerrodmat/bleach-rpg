using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    enum BowCrest
    {
        Kite, Scale, Flame, Citadel, Vial, Wake, Marionette, Balance, Spark, Thorn, Crown,
        Cage, Fist, Bell, Horn, Bolt, Mirror, Spiral, Jaw, Iris, Petal, Barrel, Notch, Star,
        Stitch, Sickle, Veil, Feather, Broken, Meteor, Rail, Sundial, Cross, Wheel
    }

    readonly record struct BowFrame(BowCrest Crest, BowCrest Inlay, MotionKind Motion,
        float Heel, float Elbow, float Hook, float Width, float Span, float Rise, int Lead = 1);

    void BowSchool(string name)
    {
        if(Visual.Race==2)
        {
            if(name=="Polar Shift")QuincySignature(false);
            else if(name=="Forked Future")QuincySignature(true);
            else BowQuincy(BowSchoolFrame(name));
        }
        else BowKeepsake(name);
    }

    // Heel, elbow and hook are authored in depth. The string notches stay aligned
    // with the rig across all four transformations.
    static BowFrame BowSchoolFrame(string name) => name switch
    {
        "Silver Kite"=>new(BowCrest.Kite,BowCrest.Feather,MotionKind.Flap,-.14f,-.36f,-.19f,.06f,1.22f,.44f),
        "Blue Veins"=>new(BowCrest.Scale,BowCrest.Spiral,MotionKind.Shield,.08f,-.28f,-.02f,.12f,.84f,-.11f),
        "Red Artery"=>new(BowCrest.Flame,BowCrest.Notch,MotionKind.Rise,-.09f,-.18f,-.46f,.09f,1.48f,.64f,-1),
        "Silver Circuit"=>new(BowCrest.Citadel,BowCrest.Star,MotionKind.Orbit,-.28f,-.30f,.07f,.047f,1.18f,.08f),
        "Glass Capsule"=>new(BowCrest.Vial,BowCrest.Cage,MotionKind.Drift,.12f,-.08f,-.32f,.053f,.83f,.39f,-1),
        "Sky Runner"=>new(BowCrest.Wake,BowCrest.Rail,MotionKind.Tail,-.04f,-.53f,-.33f,.035f,1.53f,-.66f),
        "Puppet Frame"=>new(BowCrest.Marionette,BowCrest.Stitch,MotionKind.Coil,.12f,-.13f,-.47f,.043f,1.05f,.92f,-1),
        "Broken Scales"=>new(BowCrest.Balance,BowCrest.Broken,MotionKind.Float,-.13f,-.33f,.12f,.069f,1.14f,.31f),
        "Blast Seed"=>new(BowCrest.Spark,BowCrest.Meteor,MotionKind.Spin,-.32f,-.06f,-.38f,.068f,.78f,.71f),
        "Dread Briar"=>new(BowCrest.Thorn,BowCrest.Jaw,MotionKind.Coil,-.19f,-.32f,-.45f,.057f,1.4f,-.27f,-1),
        "Cinder Finger"=>new(BowCrest.Crown,BowCrest.Flame,MotionKind.Rise,.15f,-.24f,-.42f,.085f,1.22f,.95f),
        "Iron Letter"=>new(BowCrest.Cage,BowCrest.Scale,MotionKind.Shield,-.38f,-.39f,-.12f,.14f,1.04f,.02f),
        "Closed Cell"=>new(BowCrest.Citadel,BowCrest.Cage,MotionKind.Shield,.13f,-.41f,-.09f,.082f,1.17f,.81f,-1),
        "Heavy Arms"=>new(BowCrest.Fist,BowCrest.Notch,MotionKind.Shield,-.04f,-.39f,-.25f,.152f,.85f,.2f),
        "Unsaid Word"=>new(BowCrest.Bell,BowCrest.Wake,MotionKind.Float,.13f,-.05f,-.26f,.055f,.91f,-.43f,-1),
        "Great Voice"=>new(BowCrest.Horn,BowCrest.Bell,MotionKind.Flap,-.25f,-.43f,.14f,.119f,1.52f,.21f),
        "Sky Circuit"=>new(BowCrest.Bolt,BowCrest.Citadel,MotionKind.Rise,.03f,-.44f,-.14f,.058f,1.47f,.75f),
        "Polar Shift"=>new(BowCrest.Mirror,BowCrest.Balance,MotionKind.Spin,-.32f,.14f,-.24f,.057f,1.12f,.51f,-1),
        "Dose Measure"=>new(BowCrest.Spiral,BowCrest.Vial,MotionKind.Coil,.09f,-.29f,.13f,.053f,.91f,.64f),
        "Gorge"=>new(BowCrest.Jaw,BowCrest.Fist,MotionKind.Shield,-.35f,-.49f,-.12f,.121f,1.48f,-.23f,-1),
        "Clockwork Eye"=>new(BowCrest.Iris,BowCrest.Sundial,MotionKind.Spin,.15f,-.12f,-.44f,.061f,1.07f,.48f),
        "Heart Halo"=>new(BowCrest.Petal,BowCrest.Mirror,MotionKind.Orbit,-.16f,-.38f,.19f,.07f,1.16f,.56f,-1),
        "Wind Pistol"=>new(BowCrest.Barrel,BowCrest.Bolt,MotionKind.Drift,-.23f,-.46f,-.32f,.099f,1.43f,-.3f),
        "Kill Tally"=>new(BowCrest.Notch,BowCrest.Star,MotionKind.Flap,-.33f,-.33f,.16f,.083f,1.18f,-.26f,-1),
        "Ring Hero"=>new(BowCrest.Star,BowCrest.Wheel,MotionKind.Spin,-.20f,-.45f,-.11f,.087f,1.04f,.75f),
        "Blind Seam"=>new(BowCrest.Stitch,BowCrest.Citadel,MotionKind.Drift,.14f,.04f,-.43f,.032f,1.26f,.25f,-1),
        "Bent Arrow"=>new(BowCrest.Sickle,BowCrest.Wake,MotionKind.Flap,-.09f,-.44f,.16f,.083f,1.52f,.44f),
        "Stolen Face"=>new(BowCrest.Mirror,BowCrest.Veil,MotionKind.Shield,-.27f,-.37f,-.03f,.085f,.96f,.16f,-1),
        "Stolen Memory"=>new(BowCrest.Veil,BowCrest.Mirror,MotionKind.Drift,.19f,-.11f,-.34f,.062f,1.19f,-.28f),
        "Blood Marionette"=>new(BowCrest.Marionette,BowCrest.Jaw,MotionKind.Tail,-.14f,.04f,-.32f,.07f,1.56f,-.66f,-1),
        "Halo Engine"=>new(BowCrest.Wheel,BowCrest.Bolt,MotionKind.Spin,-.36f,-.16f,-.4f,.085f,1.42f,.42f),
        "Broken Glove"=>new(BowCrest.Broken,BowCrest.Rail,MotionKind.Drift,-.26f,-.39f,.26f,.059f,1.3f,.65f,-1),
        "Nerve Tree"=>new(BowCrest.Thorn,BowCrest.Marionette,MotionKind.Rise,.09f,-.19f,-.43f,.081f,1.24f,1.06f),
        "Giant Heart"=>new(BowCrest.Fist,BowCrest.Petal,MotionKind.Shield,-.23f,-.5f,-.16f,.159f,1.31f,.65f,-1),
        "Meteor Sketch"=>new(BowCrest.Meteor,BowCrest.Iris,MotionKind.Orbit,-.13f,-.46f,-.29f,.11f,1.43f,.91f),
        "White Barrel"=>new(BowCrest.Rail,BowCrest.Barrel,MotionKind.Drift,-.36f,-.45f,-.42f,.048f,1.54f,.06f),
        "Forked Future"=>new(BowCrest.Sundial,BowCrest.Cross,MotionKind.Crown,.13f,-.47f,-.06f,.071f,1.12f,.66f,-1),
        "Absent Star"=>new(BowCrest.Broken,BowCrest.Star,MotionKind.Drift,.13f,-.36f,-.22f,.043f,1.25f,-.46f),
        "Hollow Medal"=>new(BowCrest.Cross,BowCrest.Wheel,MotionKind.Shield,-.16f,-.12f,-.28f,.12f,1.09f,.4f,-1),
        "White Choir"=>new(BowCrest.Feather,BowCrest.Horn,MotionKind.Flap,-.12f,-.3f,.13f,.097f,1.59f,.89f),
        _=>throw new System.ArgumentOutOfRangeException(nameof(name),name,"Unrecognized Quincy school")
    };

    static Vector3 BowDepth(float y,float z)=>new(0,y,z);

    void BowQuincy(BowFrame frame)
    {
        int stage=Stage switch { Manifestation.FinalForm=>1,Manifestation.FinalForm2=>2,Manifestation.Vollstandig=>3,_=>0 };
        var forge=new Forge();
        forge.Stroke(BowDepth(-.16f,0),BowDepth(.16f,0),.073f,.073f,ink,bone,Vector3.Right);
        for(int bead=-2;bead<=2;bead++)
            forge.Arc(BowDepth(.052f*bead,0),Vector3.Right*.075f,Vector3.Back*.069f,.011f,gold,count:12);

        foreach(int side in new[]{-1,1})
        {
            float flare=(stage*.034f)+(side==frame.Lead?.025f:0);
            var grip=BowDepth(.122f*side,0);
            var heel=BowDepth(.265f*side,frame.Heel);
            var elbow=BowDepth(.51f*side,frame.Elbow-flare);
            var hook=BowDepth(.718f*side,frame.Hook-flare);
            var nock=BowDepth(.816f*side,.118f);
            float w=frame.Width*(1+.09f*stage);
            forge.Stroke(grip,heel,.052f,w,ink,gold,Vector3.Right);
            forge.Stroke(heel,elbow,w,w*.78f,ink,tone,Vector3.Right);
            forge.Stroke(elbow,hook,w*.78f,w*.49f,tone,edge,Vector3.Right);
            forge.Stroke(hook,nock,w*.49f,.028f,bone,edge,Vector3.Right);
            forge.Stroke(heel+Vector3.Right*.044f,elbow+Vector3.Right*.035f,.014f,.009f,gold,edge,Vector3.Right);
            forge.Stroke(nock,nock+BowDepth(.035f*side,-.05f),.034f,.004f,gold,bone,Vector3.Right);

            // The crest is built into the limb. Final Form adds a branch that
            // starts from the same joint without moving its string notch.
            var basePoint=elbow+Vector3.Right*(.024f*side);
            BowSeal(forge,frame.Inlay,basePoint,.24f+w,side,true);
            if(stage==0)continue;
            var branch=BowDepth((.74f+.085f*stage)*side,frame.Elbow-.17f-flare);
            forge.Stroke(heel,branch,.020f,.006f,tone,edge,Vector3.Right);
            forge.Stroke(hook,branch,w*.42f,0,bone,edge,Vector3.Right);
            if(stage<2)continue;
            BowSeal(forge,frame.Crest,branch,.25f+(stage-2)*.09f,side,true);
            if(stage==3)
                forge.Stroke(nock,branch+BowDepth(.113f*side,-.10f),.024f,0,gold,edge,Vector3.Right);
        }
        // Preserve the actor's draw points for ranged variants.
        if(frame.Crest is BowCrest.Rail or BowCrest.Barrel)
        {
            bool rifle=frame.Crest==BowCrest.Rail;
            float muzzle=rifle?-1.14f:-.65f;
            forge.Stroke(BowDepth(0,.08f),BowDepth(0,muzzle),.115f,.084f,bone,ink,Vector3.Right);
            forge.Arc(BowDepth(0,muzzle),Vector3.Right*.078f,Vector3.Up*.078f,.024f,ink,count:14);
            forge.Stroke(BowDepth(-.20f,.07f),BowDepth(0,-.03f),.064f,.079f,ink,gold,Vector3.Right);
            if(rifle)
            {
                forge.Stroke(BowDepth(.09f,-.32f),BowDepth(.22f,-.32f),.047f,.032f,ink,bone,Vector3.Right);
                forge.Stroke(BowDepth(.22f,-.11f),BowDepth(.22f,-.58f),.065f,.092f,ink,gold,Vector3.Right);
            }
        }
        forge.Mount(weapon);

        BowAdornment(frame.Crest,frame.Inlay,frame.Motion,frame.Span,frame.Rise,frame.Lead,stage);
    }

    void BowAdornment(BowCrest shape,BowCrest detail,MotionKind motion,float span,float rise,int lead,int stage)
    {
        if(stage==0)
        {
            var badge=new Forge();
            BowSeal(badge,shape,Vector3.Zero,span*.50f,lead);
            Attach(badge,new(.34f*lead,1.42f+rise*.29f,.27f),motion,lead);
            return;
        }

        foreach(int side in new[]{-1,1})
        {
            if(stage==1 && side!=lead)continue;
            var part=new Forge();
            BowWing(part,shape,detail,span*(stage==3?1.18f:1),rise,side,stage);
            Attach(part,new(.23f*side,1.43f,.27f),motion,side);
        }

        if(stage<2)return;
        var crown=new Forge();
        if(stage==2)BowSeal(crown,detail,Vector3.Zero,.44f,lead);
        if(stage==3)
        {
            Vector3 Ray(int i)
            {
                float a=Mathf.Tau*i/5;
                return new Vector3(Mathf.Sin(a),.24f*Mathf.Cos(a),Mathf.Cos(a));
            }
            for(int i=0;i<5;i++)
            {
                crown.Stroke(Vector3.Zero,Ray(i)*.48f,.041f,.072f,tone,edge);
                crown.Stroke(Ray(i)*.48f,Ray(i+1)*.48f,.016f,.016f,tone,edge);
            }
        }
        Attach(crown,new(0,stage==3?2.26f:2.16f,.26f),MotionKind.Crown,lead);
    }

    void BowWing(Forge part,BowCrest shape,BowCrest detail,float span,float rise,int side,int stage)
    {
        if(stage==3 && shape==BowCrest.Rail)
        {
            // Four fans on each shoulder, each with three open firing ports.
            var jade=new Color("7ff1ab");
            for(int i=0;i<4;i++)
            {
                float a=i*.68f-.91f;
                var axis=new Vector3(side*Mathf.Cos(a),Mathf.Sin(a),.12f);
                var cross=new Vector3(-side*Mathf.Sin(a),Mathf.Cos(a),0);
                part.Stroke(Vector3.Zero,axis*.48f,.064f,.12f,jade,bone);
                for(int j=0;j<3;j++)
                    part.Arc(axis*(.62f+.32f*j),axis*.16f,cross*(.102f+.035f*j),.041f,jade,count:14);
                part.Stroke(axis*1.42f,axis*span,.14f,0,jade,edge);
            }
            return;
        }
        if(stage==3 && shape==BowCrest.Spark)
        {
            var red=new Color("ff4451");
            var end=new Vector3(side*1.29f,.74f,.04f);
            part.Stroke(Vector3.Zero,end,.13f,.065f,red,bone);
            for(int i=1;i<=5;i++)
            {
                var at=end*(i*.19f);
                var drop=at+Vector3.Down*(.28f+i*.08f);
                part.Stroke(at,drop,.012f,.096f,red,red);
                part.Stroke(drop,drop+Vector3.Down*.15f,.096f,0,red,edge);
            }
            return;
        }
        if(stage==3 && shape==BowCrest.Marionette && detail==BowCrest.Jaw)
        {
            for(int i=0;i<5;i++)
            {
                var joint=new Vector3(side*(.37f+i*.24f),.18f+i*.10f,.09f);
                part.Stroke(i==0?Vector3.Zero:joint-new Vector3(side*.24f,.10f,0),joint,.05f,.037f,bone,ink);
                part.Stroke(joint,joint+new Vector3(side*.21f,-.53f-.09f*i,.06f),.073f,0,bone,ink);
            }
            return;
        }
        float scale=span*.71f;
        var wrist=new Vector3(span*.63f*side,rise*.53f,.07f);
        var heel=new Vector3(span*.20f*side,rise*.16f,0);
        var point=new Vector3(span*side,rise,.13f);
        part.Stroke(Vector3.Zero,heel,.10f,.07f,ink,gold);
        part.Stroke(heel,wrist,.07f,.036f,ink,tone);
        BowSeal(part,shape,wrist,scale,side);
        if(stage==3 && shape==BowCrest.Sundial)
            for(int i=0;i<3;i++)
                BowSeal(part,BowCrest.Iris,wrist+Vector3.Down*(.32f*i)+Vector3.Back*.05f,.25f,side);
        BowSeal(part,detail,heel,scale*.33f,side);
        if(stage<3)return;
        var lower=new Vector3(span*.53f*side,rise*.38f-.45f,.16f);
        if(shape is BowCrest.Cage or BowCrest.Citadel or BowCrest.Scale or BowCrest.Fist)
        {
            part.Stroke(heel,lower,.091f,.047f,tone,edge);
            part.Stroke(lower,point,.047f,0,bone,edge);
        }
        else
        {
            part.Stroke(wrist,point,.048f,0,bone,edge);
            BowSeal(part,shape==BowCrest.Thorn && detail==BowCrest.Jaw?BowCrest.Iris:detail,lower,scale*.64f,side);
            part.Stroke(heel,lower,.042f,.012f,ink,tone);
        }
    }

    // Crest shapes are drawn in their own plane so the same forged symbol can
    // read broadside on a wing and sideways along a bow limb.
    void BowSeal(Forge g,BowCrest shape,Vector3 at,float r,int side,bool limb=false)
    {
        Vector3 x=(limb?Vector3.Back:Vector3.Right)*side*r,y=Vector3.Up*r;
        Vector3 normal=limb?Vector3.Right:Vector3.Back;
        Vector3 Pt(float a,float b)=>at+x*a+y*b;
        void Path(float width,Color tint,params (float X,float Y)[] path)
        {
            for(int i=1;i<path.Length;i++)
                g.Stroke(Pt(path[i-1].X,path[i-1].Y),Pt(path[i].X,path[i].Y),
                    width*r,i==path.Length-1?width*r*.38f:width*r,tint,edge,normal);
        }
        void Oval(float a,float b,float h,float v,float w,Color tint,float start=0,float sweep=Mathf.Tau)
            =>g.Arc(Pt(a,b),x*h,y*v,w*r,tint,start,sweep,18);
        void Facet(float a,float b,float c,float d,float w,Color tint)
            =>g.Stroke(Pt(a,b),Pt(c,d),w*r,0,tint,edge,normal);

        switch(shape)
        {
            case BowCrest.Kite:
                Path(.067f,gold,(-.58f,0),(.21f,.73f),(.97f,.22f),(.22f,-.77f),(-.58f,0));
                Facet(-.48f,-.04f,.92f,.23f,.19f,tone);
                Path(.035f,bone,(.22f,-.67f),(.33f,.11f),(.21f,.67f));
                break;
            case BowCrest.Scale:
                for(int i=0;i<3;i++)
                {
                    float t=i*.35f;
                    Path(.104f,i==0?bone:tone,(-.32f+t,.55f),(.19f+t,.27f),(.14f+t,-.34f),(-.13f+t,-.52f),(-.32f+t,.55f));
                    Facet(-.28f+t,.46f,.13f+t,-.35f,.17f,ink);
                }
                break;
            case BowCrest.Flame:
                for(int i=0;i<3;i++)
                {
                    float t=i*.22f;
                    Path(.111f,i==1?gold:tone,(-.32f+t,-.38f),(.34f+t,-.13f+t),(.16f+t,.11f+t),(.61f+t,.67f+.21f*i));
                }
                break;
            case BowCrest.Citadel:
                Path(.065f,gold,(-.36f,-.54f),(-.36f,.44f),(.89f,.44f),(.89f,-.54f),(-.36f,-.54f));
                for(int i=0;i<4;i++)
                {
                    float a=-.24f+i*.32f;
                    Path(.052f,tone,(a,-.50f),(a,.69f),(a+.10f,.83f));
                }
                break;
            case BowCrest.Vial:
                for(int i=0;i<3;i++)
                {
                    float a=i*.37f;
                    Oval(a,-.07f,.14f,.39f,.056f,tone);
                    Path(.067f,gold,(a-.13f,.34f),(a+.13f,.34f));
                    Facet(a,-.43f,a,.14f,.11f,bone);
                }
                break;
            case BowCrest.Wake:
                for(int i=0;i<3;i++)
                    Oval(-.10f,-.35f+i*.30f,1.03f-i*.14f,.41f,.073f-i*.012f,i==0?bone:tone,-.92f,1.44f);
                Facet(.54f,-.12f,1.19f,-.44f,.066f,gold);
                break;
            case BowCrest.Marionette:
                Path(.079f,gold,(-.40f,.38f),(.31f,.73f),(.94f,.40f),(.31f,.22f),(-.40f,.38f));
                for(int i=0;i<4;i++)
                {
                    float a=-.26f+i*.37f,b=-.32f-.12f*(i%2);
                    Path(.027f,bone,(a,.43f),(a+.08f,b));
                    Facet(a+.08f,b,a+.08f,b-.28f,.097f,tone);
                }
                break;
            case BowCrest.Balance:
                Path(.067f,gold,(.28f,.62f),(.28f,-.59f));
                Path(.084f,bone,(-.45f,.28f),(.29f,.46f),(.99f,.62f));
                Oval(-.33f,.01f,.28f,.17f,.045f,tone,Mathf.Pi,Mathf.Pi);
                Oval(.85f,.27f,.30f,.17f,.045f,tone,Mathf.Pi,Mathf.Pi);
                Path(.032f,gold,(-.58f,.04f),(-.35f,.30f),(-.09f,.04f));
                Path(.032f,gold,(.62f,.30f),(.85f,.58f),(1.13f,.30f));
                break;
            case BowCrest.Spark:
            case BowCrest.Star:
                for(int i=0;i<(shape==BowCrest.Star?5:9);i++)
                {
                    float a=i*Mathf.Tau/(shape==BowCrest.Star?5:9)+.32f;
                    float len=shape==BowCrest.Star?.77f:(i%2==0?.78f:.46f);
                    Facet(.28f,.02f,.28f+Mathf.Cos(a)*len,Mathf.Sin(a)*len,.151f,i%2==0?tone:gold);
                }
                if(shape==BowCrest.Star)Oval(.28f,0,.25f,.25f,.038f,gold);
                break;
            case BowCrest.Thorn:
                Path(.094f,ink,(-.51f,-.45f),(-.07f,-.05f),(.24f,.17f),(.68f,.35f),(1.18f,.66f));
                for(int i=0;i<5;i++)
                {
                    float t=.27f*i;
                    Facet(-.34f+t,-.29f+t*.68f,-.22f+t,-.66f+t*.36f,.12f,tone);
                    Facet(-.30f+t,-.23f+t*.68f,-.48f+t,.21f+t*.61f,.087f,bone);
                }
                break;
            case BowCrest.Crown:
                Path(.075f,gold,(-.39f,-.42f),(-.56f,.49f),(-.05f,.03f),(.31f,.80f),(.56f,.03f),(1.09f,.51f),(.96f,-.41f),(-.39f,-.42f));
                Facet(-.32f,-.20f,.96f,-.20f,.14f,tone);
                break;
            case BowCrest.Cage:
                Path(.15f,ink,(-.40f,-.36f),(-.40f,.45f),(.71f,.57f),(1.03f,.25f),(.93f,-.40f),(-.40f,-.36f));
                Path(.046f,gold,(-.29f,-.28f),(-.29f,.34f),(.68f,.48f),(.88f,.21f),(.78f,-.25f),(-.29f,-.28f));
                Path(.075f,tone,(-.28f,.34f),(.78f,-.25f));
                Path(.075f,tone,(-.26f,-.26f),(.69f,.46f));
                break;
            case BowCrest.Fist:
                Facet(-.3f,0,.53f,.09f,.42f,ink);
                for(int i=0;i<4;i++)
                {
                    float b=-.36f+.235f*i;
                    Path(.095f,i==0?bone:tone,(.05f,b),(.61f,b+.13f),(.96f,b-.08f),(.64f,b-.19f));
                }
                Facet(.25f,-.47f,.72f,-.40f,.15f,gold);
                break;
            case BowCrest.Bell:
                Path(.085f,tone,(-.41f,-.21f),(-.17f,.02f),(-.08f,.56f),(.35f,.65f),(.60f,.19f),(.96f,-.17f),(-.41f,-.21f));
                Oval(.29f,-.22f,.68f,.19f,.053f,gold);
                Facet(.32f,-.25f,.32f,-.59f,.105f,bone);
                break;
            case BowCrest.Horn:
                Oval(.20f,.06f,.71f,.47f,.083f,tone,-2.7f,3.62f);
                Oval(.29f,.08f,.54f,.34f,.041f,gold,-2.61f,3.44f);
                Path(.131f,bone,(.23f,-.41f),(.63f,-.34f),(.87f,.14f),(1.05f,.58f));
                break;
            case BowCrest.Bolt:
                Path(.14f,tone,(-.49f,-.49f),(.11f,.23f),(.38f,-.05f),(1.13f,.72f));
                Path(.049f,bone,(-.33f,-.41f),(.11f,.31f),(.42f,.06f),(.87f,.62f));
                Facet(.35f,-.27f,.77f,.06f,.101f,gold);
                break;
            case BowCrest.Mirror:
                Oval(.27f,.04f,.66f,.59f,.078f,gold);
                Oval(.27f,.04f,.51f,.43f,.034f,bone);
                Facet(-.15f,-.24f,.62f,.40f,.247f,tone);
                Path(.024f,bone,(-.16f,-.08f),(.42f,.36f));
                break;
            case BowCrest.Spiral:
                for(int i=0;i<2;i++)
                    Oval(i*.27f,i*.12f,.47f+i*.24f,.36f+i*.17f,.067f-i*.015f,i==0?gold:tone,-.8f+i,4.75f);
                Facet(-.30f,-.17f,.23f,.15f,.096f,bone);
                break;
            case BowCrest.Jaw:
                Path(.11f,tone,(-.47f,.04f),(-.15f,.49f),(.67f,.56f),(1.14f,.25f));
                Path(.101f,bone,(-.47f,.04f),(-.13f,-.37f),(.77f,-.38f),(1.14f,-.16f));
                for(int i=0;i<4;i++)
                {
                    float a=i*.24f;
                    Facet(a,.49f,a+.05f,.12f,.095f,bone);
                    Facet(a+.12f,-.37f,a+.17f,-.14f,.084f,gold);
                }
                break;
            case BowCrest.Iris:
                Path(.075f,bone,(-.51f,.02f),(-.01f,.47f),(.54f,.49f),(1.14f,.04f),(.58f,-.44f),(0,-.44f),(-.51f,.02f));
                Oval(.32f,.03f,.30f,.39f,.049f,gold);
                Facet(.32f,-.31f,.32f,.37f,.17f,tone);
                break;
            case BowCrest.Petal:
                Oval(.02f,.17f,.27f,.40f,.089f,tone,-1.22f,4.67f);
                Oval(.54f,.17f,.29f,.40f,.089f,tone,-2.24f,4.66f);
                Path(.088f,gold,(-.21f,.16f),(.27f,-.64f),(.79f,.18f));
                Facet(.27f,-.58f,.28f,.15f,.13f,bone);
                break;
            case BowCrest.Barrel:
                for(int i=0;i<3;i++)
                    Path(.073f,i==1?tone:bone,(-.48f,-.30f+i*.27f),(.72f,-.30f+i*.27f),(.97f,-.26f+i*.27f));
                Path(.08f,gold,(.58f,-.40f),(.58f,.38f));
                break;
            case BowCrest.Notch:
                Path(.092f,ink,(-.42f,-.25f),(1.08f,.43f));
                for(int i=0;i<5;i++)
                {
                    float a=.23f*i,b=a*.47f;
                    Facet(a-.40f,b-.29f,a-.16f,b+.35f,.104f,i%2==0?bone:tone);
                }
                break;
            case BowCrest.Stitch:
                Path(.065f,tone,(-.47f,-.38f),(.12f,-.16f),(.49f,.25f),(1.04f,.53f));
                for(int i=0;i<5;i++)
                {
                    float a=.28f*i,b=a*.64f;
                    Path(.042f,gold,(a-.49f,b+.04f),(a-.18f,b-.42f));
                }
                break;
            case BowCrest.Sickle:
                Oval(.22f,.04f,.74f,.58f,.091f,tone,-2.2f,4.05f);
                Oval(.39f,.10f,.52f,.35f,.048f,bone,-2.50f,3.72f);
                Facet(.78f,.29f,1.12f,.83f,.105f,gold);
                break;
            case BowCrest.Veil:
                Path(.083f,gold,(-.42f,.49f),(1.01f,.49f));
                for(int i=0;i<5;i++)
                {
                    float a=-.36f+.29f*i;
                    Facet(a,.43f,a+.13f,-.59f+.11f*(i%2),.128f,i%2==0?tone:ink);
                }
                break;
            case BowCrest.Feather:
                for(int i=0;i<4;i++)
                {
                    float b=-.38f+.19f*i,a=.63f+i*.14f;
                    Path(.102f,i==3?bone:tone,(-.33f,.05f),(.27f,b),(a,b+.26f));
                    Facet(.08f,b+.05f,a,b+.26f,.027f,gold);
                }
                break;
            case BowCrest.Broken:
                Path(.094f,bone,(-.48f,-.49f),(-.32f,.34f),(.15f,.65f),(.36f,.39f),(.22f,.17f));
                Path(.091f,tone,(.46f,.30f),(.33f,.12f),(.64f,.15f),(.51f,-.08f),(1.01f,-.24f),(.45f,-.49f));
                Facet(.60f,.52f,.82f,.75f,.091f,gold);
                break;
            case BowCrest.Meteor:
                Path(.13f,tone,(-.44f,-.40f),(-.32f,.26f),(.02f,.49f),(.56f,.43f),(.84f,.11f),(.48f,-.45f),(-.44f,-.40f));
                Facet(.71f,.14f,1.21f,.82f,.163f,ink);
                Facet(.42f,.42f,.92f,.83f,.095f,bone);
                Facet(-.21f,.02f,.30f,-.21f,.153f,gold);
                break;
            case BowCrest.Rail:
                Path(.065f,bone,(-.52f,-.31f),(1.12f,-.31f));
                Path(.065f,bone,(-.52f,.31f),(1.12f,.31f));
                for(int i=0;i<4;i++)
                {
                    float a=-.37f+.39f*i;
                    Path(.058f,i==0?gold:tone,(a,-.35f),(a,.35f));
                }
                break;
            case BowCrest.Sundial:
                Oval(.30f,.04f,.66f,.66f,.060f,gold,.06f,5.57f);
                Oval(.30f,.04f,.49f,.49f,.027f,bone);
                Path(.060f,tone,(-.12f,-.19f),(.30f,.04f),(.62f,.55f));
                Path(.036f,bone,(.30f,.04f),(.89f,.22f));
                break;
            case BowCrest.Cross:
                Path(.13f,tone,(-.49f,.04f),(1.08f,.04f));
                Path(.13f,bone,(.29f,-.71f),(.29f,.74f));
                Oval(.29f,.04f,.32f,.35f,.051f,gold);
                break;
            case BowCrest.Wheel:
                Oval(.30f,0,.70f,.70f,.072f,bone);
                Oval(.30f,0,.27f,.27f,.043f,gold);
                for(int i=0;i<6;i++)
                {
                    float a=Mathf.Tau*i/6;
                    Facet(.30f+.22f*Mathf.Cos(a),.22f*Mathf.Sin(a),.30f+.79f*Mathf.Cos(a),.79f*Mathf.Sin(a),.087f,tone);
                }
                break;
        }
    }

    void BowKeepsake(string name)
    {
        var g=new Forge();
        Vector3 P(float x,float y,float z=0)=>new(x,y,z);
        void Bar(float x,float y,float a,float b,float width,Color fill,float z=0)
            =>g.Stroke(P(x,y,z),P(a,b,z),width,width*.70f,fill,edge);
        void Tip(float x,float y,float a,float b,float width,Color fill,float z=0)
            =>g.Stroke(P(x,y,z),P(a,b,z),width,0,fill,edge);
        void Hoop(float x,float y,float rx,float ry,float width,Color fill,float z=0,float start=0,float sweep=Mathf.Tau)
            =>g.Arc(P(x,y,z),Vector3.Right*rx,Vector3.Up*ry,width,fill,start,sweep,25);
        void Stud(float x,float y,float r,Color fill,float z=0)
        {
            g.Stroke(P(x,y-r,z),P(x,y,z),0,r,ink,fill);
            g.Stroke(P(x,y,z),P(x,y+r,z),r,0,fill,edge);
        }
        void Cuff(float r,float y,float width)
            =>g.Arc(P(0,y),Vector3.Right*r,Vector3.Back*r,width,tone,count:20);
        void Crest(BowCrest shape,BowCrest trim,MotionKind motion,float span,float rise,int lead=1)
            =>BowAdornment(shape,trim,motion,span,rise,lead,2);
        void FlowerBarrier(bool counter)
        {
            var shield=new Forge();
            Vector3[] vertices=[P(0,.86f),P(-.89f,-.59f),P(.89f,-.59f)];
            for(int i=0;i<3;i++)
            {
                var a=vertices[i];
                var b=vertices[(i+1)%3];
                shield.Stroke(a,b,.039f,.039f,gold,bone);
                shield.Stroke(a*.87f,b*.87f,.014f,.014f,gold,bone);
                shield.Arc(a,Vector3.Right*.083f,Vector3.Up*.083f,.026f,tone,count:12);
                if(counter)shield.Stroke(a,P(0,0,-.51f),.023f,.049f,gold,bone);
            }
            Attach(shield,P(0,1.12f,-.78f),MotionKind.Shield);
        }
        void Feet(BowCrest shape,MotionKind motion,float size)
        {
            foreach(int side in new[]{-1,1})
            {
                var spur=new Forge();
                BowSeal(spur,shape,Vector3.Zero,size,side);
                Attach(spur,new(.22f*side,.17f,.13f),motion,side);
            }
        }

        switch(name)
        {
            case "Giant Cuff":
                var giant=new Forge();
                for(int i=0;i<3;i++)
                {
                    var joint=P(.16f+i*.052f,.14f-i*.123f);
                    giant.Stroke(P(-.13f,.11f-i*.074f),joint,.094f,.147f,ink,ink);
                    giant.Stroke(joint,P(.59f+.076f*i,.21f-i*.23f),.147f,0,ink,new Color("c63136"));
                }
                Attach(giant,P(.27f,1.51f,.08f),MotionKind.Shield);
                Cuff(.25f,-.09f,.059f);Cuff(.30f,.13f,.065f);
                Bar(0,-.16f,0,.42f,.26f,ink);
                for(int i=-2;i<=2;i++)
                {
                    Bar(.105f*i,.35f,.117f*i,.55f-.026f*Mathf.Abs(i),.067f,tone,.09f);
                    Stud(.105f*i,.40f,.067f,bone,.155f);
                }
                g.Stroke(P(0,-.35f,.19f),P(0,.11f,.19f),.16f,.42f,ink,ink);
                g.Stroke(P(0,.11f,.19f),P(0,.48f,.19f),.42f,.06f,ink,ink);
                for(int side=-1;side<=1;side+=2)
                    Tip(.34f*side,.12f,.03f*side,-.26f,.078f,new Color("e93941"),.32f);
                break;
            case "Flower Pins":
                Bar(0,-.17f,0,.28f,.067f,ink);
                for(int i=0;i<6;i++)
                {
                    float a=i*Mathf.Tau/6;
                    Vector3 dir=P(Mathf.Cos(a),Mathf.Sin(a)), stem=P(0,.36f);
                    g.Stroke(stem,stem+dir*.26f,.10f,.13f,tone,edge);
                    g.Stroke(stem+dir*.26f,stem+dir*.48f,.13f,0,bone,edge);
                }
                Stud(0,.36f,.12f,gold,.08f);
                FlowerBarrier(false);
                break;
            case "Cross Pendant":
                Bar(0,-.23f,0,.24f,.078f,ink);Bar(-.43f,.27f,.43f,.27f,.085f,bone);
                Bar(0,.25f,0,1.08f,.19f,tone);Tip(0,1.08f,0,1.43f,.14f,bone);
                Bar(-.12f,.40f,-.06f,1.08f,.023f,gold,.07f);Stud(0,.30f,.11f,edge,.10f);
                Crest(BowCrest.Cross,BowCrest.Rail,MotionKind.Rise,1.10f,.44f,-1);
                break;
            case "Folded Page":
                // Fold back the corners of the pages as they drift past.
                for(int i=0;i<5;i++)
                {
                    var page=new Forge();
                    page.Stroke(P(0,-.17f),P(0,.08f),.102f,.102f,bone,bone);
                    page.Stroke(P(0,.08f),P(-.055f,.152f,-.06f),.102f,.05f,bone,gold);
                    for(int line=0;line<3;line++)
                        page.Stroke(P(-.067f,.04f-line*.054f,.051f),P(.055f,.04f-line*.054f,.051f),.009f,.006f,ink,ink);
                    Attach(page,P(.91f,.79f+.215f*i).Rotated(Vector3.Up,i*Mathf.Tau/5),MotionKind.Orbit);
                }
                // The bookmark opens into a slim, curved blade.
                Bar(0,-.24f,0,.21f,.049f,ink);
                Bar(-.14f,.21f,.14f,.21f,.033f,gold);
                Bar(0,.23f,.015f,1.01f,.055f,bone);
                Bar(.015f,1.01f,.065f,1.43f,.04f,bone);
                Tip(.065f,1.43f,.13f,1.57f,.031f,bone);
                Hoop(0,-.26f,.042f,.05f,.016f,gold);
                Tip(.01f,-.29f,.24f,-.55f,.033f,new Color("bf3437"));
                break;
            case "Storm Boots":
                for(int side=-1;side<=1;side+=2)
                {
                    var boot=new Forge();
                    boot.Stroke(P(0,-.05f),P(0,.40f),.117f,.135f,ink,new Color("714636"));
                    boot.Stroke(P(0,0),P(0,-.03f,-.22f),.106f,.079f,ink,ink,Vector3.Right);
                    boot.Arc(P(0,.39f),Vector3.Right*.136f,Vector3.Back*.11f,.034f,gold,count:14);
                    for(int i=0;i<4;i++)
                        boot.Stroke(P(.085f*side,.11f*i),P((.19f+.044f*i)*side,.13f*i,.19f),.042f,0,new Color("633927"),ink);
                    Attach(boot,P(.21f*side,.13f),MotionKind.Shield,side);
                }
                Cuff(.095f,0,.024f);
                break;
            case "Pocket Room":
                for(int plane=-1;plane<=1;plane+=2)
                {
                    float z=plane*.25f;
                    Bar(-.24f,.10f,-.24f,.68f,.03f,tone,z);Bar(.24f,.10f,.24f,.68f,.03f,bone,z);
                    Bar(-.24f,.13f,.24f,.13f,.03f,tone,z);Bar(-.24f,.64f,.24f,.64f,.03f,bone,z);
                }
                foreach(float x in new[]{-.24f,.24f})
                    foreach(float y in new[]{.13f,.64f})
                        g.Stroke(P(x,y,-.25f),P(x,y,.25f),.030f,.030f,gold,edge);
                Stud(0,.36f,.185f,tone);Bar(0,-.17f,0,.20f,.048f,ink);
                Crest(BowCrest.Citadel,BowCrest.Cage,MotionKind.Shield,.87f,.37f);
                break;
            case "Arcade Pad":
                Bar(-.37f,.33f,.38f,.33f,.22f,ink);
                Bar(-.32f,.49f,.31f,.49f,.038f,tone);Bar(-.32f,.16f,.31f,.16f,.038f,tone);
                g.Stroke(P(0,.19f,.125f),P(0,.47f,.125f),.16f,.16f,ink,tone);
                Bar(-.115f,.26f,.109f,.26f,.017f,bone,.17f);
                Bar(-.27f,.34f,-.08f,.34f,.034f,gold,.11f);Bar(-.18f,.26f,-.18f,.45f,.034f,gold,.11f);
                Stud(.16f,.30f,.064f,tone,.11f);Stud(.27f,.40f,.064f,gold,.11f);
                Crest(BowCrest.Rail,BowCrest.Kite,MotionKind.Orbit,1.14f,.13f,-1);
                break;
            case "Brass Watch":
                Bar(0,-.17f,0,.42f,.066f,ink);
                Hoop(0,.42f,.32f,.34f,.063f,gold);Hoop(0,.42f,.25f,.27f,.021f,bone);
                Bar(0,.41f,0,.67f,.02f,bone);Bar(0,.41f,.16f,.35f,.028f,tone);
                Stud(0,.42f,.063f,gold,.06f);Stud(0,.79f,.061f,tone);
                Crest(BowCrest.Sundial,BowCrest.Wheel,MotionKind.Spin,.97f,.52f);
                break;
            case "Lucky Charm":
                Bar(0,-.13f,0,.25f,.054f,ink);
                Hoop(0,.36f,.26f,.31f,.066f,gold,.03f);
                Stud(0,.36f,.24f,tone);Stud(0,.36f,.11f,bone,.10f);
                for(int i=-1;i<=1;i++)
                    Tip(.13f*i,.13f,.17f*i,-.16f+.04f*Mathf.Abs(i),.041f,gold);
                Crest(BowCrest.Star,BowCrest.Balance,MotionKind.Orbit,.84f,.52f,-1);
                break;
            case "Worn Badge":
                Bar(0,-.16f,0,.58f,.073f,ink);
                g.Stroke(P(0,.13f),P(0,.48f),.09f,.32f,ink,tone);
                g.Stroke(P(0,.48f),P(0,.79f),.32f,.059f,ink,bone);
                Hoop(0,.48f,.22f,.24f,.035f,bone,.095f);
                Hoop(.08f,.54f,.14f,.16f,.019f,tone,.111f);
                Crest(BowCrest.Scale,BowCrest.Iris,MotionKind.Shield,1.08f,.63f);
                break;
            case "Loose Laces":
                Cuff(.15f,-.11f,.043f);Bar(0,-.12f,0,.38f,.048f,ink);
                for(int i=-1;i<=1;i+=2)
                {
                    Hoop(.13f*i,.34f,.174f,.22f,.034f,bone,.04f,0,5.82f);
                    Bar(.12f*i,.30f,.32f*i,.02f,.025f,tone);Tip(.32f*i,.02f,.40f*i,-.25f,.041f,gold);
                }
                Feet(BowCrest.Feather,MotionKind.Tail,.53f);
                Crest(BowCrest.Feather,BowCrest.Wake,MotionKind.Tail,1.33f,-.49f,-1);
                break;
            case "Rubber Band":
                Bar(0,-.18f,0,.28f,.070f,ink);Stud(0,.29f,.12f,bone);
                Bar(0,.24f,-.31f,.67f,.065f,gold);Bar(0,.24f,.31f,.67f,.065f,gold);
                Hoop(0,.63f,.31f,.20f,.039f,tone,.07f);
                Hoop(0,.44f,.19f,.26f,.027f,bone,.11f);
                Crest(BowCrest.Spiral,BowCrest.Sickle,MotionKind.Coil,1.17f,-.20f);
                break;
            case "Skull Glove":
                var mask=new Forge();
                mask.Arc(P(0,.06f),Vector3.Right*.275f,Vector3.Up*.246f,.064f,bone);
                for(int i=-1;i<=1;i++)
                    mask.Stroke(P(.088f*i,-.138f),P(.091f*i,-.32f),.046f,.035f,bone,edge);
                foreach(int dir in new[]{-1,1})
                {
                    mask.Stroke(P(.032f*dir,.037f),P(.17f*dir,.135f),.062f,.016f,new Color("e32037"),ink);
                    mask.Stroke(P(.19f*dir,.17f),P(.47f*dir,.5f),.081f,0,bone,edge);
                }
                Attach(mask,P(-.72f,1.37f,.13f),MotionKind.Drift,-1);
                Cuff(.21f,-.09f,.068f);
                Bar(0,-.01f,0,.48f,.26f,ink);Hoop(0,.39f,.23f,.25f,.054f,bone);
                Stud(-.097f,.45f,.083f,tone,.12f);Stud(.097f,.45f,.083f,tone,.12f);
                for(int i=-2;i<=2;i++)
                    Bar(i*.064f,.20f,i*.065f,.06f,.032f,bone,.07f);
                for(int side=-1;side<=1;side+=2)
                {
                    Tip(.21f*side,.34f,.35f*side,-.31f,.12f,bone);
                    Tip(.14f*side,.29f,.27f*side,-.19f,.036f,new Color("d22339"),.10f);
                }
                break;
            case "Four Petals":
                Bar(0,-.19f,0,.34f,.059f,ink);
                for(int i=0;i<4;i++)
                {
                    float a=Mathf.Tau*i/4+.785f;
                    Vector3 axis=P(Mathf.Cos(a),Mathf.Sin(a)),core=P(0,.42f);
                    g.Stroke(core,core+axis*.34f,.04f,.19f,tone,edge);
                    g.Stroke(core+axis*.34f,core+axis*.64f,.19f,0,bone,edge);
                }
                Hoop(0,.42f,.19f,.19f,.047f,gold,.07f);
                FlowerBarrier(true);
                break;
            case "Black Badge":
                Bar(0,-.15f,0,.55f,.056f,ink);
                Hoop(0,.48f,.37f,.35f,.062f,tone,0,-.4f,5.78f);
                Hoop(0,.48f,.31f,.30f,.021f,bone,.06f,2.07f,3.94f);
                Tip(.27f,.66f,.58f,.80f,.109f,gold);Tip(-.26f,.34f,-.58f,.18f,.109f,gold);
                Crest(BowCrest.Sickle,BowCrest.Meteor,MotionKind.Spin,1.21f,.27f,-1);
                break;
            case "Empty Pendant":
                Bar(0,-.21f,0,.40f,.065f,ink);
                for(int side=-1;side<=1;side+=2)
                {
                    Bar(0,.24f,.26f*side,.49f,.081f,gold);
                    Bar(.25f*side,.47f,.17f*side,1.12f,.078f,tone);
                    Tip(.17f*side,1.12f,0,1.44f,.087f,bone);
                }
                Bar(-.39f,.45f,.39f,.45f,.045f,bone,.035f);
                Crest(BowCrest.Broken,BowCrest.Cross,MotionKind.Float,1.28f,.56f);
                break;
            case "Storm Locket":
                Bar(0,-.19f,0,.20f,.06f,ink);
                Hoop(0,.39f,.21f,.28f,.053f,gold);Stud(0,.37f,.169f,tone);
                Tip(-.11f,.49f,-.43f,.82f,.091f,bone);Tip(.11f,.49f,.43f,.82f,.091f,bone);
                Tip(.01f,.22f,.06f,-.31f,.12f,tone);
                Crest(BowCrest.Bolt,BowCrest.Vial,MotionKind.Rise,1.33f,.84f,-1);
                break;
            case "Coal Ring":
                Cuff(.172f,.02f,.056f);
                for(int i=-1;i<=1;i+=2)
                {
                    Bar(.12f*i,.03f,.27f*i,.42f,.062f,ink);
                    Tip(.27f*i,.42f,.13f*i,.70f,.081f,gold);
                }
                Stud(0,.43f,.20f,ink);Stud(.04f,.54f,.11f,tone,.10f);
                Crest(BowCrest.Flame,BowCrest.Iris,MotionKind.Rise,.99f,.49f);
                break;
            case "Silver Beads":
                Bar(0,-.19f,0,.29f,.058f,ink);
                for(int i=0;i<9;i++)
                {
                    float a=i*Mathf.Tau/9;
                    Stud(.23f*Mathf.Cos(a),.39f+.36f*Mathf.Sin(a),.078f,i%3==0?gold:bone,(i%2)*.04f);
                }
                Hoop(0,.39f,.23f,.36f,.024f,tone);
                for(int side=-1;side<=1;side+=2)
                {
                    var legs=new Forge();
                    for(int i=0;i<4;i++)
                    {
                        var joint=P(side*(.55f+.13f*i),.65f-.29f*i,.14f);
                        legs.Stroke(Vector3.Zero,joint,.076f,.043f,ink,bone);
                        legs.Stroke(joint,joint+P(.27f*side,-.46f-.08f*i),.057f,0,bone,ink);
                    }
                    Attach(legs,P(.14f*side,1.18f,.26f),MotionKind.Coil,side);
                }
                break;
            case "Scale Belt":
                Bar(0,-.18f,0,.23f,.069f,ink);
                for(int i=0;i<4;i++)
                    g.Arc(P(.057f*(i%2),.07f+i*.14f),Vector3.Right*(.20f-i*.015f),Vector3.Back*.174f,
                        .046f,i%2==0?tone:bone,i*.81f,4.94f,20);
                Tip(.14f,.45f,.37f,.51f,.105f,ink);Tip(.32f,.51f,.29f,.32f,.041f,bone);
                Crest(BowCrest.Thorn,BowCrest.Scale,MotionKind.Coil,1.22f,.33f);
                break;
            case "Bottle Caps":
                Bar(0,-.17f,0,.29f,.069f,ink);Bar(-.26f,.33f,.25f,.45f,.079f,gold);
                for(int side=-1;side<=1;side+=2)
                {
                    float x=.24f*side,y=.39f+.06f*side;
                    Hoop(x,y,.225f,.21f,.05f,side==1?tone:bone);
                    Stud(x,y,.161f,tone,.041f);
                    for(int i=0;i<8;i++)
                    {
                        float a=i*Mathf.Tau/8,dx=Mathf.Cos(a),dy=Mathf.Sin(a);
                        Tip(x+.18f*dx,y+.17f*dy,x+.248f*dx,y+.232f*dy,.040f,bone);
                    }
                }
                Crest(BowCrest.Wake,BowCrest.Wheel,MotionKind.Float,1.03f,-.06f);
                break;
            case "Folding Fan":
                Bar(0,-.20f,0,.20f,.066f,ink);
                Hoop(0,.20f,.72f,.68f,.044f,gold,.24f,2.70f);
                for(int i=0;i<8;i++)
                {
                    float a=.26f+i*.375f;
                    Tip(0,.18f,.73f*Mathf.Cos(a),.20f+.68f*Mathf.Sin(a),i%2==0?.072f:.095f,i%2==0?tone:bone);
                }
                Stud(0,.20f,.10f,gold,.055f);
                Crest(BowCrest.Horn,BowCrest.Feather,MotionKind.Flap,1.30f,.27f,-1);
                break;
            case "Seed Earrings":
                Hoop(-.21f,.24f,.17f,.22f,.04f,gold);Hoop(.21f,.30f,.17f,.24f,.04f,gold);
                Bar(0,-.15f,0,.24f,.056f,ink);
                foreach(int side in new[]{-1,1})
                {
                    Bar(.21f*side,.11f,.34f*side,-.14f,.035f,bone);
                    Stud(.35f*side,-.20f,.11f,tone);
                    Tip(.30f*side,.36f,.51f*side,.56f,.094f,tone);
                }
                Crest(BowCrest.Thorn,BowCrest.Petal,MotionKind.Coil,.84f,.57f,-1);
                break;
            case "Whale Brooch":
                Bar(0,-.14f,0,.23f,.069f,ink);
                Bar(-.39f,.39f,.27f,.44f,.19f,tone);Tip(.23f,.44f,.58f,.57f,.152f,ink);
                Tip(.39f,.49f,.71f,.73f,.102f,bone);Tip(.39f,.49f,.76f,.40f,.086f,bone);
                Tip(-.03f,.40f,.08f,.14f,.11f,gold);
                Stud(-.26f,.44f,.061f,bone,.09f);
                Crest(BowCrest.Jaw,BowCrest.Horn,MotionKind.Float,1.42f,-.22f);
                break;
            case "Marked Cards":
                Bar(0,-.16f,0,.26f,.059f,ink);
                for(int i=-1;i<=1;i++)
                {
                    float x=.28f*i,z=-.065f*Mathf.Abs(i);
                    Bar(.06f*i,.18f,x,.69f,.153f,i==0?ink:tone,z);
                    Tip(x-.06f,.46f,x+.02f,.62f,.071f,i==0?gold:bone,z+.09f);
                }
                Crest(BowCrest.Veil,BowCrest.Sundial,MotionKind.Drift,1.12f,-.03f,-1);
                break;
            case "Mantis Pin":
                Bar(0,-.14f,0,.28f,.060f,ink);
                foreach(int side in new[]{-1,1})
                {
                    Bar(.06f*side,.22f,.26f*side,.59f,.077f,tone);
                    Bar(.26f*side,.59f,.38f*side,.82f,.060f,bone);
                    Tip(.38f*side,.82f,.04f*side,.95f,.093f,tone);
                    Tip(.29f*side,.68f,.13f*side,.51f,.050f,gold);
                }
                Crest(BowCrest.Sickle,BowCrest.Thorn,MotionKind.Flap,1.32f,.47f);
                break;
            case "Blood Vial":
                Bar(0,-.17f,0,.20f,.071f,ink);
                Hoop(0,.42f,.16f,.31f,.049f,bone);Bar(0,.19f,0,.48f,.112f,tone);
                Bar(-.15f,.66f,.15f,.66f,.054f,gold);Bar(0,.66f,0,.84f,.046f,ink);
                Tip(0,.82f,0,1.03f,.043f,bone);
                for(int i=0;i<4;i++)Bar(.03f,.25f+i*.091f,.19f,.25f+i*.091f,.014f,bone,.077f);
                for(int i=0;i<3;i++)
                {
                    var insect=new Forge();
                    insect.Stroke(P(0,0,.19f),P(0,0,-.11f),.092f,.036f,new Color("a6293c"),ink,Vector3.Right);
                    insect.Stroke(P(0,0,-.11f),P(0,-.15f,-.29f),.023f,0,ink,bone,Vector3.Right);
                    for(int side=-1;side<=1;side+=2)
                        insect.Stroke(Vector3.Zero,P(.30f*side,.16f,.08f),.022f,.084f,bone,edge);
                    Attach(insect,P(.71f,1.06f+.29f*i).Rotated(Vector3.Up,i*Mathf.Tau/3),MotionKind.Orbit);
                }
                break;
            default:throw new System.ArgumentOutOfRangeException(nameof(name),name,"Unrecognized Fullbringer school");
        }
        g.Mount(weapon);
    }
}
