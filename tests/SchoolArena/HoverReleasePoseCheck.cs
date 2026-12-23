using Godot;
using System;
using System.IO;
namespace Adventure;

public partial class HoverReleasePoseCheck : Node3D
{
    public override async void _Ready()
    {
        try
        {
            string sandbox=ProjectSettings.GlobalizePath("res://.godot/hover-release-pose-test");
            if(DisplayServer.GetName()!="headless" ||
                !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                    Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Use isolated hover release pose test profile.");
            await Actor.CheckHoverReleasePoses(this,OS.GetCmdlineUserArgs().Contains("--baseline"));
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

internal sealed partial class Actor
{
    enum HoverReleaseTest{Hover,Ground,Cruise,Climb,Fall,Guard,Strike}
    static void HoverNeed(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}

    static async Task CheckHoverPose(Node3D scene,int race,string schoolName,int fps,HoverReleaseTest mode,bool baseline)
    {
        var look=Look.Default(race);
        var live=new Actor(scene,race,"Release hover",look:look);
        var settled=new Actor(scene,race,"Settled release",look:look);
        float dt=1f/fps,now=0;
        try
        {
            int index=Array.FindIndex(SchoolCatalog.Routes[race],x=>x.Name==schoolName);
            HoverNeed(index>=0,"Missing real school: "+schoolName);
            var school=SchoolCatalog.Routes[race][index];
            var visual=new ReleaseVisual(race,school.Motif,school.Pattern,0,index,
                Bankai:race==1,Vollstandig:race==2,Segunda:race==5,Progress:race is 3 or 4?5:0);
            bool airMode=mode!=HoverReleaseTest.Ground;
            bool moving=mode==HoverReleaseTest.Cruise;
            bool guarding=mode==HoverReleaseTest.Guard;
            foreach(var a in new[]{live,settled})
            {
                a.Root.Position=Vector3.Up*(airMode?9:0);a.InAir=airMode;
                a.Flying=airMode&&mode!=HoverReleaseTest.Fall;
                a.LocalMotion=moving?Vector3.Forward*12:Vector3.Zero;
                a.VerticalSpeed=mode==HoverReleaseTest.Climb?6:mode==HoverReleaseTest.Fall?-5:0;
            }
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            for(int i=0;i<fps;i++)
            {
                now+=dt;live.Pose(now,dt,moving,guarding);settled.Pose(now,dt,moving,guarding);
            }
            HoverNeed(live.useSkeleton&&settled.useSkeleton&&live.bones.GetBoneCount()==settled.bones.GetBoneCount()&&
                (race==3?live.bones.GetBoneCount()==20&&live.claws is {Length:2}&&settled.claws is {Length:2}&&
                    live.claws.All(p=>GodotObject.IsInstanceValid(p.Wrist)&&p.Tip.All(t=>GodotObject.IsInstanceValid(t)))&&
                    settled.claws.All(p=>GodotObject.IsInstanceValid(p.Wrist)&&p.Tip.All(t=>GodotObject.IsInstanceValid(t))):
                    live.bones.GetBoneCount()>20),"Actual native animated skeleton/claw rig absent");
            int boneCount=live.bones.GetBoneCount();
            HoverNeed(!airMode||live.air>.999f,"Air pose did not settle");
            // Same school, equipped model, stage and motion. Only the actual
            // local activation timestamp differs. Old code can run this same
            // test with --baseline without any production helper dependency.
            settled.WearRelease(visual,3);
            live.WearRelease(visual,0);
            HoverNeed(live.RegaliaFx!.Stage==settled.RegaliaFx!.Stage&&live.RegaliaFx.Visual==visual,
                "Native release stage identity changed");
            if(mode==HoverReleaseTest.Strike)
            {
                live.BeginStrike(1,aerial:true);settled.BeginStrike(1,aerial:true);
            }
            float gatherAngle=0,spreadAngle=0,gatherPitch=0,gatherDrop=0,hipError=0,
                largest=0,previous=0,maxStep=0,last=0,contactGap=-1;
            bool sawGather=false,sawSpread=false;
            for(int k=1;k<=Mathf.CeilToInt(1.25f*fps);k++)
            {
                float t=k*dt;now+=dt;
                live.AdvanceRelease(dt);settled.AdvanceRelease(dt);
                live.Pose(now,dt,moving,guarding);settled.Pose(now,dt,moving,guarding);
                float right=live.Rig.RightArmPivot.Quaternion.AngleTo(settled.Rig.RightArmPivot.Quaternion);
                float left=live.Rig.LeftArmPivot.Quaternion.AngleTo(settled.Rig.LeftArmPivot.Quaternion);
                float delta=(right+left)*.5f;
                largest=Mathf.Max(largest,delta);maxStep=Mathf.Max(maxStep,Mathf.Abs(delta-previous));previous=delta;last=delta;
                float pitchDelta=live.Rig.UpperBodyPivot.Rotation.X-settled.Rig.UpperBodyPivot.Rotation.X;
                float hipDrop=settled.Rig.UpperBodyPivot.Position.Y-live.Rig.UpperBodyPivot.Position.Y;
                if(live.RegaliaFx.Gather>.75f)
                {
                    sawGather=true;gatherAngle=Mathf.Max(gatherAngle,delta);
                    gatherPitch=Mathf.Max(gatherPitch,pitchDelta);gatherDrop=Mathf.Max(gatherDrop,hipDrop);
                    if(mode==HoverReleaseTest.Hover)
                    {
                        float legDrop=settled.thighs[0].Position.Y-live.thighs[0].Position.Y;
                        hipError=Mathf.Max(hipError,Mathf.Abs(hipDrop-legDrop));
                    }
                }
                if(live.RegaliaFx.Spread>.75f)
                {
                    sawSpread=true;spreadAngle=Mathf.Max(spreadAngle,delta);
                }
                if(mode==HoverReleaseTest.Strike&&contactGap<0&&live.attackAge>=live.attackBeat.Contact)
                {
                    HoverNeed(live.attackBeat==settled.attackBeat&&live.attackAge==settled.attackAge,
                        "Authored attack clock or beat changed");
                    contactGap=live.Rig.WeaponSocket.GlobalPosition.DistanceTo(settled.Rig.WeaponSocket.GlobalPosition);
                    HoverNeed(delta<.035f&&contactGap<.025f,"Release stole the actual contact pose");
                }
                HoverNeed(live.Root.Position==settled.Root.Position&&live.Rig.VisualRoot.Position.IsEqualApprox(settled.Rig.VisualRoot.Position)&&
                    live.bones.GetBoneCount()==boneCount,"Release pose altered root movement or skeleton ownership");
            }
            HoverNeed(sawGather&&sawSpread,"Actual RegaliaFx gather/spread timing absent");
            if(mode==HoverReleaseTest.Hover)
            {
                if(baseline)HoverNeed(largest<.015f&&gatherDrop<.004f,"Legacy still-water defect no longer reproduced");
                else HoverNeed(gatherAngle>.28f&&spreadAngle>.24f&&gatherPitch>.075f&&gatherDrop>.045f&&hipError<.005f&&
                    maxStep<.65f&&last<.02f,"Hover reveal lacked coherent gather/extension/return");
            }
            else if(mode==HoverReleaseTest.Ground)
                HoverNeed(gatherAngle>.28f&&spreadAngle>.24f&&last<.02f,"Normal ground reveal was lost");
            else if(mode==HoverReleaseTest.Strike)
                HoverNeed(contactGap>=0&&contactGap<.025f,"Native attack contact not sampled");
            else HoverNeed(largest<.025f,"Non-hover action acquired release gesture: "+mode);
            GD.Print($"HOVER RELEASE {(baseline?"OLD":"NEW")} {race} {schoolName} {fps}Hz {mode}: gather={gatherAngle:F3} spread={spreadAngle:F3} pitch={gatherPitch:F3} drop={gatherDrop:F3}m hip={hipError:F3}m jump={maxStep:F3} end={last:F3} contact={contactGap:F3}");
        }
        finally{
            live.ClearRelease();settled.ClearRelease();live.Root.QueueFree();settled.Root.QueueFree();
        }
        await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
    }

    internal static async Task CheckHoverReleasePoses(Node3D scene,bool baseline)
    {
        string[] schools=["Night Arc","Silver Kite","Caustic Coil","Giant Cuff","Black Antlers"];
        int cases=0;
        for(int race=1;race<=5;race++)
        foreach(int fps in new[]{30,60})
        {
            await CheckHoverPose(scene,race,schools[race-1],fps,HoverReleaseTest.Hover,baseline);cases++;
        }
        foreach(var mode in new[]{HoverReleaseTest.Ground,HoverReleaseTest.Cruise,HoverReleaseTest.Climb,
            HoverReleaseTest.Fall,HoverReleaseTest.Guard,HoverReleaseTest.Strike})
        {
            // The strike can be compared at its real authored contact; its
            // later recovery is allowed to resume an ongoing local reveal.
            await CheckHoverPose(scene,1,schools[0],60,mode,baseline);cases++;
        }
        GD.Print($"HOVER RELEASE POSE CHECK {(baseline?"BASELINE":"POST")} COMPLETE {cases} actual paired release rigs");
    }
}
