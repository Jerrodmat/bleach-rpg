using Godot;
using System.IO;

namespace Adventure;

public partial class ChimeLinkCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/chime-link-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Chime link test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckChimeLink();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckChimeLink()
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
            for(int sample=0;sample<2;sample++)
            {
                bool lure=sample==0;
                stage=lure?"actual bait and re-link":"actual direct hit and re-link";
                string seed=ProjectSettings.GlobalizePath("user://chime-link-"+sample+".json");
                var receipts=new int[Contracts.Count];
                for(int i=0;i<6;i++)receipts[i]=3;receipts[6]=2;
                // Staged authored tier 20 final checkpoint, with full real
                // enemy HP. No injected phase, timer, owner or displacement.
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=20,Training=3,OriginStep=3,Pages=5,
                    Realm=0,Cleared=3,Examined=new[]{true,true,true},ContractReceipts=receipts
                }));
                j=Journey.Load(seed);
                Need(j.CanPlayContract(20)&&j.ContractStep(20)==2&&!j.ContractCleared(20),"actual staged t20 final checkpoint");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();
                if(sample==0)SetupNetwork();
                EquipStyle(1);await Frames(4);StartContract(20);await Frames(4);
                Need(ContractActive&&contractTier==20&&contractStep==2,"actual authored contract resumed");
                var brute=foes.Single(f=>f.ContractKind==2);
                var moth=foes.Single(f=>f.ContractKind==1);
                Need(brute.ContractElite&&brute.Hp==brute.Max&&moth.Hp==moth.Max&&
                    brute.A.Pos.DistanceTo(moth.A.Pos)==5&&moth.Tether!=null,"actual full elite+support pack");
                foreach(var other in foes.Where(f=>f!=brute&&f!=moth)){other.Hp=0;other.A.Root.Hide();}
                var origin=lure?brute.A.Pos+Vector3.Left*11:brute.A.Pos+Vector3.Back*6.5f;
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                time=10+100*sample;life=MaxLife;energy=100;guard=false;dodge=dash=ward=recovery=0;
                evadeUntil=perfectUntil=0;Array.Clear(cooldown);ResetFlow();focus=brute;
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&ClearTownPath(body.Position,brute.A.Pos)&&
                    ClearTownPath(body.Position,moth.A.Pos),"real grounded road and initial LOS");
                float Gap()=>moth.A.Pos.DistanceTo(brute.A.Pos);
                bool LinkGeometry()=>Gap()<8&&ClearTownPath(brute.A.Pos,moth.A.Pos);
                bool Gold()=>moth.Tether is {Visible:true} wire&&
                    ((StandardMaterial3D)wire.MaterialOverride).AlbedoColor.R>.95f;
                int ShieldedDamage()=>ContractDamage(brute,40,brute.A.Pos-
                    Vector3.Forward.Rotated(Vector3.Up,brute.ContractHeading)*2);
                async Task Tick(Vector3 motion=default)
                {
                    await Frames(1);
                    var v=Approach(motion,dt);v.Y=FlightSpeed(dt);body.Velocity=v;body.MoveAndSlide();
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    energy=Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);
                    if(body.IsOnFloor())flow.Land();
                    Contact();
                    if(brute.Hp>0)TickFoe(brute,dt);
                    if(moth.Hp>0)TickFoe(moth,dt);
                    Need(life>0&&!contractRetry,"native combat continuous");
                }
                Vector3 Avoid()
                {
                    if(brute.Hp>0&&brute.Windup>0&&ContractThreat(brute,body.Position))
                    {
                        var side=Vector3.Forward.Rotated(Vector3.Up,brute.ContractHeading).Cross(Vector3.Up);
                        return side*((body.Position-brute.A.Pos).Dot(side)<0?-6.4f:6.4f);
                    }
                    if(moth.Hp>0&&moth.Windup>0&&ContractThreat(moth,body.Position))
                        return Flat(body.Position-moth.A.Pos).Normalized()*6.4f;
                    return Vector3.Zero;
                }
                await Tick();
                Need(TetherTarget(moth)==brute&&ShieldedDamage()==30&&moth.Tether!.Visible&&
                    moth.TetherRange!.Visible&&!Gold(),"actual initial visual and exact original 25% shield");
                float deadline;
                if(lure)
                {
                    // The original wounded elite chases faster; the full-HP
                    // Moth stays near its home until the player is in range.
                    // Wound with one real precision core hit, then bait it.
                    int hp=brute.Hp,mhp=moth.Hp;focus=brute;Attack(1);
                    Need(brute.Hp<hp&&brute.Hp>0&&moth.Hp==mhp&&moth.TetherUntil==0,
                        "actual target-only protected elite hit, no direct moth mute");
                    bool stretched=false;
                    for(int i=0;i<240&&LinkGeometry();i++)
                    {
                        await Tick();
                        if(Gap()>=6.5f&&Gap()<8)
                        {
                            stretched=true;
                            Need(Gold()==!baseline,"actual tension cue only in new solo mode");
                        }
                    }
                    Need(stretched&&Gap()>=8&&ClearTownPath(brute.A.Pos,moth.A.Pos)&&
                        TetherTarget(moth)==null&&moth.Hp==mhp&&ShieldedDamage()==40,
                        "actual original eight-metre boundary crossed from live chase");
                    deadline=moth.TetherUntil;
                    Need(baseline?!moth.TetherMuted&&deadline==0:
                        moth.TetherMuted&&Mathf.Abs(deadline-time-3)<.05f&&!moth.Tether!.Visible&&!moth.TetherRange!.Visible,
                        "real geometry snap consumes the same 3s mute only in candidate");
                    if(!baseline)Need(ContractThreatHint()?.Contains("Thread snapped")==true,
                        "actual visible snap countdown");
                    float split=Gap();
                    // Re-enter from the actual road by normal walking only.
                    // A passive old dynamic tether reattaches immediately;
                    // candidate remains muted until the original deadline.
                    for(int k=0;k<160&&!LinkGeometry();k++)
                    {
                        var direction=Flat(moth.A.Pos-body.Position).Normalized()*6.4f;
                        await Tick(direction);
                    }
                    Need(LinkGeometry()&&moth.Hp==mhp&&Gap()<8,"actual walking brings same enemies back into tether range");
                    if(!baseline)Need(time<deadline&&moth.TetherMuted&&TetherTarget(moth)==null&&ShieldedDamage()==40,
                        "actual re-entry during snap window cannot reacquire early");
                    else Need(TetherTarget(moth)==brute&&ShieldedDamage()==30,
                        "legacy actual immediate reacquisition after movement");
                    GD.Print($"CHIME actual lure split={split:F2} rejoin={Gap():F2} muteLeft={Mathf.Max(0,deadline-time):F2}");
                }
                else
                {
                    int hp=moth.Hp;focus=moth;Attack(1);
                    Need(moth.Hp<hp&&moth.Hp>0&&moth.TetherMuted&&TetherTarget(moth)==null&&
                        ShieldedDamage()==40&&Mathf.Abs(moth.TetherUntil-time-3)<.01f,
                        "actual direct hit still spends exact legacy 3s mute");
                    deadline=moth.TetherUntil;
                }
                if(!baseline||!lure)
                {
                    for(int k=0;k<240&&time<deadline;k++)
                    {
                        Vector3 direction=Avoid();
                        if(direction==Vector3.Zero)
                        {
                            var mid=brute.A.Pos.Lerp(moth.A.Pos,.5f)+Vector3.Back*2.8f;
                            var d=Flat(mid-body.Position);
                            if(d.Length()>.5f)direction=d.Normalized()*6.4f;
                        }
                        await Tick(direction);
                        if(time<deadline)Need(moth.TetherUntil==deadline&&TetherTarget(moth)==null&&ShieldedDamage()==40,
                            "no rearm or extension before original deadline");
                    }
                    for(int k=0;k<100&&!LinkGeometry();k++)
                        await Tick(Flat(moth.A.Pos-body.Position).Normalized()*6.4f);
                    Need(time>=deadline&&LinkGeometry()&&!moth.TetherMuted&&TetherTarget(moth)==brute&&
                        ShieldedDamage()==30&&moth.Tether!.Visible,"actual legacy shield rearmed after original lease");
                }
                if(lure)
                {
                    stage+=" full real contract victory";
                    int tokens=j.ContractTokens(0),spins=0;
                    while((brute.Hp>0||moth.Hp>0)&&spins++<5400)
                    {
                        var enemy=moth.Hp>0?moth:brute;
                        focus=enemy;
                        var escape=Avoid();
                        if(escape!=Vector3.Zero){await Tick(escape);continue;}
                        var d=Flat(enemy.A.Pos-body.Position);
                        float range=enemy.A.Pos.DistanceTo(body.Position);
                        if(recovery<=0&&energy>=10&&cooldown[0]<=0&&range<=20&&ClearTownPath(body.Position,enemy.A.Pos))Attack(1);
                        else if(recovery<=0&&energy>=40&&cooldown[3]<=0&&range<=8&&ClearTownPath(body.Position,enemy.A.Pos))Attack(4);
                        else if(recovery<=0&&d.Length()<=2.8f&&body.IsOnFloor())InputStrike(0);
                        await Tick(d.Length()>2.1f?d.Normalized()*6.4f:Vector3.Zero);
                    }
                    Need(brute.Hp<=0&&moth.Hp<=0,"actual full HP defeat of both authored foes");
                    TickContracts();
                    Need(!ContractActive&&j.ContractCleared(20)&&j.ContractStep(20)==0&&j.ContractTokens(0)==tokens+1,
                        "actual original final receipt and one token");
                }
                GD.Print($"CHIME LINK {stage} mode={(baseline?"baseline":"candidate")} complete hp={life:F1}");
            }
            GD.Print("CHIME LINK COMPLETE");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}
