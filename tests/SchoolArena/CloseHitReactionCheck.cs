using Godot;
using System.IO;

namespace Adventure;

// Runs the real incoming-damage boundary, not an artificial React call.
// Optional "baseline" userarg can run against the original production code.
public partial class CloseHitReactionCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/close-hit-reaction-test"));
        if(DisplayServer.GetName()!="headless" ||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PushError("Use isolated headless close-hit-reaction-test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(() => { _ = CheckCloseHitReaction(); }).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

internal sealed partial class Actor
{
    internal (Vector3 Flinch,float Pain,Vector3 Up) ReadIncomingPose()
        =>(flinch,painAmount,Rig.UpperBodyPivot.GlobalBasis.Y.Normalized());
}

public partial class Expedition
{
    protected async Task CheckCloseHitReaction()
    {
        static void Need(bool good,string message)
        {
            if(!good)throw new InvalidOperationException(message);
        }
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        const float dt=1f/60f;
        const float amount=12f;
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://close-hit-synthetic.json");
            File.WriteAllText(file,"""
                {"Route":1,"Awakened":true,"Level":25,"Training":3,"OriginStep":3,"Cleared":1,
                "SurveyRank":1,"Remembered":7,"BellflowerRank":1}
                """);
            j=Journey.Load(file);j.StartTestRun();wardrobe=Wardrobe.Starter(1);
            Need(j.Awakened&&!j.OpeningActive&&j.PatrolIdentity.Side==Banner.None,"Ordinary isolated profile");
            Build();
            for(int i=0;i<4;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
            var attacker=foes[2];
            foreach(var f in foes)
            {
                f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Respawn=0;f.Hp=0;f.A.Root.Hide();
            }
            attacker.Hp=attacker.Max=100000;attacker.A.Root.Show();
            Need(!attacker.Heavyweight&&!attacker.ContractElite&&!Friendly(attacker),"Ordinary hostile test attacker");
            Vector3 origin=new(0,0,-10);body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            // Treat accepted grounded movement exactly as the native rig's
            // ordinary pose. The physics controller is never moved by this cue.
            yaw=.57f;player.Root.Rotation=Vector3.Up*yaw;
            float expected=amount*FieldAtPlayer().Incoming;
            int cases=0;
            void Frame(bool guarding=false)
            {
                time+=dt;
                player.Pose(time,dt,false,guarding);
            }
            void Reset(Vector3 localSource,float distance)
            {
                player.CancelStrike();player.Skill=0;player.Swing=0;player.Flash=0;
                player.Dashing=player.Flying=player.InAir=player.OnWall=false;
                player.LocalMotion=Vector3.Zero;player.VerticalSpeed=0;
                flow=new();pending=null;guard=false;dodge=ward=evadeUntil=0;
                recovery=.17f;dash=.31f;energy=73;life=MaxLife;
                cooldown[0]=1.57f;
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                player.Root.Rotation=Vector3.Up*yaw;
                attacker.A.Pos=origin+localSource.Rotated(Vector3.Up,yaw)*distance;
                focus=attacker;
                for(int k=0;k<45;k++)Frame();
                var prior=player.ReadIncomingPose();
                Need(prior.Flinch.Length()<.001f&&prior.Pain<.005f,"Previous hit pose not settled");
            }
            (float Loss,float Tilt,float Flinch,float Pain) Test(Vector3 localSource,float distance,bool guarded=false,bool protectedHit=false,bool avoided=false)
            {
                Reset(localSource,distance);
                guard=guarded;ward=protectedHit?2:0;dodge=avoided?.12f:0;
                var away=-localSource.Rotated(Vector3.Up,yaw);
                var priorUp=player.ReadIncomingPose().Up;
                float before=life;var start=body.Position;var velocity=body.Velocity;
                Hurt(amount,attacker);
                float loss=before-life;
                float actualExpected=avoided?0:expected*(guarded?.3f:1)*(protectedHit?.5f:1);
                Need(Mathf.Abs(loss-actualExpected)<.01f&&
                    body.Position==start&&body.Velocity==velocity&&Mathf.Abs(recovery-.17f)<.00001f&&
                    Mathf.Abs(dash-.31f)<.00001f&&Mathf.Abs(energy-73)<.00001f&&
                    Mathf.Abs(cooldown[0]-1.57f)<.00001f&&!flow.Attacking&&pending==null,
                    "Incoming damage/control/resource state changed");
                Need(Mathf.Abs(player.Flash-(avoided?0:.12f))<.00001f,"Original Flash changed");
                float tilt=0,flinch=0,pain=0;
                for(int k=0;k<12;k++)
                {
                    Frame(guarded);
                    var pose=player.ReadIncomingPose();
                    tilt=Mathf.Max(tilt,(pose.Up-priorUp).Dot(away));
                    Vector3 localLean=new(-pose.Flinch.Z,0,pose.Flinch.X);
                    flinch=Mathf.Max(flinch,localLean.Dot(-localSource));
                    pain=Mathf.Max(pain,pose.Pain);
                }
                bool eligible=!guarded&&!avoided&&distance<=4;
                if(baseline||!eligible)
                    Need(flinch<.001f&&pain<.012f,"Existing control branch gained a directional flinch");
                else
                    Need(flinch>(protectedHit?.052f:.125f)&&pain>(protectedHit?.20f:.35f)&&
                        tilt>(protectedHit?.075f:.14f),
                        $"Actual directed pain/recoil too small: {localSource}, tilt={tilt:F3} flinch={flinch:F3} pain={pain:F3}");
                GD.Print($"CLOSE HIT {(baseline?"BASELINE":"POSE")} source={localSource} distance={distance:F1} guard={guarded} ward={protectedHit} dodge={avoided} "+
                    $"loss={loss:F3} awayTilt={tilt:F3} flinch={flinch:F3} pain={pain:F3}");
                cases++;
                return(loss,tilt,flinch,pain);
            }
            // Source positions are local to the current yaw, not fixed world
            // directions. Side and rear damage must not look like frontal recoil.
            var front=Test(Vector3.Forward,2.4f);
            var back=Test(Vector3.Back,2.4f);
            var right=Test(Vector3.Right,2.4f);
            var left=Test(Vector3.Left,2.4f);
            var shield=Test(Vector3.Right,2.4f,protectedHit:true);
            if(baseline)
                Need(front.Tilt>.06f&&back.Tilt<.06f&&right.Tilt<.06f&&left.Tilt<.06f,
                    "Baseline failed to expose original backward-only hit pose");
            else
                Need(shield.Flinch<right.Flinch*.54f&&shield.Loss<right.Loss,
                    "Ward did not attenuate the new reaction");
            Test(Vector3.Forward,2.4f,guarded:true);
            Test(Vector3.Right,2.4f,avoided:true);
            Test(Vector3.Back,6f);

            // Action ownership: actual incoming hit cannot delay or cancel
            // an accepted new strike, nor replace its contact pose. The
            // visual reaction is optional polish, not added hit stun.
            Reset(Vector3.Right,2.4f);
            Hurt(amount,attacker);Frame();
            if(!baseline)Need(player.ReadIncomingPose().Pain>.18f,"Pre-action close hit reaction absent");
            recovery=0;
            var beat=flow.Strike(time,1,false,0);
            recovery=beat.Recovery;
            player.BeginStrike(flow.Step);
            Frame();
            Need(flow.Attacking&&flow.Step==1&&Mathf.Abs(recovery-beat.Recovery)<.00001f&&
                player.ReadIncomingPose().Flinch.Length()<.00001f,
                "New accepted strike did not take priority");
            // Confirmed damage while strike is active retains old flash only.
            float hp=life;Hurt(amount,attacker);Frame();
            Need(life<hp&&flow.Attacking&&player.StrikeStep==1&&player.ReadIncomingPose().Flinch.Length()<.00001f,
                "Incoming damage replaced an authored attack pose or canceled combat");
            Need(cases==8,"Wrong close-hit branch coverage");
            GD.Print($"CLOSE HIT {(baseline?"BASELINE":"COMPLETE")} {cases} branch cases and accepted strike ownership");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
