using Godot;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace Adventure;

public partial class GuardianRushActingCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/guardian-rush-acting-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated guardian-rush-acting-test profile");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckGuardianRushActing();}).CallDeferred();
    }
}

internal sealed partial class Actor
{
    internal readonly record struct RushQaPose(Quaternion Chest,Quaternion Right,Quaternion Left,Quaternion Head,
        Vector3 Socket,Quaternion SocketRotation,Transform3D Visual,Vector3 LeftFoot,Vector3 RightFoot,
        float AttackAge,AttackBeat Beat,int StrikeStep,float Mix);
    internal RushQaPose RushQaSample()=>new(Rig.UpperBodyPivot.Quaternion,Rig.RightArmPivot.Quaternion,
        Rig.LeftArmPivot.Quaternion,head.Quaternion,Rig.WeaponSocket.GlobalPosition,
        Rig.WeaponSocket.GlobalBasis.Orthonormalized().GetRotationQuaternion(),Rig.VisualRoot.Transform,
        feet[0].Position,feet[1].Position,attackAge,attackBeat,StrikeStep,currentMix);
    internal bool RushQaPending=>guardianRushActingFrame.Active;
    internal bool RushQaProbe(GuardianMove move,float duration,float remaining,float travel,Vector3 actual,float dt)
    {
        // Test the production source envelope on a measured native segment,
        // then remove the probe before the next actual Pose.
        CueGuardianRushActing(move,duration,remaining,travel,actual,dt);
        bool active=guardianRushActingFrame.Active;guardianRushActingFrame=default;return active;
    }
}

public partial class Expedition
{
    enum GuardianRushTrial { Hit, Escape, Blocked, Reduced, Other, Skyfall }
    readonly record struct RushAuthority(Vector3 Pos,Vector3 Player,Vector3 Aim,Vector3 Mark,Vector3 Axis,
        float Windup,float Duration,float HP,float SP,float Delay,float Open,float Parried,bool Warning,
        float Progress,float FinalBeat,Vector3 WarningPosition,Aabb WarningBounds,GuardianAttack Attack,bool InAir,bool Flying,bool Exchange);
    readonly record struct RushSample(RushAuthority Authority,Actor.RushQaPose Pose,bool Swept);
    readonly record struct RushResult(List<RushSample> Frames,float Damage,int Ticks,int BlockedFrames,int Sweeps);
    protected async Task CheckGuardianRushActing()
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        async Task Frames(int n=3){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            bool literal=OS.GetCmdlineUserArgs().Contains("guardian-rush-acting");
            Need(guardianRushActingEnabled==literal,"Actual literal default/explicit flag");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            var pool=audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
            int cases=0;
            for(int realm=1;realm<=2;realm++)
            {
                string file=ProjectSettings.GlobalizePath("user://guardian-rush-"+realm+".json");
                File.WriteAllText(file,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=realm,Cleared=realm,
                    Examined=Enumerable.Range(0,3).Select(i=>i<=realm).ToArray(),
                    Progress=Enumerable.Range(0,3).Select(i=>i<=realm?4:0).ToArray()
                }));
                Journey Fresh()
                {
                    var p=Journey.Load(file);Need(p.Realm==realm&&p.BossReady,"Actual unlocked solo guardian");p.StartTestRun();return p;
                }
                j=Fresh();wardrobe=Wardrobe.Starter(1);Build();await Frames(4);
                var original=Guardian??throw new InvalidOperationException("Actual guardian missing");
                Vector3 home=original.Home;
                foreach(var other in foes.Where(o=>o!=original)){other.Hp=0;other.A.Root.Hide();}

                async Task<RushResult> Run(int fps,GuardianRushTrial mode,bool enabled)
                {
                    float dt=1f/fps;
                    guardianRushActingEnabled=enabled;cinematic=mode!=GuardianRushTrial.Reduced;duel=false;
                    var previous=Guardian;
                    if(previous!=null){ClearWarning(previous);foes.Remove(previous);previous.A.Root.QueueFree();}
                    j=Fresh();wardrobe=Wardrobe.Starter(1);ResetFlow();Refit();
                    Spawn(home,true);var f=Guardian??throw new InvalidOperationException("Actual fresh guardian");
                    await Frames();
                    float gap=mode==GuardianRushTrial.Other?2.4f:6;
                    Vector3 direction=new[]{Vector3.Back,Vector3.Forward,Vector3.Right,Vector3.Left}.FirstOrDefault(
                        d=>ClearTownPath(home,home+d*gap)&&
                            (mode!=GuardianRushTrial.Skyfall||ClearFlightPath(home+Vector3.Up*6,home+d*gap)));
                    Need(direction!=Vector3.Zero,"Actual clear physical guardian lane");
                    body.Position=home+direction*gap;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                    f.A.Pos=mode==GuardianRushTrial.Skyfall?home+Vector3.Up*6:home;f.A.Root.Rotation=Vector3.Up*Facing(direction);
                    focus=f;time=20;life=MaxLife;energy=100;guard=false;dodge=dash=ward=recovery=0;
                    release=new();f.Delay=0;
                    foreach(var p in pool){p.Stop();p.Stream=null;}
                    await Frames(2);
                    // Warm the actual native actor pose at fixed time so
                    // every old/new starts with identical solved pivots.
                    f.A.Pose(time-1,dt,false);for(int k=1;k<fps;k++)f.A.Pose(time-1+k*dt,dt,false);
                    bool dive=mode==GuardianRushTrial.Skyfall;
                    CommitGuardianStrike(f,direction,gap,dive);
                    var expected=mode==GuardianRushTrial.Other?(realm==1?GuardianMove.DrawCut:GuardianMove.Bite):
                        dive?GuardianMove.Skyfall:realm==1?GuardianMove.FlashCut:GuardianMove.Pounce;
                    Need(f.AttackPlan.Move==expected&&f.Warning!=null&&f.Mind.Turns==1&&f.Windup==f.Duration,
                        "Real committed original attack plan missing: "+mode+" "+realm);
                    bool eligible=enabled&&cinematic&&!dive&&mode!=GuardianRushTrial.Other;
                    Need(GuardianRushActingEligible(f,f.AttackPlan)==eligible,"Actual optional local gate");
                    // Negative gate: even a valid committed attack must not
                    // arm the presentation in duel mode; no duel gameplay is run.
                    duel=true;Need(!GuardianRushActingEligible(f,f.AttackPlan),"Duel guard");duel=false;
                    Vector3 mark=f.Mark,aim=f.Aim;float initial=life;StaticBody3D? wall=null;
                    if(mode==GuardianRushTrial.Escape)
                    {
                        Vector3 side=direction.Cross(Vector3.Up);body.Position+=side*5;
                        body.ResetPhysicsInterpolation();Need(!GuardianThreat(f,body.Position),"Actual committed evasion lane");
                    }
                    if(mode==GuardianRushTrial.Blocked)
                    {
                        wall=new StaticBody3D{CollisionLayer=1,Position=home+direction*.32f+Vector3.Up*1.2f,
                            Rotation=Vector3.Up*Facing(direction)};
                        wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(4,3,.12f)}});
                        AddChild(wall);await Frames();
                    }
                    var trace=new List<RushSample>();
                    int sweep=0,blocked=0,ticks=0;
                    try
                    {
                        float travel=expected==GuardianMove.Pounce?.48f:.22f;
                        while(f.Windup>0&&ticks++<fps*2)
                        {
                            Vector3 prior=f.A.Pos;
                            // Ordinary held guard, no synthetic perfect parry
                            // or immune damage. Keep actual impact resolution.
                            if(mode==GuardianRushTrial.Hit||mode==GuardianRushTrial.Reduced||
                                mode==GuardianRushTrial.Other||mode==GuardianRushTrial.Skyfall)guard=f.Windup<.13f;
                            time+=dt;TickGuardianStrike(f,dt);
                            var delta=f.A.Pos-prior;bool swept=Flat(delta).Length()>.002f;
                            if(swept)sweep++;
                            Need(f.Mark==mark&&f.Aim==aim&&!f.A.RushQaPending,
                                "Committed mark moved or one-pose presentation leaked");
                            if(mode==GuardianRushTrial.Blocked&&f.Windup<travel-.045f&&f.Windup>.085f&&!swept)
                            {
                                blocked++;
                                Need(!f.A.RushQaProbe(expected,f.Duration,f.Windup,travel,delta,dt),
                                    "Actual blocked planar sweep generated a forward drive pose");
                            }
                            var warning=f.Warning;
                            float progress=-1,beat=-1;
                            if(warning!=null)
                            {
                                var m=(ShaderMaterial)warning.MaterialOverride;
                                progress=m.GetShaderParameter("progress").AsSingle();
                                beat=m.GetShaderParameter("release_beat").AsSingle();
                            }
                            trace.Add(new(new(f.A.Pos,body.Position,f.Aim,f.Mark,f.StrikeAxis,
                                f.Windup,f.Duration,life,energy,f.Delay,f.OpenUntil,f.ParriedUntil,warning!=null,
                                progress,beat,warning?.Position??Vector3.Zero,warning?.Mesh?.GetAabb()??default,
                                f.AttackPlan,f.A.InAir,f.A.Flying,exchange!=null),f.A.RushQaSample(),swept));
                        }
                        Need(f.Windup==0&&f.Warning==null&&trace.Count>0&&!f.A.RushQaPending,"Actual strike completed");
                        if(mode==GuardianRushTrial.Blocked)Need(blocked>0&&sweep>0,"Physical wall did not exercise partial sweep then block");
                        else if(mode!=GuardianRushTrial.Other)Need(sweep>0,"Actual moving guardian attack not exercised");
                        if(mode==GuardianRushTrial.Hit)Need(initial>life,"Actual held-guard hit damage missing");
                        if(mode is GuardianRushTrial.Escape or GuardianRushTrial.Blocked)Need(initial==life,"Actual escape/blocked wall took unexpected damage");
                        // Actual warning retired. A new unrelated pose cannot
                        // inherit the optional coil.
                        time+=dt;f.A.Pose(time,dt,false);
                        Need(!f.A.RushQaPending,"Retired mark retained optional pose state");
                        trace.Add(new(new(f.A.Pos,body.Position,f.Aim,f.Mark,f.StrikeAxis,
                            f.Windup,f.Duration,life,energy,f.Delay,f.OpenUntil,f.ParriedUntil,false,-1,-1,Vector3.Zero,default,
                            f.AttackPlan,f.A.InAir,f.A.Flying,exchange!=null),f.A.RushQaSample(),false));
                        GD.Print($"GUARDIAN RUSH ACTING {realm} {fps} {mode} {expected} opt={enabled} ticks={ticks} sweep={sweep} blocked={blocked} damage={initial-life:F3} SP={energy:F3}");
                        return new(trace,initial-life,ticks,blocked,sweep);
                    }
                    finally
                    {
                        guard=false;if(wall!=null)wall.QueueFree();
                        foreach(var p in pool){p.Stop();p.Stream=null;}await Frames(3);
                    }
                }
                async Task Pair(int fps,GuardianRushTrial mode)
                {
                    var a=await Run(fps,mode,false);var b=await Run(fps,mode,true);
                    Need(a.Ticks==b.Ticks&&a.Damage==b.Damage&&a.Sweeps==b.Sweeps&&a.BlockedFrames==b.BlockedFrames&&
                        a.Frames.Count==b.Frames.Count,"Actual guardian impact tick/damage/sweep changed");
                    bool expected=mode is GuardianRushTrial.Hit or GuardianRushTrial.Escape or GuardianRushTrial.Blocked;
                    float torso=0,shoulder=0,sweptTorso=0,nearSocket=0;
                    for(int i=0;i<a.Frames.Count;i++)
                    {
                        var x=a.Frames[i];var y=b.Frames[i];
                        Need(x.Authority==y.Authority&&x.Swept==y.Swept,"Actual guardian physics/mark/warning/impact authority changed at "+i);
                        Need(x.Pose.Visual.IsEqualApprox(y.Pose.Visual)&&x.Pose.LeftFoot.IsEqualApprox(y.Pose.LeftFoot)&&
                            x.Pose.RightFoot.IsEqualApprox(y.Pose.RightFoot)&&x.Pose.AttackAge==y.Pose.AttackAge&&
                            x.Pose.Beat==y.Pose.Beat&&x.Pose.StrikeStep==y.Pose.StrikeStep&&x.Pose.Mix==y.Pose.Mix,
                            "Actual guardian visual root/lower body/attack clock altered");
                        float chest=x.Pose.Chest.AngleTo(y.Pose.Chest);
                        float arm=Mathf.Max(x.Pose.Right.AngleTo(y.Pose.Right),x.Pose.Left.AngleTo(y.Pose.Left));
                        torso=Mathf.Max(torso,chest);shoulder=Mathf.Max(shoulder,arm);
                        if(x.Swept&&x.Authority.Windup>.085f)sweptTorso=Mathf.Max(sweptTorso,chest);
                        if(x.Authority.Windup==0)
                        {
                            nearSocket=Mathf.Max(nearSocket,x.Pose.Socket.DistanceTo(y.Pose.Socket));
                            Need(chest<.006f&&arm<.012f&&x.Pose.Socket.DistanceTo(y.Pose.Socket)<.006f&&
                                x.Pose.SocketRotation.AngleTo(y.Pose.SocketRotation)<.014f,
                                "Actual original guardian impact and post-contact weapon pose differed");
                        }
                    }
                    if(expected)
                        Need(torso>.12f&&shoulder>.08f&&(mode==GuardianRushTrial.Blocked||sweptTorso>.10f),
                            $"Actual rush silhouette not material: torso={torso:F3}, shoulder={shoulder:F3}, actual sweep={sweptTorso:F3}");
                    else Need(torso<.006f&&shoulder<.006f,"Unrelated/reduced attack gained pose");
                    GD.Print($"GUARDIAN RUSH PAIR {realm} {fps} {mode} torso={torso:F3} arm={shoulder:F3} actualSwept={sweptTorso:F3} contactSocketDelta={nearSocket:F5}");
                    cases++;
                }
                foreach(int fps in new[]{30,60})await Pair(fps,GuardianRushTrial.Hit);
                await Pair(60,GuardianRushTrial.Escape);await Pair(60,GuardianRushTrial.Blocked);
                await Pair(60,GuardianRushTrial.Reduced);await Pair(60,GuardianRushTrial.Other);
                await Pair(60,GuardianRushTrial.Skyfall);
            }
            foreach(var p in pool){p.Stop();p.Stream=null;}
            await ToSignal(GetTree().CreateTimer(.35f),SceneTreeTimer.SignalName.Timeout);
            GD.Print($"GUARDIAN RUSH ACTING COMPLETE {cases} actual committed paired attacks; original geometry, trajectory, damage, action clocks and weapon contact");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PrintErr(ex.ToString());GetTree().Quit(1);}
    }
}
