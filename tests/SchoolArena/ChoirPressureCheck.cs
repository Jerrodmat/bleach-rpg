using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class ChoirPressureCheck : Expedition
{
    public override void _Ready()
    {
        try
        {
            SetPhysicsProcess(false);
            Callable.From(()=>{_=CheckChoirPressure();}).CallDeferred();
        }
        catch(Exception ex)
        {
            try{GD.PushError(ex.ToString());}
            finally{GetTree().Quit(1);}
        }
    }
    public override void _UnhandledInput(InputEvent e){}
    internal void ControllerTick()=>base._PhysicsProcess(1.0/60);
    internal void Deliver(InputEvent e)=>base._UnhandledInput(e);
}

public partial class Expedition
{
    protected async Task CheckChoirPressure()
    {
        const float dt=1f/60f;
        int code=1;
        bool validated=false;
        string stage="setup";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        var scene=(ChoirPressureCheck)this;
        void Edge(Key key,bool down)
        {
            Need(validated,"no action before validation");
            using var e=new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=down};
            scene.Deliver(e);
        }
        void Tap(Key key){Edge(key,true);Edge(key,false);}
        void Shoot()
        {
            Need(validated,"no click before validation");
            foreach(bool down in new[]{true,false})
            {
                using var edge=new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=down};
                scene.Deliver(edge);
            }
        }
        try
        {
            string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/choir-pressure-test"));
            Need(DisplayServer.GetName()=="headless" && Path.GetFullPath(ProjectSettings.GlobalizePath("user://"))
                .StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.Ordinal),"isolated headless sandbox");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string seed=ProjectSettings.GlobalizePath("user://choir-pressure.json");
            using(var stream=new FileStream(seed,FileMode.CreateNew,System.IO.FileAccess.Write,FileShare.None))
                System.Text.Json.JsonSerializer.Serialize(stream,new{
                    Route=1,Awakened=true,Level=100,Training=3,OriginStep=3,Realm=2,Cleared=2,
                    Examined=new[]{true,true,true},Progress=new[]{0,0,4},Uses=new[]{1,1,0,1}
                });
            async Task Run(int offset)
            {
                stage="setup "+offset;
                j=Journey.Load(seed);j.StartTestRun();
                Need(j.IsTestRun && j.Route==1 && j.Level==100 && j.Awakened && j.Training==3 &&
                    !j.OpeningActive && j.Realm==2 && j.Cleared==2 && j.BossReady &&
                    j.BossName=="The Bone Choir" && j.Power==214 && j.Count(Discipline.Zanjutsu)==1 &&
                    j.Stats.Bonus(Discipline.Zanjutsu)==2,"rank-one solo blade checkpoint");
                wardrobe=Wardrobe.Starter(1);Build();RefreshSkills();if(offset==0)SetupNetwork();
                await Frames(4);
                Need(Form==1 && swordStyle==0 && !Released && !Online && !OnlineBusy &&
                    !PartyJoined && PartyMembers.Count<=1 && hud.SkillIds[0]==1 && hud.SkillIds[3]==4,
                    "solo neutral two-handed blade");
                int coins=j.Coins,xp=j.Xp;
                var boss=Guardian??throw new InvalidOperationException("The Bone Choir missing");
                var home=boss.A.Pos;
                Need(boss.Boss && boss.Heavyweight && boss.WorldId==7 && boss.Hp==1440 && boss.Max==1440 &&
                    boss.SignatureUntil==0 && boss.Mind.Turns==0,"fresh authored guardian");
                // Keep credit and focus attributable to this boss alone.
                foreach(var other in foes.Where(x=>x!=boss).ToArray()){foes.Remove(other);other.A.Root.Hide();}
                world.Stream(home,Vector3.Zero);await Frames(3);
                var axis=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}
                    .First(a=>ClearTownPath(home,home+a*1.6f));
                body.Position=home+axis*1.6f;body.ResetPhysicsInterpolation();yaw=Facing(-axis);
                body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(Engaged(boss) && body.IsOnFloor() && ClearTownPath(body.Position,home) &&
                    SignatureThreat(body.Position,home,0) && SignatureThreat(body.Position,home,1),
                    "real grounded danger lane");
                validated=true;
                Tap(Key.Tab);Need(focus==boss && reticle is {Visible:true},"Tab targets the real guardian");
                float start=time;
                Tap(Key.Key4);
                float deadline=boss.SignatureUntil;
                Need(energy==60 && cooldown[3]==16 && boss.Hp==792 && boss.SignatureLocked &&
                    deadline==start+4.9f && boss.SignatureBeat==0 && boss.Sigil!=null,
                    "paid art caps at 55 percent and commits Silent chorus");
                int pulses=0,blocked=0;
                float staggerEnd=0;
                float At(int frames)
                {
                    float value=time;
                    for(int n=0;n<frames;n++)value+=dt;
                    return value;
                }
                async Task Tick()
                {
                    float next=At(1),priorLife=life;
                    bool shield=boss.SignatureLocked;
                    int beat=boss.SignatureBeat;
                    bool pulse=shield && deadline-next<=(beat==0?2.45f:0f);
                    bool stationary=shield || next<staggerEnd;
                    await Frames(1);scene.ControllerTick();
                    Need(time==next && j.IsTestRun && panel==null && !Participating && !InFlight &&
                        !Released && !guard && focus==boss && Guardian==boss && Engaged(boss) &&
                        ClearTownPath(body.Position,boss.A.Pos) && body.Position.DistanceTo(boss.A.Pos)<2 &&
                        boss.Windup<=0 && boss.Mind.Turns==0 && boss.Echo==null && boss.Stun<=0 &&
                        (!stationary || boss.A.Pos==home),"live pressure lane at "+time);
                    if(shield)
                    {
                        Need(boss.Hp==792 && !flow.Confirmed && lastHit==null &&
                            j.Count(Discipline.Zanjutsu)==1,"no damage, false target or live mastery through shield");
                        if(pulse)
                        {
                            Need(life==priorLife-30 && life>0 && pulses==beat,"pressure cannot silence an impact");
                            pulses++;
                            if(beat==1)staggerEnd=time+2.2f;
                        }
                        else Need(life==priorLife,"no early damage");
                        if(pulses<2)
                            Need(boss.SignatureLocked && boss.SignatureUntil==deadline &&
                                boss.SignatureBeat==pulses && boss.Sigil!=null &&
                                SignatureHint(boss)?.Contains("Silent chorus")==true,"shield clock and beat preserved");
                    }
                    if(pulses==2)
                    {
                        Need(!boss.SignatureLocked && boss.Sigil==null &&
                            boss.SignatureUntil==(time<staggerEnd?-staggerEnd:0f),"actual stagger expiry");
                        if(time<staggerEnd)Need(SignatureHint(boss)?.Contains("+25% damage")==true,
                            "actual stagger readout");
                    }
                }
                async Task Wait(Func<bool> done,int cap,string why)
                {
                    for(int i=0;i<cap&&!done();i++)await Tick();
                    Need(done(),why+" at "+time);
                }
                async Task Swing(int step,int damage)
                {
                    int hp=boss.Hp,uses=j.Count(Discipline.Zanjutsu);
                    Need(recovery==0 && pending==null,"no buffered substitutions");
                    Shoot();
                    var queued=pending??throw new InvalidOperationException("missing armed LMB");
                    Need(queued.Target==boss && queued.Step==step && !queued.Counter && !flow.Aerial &&
                        flow.Beat==AttackBeat.Sword(0,step) && !flow.Confirmed &&
                        (step!=1 || queued.Power==266),"real two-handed attack "+step);
                    await Wait(()=>pending==null,25,"contact");
                    Need(time+AttackBeat.KeyTolerance>=queued.At && time-dt+AttackBeat.KeyTolerance<queued.At &&
                        boss.A.Pos.DistanceTo(body.Position)<queued.Reach,"first due contact in range");
                    bool accepted=damage>0;
                    Need(hp-boss.Hp==damage && flow.Confirmed==accepted &&
                        (accepted?lastHit==boss:lastHit==null) &&
                        j.Count(Discipline.Zanjutsu)==uses+(accepted?1:0),
                        "expected "+damage+" actual "+(hp-boss.Hp)+" at "+time);
                    if(!accepted)blocked++;
                    await Tick();await Tick();await Tick();
                    Need(recovery>0 && flow.CanLink(time)==accepted,"real LINK window");
                }
                for(int phrase=0;phrase<2;phrase++)
                {
                    stage="shield "+offset+" beat "+phrase;
                    await Wait(()=>pulses==phrase && recovery==0,160,"ready in shield beat");
                    for(int step=1;step<=3;step++)
                    {
                        await Wait(()=>recovery==0,45,"natural recovery");
                        await Swing(step,0);
                        Need(pulses==phrase && boss.SignatureLocked,"whole string blocked on same beat");
                    }
                    await Wait(()=>recovery==0,44,"finisher recovery");
                    float saved=energy;
                    Tap(Key.Key1);
                    Need(pulses==phrase && boss.SignatureLocked && hud.Message.Contains("Guardian shielded") &&
                        cooldown[0]==0 && energy==saved && recovery==0 && boss.Hp==792,
                        "shield rejects targeted first art before spend");
                }
                // Predict only the dispatch tick. Never set time, HP, a deadline,
                // attack state or the phase. Repeat float additions like the controller.
                async Task Align(float end,int extra)
                {
                    await Wait(()=>At(10-extra)>=end,150,"ten-tick first cut");
                    Need(At(9-extra)<end && time>=flow.ChainUntil && recovery==0,"fresh first cut");
                }
                stage="release "+offset;
                await Align(deadline,offset);
                Need(boss.SignatureLocked && pulses==1,"windup starts against shield");
                int staggerDamage=offset==0?0:338;
                await Swing(1,staggerDamage);
                Need(pulses==2 && blocked==7-offset && time<staggerEnd && staggerEnd>deadline+2.19f,
                    "shield contacts resolved before the second pulse releases the boss");
                stage="post stagger "+offset;
                await Align(staggerEnd,1);
                Need(boss.SignatureUntil<0,"control windup begins during stagger");
                await Swing(1,271);
                Need(boss.SignatureUntil==0 && boss.Hp==792-staggerDamage-271 &&
                    j.Cleared==2 && j.Coins==coins && j.Xp==xp && j.IsTestRun &&
                    j.Count(Discipline.Zanjutsu)==2+offset,"neutral contact and no victory credit");
                GD.Print($"COMBAT-45 offset={offset} blocked={blocked} pulses={pulses} stagger={staggerDamage} neutral=271");
                validated=false;
            }
            await Run(0);
            await Run(1);
            code=0;
        }
        catch(Exception ex){GD.PushError($"COMBAT-45 {stage} {ex}");}
        finally
        {
            try
            {
                if(focus!=null){focus=null;reticle?.Hide();}
                EndExchange(true);
            }
            catch(Exception ex){code=1;GD.PushError(ex.ToString());}
            finally
            {
                try{if(code==0)GD.Print("COMBAT-45 COMPLETE stock cases=2");}
                catch(Exception ex){code=1;GD.PushError(ex.ToString());}
                finally{GetTree().Quit(code);}
            }
        }
    }
}
