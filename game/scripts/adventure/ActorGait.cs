using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    // Frequency is in radians per second. Planted is the fraction of a full
    // stride for which each sole is on the ground. The shorter plant gives
    // the sword and claw runs a longer airborne silhouette.
    readonly record struct Gait(float Frequency,float Planted,float Pitch,float Rise,
        float Heel,float Twist,float Swing,float Breath);

    Gait RunningForm=>beast?new(15.5f,.34f,.405f,.042f,.39f,.19f,.71f,2.4f):race switch{
        1=>new(14.9f,.302f,.54f,.031f,.33f,.12f,.66f,1.84f),
        2=>new(16.4f,.327f,.29f,.027f,.29f,.091f,.54f,2.03f),
        3=>new(14.2f,.282f,.455f,.071f,.47f,.294f,.94f,3.12f),
        4=>new(17.1f,.313f,.39f,.058f,.38f,.24f,.66f,2.78f),
        5=>new(14.6f,.31f,.44f,.032f,.34f,.17f,.57f,1.73f),
        _=>new(15.9f,.35f,.37f,.049f,.405f,.216f,.81f,2.57f)
    };

    // The hips settle before the free hand arrives. The held part of each
    // gesture leaves a still silhouette between changes of weight.
    Stance Bearing(float time,out Vector3 gaze){
        var basis=race==1?SwordStance(time):Stances[race];
        gaze=Vector3.Zero;
        if(beast)return basis;
        float period=race switch{1=>6.1f,2=>5.2f,3=>3.78f,_=>4.66f};
        float t=Mathf.PosMod(time,period)/period;
        float Accent(float lead)=>Ramp(t+lead,.27f,.42f)*(1-Ramp(t+lead,.59f,.825f));
        float look=Accent(.085f),shift=Accent(.028f),gesture=Accent(-.024f);
        float size=female?.8f:1;
        switch(race){
            case 1:
                // Listen over the shoulder, then lower the tip slightly.
                gaze=new Vector3(-.052f,-.209f,.034f)*(look*(1-seated));
                return basis with{
                    Yaw=basis.Yaw-.116f*shift,Shift=basis.Shift-.042f*shift,
                    Lean=basis.Lean+.047f*shift,
                    SwordArm=basis.SwordArm+new Vector3(-.15f,0,.068f)*gesture,
                    FreeArm=basis.FreeArm+new Vector3(.095f,-.18f,.065f)*gesture,
                    Elbows=basis.Elbows+new Vector2(.062f,.32f)*gesture
                };
            case 2:
                // Check the string and draw the free hand to the collar.
                gaze=new Vector3(-.18f,-.207f,-.062f)*look;
                return basis with{
                    Yaw=(female?.402f:.346f)-.196f*shift,Lean=-.047f+.063f*shift,
                    Shift=.039f-.064f*shift,Split=-.134f*size,
                    SwordArm=new Vector3(-.29f,-.18f,.43f)+new Vector3(.31f,.17f,-.147f)*gesture,
                    FreeArm=new Vector3(-.39f,-.39f,-.23f)+new Vector3(.42f,-.36f,.18f)*gesture,
                    Elbows=new Vector2(.23f,.63f)+new Vector2(.29f,1.14f)*gesture
                };
            case 3:
                // A fast turn of the mask leads a much slower rake of the claws.
                float snap=Ramp(t,.21f,.25f)*(1-Ramp(t,.59f,.74f));
                gaze=new Vector3(-.082f,.316f,.155f)*snap;
                return basis with{
                    Yaw=-.38f+.45f*shift,Lean=.111f-.192f*shift,Shift=-.046f+.083f*shift,
                    Split=.179f*size,
                    SwordArm=new Vector3(-.63f,.16f,.69f)+new Vector3(.74f,.16f,-.29f)*gesture,
                    FreeArm=new Vector3(.08f,-.216f,-.58f)+new Vector3(-.79f,.21f,-.21f)*gesture,
                    Elbows=new Vector2(.19f,.61f)+new Vector2(.58f,-.42f)*gesture
                };
            case 4:
                // Check the chain wrapped around the rear fist.
                gaze=new Vector3(-.29f,-.27f,.09f)*look;
                return basis with {
                    Yaw=basis.Yaw+.23f*shift,Shift=basis.Shift+.053f*shift,
                    SwordArm=basis.SwordArm+new Vector3(.29f,.18f,-.13f)*gesture,
                    Elbows=basis.Elbows+new Vector2(.28f,-.47f)*gesture
                };
            case 5:
                // Watch the flank while letting the sword drift outward.
                gaze=new Vector3(.04f,.32f,-.051f)*look;
                return basis with {
                    Yaw=basis.Yaw+.154f*shift,Lean=basis.Lean+.068f*shift,
                    SwordArm=basis.SwordArm+new Vector3(.19f,-.31f,.16f)*gesture,
                    FreeArm=basis.FreeArm+new Vector3(-.29f,.09f,-.11f)*gesture
                };
            default:
                // Roll the lead shoulder, bring the guard up, then let it drop.
                gaze=new Vector3(-.107f,.132f,-.076f)*look;
                return basis with{
                    Yaw=-.284f-.178f*shift,Lean=.046f-.077f*shift,Shift=-.037f+.064f*shift,
                    Split=.139f*size,
                    SwordArm=new Vector3(-.34f,.12f,.234f)+new Vector3(.29f,.36f,-.09f)*gesture,
                    FreeArm=new Vector3(-.385f,-.32f,-.271f)+new Vector3(.655f,-.16f,.122f)*gesture,
                    Elbows=new Vector2(.32f,.58f)+new Vector2(1.32f,.92f)*gesture
                };
        }
    }

    void GroundStep(int index,float mix,ref Vector3 foot,out float pivot,out float roll){
        float contact=attackBeat.Contact;
        float t=attackAge<=contact?.5f*attackAge/contact:
            .5f+.5f*(attackAge-contact)/(attackBeat.Recovery-contact);
        float gather=mix*Ramp(t,.04f,.217f)*(1-Ramp(t,.217f,.431f));
        float press=mix*Ramp(t,.22f,.487f)*(1-Ramp(t,.69f,.947f));
        bool front=index==(race is 2 or 5||race==3&&StrikeStep==1?1:0);
        if(race==2){
            // A quick back step on Slip shot. The other shots brace both feet.
            float slide=StrikeStep==2?gather:0;
            foot.Y+=slide*(front?.051f:.103f);
            pivot=press*(front?.04f:.51f);
            roll=slide*(front?-.21f:.19f);
        }else{
            // Roll the rear foot up onto the toes to drive the cross.
            // The mask spreads both feet outward to absorb the dive.
            bool dive=race==3&&StrikeStep==3;
            float load=dive?0:front?gather:press;
            float spread=race==3?(dive?.108f:.069f):.023f;
            foot.X+=(2*index-1)*spread*press;
            foot.Y+=load*(front?.079f:.056f);
            pivot=press*(front?.041f:.38f);
            roll=load*(front?.16f:-.29f);
        }
    }

    // A loose shoulder hangs back at takeoff. On descent the elbow leads
    // the reach for balance while the trailing foot comes through.
    void AirArms(ref Vector3 right,ref Vector3 left){
        if(air<.001f||beast)return;
        float fall=1-Ramp(VerticalSpeed,-4,4);
        Vector3 r=race switch{
            1 or 5=>new(-.96f+.51f*fall,-.25f,.63f),
            2=>new(.22f-.26f*fall,-.21f,.88f),
            3=>new(-.47f+.84f*fall,0,1.28f),
            _=>new(-.85f+.84f*fall,.07f,.49f+.61f*fall)
        };
        Vector3 l=race switch{
            1 or 5=>new(.76f-.93f*fall,-.14f,-.31f-.83f*fall),
            2=>new(-.8f+.69f*fall,.18f,-.61f-.47f*fall),
            3=>new(.59f-.86f*fall,-.24f,-.87f-.36f*fall),
            _=>new(.83f-.76f*fall,-.21f,-.43f-.46f*fall)
        };
        right=right.Lerp(r,air);left=left.Lerp(l,air);
    }
}
