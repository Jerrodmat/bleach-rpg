using Godot;
using System.IO;

namespace Adventure;

public partial class BruteHingeCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/brute-hinge-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Brute hinge test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckBruteHinge();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckBruteHinge()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<3;sample++)
            {
                bool rear=sample!=1,finish=sample!=2;
                stage=sample==0?"rear finish":sample==1?"front finish":"rear ordinary";
                string seed=ProjectSettings.GlobalizePath("user://brute-hinge-"+sample+".json");
                var receipts=new int[Contracts.Count];receipts[0]=2;
                // Authored final checkpoint in isolated staged campaign.
                // Neither the full enemy HP nor any combat phase is injected.
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,Pages=5,
                    Realm=0,Cleared=3,Examined=new[]{true,true,true},ContractReceipts=receipts
                }));
                j=Journey.Load(seed);
                Need(j.Cleared==3&&j.CanPlayContract(8)&&j.ContractStep(8)==2&&!j.ContractCleared(8),"actual final checkpoint");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();
                if(sample==0)SetupNetwork();
                EquipStyle(1);
                await Frames(4);
                StartContract(8);
                Need(ContractActive&&contractStep==2&&contractTier==8,"actual authored contract resume");
                await Frames(4);
                var brute=foes.Single(f=>f.ContractKind==2);
                Need(brute.ContractElite&&brute.Hp==brute.Max&&brute.ContractStats.Name=="Crossing Brute","full real elite");
                // Isolate the authored wave from unrelated field patrols.
                foreach(var other in foes.Where(f=>f!=brute)){other.Hp=0;other.A.Root.Hide();}
                var origin=brute.A.Pos;
                body.Position=origin+Vector3.Back*1.25f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                time=10+40*sample;life=MaxLife;energy=100;guard=false;dodge=dash=ward=recovery=0;
                evadeUntil=perfectUntil=0;Array.Clear(cooldown);ResetFlow();focus=brute;
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(brute)&&ClearTownPath(body.Position,origin),"actual grounded front approach");
                async Task Tick(Vector3 motion=default)
                {
                    await Frames(1);
                    // Match actual attack approach and body collision. No
                    // assignment of position after the committed attack.
                    var v=Approach(motion,dt);v.Y=FlightSpeed(dt);body.Velocity=v;body.MoveAndSlide();
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    energy=Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);
                    if(body.IsOnFloor())flow.Land();
                    Contact();
                    if(brute.Hp>0)TickFoe(brute,dt);
                }
                async Task Until(Func<bool> done,int max,string why)
                {
                    for(int k=0;k<max&&!done();k++)await Tick();
                    Need(done(),why+" windup="+brute.Windup+" hp="+brute.Hp+" pos="+body.Position);
                }
                for(int k=0;k<60&&brute.Windup<=0;k++)await Tick();
                Need(brute.Windup>1.15f&&brute.Warning is {}&&ContractThreat(brute,body.Position),"actual committed 1.25s slam");
                var mark=brute.Warning!;
                var hinge=mark.GetNodeOrNull<MeshInstance3D>("BruteRearHinge");
                Need(baseline?hinge==null:hinge!=null,"actual warning-owned rear geometry");
                float commit=time;var center=brute.ContractCenter;float heading=brute.ContractHeading;
                var forward=Vector3.Forward.Rotated(Vector3.Up,heading);
                Need(ContractDamage(brute,30,brute.A.Pos+forward*2)==15&&
                    ContractDamage(brute,30,brute.A.Pos-forward*2)==30,"existing front/rear damage unchanged");
                if(rear)
                {
                    var destination=origin-forward*1.25f;
                    for(int k=0;k<45&&Flat(body.Position-destination).Length()>.1f;k++)
                        await Tick(Flat(destination-body.Position).Normalized()*6.4f);
                    Need(body.IsOnFloor()&&!ContractThreat(brute,body.Position)&&
                        Flat(body.Position-origin).Dot(forward)<-.8f&&brute.Windup>0,
                        "actual continuous physical rear approach within same tell");
                    if(!baseline)
                        Need(ContractThreatHint()?.Contains("Rear hinge")==true,"actual rear hint while safe");
                }
                float beforeLife=life;
                int steps=finish?3:2;
                for(int step=1;step<=steps;step++)
                {
                    await Until(()=>recovery<=0,60,"natural recovery");
                    Need(brute.Windup>0&&brute.ContractCenter==center&&brute.ContractHeading==heading,
                        "still same committed tell before actual basic "+step);
                    int hp=brute.Hp;InputStrike(0);
                    Need(pending?.Target==brute&&flow.Step==step&&!flow.Aerial&&!flow.Countering,
                        "actual grounded chain "+step);
                    await Until(()=>brute.Hp<hp,30,"actual accepted contact "+step);
                    Need(brute.Hp>0,"live brute after contact");
                    if(step<3)
                        Need(brute.Windup>0&&brute.Warning==mark,"normal contact does not break hinge");
                }
                bool interrupt=!baseline&&rear&&finish;
                if(interrupt)
                {
                    Need(time-commit<1.25f&&brute.Windup<=0&&brute.Warning==null&&brute.LastImpact==0&&life==beforeLife&&
                        Mathf.Abs(brute.Delay-2)<.04f&&Mathf.Abs(brute.BruteRestUntil-time-2)<.04f&&!brute.Exposed,
                        "actual accepted rear finisher stops live slam and starts ordinary 2s recovery");
                    await Frames(2);
                    Need(!IsInstanceValid(mark)&&!IsInstanceValid(hinge),"actual warning and hinge freed together");
                }
                else
                {
                    Need(brute.Windup>0&&brute.Warning==mark,"front/ordinary or legacy rear finisher cannot interrupt");
                    await Until(()=>brute.Windup<=0,100,"actual native slam resolves");
                    Need(brute.LastImpact>0&&brute.Warning==null&&
                        (rear?life==beforeLife:life<beforeLife),"actual real safe rear or damaged front impact");
                }
                float rest=brute.BruteRestUntil,restStart=time;var anchor=brute.A.Pos;
                Need(!brute.Exposed&&rest>time+1.9f&&rest<=time+2.04f,"same authored planted recovery no multiplier");
                // Walk away to test immovable regular recovery, then take
                // a natural next turn at close range. No clock injection.
                for(int k=0;k<55;k++)await Tick(-forward*6.4f);
                Need(brute.Windup==0&&brute.A.Pos.DistanceTo(anchor)<.03f&&!brute.Exposed,
                    "actual ordinary planted recovery while player leaves");
                var near=anchor+forward*1.8f;
                for(int k=0;k<180&&Flat(near-body.Position).Length()>.1f;k++)
                    await Tick(Flat(near-body.Position).Normalized()*6.4f);
                Need(time>=restStart+1.95f||brute.Windup==0,"no early next attack");
                if(sample==0)
                {
                    stage+=" actual first clear";
                    // Finish the full authored HP through accepted existing
                    // core casts, legal cooldowns and actual normal movement.
                    int tokens=j.ContractTokens(0);
                    int spins=0;
                    while(brute.Hp>0&&spins++<3600)
                    {
                        var d=Flat(brute.A.Pos-body.Position);
                        if(brute.Windup>0&&ContractThreat(brute,body.Position))
                        {
                            var lateral=Vector3.Forward.Rotated(Vector3.Up,brute.ContractHeading).Cross(Vector3.Up);
                            float sign=(body.Position-brute.A.Pos).Dot(lateral)<0?-1:1;
                            await Tick(lateral*sign*6.4f);continue;
                        }
                        if(recovery<=0&&energy>=10&&cooldown[0]<=0&&brute.A.Pos.DistanceTo(body.Position)<=20&&
                            ClearTownPath(body.Position,brute.A.Pos))Attack(1);
                        else if(recovery<=0&&d.Length()<=2.8f&&body.IsOnFloor())InputStrike(0);
                        await Tick(d.Length()>2.1f?d.Normalized()*6.4f:Vector3.Zero);
                        Need(!contractRetry&&life>0,"actual fight continues without knockout");
                    }
                    Need(brute.Hp<=0,"real full HP elite defeat");
                    TickContracts();
                    Need(!ContractActive&&j.ContractCleared(8)&&j.ContractStep(8)==0&&j.ContractTokens(0)==tokens+1&&j.OwnsBadge(1),
                        "actual original first-clear receipt/token and crossing bell");
                }
                GD.Print($"BRUTE HINGE {stage} mode={(baseline?"baseline":"candidate")} interrupt={interrupt} hp={life:F1} enemy={brute.Hp} commit={commit:F2}");
            }
            GD.Print("BRUTE HINGE COMPLETE");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}
