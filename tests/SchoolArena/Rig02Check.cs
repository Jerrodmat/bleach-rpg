using Godot;
namespace Adventure;

public partial class Rig02Check : Node3D
{
    public override async void _Ready()
    {
        try
        {
            await Actor.CheckIronFall(this);
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

internal sealed partial class Actor
{
    internal static async Task CheckIronFall(Node3D scene)
    {
        Key[] original=[
            TwoHandHigh,
            new(.18f,new(3,-46,17),new(-14,-8,-29),new(58,-3,43),new(54,-51,15),new(64,63),new(37,-109,0)),
            new(.33f,new(-13,-48,16),new(-19,0,-35),new(56,-7,42),new(49,-45,17),new(34,43),new(16,-120,0)),
            new(.417f,new(-18,-27,10),new(-20,14,-39),new(71,11,18),new(59,-28,7),new(17,23),new(7,-79,0)),
            new(.5f, new(-13,7,-3), new(-15,20,-39), new(77,17,-2), new(69,-17,-4), new(7,16), new(1,0,0)),
            new(.63f,new(-21,53,-12),new(-23,24,-43),new(71,35,-24),new(62,1,-29),new(13,23),new(-4,94,0)),
            new(.7f,new(-20,59,-14),new(-22,23,-43),new(60,39,-26),new(57,4,-31),new(20,30),new(-9,119,0)),
            new(.76f,new(-18,57,-13),new(-21,18,-39),new(47,42,-28),new(38,7,-31),new(38,40),new(-12,122,0)),
            new(.89f, new(-7,17,-2), new(-9,4,-24), new(31,27,-8), new(26,-11,-12), new(47,51), new(1,40,0)),
            TwoHandReady with { At = 1 }
        ];
        var candidate=SwordClips[2];
        if(candidate.SequenceEqual(original))throw new Exception("Iron fall retime not installed");
        foreach(float phase in new[]{0f,.5f,1f})
            if(Sample(original,phase)!=Sample(candidate,phase))
                throw new Exception("Changed boundary/contact pose "+phase);
        var beat=AttackBeat.Sword(0,3);
        if(Mathf.Abs(beat.Contact-19f/60f)>.00001f || Mathf.Abs(beat.Recovery-37f/60f)>.00001f
            || beat.Advance!=1.6f || beat.Range!=3.5f || Kendo.Styles[0].Damage!=125)
            throw new Exception("Iron fall simulation contract changed");
        int pairs=0;
        async Task<(float grip,float lowestFoot,float contactGrip,int contacts)> Trial(Key[] clip,int fps,Look look)
        {
            SwordClips[2]=clip;
            var actor=new Actor(scene,1,"Iron fall QA",look:look);
            try
            {
                await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
                actor.SwordStyle=0;
                actor.BeginStrike(3);
                float highestGrip=0,lowestFoot=float.PositiveInfinity,contactGrip=0;
                int contacts=0;
                float dt=1f/fps;
                for(int i=1;i<=Mathf.CeilToInt((beat.Recovery+.12f)/dt);i++)
                {
                    float t=i*dt;
                    actor.Root.Position=Vector3.Forward*beat.Travel(t);
                    actor.Pose(t,dt,false);
                    float gap=actor.elbows[0].ToGlobal(new(0,-.239f,-.105f)).DistanceTo(actor.Rig.WeaponSocket.ToGlobal(new(0,-.209f,0)));
                    if(!float.IsFinite(gap+actor.feet[0].Position.Y+actor.feet[1].Position.Y))
                        throw new Exception("Non-finite actor joint");
                    if(actor.gripBlend>.995f)
                    {
                        highestGrip=Mathf.Max(highestGrip,gap);
                        lowestFoot=Mathf.Min(lowestFoot,Mathf.Min(actor.feet[0].Position.Y,actor.feet[1].Position.Y));
                        if(Mathf.Abs(actor.currentPose.At-.5f)<.0001f)
                        {
                            contacts++;
                            contactGrip=Mathf.Max(contactGrip,gap);
                            if(actor.currentPose.Grip.DistanceTo(new(1,0,0))>.001f)
                                throw new Exception("Contact grip key drift");
                        }
                    }
                }
                if(contacts==0 || !float.IsFinite(lowestFoot))throw new Exception("Visual contact not sampled");
                actor.CancelStrike();
                actor.Pose(1,.08f,false);
                if(actor.StrikeStep!=0)throw new Exception("Cancel failed");
                return (highestGrip,lowestFoot,contactGrip,contacts);
            }
            finally
            {
                actor.Root.QueueFree();
                await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            }
        }
        try
        {
            foreach(int fps in new[]{24,30,60,120})
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Athletic,Look.Lean,Look.Broad})
            {
                var look=Look.Portrait(1,female).Style with {Build=build};
                var old=await Trial(original,fps,look);
                var fresh=await Trial(candidate,fps,look);
                GD.Print($"IRON FALL {fps}fps female={female} build={build} grip {old.grip:F4}->{fresh.grip:F4} contact {old.contactGrip:F4}->{fresh.contactGrip:F4} minFoot {old.lowestFoot:F4}->{fresh.lowestFoot:F4}");
                // Compare actual joint lengths against baseline. Existing grip
                // solver is approximate; a pre-existing gap is NOT a pass for visual quality.
                if(fresh.grip>old.grip+.025f || fresh.contactGrip>old.contactGrip+.015f)
                    throw new Exception("New grip regression");
                if(fresh.lowestFoot<old.lowestFoot-.025f)
                    throw new Exception("New planted-foot sink");
                pairs++;
            }
        }
        finally{SwordClips[2]=candidate;}
        GD.Print($"IRON FALL COMPLETE {pairs} paired native pose checks");
    }
}
