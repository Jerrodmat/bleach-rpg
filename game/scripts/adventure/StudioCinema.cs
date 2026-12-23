using Godot;

namespace Adventure;

public partial class Studio
{
    // The showcase runs entirely inside the creator viewport. Read the
    // equipped style's beats instead of baking a second copy of the clocks.
    float cameraRoll, cameraSlide, shot, accent;

    void StopPreview(){
        if(cinematic)angle=.21f;
        cinematic=false;
        demo=-1;
        demoButton.Text="Motion test";
        cinemaButton.Text="Cinematic";
        model.InAir=model.Dashing=false;
        model.VerticalSpeed=0;
        model.Pos=Vector3.Zero;
        model.CancelStrike();
        model.Skill=0;
    }

    void StartPreview(bool directed){
        bool stop=demo>=0 && cinematic==directed;
        StopPreview();
        if(stop)return;
        cinematic=directed;
        zoom=1;
        demo=0;
        (directed?cinemaButton:demoButton).Text="Stop";
        if(directed)displayAngle=Mathf.Wrap(displayAngle,-Mathf.Pi,Mathf.Pi);
    }

    float DirectPreview(){
        float at=1.55f;
        float emphasis=0;
        void Step(AttackBeat beat,bool heavy){
            float offset=demo-at-beat.Contact;
            float ramp=Mathf.SmoothStep(heavy?-.125f:-.066f,-.021f,offset);
            float release=1-Mathf.SmoothStep(.032f,heavy?.129f:.078f,offset);
            emphasis=Mathf.Max(emphasis,ramp*release*(heavy?1:.76f));
            at+=beat.Recovery;
        }
        for(int i=1;i<=3;i++)Step(form==1?AttackBeat.Sword(SwordStyle,i):AttackBeat.For(form,i),i==3);
        float takeoff=at+.41f;
        at=takeoff;
        for(int i=1;i<=3;i++)Step(AttackBeat.Air(form,i),i==3);
        float landing=at;
        at+=.56f;
        Step(AttackBeat.Counter(form),true);

        // Approach from the free shoulder. Cross the front between chains
        // to see the weapon from the opposite side on the aerial finisher.
        float run=Mathf.SmoothStep(0,1.52f,demo);
        float orbit=Mathf.SmoothStep(takeoff-.67f,takeoff+.31f,demo);
        float turn=Mathf.SmoothStep(landing-.21f,landing+.54f,demo);
        float settle=Mathf.SmoothStep(at,at+.69f,demo);
        float side=form==2?-1:1;
        angle=side*(.19f+.68f*run-1.60f*orbit+1.48f*turn-.54f*settle);
        shot=side*(run-2*orbit+2*turn)*(1-settle);
        accent=emphasis;
        return Mathf.Lerp(.88f,.24f,emphasis);
    }

    void FramePreview(float dt){
        float follow=1-Mathf.Exp(-dt*10);
        float tilt=cinematic?shot*(.026f+accent*.038f):0;
        cameraRoll=Mathf.Lerp(cameraRoll,tilt,follow);
        cameraSlide=Mathf.Lerp(cameraSlide,cinematic?shot*(form==1?.23f:.14f):0,follow);
        lens.Rotation=Vector3.Back*cameraRoll;
        lens.Position+=Vector3.Right*cameraSlide;
    }
}
