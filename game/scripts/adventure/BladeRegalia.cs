using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    void BladeSchool(string name)
    {
        var edgework=new Forge();
        // Coordinate along the hand's axis, offset across the guard and half-width.
        void Cut(params (float Height,float Offset,float Width)[] sections)=>BladeCut(edgework,0,sections);
        void Rail(float depth,params (float Height,float Offset,float Width)[] sections)=>BladeCut(edgework,depth,sections);
        void Handle(float reach=.24f)=>BladeGrip(edgework,reach);
        void Loop(float height,float width,float length,float start=0,float sweep=Mathf.Tau)=>
            edgework.Arc(new(0,height,0),Vector3.Back*width,Vector3.Up*length,.021f,gold,start,sweep,24);
        void Head(float height,float radius)=>BladeOrb(edgework,new(0,height,0),radius);
        void Mantle(MotionKind motion,int count,float spread,float lift,float width,float height=1.44f)=>
            BladeMantle(motion,count,spread,lift,width,height);
        void Seal(MotionKind motion,int points,float span,float height,float depth=.43f,float phase=0)=>
            BladeSeal(motion,points,span,height,depth,phase);
        void Shards(MotionKind motion,int count,float span,float height,float slope,float width)=>
            BladeShards(motion,count,span,height,slope,width);

        switch(name)
        {
            case "Hornet Moon":
                Handle(Peak?.50f:.20f);
                if(Peak)
                {
                    // The needle unfolds into a concentric lance with a visible muzzle bore.
                    Cut((.12f,0,.09f),(.52f,0,.22f),(1.23f,0,.22f),(1.61f,0,.13f),(1.89f,0,0));
                    for(int i=0;i<6;i++)
                    {
                        var spoke=Vector3.Right.Rotated(Vector3.Up,i*Mathf.Tau/6);
                        var foot=spoke*.14f+Vector3.Up*.45f;
                        var muzzle=spoke*.21f+Vector3.Up*1.62f;
                        edgework.Stroke(foot,muzzle,.06f,.032f,ink,gold,spoke);
                        edgework.Stroke(muzzle,spoke*.08f+Vector3.Up*1.92f,.032f,0,tone,edge,spoke);
                    }
                    edgework.Arc(Vector3.Up*1.61f,Vector3.Right*.22f,Vector3.Back*.22f,.027f,gold,count:24);
                }
                else Cut((0,0,.063f),(.44f,.02f,.045f),(.83f,.15f,0));
                Mantle(MotionKind.Flap,Peak?4:2,Peak?1.36f:.66f,.48f,.115f);
                Shards(MotionKind.Tail,Peak?6:3,.47f,.93f,-.65f,.073f);
                break;
            case "Night Arc":
                // Minimal forged handle; never reuse the gold fantasy grip here.
                edgework.Stroke(Vector3.Down*.25f,Vector3.Up*.16f,.046f,.048f,new("181c23"),new("333842"),Vector3.Right);
                for(int wrap=0;wrap<5;wrap++)edgework.Arc(Vector3.Up*(.12f-wrap*.066f),Vector3.Right*.047f,Vector3.Back*.045f,.009f,Peak?new("272a33"):new("deded6"),count:12);
                if(Peak)
                    edgework.Stroke(new(0,.14f,-.15f),new(0,.14f,.15f),.040f,.040f,new("14171d"),new("3c424b"),Vector3.Right);
                if(Peak)
                {
                    // The first Bankai compresses the cleaver into a black katana.
                    var steel=new Color("11151c");
                    var ridge=new Color("3a414b");
                    edgework.Stroke(Vector3.Up*.13f,new(0,1.07f,.04f),.054f,.043f,steel,ridge,Vector3.Right);
                    edgework.Stroke(new(0,1.07f,.04f),new(0,1.49f,.12f),.043f,0,steel,ridge,Vector3.Right);
                    BladePommelChain(edgework,.24f,4,steel);
                }
                else
                {
                    // Black steel cleaver with the sharp ivory cutting edge.
                    var steel=new Color("171b25");
                    var ridge=new Color("515963");
                    Vector3[] blade=[new(0,.10f,0),new(0,.61f,-.04f),new(0,1.05f,.06f),new(0,1.41f,.29f),new(0,1.60f,.44f)];
                    float[] widths=[.05f,.16f,.19f,.13f,0];
                    for(int i=1;i<blade.Length;i++)
                    {
                        edgework.Stroke(blade[i-1],blade[i],widths[i-1],widths[i],steel,ridge,Vector3.Right);
                        var across=Vector3.Right.Cross(blade[i]-blade[i-1]).Normalized();
                        edgework.Stroke(blade[i-1]+across*widths[i-1]*.81f,blade[i]+across*widths[i]*.81f,
                            widths[i-1]*.18f,widths[i]*.18f,new("d3d9e0"),new("f3f3f0"),Vector3.Right);
                    }
                }
                // Restrained trailing wraps maintain a distinct release silhouette.
                BladeTails(MotionKind.Tail,Peak?2:1,Peak?.76f:.51f,.19f,1.14f,false);
                break;
            case "Orchid Rain":
                Handle();
                BladePetalStorm();
                break;
            case "Winter Veil":
                Handle(.21f); Cut((.13f,0,.03f),(.88f,-.045f,.059f),(1.27f,.025f,.038f),(Peak?1.83f:1.40f,.074f,0));
                Rail(.058f,(.39f,0,.017f),(.77f,.14f,.036f),(1.03f,.17f,0));
                if(Peak) Rail(-.064f,(.67f,0,.034f),(1.18f,-.22f,.042f),(1.59f,-.28f,0));
                Shards(MotionKind.Drift,Peak?9:5,Peak?1.16f:.65f,1.90f,-.88f,.08f);
                if(Peak) Seal(MotionKind.Crown,6,.54f,2.32f);
                break;
            case "Spine Whip":
                Handle(.30f); BladeChain(edgework,Peak?13:8,Peak?.14f:.11f,.13f,.52f);
                Cut((.58f,0,.035f),(.94f,.18f,.10f),(1.19f,.31f,.074f),(Peak?1.52f:1.28f,.18f,0));
                if(Peak) Cut((.38f,0,.035f),(.96f,-.25f,.095f),(1.35f,-.56f,.073f),(1.54f,-.48f,0));
                BladeTails(MotionKind.Coil,Peak?3:1,Peak?1.55f:.92f,.21f,.86f,true);
                break;
            case "Plum Spark":
                Handle(); Cut((.16f,0,.033f),(.67f,-.03f,.047f),(.85f,.045f,.03f),(1.18f,.14f,0));
                BladeCorolla(edgework,new(0,.81f,0),5,Peak?.45f:.27f,Vector3.Back);
                Head(.91f,Peak?.19f:.11f);
                if(Peak){Head(1.28f,.11f);Loop(1.07f,.28f,.39f,.24f,5.8f);}
                BladePods(MotionKind.Rise,Peak?7:3,Peak?.98f:.54f,1.20f,Peak?.17f:.12f,.35f);
                break;
            case "Bent Scales":
                Handle(.42f); Cut((.04f,0,.07f),(.82f,0,.075f),(.99f,.06f,.12f),(1.01f,.39f,.095f),(.65f,.43f,0));
                if(Peak) Cut((.55f,0,.095f),(1.28f,-.20f,.15f),(1.41f,-.52f,.18f),(1.08f,-.63f,.12f),(.88f,-.51f,0));
                BladePods(MotionKind.Float,Peak?3:2,Peak?.95f:.58f,.96f,Peak?.23f:.155f,-.32f);
                if(Peak) Seal(MotionKind.Shield,4,.84f,1.33f,.48f,.78f);
                break;
            case "Ash Drift":
                Handle(); Cut((.08f,0,.046f),(.48f,.07f,.14f),(.82f,.31f,.12f),(1.09f,.41f,0));
                for(int i=0;i<(Peak?7:3);i++) Rail(.041f*i-.08f,(.61f+.14f*i,.15f-.05f*i,.047f),(.75f+.19f*i,.28f-.08f*i,0));
                Shards(MotionKind.Drift,Peak?13:6,Peak?1.49f:.78f,1.22f,.54f,.046f);
                break;
            case "War Drum":
                Handle(.54f); Cut((.14f,0,.064f),(.78f,0,.059f),(1.31f,0,.048f));
                Cut((.92f,-.36f,.10f),(1.10f,-.15f,.17f),(1.10f,Peak?.55f:.34f,.17f),(1.30f,Peak?.77f:.46f,0));
                if(Peak){Cut((1.34f,0,.055f),(1.60f,-.26f,.12f),(1.84f,-.56f,0));Loop(1.14f,.18f,.24f);}
                Seal(MotionKind.Spin,Peak?12:6,Peak?.99f:.59f,1.51f,.58f);
                if(Peak) Mantle(MotionKind.Float,3,1.08f,.71f,.12f);
                break;
            case "Violet Plume":
                Handle(); Cut((.11f,0,.043f),(.58f,.17f,.059f),(.91f,.03f,.055f),(1.20f,-.13f,.056f),(1.38f,-.08f,0));
                BladeCorolla(edgework,new(0,.88f,.07f),Peak?7:3,Peak?.49f:.25f,Vector3.Right);
                if(Peak) Cut((.50f,0,.032f),(.83f,-.26f,.05f),(1.19f,-.39f,0));
                BladeTails(MotionKind.Rise,Peak?5:2,Peak?1.28f:.76f,.46f,1.12f,true);
                break;
            case "Twin Harvest":
                Handle(.29f); Cut((.05f,0,.055f),(.81f,0,.042f),(1.08f,.01f,.06f));
                Cut((1.05f,.05f,.064f),(1.05f,.36f,.115f),(.87f,.55f,.076f),(.59f,.57f,0));
                Rail(.075f,(.77f,.02f,.046f),(.76f,-.31f,.10f),(.47f,-.43f,0));
                if(Peak) Cut((.74f,.05f,.053f),(1.33f,-.26f,.115f),(1.47f,-.63f,.081f),(1.25f,-.85f,0));
                BladeCrescent(MotionKind.Orbit,Peak?.90f:.49f,.98f,.23f,true);
                BladeTails(MotionKind.Tail,Peak?4:2,.79f,.26f,.66f,true);
                break;
            case "Iron Globe":
                Handle(.28f); BladeChain(edgework,Peak?10:6,.107f,.11f,.31f);
                Head(Peak?1.37f:.86f,Peak?.31f:.19f);
                if(Peak){Loop(1.37f,.36f,.36f);Cut((1.26f,0,.15f),(1.73f,0,.075f),(1.99f,.11f,0));}
                BladePods(MotionKind.Orbit,Peak?5:2,Peak?1.14f:.60f,1.00f,Peak?.22f:.135f,.11f);
                break;
            case "Three Peaks":
                Handle(.27f); Cut((.12f,0,.052f),(.82f,0,.073f),(1.36f,0,0));
                foreach(int side in new[]{-1,1}) Cut((.53f,0,.04f),(.87f,side*.19f,.065f),(Peak?1.42f:1.13f,side*.30f,0));
                if(Peak) Cut((.91f,0,.08f),(1.39f,0,.095f),(1.80f,0,0));
                Shards(MotionKind.Crown,3,Peak?1.32f:.78f,1.89f,Peak?.85f:.46f,.18f);
                if(Peak) Seal(MotionKind.Float,3,.50f,1.47f);
                break;
            case "Red Salve":
                Handle(); Cut((.13f,0,.047f),(.60f,0,.052f),(.99f,.12f,.075f),(1.14f,.26f,0));
                Loop(.62f,.14f,.20f);
                if(Peak){Cut((.75f,0,.048f),(1.36f,-.23f,.087f),(1.79f,-.14f,0));Loop(.61f,.25f,.24f,.41f,4.8f);}
                BladeTails(MotionKind.Tail,Peak?5:2,Peak?1.29f:.89f,.49f,1.12f,false);
                if(Peak) Seal(MotionKind.Shield,4,.42f,1.38f,-.25f);
                break;
            case "Spiral Pool":
                Handle(.42f); Cut((.15f,0,.054f),(1.34f,0,.053f),(Peak?1.95f:1.52f,0,0));
                Loop(1.06f,Peak?.39f:.24f,Peak?.47f:.32f,.36f,5.41f);
                if(Peak) Loop(.65f,.31f,.46f,-.72f,4.83f);
                BladeTails(MotionKind.Spin,Peak?5:3,Peak?1.25f:.78f,.53f,1.18f,false);
                break;
            case "Clay Fault":
                Handle(.49f); Cut((.16f,0,.074f),(.59f,.02f,.18f),(.95f,-.11f,.24f),(1.19f,.08f,.15f),(1.39f,.32f,0));
                if(Peak) Rail(.085f,(.42f,0,.12f),(.93f,.17f,.25f),(1.35f,.38f,.20f),(1.88f,.24f,0));
                Shards(MotionKind.Rise,Peak?8:4,Peak?1.29f:.83f,.58f,.43f,.19f);
                break;
            case "Crow Flock":
                Handle(); Cut((.13f,0,.04f),(.71f,-.05f,.08f),(1.11f,.14f,.15f),(1.42f,.40f,0));
                for(int i=0;i<(Peak?6:3);i++) Cut((.33f+i*.11f,.02f,.035f),(.58f+i*.16f,-.19f,.063f),(.74f+i*.18f,-.32f-i*.032f,0));
                Mantle(MotionKind.Flap,Peak?9:4,Peak?1.46f:.83f,.56f,.086f,1.57f);
                if(Peak) Shards(MotionKind.Orbit,5,.99f,.85f,.46f,.05f);
                break;
            case "Static Palm":
                BladeGauntlet(edgework,Peak?5:3,Peak?.52f:.33f,.14f,.074f,.1f);
                Loop(.04f,Peak?.24f:.17f,.18f);
                Mantle(MotionKind.Float,Peak?6:3,Peak?.96f:.51f,.30f,.073f,1.05f);
                if(Peak) Seal(MotionKind.Orbit,8,.83f,.83f,.13f,.28f);
                break;
            case "Cicada Shell":
                Handle(); Cut((.15f,0,.055f),(.46f,.10f,.16f),(.79f,.23f,.13f),(1.06f,.22f,0));
                Loop(.57f,.16f,.31f,-1.29f,3.81f);
                if(Peak) Rail(.10f,(.23f,0,.06f),(.64f,-.24f,.18f),(1.04f,-.35f,.12f),(1.36f,-.28f,0));
                BladeCrescent(MotionKind.Drift,Peak?.86f:.50f,1.37f,.51f,false);
                if(Peak) Mantle(MotionKind.Flap,2,1.02f,.32f,.15f);
                break;
            case "Storm Verse":
                Handle(.52f); Cut((.07f,0,.062f),(1.38f,0,.045f),(1.62f,0,.031f));
                BladeBolt(edgework,new(0,1.14f,0),new(0,Peak?2.19f:1.89f,.19f),Peak?.21f:.11f);
                if(Peak) Loop(1.43f,.33f,.30f,.12f,5.5f);
                Seal(MotionKind.Crown,Peak?9:3,Peak?.89f:.47f,2.12f,.17f,.49f);
                if(Peak) BladeTails(MotionKind.Rise,3,1.23f,.53f,1.11f,false);
                break;
            case "Sixfold Seal":
                Handle(.35f); Cut((.09f,0,.063f),(.96f,0,.041f),(1.21f,0,.017f));
                BladePolygon(edgework,new(0,1.18f,0),Vector3.Back,Vector3.Up,Peak?.38f:.25f,6,.027f);
                if(Peak) BladePolygon(edgework,new(0,.81f,0),Vector3.Back,Vector3.Up,.29f,6,.022f);
                Seal(MotionKind.Shield,6,Peak?1.10f:.66f,1.42f,.37f);
                if(Peak) Seal(MotionKind.Orbit,6,.84f,.99f,.09f,.52f);
                break;
            case "Rain Clinic":
                Handle(.44f); Cut((.13f,0,.045f),(.88f,0,.038f),(1.34f,0,.034f));
                BladeCorolla(edgework,new(0,1.30f,0),Peak?9:5,Peak?.48f:.27f,Vector3.Up);
                Head(1.33f,Peak?.19f:.11f);
                BladePods(MotionKind.Drift,Peak?12:7,Peak?1.20f:.66f,1.96f,.083f,-.88f);
                if(Peak) BladeCrescent(MotionKind.Shield,.91f,1.38f,.42f,false);
                break;
            case "Rime Crown":
                Handle(.32f); Cut((.13f,0,.052f),(.98f,0,.046f),(1.35f,.04f,.039f),(1.58f,.095f,0));
                BladeRimeDragon(edgework);
                break;
            case "Viper Reed":
                Handle(); Cut((.08f,0,.047f),(.45f,0,.041f),(Peak?2.37f:1.30f,Peak?.035f:.12f,0));
                if(Peak) Rail(.087f,(.20f,0,.031f),(.87f,.12f,.042f),(1.48f,.19f,0));
                BladeTails(MotionKind.Coil,Peak?3:1,Peak?1.70f:1.02f,.25f,.88f,false);
                if(Peak) Shards(MotionKind.Drift,5,.69f,1.76f,.38f,.069f);
                break;
            case "Red Loom":
                Handle(.34f); Cut((.10f,0,.061f),(.76f,0,.054f),(1.31f,0,.039f),(1.55f,.19f,0));
                Loop(.70f,.31f,.42f,-.31f,5.91f);
                if(Peak){Loop(1.06f,.37f,.62f,.24f,6f);Cut((.4f,0,.04f),(1.04f,-.26f,.061f),(1.46f,-.36f,0));}
                BladeLattice(MotionKind.Shield,Peak?5:3,Peak?.98f:.57f,1.29f,false);
                break;
            case "Iron Regent":
                BladeGauntlet(edgework,Peak?5:4,Peak?.81f:.43f,.25f,.13f,.13f);
                if(Peak) Head(.38f,.23f);
                Mantle(MotionKind.Shield,Peak?4:2,Peak?1.09f:.61f,-.35f,.23f);
                if(Peak) Shards(MotionKind.Float,5,1.14f,1.98f,.49f,.17f);
                break;
            case "Mute Bell":
                Handle(.28f); Cut((.10f,0,.047f),(.64f,0,.045f),(1.23f,0,.043f));
                BladeBell(edgework,1.13f,Peak?.33f:.21f,Peak?.49f:.34f);
                if(Peak) BladeBell(edgework,.54f,.25f,.22f);
                BladeBells(MotionKind.Drift,Peak?5:2,Peak?1.16f:.68f,1.78f,.11f);
                break;
            case "Gold Miasma":
                Handle(.27f); Cut((.07f,0,.052f),(.64f,.04f,.081f),(1.15f,.28f,.084f),(1.50f,.25f,0));
                BladeCorolla(edgework,new(0,.43f,0),Peak?9:4,Peak?.32f:.21f,Vector3.Up);
                if(Peak) Head(1.20f,.19f);
                BladePods(MotionKind.Coil,Peak?10:4,Peak?1.27f:.67f,.91f,Peak?.16f:.097f,.61f);
                break;
            case "Twin Rivers":
                Handle(.37f);
                foreach(int side in new[]{-1,1}) Rail(side*.045f,(.12f,0,.048f),(.47f,side*.21f,.083f),(.93f,side*.31f,.083f),(Peak?1.65f:1.29f,side*.18f,0));
                if(Peak) Loop(.98f,.49f,.38f);
                BladeTails(MotionKind.Orbit,Peak?4:2,Peak?1.51f:.85f,.8f,1.40f,false);
                break;
            case "Blast Cuffs":
                BladeGauntlet(edgework,Peak?6:3,Peak?.67f:.38f,.19f,.10f,-.19f);
                Head(.24f,Peak?.21f:.11f);
                if(Peak) Cut((-.19f,0,.11f),(.13f,.25f,.15f),(.42f,.33f,0));
                BladePods(MotionKind.Orbit,Peak?6:2,Peak?1.15f:.61f,1.51f,.13f,.27f);
                break;
            case "Gilt Strings":
                Handle(.34f); Cut((.13f,0,.045f),(.69f,.13f,.079f),(1.19f,.35f,.066f),(1.45f,.25f,0));
                for(int i=0;i<(Peak?7:4);i++) Rail(.022f*i-.053f,(.21f,0,.018f),(.86f+i*.072f,.28f+i*.008f,.009f));
                if(Peak) Cut((.27f,0,.062f),(.77f,-.29f,.07f),(1.59f,-.47f,0));
                BladeLattice(MotionKind.Float,Peak?7:4,Peak?1.29f:.76f,1.56f,true);
                break;
            case "Ember Mace":
                Handle(.49f); Cut((.13f,0,.077f),(.91f,0,.068f),(1.29f,0,.07f));
                Head(1.28f,Peak?.31f:.20f);
                BladeCorolla(edgework,new(0,1.27f,0),Peak?8:4,Peak?.44f:.28f,Vector3.Up);
                if(Peak) BladeBolt(edgework,new(0,1.22f,0),new(0,1.94f,.14f),.19f);
                Mantle(MotionKind.Rise,Peak?6:3,Peak?1.23f:.64f,1.01f,.12f,1.21f);
                break;
            case "Sawtooth":
                Handle(.30f); Cut((.10f,0,.063f),(.65f,.04f,.14f),(1.21f,.08f,.15f),(Peak?1.75f:1.38f,.11f,0));
                BladeTeeth(edgework,Peak?10:6,.23f,Peak?1.41f:1.26f,.195f,.103f);
                if(Peak) BladeTeeth(edgework,7,.31f,1.41f,-.155f,-.11f);
                Mantle(MotionKind.Float,Peak?7:4,Peak?1.18f:.61f,-.64f,.092f,1.36f);
                break;
            case "Black Darter":
                Handle(.46f); Cut((.07f,0,.053f),(.61f,0,.05f),(1.31f,.14f,.091f),(Peak?1.89f:1.47f,.23f,0));
                BladeCorolla(edgework,new(0,.78f,0),4,Peak?.42f:.28f,Vector3.Up);
                if(Peak) Cut((.85f,0,.054f),(1.35f,-.35f,.09f),(1.76f,-.43f,0));
                Mantle(MotionKind.Flap,Peak?4:2,Peak?1.65f:.96f,-.14f,.082f,1.48f);
                if(Peak) Mantle(MotionKind.Flap,2,1.30f,-.69f,.061f,1.29f);
                break;
            case "Backwards Sun":
                Handle(.30f); Cut((.15f,0,.051f),(.96f,0,.068f),(1.35f,.015f,.056f),(1.48f,.03f,0));
                Loop(-.52f,.22f,.22f);
                if(Peak) BladeGoldenBloom();
                else Seal(MotionKind.Spin,7,.58f,1.76f,.45f,.33f);
                break;
            case "Thunder Veil":
                Handle(.36f); Cut((.08f,0,.048f),(.88f,0,.041f),(1.18f,0,.055f));
                for(int i=0;i<(Peak?5:3);i++) BladeBolt(edgework,new(0,.84f,0),new(0,1.58f-.08f*i,(i-1)*.23f),.10f);
                BladeLattice(MotionKind.Rise,Peak?8:4,Peak?1.21f:.66f,1.88f,false);
                if(Peak) Shards(MotionKind.Drift,7,1.27f,.98f,-.35f,.053f);
                break;
            case "Scorched Moon":
                Handle(.32f); Cut((.10f,0,.092f),(.60f,.08f,.15f),(1.03f,.25f,.14f),(1.41f,.36f,.09f),(Peak?1.84f:1.56f,.32f,0));
                if(Peak){Loop(.90f,.42f,.59f,.38f,4.16f);Cut((.38f,0,.06f),(.73f,-.27f,.09f),(1.02f,-.38f,0));}
                BladeCrescent(MotionKind.Rise,Peak?1.13f:.66f,1.53f,.46f,true);
                Shards(MotionKind.Tail,Peak?7:3,Peak?1.10f:.55f,.85f,-.63f,.076f);
                break;
            case "Split Visor":
                Handle(.24f); Cut((.11f,0,.072f),(.51f,-.08f,.115f),(.79f,.12f,.14f),(1.43f,.19f,0));
                Rail(.07f,(.28f,.06f,.063f),(.79f,-.26f,.10f),(Peak?1.80f:1.15f,-.38f,0));
                if(Peak) Head(.60f,.18f);
                BladeCrescent(MotionKind.Shield,Peak?.69f:.43f,1.85f,-.26f,false);
                Mantle(MotionKind.Float,Peak?5:2,Peak?1.00f:.57f,.37f,.143f,1.47f);
                break;
            case "Furnace Hook":
                Handle(.50f); Cut((.12f,0,.067f),(.98f,0,.086f),(1.28f,.31f,.124f),(1.13f,.59f,.091f),(.85f,.58f,0));
                if(Peak){Cut((.35f,0,.064f),(.92f,-.32f,.10f),(1.54f,-.36f,.105f),(1.69f,-.06f,0));Loop(.82f,.35f,.40f,.3f,4.8f);}
                BladeLattice(MotionKind.Shield,Peak?5:3,Peak?1.01f:.59f,1.08f,false);
                if(Peak) BladeBells(MotionKind.Rise,3,.74f,1.83f,.13f);
                break;
            case "Triple Gale":
                Handle(.32f);
                for(int i=-1;i<2;i++) Rail(i*.06f,(.13f,0,.043f),(.62f,i*.17f,.085f),(1.13f,i*.31f,.07f),(Peak?1.81f:1.39f,i*.44f,0));
                Mantle(MotionKind.Flap,Peak?6:3,Peak?1.38f:.79f,.49f,.077f,1.21f);
                if(Peak) Seal(MotionKind.Spin,3,.67f,1.77f,.44f,.20f);
                break;
            case "Prism Haze":
                Handle(.29f); Cut((.12f,0,.052f),(.63f,0,.04f),(.94f,.15f,.18f),(1.29f,.21f,.18f),(1.49f,.08f,0));
                if(Peak) for(int i=0;i<3;i++) Rail(.083f*i-.09f,(.62f,0,.04f),(1.09f,-.27f-i*.06f,.11f),(1.67f,-.20f-i*.12f,0));
                BladeMirrors(MotionKind.Float,Peak?7:3,Peak?1.16f:.65f,1.5f,.3f);
                break;
            case "Storm Catcher":
                BladeGauntlet(edgework,Peak?5:3,Peak?.66f:.37f,.32f,.09f,.1f);
                Loop(.27f,.26f,.32f);
                if(Peak) BladeBolt(edgework,new(0,.36f,0),new(0,1.38f,.14f),.23f);
                Seal(MotionKind.Shield,Peak?8:4,Peak?.84f:.54f,1.43f,-.37f,.42f);
                if(Peak) Shards(MotionKind.Rise,6,.97f,1.72f,.74f,.054f);
                break;
            case "Scarlet Bath":
                Handle(.31f); Cut((.13f,0,.088f),(.61f,.08f,.16f),(1.11f,.20f,.18f),(1.45f,.42f,.11f),(Peak?1.85f:1.62f,.60f,0));
                if(Peak) Rail(.11f,(.24f,.01f,.062f),(.76f,-.22f,.12f),(1.42f,-.39f,0));
                BladeTails(MotionKind.Drift,Peak?8:4,Peak?1.16f:.73f,.45f,.81f,false);
                if(Peak) BladePods(MotionKind.Orbit,5,.98f,1.08f,.126f,-.32f);
                break;
            case "Wild Cleaver":
                Handle(.55f); Cut((.12f,0,.10f),(.64f,.02f,.23f),(1.13f,.17f,.28f),(1.42f,.16f,.19f),(1.64f,.33f,0));
                if(Peak) Rail(.09f,(.17f,.05f,.14f),(.69f,-.16f,.32f),(1.61f,-.17f,.21f),(2.17f,-.44f,0));
                Shards(MotionKind.Rise,Peak?5:2,Peak?1.31f:.70f,1.41f,Peak?1.21f:.61f,.203f);
                break;
            case "Shadow Play":
                Handle(.29f);
                foreach(int side in new[]{-1,1}) Rail(side*.08f,(.09f,0,.053f),(.63f,side*.07f,.12f),(1.08f,side*.19f,.106f),(Peak?1.71f:1.39f,side*.32f,0));
                BladeLattice(MotionKind.Drift,Peak?6:2,Peak?1.24f:.68f,1.65f,true);
                if(Peak) BladeTails(MotionKind.Tail,4,1.39f,.75f,1.10f,false);
                break;
            case "Still Mirror":
                Handle(.40f); Cut((.10f,0,.035f),(.73f,0,.037f),(1.12f,.05f,.042f),(1.49f,.08f,0));
                Loop(.85f,Peak?.35f:.20f,Peak?.57f:.34f);
                if(Peak) Rail(.07f,(.59f,0,.044f),(.92f,-.21f,.13f),(1.27f,.12f,.16f),(1.55f,.24f,0));
                BladeMirrors(MotionKind.Orbit,Peak?5:2,Peak?1.19f:.66f,1.47f,0);
                break;
            case "Sacred Mirror":
                Handle(.32f); Cut((.12f,0,.061f),(.64f,0,.073f),(1.31f,0,.06f),(Peak?1.91f:1.48f,0,0));
                BladePolygon(edgework,new(0,.90f,0),Vector3.Back,Vector3.Up,Peak?.43f:.27f,8,.032f,.39f);
                if(Peak) BladeCorolla(edgework,new(0,.83f,0),8,.37f,Vector3.Right);
                Seal(MotionKind.Shield,8,Peak?1.04f:.60f,1.42f,-.24f,.39f);
                if(Peak) BladeMirrors(MotionKind.Crown,4,.81f,2.06f,.46f);
                break;
            case "Mutiny":
                Handle(.33f); Cut((.10f,0,.068f),(.56f,.09f,.13f),(.91f,.05f,.105f),(1.38f,.25f,0));
                Rail(-.093f,(.79f,-.13f,.085f),(1.08f,-.33f,.116f),(Peak?1.89f:1.48f,-.40f,0));
                if(Peak) Rail(.09f,(.37f,0,.074f),(.85f,.33f,.12f),(1.33f,.63f,0));
                Shards(MotionKind.Orbit,Peak?9:4,Peak?1.22f:.68f,1.13f,.63f,.072f);
                break;
            case "Folded Path":
                Handle(); Cut((.08f,0,.053f),(.58f,0,.056f),(.77f,.25f,.085f),(1.17f,.25f,.067f),(1.31f,.46f,0));
                if(Peak) Rail(.08f,(.46f,0,.05f),(.71f,-.32f,.088f),(1.17f,-.33f,.071f),(1.59f,-.58f,0));
                BladeLattice(MotionKind.Spin,Peak?5:3,Peak?1.17f:.60f,1.61f,false);
                if(Peak) BladeMirrors(MotionKind.Float,3,.92f,.99f,-.46f);
                break;
            case "Dark Parasol":
                Handle(.38f); Cut((.11f,0,.049f),(.94f,0,.042f),(1.49f,0,.03f));
                BladeCorolla(edgework,new(0,1.27f,0),Peak?11:6,Peak?.64f:.38f,Vector3.Up);
                if(Peak) BladeCorolla(edgework,new(0,1.03f,0),6,.48f,Vector3.Up);
                BladeCanopy(Peak?10:6,Peak?1.52f:.82f,Peak?2.27f:1.91f);
                break;
            case "Ember Compass":
                Handle(.51f); Cut((.11f,0,.10f),(.51f,.04f,.13f),(1.09f,.02f,.14f),(Peak?2.02f:1.54f,.22f,0));
                BladePolygon(edgework,new(0,.36f,0),Vector3.Back,Vector3.Up,Peak?.34f:.23f,4,.025f);
                if(Peak) BladeTeeth(edgework,6,.48f,1.68f,.187f,.13f);
                Seal(MotionKind.Spin,4,Peak?1.32f:.72f,1.55f,.49f,.78f);
                if(Peak) BladeTails(MotionKind.Rise,6,1.37f,.87f,.88f,false);
                break;
            case "Black Script":
                Handle(.55f); Cut((.11f,0,.092f),(.70f,0,.071f),(1.18f,0,.116f),(1.45f,0,.14f),(Peak?1.93f:1.61f,.04f,0));
                if(Peak) foreach(int side in new[]{-1,1}) Cut((.58f,0,.044f),(.88f,side*.28f,.088f),(1.55f,side*.35f,0));
                BladeLattice(MotionKind.Float,Peak?10:5,Peak?1.19f:.73f,1.51f,true);
                if(Peak) Shards(MotionKind.Drift,6,1.14f,.77f,.45f,.096f);
                break;
            case "Fate Shuttle":
                Handle(.26f); Cut((.11f,0,.058f),(.41f,.02f,.065f),(.65f,.03f,.19f),(1.02f,.11f,.14f),(1.48f,.17f,0));
                Loop(.75f,.14f,.32f);
                if(Peak) Loop(1.05f,.27f,.48f,.08f,5.85f);
                BladeLattice(MotionKind.Orbit,Peak?9:5,Peak?1.42f:.71f,1.19f,true);
                if(Peak) Mantle(MotionKind.Float,3,.99f,-.48f,.105f);
                break;
            case "Bare Steel":
                Handle(.22f); Cut((.13f,0,.047f),(.73f,.011f,.053f),(1.30f,.015f,.042f),(Peak?1.96f:1.48f,.068f,0));
                if(Peak) Rail(.03f,(.19f,0,.019f),(1.57f,-.023f,.021f),(1.93f,.063f,0));
                Shards(MotionKind.Float,Peak?3:1,Peak?.97f:.55f,1.26f,Peak?1.41f:.79f,.063f);
                break;
            case "Golden Baths":
                Handle(.42f); Cut((.1f,0,.058f),(.79f,0,.059f),(1.31f,0,.053f));
                BladeBell(edgework,1.15f,Peak?.35f:.22f,Peak?-.45f:-.26f);
                if(Peak){Head(1.30f,.18f);Loop(.72f,.31f,.32f);}
                BladePods(MotionKind.Rise,Peak?9:5,Peak?.99f:.68f,.80f,.105f,.92f);
                if(Peak) Seal(MotionKind.Spin,5,.88f,1.33f,.48f);
                break;
            case "Spirit Orchard":
                Handle(.50f); Cut((.09f,0,.105f),(.56f,-.045f,.095f),(.97f,.04f,.079f),(1.31f,.08f,.062f),(1.57f,-.08f,0));
                foreach(int side in new[]{-1,1}) Cut((.59f,0,.07f),(.96f,side*.28f,.08f),(Peak?1.81f:1.38f,side*.48f,0));
                if(Peak) BladeCorolla(edgework,new(0,1.35f,0),6,.43f,Vector3.Up);
                BladeCanopy(Peak?13:7,Peak?1.51f:.78f,1.82f);
                if(Peak) BladeTails(MotionKind.Tail,5,.92f,.52f,.52f,true);
                break;
            case "Black Zenith":
                Handle(.44f); Cut((.13f,0,.109f),(.63f,0,.19f),(1.12f,.07f,.17f),(Peak?1.99f:1.57f,.09f,0));
                if(Peak) Rail(-.075f,(.28f,0,.064f),(.96f,-.24f,.17f),(1.91f,-.32f,0));
                BladeCrescent(MotionKind.Rise,Peak?1.31f:.72f,1.56f,.66f,true);
                BladeTails(MotionKind.Tail,Peak?7:3,Peak?1.56f:1.02f,.53f,1.31f,false);
                break;
            case "Triple Shadow":
                Handle(.28f); Cut((.09f,0,.056f),(.59f,.05f,.10f),(1.24f,.23f,.12f),(1.49f,.35f,0));
                for(int i=1;i<=(Peak?3:2);i++) Rail(.07f*i,(.34f,0,.035f),(.91f-.10f*i,-.18f*i,.072f),(1.34f-.06f*i,-.28f*i,0));
                Shards(MotionKind.Orbit,Peak?6:3,Peak?1.09f:.64f,1.55f,-.64f,.105f);
                break;
            case "Hanging Bloom":
                Handle(.38f); Cut((.12f,0,.044f),(.81f,.015f,.048f),(1.24f,.21f,.084f),(1.32f,.47f,.053f),(1.12f,.55f,0));
                BladeCorolla(edgework,new(0,1.05f,.36f),Peak?9:5,Peak?.39f:.24f,Vector3.Up);
                if(Peak) Head(1.22f,.15f);
                BladePetals(Peak?11:5,Peak?1.27f:.70f,1.89f,-.34f);
                break;
            case "Caged Fists":
                BladeGauntlet(edgework,Peak?7:4,Peak?.71f:.45f,.11f,.11f,.12f);
                Loop(.21f,.23f,.26f);
                if(Peak) BladePolygon(edgework,new(0,.32f,0),Vector3.Back,Vector3.Up,.39f,4,.033f,.78f);
                BladeLattice(MotionKind.Shield,Peak?8:4,Peak?1.19f:.67f,1.36f,false);
                break;
            case "Twin Bones":
                BladeGauntlet(edgework,2,Peak?.66f:.41f,.29f,.139f,.33f);
                if(Peak){Head(.18f,.24f);Head(-.22f,.15f);}
                Mantle(MotionKind.Float,Peak?4:2,Peak?1.19f:.65f,-.28f,.16f,1.13f);
                if(Peak) Shards(MotionKind.Shield,2,.73f,1.81f,.76f,.137f);
                break;
            case "Passing Needle":
                Handle(.16f); Cut((.08f,0,.038f),(.64f,.05f,.039f),(1.16f,.10f,0));
                BladePolygon(edgework,new(0,.23f,0),Vector3.Back,Vector3.Up,.14f,3,.018f);
                if(Peak) Rail(.036f,(.24f,.04f,.038f),(.91f,-.19f,.044f),(1.78f,-.23f,0));
                Shards(MotionKind.Drift,Peak?7:3,Peak?1.36f:.62f,1.27f,-.15f,.055f);
                break;
            case "Grasshopper":
                BladeGauntlet(edgework,2,Peak?.62f:.36f,.17f,.059f,-.44f);
                Cut((.04f,0,.072f),(.47f,.26f,.084f),(.88f,.13f,0));
                if(Peak) Cut((-.12f,0,.07f),(.57f,-.36f,.09f),(.93f,-.52f,0));
                BladeTails(MotionKind.Tail,Peak?4:2,Peak?1.24f:.74f,.83f,.89f,true);
                if(Peak) Mantle(MotionKind.Flap,2,.96f,.61f,.083f);
                break;
            case "Four Gates":
                Handle(.34f); Cut((.09f,0,.062f),(.91f,0,.055f),(1.39f,0,.04f));
                BladePolygon(edgework,new(0,1.06f,0),Vector3.Back,Vector3.Up,Peak?.45f:.28f,4,.027f,.78f);
                if(Peak) BladePolygon(edgework,new(0,.85f,0),Vector3.Right,Vector3.Up,.34f,4,.035f,.78f);
                BladeLattice(MotionKind.Shield,Peak?6:4,Peak?1.32f:.75f,1.41f,false);
                Seal(MotionKind.Drift,4,Peak?1.15f:.52f,.75f,.29f,.78f);
                break;
            case "Storm Cat":
                BladeGauntlet(edgework,Peak?5:3,Peak?.58f:.47f,.24f,.13f,.42f);
                if(Peak) BladeBolt(edgework,new(0,.40f,0),new(.18f,1.22f,.22f),.16f);
                BladeTails(MotionKind.Coil,Peak?3:1,Peak?1.45f:.97f,.67f,.81f,false);
                Mantle(MotionKind.Rise,Peak?4:2,Peak?1.00f:.51f,.84f,.08f,1.56f);
                break;
            case "Paper Hawk":
                Handle(); Cut((.12f,0,.046f),(.55f,.06f,.104f),(1.04f,.27f,.08f),(1.16f,.44f,0));
                BladeCorolla(edgework,new(0,.89f,0),Peak?7:4,Peak?.48f:.29f,Vector3.Back);
                if(Peak) Cut((.30f,0,.043f),(.81f,-.36f,.13f),(1.48f,-.51f,0));
                Mantle(MotionKind.Flap,Peak?7:3,Peak?1.47f:.70f,.31f,.172f,1.60f);
                if(Peak) BladePetals(6,.93f,1.03f,.62f);
                break;
            case "Bear Print":
                BladeGauntlet(edgework,Peak?5:4,Peak?.62f:.41f,.22f,.147f,-.31f);
                Head(.23f,Peak?.21f:.123f);
                Mantle(MotionKind.Shield,Peak?6:3,Peak?1.09f:.61f,-.37f,.17f,1.23f);
                if(Peak) BladePods(MotionKind.Float,4,.81f,1.85f,.135f,.33f);
                break;
            case "Cinder Bird":
                Handle(.54f); Cut((.12f,0,.063f),(.80f,0,.062f),(1.31f,.03f,.093f),(Peak?2.12f:1.55f,.29f,0));
                foreach(int side in new[]{-1,1}) Cut((.90f,0,.049f),(1.09f,side*.31f,.10f),(Peak?1.29f:1.16f,side*.51f,0));
                Mantle(MotionKind.Flap,Peak?8:4,Peak?1.73f:.88f,.93f,.105f,1.58f);
                BladeTails(MotionKind.Tail,Peak?6:3,Peak?1.37f:.72f,.39f,.84f,false);
                break;
            case "Hunger Blade":
                Handle(.37f); Cut((.10f,0,.084f),(.61f,.09f,.13f),(1.10f,.17f,.11f),(1.36f,.13f,0));
                BladeTeeth(edgework,Peak?9:4,.31f,Peak?1.47f:1.03f,-.119f,-.14f);
                if(Peak) Rail(-.07f,(.24f,0,.07f),(.88f,-.31f,.16f),(1.44f,-.52f,.107f),(1.76f,-.37f,0));
                BladeTails(MotionKind.Coil,Peak?7:3,Peak?1.54f:.87f,.85f,1.13f,true);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(name),name,"Missing Soul Reaper model");
        }
        edgework.Mount(weapon);
    }

    void BladeCut(Forge forge,float depth,(float Height,float Offset,float Width)[] sections)
    {
        for(int i=1;i<sections.Length;i++)
        {
            var a=sections[i-1];
            var b=sections[i];
            var start=new Vector3(depth,a.Height,a.Offset);
            var end=new Vector3(depth,b.Height,b.Offset);
            var normal=Vector3.Right;
            forge.Stroke(start,end,a.Width,b.Width,i%3==2?tone.Darkened(.15f):tone,edge,normal);
            var bevel=normal.Cross(end-start).Normalized();
            forge.Stroke(start+bevel*a.Width*.76f,end+bevel*b.Width*.76f,
                a.Width*.17f,b.Width*.17f,ink,gold,normal);
        }
    }

    void BladeGrip(Forge forge,float length)
    {
        forge.Stroke(Vector3.Down*length,Vector3.Up*.17f,.048f,.049f,ink,gold,Vector3.Right);
        for(int i=0;i<4;i++)
            forge.Arc(Vector3.Up*(.09f-i*length*.24f),Vector3.Right*.047f,Vector3.Back*.049f,.010f,gold,count:12);
        forge.Stroke(new(0,.133f,-.10f),new(0,.145f,.12f),.041f,.025f,ink,gold,Vector3.Right);
    }

    void BladeOrb(Forge forge,Vector3 center,float radius)
    {
        forge.Stroke(center-Vector3.Up*radius,center,0,radius*.78f,tone,edge);
        forge.Stroke(center,center+Vector3.Up*radius,radius*.78f,0,tone,edge);
        forge.Stroke(center-Vector3.Up*radius,center,0,radius*.78f,ink,tone,Vector3.Right);
        forge.Stroke(center,center+Vector3.Up*radius,radius*.78f,0,ink,tone,Vector3.Right);
        forge.Arc(center,Vector3.Right*radius,Vector3.Back*radius,.015f,gold,count:18);
    }

    void BladePolygon(Forge forge,Vector3 center,Vector3 x,Vector3 y,float radius,int sides,float width,float angle=0)
    {
        Vector3 At(int i)=>center+radius*(x*Mathf.Cos(angle+Mathf.Tau*i/sides)+y*Mathf.Sin(angle+Mathf.Tau*i/sides));
        for(int i=0;i<sides;i++) forge.Stroke(At(i),At(i+1),width,width,tone,edge,x.Cross(y).Normalized());
    }

    void BladeCorolla(Forge forge,Vector3 center,int petals,float radius,Vector3 normal)
    {
        var axis=normal==Vector3.Up?Vector3.Right:Vector3.Up;
        for(int i=0;i<petals;i++)
        {
            var ray=axis.Rotated(normal,Mathf.Tau*i/petals);
            var bend=center+ray*radius*.55f+normal*radius*.18f;
            forge.Stroke(center+ray*radius*.12f,bend,.011f,radius*.19f,tone,edge,normal);
            forge.Stroke(bend,center+ray*radius+normal*radius*.10f,radius*.19f,0,tone,edge,normal);
        }
        BladeOrb(forge,center,radius*.19f);
    }

    void BladeChain(Forge forge,int links,float link,float spacing,float bend)
    {
        for(int i=0;i<links;i++)
        {
            float t=(float)i/(links-1);
            var middle=new Vector3(0,.17f+i*spacing,bend*t*t);
            forge.Arc(middle,Vector3.Up*link,(i%2==0?Vector3.Right:Vector3.Back)*link*.52f,
                .016f,i%3==0?edge:gold,count:12);
        }
    }

    void BladeBell(Forge forge,float height,float radius,float drop)
    {
        var top=Vector3.Up*height;
        var rim=top-Vector3.Up*drop;
        for(int i=0;i<8;i++)
        {
            var dir=Vector3.Right.Rotated(Vector3.Up,Mathf.Tau*i/8);
            var hip=top.Lerp(rim,.60f)+dir*radius*.63f;
            forge.Stroke(top+dir*.06f,hip,.023f,.062f,ink,gold,dir);
            forge.Stroke(hip,rim+dir*radius,.062f,.054f,tone,edge,dir);
        }
        forge.Arc(rim,Vector3.Right*radius,Vector3.Back*radius,.028f,edge,count:24);
        BladeOrb(forge,rim-Vector3.Up*drop*.23f,radius*.24f);
    }

    void BladeBells(MotionKind motion,int count,float span,float height,float radius)
    {
        for(int i=0;i<count;i++)
        {
            var bell=new Forge();
            BladeBell(bell,.04f,radius*(1-i*.059f),.22f);
            float f=count==1?0:(float)i/(count-1)*2-1;
            Attach(bell,new(f*span,height-.22f*Mathf.Abs(f),.49f+.13f*f*f),motion,i%2==0?1:-1);
        }
    }

    void BladeBolt(Forge forge,Vector3 start,Vector3 end,float width)
    {
        var side=(end-start).Cross(Vector3.Right).Normalized()*width;
        var a=start.Lerp(end,.35f)+side;
        var b=start.Lerp(end,.57f)-side*.76f;
        forge.Stroke(start,a,width*.49f,width*.52f,tone,edge,Vector3.Right);
        forge.Stroke(a,b,width*.52f,width*.37f,ink,edge,Vector3.Right);
        forge.Stroke(b,end,width*.37f,0,tone,edge,Vector3.Right);
    }

    void BladeTeeth(Forge forge,int count,float start,float end,float offset,float hook)
    {
        for(int i=0;i<count;i++)
        {
            float y=Mathf.Lerp(start,end,(float)i/(count-1));
            BladeCut(forge,0,[(y,offset*.74f,.030f),(y+.054f,offset+hook*.61f,.039f),(y+.12f,offset+hook,0)]);
        }
    }

    void BladeGauntlet(Forge forge,int fingers,float length,float gap,float mass,float curl)
    {
        forge.Stroke(new(0,-.31f,0),new(0,.24f,0),mass*1.61f,mass*1.67f,ink,gold,Vector3.Right);
        for(int i=0;i<fingers;i++)
        {
            float angle=Mathf.Tau*i/fingers;
            var dir=Vector3.Right.Rotated(Vector3.Up,angle);
            var anchor=dir*(mass*.58f+gap*.22f);
            var joint=anchor+Vector3.Up*length*.63f+dir*gap*.49f;
            var point=joint+Vector3.Up*length*.45f-dir*curl*.53f;
            forge.Stroke(anchor,joint,mass,mass*.75f,ink,tone,dir);
            forge.Stroke(joint,point,mass*.75f,0,tone,edge,dir);
        }
    }

    void BladeMantle(MotionKind motion,int count,float span,float lift,float width,float height)
    {
        foreach(int side in new[]{-1,1})
        {
            var plates=new Forge();
            for(int i=0;i<count;i++)
            {
                float f=count<2?.5f:(float)i/(count-1);
                var basePoint=new Vector3(.03f*side,-.16f*f,.049f*f);
                var hinge=basePoint+new Vector3(span*side*(.44f-.15f*f),lift*.55f+.19f-.29f*f,.12f);
                var end=basePoint+new Vector3(span*side*(1-.35f*f),lift+.21f-.62f*f,.16f+.22f*f);
                float mass=width*(1-.29f*f);
                plates.Stroke(basePoint,hinge,mass*.60f,mass,ink,tone);
                plates.Stroke(hinge,end,mass,0,tone,edge);
                plates.Stroke(hinge+Vector3.Down*mass*.52f,end,mass*.24f,0,gold,edge);
            }
            Attach(plates,new(.26f*side,height,.24f),motion,side);
        }
    }

    void BladeSeal(MotionKind motion,int points,float radius,float height,float depth,float phase)
    {
        var seal=new Forge();
        BladePolygon(seal,default,Vector3.Right,Vector3.Up,radius,points,.019f,phase);
        for(int i=0;i<points;i++)
        {
            var dir=Radial(phase+i*Mathf.Tau/points);
            seal.Stroke(dir*radius*.77f,dir*radius,.018f,.053f,ink,gold);
            seal.Stroke(dir*radius,dir*(radius+.14f+i%2*.11f),.053f,0,tone,edge);
        }
        Attach(seal,new(0,height,depth),motion);
    }

    void BladeShards(MotionKind motion,int count,float span,float height,float slope,float width)
    {
        for(int i=0;i<count;i++)
        {
            float t=count==1?.74f:(float)i/(count-1);
            float side=2*t-1;
            var spike=new Forge();
            var joint=new Vector3(side*.22f,slope*.45f,.08f);
            var point=joint+new Vector3(side*.19f,slope*(.32f+.21f*Mathf.Abs(side)),.09f);
            spike.Stroke(default,joint,width*.59f,width,ink,tone);
            spike.Stroke(joint,point,width,0,tone,edge);
            Attach(spike,new(span*side,height-.28f*Mathf.Abs(side),.42f+.19f*(i%3)),motion,side<0?-1:1);
        }
    }

    void BladeCrescent(MotionKind motion,float radius,float height,float depth,bool doubleRim)
    {
        var arc=new Forge();
        arc.Arc(default,Vector3.Right*radius,Vector3.Up*radius*.88f,.032f,tone,.31f,4.52f,30);
        arc.Arc(default,Vector3.Right*radius*.87f,Vector3.Up*radius*.70f,.014f,edge,.66f,3.80f,26);
        if(doubleRim) arc.Arc(default,Vector3.Right*radius*1.17f,Vector3.Up*radius*.98f,.031f,ink,.19f,4.86f,30);
        foreach(float a in new[]{.31f,4.83f})
            arc.Stroke(new(radius*Mathf.Cos(a),radius*.88f*Mathf.Sin(a),0),Radial(a+.25f)*radius*1.29f,.071f,0,tone,edge);
        Attach(arc,new(0,height,depth),motion);
    }

    void BladeTails(MotionKind motion,int count,float length,float spread,float height,bool jointed)
    {
        for(int i=0;i<count;i++)
        {
            var tail=new Forge();
            float side=count==1?.36f:(float)i/(count-1)*2-1;
            int segments=jointed?7:12;
            var previous=Vector3.Zero;
            for(int k=1;k<=segments;k++)
            {
                float t=(float)k/segments;
                var next=new Vector3(side*spread*t+.10f*Mathf.Sin(k*.8f),-length*t*.71f,length*t*(.56f+.09f*Mathf.Sin(i+k*.6f)));
                float width=(1-t)*.074f+.021f;
                tail.Stroke(previous,next,width*(jointed?1.3f:1),width*.66f,jointed?ink:tone,edge,Vector3.Up);
                if(jointed && k%2==1) tail.Stroke(previous,next+Vector3.Up*.14f,width*.63f,0,tone,edge);
                previous=next;
            }
            Attach(tail,new(side*spread*.42f,height,.33f),motion,side<0?-1:1);
        }
    }

    void BladePods(MotionKind motion,int count,float span,float height,float radius,float rise)
    {
        for(int i=0;i<count;i++)
        {
            float angle=Mathf.Tau*i/count;
            var pod=new Forge();
            BladeOrb(pod,default,radius*(i%3==0?1:.74f));
            pod.Stroke(Vector3.Up*radius*.60f,Vector3.Up*radius*1.72f,.035f,0,tone,edge);
            Attach(pod,new(span*Mathf.Cos(angle),height+rise*Mathf.Sin(angle),.34f+.25f*Mathf.Sin(angle)),motion,i%2==0?1:-1);
        }
    }

    void BladeGoldenBloom()
    {
        var bud=new Forge();
        var amber=new Color("a65a12");
        var glint=new Color("fff4bb");
        for(int i=0;i<10;i++)
        {
            var ray=Vector3.Back.Rotated(Vector3.Up,Mathf.Tau*i/10);
            var bend=ray*.73f+Vector3.Up*.48f;
            var tip=ray*.91f+Vector3.Up*(1.51f-.61f*ray.Z);
            bud.Stroke(default,bend,.09f,.26f,amber,gold,ray);
            bud.Stroke(bend,tip,.26f,0,gold,glint,ray);
            bud.Stroke(bend+ray*.11f,tip,.035f,0,glint,glint,ray);
        }
        Attach(bud,new(0,.03f,0),MotionKind.Rise);
    }

    void BladePetalStorm()
    {
        foreach(int side in new[]{-1,1})
        {
            var swarm=new Forge();
            int count=Peak?46:18;
            for(int i=0;i<count;i++)
            {
                float a=i*2.4f;
                var ray=Vector3.Right.Rotated(Vector3.Up,a);
                var center=ray*((Peak?1.19f:.73f)+.22f*Mathf.Sin(7*a))
                    +Vector3.Up*(.77f*Mathf.Sin(a*2)+.06f*(i%5));
                var axis=Vector3.Up.Rotated(ray,a*.72f)*(.052f+.014f*(i%4));
                swarm.Stroke(center-axis,center,0,.036f,tone,edge,ray);
                swarm.Stroke(center,center+axis,.036f,0,tone,edge,ray);
            }
            Attach(swarm,new(0,1.26f+.14f*side,0),MotionKind.Orbit,side);
        }
    }

    void BladePetals(int count,float span,float height,float rake)
    {
        for(int i=0;i<count;i++)
        {
            float a=Mathf.Tau*i/count;
            float size=.15f+i%3*.042f;
            var petal=new Forge();
            BladeCorolla(petal,default,Peak?4:3,size,Vector3.Back);
            Attach(petal,new(span*Mathf.Cos(a),height+.52f*Mathf.Sin(a),.55f+rake*Mathf.Cos(a)),
                Peak?MotionKind.Orbit:MotionKind.Drift,i%2==0?1:-1);
        }
    }

    void BladeLattice(MotionKind motion,int count,float span,float height,bool threads)
    {
        var web=new Forge();
        for(int i=0;i<count;i++)
        {
            float s=count==1?0:(float)i/(count-1)*2-1;
            float width=threads?.013f:.038f;
            var a=new Vector3(s*span,.45f+.19f*(1-s*s),.02f);
            var center=new Vector3(s*span*.68f,.06f,.19f);
            var b=new Vector3(-s*span,-.47f-.16f*s*s,.11f);
            web.Stroke(a,center,width,width,ink,gold);
            web.Stroke(center,b,width,width*.65f,tone,edge);
            if(!threads) web.Stroke(a,new(s*span,-.42f,.03f),width,width*.68f,tone,edge);
        }
        if(!threads) BladePolygon(web,default,Vector3.Right*span,Vector3.Up*.60f,1,4,.025f,.785f);
        Attach(web,new(0,height,.59f),motion);
    }

    void BladeMirrors(MotionKind motion,int count,float span,float height,float rake)
    {
        for(int i=0;i<count;i++)
        {
            float t=count==1?0:(float)i/(count-1)*2-1;
            float radius=(Peak?.27f:.19f)*(1-.19f*Mathf.Abs(t));
            var plate=new Forge();
            BladePolygon(plate,default,Vector3.Right,Vector3.Up,radius,4,.031f);
            plate.Stroke(Vector3.Down*radius,default,0,radius*.71f,ink,tone);
            plate.Stroke(default,Vector3.Up*radius,radius*.71f,0,tone,edge);
            Attach(plate,new(t*span,height+(rake-.22f)*t*t,.53f+.12f*i%2),motion,t<0?-1:1);
        }
    }

    void BladeCanopy(int count,float span,float height)
    {
        var canopy=new Forge();
        for(int i=0;i<count;i++)
        {
            var dir=Vector3.Right.Rotated(Vector3.Up,i*Mathf.Tau/count);
            var arch=dir*span*.69f+Vector3.Up*.22f;
            var end=dir*span-Vector3.Up*(.11f+.11f*(i%2));
            canopy.Stroke(default,arch,.035f,.095f,ink,tone,Vector3.Up);
            canopy.Stroke(arch,end,.095f,0,tone,edge,Vector3.Up);
            canopy.Stroke(arch,end-Vector3.Up*.23f,.023f,0,gold,edge,Vector3.Up);
        }
        Attach(canopy,new(0,height,.28f),MotionKind.Crown);
    }

    static Vector3 BladePommelChain(Forge sword,float grip,int links,Color metal)
    {
        var axis=new Vector3(0,-.8f,.6f);
        var end=Vector3.Down*grip;
        for(int i=0;i<links;i++)
        {
            sword.Arc(end+axis*.043f,axis*.06f,(i%2==0?Vector3.Right:axis.Cross(Vector3.Right))*.032f,
                .012f,metal,count:10);
            end+=axis*.086f;
        }
        return end;
    }

    void BladeRimeDragon(Forge sword)
    {
        var ice=new Color("8ae7ff");
        var frost=new Color("e6faff");
        var deep=new Color("285994");
        if(!Peak)
        {
            var end=BladePommelChain(sword,.32f,11,deep);
            var center=end+Vector3.Down*.16f;
            sword.Arc(center,Vector3.Back*.24f,Vector3.Up*.16f,.033f,ice,count:16,sweep:Mathf.Pi);
            foreach(int side in new[]{-1,1})
                sword.Stroke(center+Vector3.Back*(side*.24f),center+new Vector3(0,-.12f,side*.20f),
                    .034f,0,ice,frost,Vector3.Right);
            BladeTails(MotionKind.Tail,1,.94f,.28f,.97f,true);
            return;
        }
        // Four fangs cup the guard. The blade's paired channels climb out of the talon.
        for(int i=0;i<4;i++)
        {
            var ray=Vector3.Right.Rotated(Vector3.Up,i*Mathf.Pi/2);
            var knuckle=Vector3.Up*.21f+ray*.26f;
            var claw=Vector3.Up*.53f+ray*.19f;
            sword.Stroke(Vector3.Up*.06f,knuckle,.061f,.088f,deep,ice,ray);
            sword.Stroke(knuckle,claw,.088f,0,ice,frost,ray);
            sword.Stroke(claw,Vector3.Up*.97f+ray*.08f,.032f,0,ice,frost,ray);
        }

        foreach(int side in new[]{-1,1})
        {
            // Each wing pivots as one piece so the ice stays joined even at full speed.
            var yoke=new Forge();
            var elbow=new Vector3(.64f*side,.56f,.13f);
            var wrist=new Vector3(1.19f*side,.73f,.28f);
            yoke.Stroke(default,elbow,.10f,.15f,deep,ice);
            yoke.Stroke(elbow,wrist,.15f,.084f,ice,frost);
            yoke.Stroke(elbow,new(.91f*side,.88f,.23f),.081f,0,ice,frost);
            for(int i=0;i<4;i++)
            {
                var rib=elbow.Lerp(wrist,i/4f);
                BladeIceSpar(yoke,rib,new((1.06f+.16f*i)*side,.36f-.16f*i,.29f+.063f*i),.154f,deep,ice,frost);
            }
            var leading=wrist+new Vector3(1.12f*side,.58f,.31f);
            BladeIceSpar(yoke,wrist,leading,.14f,deep,ice,frost);
            for(int i=0;i<7;i++)
            {
                var anchor=wrist.Lerp(elbow,i/7f);
                var tip=leading+new Vector3(-side*(.11f*i+.08f*(i%2)), -.28f-.238f*i,.072f*i);
                BladeIceSpar(yoke,anchor,tip,.196f-.007f*i,deep,ice,frost);
                yoke.Stroke(anchor,tip,.032f,0,ice,frost,Vector3.Up);
            }
            for(int i=0;i<4;i++)
                BladeIceSpar(yoke,elbow*((i+1)/5f),
                    new(side*(.61f+.225f*i),-.35f-.115f*i,.31f+.027f*i),.155f,deep,ice,frost);
            Attach(yoke,new(.21f*side,1.43f,.36f),MotionKind.Flap,side);
        }

        // A tapered, jointed tail follows the body as the crown and wings open.
        var tail=new Forge();
        var start=Vector3.Zero;
        for(int i=1;i<=13;i++)
        {
            float t=i/13f;
            var next=new Vector3(.53f*Mathf.Sin(t*4.7f)*t,-.56f*Mathf.Sin(t*Mathf.Pi),1.91f*t);
            float width=.135f*(1-t)+.037f;
            tail.Stroke(start,next,width+ .018f,width,deep,ice,Vector3.Up);
            tail.Stroke(start,next+Vector3.Up*(.22f-.115f*t),width*.58f,0,ice,frost);
            start=next;
        }
        BladeIceSpar(tail,start,start+new Vector3(-.34f,.32f,.38f),.14f,deep,ice,frost);
        Attach(tail,new(0,.91f,.32f),MotionKind.Tail);

        var dragon=new Forge();
        dragon.Stroke(new(-.34f,-.31f,.13f),new(-.04f,.09f,0),.055f,.15f,deep,ice);
        dragon.Stroke(new(-.04f,.09f,0),new(.27f,.06f,-.07f),.15f,.08f,ice,frost);
        dragon.Stroke(new(.27f,.06f,-.07f),new(.48f,.04f,-.13f),.08f,.027f,deep,frost);
        dragon.Stroke(new(.02f,-.07f,0),new(.45f,-.10f,-.13f),.061f,.021f,ice,frost);
        foreach(int side in new[]{-1,1})
        {
            BladeIceSpar(dragon,new(-.09f,.12f,.085f*side),new(-.33f,.43f,.15f*side),.084f,deep,ice,frost);
            dragon.Stroke(new(.07f,.12f,.105f*side),new(.22f,.088f,.089f*side),.026f,.007f,frost,frost);
        }
        Attach(dragon,new(.66f,1.94f,.18f),MotionKind.Float);

        var blooms=new Forge();
        BladeCorolla(blooms,new(-.48f,-.08f,0),4,.19f,Vector3.Back);
        BladeCorolla(blooms,new(0,.10f,0),4,.26f,Vector3.Back);
        BladeCorolla(blooms,new(.48f,-.08f,0),4,.19f,Vector3.Back);
        Attach(blooms,new(0,2.40f,.64f),MotionKind.Float);
    }

    static void BladeIceSpar(Forge forge,Vector3 root,Vector3 tip,float width,Color deep,Color ice,Color frost)
    {
        var joint=root.Lerp(tip,.56f)+Vector3.Up*.12f;
        var lower=joint-Vector3.Up*width*.83f;
        forge.Stroke(root,joint,width*.39f,width,deep,ice);
        forge.Stroke(joint,tip,width,0,ice,frost);
        forge.Stroke(root,lower,width*.24f,width*.72f,deep,ice);
        forge.Stroke(lower,tip,width*.72f,0,deep,ice);
        forge.Stroke(joint+Vector3.Back*.059f,tip,width*.20f,0,frost,frost);
    }
}
