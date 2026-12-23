using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Knuckle positions are relative to the grip, with the index next
    // to the guard. Rotate the digits around their own three joint centres.
    static readonly float[] Lengths=[.104f,.112f,.103f,.084f,.082f];
    static Vector3 Knuckle(int side,int finger){
        if(finger==4)return new(-side*.023f,.033f,-.047f);
        return new(side*.035f,-.021f+.004f*Mathf.Abs(finger-1),-.052f+.035f*finger);
    }
    static float JointOffset(int joint)=>joint==0?0:joint==1?.42f:.75f;
    void BindHand(Limb limb,string name,int side){
        float size=female?.93f:1;
        limb.Hand=Joint(name+"Hand",limb.Elbow,new(Basis.Identity.Scaled(new Vector3(1.1f,.88f,1)*size),new(0,-.239f,-.105f)));
        string[] digits=["Index","Middle","Ring","Little","Thumb"];
        for(int f=0;f<5;f++){
            int parent=limb.Hand;
            for(int j=0;j<3;j++){
                var point=j==0?Knuckle(side,f):Vector3.Down*(Lengths[f]*(JointOffset(j)-JointOffset(j-1)));
                parent=Joint(name+digits[f]+(j+1),parent,At(point));
                limb.Finger[f,j]=parent;
            }
        }
    }

    Color handTone;
    void SkinHand(Limb limb,int side){
        var palm=bones.GetBoneGlobalRest(limb.Hand);
        var flesh=school||race is 1 or 5?Dye(handTone,kind:2):Dye(new("1c2031"));
        var cuff=Dye(new Color(school?"fff9ee":"202130"));
        var hand=new Node3D{Transform=palm};
        Rig.VisualRoot.AddChild(hand);
        var baseMesh=Shape(new(.107f,.049f,.051f,.026f),new(.063f,.052f,.059f,.009f,.008f*side),
            new(.022f,.052f,.074f,0,.018f*side),new(-.012f,.037f,.077f,0,.027f*side),
            new(-.033f,.022f,.065f,0,.032f*side),new(-.038f,0,0,0,.032f*side));
        if(heroWardrobe6)baseMesh=(ArrayMesh)WardrobePalm(side);
        var pad=Part(hand,heroWardrobe6?WardrobePaint(flesh,6):flesh,baseMesh,default);
        BindSurface(pad,hand,p=>new(limb.Elbow,limb.Hand,1-Ramp(p.Y,.035f,.1f)));
        var wrap=Part(hand,cuff,Shape(new(.117f,.059f,.062f,.032f),new(.094f,.066f,.066f,.022f),
            new(.068f,.064f,.062f,.015f)),default);
        BindSurface(wrap,hand,p=>new(limb.Elbow,limb.Hand,.12f));
        var digitPaint=heroWardrobe6?WardrobePaint(flesh,4):flesh;
        for(int f=0;f<5;f++){
            float len=Lengths[f],r=f==4?.024f:f==3?.0165f:.0195f;
            var digitMesh=heroWardrobe6?WardrobeDigit(side,f,len,r):Profile(10,new(.018f,0,0),new(0,r,r),
                new(-.18f*len,r*.93f,r*.96f),new(-.38f*len,r*.88f,r*.88f),
                new(-.43f*len,r*.93f,r*.92f),new(-.55f*len,r*.79f,r*.82f),
                new(-.745f*len,r*.78f,r*.8f),new(-.91f*len,r*.69f,r*.72f),
                new(-len,0,0));
            var digit=Part(hand,digitPaint,digitMesh,Knuckle(side,f));
            BindSurface(digit,digit,p=>{
                float t=-p.Y/len;
                if(t<.22f)return new(limb.Hand,limb.Finger[f,0],Ramp(t,-.11f,.17f));
                if(t<.6f)return new(limb.Finger[f,0],limb.Finger[f,1],Ramp(t,.28f,.56f));
                return new(limb.Finger[f,1],limb.Finger[f,2],Ramp(t,.63f,.86f));
            });
        }
        hand.QueueFree();
    }

    void AnimateHand(Limb limb,int i,float dt){
        int s=i*2-1;
        bool casting=Skill!=0&&Swing>0;
        bool release=race==2&&i==0;
        bool openPalm=race switch{
            0=>i==1||Skill!=1,
            1=>i==0&&Skill==3,
            4=>Skill==1&&i==1||Skill is 2 or 4,
            5=>i==0&&Skill is 1 or 4,
            _=>false
        };
        bool twinLeft=i==0 && RegaliaFx?.TwinVisible==true && TwinBladeSocket!=null;
        bool pantera=race==5&&RegaliaFx?.PanteraClawsActive==true;
        bool wolfHeld=race==5&&RegaliaFx?.StarrkHeld==true;
        bool wolfNamed=wolfHeld&&WolfPairedCast;
        bool ginjoNamed=race==4&&i==1&&GinjoNamedCast;
        bool forniNamed=race==5&&i==0&&ForniNamedCast;
        float palm=casting&&openPalm&&!twinLeft&&!wolfNamed&&!ginjoNamed&&!forniNamed?currentMix:0;
        if(race==0 && i==1 && !casting && (countering || StrikeStep==3 && !AirStrike)){
            // Turn the closed guard into a heel-of-the-hand strike.
            float offset=attackAge-attackBeat.Contact;
            palm=currentMix*Ramp(offset,-.098f,-.022f)*(1-Ramp(offset,.046f,.15f));
        }
        float close=race switch{
            1=>i==1||twinLeft?1:gripBlend,
            2=>i==1?1:currentMix,
            4=>Mathf.Max(.73f,Mathf.Max(currentMix,block)),
            5=>i==1||RegaliaFx?.SantaTeresaVisible==true||wolfHeld?1:Mathf.Max(currentMix,block),
            _=>Mathf.Max(currentMix,block)
        };
        if(pantera)
        {
            // Existing contact drives the cosmetic claw flex rather than a
            // clenched, weapon-aligned sword hand. No other pose changes.
            float offset=attackAge-(casting?.095f:attackBeat.Contact);
            float spread=currentMix*(1-Ramp(offset,-.025f,.065f));
            close=Mathf.Clamp(.34f+.28f*currentMix-.28f*spread+.52f*block,0,1);
        }
        if(release){
            // Let the fingers leave the string ahead of the elbow's recoil.
            float loose=casting?Skill==1?.062f:Skill==2?.093f:0:attackBeat.Contact;
            close*=1-Ramp(attackAge,loose-.018f,loose+.038f);
        }
        if(ginjoNamed||forniNamed)close=1;
        close*=1-palm;
        limb.Grip=posed&&dt>0?Mathf.Lerp(limb.Grip,close,Ease(dt,35)):close;
        float curl=limb.Grip;
        var tilt=Quaternion.FromEuler(new(.23f+.09f*wind+.75f*palm,s*(.14f+.94f*palm),-s*.10f));
        if((race==1||race==5&&i==1&&!pantera)&&curl>.01f){
            var axis=twinLeft?TwinBladeSocket!.GlobalBasis.Y:Rig.WeaponSocket.GlobalBasis.Y;
            var local=elbows[i].GlobalBasis.Inverse()*axis.Normalized();
            if(local.Z>0)local=-local;
            tilt=tilt.Slerp(new Quaternion(Vector3.Forward,local.Normalized()),.64f*curl);
        }
        if(wolfNamed&&i==0&&currentMix>0)
        {
            var local=(elbows[i].GlobalBasis.Inverse()*StarrkAimDirection).Normalized();
            if(local.LengthSquared()>.01f)tilt=tilt.Slerp(new Quaternion(Vector3.Forward,local),currentMix);
        }
        bones.SetBonePoseRotation(limb.Hand,tilt);
        for(int f=0;f<5;f++){
            float relaxed=(.18f+.083f*f+.10f*wind)*(1-.91f*palm);
            float bend=Mathf.Lerp(relaxed,release&&f<2?.58f:1,curl);
            float spread=(1.5f-f)*(.054f+.088f*palm)*(1-curl);
            for(int j=0;j<3;j++){
                Vector3 angle=f==4
                    ?new(j==0?.66f-.29f*curl:-.23f*curl,0,s*(j==0?-.43f:1.04f)*bend)
                    :new(j==0?spread:0,0,-s*bend*(j==0?.78f:j==1?1.31f:.89f));
                bones.SetBonePoseRotation(limb.Finger[f,j],Quaternion.FromEuler(angle));
            }
        }
    }
}
