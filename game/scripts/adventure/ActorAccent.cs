using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    // The eyes and mouth lead. The head follows them a beat later, so the
    // character can settle into a look without moving the whole torso.
    Vector3 chin;
    void ActWithFace(float dt){
        float pain=painAmount, effort=voiceAmount*(1-pain);
        float focus=focusAmount*(1-pain-effort);
        float smile=smileAmount*Mathf.Max(0,1-pain-effort-focus)*(1-wind);
        float nod=race switch{1=>-.056f,2=>-.025f,3=>-.113f,4=>-.081f,5=>-.041f,_=>-.065f};
        float side=race is 2 or 4 or 5?-1:1;
        float recoil=impulse.Y<0?-1:1;
        var cue=new Vector3(
            nod*focus+(race==2?.027f:.082f)*effort+.069f*smile-.086f*pain,
            -.062f*side*smile+.116f*recoil*pain,
            side*(.035f*focus-.084f*smile)-.095f*recoil*pain);
        chin=chin.Lerp(cue,Ease(dt,pain>.2f?31:effort>.2f?24:15));
        head.Quaternion=(head.Quaternion*Quaternion.FromEuler(chin)).Normalized();
    }

    // In a wide swing the chin stays on the target while the shoulders
    // cross under it. Compensate in chest space, including the build scale.
    void SightLine(float blend,float pitch,float yaw,float bank){
        var upper=Rig.UpperBodyPivot;
        float dip=race switch{0=>-.073f,1=>-.042f,2=>.014f,4=>-.052f,5=>-.023f,_=>-.112f};
        if(AirStrike)dip-=StrikeStep==3?.22f:.073f;
        if(Skill==2&&race==2)dip=.39f;
        float tilt=Mathf.Clamp(.24f*bank,-.17f,.17f);
        var goal=Basis.FromEuler(new(dip+.11f*pitch,.12f*yaw,tilt));
        var local=upper.Basis.Inverse()*goal;
        var z=local.Z.Normalized();
        var x=local.Y.Cross(z).Normalized();
        var target=new Basis(x,z.Cross(x),z).GetRotationQuaternion();
        // Limit neck twist in spinning techniques.
        float angle=target.AngleTo(Quaternion.Identity);
        if(angle>1.22f)target=Quaternion.Identity.Slerp(target,1.22f/angle);
        float lockOn=defense==Defense.Evade?.32f:race==2?.93f:race==3?.58f:.76f;
        head.Quaternion=head.Quaternion.Slerp(target,blend*lockOn);
    }

    sealed class Talons
    {
        public Node3D Wrist=null!;
        public readonly Node3D[] Knuckle=new Node3D[3], Tip=new Node3D[3];
        public readonly List<Edge>[] Trails=[[],[],[]];
    }
    Talons[]? claws;

    // Open the claws before the shoulder commits. Each joint closes a
    // fraction later than the previous one, from index to outside finger.
    void Rake(float mix){
        if(claws==null)return;
        float contact=Skill>0?.087f:attackBeat.Contact;
        float offset=attackAge-contact;
        for(int i=0;i<2;i++){
            var paw=claws[i];
            float side=2*i-1;
            bool strike=BothClaws || i==LeadingHand;
            float weight=mix*(strike?1:.30f);
            float spread=weight*(1-Ramp(offset,-.021f,.069f));
            float curl=weight*Ramp(offset,-.033f,.067f);
            paw.Wrist.Rotation=new(.315f-.43f*spread+.37f*curl,
                side*(.065f+.28f*spread-.16f*curl),side*(.22f*curl-.085f*wind));
            for(int k=0;k<3;k++){
                int finger=k-1;
                float close=weight*Ramp(offset-.014f*finger*side,-.018f,.084f);
                paw.Knuckle[k].Rotation=new(.07f+.41f*close-.16f*spread,
                    -finger*(.158f+.21f*spread),finger*(.19f+.13f*spread));
                paw.Tip[k].Rotation=new(.17f+.49f*close-.08f*spread,0,0);
            }
        }
    }

    bool BothClaws=>Skill is 2 or 4 || StrikeStep==3;
    int LeadingHand=>!countering && StrikeStep==1 ? 0:1;
}
