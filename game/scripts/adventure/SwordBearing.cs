using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // The scabbard tracks the sash rather than the blade. The hand comes to
    // it using the same elbow solver as the lower grip on two-handed cuts.
    Node3D? saya;
    MeshInstance3D? liveBlade;
    float bladeLength=1, seated, quiet, gripBlend;
    bool hasFought;

    void FitSword(){
        var socket=Rig.WeaponSocket;
        foreach(var node in socket.GetChildren()){
            if(node is MeshInstance3D m && m.Visible && m.MaterialOverride==Rig.BladeMaterial){
                liveBlade=m;
                bladeLength=m.Scale.Y;
                break;
            }
        }
        if(liveBlade==null)return;

        // The wrap crosses the center of the palm through every wrist turn.
        wrist.Position=new(0,-.239f,-.105f);
        socket.Position=socket.Quaternion*(Vector3.Up*.07f*socket.Scale.Y);
        saya=new Node3D{Name="Scabbard"};
        Rig.VisualRoot.AddChild(saya);
        var lacquer=Dye(new("131729"));
        var metal=Dye(new("c99352"),kind:3);
        var braid=Dye(spiritColor.Darkened(.42f));
        var length=bladeLength*1.32f;
        Part(saya,lacquer,Shape(new(length,.026f,.041f,.096f),
            new(.87f*length,.032f,.043f,.061f),new(.49f*length,.037f,.045f,.013f),
            new(0,.041f,.054f)),default);
        Part(saya,metal,Shape(new(.024f,.044f,.057f),new(0,.044f,.057f)),default);
        Part(saya,metal,Shape(new(.041f,0,0),new(.031f,.029f,.042f),new(-.018f,.031f,.044f)),
            new(0,length,.096f));
        for(int i=0;i<4;i++){
            Part(saya,i==0?metal:braid,Shape(new(.014f,.043f,.056f),new(0,.043f,.056f)),
                new(0,.13f+i*.021f,0),new(0,0,i%2==0?-9:9));
        }
    }

    // Let a lone fighter show the equipped sword. After combat, gather it
    // with the free hand and return the point to the scabbard. The draw can
    // be interrupted immediately even by the fastest counter or air strike.
    void SwordRest(float dt,bool still,float mix){
        if(saya==null)return;
        quiet=still?quiet+dt:0;
        float pause=female?1.05f:1.28f;
        bool sheathe=hasFought && quiet>pause;
        // Finish drawing inside the existing anticipation window. Movement
        // alone affords a longer draw than an immediate counterattack.
        float speed=sheathe?1.23f:mix>0?15.5f:5.8f;
        seated=Mathf.MoveToward(seated,sheathe?1:0,speed*dt);
    }

    void CarrySword(float lag){
        if(saya==null||liveBlade==null)return;
        var socket=Rig.WeaponSocket;
        var body=Rig.UpperBodyPivot;
        var root=Rig.VisualRoot;
        // Sheath lives just outside the hip. Let its weight follow turns,
        // keeping the tip off the ground while the body folds into a cut.
        float seat=Ramp(seated,0,.78f);
        var mouth=body.ToGlobal(new(-.306f,.121f,-.135f));
        float bearing=body.Rotation.Y*.28f+.14f*lag-.21f;
        var axis=(root.GlobalBasis*new Vector3(bearing,-.26f+.15f*wind,1)).Normalized();
        saya.GlobalPosition=mouth;
        saya.Quaternion=new Quaternion(Vector3.Up,(root.GlobalBasis.Inverse()*axis).Normalized());
        if(seat>.0001f){
            var reach=mouth-axis*(.138f+.16f*(1-Ramp(seated,.55f,1)));
            reach+=root.GlobalBasis*new Vector3(.22f,.052f,-.072f)*(1-Ramp(seated,.38f,.98f));
            AimPalm(1,reach,seat);
            var local=(elbows[1].GlobalBasis.Inverse()*axis).Normalized();
            var toBelt=new Quaternion(Vector3.Up,local)*socket.Quaternion.Inverse();
            wrist.Quaternion=wrist.Quaternion.Slerp(toBelt,seat);
            // Withdraw the visible section from the point inward, so no
            // hidden length ever pokes through the scabbard on a turn.
            float join=Ramp(seat,.4f,1);
            var collar=socket.ToGlobal(new(0,.128f,0));
            var insertion=collar.Lerp(mouth,1-Ramp(seated,.57f,1));
            saya.GlobalPosition=mouth.Lerp(insertion,join);
            float length=collar.DistanceTo(mouth)/Mathf.Max(.01f,socket.GlobalBasis.Y.Length());
            float exposed=Mathf.Lerp(bladeLength,.128f+length*(1-Ramp(seated,.57f,1))/1.43f,join);
            liveBlade.Scale=new(liveBlade.Scale.X,exposed,liveBlade.Scale.Z);
            liveBlade.Visible=seated<.994f||seat<.995f;
            gripBlend=Mathf.Max(gripBlend,seat);
            AimPalm(0,saya.ToGlobal(new(0,.074f,0)),seat);
        }else{
            liveBlade.Scale=new(liveBlade.Scale.X,bladeLength,liveBlade.Scale.Z);
            liveBlade.Visible=true;
        }
    }

    // Each style has a different center of balance. A slight counterturn
    // of the free shoulder keeps the body readable in a three-quarter view.
    Stance SwordStance(float time){
        var stance=Stances[1];
        float weight=Mathf.Sin(time*1.7f);
        float gather=Ramp(seated,.03f,.48f)*(1-Ramp(seated,.69f,1));
        return stance with {
            Yaw=(female?.39f:.245f)+.023f*weight-.45f*seated-.16f*gather,
            Split=(SwordStyle>=3?1:-1)*(female?.119f:.168f),
            Lean=(female?-.07f:-.027f)+.012f*weight-.065f*gather,
            Shift=female?.045f:.027f,
            SwordArm=female?new(-.34f,-.17f,.44f):new(-.25f,-.04f,.36f),
            FreeArm=female?new(-.52f,-.18f,-.29f):new(-.31f,-.11f,-.23f),
            Elbows=female?new(.41f,.86f):new(.28f,.35f)
        };
    }
}
