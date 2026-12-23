using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Follow the same posed RightHand bone as the skinned fingers.
    // The classic model has no deform rig, so use its existing elbow/palm
    // transform. Neither mount replaces the gameplay WeaponSocket.
    internal Node3D MakeJackpotPalm()
    {
        if(useSkeleton)
        {
            var mount=new BoneAttachment3D{Name="JackpotPalm"};
            bones.AddChild(mount);
            mount.BoneIdx=limbs[1].Hand;
            mount.Transform=bones.GetBoneGlobalPose(limbs[1].Hand);
            return mount;
        }
        var classic=new Node3D{Name="JackpotPalm",
            Position=new(0,-.239f,-.105f),Rotation=new(.23f,.14f,-.10f)};
        elbows[1].AddChild(classic);
        return classic;
    }
}

internal sealed partial class ReleaseRegalia
{
    Node3D? jackpotPalm;
    MeshInstance3D? jackpotKnuckle;

    // Visual adaptation of Jackpot Knuckle: one connected-looking solid
    // gold four-slot fist implement, not a floating charm or a new form.
    // The full-attunement inset highlights are game-original polish.
    // Coordinates follow the in-game four actual right-hand knuckle roots.
    void JackpotKnuckleCanon()
    {
        jackpotPalm=actor.MakeJackpotPalm();
        var metal=new BenihimeSkin();
        var brass=new Color("b47b27");var lit=new Color("ecbd56");
        var glint=new Color("ffe2a0");var dark=new Color("735021");
        const int sides=12;
        for(int f=0;f<4;f++)
        {
            float y=-.021f+.004f*Mathf.Abs(f-1), z=-.052f+.035f*f;
            // Continuous beveled annular shell: outer edge, faces, inner
            // wall. Each loop surrounds an actual open hole (no cap).
            (float Y,float X,float Z,Color Tint)[] loops=
            [
                (-.021f,.022f,.0148f,lit),(-.016f,.029f,.0178f,brass),
                (.016f,.029f,.0178f,brass),(.021f,.022f,.0148f,glint),
                (.014f,.021f,.0125f,dark),(-.014f,.021f,.0125f,dark)
            ];
            Vector3 Point(int row,int i)
            {
                var p=loops[row];float a=Mathf.Tau*(i%sides)/sides;
                return new(.035f+p.X*Mathf.Cos(a),y+p.Y,z+p.Z*Mathf.Sin(a));
            }
            for(int row=0;row<loops.Length;row++)
            for(int i=0;i<sides;i++)
            {
                int next=(row+1)%loops.Length;
                // Broad satin panels and subtle dark bevels stay readable
                // with the existing unshaded vertex-color actor material.
                Color c=(row==1&&i is >=3 and <=8)?brass.Darkened(.18f):loops[row].Tint;
                metal.Quad(Point(row,i),Point(row,i+1),Point(next,i+1),Point(next,i),c);
            }
        }
        // Continuous dorsal spine joins the four finger rings outside the
        // open centers. The three short inset bars read as metal casting.
        metal.Bar(new(.061f,-.016f,-.063f),new(.061f,-.016f,.064f),.012f,.012f,brass);
        for(int i=0;i<3;i++)
        {
            float z=-.035f+.035f*i;
            metal.Bar(new(.071f,-.017f,z-.010f),new(.071f,-.017f,z+.010f),.006f,.006f,dark);
            if(Visual.Progress>=Journey.AttunementGoal)
                metal.Bar(new(.077f,-.018f,z-.008f),new(.077f,-.018f,z+.008f),.004f,.004f,glint);
        }
        jackpotKnuckle=metal.Mount(jackpotPalm,"Canon_JackpotKnuckle");
    }

    void ScaleJackpotKnuckle(float size)
    {
        if(GodotObject.IsInstanceValid(jackpotKnuckle))
            jackpotKnuckle!.Scale=Vector3.One*Mathf.Max(.001f,size);
    }

    void ClearJackpotKnuckle()
    {
        if(GodotObject.IsInstanceValid(jackpotPalm))
        {
            jackpotPalm!.Hide();jackpotPalm.QueueFree();
            jackpotPalm.GetParent()?.RemoveChild(jackpotPalm);
        }
        jackpotPalm=null;jackpotKnuckle=null;
    }
}
