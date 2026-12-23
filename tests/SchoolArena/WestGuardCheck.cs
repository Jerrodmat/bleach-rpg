using Godot;
using System.IO;

namespace Adventure;

public partial class WestGuardCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/west-guard-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(sandbox+
                Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated West Guard test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckWestGuard();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckWestGuard()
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
            // Actual trained/awakened checkpoint in a private QA profile.
            // No existing West claim, renown receipt, enemy HP or phase set.
            string seed=ProjectSettings.GlobalizePath("user://west-guard.json");
            File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=0,Cleared=0
            }));
            j=Journey.Load(seed);Need(j.Awakened&&j.Allegiance==Banner.None&&!j.WestHeld,"actual unclaimed local post");
            Need(j.JoinFaction(Banner.Home),"actual faction pledge");
            j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();SetupNetwork();EquipStyle(1);
            await Frames(4);
            var defender=foes.Single(f=>f.WorldId==6);
            Need(defender.Hp==defender.Max&&defender.A.Pos==westPost,"actual full native Dusk slot at shared midpoint");
            // One initial placement on the existing road outside the near
            // ring. All subsequent route/capture movement is collision-based.
            body.Position=westRings[0]+Vector3.Right*2.8f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            time=10;life=MaxLife;energy=100;guard=false;dodge=dash=ward=recovery=0;
            evadeUntil=perfectUntil=0;Array.Clear(cooldown);ResetFlow();focus=defender;
            await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
            Need(body.IsOnFloor()&&ClearTownPath(body.Position,defender.A.Pos),"real initial road");
            StartWar();Need(WarActive&&capture!=null&&!j.WestHeld&&!Friendly(defender),"actual solo push and live independent patrol");
            var run=capture!;
            TickWar(dt);
            Need(run.Contested==3&&run.Percent(0)==0&&run.Percent(1)==0,"actual midpoint blocks both native rings");
            float firstNear=-1,lastNear=-1,firstFar=-1;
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
                TickWar(dt);
                if(defender.Hp>0)TickFoe(defender,dt);
                if(!baseline&&WarActive)
                {
                    string hint=WarHint();
                    if(hint.Contains("Dusk → Near")&&firstFar<0)
                    {
                        if(firstNear<0)firstNear=time;
                        lastNear=time;
                    }
                    if(hint.Contains("Dusk → Far")&&firstFar<0)firstFar=time;
                }
                Need(life>0,"native encounter without knockout");
            }
            async Task Walk(Vector3 p,int max=150,float tolerance=.1f)
            {
                for(int i=0;i<max&&Flat(p-body.Position).Length()>tolerance;i++)
                    await Tick(Flat(p-body.Position).Normalized()*6.4f);
                Need(Flat(p-body.Position).Length()<tolerance+.17f&&body.IsOnFloor(),
                    "actual road walk to "+p+" at "+body.Position);
            }
            stage="actual near ring occupation and defense";
            await Walk(westRings[0]+Vector3.Right*1.9f);
            float entered=time;
            Need(body.Position.DistanceTo(westRings[0])<WarCapture.Radius&&run.Helped(1),"actual occupied near ring");
            Need(WarHint().Contains("Dusk → Near")==!baseline,"actual commitment cue vs legacy generic");
            // Wait only until the real existing contest geometry says far
            // is clear. Both modes use the same original enemy contest radius.
            bool movingCue=false;
            for(int i=0;i<120&&(run.Contested&2)!=0;i++)
            {
                await Tick();
                movingCue|=defender.A.Tag.Text.Contains("REINFORCING NEAR");
            }
            Need((run.Contested&2)==0&&defender.Hp==defender.Max&&
                (defender.A.Pos-westPost).Dot(Vector3.Right)>.6f,
                "actual live patrol moved off far contest");
            if(!baseline)Need(movingCue&&WarHint().Contains("Dusk → Near"),
                "native walk commitment and actual live opposite clear");
            float split=time;
            // Actual walk along the open road, around the patrol rather than
            // teleporting through it. Take the other existing circle.
            stage="actual switch to far ring";
            await Walk(new(body.Position.X,0,2.75f));
            await Walk(westRings[1]+Vector3.Back*2.75f);
            await Walk(westRings[1]+Vector3.Back*.35f);
            Need(body.Position.DistanceTo(westRings[1])<WarCapture.Radius,"actual far ring approach");
            var anchor=defender.A.Pos;
            int contestedFrames=0;
            for(int i=0;i<185&&run.Percent(1)<100;i++)
            {
                await Tick();
                if(run.Blocked(1))contestedFrames++;
            }
            GD.Print($"WEST GUARD split={split-entered:F2}s far={run.Percent(1)}% contestedFrames={contestedFrames} " +
                $"elapsed={time-entered:F2}s defenderDelta={defender.A.Pos.DistanceTo(anchor):F2}m live={defender.Hp}");
            Need(defender.Hp==defender.Max&&!j.WestHeld,"no attacker damage or early reward during ring switch");
            if(!baseline)
            {
                // A correctly expiring six-second commitment may change
                // to Far just before the capture finishes. The defender
                // must still physically walk back; do not require the old
                // commitment to persist or lengthen its approved timer.
                Need(firstNear>=0&&firstFar>=0&&lastNear>=firstNear&&
                    firstFar-firstNear>=5.98f&&firstFar-firstNear<=6.04f&&
                    lastNear-firstNear<=6.02f,
                    $"actual near commitment expires at six seconds: first={firstNear:F3} last={lastNear:F3} far={firstFar:F3}");
                Need(run.Percent(1)==100&&defender.A.Pos.DistanceTo(westRings[1])>3.6f&&contestedFrames==0,
                    "actual full far capture without any contested frame, despite legal expiry and real return walk");
            }
            else Need(run.Percent(1)<100&&contestedFrames>0,"legacy generic pursuer actually contests the switched ring");
            stage="original combat against live defender";
            // Close on the actual defender without setting its position or
            // HP. The old actual sentry warning retains normal damage.
            for(int k=0;k<180&&defender.A.Pos.DistanceTo(body.Position)>2.35f;k++)
                await Tick(Flat(defender.A.Pos-body.Position).Normalized()*6.4f);
            Need(defender.A.Pos.DistanceTo(body.Position)<=2.5f&&Engaged(defender),"actual close combat approach");
            for(int i=0;i<180&&defender.Windup<=0;i++)await Tick();
            Need(defender.Windup>0&&defender.Warning!=null,"existing ordinary sentry telegraph commits");
            float hp=life;
            for(int k=0;k<150&&defender.Windup>0;k++)await Tick();
            Need(life<hp,"actual existing close sentry damage retained");
            // Finish through ordinary real accepted hits. Preserve normal
            // HP, cooldowns, knockback, rewards and capture math.
            focus=defender;
            for(int i=0;i<720&&defender.Hp>0;i++)
            {
                var d=Flat(defender.A.Pos-body.Position);
                if(recovery<=0&&cooldown[0]<=0&&energy>=10&&d.Length()<=20&&
                    ClearTownPath(body.Position,defender.A.Pos))Attack(1);
                else if(recovery<=0&&d.Length()<2.8f)InputStrike(0);
                await Tick(d.Length()>2.1f?d.Normalized()*6.4f:Vector3.Zero);
            }
            Need(defender.Hp<=0,"actual full HP Dusk defeated");
            // First claim receipt is awarded only by actual complete native
            // capture, not by the guard's defeat. Other kill XP is separate.
            stage="original capture reward";
            int coins=j.Coins,renown=j.Reputation(Banner.Home);
            for(int ring=0;ring<2;ring++)
            {
                if(!WarActive||run.Percent(ring)==100)continue;
                await Walk(westRings[ring]);
                for(int k=0;k<220&&WarActive&&run.Percent(ring)<100;k++)await Tick();
            }
            Need(!WarActive&&j.WestHeld&&j.WestOwner==Banner.Home&&
                j.Coins==coins+20&&j.Reputation(Banner.Home)==renown+1,"actual original one-time claim reward and banner");
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int drainFrames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);drainFrames++;}
            while(drainFrames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();for(int i=0;i<6;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            GD.Print($"WEST GUARD COMPLETE mode={(baseline?"baseline":"candidate")} priorFar={(baseline?"contested":"secured")} renown={renown+1}");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}
