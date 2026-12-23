using Godot;
using System;
using System.IO;
using System.Linq;
namespace Adventure;

public partial class PrecisionPlantCheck:Node3D
{
    public override async void _Ready()
    {
        try
        {
            string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/precision-plant-test"));
            if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Use isolated precision-plant-test profile");
            await Actor.CheckPrecisionPlants(this);
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}

internal sealed partial class Actor
{
    enum PrecisionPlantTrial { ParryCounter, DirectCounter, Ordinary, Air, Evade }
    static void PrecisionNeed(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
    static float PrecisionDelta(Actor a,Actor b)=>Mathf.Max(a.feet[0].Position.DistanceTo(b.feet[0].Position),
        a.feet[1].Position.DistanceTo(b.feet[1].Position));
    static Vector3[] PrecisionFeet(Actor a)=>[a.feet[0].Position,a.feet[1].Position];
    static float PrecisionStep(Actor a,Vector3[] prev)=>Mathf.Max(a.feet[0].Position.DistanceTo(prev[0]),
        a.feet[1].Position.DistanceTo(prev[1]));

    static void PrecisionJoints(Actor a)
    {
        for(int i=0;i<2;i++)
        {
            float s=a.thighs[i].Scale.Y;
            var hip=a.thighs[i].Position;var knee=a.knees[i].Position;var foot=a.feet[i].Position;
            PrecisionNeed(float.IsFinite(hip.LengthSquared()+knee.LengthSquared()+foot.LengthSquared())&&
                Mathf.Abs(hip.DistanceTo(knee)-.43f*s)<.002f&&Mathf.Abs(knee.DistanceTo(foot)-.292f*s)<.002f,
                "Actual precision IK segment length");
            PrecisionNeed(a.bones.GetBoneGlobalPose(a.limbs[i].Thigh).Origin.DistanceTo(hip)<.005f&&
                a.bones.GetBoneGlobalPose(a.limbs[i].Shin).Origin.DistanceTo(knee)<.005f&&
                a.bones.GetBoneGlobalPose(a.limbs[i].Foot).Origin.DistanceTo(foot)<.005f,
                "Solved leg pivots must match actual skin");
        }
    }

    static async Task CheckPrecisionPlant(Node3D scene,int style,int fps,PrecisionPlantTrial mode,bool perfect,Look look,bool travel=false)
    {
        var old=new Actor(scene,1,"Original precision",look:look);
        var next=new Actor(scene,1,"Precision Plant",look:look);
        float dt=1f/fps,time=0;bool aerial=mode==PrecisionPlantTrial.Air;
        try
        {
            bool literal=OS.GetCmdlineUserArgs().Contains("precision-plant");
            PrecisionNeed(old.precisionPlantEnabled==literal&&next.precisionPlantEnabled==literal,
                "Actual literal feature default");
            old.precisionPlantEnabled=false;next.precisionPlantEnabled=true;
            foreach(var a in new[]{old,next}){a.SwordStyle=style;a.InAir=a.Flying=aerial;a.Root.Position=Vector3.Up*(aerial?8:0);}
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            PrecisionNeed(old.useSkeleton&&next.useSkeleton&&old.bones.GetBoneCount()==next.bones.GetBoneCount(),"Actual skin rig");
            int bonesCount=old.bones.GetBoneCount();
            void EqualAuthority()
            {
                PrecisionJoints(old);PrecisionJoints(next);
                PrecisionNeed(old.Root.Position==next.Root.Position&&old.Rig.VisualRoot.Position==next.Rig.VisualRoot.Position&&
                    old.attackAge==next.attackAge&&old.attackBeat==next.attackBeat&&old.currentPose==next.currentPose&&
                    old.currentMix==next.currentMix&&old.defense==next.defense&&old.defenseAge==next.defenseAge&&
                    old.bones.GetBoneCount()==bonesCount&&next.bones.GetBoneCount()==bonesCount,
                    "Actual motion/action beat, clip keys or clock changed");
                PrecisionNeed(old.Rig.UpperBodyPivot.Position.DistanceTo(next.Rig.UpperBodyPivot.Position)<.005f&&
                    old.Rig.UpperBodyPivot.Quaternion.AngleTo(next.Rig.UpperBodyPivot.Quaternion)<.005f&&
                    old.Rig.RightArmPivot.Quaternion.AngleTo(next.Rig.RightArmPivot.Quaternion)<.005f&&
                    old.Rig.LeftArmPivot.Quaternion.AngleTo(next.Rig.LeftArmPivot.Quaternion)<.005f&&
                    old.Rig.WeaponSocket.GlobalPosition.DistanceTo(next.Rig.WeaponSocket.GlobalPosition)<.005f&&
                    old.Rig.WeaponSocket.GlobalBasis.Orthonormalized().GetRotationQuaternion().AngleTo(
                        next.Rig.WeaponSocket.GlobalBasis.Orthonormalized().GetRotationQuaternion())<.005f,
                    "Actual original weapon/upper pose altered");
            }
            void Step(Vector3 motion=default)
            {
                time+=dt;
                foreach(var a in new[]{old,next})
                {a.Root.Position+=motion;a.LocalMotion=motion/dt;a.Pose(time,dt,motion.LengthSquared()>.000001f);}
                EqualAuthority();
            }
            for(int k=0;k<fps;k++)Step();
            float parry=0,riposte=0,contactSpan=0,firstOld=0,firstNew=0,maxStep=0,finish=0;
            bool hit=false;
            int front=-1;
            float baselineMax=0;
            string worst="";
            void RecordStep(string phase,Vector3[] oldBefore,Vector3[] nextBefore)
            {
                float oldStep=PrecisionStep(old,oldBefore);
                baselineMax=Mathf.Max(baselineMax,oldStep);
                float left=next.feet[0].Position.DistanceTo(nextBefore[0]);
                float right=next.feet[1].Position.DistanceTo(nextBefore[1]);
                int foot=left>=right?0:1;
                float step=Mathf.Max(left,right);
                if(step<=maxStep)return;
                maxStep=step;
                var timing=next.strikeTiming; // diagnostic copy, no game state write
                float sampled=phase=="riposte"?timing.Sample(next.attackBeat,next.attackAge,dt,
                    next.hitStop>0,next.countering||next.StrikeStep==3,next.race==2):next.defenseAge;
                worst=$"{phase} sim={next.attackAge:F4} sample={sampled:F4} guard={next.defenseAge:F4} " +
                    $"foot={foot} front={front} oldStep={oldStep:F3} newStep={step:F3} " +
                    $"before={nextBefore[foot]} after={next.feet[foot].Position}";
            }
            if(mode==PrecisionPlantTrial.ParryCounter)
            {
                var o=PrecisionFeet(old);var n=PrecisionFeet(next);
                old.Parry(perfect);next.Parry(perfect);
                PrecisionNeed(next.precisionPlantActive&&next.precisionPlantFeet[0]==n[0]&&next.precisionPlantFeet[1]==n[1],
                    "Actual prior solved parry feet not captured");
                front=next.precisionPlantFront;
                for(int k=1;k<=Mathf.CeilToInt(.12f/dt);k++)
                {
                    var prior=PrecisionFeet(next);var oldPrior=PrecisionFeet(old);Step();
                    if(k==1){firstOld=PrecisionStep(old,o);firstNew=PrecisionStep(next,n);}
                    parry=Mathf.Max(parry,PrecisionDelta(old,next));RecordStep("parry",oldPrior,prior);
                }
                PrecisionNeed(parry>.07f&&firstNew<.16f&&firstNew<=firstOld+.045f,
                    $"Parry catch material/first-frame continuity: change={parry:F3} old/new {firstOld:F3}/{firstNew:F3}");
            }
            if(mode==PrecisionPlantTrial.Evade)
            {
                for(int k=1;k<=Mathf.CeilToInt(.38f/dt);k++)
                {
                    old.Dashing=next.Dashing=k*dt<Footwork.Duration;
                    Step(old.Dashing?Vector3.Right*15*dt:Vector3.Zero);
                    PrecisionNeed(!next.precisionPlantActive&&PrecisionDelta(old,next)<.005f,"Normal evade gained precision pose");
                }
            }
            else
            {
                var prior=PrecisionFeet(next);
                bool counter=mode!=PrecisionPlantTrial.Ordinary;
                old.BeginStrike(1,aerial:aerial,counter:counter);next.BeginStrike(1,aerial:aerial,counter:counter);
                bool active=counter&&!aerial;
                PrecisionNeed(next.precisionPlantActive==active,"Actual grounded counter gate");
                if(active)
                {
                    PrecisionNeed(next.precisionPlantFeet[0]==prior[0]&&next.precisionPlantFeet[1]==prior[1],
                        "Actual prior solved riposte feet not captured");
                    if(front>=0)PrecisionNeed(next.precisionPlantFront==front,"Real parry-to-counter front foot swapped");
                    front=next.precisionPlantFront;
                }
                float lastTravel=0;
                var beat=next.attackBeat;
                for(int k=1;k<=Mathf.CeilToInt((beat.Recovery+.19f)/dt);k++)
                {
                    var before=PrecisionFeet(next);var oldBefore=PrecisionFeet(old);
                    float moved=travel?beat.Travel(k*dt):0;
                    Step(Vector3.Forward*(moved-lastTravel));lastTravel=moved;
                    float delta=PrecisionDelta(old,next);
                    if(active)
                    {
                        riposte=Mathf.Max(riposte,delta);RecordStep("riposte",oldBefore,before);
                        if(!hit&&next.attackAge>=beat.Contact)
                        {
                            hit=true;contactSpan=next.feet[1-front].Position.Z-next.feet[front].Position.Z;
                            float frontSole=.12f*next.thighs[front].Scale.Y;
                            PrecisionNeed(contactSpan>.16f&&next.feet[front].Position.Y-frontSole<.026f,
                                "Real contact lost chosen planted front heel");
                        }
                        if(k*dt>beat.Recovery+.14f)finish=Mathf.Max(finish,delta);
                    }
                    else PrecisionNeed(delta<.005f,"Air/ordinary swing gained precision pose");
                }
                if(active)PrecisionNeed(hit&&riposte>.09f&&finish<.005f&&maxStep<.25f&&maxStep<=baselineMax+.035f,
                    $"Riposte motion/contact/return missing: peak={riposte:F3} maxstep={maxStep:F3} baseline={baselineMax:F3} end={finish:F3}; worst {worst}");
                // A real interrupt, no queued leg pose may survive.
                old.CancelStrike();next.CancelStrike();Step();
                PrecisionNeed(!next.precisionPlantActive&&PrecisionDelta(old,next)<.005f,"Cancel leaked leg gesture");
            }
            GD.Print($"PRECISION PLANT style={style} {fps}Hz mode={mode} perfect={perfect} female={look.Female} travel={travel} first={firstOld:F3}/{firstNew:F3}m parry={parry:F3}m riposte={riposte:F3}m contactspan={contactSpan:F3}m maxstep={maxStep:F3}m baseline={baselineMax:F3}m end={finish:F3}m; worst {worst}");
        }
        finally{old.ClearRelease();next.ClearRelease();old.Root.QueueFree();next.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);}
    }

    internal static async Task CheckPrecisionPlants(Node3D scene)
    {
        int pairs=0;
        foreach(int style in Enumerable.Range(0,5))
        foreach(int fps in new[]{30,60})
        {
            await CheckPrecisionPlant(scene,style,fps,PrecisionPlantTrial.ParryCounter,true,Look.Default(1));pairs++;
        }
        await CheckPrecisionPlant(scene,0,60,PrecisionPlantTrial.ParryCounter,false,Look.Default(1));pairs++;
        await CheckPrecisionPlant(scene,3,60,PrecisionPlantTrial.ParryCounter,true,Look.Portrait(1,true).Style with{Build=Look.Lean},travel:true);pairs++;
        foreach(var mode in new[]{PrecisionPlantTrial.DirectCounter,PrecisionPlantTrial.Ordinary,PrecisionPlantTrial.Air,PrecisionPlantTrial.Evade})
        {await CheckPrecisionPlant(scene,0,60,mode,true,Look.Default(1));pairs++;}
        GD.Print($"PRECISION PLANT COMPLETE {pairs} actual paired native parry/riposte rigs; real leg and weapon geometry, original action beat, physical root path and cancel controls. No rendered pixels asserted.");
    }
}
