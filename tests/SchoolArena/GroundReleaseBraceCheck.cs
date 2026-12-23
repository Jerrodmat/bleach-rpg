using Godot;
using System;
using System.IO;
namespace Adventure;

public partial class GroundReleaseBraceCheck:Node3D
{
    public override async void _Ready()
    {
        try
        {
            string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/ground-release-brace-test"));
            if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Use isolated ground-release-brace-test profile");
            await Actor.CheckGroundReleaseBraces(this);
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}

internal sealed partial class Actor
{
    enum BraceTrial { Ground, Strike, Run, Guard, Hover, Fold }
    static void BraceNeed(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
    static void BraceJoints(Actor a)
    {
        for(int i=0;i<2;i++)
        {
            float s=a.thighs[i].Scale.Y;
            var hip=a.thighs[i].Position;var knee=a.knees[i].Position;var foot=a.feet[i].Position;
            BraceNeed(float.IsFinite(hip.LengthSquared()+knee.LengthSquared()+foot.LengthSquared())&&
                Mathf.Abs(hip.DistanceTo(knee)-.43f*s)<.002f&&Mathf.Abs(knee.DistanceTo(foot)-.292f*s)<.002f,
                "Actual brace IK length or finite joint");
            BraceNeed(a.bones.GetBoneGlobalPose(a.limbs[i].Thigh).Origin.DistanceTo(hip)<.005f&&
                a.bones.GetBoneGlobalPose(a.limbs[i].Shin).Origin.DistanceTo(knee)<.005f&&
                a.bones.GetBoneGlobalPose(a.limbs[i].Foot).Origin.DistanceTo(foot)<.005f,
                "Actual skinned brace joint does not match solved pivot");
        }
        BraceNeed(a.bones.GetBoneGlobalPose(a.pelvis).Origin.DistanceTo(a.Rig.UpperBodyPivot.Position)<.005f,
            "Native pelvis lost original torso pivot");
    }
    static float BraceLegDelta(Actor a,Actor b)=>Mathf.Max(a.feet[0].Position.DistanceTo(b.feet[0].Position),
        a.feet[1].Position.DistanceTo(b.feet[1].Position));
    static float BraceSpan(Actor a)=>Mathf.Abs(a.feet[1].Position.X-a.feet[0].Position.X);

    static async Task CheckGroundReleaseBrace(Node3D scene,int race,string school,int fps,BraceTrial mode,Look look)
    {
        var old=new Actor(scene,race,"Legacy ground release",look:look);
        var next=new Actor(scene,race,"Brace ground release",look:look);
        const float epsilon=.005f;
        try
        {
            bool literal=OS.GetCmdlineUserArgs().Contains("ground-release-brace");
            BraceNeed(old.groundReleaseBraceEnabled==literal&&next.groundReleaseBraceEnabled==literal,"Actual literal default flag");
            old.groundReleaseBraceEnabled=false;next.groundReleaseBraceEnabled=true;
            int index=Array.FindIndex(SchoolCatalog.Routes[race],x=>x.Name==school);
            BraceNeed(index>=0,"Actual catalog school missing: "+school);
            var route=SchoolCatalog.Routes[race][index];
            var visual=new ReleaseVisual(race,route.Motif,route.Pattern,0,index,Bankai:race==1,Vollstandig:race==2,
                Segunda:race==5&&school=="Black Antlers",Progress:race is 3 or 4?5:0);
            bool moving=mode==BraceTrial.Run,guarding=mode==BraceTrial.Guard,hover=mode==BraceTrial.Hover;
            foreach(var a in new[]{old,next})
            {
                a.Root.Position=Vector3.Up*(hover?8:0);
                a.InAir=a.Flying=hover;
                a.LocalMotion=moving?Vector3.Forward*6.4f:Vector3.Zero;
            }
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            BraceNeed(old.useSkeleton&&next.useSkeleton&&old.bones.GetBoneCount()==next.bones.GetBoneCount(),"Actual matching native skin");
            int count=old.bones.GetBoneCount();
            float dt=1f/fps,time=0;
            for(int k=0;k<fps;k++)
            {
                time+=dt;old.Pose(time,dt,moving,guarding);next.Pose(time,dt,moving,guarding);
            }
            old.WearRelease(visual,mode==BraceTrial.Fold?3:0);
            next.WearRelease(visual,mode==BraceTrial.Fold?3:0);
            if(mode==BraceTrial.Fold){old.RegaliaFx!.Fold();next.RegaliaFx!.Fold();}
            bool started=false,contact=false;
            float hipGain=0,spanGain=0,maxCorrectionError=0,finish=0,maxFrame=0;
            var lift=new float[2];var prev=new[]{next.feet[0].Position,next.feet[1].Position};
            for(int k=1;k<=Mathf.CeilToInt(1.2f*fps);k++)
            {
                float age=k*dt;time+=dt;
                old.AdvanceRelease(dt);next.AdvanceRelease(dt);
                if(mode==BraceTrial.Strike&&!started&&age>=.12f)
                {old.BeginStrike(1);next.BeginStrike(1);started=true;}
                old.Pose(time,dt,moving,guarding);next.Pose(time,dt,moving,guarding);
                BraceJoints(old);BraceJoints(next);
                BraceNeed(old.Root.Position==next.Root.Position&&old.Rig.VisualRoot.Position==next.Rig.VisualRoot.Position&&
                    old.bones.GetBoneCount()==count&&next.bones.GetBoneCount()==count&&
                    old.attackAge==next.attackAge&&old.attackBeat==next.attackBeat&&old.StrikeStep==next.StrikeStep&&old.defense==next.defense,
                    "Actual movement, rig ownership, or authored clock changed");
                BraceNeed(old.Rig.UpperBodyPivot.Position.DistanceTo(next.Rig.UpperBodyPivot.Position)<epsilon&&
                    old.Rig.UpperBodyPivot.Quaternion.AngleTo(next.Rig.UpperBodyPivot.Quaternion)<.005f&&
                    old.Rig.RightArmPivot.Quaternion.AngleTo(next.Rig.RightArmPivot.Quaternion)<.005f&&
                    old.Rig.LeftArmPivot.Quaternion.AngleTo(next.Rig.LeftArmPivot.Quaternion)<.005f&&
                    old.Rig.WeaponSocket.GlobalPosition.DistanceTo(next.Rig.WeaponSocket.GlobalPosition)<epsilon&&
                    old.Rig.WeaponSocket.GlobalBasis.Orthonormalized().GetRotationQuaternion().AngleTo(
                        next.Rig.WeaponSocket.GlobalBasis.Orthonormalized().GetRotationQuaternion())<.005f,
                    "Original upper performance or weapon socket altered");
                if(old.RegaliaFx is {} a&&next.RegaliaFx is {} b)
                    BraceNeed(a.Stage==b.Stage&&a.Visual==b.Visual&&a.Gather==b.Gather&&a.Spread==b.Spread&&a.RevealAge==b.RevealAge,
                        "Actual existing release stage/timing changed");
                else BraceNeed(old.RegaliaFx==null&&next.RegaliaFx==null,"Fold retirement mismatched");
                float delta=BraceLegDelta(old,next);
                float gap=old.thighs[0].Position.Y-next.thighs[0].Position.Y;
                if(mode==BraceTrial.Ground)
                {
                    float oldOffset=old.Rig.UpperBodyPivot.Position.Y-old.thighs[0].Position.Y;
                    float nextOffset=next.Rig.UpperBodyPivot.Position.Y-next.thighs[0].Position.Y;
                    hipGain=Mathf.Max(hipGain,gap);
                    maxCorrectionError=Mathf.Max(maxCorrectionError,Mathf.Abs((nextOffset-oldOffset)-gap));
                    if(age>.25f&&age<.53f)spanGain=Mathf.Max(spanGain,BraceSpan(next)-BraceSpan(old));
                    for(int i=0;i<2;i++)
                    {
                        float sole=.12f*next.thighs[i].Scale.Y;
                        float foot=next.feet[i].Position.Y-sole;
                        BraceNeed(foot>-.008f,"Actual sole tunnels below fitted floor");
                        lift[i]=Mathf.Max(lift[i],foot);
                        maxFrame=Mathf.Max(maxFrame,next.feet[i].Position.DistanceTo(prev[i]));
                        prev[i]=next.feet[i].Position;
                    }
                    float l=next.feet[0].Position.Y-.12f*next.thighs[0].Scale.Y;
                    float r=next.feet[1].Position.Y-.12f*next.thighs[1].Scale.Y;
                    BraceNeed(Mathf.Min(l,r)<.015f,"Both soles leave the floor together during quiet brace");
                    if(age>.88f)finish=Mathf.Max(finish,delta);
                }
                else if(mode==BraceTrial.Strike&&started)
                {
                    if(!contact&&old.attackAge>=old.attackBeat.Contact)
                    {
                        contact=true;
                        BraceNeed(delta<epsilon&&Mathf.Abs(gap)<epsilon,"Actual authored strike contact altered");
                    }
                }
                else if(mode!=BraceTrial.Strike)
                    BraceNeed(delta<epsilon&&Mathf.Abs(gap)<epsilon,"Non-ground-still behavior changed: "+mode);
            }
            if(mode==BraceTrial.Ground)
            {
                BraceNeed(hipGain>.085f&&maxCorrectionError<.002f&&spanGain>.105f&&
                    lift[0]>.025f&&lift[1]>.025f&&maxFrame<.14f&&finish<epsilon,
                    $"Ground brace not materially coherent: drop={hipGain:F3} spread={spanGain:F3} lift={lift[0]:F3}/{lift[1]:F3} step={maxFrame:F3} end={finish:F3}");
            }
            BraceNeed(mode!=BraceTrial.Strike||contact,"Authored real strike contact not sampled");
            GD.Print($"GROUND RELEASE BRACE route={race} {school} {fps}Hz mode={mode} female={look.Female} build={look.Build} hip={hipGain:F3}m spread={spanGain:F3}m lifts={lift[0]:F3}/{lift[1]:F3} step={maxFrame:F3} end={finish:F3} contact={contact}");
        }
        finally{old.ClearRelease();next.ClearRelease();old.Root.QueueFree();next.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);}
    }

    internal static async Task CheckGroundReleaseBraces(Node3D scene)
    {
        string[] schools=["Night Arc","Silver Kite","Caustic Coil","Giant Cuff","Black Antlers"];
        int cases=0;
        for(int race=1;race<=5;race++)
        foreach(int fps in new[]{30,60})
        {
            await CheckGroundReleaseBrace(scene,race,schools[race-1],fps,BraceTrial.Ground,Look.Default(race));cases++;
        }
        await CheckGroundReleaseBrace(scene,1,"Winter Veil",60,BraceTrial.Ground,
            Look.Portrait(1,true).Style with{Build=Look.Lean});cases++;
        await CheckGroundReleaseBrace(scene,5,"Blue Prowler",60,BraceTrial.Ground,
            Look.Portrait(5,true).Style with{Build=Look.Broad});cases++;
        foreach(var mode in new[]{BraceTrial.Strike,BraceTrial.Run,BraceTrial.Guard,BraceTrial.Hover,BraceTrial.Fold})
        {
            await CheckGroundReleaseBrace(scene,1,schools[0],60,mode,Look.Default(1));cases++;
        }
        GD.Print($"GROUND RELEASE BRACE COMPLETE {cases} actual native paired poses; all five factions, 30/60Hz, female lean/broad, strike/run/guard/hover/fold controls. No rendered pixels asserted.");
    }
}
