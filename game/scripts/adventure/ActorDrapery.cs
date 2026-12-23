using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // The character's existing pivots carry the scarf and tails through
    // the large arc. Each panel gets a continuous weave from knot to tip
    // so a second, smaller wave can travel down the free part of the cloth.
    void HangingCloth(int outfit,Material coat,Material trim){
        var baseColor=((ShaderMaterial)coat).GetShaderParameter("pigment").AsColor();
        var accent=((ShaderMaterial)trim).GetShaderParameter("pigment").AsColor();
        if(ribbons[0].Visible){
            // The rolled knot covers both cloth roots as they pivot. Its
            // lower fold sits underneath the first moving row of the scarf.
            Part(Rig.UpperBodyPivot,trim,Shape(new(.062f,.034f,.027f),
                new(.042f,.076f,.052f),new(.018f,.078f,.059f),
                new(-.008f,.061f,.05f),new(-.045f,.074f,.047f),
                new(-.062f,.026f,.021f)),new(-.103f,.64f,.147f),new(-6,14,-17));
        }
        ShaderMaterial? skirt=null,cordDye=null;
        for(int i=0;i<2;i++){
            int s=i*2-1;
            if(ribbons[i] is MeshInstance3D {Visible:true} strip){
                var paint=Silk(((ShaderMaterial)strip.MaterialOverride).GetShaderParameter("pigment").AsColor(),11);
                paint.SetShaderParameter("piping",i==0?baseColor:accent);
                strip.MaterialOverride=paint;
                // Fold the top into the back of the collar, roll the outer
                // edge and cut the ends on different diagonals.
                strip.Position=new(-.103f+.032f*s,.635f,.142f);
                strip.Mesh=ClothGrid(10,34,(u,t)=>{
                    float w=2*u-1;
                    float open=Mathf.SmoothStep(0,.25f,t);
                    float billow=Mathf.Sin(t*Mathf.Pi);
                    float breadth=(.044f+.04f*open)*(1-.31f*t*t);
                    float flare=Mathf.Sin(5.4f*t+.38f*s);
                    float twist=.51f*flare+.41f*t;
                    float crease=.017f*Mathf.Cos(6.28f*u+3.7f*t);
                    float tip=.084f*w*s+.052f*(1-Mathf.Abs(w));
                    return new Vector3(-.09f*billow+.11f*s*t+w*breadth*Mathf.Cos(twist),
                        -.95f*t+tip*t*t*t,.03f+.28f*t+.082f*billow+w*breadth*Mathf.Sin(twist)+crease);
                },s);
                strip.CustomAabb=new(new(-1,-1.35f,-.55f),new(2,2,2));
            }
            if(tails[i] is not MeshInstance3D {Visible:true} hanging)continue;
            bool carved=outfit==9;
            if(skirt==null){
                skirt=Silk(baseColor,12);
                skirt.SetShaderParameter("piping",accent);
                cordDye=Silk(accent,11);
                cordDye.SetShaderParameter("piping",baseColor);
            }
            hanging.MaterialOverride=skirt;
            hanging.Mesh=ClothGrid(18,32,(u,t)=>{
                float w=2*u-1;
                float belly=Mathf.Sin(Mathf.Pi*t);
                float seam=.021f*Mathf.Sin(9.9f*u+1.4f*t);
                float crest=.038f*belly*Mathf.Cos(4.8f*u-1.2f*t);
                float width=.13f+.065f*belly-(carved?.067f:.02f)*t;
                float slit=carved?.18f*Mathf.Abs(w-.32f):.087f*w+.023f*Mathf.Abs(w);
                return new Vector3(s*(w*width+(carved?.28f:.14f)*t),
                    -.83f*t+slit*t*t*t,.051f+.239f*t+.043f*belly-.063f*w+seam+crest);
            },s);
            hanging.CustomAabb=new(new(-1,-1.2f,-.6f),new(2,2,2));
            // The secondary streamer shares the anchor but has a shorter,
            // more tightly rolled tip and more give than the outer layer.
            var cord=hanging.GetChild<MeshInstance3D>(0);
            cord.MaterialOverride=cordDye;
            cord.Mesh=ClothGrid(6,24,(u,t)=>{
                float x=(u-.5f)*(.106f-.049f*t);
                return new Vector3(s*(x+.26f*t),-.91f*t+.102f*x*t,
                    .053f+.39f*t+.054f*Mathf.Sin(t*4.4f)+x*(.7f-t));
            },s);
            cord.CustomAabb=hanging.CustomAabb;
        }
    }

    // Let the fabric flex under the shoulder caps without stretching the
    // enameled rim, bone spikes or the inset stones. The caps ride on the
    // clavicle and tip away from the neck as the arm comes overhead.
    readonly Node3D?[] caps=new Node3D?[2];
    Node3D ShoulderCap(int i){
        var arm=i==0?Rig.LeftArmPivot:Rig.RightArmPivot;
        var cap=new Node3D{Position=arm.Position,Scale=arm.Scale};
        Rig.UpperBodyPivot.AddChild(cap);
        caps[i]=cap;
        return cap;
    }

    bool platesReady;
    void UpdatePlates(float dt){
        // The chest can fold nearly horizontal on a dash. Combining that
        // rotation with the pivot's own backswing can carry its tip up
        // and over the head. Limit the rise in the character's frame
        // while leaving the shader free to ripple the edge past the arc.
        if(!beast&&(ribbons[0].Visible||tails[0].Visible)){
            var torso=Rig.UpperBodyPivot.Basis;
            var inverse=torso.Inverse();
            float speed=Mathf.Min(1,wind+.75f*rush);
            void LimitRise(Node3D pivot,int s,float length,float allowance){
                if(!pivot.Visible)return;
                var tip=pivot.Basis*new Vector3(.09f*s,-length+.091f*speed,.31f+.19f*speed);
                var direction=(torso*tip).Normalized();
                if(direction.Y<=allowance)return;
                var along=new Vector3(direction.X,0,direction.Z);
                float bend=Ramp(direction.Y,allowance,.95f);
                along=along.Lerp(new(.21f*s,0,1),.77f*bend);
                var target=along.Normalized()+Vector3.Up*(allowance+.11f*bend);
                var correction=new Quaternion(tip.Normalized(),(inverse*target).Normalized());
                pivot.Quaternion=(correction*pivot.Quaternion).Normalized();
            }
            for(int i=0;i<2;i++){
                LimitRise(ribbons[i],i*2-1,.95f,.082f);
                LimitRise(tails[i],i*2-1,.81f,.19f);
            }
        }
        if(caps[0]==null||dt<=0&&platesReady)return;
        for(int i=0;i<2;i++){
            if(caps[i] is not {} cap)continue;
            int s=2*i-1;
            var arm=i==0?Rig.LeftArmPivot:Rig.RightArmPivot;
            var down=arm.Quaternion*Vector3.Down;
            float lift=1+down.Y;
            float forward=-down.Z;
            float spread=s*down.X;
            var goal=Quaternion.FromEuler(new(.30f*forward,.28f*forward*s,-s*(.17f*lift+.11f*spread)));
            cap.Position=arm.Position+new Vector3(.021f*s*lift,.019f*lift,-.031f*forward);
            cap.Quaternion=platesReady?cap.Quaternion.Slerp(goal,Ease(dt,37)):goal;
        }
        platesReady=true;
    }
}
