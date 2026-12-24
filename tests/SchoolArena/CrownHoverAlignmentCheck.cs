using Godot;
using System.IO;
namespace Adventure;

public partial class CrownHoverAlignmentCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/crown-hover-alignment-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated headless Crown hover alignment profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);
        Callable.From(CheckCrownHoverAlignment).CallDeferred();
    }
}

public partial class Expedition
{
    protected async void CheckCrownHoverAlignment()
    {
        const float dt=1f/60;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("Crown hover: "+why);}
        async Task Frames(int n=3){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        // Execute the real local Expedition physics, body MoveAndSlide,
        // flight controller, spirit drain, encounter AI and impact path at
        // each native tick; no direct damage/telegraph or flight-state setter.
        async Task Tick(){await Frames(1);_PhysicsProcess(dt);}
        void Tap(Key key)=>_UnhandledInput(new InputEventKey{Keycode=key,Pressed=true});
        async Task HoldSpace(bool down)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=Key.Space,PhysicalKeycode=Key.Space,Pressed=down});
            // Native key accumulation flushes before the manually stepped
            // combat clock is advanced, as ordinary 60 Hz player input.
            await Frames(2);
            Need(Input.IsKeyPressed(Key.Space)==down,"native held Space state");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;

            // Two actual sustained-hover samples; then ordinary pre-tell
            // jump and deliberate late jump from a real grounded warning.
            for(int sample=0;sample<4;sample++)
            {
                bool hover=sample is 0 or 1;
                bool riseAfterLock=sample==1,earlyJump=sample==2,lateJump=sample==3;
                string file=ProjectSettings.GlobalizePath("user://crown-hover-"+sample+".json");
                File.WriteAllText(file,"""
                    {"Route":5,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,
                     "Realm":2,"Cleared":3,"SurveyRank":2,"Remembered":7}
                    """);
                byte[] disk=File.ReadAllBytes(file);
                j=Journey.Load(file);j.StartTestRun();wardrobe=Wardrobe.Starter(5);Build();
                if(sample==0)SetupNetwork();
                await Frames(4);
                // Existing real authored final wave, not asserted prior
                // contract receipts or manually constructed enemy.
                LoadContractWave(30,2,true);await Frames(4);
                var f=foes.Single(x=>x.ContractKind==11);
                Need(f.ContractGuardian&&f.ContractTier==30&&f.ContractStats.Name=="The Salt Crown"&&ContractActive&&!Online&&!PartyJoined,
                    "actual local authored Salt Crown");
                foreach(var other in foes.Where(x=>x!=f)){other.Hp=0;other.Respawn=10000;other.A.Root.Hide();}
                var origin=f.Home;
                f.A.Pos=origin;f.Delay=100; // hold next decision until actual takeoff / jump is established
                Vector3 aim=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(v=>
                    ClearTownPath(origin,origin+v*3.1f)&&
                    ClearFlightPath(origin,origin+Vector3.Up*2.6f)&&
                    ClearFlightPath(origin+v*3.1f,origin+v*3.1f+Vector3.Up*3.2f)&&
                    !InsideRaid(origin+v*3.1f)&&!InDanger(origin+v*3.1f));
                Need(aim!=Vector3.Zero,"actual clear road/native vertical flight lane");
                body.Position=origin+aim*3.1f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                time=10+40*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;evadeUntil=perfectUntil=0;
                Array.Clear(cooldown);ResetFlow();ToggleFocus();Need(focus==f,"actual target lock");
                await Frames(1);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(f)&&ClearTownPath(f.A.Pos,body.Position)&&
                    Mathf.IsEqualApprox(FieldAtPlayer().Incoming,1)&&j.PatrolIdentity.Side==Banner.None,
                    "actual original clear grounded unmodified damage fixture");
                float ground=body.Position.Y;
                if(hover||earlyJump)
                {
                    Tap(Key.Space);Need(body.Velocity.Y>6.9f,"actual ordinary native jump");
                    for(int i=0;i<20&&body.Position.Y-ground<.95f;i++)await Tick();
                    Need(!body.IsOnFloor()&&body.Position.Y-origin.Y>.86f&&body.Position.Y-origin.Y<1.4f&&
                        !Flying&&!AirWalking&&f.A.Pos.Y==origin.Y&&f.Windup<=0,
                        "actual jump reached the narrow near-ground hover dead band");
                    if(hover)
                    {
                        Tap(Key.F);
                        Need(Flying&&!traversal.TakingOff&&!body.IsOnFloor()&&
                            Mathf.Abs(body.Velocity.Y)<.001f,"actual F while airborne enters sustained stationary flight");
                    }
                }
                f.Delay=0;
                var start=body.Position;
                float sp=energy,oldHp=life;
                int n=0;
                while(f.Windup<=0&&n<60){await Tick();n++;}
                Need(n>0&&n<60&&f.Warning!=null&&Mathf.Abs(f.Duration-1.4f)<.001f&&
                    f.Pattern.Width==8&&Mathf.Abs(f.Pattern.Recovery-1.85f)<.001f&&!f.Broken&&
                    f.ContractCenter.IsEqualApprox(f.A.Pos)&&
                    f.Warning.Position.IsEqualApprox(f.ContractCenter+Vector3.Up*.082f),
                    "actual original unbroken painted wave, no altered attack data");
                var mark=f.ContractCenter;var heading=f.ContractHeading;
                if(hover)
                {
                    Need(body.Position.DistanceTo(start)<.04f&&Flying&&energy<sp&&life==oldHp,
                        "actual local flight remains stationary and pays original spirit drain");
                    Need(baseline?n==1&&Mathf.Abs(mark.Y-origin.Y)<.01f&&!ContractThreat(f,body.Position):
                        n>1&&mark.Y>origin.Y+.05f&&Mathf.Abs(body.Position.Y-mark.Y)<=.8f&&ContractThreat(f,body.Position),
                        "baseline harmless pre-tell hover vs real aligned before original warning");
                }
                else
                    Need(n==1&&Mathf.Abs(mark.Y-origin.Y)<.01f&&
                        (earlyJump?!ContractThreat(f,body.Position):ContractThreat(f,body.Position)),
                        "ordinary jump and grounded first tell still use original threshold");
                float lockAltitude=mark.Y;
                if(earlyJump)
                {
                    // A normal transient jump before the tell is not a
                    // sustained flight acquisition. Do not assert it also
                    // avoids a later impact after the player lands.
                    Need(File.ReadAllBytes(file).SequenceEqual(disk),"isolated fixture seed unchanged");
                    GD.Print($"CROWN HOVER {(baseline?"BASELINE":"PASS")} ordinary pre-tell jump immediate={n} markY={mark.Y:F3} actualY={body.Position.Y:F3}");
                    continue;
                }
                if(riseAfterLock)
                {
                    await HoldSpace(true);
                    int climb=0;
                    while((body.Position.Y-mark.Y<1.22f||body.Position.Y-start.Y<.55f)&&climb++<35)
                    {
                        Need(f.Windup>0&&f.ContractCenter==mark&&f.ContractHeading==heading,"locked while actual flight rises");
                        await Tick();
                    }
                    await HoldSpace(false);
                    Need(climb<35&&body.Position.Y-start.Y>.50f&&body.Position.Y-mark.Y>1.15f&&
                        !ContractThreat(f,body.Position)&&f.Windup>0&&Flying,
                        "actual native held Space flies clear after commitment without i-frames");
                }
                bool jumped=false;int ticks=0;float beforeImpact=life;
                while(f.Windup>0&&ticks++<150)
                {
                    Need(f.ContractCenter==mark&&f.ContractHeading==heading&&f.Warning!=null&&
                        f.Warning.Position.IsEqualApprox(mark+Vector3.Up*.082f),"exact locked native warning; never tracks after commit");
                    if(lateJump&&!jumped&&f.Windup<=.22f)
                    {
                        Need(body.IsOnFloor(),"actual grounded late jump");
                        Tap(Key.Space);jumped=true;
                    }
                    if(f.Windup<=dt+.00001f)
                    {
                        if(lateJump)Need(jumped&&body.Position.Y-mark.Y>.8f&&!ContractThreat(f,body.Position),"actual late-jump escape unchanged");
                        if(riseAfterLock)Need(body.Position.Y-mark.Y>.8f&&!ContractThreat(f,body.Position),"post-lock vertical escape stays safe");
                    }
                    beforeImpact=life;
                    await Tick();
                }
                Need(ticks<150&&f.Warning==null&&f.Windup<=0&&
                    Mathf.Abs(f.Delay-f.Pattern.Recovery)<.021f&&!f.Exposed&&f.CrownRestUntil<=time,
                    "actual original unmodified wave resolution/recovery, no exposure added");
                float loss=beforeImpact-life;
                bool hit=!baseline&&hover&&!riseAfterLock;
                Need(hit?Mathf.Abs(loss-f.ContractStats.Damage)<.02f:Mathf.Abs(loss)<.02f,
                    $"actual original hit/escape authority loss={loss:F3}, raw={f.ContractStats.Damage}, expected hit={hit}");
                if(hover&&!riseAfterLock&&baseline)
                {
                    // Reproduce the passive loop, not just a single
                    // deliberately dodged wave. Stationary actual flight,
                    // original recovery completed, second harmless lock.
                    int wait=0;
                    while(f.Windup<=0&&wait++<180)await Tick();
                    Need(wait<180&&f.Windup>0&&Flying&&body.Position.DistanceTo(start)<.04f&&
                        Mathf.Abs(f.ContractCenter.Y-origin.Y)<.01f&&!ContractThreat(f,body.Position),
                        "baseline repeats known-unhittable wave on the unmoving sustained hover");
                    var second=f.ContractCenter;var secondHeading=f.ContractHeading;
                    float hp2=life;int secondTicks=0;
                    while(f.Windup>0&&secondTicks++<150)
                    {
                        Need(f.ContractCenter==second&&f.ContractHeading==secondHeading,"second old wave remains locked");
                        await Tick();
                    }
                    Need(secondTicks<150&&life==hp2&&Flying&&body.Position.DistanceTo(start)<.04f,
                        "actual two-wave stationary hover exploit reproduced");
                }
                Need(File.ReadAllBytes(file).SequenceEqual(disk),"isolated fixture seed unchanged");
                GD.Print($"CROWN HOVER {(baseline?"BASELINE":"PASS")} sample={sample} hover={hover} riseAfterLock={riseAfterLock} lateJump={lateJump} acquisitionTicks={n} lockY={lockAltitude:F3} loss={loss:F3}/{f.ContractStats.Damage} recovery={f.Pattern.Recovery:F3}");
                await Frames(2);
            }
            GD.Print($"CROWN HOVER {(baseline?"BASELINE":"CANDIDATE")} COMPLETE 4");GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{Input.ParseInputEvent(new InputEventKey{Keycode=Key.Space,PhysicalKeycode=Key.Space,Pressed=false});}
    }
}
