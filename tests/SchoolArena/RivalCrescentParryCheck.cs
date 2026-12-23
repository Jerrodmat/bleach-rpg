using Godot;
using System.IO;

namespace Adventure;

public partial class RivalCrescentParryCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/rival-crescent-parry-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Rival Crescent parry profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckRivalCrescentParry();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckRivalCrescentParry()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="prior rift";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string initial=ProjectSettings.GlobalizePath("user://initial-rival.json");
            string earned=ProjectSettings.GlobalizePath("user://earned-rival.json");
            File.WriteAllText(initial,System.Text.Json.JsonSerializer.Serialize(new{
                Route=1,Awakened=true,Level=6,Training=3,OriginStep=3,Realm=0,Cleared=0
            }));
            j=Journey.Load(initial);Need(j.JoinFaction(Banner.Home),"actual faction choice");
            // Explicitly staged patrol precondition only. Neither prior rival
            // resistance nor either Herald/Rival outcome is awarded by setup.
            void OpenRift()
            {
                for(int i=0;i<Journey.PatrolGoal;i++)Need(j.PatrolKill(),"valid patrol precondition");
                Need(j.Invasion==RiftPhase.Herald&&j.LocalRift,"actual rift opens");
                TickFactions(dt);
            }
            Build();SetupNetwork();EquipStyle(1);await Frames(4);OpenRift();
            Foe? active=null;bool holding=false;
            async Task Tick(Vector3 input=default)
            {
                await Frames(1);
                time+=dt;recovery=Mathf.Max(0,recovery-dt);
                if(recovery<AttackBeat.KeyTolerance)recovery=0;
                ward-=dt;dodge-=dt;dash-=dt;
                for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                guard=holding&&energy>0&&dodge<=0;
                energy=Mathf.Min(100,energy+dt*(guard?2:11)*FieldAtPlayer().Regen);
                footwork.Tick(dt);
                var motion=dodge>0?StepVelocity(dt,MovementInput()):input;
                motion=Approach(motion,dt);motion.Y=FlightSpeed(dt);
                if(dodge>0)motion=PursuitVelocity(dt,motion);
                var before=body.Position;
                body.Velocity=motion;body.MoveAndSlide();
                if(body.IsOnFloor())flow.Land();
                AfterMovement(before,dt);Contact();
                if(active is {} a&&a.Hp>0&&foes.Contains(a))TickFoe(a,dt);
                TickFactions(dt);
            }
            async Task Until(Func<bool> condition,int max,string message)
            {
                for(int i=0;i<max&&!condition();i++)await Tick();
                Need(condition(),message+" actor="+active?.A.Pos+" player="+body.Position+" life="+life);
            }
            async Task Place(Foe f,float gap)
            {
                active=f;world.Stream(f.A.Pos,Vector3.Zero);await Frames(3);
                var axis=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(f.A.Pos,f.A.Pos+a*gap)&&
                    ClearTownPath(f.A.Pos+a*gap,f.A.Pos+a*(gap+.5f)));
                Need(axis!=Vector3.Zero,"actual open east lane");
                body.Position=f.A.Pos+axis*gap;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(-axis);holding=guard=false;focus=f;allyFocus=null;
                recovery=ward=dodge=dash=0;ResetFlow();focus=f;energy=100;life=MaxLife;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(f)&&ClearTownPath(f.A.Pos,body.Position),"actual grounded clear encounter");
            }
            async Task FightBasics(Foe f)
            {
                // Real selected enemy and one legal starting placement.
                // Every subsequent re-entry is controller movement and LMB
                // attack/contact, with real live foe behavior.
                await Place(f,1.9f);
                int attacks=0,prior=f.Hp;
                for(int i=0;i<800&&f.Hp>0;i++)
                {
                    var delta=Flat(f.A.Pos-body.Position);
                    if(recovery<=0&&f.A.Pos.DistanceTo(body.Position)<=3)
                    {
                        Attack(0);attacks++;
                    }
                    var walk=delta.Length()>1.95f?delta.Normalized()*4.8f:Vector3.Zero;
                    await Tick(walk);
                }
                Need(f.Hp<=0&&!foes.Contains(f)&&attacks>0&&prior>0&&life>0,
                    "real native LMB rift victory, attacks="+attacks+" hp="+f.Hp);
                active=null;
            }
            var firstHerald=invader??throw new InvalidOperationException("missing first actual Herald");
            await FightBasics(firstHerald);
            Need(j.Invasion==RiftPhase.Rival&&invader?.InvasionRole==RiftPhase.Rival,"actual first Herald transition");
            var firstRival=invader!;await FightBasics(firstRival);
            Need(j.RiftWins==1&&j.RivalResistance==0&&j.Invasion==RiftPhase.Quiet,
                "prior learned basic resistance was actually earned by live LMB victory");
            OpenRift();await FightBasics(invader??throw new InvalidOperationException("missing second Herald"));
            Need(j.RiftWins==1&&j.RivalResistance==0&&j.Invasion==RiftPhase.Rival&&invader?.Hp==j.RivalHp,
                "actual second full-health rival checkpoint");
            Need(j.Save(earned),"isolated earned checkpoint saved");
            GD.Print($"RIVAL CRESCENT earned prior win and next Herald, level={j.Level} resistance={j.RivalResistance}");

            for(int sample=0;sample<7;sample++)
            {
                bool ordinary=sample==0,qualifying=sample==1,early=sample==2,shift=sample==3,
                    cero=sample==4,party=sample==5,expired=sample==6;
                stage=ordinary?"ordinary basic":qualifying?"true Crescent parry":early?"early guard":
                    shift?"true Shift dodge":cero?"actual Cero parry":party?"staged multiple-member roster":"expired parry";
                companions.Clear();j=Journey.Load(earned);j.StartTestRun();Build();EquipStyle(1);await Frames(3);
                Need(j.LocalRift&&j.RiftWins==1&&j.RivalResistance==0,"actual earned profile restored");
                var rival=invader??throw new InvalidOperationException("missing replay actual rival");
                Need(rival.Hp==rival.Max&&rival.Max==j.RivalHp,"actual authored full HP replay");
                foreach(var other in foes.Where(f=>f!=rival)){other.Hp=0;other.A.Root.Hide();}
                time=100+40*sample;await Place(rival,cero?7:1.9f);
                if(party)
                {
                    // Non-networked fixture of the explicit roster guard.
                    // No fake packets or claim of tested remote delivery.
                    companions[1]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    companions[2]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    Need(!Online&&PartyMembers.Count==2,"staged multi-member boundary");
                }
                if(!ordinary)
                {
                    await Until(()=>cero?rival.CastUntil>time:rival.Windup>0,60,"actual committed rival attack");
                    Need(cero?rival.HadoWarning!=null&&InHado(rival,body.Position):
                        rival.Warning!=null&&InsideAttack(rival)&&rival.CastUntil==0,
                        "actual threatened Crescent or Cero geometry");
                    if(!early)
                        await Until(()=>cero?rival.CastUntil-time<=.065f:rival.Windup<=.065f,
                            150,"actual late defense clock");
                    float hp=life;
                    if(shift)Dodge();
                    else {GuardCancel();holding=true;guard=true;}
                    await Until(()=>cero?rival.CastUntil==0:rival.Windup<=0,160,"actual accepted defense resolves");
                    holding=guard=false;
                    if(early)Need(life<hp&&flow.CounterUntil<=time,"real early block takes chip, no timing token");
                    else
                    {
                        Need(life==hp&&counterTarget==rival&&flow.CounterUntil>time&&
                            precision==(shift?"Perfect dodge":"Perfect parry"),"real same-source precision reward");
                        if(shift)await Until(()=>dodge<=0,40,"actual native paid step finishes");
                        if(expired)await Until(()=>time>perfectUntil,100,"original counter lease actually expires");
                    }
                    if(!early&&!shift&&!cero&&!party&&!expired)
                        Need((rival.A.Tag.Text.Contains("LMB COUNTER"))==!baseline,"actual qualified-only cue");
                }
                Need(body.Position.DistanceTo(rival.A.Pos)<=(ordinary||early||expired?3.25f:8)&&
                    recovery<=0&&dodge<=0,"current real legal attack range");
                int hpBefore=rival.Hp;
                int renown=j.Reputation(j.Allegiance),coins=j.Coins;
                Attack(0);
                Need(pending?.Target==rival&&flow.Countering==(!ordinary&&!early&&!expired),
                    "actual requested basic or timing counter accepted");
                int basis=pending!.Power;
                var discipline=flow.Countering?Discipline.Hakuda:Discipline.Zanjutsu;
                int normal=j.FactionStrike(0,j.Stats.Damage(basis,j.AttackStat(discipline,Released,release.Segunda)),false);
                int resisted=j.FactionStrike(0,j.Stats.Damage(basis,j.AttackStat(discipline,Released,release.Segunda)),true);
                Need(normal>resisted&&resisted>0&&hpBefore>resisted,"actual existing learned reduction");
                await Until(()=>rival.Hp<hpBefore,45,"actual native same-source contact");
                int actual=hpBefore-rival.Hp;
                int expected=qualifying&&!baseline?normal:resisted;
                Need(actual==Mathf.Min(hpBefore,expected),
                    "actual damage matches ordinary or learned reduction: actual="+actual+" normal="+normal+" resisted="+resisted);
                if(rival.Hp>0)
                {
                    // A follow-up ordinary string cannot inherit the once
                    // consumed original witness, even during the same recovery.
                    await Until(()=>recovery<=0,50,"ordinary recovery complete");
                    if(body.Position.DistanceTo(rival.A.Pos)>3.1f)
                        for(int i=0;i<80&&body.Position.DistanceTo(rival.A.Pos)>2.75f;i++)
                            await Tick(Flat(rival.A.Pos-body.Position).Normalized()*4.5f);
                    int secondHp=rival.Hp;
                    Attack(0);
                    Need(pending?.Target==rival&&!flow.Countering,"actual following ordinary contact");
                    int secondBasis=pending!.Power;
                    int secondExpected=j.FactionStrike(0,j.Stats.Damage(secondBasis,j.AttackStat(Discipline.Zanjutsu,Released,release.Segunda)),true);
                    await Until(()=>rival.Hp<secondHp,50,"real second noncounter contact");
                    Need(secondHp-rival.Hp==Mathf.Min(secondHp,secondExpected),"old learned resistance restored on ordinary next hit");
                }
                companions.Clear();
                if(qualifying)
                {
                    if(rival.Hp>0)
                    {
                        // Complete the genuine current fight via ordinary
                        // actual attacks and controller re-entry, not a forced kill.
                        for(int i=0;i<800&&rival.Hp>0;i++)
                        {
                            var delta=Flat(rival.A.Pos-body.Position);
                            if(recovery<=0&&rival.A.Pos.DistanceTo(body.Position)<=3)Attack(0);
                            await Tick(delta.Length()>1.95f?delta.Normalized()*4.8f:Vector3.Zero);
                        }
                    }
                    Need(j.RiftWins==2&&j.Reputation(j.Allegiance)==renown+1&&j.Coins>=coins+30&&
                        j.RivalResistance==0&&j.Invasion==RiftPhase.Quiet&&invader==null,
                        "actual original rift reward only");
                }
                GD.Print($"RIVAL CRESCENT {stage} {(baseline?"baseline":"candidate")} actual={actual} normal={normal} resisted={resisted}");
                active=null;await Frames(3);
            }
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong start=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-start<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio owner retired");
            GD.Print("RIVAL CRESCENT PARRY COMPLETE");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}
