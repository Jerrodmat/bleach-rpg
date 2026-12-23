using Godot;
using Stick=System.Numerics.Vector2;

namespace Adventure;

public partial class GroundEvadeGestureCheck : Node3D
{
    public override async void _Ready()
    {
        try
        {
            await Actor.CheckGroundEvadeGestures(this);
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

internal sealed partial class Actor
{
    static void EvadeNeed(bool ok,string message)
    {
        if(!ok)throw new Exception(message);
    }

    static void EvadeJoints(Actor actor)
    {
        for(int k=0;k<2;k++)
        {
            var hip=actor.thighs[k].Position;var knee=actor.knees[k].Position;var foot=actor.feet[k].Position;
            float scale=actor.thighs[k].Scale.Y;
            EvadeNeed(float.IsFinite(hip.LengthSquared()+knee.LengthSquared()+foot.LengthSquared())&&
                Mathf.Abs(hip.DistanceTo(knee)-.43f*scale)<.002f&&
                Mathf.Abs(knee.DistanceTo(foot)-.292f*scale)<.002f,"Evade IK joint lengths changed");
            if(actor.useSkeleton)
                EvadeNeed(actor.bones.GetBoneGlobalPose(actor.limbs[k].Foot).Origin.DistanceTo(foot)<.005f,
                    "Skinned foot bone detached from solved pivot");
        }
    }

    static async Task CheckEvadeBearing(Node3D scene,int route,int fps,Stick input,bool directional)
    {
        var look=Look.Portrait(route,false).Style;
        var old=new Actor(scene,route,"Baseline evade",look:look);
        var next=new Actor(scene,route,"Directional evade",look:look);
        try
        {
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            float dt=1f/fps,now=0;
            var path=new Footwork();path.Begin(route,false,input,10);
            EvadeNeed(Footwork.Duration==.19f,"Authoritative dodge duration changed");
            for(int k=0;k<fps;k++)
            {
                now+=dt;
                old.Pose(now,dt,false);next.Pose(now,dt,false);
            }
            // Drive identical native Footwork displacements (locked orbit
            // for the awakened factions) and the same actor defense clips.
            // The control disables only the new ground gesture's tracking,
            // not Dashing, the upper key, travel, or the defensive clock.
            old.BeginDefense(Defense.Evade);old.wasDashing=true;
            old.groundEvadeTracking=false;
            float spanGain=0,footChange=0,bankGain=0,peak=0;
            float minFootDelta=0,travel=0,remain=Footwork.Duration;
            bool expectedLeadSeen=false;
            bool lateral=Mathf.Abs(input.X)>.5f;
            int lead=lateral?(input.X>0?1:0):1;
            for(int k=0;k<Mathf.CeilToInt(.38f/dt);k++)
            {
                now+=dt;remain-=dt;
                var delta=remain>0?path.Travel(remain,dt,input):Stick.Zero;
                var moved=new Vector3(delta.X,0,-delta.Y);
                foreach(var actor in new[]{old,next})
                {
                    actor.Dashing=remain>0;
                    actor.Root.Position+=moved;
                    actor.LocalMotion=moved/dt;
                    actor.Pose(now,dt,moved.LengthSquared()>.000001f);
                    EvadeJoints(actor);
                }
                travel+=moved.Length();
                EvadeNeed(old.Root.Position.DistanceTo(next.Root.Position)<.000001f&&
                    old.defense==next.defense&&Mathf.Abs(old.defenseAge-next.defenseAge)<.000001f&&
                    old.currentPose==next.currentPose&&Mathf.Abs(old.currentMix-next.currentMix)<.000001f,
                    "Directional pose changed controller position, defense clock or authored upper key");
                float shift=Mathf.Max(old.feet[0].Position.DistanceTo(next.feet[0].Position),
                    old.feet[1].Position.DistanceTo(next.feet[1].Position));
                if(!directional)
                {
                    EvadeNeed(shift<.002f&&next.groundEvadeWeight<.001f,
                        "Forward evade should use the unchanged existing silhouette");
                    continue;
                }
                peak=Mathf.Max(peak,next.groundEvadeWeight);
                if(next.groundEvadeWeight>.65f)
                {
                    expectedLeadSeen|=next.groundEvadeLead==lead;
                    footChange=Mathf.Max(footChange,shift);
                    if(lateral)
                    {
                        spanGain=Mathf.Max(spanGain,Mathf.Abs(next.feet[1].Position.X-next.feet[0].Position.X)-
                            Mathf.Abs(old.feet[1].Position.X-old.feet[0].Position.X));
                        float bankDiff=next.Rig.UpperBodyPivot.Rotation.Z-old.Rig.UpperBodyPivot.Rotation.Z;
                        bankGain=Mathf.Max(bankGain,-input.X*bankDiff);
                    }
                    minFootDelta=Mathf.Min(minFootDelta,Mathf.Min(next.feet[0].Position.Y-old.feet[0].Position.Y,
                        next.feet[1].Position.Y-old.feet[1].Position.Y));
                }
                if(k*dt>.29f)
                    EvadeNeed(next.groundEvadeWeight==0&&shift<.002f,
                        "Grounded catch did not return to original solved feet on recovery");
            }
            EvadeNeed(travel>3,"Actual Footwork path was not exercised");
            if(directional)
            {
                EvadeNeed(peak>.80f&&expectedLeadSeen&&footChange>.12f,
                    $"Directional silhouette change too small (weight={peak:F3} change={footChange:F3})");
                if(lateral)
                    EvadeNeed(spanGain>.15f&&bankGain>.09f,
                        $"Lateral catch not material (span={spanGain:F3} bank={bankGain:F3})");
                // Compared to old front/rear lifted position, planting can
                // lower a foot legitimately, but still may not tunnel below
                // the fixed fitted sole height at the recovered floor.
                EvadeNeed(next.feet[0].Position.Y>.10f*next.thighs[0].Scale.Y&&
                    next.feet[1].Position.Y>.10f*next.thighs[1].Scale.Y,
                    "Recovered evade foot below ground");
            }
            GD.Print($"EVADE GESTURE route={route} fps={fps} input={input} travel={travel:F3} change={footChange:F3} span={spanGain:F3} bank={bankGain:F3} minYdelta={minFootDelta:F3}");
        }
        finally
        {
            old.Root.QueueFree();next.Root.QueueFree();
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
        }
    }

    internal static async Task CheckGroundEvadeGestures(Node3D scene)
    {
        int pairs=0;
        foreach(int route in Enumerable.Range(0,6))
        foreach(int fps in new[]{30,60})
        foreach(var input in new[]{Stick.UnitX,-Stick.UnitX,-Stick.UnitY,Stick.UnitY})
        {
            await CheckEvadeBearing(scene,route,fps,input,input!=Stick.UnitY);
            pairs++;
        }
        // Actual actor action ownership: during visual braking, accepted
        // new strike, flight or wall attachment must kill the added gesture.
        var check=new Actor(scene,1,"Evade interrupt QA",look:Look.Portrait(1,false).Style);
        try
        {
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            check.Pose(0,1f/60,false);
            check.Dashing=true;check.LocalMotion=Vector3.Right*25;
            for(int k=1;k<=12;k++)check.Pose(k/60f,1f/60,true);
            EvadeNeed(check.groundEvadeWeight>.4f,"Actual brake pose was not live");
            check.Dashing=false;check.BeginStrike(1);
            check.Pose(.22f,1f/60,false);
            EvadeNeed(check.groundEvadeWeight==0&&check.StrikeStep==1&&check.defense==Defense.None,
                "New strike did not take priority over visual brake");
            check.CancelStrike();check.Pose(.4f,.18f,false);
            check.Dashing=true;check.LocalMotion=Vector3.Right*25;check.InAir=true;
            check.Pose(.42f,1f/60,true);
            EvadeNeed(check.groundEvadeWeight==0,"Grounded evade gesture leaked into flight");
        }
        finally
        {
            check.Root.QueueFree();
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
        }
        EvadeNeed(pairs==48,"Wrong evade coverage");
        GD.Print($"EVADE GESTURE COMPLETE {pairs} paired native six-race directional steps plus action priority");
    }
}
