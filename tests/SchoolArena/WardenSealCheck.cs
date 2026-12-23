using Godot;
using System.IO;
namespace Adventure;

public partial class WardenSealCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/warden-seal-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Warden seal test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckWardenSeal();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckWardenSeal()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        string SealHud()=>typeof(AdventureHud).GetField("GuardianSealHint")?.GetValue(hud) as string??"";
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<4;sample++)
            {
                bool combo=sample==0,parry=sample==1,wait=sample==2,gate=sample==3;
                string label=combo?"finisher":parry?"precision counter":wait?"wait and alternate art":"actual health gate and victory";
                stage=label+" setup";
                string seed=ProjectSettings.GlobalizePath("user://warden-seal-"+sample+".json");
                // Isolated authored BossReady checkpoint, not a campaign
                // claim. The actual guardian HP and phases are never set.
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=gate?5:1,Awakened=true,Level=gate?60:8,Training=3,OriginStep=3,
                    Realm=1,Cleared=1,Examined=new[]{true,true,false},Progress=new[]{0,4,0}
                }));
                j=Journey.Load(seed);Need(j.BossReady&&j.Realm==1&&j.Cleared==1,"actual staged Warden readiness");
                j.StartTestRun();wardrobe=Wardrobe.Starter(j.Route);Build();
                if(sample==0)SetupNetwork();
                if(!gate)EquipStyle(1); // existing legal one-handed style, not a modified attack clock
                await Frames(4);
                var boss=Guardian??throw new InvalidOperationException("missing actual Warden");
                Need(boss.Hp==boss.Max&&boss.Max==Balance.FoeHp(1,true,true)&&!Online,"actual full authored boss");
                foreach(var other in foes.Where(x=>x!=boss)){other.Hp=0;other.A.Root.Hide();}
                var aim=Vector3.Back;
                // One encounter start position, all combat contacts and later
                // movement are genuine. Never assign guardian HP/phase.
                body.Position=boss.Home+aim*(gate?7.5f:2.4f);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                time=10+40*sample;life=MaxLife;energy=100;
                guard=false;ward=dodge=dash=recovery=0;evadeUntil=perfectUntil=0;
                Array.Clear(cooldown);ResetFlow();focus=boss;
                bool holding=false;
                async Task Tick(Vector3 motion=default)
                {
                    await Frames(1);
                    body.Velocity=motion+Vector3.Down*2;body.MoveAndSlide();
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    guard=holding&&energy>0&&dodge<=0;
                    energy=Mathf.Min(100,energy+dt*(guard?2:11)*FieldAtPlayer().Regen);
                    Contact();
                    if(boss.Hp>0)TickFoe(boss,dt);
                }
                async Task Until(Func<bool> done,int n,string why)
                {for(int k=0;k<n&&!done();k++)await Tick();Need(done(),why+" at "+body.Position+" hp="+boss.Hp);}
                async Task WalkTo(Vector3 p,float close=.5f)
                {
                    for(int k=0;k<200&&Flat(p-body.Position).Length()>close;k++)
                        await Tick(Flat(p-body.Position).Normalized()*6.4f);
                    Need(Flat(p-body.Position).Length()<close+.3f&&body.IsOnFloor(),"actual grounded walk to "+p);
                }
                await Frames(1);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&ClearTownPath(body.Position,boss.A.Pos),"actual clear floor and Warden range");
                int coins=j.Coins,xp=j.Xp,level=j.Level;
                float start=time;
                int before=boss.Hp;Attack(1);
                Need(boss.Hp<before&&boss.Hp>SignatureProgress.Gate(boss.Max)&&
                    boss.SealedSlot==1&&Mathf.Abs(boss.SealUntil-start-7)<.002f&&
                    Mathf.Abs(boss.NextArt-start-10)<.002f&&SealedSlot==(baseline?1:0),
                    "real offensive art commits old absolute seal/cooldown; actual lock reflects mode");
                float expires=boss.SealUntil,nextSeal=boss.NextArt;
                MeshInstance3D? mark=null;
                if(!baseline)
                {
                    mark=boss.A.Root.GetChildren().OfType<MeshInstance3D>().Single(m=>m.Name.ToString()=="WardenSeal_Priming");
                    UpdateHud();
                    Need(SealHud().Contains("priming")&&SealedSlot==0,
                        "actual gold pending art and independent HUD, key not locked");
                }

                if(combo)
                {
                    stage="real unsealed three-hit combo";
                    for(int step=1;step<=3;step++)
                    {
                        await Until(()=>recovery<=0,80,"actual natural strike recovery");
                        int hp=boss.Hp;InputStrike(0);
                        Need(pending?.Target==boss&&flow.Step==step&&!flow.Countering&&!flow.Aerial,"actual basic chain "+step);
                        await Until(()=>boss.Hp<hp,60,"actual confirmed combo contact "+step);
                        if(step<3)
                        {
                            Need(boss.SealUntil==expires&&(baseline||SealedSlot==0),"opener/middle cannot break seal");
                            if(!baseline&&boss.Windup>0)
                            {
                                UpdateHud();Need(hud.GuardianHint.Length>0&&SealHud().Contains("priming"),
                                    "actual active boss danger and seal readable independently");
                            }
                        }
                    }
                    Need(time-start<1.35f&&boss.SealUntil==0&&SealedSlot==0&&cooldown[0]<=0&&boss.NextArt==nextSeal,
                        "actual third hit breaks within primer and existing cooldown refresh");
                }
                else if(parry)
                {
                    stage="actual last-moment parry and counter break";
                    await Until(()=>boss.Windup>0,40,"actual Warden committed attack");
                    Need(boss.AttackPlan.Move==GuardianMove.DrawCut&&GuardianThreat(boss,body.Position),"actual close Iai threatened");
                    await Until(()=>boss.Windup<=.066f,150,"actual final parry window");
                    GuardCancel();holding=true;
                    float hp=life;
                    await Until(()=>boss.Windup<=0,20,"actual parry resolves");
                    holding=false;guard=false;
                    Need(life==hp&&counterTarget==boss&&flow.CounterUntil>time&&boss.OpenUntil>time,
                        "actual precision defense and existing ordinary punish");
                    float open=boss.OpenUntil;
                    int bhp=boss.Hp;InputStrike(0);
                    Need(flow.Countering&&flow.Step==3&&pending?.Target==boss,"actual same-source counter");
                    await Until(()=>boss.Hp<bhp,60,"actual confirmed counter contact");
                    Need(time-start<1.35f&&boss.SealUntil==0&&SealedSlot==0&&cooldown[0]<=0&&
                        boss.OpenUntil==open&&boss.NextArt==nextSeal,"actual counter breaks primer without extending normal opening");
                }
                else if(wait)
                {
                    stage="choose another art, let original key lock";
                    await Until(()=>recovery<=0,60,"actual alternative art ready");
                    int hp=boss.Hp;Attack(2);
                    Need(boss.Hp<hp&&boss.SealedSlot==1&&boss.SealUntil==expires&&boss.NextArt==nextSeal,
                        "actual other art does not reprime or change committed key");
                    holding=true;GuardCancel(); // real early hold, not a timely counter
                    await Until(()=>time>=start+1.35f,160,"absolute priming deadline");
                    Need(SealedSlot==1&&boss.SealUntil==expires&&boss.NextArt==nextSeal,
                        "actual lock begins inside old lease");
                    if(!baseline)
                    {
                        UpdateHud();
                        Need(mark!.Name.ToString()=="WardenSeal_Active"&&SealHud().Contains("sealed"),
                            "actual violet active mark and independent lease HUD");
                    }
                    await Until(()=>cooldown[0]<=0,160,"actual original key cooldown expired while sealed");
                    holding=false;guard=false;
                    int blockedHp=boss.Hp;float sp=energy;
                    Attack(1);
                    Need(boss.Hp==blockedHp&&energy==sp&&cooldown[0]<=0,
                        "actual active sealed key rejects cast before SP or cooldown");
                    Attack(4);
                    Need(boss.Hp<blockedHp&&energy<sp&&boss.SealUntil==expires&&boss.NextArt==nextSeal,
                        "actual different unsealed key remains legal");
                    // Walk away along the clear central road while maintaining
                    // actual engagement. No timer/position skip for expiry.
                    stage="old absolute expiry";
                    for(int k=0;k<420&&time<expires;k++)
                    {
                        Need(Engaged(boss)&&boss.SealUntil==expires,"still same active encounter/lease");
                        var away=Flat(body.Position-boss.A.Pos).Normalized();
                        float gap=Flat(body.Position-boss.A.Pos).Length();
                        Vector3 motion=gap<9?away*6.4f:Vector3.Zero;
                        if(boss.Windup>0&&GuardianThreat(boss,body.Position)&&
                            boss.AttackPlan.Shape!=GuardianShape.Disc)motion=boss.StrikeAxis.Cross(Vector3.Up)*6.4f;
                        if(boss.Windup>0&&GuardianThreat(boss,body.Position)&&
                            boss.AttackPlan.Shape==GuardianShape.Disc)motion=away*6.4f;
                        await Tick(motion);
                        Need(j.Cleared==1&&boss.Hp>SignatureProgress.Gate(boss.Max),"no phase/reward bypass");
                    }
                    Need(time>=expires&&SealedSlot==0,"actual original absolute expiry unlocks key");
                }
                else
                {
                    stage="actual health gate clears primed seal";
                    await Until(()=>recovery<=0,60,"actual strong art recovery");
                    Attack(4);
                    Need(boss.Hp==SignatureProgress.Gate(boss.Max)&&boss.SignatureLocked&&
                        boss.SealUntil==0&&SealedSlot==0&&j.Cleared==1&&j.Coins==coins,
                        "actual original 55% gate clears pending/active seal, no early reward");
                    for(int beat=0;beat<2;beat++)
                    {
                        Need(boss.SignatureLocked&&boss.SignatureBeat==beat,"actual lattice beat");
                        var target=Enumerable.Range(0,4).Select(i=>{
                            float a=i*Mathf.Pi*.5f+(beat==0?Mathf.Pi*.25f:0);
                            return boss.A.Pos+new Vector3(Mathf.Sin(a)*5,0,Mathf.Cos(a)*5);
                        }).Where(p=>!SignatureThreat(p,boss.A.Pos,beat)&&ClearTownPath(body.Position,p))
                        .OrderBy(p=>Flat(p-body.Position).LengthSquared()).First();
                        float hp=life;
                        await WalkTo(target);
                        await Until(()=>!boss.SignatureLocked||boss.SignatureBeat!=beat,160,"actual lattice avoided");
                        Need(Mathf.Abs(life-hp)<.08f,"actual no signature damage");
                    }
                    Need(boss.SignatureUntil<0&&boss.Hp==SignatureProgress.Gate(boss.Max),"original stagger/damage gate");
                    stage="actual legitimate Warden victory and reward";
                    focus=boss;
                    await Until(()=>recovery<=0&&cooldown[0]<=0,60,"actual legal first punish");
                    Attack(1);
                    if(boss.Hp>0)
                    {
                        await Until(()=>recovery<=0,60,"actual legal second punish");
                        Attack(2);
                    }
                    Need(boss.Hp<=0&&j.Cleared==2&&j.CanTravel(2)&&j.Coins==coins+60&&j.Xp==xp+92&&j.Level==level&&j.TrophyRank(1)==1,
                        "actual original Warden 92XP/60 coins and next realm; no artificial HP");
                }
                await Frames(3);
                if(!baseline)Need(!IsInstanceValid(mark),"single owned seal mark clears on break, expiry or signature");
                GD.Print($"WARDEN SEAL {(baseline?"BASELINE":"PASS")} {label} elapsed={time-start:F2}s");
            }
            GD.Print(baseline?"WARDEN SEAL BASELINE COMPLETE 4":"WARDEN SEAL COMPLETE 4");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError("WARDEN SEAL FAILED "+stage+": "+e);GetTree().Quit(1);}
    }
}
