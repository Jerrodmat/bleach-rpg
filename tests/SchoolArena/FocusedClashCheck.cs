using Godot;
using System.IO;
using BleachRpg.Core.Combat;

namespace Adventure;

public partial class FocusedClashCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/focused-clash-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated focused-clash test.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckFocusedClash();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckFocusedClash()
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
            for(int sample=0;sample<4;sample++)
            {
                bool secondLock=sample==0,firstLock=sample==1,unlocked=sample==2,ineligible=sample==3;
                stage=secondLock?"real Tab second with two live warnings":firstLock?"real Tab first":
                    unlocked?"no focus original fallback":"real Tab second before its warning";
                const int tier=64;
                int[] receipts=new int[Contracts.Count];
                for(int t=8;t<tier;t+=2)receipts[(t-8)/2]=3;
                receipts[(tier-8)/2]=1;
                string seed=ProjectSettings.GlobalizePath("user://focused-clash-"+sample+".json");
                // Isolated original middle-wave checkpoint, not claims of
                // completing all prior contracts in this fixture.
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=64,Training=3,OriginStep=3,Realm=1,Cleared=3,
                    ContractReceipts=receipts
                }));
                j=Journey.Load(seed);
                Need(j.CanPlayContract(tier)&&j.ContractStep(tier)==1&&j.Level==64,"actual contract checkpoint");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(sample==0)SetupNetwork();
                await Frames(4);LoadContractWave(tier,1,true);await Frames(4);EquipStyle(0);
                var pack=foes.Where(f=>f.ContractKind>=0).ToArray();
                Need(pack.Length==2&&pack.All(f=>f.ContractKind==5&&f.Hp==f.Max&&
                    f.ContractStats==Contracts.Enemy(tier,5)),"actual full authored Gate Lancer pair");
                Foe first=pack[0],second=pack[1];
                foreach(var unrelatedFoe in foes.Where(f=>!pack.Contains(f))){unrelatedFoe.Hp=0;unrelatedFoe.A.Root.Hide();}
                var axis=Flat(second.A.Pos-first.A.Pos).Normalized();
                var middle=first.A.Pos.Lerp(second.A.Pos,.5f);
                Need(ClearTownPath(first.A.Pos,middle)&&ClearTownPath(second.A.Pos,middle)&&
                    ClearTownPath(first.A.Pos,second.A.Pos),"actual unobstructed authored lanes");
                // Single initial position between the actual authored pack.
                // All later motion and warning/contest timing use native
                // controller, no post-commit relocation or fake focus.
                body.Position=middle;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                time=10+40*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();yaw=Facing(axis);
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(first)&&Engaged(second),"actual grounded hostile pair");
                async Task Tick()
                {
                    await Frames(1);time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    energy=Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);
                    var v=Approach(Vector3.Zero,dt);v.Y=FlightSpeed(dt);
                    MoveExchange(dt,ref v);body.Velocity=v;body.MoveAndSlide();ResolveExchange();
                    if(body.IsOnFloor())flow.Land();
                    Contact();FollowUp();
                    foreach(var f in pack)if(f.Hp>0&&foes.Contains(f))TickFoe(f,dt);
                }
                async Task Until(Func<bool> done,int max,string why)
                {
                    for(int i=0;i<max&&!done();i++)await Tick();
                    Need(done(),why+" first="+first.Windup+" second="+second.Windup+" body="+body.Position);
                }
                await Until(()=>first.Windup>0,80,"actual initial Lancer warning");
                Need(InsideAttack(first)&&first.Warning!=null&&Mathf.Abs(first.Duration-.95f)<.001f,
                    "actual original first lane");
                if(!ineligible)
                {
                    await Until(()=>second.Windup>0,90,"actual permitted staggered overlap");
                    Need(first.Windup>0&&first.Windup<=.29f&&second.Windup>.9f&&
                        second.Warning!=null&&InsideAttack(first)&&InsideAttack(second),
                        "both genuinely eligible committed lanes at same instant");
                }
                else Need(second.Windup<=0&&second.Warning==null,"second actually has no live warning yet");
                if(!unlocked)
                {
                    yaw=Facing(firstLock?-axis:axis);
                    // The actual local aim and Tab handler choose the
                    // target; do not assign the focus or a fake reticle.
                    using var tab=new InputEventKey{Keycode=Key.Tab,Pressed=true};
                    _UnhandledInput(tab);
                    Need(focus==(firstLock?first:second)&&reticle is {Visible:true},
                        "real Tab selected the intended direction, id="+focus?.WorldId);
                }
                else Need(focus==null,"actual no-focus control");
                Foe expected=secondLock&&!baseline?second:first;
                Foe other=expected==first?second:first;
                var otherWarning=other.Warning;float otherLeft=other.Windup,otherImpact=other.LastImpact;
                var otherMark=other.ContractCenter;float otherHeading=other.ContractHeading;
                var targetWarning=expected.Warning;int targetHp=expected.Hp,otherHp=other.Hp;
                float hp=life,started=time,sp=energy;
                Need(FindClash().Target==expected&&!FindClash().Beam,"actual explicit-focus/fallback selection");
                var compare=ContestAgainst(expected,0);
                Need(compare.Close,"real legal timed weapon contest "+compare.FirstPower+"/"+compare.SecondPower);
                OfferClash();
                using var x=new InputEventKey{Keycode=Key.X,Pressed=true};
                Need(ClashInput(x)&&clash!=null&&clashFoe==expected&&!clash!.Match.Ranged,
                    "real X starts exact selected timed clash");
                Need(expected.Warning==null&&expected.Windup<=0&&targetWarning!=null&&
                    targetWarning.IsQueuedForDeletion()&&expected.Hp==targetHp&&
                    clashDamage==ContractAttack.Damage(expected.ContractKind,expected.ContractStats.Damage,false)&&
                    Mathf.Abs(energy-sp)<.001f,"only selected committed attack canceled, original raw and no weapon fee");
                Need(other.Warning==otherWarning&&other.Windup==otherLeft&&other.LastImpact==otherImpact&&
                    other.Hp==otherHp&&other.ContractCenter==otherMark&&other.ContractHeading==otherHeading,
                    "nonselected threat unchanged when X starts");
                var match=clash!.Match;
                for(int i=0;i<300&&clash!=null;i++)
                {
                    if(match.Beats.Contains(match.Tick))Need(ClashInput(x),"actual timed X");
                    TickClash();
                }
                Need(clash==null&&match.Result==ClashWinner.FighterA&&time==started&&life==hp&&
                    clashReady>time&&pending?.Target==expected&&flow.Countering,
                    "real original timed win and exact selected riposte, world clock frozen");
                Need(other.Warning==otherWarning&&other.Windup==otherLeft&&other.LastImpact==otherImpact&&
                    other.Hp==otherHp,"nonselected warning still live after actual selected clash");
                await Until(()=>expected.Hp<targetHp,60,"actual winning selected riposte");
                Need(other.Hp==otherHp,"real riposte damages chosen foe only, no phantom collateral");
                int dealt=targetHp-expected.Hp;
                if(!ineligible)
                {
                    float beforeOther=life,incoming=FieldAtPlayer().Incoming;
                    // Physical counter advance is real and stays inside the
                    // opposite lane. The other attack must still resolve with
                    // its original damage, not vanish with the clash.
                    Need(other.Warning==otherWarning&&other.Windup>0&&InsideAttack(other),
                        "other original lane still threatens actual player after riposte");
                    await Until(()=>other.LastImpact>otherImpact,120,"actual nonselected warning resolves");
                    Need(other.Warning==null&&other.Windup<=0&&
                        Mathf.Abs(beforeOther-life-other.ContractStats.Damage*incoming)<.09f&&
                        other.ContractCenter==otherMark&&other.ContractHeading==otherHeading&&other.Hp==otherHp,
                        "other genuine original hit remains; damage="+(beforeOther-life));
                }
                else Need(expected==first&&focus==second,
                    "unready focused foe never displaces the original valid warning");
                Need(j.ContractStep(tier)==1&&contractStep==1,"no reward/checkpoint bypass");
                GD.Print($"FOCUSED CLASH {stage} {(baseline?"old":"new")} focus={focus?.WorldId} "+
                    $"selected={expected.WorldId} other={other.WorldId} choiceRaw={clashDamage} realCounter={dealt} "+
                    $"otherImpact={other.LastImpact:F3} playerLoss={hp-life:F2}");
                await Frames(3);
            }
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong start=Time.GetTicksMsec();int count=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);count++;}
            while(count<4||Time.GetTicksMsec()-start<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio retired");
            GD.Print("FOCUSED CLASH COMPLETE 4");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}
