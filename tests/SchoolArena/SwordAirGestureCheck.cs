using Godot;
namespace Adventure;

public partial class SwordAirGestureCheck : Node3D
{
    public override async void _Ready()
    {
        try
        {
            await Actor.CheckSwordAirGestures(this);
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

internal sealed partial class Actor
{
    readonly record struct AirTrial(float Link12,float Link23,Transform3D[] ContactSockets,
        float[] Shaping,int Contacts);
    static void AirNeed(bool ok,string message){if(!ok)throw new Exception(message);}
    static bool AirFinite(Vector3 p)=>float.IsFinite(p.X)&&float.IsFinite(p.Y)&&float.IsFinite(p.Z);

    // Old floating target from the exact audited Plant source. At the
    // visual contact key, carry and authored offsets must be zero.
    Vector3 LegacyAerialFoot(int index,int step)
    {
        int side=2*index-1,lead=-1,front=step==2?1:0;
        float scale=thighs[index].Scale.Y;
        float sole=.12f*scale;
        var old=new Vector3(.137f*side,sole+(side==lead?.39f:.116f),side*lead*-.238f-.041f);
        float curl=step==3?1-Ramp(attackAge,.069f,attackBeat.Contact):1;
        old=old.Lerp(new Vector3(.18f*side,sole+(index==front?.45f:.07f)*curl,
            (index==front?-.32f:.46f)*(.48f+.52f*curl)),currentMix);
        if(glide>0)
        {
            var trailing=new Vector3(.115f*side,sole+(side==lead?.18f:.04f),.06f+side*lead*.105f);
            old=old.Lerp(trailing,glide*(1-currentMix));
        }
        var hip=thighs[index].Position;
        float length=Mathf.Clamp(hip.DistanceTo(old),.24f,(.43f+.292f)*scale-.001f);
        return hip+(old-hip).Normalized()*length;
    }

    static async Task<AirTrial> RunSwordAir(Node3D scene,Look look,int fps,bool carry)
    {
        var actor=new Actor(scene,1,"Air chain QA",look:look);
        try
        {
            float dt=1f/fps,now=0;
            actor.Root.Position=new(0,3,0);actor.InAir=true;actor.Flying=true;
            actor.LocalMotion=Vector3.Forward*10;actor.VerticalSpeed=2;
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            AirNeed(actor.useSkeleton&&actor.bones.GetBoneCount()>20,"Real skinned actor missing");
            int bonesBefore=actor.bones.GetBoneCount();byte[] packed=look.Pack();
            var skin=actor.Root.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>()
                .Where(m=>m.Skin!=null).ToDictionary(m=>m,m=>m.Skin);
            AirNeed(skin.Count>0,"No actual native skinned surfaces");
            // Real glide pose settles before first strike. This is not
            // a hand-authored fake isolated IK point.
            for(int k=0;k<fps;k++)
            {
                now+=dt;actor.Root.Position+=actor.LocalMotion*dt;
                actor.Pose(now,dt,true);
            }
            AirNeed(actor.air>.999f&&actor.glide>.99f,"Aerial glide warm-up incomplete");
            var flow=new CombatFlow();flow.StartLaunch();
            float[] link=new float[3],shaping=new float[3];
            var sockets=new Transform3D[3];
            int contacts=0;
            AttackBeat[] standard=[
                new("Cloud split",.117f,.25f,.85f,3.5f),
                new("Half moon",.133f,.267f,.53f,3.5f),
                new("Falling star",.217f,.41f,1.32f,3.5f)
            ];
            for(int step=1;step<=3;step++)
            {
                if(step>1)AirNeed(flow.CanLink(now),"Test did not make legal actual air link");
                var previousFeet=actor.feet.Select(f=>f.Position).ToArray();
                var oldPos=actor.Root.Position;
                var result=flow.Strike(now,1,true);
                var beat=flow.Beat;
                AirNeed(flow.Step==step&&flow.Aerial&&flow.AirSpent==(step==3)&&beat==standard[step-1]&&
                    result.PowerPercent==(step==1?85:step==2?105:175),
                    "Authoritative aerial beat/contact/range/power changed");
                actor.BeginStrike(flow.Step,aerial:flow.Aerial);
                AirNeed(actor.swordAirCarry,"Actual previous airborne pose was not captured");
                // Test-only internal comparison: same new authored pose
                // and combat flow, but no prior-foot handoff.
                if(!carry)actor.swordAirCarry=false;
                bool sawContact=false;
                float previous=0;
                int frames=Mathf.CeilToInt((step<3?beat.Contact+.055f:beat.Recovery+.10f)/dt);
                for(int i=1;i<=frames;i++)
                {
                    float age=i*dt;now+=dt;
                    var advance=Vector3.Forward*(beat.Travel(age)-beat.Travel(previous));
                    actor.Root.Position+=advance;actor.LocalMotion=advance/dt;
                    actor.Pose(now,dt,advance.LengthSquared()>.000001f);
                    previous=age;
                    if(!flow.Confirmed&&age+AttackBeat.KeyTolerance>=beat.Contact)flow.Confirm();
                    if(i==1&&step>1)
                        link[step-1]=Mathf.Max(actor.feet[0].Position.DistanceTo(previousFeet[0]),
                            actor.feet[1].Position.DistanceTo(previousFeet[1]));
                    for(int k=0;k<2;k++)
                    {
                        var hip=actor.thighs[k].Position;var knee=actor.knees[k].Position;var foot=actor.feet[k].Position;
                        float scale=actor.thighs[k].Scale.Y;
                        AirNeed(AirFinite(hip)&&AirFinite(knee)&&AirFinite(foot)&&
                            Mathf.Abs(hip.DistanceTo(knee)-.43f*scale)<.002f&&
                            Mathf.Abs(knee.DistanceTo(foot)-.292f*scale)<.002f,
                            "Actual leg IK changed segment lengths");
                        var bone=actor.bones.GetBoneGlobalPose(actor.limbs[k].Foot);
                        AirNeed(AirFinite(bone.Origin)&&bone.Origin.DistanceTo(foot)<.004f,
                            "Actual skinned bone lost visual foot pivot");
                        // After-contact leg gesture must be material, not
                        // merely the crossfade of old-to-new pose.
                        if(actor.currentPose.At>beat.Contact+.018f&&actor.currentPose.At<beat.Recovery-.015f&&
                            actor.currentMix>.98f)
                            shaping[step-1]=Mathf.Max(shaping[step-1],foot.DistanceTo(actor.LegacyAerialFoot(k,step)));
                    }
                    if(!sawContact&&Mathf.Abs(actor.currentPose.At-beat.Contact)<.0001f&&actor.currentMix>.995f)
                    {
                        sawContact=true;contacts++;
                        var original=Sample(SwordFlight[step-1],beat.Contact);
                        AirNeed(original.Grip.DistanceTo(actor.currentPose.Grip)<.001f&&
                            original.Spine.DistanceTo(actor.currentPose.Spine)<.001f&&
                            original.Right.DistanceTo(actor.currentPose.Right)<.001f&&
                            original.Left.DistanceTo(actor.currentPose.Left)<.001f,
                            "Existing actual upper contact key drift");
                        for(int k=0;k<2;k++)
                            AirNeed(actor.feet[k].Position.DistanceTo(actor.LegacyAerialFoot(k,step))<.006f,
                                "Changed old lower contact leg target");
                        sockets[step-1]=actor.Rig.WeaponSocket.GlobalTransform;
                    }
                    AirNeed(actor.Root.Position.DistanceTo(oldPos+Vector3.Forward*beat.Travel(age))<.001f,
                        "Visual gesture moved controller/root");
                }
                AirNeed(sawContact&&flow.Confirmed&&shaping[step-1]>.035f,
                    "No material contact/after-cut lower-leg gesture step "+step);
            }
            flow.Cancel();actor.CancelStrike();actor.InAir=false;actor.Flying=false;actor.LocalMotion=Vector3.Zero;
            flow.Land();
            for(int i=0;i<fps;i++){now+=dt;actor.Pose(now,dt,false);}
            actor.BeginStrike(3);
            AirNeed(!actor.swordAirCarry&&actor.StrikeStep==3&&!actor.AirStrike&&!flow.AirSpent,
                "Air-only gesture leaked into existing ground strike/landing");
            actor.CancelStrike();
            AirNeed(actor.bones.GetBoneCount()==bonesBefore&&look.Pack().SequenceEqual(packed)&&
                skin.All(p=>GodotObject.IsInstanceValid(p.Key)&&p.Key.Skin==p.Value),
                "Physical skin or saved look changed");
            return new(link[1],link[2],sockets,shaping,contacts);
        }
        finally
        {
            actor.Root.QueueFree();
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
        }
    }

    internal static async Task CheckSwordAirGestures(Node3D scene)
    {
        int pairs=0;
        foreach(int fps in new[]{24,30,60,120})
        foreach(bool female in new[]{false,true})
        foreach(int build in new[]{Look.Athletic,Look.Lean,Look.Broad})
        {
            var look=Look.Portrait(1,female).Style with {Build=build};
            var snap=await RunSwordAir(scene,look,fps,false);
            var smooth=await RunSwordAir(scene,look,fps,true);
            AirNeed(snap.Contacts==3&&smooth.Contacts==3&&snap.Link12>.25f&&snap.Link23>.25f,
                "Actual no-handoff control did not expose old leg swap");
            AirNeed(smooth.Link12<snap.Link12*.82f+.025f&&smooth.Link23<snap.Link23*.82f+.025f,
                $"Air leg handoff failed to reduce first-frame snap {fps}fps {snap.Link12:F3}->{smooth.Link12:F3} / {snap.Link23:F3}->{smooth.Link23:F3}");
            for(int i=0;i<3;i++)
            {
                var a=snap.ContactSockets[i];var b=smooth.ContactSockets[i];
                AirNeed(a.Origin.DistanceTo(b.Origin)<.003f&&
                    a.Basis.X.DistanceTo(b.Basis.X)<.003f&&a.Basis.Y.DistanceTo(b.Basis.Y)<.003f&&
                    a.Basis.Z.DistanceTo(b.Basis.Z)<.003f,
                    "Air-leg correction changed real weapon socket contact reach");
            }
            GD.Print($"AIR GESTURE PASS {fps}fps female={female} build={build} link12 {snap.Link12:F3}->{smooth.Link12:F3} link23 {snap.Link23:F3}->{smooth.Link23:F3}; after-cut shaping {string.Join("/",smooth.Shaping.Select(x=>x.ToString("F3")))}");
            pairs++;
        }
        AirNeed(pairs==24,"Wrong pose coverage");
        GD.Print($"AIR GESTURE COMPLETE {pairs} paired native real aerial chains");
    }
}
