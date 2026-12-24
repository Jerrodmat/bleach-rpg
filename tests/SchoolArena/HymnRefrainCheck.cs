using Godot;
using System.IO;

namespace Adventure;

// Stage only into a disposable headless QA checkout of game/.
public partial class HymnRefrainCheck : Expedition
{
    public override void _Ready()
    {
        SetPhysicsProcess(false);
        var sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/hymn-refrain-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.Ordinal))
        {
            GD.PrintErr("Use an isolated headless Hymn sandbox.");GetTree().Quit(1);return;
        }
        Callable.From(()=>{_=CheckHymnRefrain();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckHymnRefrain()
    {
        const float dt=1f/60f;
        string stage="start";
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        async Task Frames(int count)
        {
            for(int i=0;i<count;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        static void W(bool down)
        {
            using var key=new InputEventKey{Keycode=Key.W,PhysicalKeycode=Key.W,Pressed=down};
            Input.ParseInputEvent(key);
        }
        static Vector3 Point(int beat,int index,float radius)
        {
            var p=SignatureProgress.Refuge(beat,index);
            return RaidSite+new Vector3(p.X,0,p.Y).Normalized()*radius;
        }
        try
        {
            bool requested=OS.GetCmdlineUserArgs().Contains("hymn-refrain");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string file=ProjectSettings.GlobalizePath("user://refrain.json");
            File.WriteAllText(file,System.Text.Json.JsonSerializer.Serialize(new{
                Route=2,Awakened=true,Level=100,Training=3,OriginStep=3,Realm=2,
                Cleared=3,Examined=new[]{true,true,true},RaidFlags=7
            }));
            j=Journey.Load(file);
            Need(j.Realm==2&&j.RaidCleared&&j.Cleared==3&&j.Awakened,"real Dread unlock");
            j.StartTestRun();wardrobe=Wardrobe.Starter(2);Build();SetupNetwork();await Frames(4);
            foreach(var other in foes){other.Hp=0;other.A.Root.Hide();}
            Need(OfferHymnRefrain==requested,"flag and solo gates");
            StartHymnRefrain();Need(!RaidActive,"no Footwork bypass");
            Need(j.EquipMovement(new MovementBuild(0,0,1,0)),"Footwork trained");
            StartRaid(true);
            Need(RaidActive&&raid.Dread&&hymnRefrain==null&&hymnNextRefuge!=null&&
                !raidArena.GetChildren().Any(n=>n.Name.ToString().StartsWith("RefrainMark")),
                "ordinary StartRaid unchanged even with flag");
            ResetRaid();await Frames(2);
            if(!requested)
            {
                StartHymnRefrain();Need(!RaidActive,"flag off rejects direct optional entry");
                GD.Print("COMBAT-02 STOCK PASS");
            }

            async Task Tick(Vector3 planar=default)
            {
                await Frames(1);
                time+=dt;dash-=dt;dodge-=dt;ward-=dt;recovery-=dt;
                if(recovery<AttackBeat.KeyTolerance)recovery=0;
                for(int i=0;i<cooldown.Length;i++)cooldown[i]=Mathf.Max(0,cooldown[i]-dt);
                energy=Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);
                footwork.Tick(dt);
                var v=Approach(dodge>0?StepVelocity(dt,MovementInput()):planar,dt);
                v.Y=FlightSpeed(dt);
                if(dodge>0)v=PursuitVelocity(dt,v);
                var before=body.Position;
                body.Velocity=v;body.MoveAndSlide();
                if(body.IsOnFloor())flow.Land();
                AfterMovement(before,dt);Contact();TickRaid(dt);
            }
            async Task Walk(Vector3 dest)
            {
                for(int k=0;k<180&&Flat(dest-body.Position).Length()>.08f;k++)
                    await Tick(Flat(dest-body.Position).Normalized()*6.4f);
                Need(Flat(dest-body.Position).Length()<.2f&&body.IsOnFloor(),"walked to "+dest+" from "+body.Position);
            }
            async Task WaitFor(Func<bool> condition,int max=180)
            {
                for(int k=0;k<max&&!condition();k++)await Tick();
                Need(condition(),"timeout in "+raidView+" at "+body.Position);
            }
            async Task Resolve(RaidPhase next,float duration)
            {
                var prior=raidView;
                await WaitFor(()=>raidView!=prior);
                Need(raidView.Phase==next&&time>=prior.Until&&time-prior.Until<dt+.001f&&
                    Mathf.Abs(raidView.Until-time-duration)<.001f,"real deadlines "+prior+" to "+raidView);
            }

            for(int sample=0;requested&&sample<3;sample++)
            {
                bool miss=sample==1,red=sample==2;
                stage=miss?"left the mark":red?"red at impact":"paid return";
                time=20+sample*60;ResetFlow();life=MaxLife;energy=100;guard=false;
                ward=dash=dodge=recovery=evadeUntil=perfectUntil=0;Array.Clear(cooldown);
                StartHymnRefrain();
                var boss=raidBoss??throw new InvalidOperationException("missing boss");
                var run=hymnRefrain??throw new InvalidOperationException("missing run");
                Need(raid.Dread&&boss.Hp==64000&&boss.Max==64000&&run.Marks.All(m=>!m.Visible),
                    "original full Dread and hidden marks");
                body.Position=SealSite(0);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                await Tick();Need(raidView.Lights==1&&raidView.Phase==RaidPhase.Seals,"native first seal");
                await Walk(SealSite(1));
                Need(raidView.Phase==RaidPhase.Retreat&&raidWave.Visible&&run.Marks.All(m=>m.Visible)&&
                    run.Marks.All(m=>!DreadThreat(RaidPhase.Retreat,0,m.Position)),"three legal wave choices");
                float hp=life;
                await Walk(Point(0,1,6.5f));
                Need(raidView.Phase==RaidPhase.Retreat&&RaidHint()!.Contains("Hold violet")&&
                    ((ShaderMaterial)run.Marks[1].MaterialOverride).GetShaderParameter("held").AsBool(),
                    "native Retreat hold");
                if(miss)await Walk(Point(0,1,8));
                await Resolve(RaidPhase.Echo,1.85f);
                Need(life==hp&&raidEcho is {Visible:true}&&!raidWave.Visible&&run.Choice==(miss?-1:1)&&
                    run.Marks.Count(m=>m.Visible)==(miss?0:1),"impact sample and actual first echo");
                await Walk(red?RaidSite:Point(0,1,4.05f));
                Need(raidView.Phase==RaidPhase.Echo&&RaidDamage(1,body.Position)==0&&
                    DreadThreat(RaidPhase.Echo,0,body.Position)==red,"real shield and current mask");
                await Resolve(RaidPhase.Exposed,4.5f);
                Need(run.Marks.All(m=>!m.Visible)&&raidEcho is {Visible:false}&&boss.Hp==64000,
                    "native shield opening");
                if(miss||red)
                {
                    float loss=red?540*FieldAtPlayer().Incoming:0;
                    Need(Mathf.Abs(hp-life-loss)<.08f&&run.ReturnUntil==0&&!HymnReturnReady(run),
                        "safe miss or full hit grants no assist");
                    GD.Print($"COMBAT-02 {stage} loss={hp-life:F2} PASS");
                }
                else
                {
                    Need(life==hp&&Mathf.Abs(run.ReturnUntil-time-.7f)<.001f&&HymnReturnReady(run)&&
                        RaidHint()!.Contains("W + Shift")&&!CanPursue&&counterTarget==null,
                        "one trained assist with no precision or shared pursuit state");
                    float until=raidView.Until,lease=run.ReturnUntil;
                    int movement=j.MovementXp;
                    focus=null;yaw=Facing(body.Position-boss.A.Pos);
                    W(true);await Frames(1);
                    Need(MovementInput()==System.Numerics.Vector2.UnitY,"real W input");
                    energy=StepCost-1;PressShift();ReleaseShift();
                    Need(dodge<=0&&run.ReturnUntil==lease&&!RaidHint()!.Contains("W + Shift"),
                        "short on spirit does not spend the return");
                    energy=100;int cost=StepCost;
                    PressShift();ReleaseShift();W(false);
                    Need(HeightStep&&!Pursuing&&run.ReturnUntil==0&&dash>0&&energy==100-cost&&
                        perfectUntil<=time&&flow.CounterUntil<=time&&pursuitTarget==null&&boss.Hp==64000,
                        "real paid W + Shift without chase bonus or damage");
                    await WaitFor(()=>dodge<=0,32);
                    float gap=body.Position.DistanceTo(boss.A.Pos);
                    Need(Mathf.Abs(gap-1.6f)<.2f&&j.MovementXp==movement&&raidView.Until==until,
                        "swept return at native stop distance "+gap);
                    focus=boss;
                    InputStrike(0);
                    Need(pending?.Target==boss&&!flow.Countering,"ordinary LMB");
                    await WaitFor(()=>boss.Hp<64000,40);
                    int dealt=64000-boss.Hp;
                    Need(dealt>0&&raidView.Until==until&&raidContributors.Contains(1),"native accepted hit");
                    await WaitFor(()=>recovery<=0,80);

                    // Focused phase staging. The gate itself is crossed by a
                    // paid native art. This fixture does not claim a full win.
                    stage="late three marks";
                    boss.Hp=boss.Max/2+1;Attack(1);
                    Need(boss.Hp==32000&&raidView.Second&&raidView.Phase==RaidPhase.Seals&&
                        run.ReturnUntil==0&&run.Choice<0,"actual half gate resets the answer");
                    await Walk(SealSite(0));await Walk(SealSite(1));
                    Need(raidView.Phase==RaidPhase.Gather&&run.Marks.All(m=>m.Visible)&&
                        run.Marks.All(m=>!DreadThreat(RaidPhase.Gather,0,m.Position)),"safe gather choices");
                    await Walk(Point(0,0,1.35f));
                    await Resolve(RaidPhase.Echo,1.85f);
                    Need(run.Choice==0&&raidView.Echo==0&&HymnNextCue()==null&&life==hp,"first late echo");
                    await Walk(Point(0,0,4.05f));
                    var next=HymnNextCue()??throw new InvalidOperationException("gold preview missing");
                    Need(DreadThreat(RaidPhase.Echo,0,next)&&!DreadThreat(RaidPhase.Echo,1,next)&&
                        RaidHint()!.Contains("After echo")&&!run.Marks.Any(m=>m.Visible&&
                            Flat(m.Position-next).Length()<.5f),"gold is future only");
                    await Resolve(RaidPhase.Echo,1.85f);
                    var now=run.Marks.Single(m=>m.Visible);
                    Need(raidView.Echo==1&&HymnNextCue()==null&&Flat(now.Position-next).Length()<.02f&&
                        Mathf.Abs(now.Position.Y-body.Position.Y-.16f)<.001f,"gold rotates into actual current mark");
                    await Walk(next);await Resolve(RaidPhase.Exposed,4.5f);
                    Need(life==hp&&HymnReturnReady(run)&&boss.Hp==32000,"clean late commitment");

                    // Inject a simultaneous real defense at the resolver to
                    // test priority without creating a new production hit.
                    guard=true;Need(flow.RaiseGuard(time),"guard ready");Hurt(1,boss);guard=false;
                    float counter=flow.CounterUntil;
                    Need(counterTarget==boss&&counter>time&&life==hp&&!HymnReturnReady(run)&&
                        !RaidHint()!.Contains("W + Shift"),"preexisting precision owns input");
                    W(true);await Frames(1);PressShift();ReleaseShift();W(false);
                    Need(dodge>0&&!HeightStep&&!Pursuing&&flow.CounterUntil==counter&&run.ReturnUntil>time,
                        "ordinary step while priority is active");
                    await WaitFor(()=>time>=counter,100);
                    Need(!HymnReturnReady(run)&&raidView.Phase==RaidPhase.Exposed&&run.ReturnUntil<time,
                        "no extension or late return");
                    GD.Print($"COMBAT-02 ROUTE PASS gap={gap:F2} cost={cost} LMB={dealt} preview={next} precision=preserved");
                }
                ResetRaid();await Frames(24);
                Need(hymnRefrain==null&&run.Marks.All(m=>!GodotObject.IsInstanceValid(m)),"arena-owned cleanup");
            }
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            await Frames(18);audio.QueueFree();await Frames(6);
            GD.Print("COMBAT-02 COMPLETE");GetTree().Quit();
        }
        catch(Exception e){W(false);GD.PushError(stage+" "+e);GetTree().Quit(1);}
    }
}
