using Godot;
using System;
using System.IO;
using System.Threading.Tasks;
namespace Adventure;

public partial class GroundedTouchdownCheck:Node3D
{
    public override async void _Ready()
    {
        int original=Engine.PhysicsTicksPerSecond;
        try
        {
            string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/grounded-touchdown-test"));
            if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Use isolated grounded-touchdown-test profile");
            await Actor.CheckGroundedTouchdowns(this);
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
        finally{Engine.PhysicsTicksPerSecond=original;}
    }
}

internal sealed partial class Actor
{
    enum TouchdownTrial { Drop, Hover, Guard, Attack, FastTravel, AirWalk, Wall }
    static void TouchdownNeed(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
    static Vector3[] TouchFeet(Actor a)=>[a.feet[0].Position,a.feet[1].Position];
    static float TouchStep(Actor a,Vector3[] prev)=>Mathf.Max(a.feet[0].Position.DistanceTo(prev[0]),
        a.feet[1].Position.DistanceTo(prev[1]));
    static float TouchAbove(Actor a,int leg)=>a.feet[leg].Position.Y-.12f*a.thighs[leg].Scale.Y;
    internal (bool Enabled,bool Active,int Support,float Left,float Right) TouchdownQa()=>
        (groundedTouchdownEnabled,groundedTouchdownActive,groundedTouchdownSupport,TouchAbove(this,0),TouchAbove(this,1));
    static void TouchJoints(Actor a)
    {
        for(int i=0;i<2;i++)
        {
            float scale=a.thighs[i].Scale.Y;
            var hip=a.thighs[i].Position;var knee=a.knees[i].Position;var foot=a.feet[i].Position;
            TouchdownNeed(float.IsFinite(hip.LengthSquared()+knee.LengthSquared()+foot.LengthSquared())&&
                Mathf.Abs(hip.DistanceTo(knee)-.43f*scale)<.002f&&Mathf.Abs(knee.DistanceTo(foot)-.292f*scale)<.002f,
                "Actual touchdown leg segment length");
            TouchdownNeed(a.bones.GetBoneGlobalPose(a.limbs[i].Thigh).Origin.DistanceTo(hip)<.005f&&
                a.bones.GetBoneGlobalPose(a.limbs[i].Shin).Origin.DistanceTo(knee)<.005f&&
                a.bones.GetBoneGlobalPose(a.limbs[i].Foot).Origin.DistanceTo(foot)<.005f,
                "Actual touchdown skin mismatch");
        }
    }

    static async Task CheckGroundedTouchdown(Node3D scene,int race,int fps,TouchdownTrial mode,Look look)
    {
        Engine.PhysicsTicksPerSecond=fps;
        float dt=1f/fps,time=0;
        var floor=new StaticBody3D{Position=new(0,-.25f,0),CollisionLayer=1,CollisionMask=0};
        floor.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(80,.5f,80)}});
        scene.AddChild(floor);
        var wall=new StaticBody3D{Position=new(1.2f,2,0),CollisionLayer=1,CollisionMask=0};
        wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(.4f,4,8)}});
        if(mode==TouchdownTrial.Wall)scene.AddChild(wall);
        else wall.Free();
        CharacterBody3D Body()
        {
            var b=new CharacterBody3D{Position=new(0,2,0),CollisionLayer=2,CollisionMask=1};
            b.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            scene.AddChild(b);return b;
        }
        var bo=Body();var bn=Body();
        var old=new Actor(bo,race,"Original touchdown",look:look);
        var next=new Actor(bn,race,"Actual floor catch",look:look);
        bool quiet=mode is TouchdownTrial.Drop or TouchdownTrial.Hover;
        bool guard=mode==TouchdownTrial.Guard;
        bool flight=mode is TouchdownTrial.Hover or TouchdownTrial.FastTravel;
        try
        {
            bool literal=OS.GetCmdlineUserArgs().Contains("grounded-touchdown");
            TouchdownNeed(old.groundedTouchdownEnabled==literal&&next.groundedTouchdownEnabled==literal,"Actual flag default");
            old.groundedTouchdownEnabled=false;next.groundedTouchdownEnabled=true;
            foreach(var a in new[]{old,next})
            {a.InAir=true;a.Flying=flight;a.FastTravel=mode==TouchdownTrial.FastTravel;}
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.PhysicsFrame);
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.PhysicsFrame);
            TouchdownNeed(old.useSkeleton&&next.useSkeleton&&old.bones.GetBoneCount()==next.bones.GetBoneCount(),"Actual native body rigs");
            void Equal()
            {
                TouchJoints(old);TouchJoints(next);
                TouchdownNeed(bo.Position.IsEqualApprox(bn.Position)&&bo.Velocity.IsEqualApprox(bn.Velocity)&&
                    bo.IsOnFloor()==bn.IsOnFloor()&&bo.IsOnWall()==bn.IsOnWall()&&old.InAir==next.InAir&&
                    old.Flying==next.Flying&&old.attackAge==next.attackAge&&old.attackBeat==next.attackBeat&&old.currentPose==next.currentPose&&
                    old.Rig.VisualRoot.Transform.IsEqualApprox(next.Rig.VisualRoot.Transform),
                    "Actual body position/velocity/floor or original animation/flight state changed");
                TouchdownNeed(old.Rig.UpperBodyPivot.Position.DistanceTo(next.Rig.UpperBodyPivot.Position)<.005f&&
                    old.Rig.UpperBodyPivot.Quaternion.AngleTo(next.Rig.UpperBodyPivot.Quaternion)<.005f&&
                    old.Rig.LeftArmPivot.Quaternion.AngleTo(next.Rig.LeftArmPivot.Quaternion)<.005f&&
                    old.Rig.RightArmPivot.Quaternion.AngleTo(next.Rig.RightArmPivot.Quaternion)<.005f&&
                    old.Rig.WeaponSocket.GlobalPosition.DistanceTo(next.Rig.WeaponSocket.GlobalPosition)<.005f&&
                    old.Rig.WeaponSocket.GlobalBasis.Orthonormalized().GetRotationQuaternion().AngleTo(
                       next.Rig.WeaponSocket.GlobalBasis.Orthonormalized().GetRotationQuaternion())<.005f,
                    "Actual original upper/weapon pose changed");
            }
            // Establish actual previously animated air pose, both physical
            // capsules are suspended above the real collider before descent.
            for(int i=0;i<fps;i++)
            {
                time+=dt;old.Pose(time,dt,false,guard);next.Pose(time,dt,false,guard);Equal();
                TouchdownNeed(!next.groundedTouchdownActive,"No physical floor before drop");
            }
            bool contact=false,startedAttack=false,wallHit=false;
            float elapsed=0,peakOld=0,peakNew=0,firstOld=0,firstNew=0,end=0,maxOld=0,maxNew=0;
            int support=-1,edges=0;string worst="";
            for(int k=1;k<=fps*3;k++)
            {
                await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.PhysicsFrame);
                if(mode==TouchdownTrial.Attack&&!startedAttack&&bo.Position.Y<.72f)
                {old.BeginStrike(3,aerial:true);next.BeginStrike(3,aerial:true);startedAttack=true;}
                var prevOld=TouchFeet(old);var prevNew=TouchFeet(next);
                bool wa=!bo.IsOnFloor(),wb=!bn.IsOnFloor();
                Vector3 motion=mode switch{
                    TouchdownTrial.FastTravel=>new(6,-4,0),
                    TouchdownTrial.AirWalk=>Vector3.Zero,
                    TouchdownTrial.Wall=>Vector3.Right*4,
                    _=>Vector3.Down*4};
                bo.Velocity=bn.Velocity=motion;bo.MoveAndSlide();bn.MoveAndSlide();
                bool fa=bo.IsOnFloor(),fb=bn.IsOnFloor();
                TouchdownNeed(fa==fb,"Native floor edge mismatch");
                wallHit|=bo.IsOnWall();
                time+=dt;
                void PoseBody(Actor a,CharacterBody3D b,bool prior,bool actual)
                {
                    // A wall/airwalk support flag may suppress InAir despite
                    // false physical floor. Test that the actual observer rejects it.
                    a.OnWall=mode==TouchdownTrial.Wall&&b.IsOnWall();
                    bool supported=mode==TouchdownTrial.AirWalk||a.OnWall;
                    a.InAir=!actual&&!supported;
                    if(actual)a.Flying=false;
                    a.VerticalSpeed=b.Velocity.Y;
                    var v=b.GetRealVelocity();a.LocalMotion=new(v.X,0,v.Z);
                    a.ObserveGroundedTouchdown(prior,actual,guard);
                    a.Pose(time,dt,a.LocalMotion.LengthSquared()>.03f,guard);
                }
                PoseBody(old,bo,wa,fa);PoseBody(next,bn,wb,fb);Equal();
                if(wa&&fa){edges++;contact=true;elapsed=0;
                    if(quiet)
                    {
                        TouchdownNeed(next.groundedTouchdownActive,"Actual real floor edge did not activate quiet catch: "+mode);
                        support=next.groundedTouchdownSupport;
                        float left=prevNew[0].Y,right=prevNew[1].Y;
                        TouchdownNeed(support==(left<=right?0:1),"Actual lower preceding sole not chosen");
                        firstOld=TouchAbove(old,support);firstNew=TouchAbove(next,support);
                        TouchdownNeed(firstNew<=.030f&&firstNew<firstOld-.015f,
                            $"Actual first support sole not caught: old/new {firstOld:F3}/{firstNew:F3}");
                    }
                }
                if(quiet&&contact)
                {
                    peakOld=Mathf.Max(peakOld,Mathf.Max(TouchAbove(old,0),TouchAbove(old,1)));
                    peakNew=Mathf.Max(peakNew,Mathf.Max(TouchAbove(next,0),TouchAbove(next,1)));
                    float o=TouchStep(old,prevOld),n=TouchStep(next,prevNew);
                    maxOld=Mathf.Max(maxOld,o);
                    if(n>maxNew){maxNew=n;int foot=next.feet[0].Position.DistanceTo(prevNew[0])>=next.feet[1].Position.DistanceTo(prevNew[1])?0:1;
                        worst=$"phase {elapsed:F3} leg={foot} before={prevNew[foot]} after={next.feet[foot].Position}";}
                    TouchdownNeed(Mathf.Min(TouchAbove(next,0),TouchAbove(next,1))>=-.006f,"Actual solved sole under ground");
                    if(elapsed>=.10f&&elapsed<=.17f)
                        TouchdownNeed(Mathf.Max(TouchAbove(next,0),TouchAbove(next,1))<=.03f,"Second actual sole did not catch in .10s");
                    if(elapsed>=.27f)end=Mathf.Max(end,TouchStep(next,TouchFeet(old)));
                    elapsed+=dt;
                    if(elapsed>.40f)break;
                }
                else
                    TouchdownNeed(!next.groundedTouchdownActive&&TouchStep(next,TouchFeet(old))<.005f,
                        "Non-quiet/false-floor/preceding pose changed: "+mode);
                if(mode==TouchdownTrial.AirWalk&&k>8)break;
                if(mode==TouchdownTrial.Wall&&wallHit&&k>fps/2)break;
                if(!quiet&&contact&&k>fps)break;
            }
            if(quiet)
                TouchdownNeed(edges==1&&support>=0&&maxNew<(fps==60?.15f:.22f)&&maxNew<=maxOld+.10f&&end<.005f&&
                    !next.groundedTouchdownActive,
                    $"Actual catch continuity: edges={edges} old/new maxstep={maxOld:F3}/{maxNew:F3} end={end:F3} {worst}");
            else if(mode==TouchdownTrial.AirWalk)TouchdownNeed(!contact,"False air-walk test contacted floor");
            else if(mode==TouchdownTrial.Wall)TouchdownNeed(wallHit&&!contact,"Actual physical wall but no floor required");
            else TouchdownNeed(contact,"Actual excluded physical floor edge not sampled");
            GD.Print($"GROUNDED TOUCHDOWN {race} {fps}Hz {mode} edges={edges} support={support} first old/new {firstOld:F3}/{firstNew:F3}m peak {peakOld:F3}/{peakNew:F3}m maxstep {maxOld:F3}/{maxNew:F3}m end={end:F3} {worst}");
        }
        finally
        {
            old.Root.QueueFree();next.Root.QueueFree();bo.QueueFree();bn.QueueFree();floor.QueueFree();
            if(GodotObject.IsInstanceValid(wall))wall.QueueFree();
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
        }
    }

    internal static async Task CheckGroundedTouchdowns(Node3D scene)
    {
        int cases=0;
        for(int race=1;race<=5;race++)
        foreach(int fps in new[]{30,60})
        {await CheckGroundedTouchdown(scene,race,fps,TouchdownTrial.Drop,Look.Default(race));cases++;}
        foreach(int fps in new[]{30,60})
        {await CheckGroundedTouchdown(scene,1,fps,TouchdownTrial.Hover,Look.Portrait(1,true).Style with{Build=Look.Lean});cases++;}
        foreach(var mode in new[]{TouchdownTrial.Guard,TouchdownTrial.Attack,TouchdownTrial.FastTravel,TouchdownTrial.AirWalk,TouchdownTrial.Wall})
        {await CheckGroundedTouchdown(scene,1,60,mode,Look.Default(1));cases++;}
        GD.Print($"GROUNDED TOUCHDOWN COMPLETE {cases} actual physical paired bodies, solved skin and false-floor controls");
    }
}
