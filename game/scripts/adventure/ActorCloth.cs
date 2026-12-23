using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    // Closed-form damped spring. A held impact advances neither the breeze
    // nor the spring. There is no velocity division on the first preview pose.
    struct ClothSpring
    {
        Vector3 position, velocity;
        bool ready;

        public Vector3 Follow(Vector3 target,float dt,float decay,float frequency){
            if(!ready){
                position=target;
                ready=true;
            }
            var delta=position-target;
            float fall=Mathf.Exp(-decay*dt);
            float c=Mathf.Cos(frequency*dt)*fall;
            float s=Mathf.Sin(frequency*dt)*fall/frequency;
            position=target+delta*c+(velocity+decay*delta)*s;
            velocity=velocity*c-(decay*velocity+(decay*decay+frequency*frequency)*delta)*s;
            return position;
        }
    }

    readonly List<(ShaderMaterial Fabric,int Panel)> textiles=[];
    ClothSpring shoulderSpring, hemSpring;
    readonly ClothSpring[] sleeves=new ClothSpring[2];
    float clothPhase;
    bool clothReady;
    static readonly StringName ClothMotionKey="motion", ClothLeft="left_drive",
        ClothRight="right_drive", ClothHips="hips", LeftHeel="left_heel", RightHeel="right_heel";

    ShaderMaterial Silk(Color tint,int panel){
        var dye=Dye(tint);
        dye.SetShaderParameter("panel",panel);
        if(panel!=5){
            textiles.Add((dye,panel));
            // Streamers ride the original pivots even on a skinned actor.
            dye.SetShaderParameter("skeletal",useSkeleton && panel is not (11 or 12));
        }
        return dye;
    }

    void ClothMotion(float dt,float speed,float dash,float landing){
        if(textiles.Count==0||clothReady&&dt<=0)return;
        clothReady=true;
        var upper=Rig.UpperBodyPivot.Transform;
        // Follow the torso separately from the loose edge. A short slash
        // first pulls the panel taut, then rolls out to the hem in recovery.
        var anchor=new Vector3(Rig.UpperBodyPivot.Rotation.Y,upper.Origin.Y,upper.Origin.Z);
        var lag=shoulderSpring.Follow(anchor,dt,14,17)-anchor;
        float drive=speed+.68f*dash;
        float drop=Mathf.Clamp(-VerticalSpeed*.09f,-.55f,1)*air;
        var target=new Vector3(
            -.79f*travel.X*drive+.63f*turn+.71f*lag.X,
            .25f*drive+.78f*landing+.41f*drop+.47f*Mathf.Abs(lag.X)+1.35f*lag.Y,
            -.79f*travel.Z*drive+.42f*dash+.53f*Mathf.Abs(lag.X)+2.3f*lag.Z);
        var breeze=hemSpring.Follow(target,dt,8,13).LimitLength(1.72f);
        clothPhase=Mathf.PosMod(clothPhase+dt*(3.1f+3.4f*drive),Mathf.Tau*4);
        var motionData=new Vector4(breeze.X,breeze.Y,breeze.Z,clothPhase);

        // The GPU receives root-space positions for a weighted mesh, and
        // torso-space positions for the rigid-joint fallback.
        var toPanel=useSkeleton?Transform3D.Identity:upper.AffineInverse();
        Vector4 Knee(int i){
            var p=toPanel*knees[i].Position;
            float lift=(knees[i].Position.Y-thighs[i].Position.Y)/thighs[i].Scale.Y+.43f;
            return new(p.X,p.Y,p.Z,Ramp(lift,.018f,.32f));
        }
        Vector4 Cuff(int i){
            var arm=i==0?Rig.LeftArmPivot:Rig.RightArmPivot;
            var elbow=upper*arm.Transform*elbows[i].Transform;
            var wrist=elbow*new Vector3(0,-.21f,-.09f);
            var offset=(sleeves[i].Follow(wrist,dt,17,24)-wrist).LimitLength(.32f);
            float bend=elbows[i].Quaternion.GetAngle();
            return new(offset.X,offset.Y,offset.Z,Ramp(bend,.21f,1.89f));
        }
        var left=Knee(0);
        var right=Knee(1);
        var hip=toPanel*((thighs[0].Position+thighs[1].Position)*.5f);
        var hips=new Vector4(hip.X,hip.Y,hip.Z,HipWidth);
        var leftArm=Cuff(0);
        var rightArm=Cuff(1);
        foreach(var (fabric,panel) in textiles){
            fabric.SetShaderParameter(ClothMotionKey,motionData);
            if(panel is 4 or 10){
                fabric.SetShaderParameter(ClothLeft,leftArm);
                fabric.SetShaderParameter(ClothRight,rightArm);
            }else if(panel is 1 or 3 or 6 or 7 or 8 or 13 or 14){
                fabric.SetShaderParameter(ClothLeft,left);
                fabric.SetShaderParameter(ClothRight,right);
                if(panel is 1 or 3 or 7 or 8 or 14)fabric.SetShaderParameter(ClothHips,hips);
                if(panel==3 && useSkeleton){
                    fabric.SetShaderParameter(LeftHeel,feet[0].Position);
                    fabric.SetShaderParameter(RightHeel,feet[1].Position);
                }
            }
        }
    }
}
