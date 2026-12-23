using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    // The same link pattern runs from the old locket to the fighting cuffs.
    // These meshes are fitted and bound with the tunic and sleeves.
    void Heirloom(int detail,Material trim,Material gold,Material glow,Mesh gem)
    {
        var upper=Rig.UpperBodyPivot;
        var link=new TorusMesh{InnerRadius=.013f,OuterRadius=.022f,Rings=12,RingSegments=6};
        for(int k=-7;k<=7;k++){
            float t=k/7f;
            Part(upper,gold,link,new(.169f*t,.385f+.155f*t*t,-.237f+.063f*t*t),
                new(90,k%2*59,Mathf.RadToDeg(Mathf.Atan(1.84f*t)))).Scale=new(1.25f,1,1);
        }
        var charm=Part(upper,gold,new TorusMesh{InnerRadius=.057f,OuterRadius=.07f,Rings=24,RingSegments=8},
            new(0,.319f,-.233f),new(90,0,0));
        // Face the motifs out from the shirt, independent of the torus's plane.
        var at=charm.Position;
        if(detail==0){
            Part(upper,glow,gem,at,new(0,0,-34)).Scale=new(.51f,1,.77f);
            Part(upper,trim,gem,at,new(0,0,56)).Scale=new(.31f,.59f,.54f);
        }else if(detail==1){
            foreach(int s in new[]{-1,1})
                Part(upper,glow,new CylinderMesh{TopRadius=.031f,BottomRadius=.004f,Height=.04f},
                    at+Vector3.Up*(s*.02f),new(s<0?180:0,0,0));
        }else if(detail==2){
            for(int i=0;i<4;i++)
                Part(upper,glow,gem,at,new(0,0,45*i)).Scale=new(.27f,1,.41f);
        }else{
            Part(upper,glow,new TorusMesh{InnerRadius=.016f,OuterRadius=.024f},at+Vector3.Up*.014f,new(90,0,0));
            Part(upper,trim,new BoxMesh{Size=new(.068f,.049f,.025f)},at-Vector3.Up*.017f);
            Part(upper,glow,gem,at+new Vector3(0,-.017f,-.014f)).Scale=Vector3.One*.18f;
        }
        foreach(int s in new[]{-1,1}){
            var arm=s<0?Rig.LeftArmPivot:Rig.RightArmPivot;
            Part(arm,trim,Shape(new(-.36f,.092f,.094f),new(-.399f,.11f,.11f),
                new(-.498f,.082f,.083f)),default,new(22,0,0));
            for(int k=0;k<3;k++){
                float y=-.409f-.035f*k, r=.109f-.008f*k;
                Part(arm,k==1?glow:gold,Shape(new(y,r,r),new(y-.014f,r,r)),default,new(22,0,0));
            }
            Part(arm,gold,gem,new(.103f*s,-.397f,-.164f),new(22,90,0));
            Part(arm,glow,gem,new(.122f*s,-.397f,-.164f),new(22,90,0)).Scale=Vector3.One*.68f;
        }
    }

    void BrokenMask(int detail,Material bone,Material dark,Material glow,Mesh gem)
    {
        // A broken cheek plate follows the jaw, leaving the eyes and lips readable.
        var plate=Shape(new(.061f,0,0),new(.025f,.043f,.031f),
            new(-.026f,.057f,.035f),new(-.075f,.04f,.024f,-.039f,-.026f),
            new(-.112f,0,0,-.07f,-.068f));
        var spur=Shape(new(.262f,0,0,.134f,.117f),new(.135f,.031f,.034f,.036f,.072f),
            new(.035f,.051f,.058f),new(-.04f,0,0));
        for(int s=1;s>=(detail==3?-1:1);s-=2){
            var anchor=new Node3D{Position=new(.162f*s,-.027f,-.113f),Scale=new(s,1,1)};
            head.AddChild(anchor);
            Part(anchor,bone,plate,default);
            Part(anchor,dark,gem,new(.006f,-.02f,-.034f),new(0,-28,35)).Scale=new(.42f,.56f,.4f);
            Part(anchor,glow,gem,new(.01f,-.018f,-.045f),new(0,-28,35)).Scale=new(.19f,.38f,.19f);
            if(detail is 1 or 3){
                Part(anchor,bone,spur,new(.029f,.018f,-.002f),new(detail==1?-19:19,0,detail==1?5:-27))
                    .Scale=detail==1?new(1.1f,1.5f,1.12f):Vector3.One;
            }else{
                for(int k=0;k<(detail==0?2:3);k++)
                    Part(anchor,bone,spur,new(.024f-.029f*k,-.025f-.019f*k,-.016f-.021f*k),
                        new(175,0,detail==0?-18:57)).Scale=new(.55f,(detail==0?.72f:.48f)-.11f*k,.64f);
            }
        }
    }
}
