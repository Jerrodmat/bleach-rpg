using Godot;
using System;
using System.IO;
using System.Linq;

namespace Adventure;

public partial class GuardianCoverFlankCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/guardian-cover-flank-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://"))
            .StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated guardian cover-flank profile");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckGuardianCoverFlank();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckGuardianCoverFlank()
    {
        const float dt=1f/60f;
        bool old=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n=1){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<3;sample++)
            {
                bool narrow=sample==0,wide=sample==1;
                stage=narrow?"narrow native cover":wide?"wide native cover":"ordinary visible";
                string file=ProjectSettings.GlobalizePath("user://warden-"+sample+".json");
                File.WriteAllText(file,"""{"Route":2,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Realm":1,"Cleared":1,"Examined":[true,true,false],"Progress":[4,4,0]}""");
                j=Journey.Load(file);Need(j.Realm==1&&j.Route==2&&j.BossReady&&j.BossName=="Warden Shino","real guardian ready");
                j.StartTestRun();wardrobe=Wardrobe.Starter(2);Build();if(sample==0)SetupNetwork();
                await Frames(4);
                var f=Guardian??throw new InvalidOperationException("actual Warden missing");
                foreach(var other in foes.Where(x=>x!=f)){other.Hp=0;other.A.Root.Hide();}
                var origin=f.Home;
                f.A.Pos=origin;f.Delay=0;
                var dir=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(origin,origin+a*8)&&ClearTownPath(origin,origin+a*7+a.Cross(Vector3.Up)*3.6f)&&
                    ClearPhysicalMovementSegment(origin,origin+a.Cross(Vector3.Up)*5.8f)&&
                    ClearPhysicalMovementSegment(origin,origin-a.Cross(Vector3.Up)*5.8f));
                Need(dir!=Vector3.Zero,"actual open Warden approach and distinct lateral space");
                var target=origin+dir*7;
                void Place(Vector3 p){body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();}
                Place(target);focus=null;time=10+sample*60;life=MaxLife;energy=100;
                guard=false;ward=dodge=dash=recovery=0;Array.Clear(cooldown);evadeUntil=perfectUntil=0;
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(f)&&ClearTownPath(f.A.Pos,body.Position),"real grounded Warden encounter");

                async Task Tick(Vector3 motion=default)
                {
                    await Frames();time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    dodge-=dt;dash-=dt;ward-=dt;
                    var v=motion.LimitLength(6.4f);v.Y=FlightSpeed(dt);body.Velocity=v;body.MoveAndSlide();
                    if(body.IsOnFloor())flow.Land();
                    Contact();TickFoe(f,dt);
                }
                StaticBody3D Cover(float width)
                {
                    // Controlled proof obstacle, not a claim about a named
                    // production building. Native solid mask, 2.8m high.
                    var wall=new StaticBody3D{Name="GuardianCoverFixtureWall",CollisionLayer=1,CollisionMask=0,
                        Position=origin+dir*3.5f+Vector3.Up*1.4f,Rotation=Vector3.Up*Facing(dir)};
                    wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(width,2.8f,.75f)}});
                    AddChild(wall);return wall;
                }
                void CheckCover(StaticBody3D wall)
                {
                    using var q=PhysicsRayQueryParameters3D.Create(origin+Vector3.Up,body.Position+Vector3.Up,1,[body.GetRid()]);
                    using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
                    Need(hit.Count>0&&hit["collider"].AsGodotObject()==wall&&!ClearTownPath(origin,body.Position)&&
                        Engaged(f)&&body.IsOnFloor(),"actual wall blocks chest sight, player still engaged");
                }
                StaticBody3D? cover=null;
                if(narrow||wide)
                {
                    // A fresh, untouched guardian must not hunt from cover.
                    cover=Cover(narrow?3:24);await Frames();
                    CheckCover(cover);float hp=life;
                    for(int n=0;n<40;n++)await Tick();
                    Need(f.Mind.Turns==0&&f.Windup<=0&&f.A.Pos.DistanceTo(origin)<.02f&&life==hp,
                        "fresh blocked Warden unchanged");
                    cover.QueueFree();cover=null;await Frames();
                    // Existing home/stall delay is already expired; no
                    // injected pattern or prior encounter flag.
                    Need(ClearTownPath(f.A.Pos,body.Position),"real opening sight restored");
                }
                int firstWait=0;
                while(f.Windup<=0&&firstWait++<120)await Tick();
                Need(firstWait<120&&f.Mind.Turns==1&&f.AttackPlan==GuardianAttack.For(GuardianMove.FlashCut)&&
                    f.Warning!=null&&GuardianThreat(f,body.Position),"actual committed first FlashCut");
                var mark=f.Mark;var axis=f.StrikeAxis;
                var escape=body.Position+axis.Cross(Vector3.Up)*2.4f;
                Need(ClearTownPath(body.Position,escape),"actual unobstructed side route");
                float before=life;
                for(int n=0;n<90&&Flat(escape-body.Position).Length()>.08f&&f.Windup>0;n++)
                {
                    var d=Flat(escape-body.Position);
                    await Tick(d.Normalized()*Mathf.Min(6.4f,d.Length()/dt));
                }
                Need(!GuardianThreat(f,body.Position)&&f.Windup>0&&body.IsOnFloor(),"actual physical lateral dodge");
                int firstResolve=0;
                while(f.Windup>0&&firstResolve++<180)
                {
                    Need(f.Mark==mark&&f.StrikeAxis==axis,"original first tell never retargets");await Tick();
                }
                Need(firstResolve<180&&f.Windup<=0&&f.Warning==null,"actual first committed warning resolved");
                var attack=GuardianAttack.For(GuardianMove.FlashCut);
                Need(f.Mind.Turns==1&&life==before&&Mathf.Abs(f.OpenUntil-time-attack.Recovery)<.02f&&
                    Mathf.Abs(f.Delay-attack.Recovery-.6f)<.02f,"actual first miss creates original opening");
                float open=f.OpenUntil,ready=time+f.Delay;
                // Staged geometry to ensure identical collision and home
                // placement. The actual AI history and attack recovery
                // are preserved from the real first attack above.
                f.A.Pos=origin;Place(target);await Frames(2);
                body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                if(narrow||wide)
                {
                    cover=Cover(narrow?3:24);await Frames();
                    CheckCover(cover);
                    // Neither new cover movement nor attacks may consume
                    // the actual earlier recovery/open lease.
                    while(time<ready-dt-.001f)
                    {
                        await Tick();
                        Need(f.Mind.Turns==1&&f.Windup<=0&&f.A.Pos.DistanceTo(origin)<.025f&&
                            life==before&&f.OpenUntil==open,"actual blocked existing recovery kept unchanged");
                    }
                }
                int ticks=0;float travel=0;bool reacquired=false;
                Vector3 prev=f.A.Pos;
                while(f.Windup<=0&&ticks++<150)
                {
                    bool visible=ClearTownPath(f.A.Pos,body.Position);
                    await Tick();
                    float segment=f.A.Pos.DistanceTo(prev);
                    if(!visible)
                    {
                        Need(f.Windup<=0&&f.Mind.Turns==1&&life==before,
                            "never starts or damages during occluded movement");
                        if(segment>.00001f)
                        {
                            Need(segment<=3.9f*dt+.004f&&ClearPhysicalMovementSegment(prev,f.A.Pos),
                                "real bounded physical route, no tunneling or snap");
                            travel+=segment;
                        }
                    }
                    prev=f.A.Pos;
                    if(ClearTownPath(f.A.Pos,body.Position))reacquired=true;
                }
                if(narrow&&!old)
                {
                    Need(reacquired&&f.Windup>0&&f.Mind.Turns==2&&travel>2&&travel<=6.05f&&
                        f.AttackPlan==attack&&f.Warning!=null&&GuardianThreat(f,body.Position)&&life==before,
                        "actual brief physical flank gains sight then authors its original next warning");
                }
                else if(cover!=null)
                {
                    Need(!reacquired&&f.Windup<=0&&f.Mind.Turns==1&&travel<.025f&&
                        f.A.Pos.DistanceTo(origin)<.025f&&life==before,"legacy/wide unrouteable cover fallback retained");
                }
                else
                {
                    Need(reacquired&&f.Windup>0&&f.Mind.Turns==2&&f.AttackPlan==attack&&
                        f.Warning!=null&&GuardianThreat(f,body.Position)&&life==before,
                        "ordinary clear LOS commitment unchanged");
                }
                GD.Print($"GUARDIAN COVER {(old?"baseline":"candidate")} {stage} travel={travel:R} ticks={ticks} turns={f.Mind.Turns} acquired={reacquired} tell={f.Windup:R} hpLoss={before-life:R}");
                if(f.Windup>0)
                {
                    // The actual existing second tell still does its
                    // ordinary damage when the grounded target stands.
                    // Verify full authored warning duration and impact.
                    float hp=life;int n=0;
                    float incoming=FieldAtPlayer().Incoming;
                    while(f.Windup>0&&n++<180)await Tick();
                    Need(n<180&&Mathf.Abs(n*dt-attack.Tell)<=dt+.003f&&f.Warning==null&&
                        Mathf.Abs(hp-life-attack.Damage*incoming)<.04f,
                        "same existing warning and first contact after sight restored");
                    GD.Print($"GUARDIAN COVER actual contact {stage} ticks={n} loss={hp-life:R}");
                }
                if(cover!=null){cover.QueueFree();await Frames();}
            }
            GD.Print($"GUARDIAN COVER {(old?"BASELINE":"CANDIDATE")} COMPLETE narrow/wide/open");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}
