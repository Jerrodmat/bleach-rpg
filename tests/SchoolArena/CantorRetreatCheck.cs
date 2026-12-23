using Godot;
using System.IO;

namespace Adventure;

public partial class CantorRetreatCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/cantor-retreat-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Dune Cantor contract profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckCantorRetreat();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckCantorRetreat()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        // Independently sweep the actual before/after movement segment,
        // including sub-.1m steps. The old generic visibility shortcut is
        // deliberately not used as the native motion oracle.
        bool StrictSegment(Vector3 from,Vector3 to)
        {
            if(from==to)return true;
            bool ClearAt(float height)
            {
                using var ray=PhysicsRayQueryParameters3D.Create(from+Vector3.Up*height,to+Vector3.Up*height,1,[body.GetRid()]);
                ray.HitFromInside=true;
                using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
                return hit.Count==0;
            }
            return ClearAt(1f)&&ClearAt(.13f);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<6;sample++)
            {
                bool close=sample==0,ranged=sample==1,air=sample==2,alone=sample==3,party=sample==4,blocked=sample==5;
                stage=close?"real close light with living partner":ranged?"actual ranged interruption":
                    air?"actual airborne launch":alone?"actual partner defeated":party?"staged party roster":"actual blocked retreat";
                string seed=ProjectSettings.GlobalizePath("user://cantor-"+sample+".json");
                int[] receipts=new int[Contracts.Count];receipts[0]=receipts[1]=3;receipts[2]=2;
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=alone?40:25,Training=3,OriginStep=3,Realm=2,Cleared=3,
                    ContractReceipts=receipts
                }));
                companions.Clear();j=Journey.Load(seed);
                Need(j.CanPlayContract(12)&&j.ContractStep(12)==2,"valid staged prior receipts, actual final wave eligibility");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(sample==0)SetupNetwork();await Frames(4);
                LoadContractWave(12,2,true);await Frames(4);EquipStyle(1);
                var cantor=foes.Single(f=>f.ContractKind==9);
                var ally=foes.Single(f=>f.ContractKind==8);
                Need(cantor.ContractStats==Contracts.Enemy(12,9)&&cantor.Hp==cantor.Max&&
                    cantor.ContractStats.Name=="Dune Cantor"&&ally.Hp==ally.Max,
                    "actual intended full HP support/partner wave");
                foreach(var other in foes.Where(f=>f!=cantor&&f!=ally)){other.Hp=0;other.A.Root.Hide();}
                var towardAlly=Flat(ally.A.Pos-cantor.A.Pos).Normalized();
                Need(towardAlly.LengthSquared()>.95f,"actual separated authored pack");
                // The Jackal can actually charge across the player and reach
                // the support. No allied position, hit, cooldown or warning is injected.
                body.Position=cantor.A.Pos+towardAlly*2.15f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(-towardAlly);
                time=10+60*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();focus=cantor;
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(cantor)&&Engaged(ally)&&
                    ClearTownPath(cantor.A.Pos,body.Position)&&ClearTownPath(ally.A.Pos,body.Position),
                    "actual clear engaged pack");
                async Task Tick(Vector3 planar=default)
                {
                    await Frames(1);
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    energy=Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);
                    var v=Approach(planar,dt);v.Y=FlightSpeed(dt);
                    var before=body.Position;body.Velocity=v;body.MoveAndSlide();
                    if(body.IsOnFloor())flow.Land();
                    AfterMovement(before,dt);Contact();
                    if(ally.Hp>0&&foes.Contains(ally))TickFoe(ally,dt);
                    if(cantor.Hp>0&&foes.Contains(cantor))TickFoe(cantor,dt);
                }
                async Task Until(Func<bool> done,int max,string why)
                {
                    for(int i=0;i<max&&!done();i++)await Tick();
                    Need(done(),why+" player="+body.Position+" singer="+cantor.A.Pos+
                        " ally="+ally.A.Pos+" wnd="+cantor.Windup+" allyHP="+ally.Hp);
                }
                if(alone)
                {
                    focus=ally;
                    for(int i=0;i<600&&ally.Hp>0;i++)
                    {
                        var delta=Flat(ally.A.Pos-body.Position);
                        if(recovery<=0&&cooldown[0]<=0&&ally.A.Pos.DistanceTo(body.Position)<=20)Attack(1);
                        else if(recovery<=0&&ally.A.Pos.DistanceTo(body.Position)<=3.25f)Attack(0);
                        await Tick(delta.Length()>2?delta.Normalized()*4.5f:Vector3.Zero);
                    }
                    Need(ally.Hp<=0&&cantor.Hp>0,"actual companion killed through ordinary accepted attacks");
                    await Until(()=>recovery<=0&&flow.ChainUntil<=time,140,"real prior string expires");
                    for(int i=0;i<180&&body.Position.DistanceTo(cantor.A.Pos)>2.5f;i++)
                        await Tick(Flat(cantor.A.Pos-body.Position).Normalized()*5.5f);
                    Need(body.Position.DistanceTo(cantor.A.Pos)<3,"actual return to unsupported singer");
                    focus=cantor;
                    if(cantor.Windup>0&&cantor.Windup<.3f)
                        await Until(()=>cantor.Windup<=0,100,"let current genuine note resolve");
                    await Until(()=>cantor.Windup>.3f,220,"actual next unsupported note");
                }
                else
                {
                    await Until(()=>ally.LastImpact>0&&cantor.Windup>.3f,220,"actual partner charge and singer note");
                    Need(ally.Hp>0&&ally.A.Pos.DistanceTo(cantor.A.Pos)<3.8f,
                        "actual live partner moved into support range");
                }
                Need(cantor.Warning!=null&&cantor.Windup>.3f&&cantor.Pattern.Width==3.3f&&
                    cantor.ContractStats.Warning==1.2f,"actual committed rising note");
                if(party)
                {
                    // Explicit non-networked boundary test of the roster
                    // guard; no fake packets or remote delivery claim.
                    companions[1]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    companions[2]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    Need(!Online&&PartyMembers.Count==2,"actual staged multi-member boundary");
                }
                if(ranged)
                {
                    var escape=Flat(body.Position-cantor.A.Pos).Normalized();
                    for(int i=0;i<55&&body.Position.DistanceTo(cantor.A.Pos)<4.2f&&cantor.Windup>.09f;i++)
                        await Tick(escape*6.4f);
                    Need(body.Position.DistanceTo(cantor.A.Pos)>3.5f&&cantor.Windup>0,
                        "real ranged position beyond basic melee reach");
                }
                if(air)
                {
                    Need(body.IsOnFloor(),"real grounded jump start");Jump();
                    await Until(()=>body.Position.Y>.35f,15,"actual native Space jump");
                    Need(cantor.Windup>.14f&&InFlight,"actual target warning still active");
                }
                focus=cantor;yaw=Facing(Flat(cantor.A.Pos-body.Position));
                int beforeHp=cantor.Hp;var start=cantor.A.Pos;var warning=cantor.Warning;
                float oldImpact=cantor.LastImpact;
                Attack(ranged?1:0);
                if(!ranged)
                {
                    Need(pending?.Target==cantor&&flow.Aerial==air&&flow.Step==1,
                        "actual accepted primary opening attack");
                    await Until(()=>cantor.Hp<beforeHp,35,"actual accepted light/air contact");
                }
                Need(cantor.Hp<beforeHp&&cantor.Hp>0&&cantor.Warning==null&&cantor.Windup<=0&&
                    cantor.LastImpact==oldImpact,"original real interruption, no note impact");
                if(air)
                {
                    Need(cantor.Vertical>0&&cantor.A.Tag.Text.Contains("FALLING BACK")!=true,
                        "original air launch unchanged, no support retreat");
                    GD.Print($"CANTOR {stage} actual old launch={cantor.Vertical:F2}");continue;
                }
                bool expect=!baseline&&(close||blocked);
                Need((cantor.A.Tag.Text.Contains("FALLING BACK")==true||ContractThreatHint()?.Contains("Falling behind ally")==true)==expect,
                    "actual ground-primary close support reaction only");
                var allyAtContact=ally.A.Pos;var playerAtContact=body.Position;
                var away=Flat(allyAtContact-playerAtContact).Normalized();
                if(expect)Need(ally.Hp>0&&away.LengthSquared()>.95f,"actual valid live retreat anchor");
                float began=time,delayAtContact=cantor.Delay;
                Need(delayAtContact is >=.91f and <=.95f,"actual original .95s interruption recovery");
                var pos=cantor.A.Pos;
                StaticBody3D? wall=null;
                Vector3 wallAxis=away,wallGoal=pos+away*1.3f;
                if(blocked)
                {
                    if(!baseline)
                    {
                        // Read the actual locked destination, not a later
                        // inferred axis from the moving ally/player. Old build
                        // has no such field, so no production QA interface.
                        if(typeof(Foe).GetField("CantorRetreatGoal")?.GetValue(cantor) is not Vector3 actualGoal)
                            throw new InvalidOperationException("actual candidate locked retreat goal not found");
                        wallGoal=actualGoal;
                        wallAxis=Flat(wallGoal-pos).Normalized();
                        Need(wallAxis.LengthSquared()>.95f&&pos.DistanceTo(wallGoal)>.38f&&
                            StrictSegment(pos,wallGoal),"actual originally clear movement segment before physical obstacle");
                    }
                    wall=new StaticBody3D{CollisionLayer=1,CollisionMask=0,
                        Position=pos+wallAxis*.34f+Vector3.Up*1.25f,Rotation=Vector3.Up*Facing(wallAxis)};
                    wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new Vector3(4,2.5f,.15f)}});
                    worldActors.AddChild(wall);await Frames(3);
                    using var ray=PhysicsRayQueryParameters3D.Create(pos+Vector3.Up,wallGoal+Vector3.Up,1,[body.GetRid()]);
                    using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
                    Need(!ClearFlightPath(pos,wallGoal)&&hit.Count>0&&hit["collider"].AsGodotObject()==wall,
                        "actual physical wall blocks exactly the locked movement segment");
                    GD.Print($"CANTOR BLOCK start={pos} goal={wallGoal} axis={wallAxis} wall={wall.Position} contact={hit["position"]}");
                }
                Vector3 last=cantor.A.Pos;float maxMotion=0;
                while(cantor.Delay>dt&&cantor.Windup<=0)
                {
                    await Tick();
                    float step=last.DistanceTo(cantor.A.Pos);
                    maxMotion=Mathf.Max(maxMotion,step);
                    Need(step<.075f&&StrictSegment(last,cantor.A.Pos),"bounded real swept retreat/ordinary motion");
                    last=cantor.A.Pos;
                    Need(time-began<1.1f,"original recovery is not extended");
                }
                float elapsed=time-began;
                Need(Mathf.Abs(elapsed-delayAtContact)<dt*2+.006f,
                    "actual original recovery cadence elapsed="+elapsed+" expected="+delayAtContact);
                float travel=Flat(cantor.A.Pos-start).Length();
                if(!baseline&&close)
                {
                    Need(travel>.85f&&travel<3.4f&&
                        Flat(cantor.A.Pos-playerAtContact).Length()>Flat(start-playerAtContact).Length()+.6f&&
                        Flat(cantor.A.Pos-allyAtContact).Dot(away)>.35f,
                        "actual support moved toward captured ally far side, not arbitrary retreat "+travel);
                }
                else if(blocked&&!baseline)
                {
                    float projected=Flat(cantor.A.Pos-pos).Dot(wallAxis);
                    Need(travel<.45f&&projected<.34f&&!StrictSegment(cantor.A.Pos,wallGoal),
                        "actual obstacle stops retreat before its near face, no teleport: travel="+travel+
                        " projection="+projected+" final="+cantor.A.Pos+" goal="+wallGoal);
                    GD.Print($"CANTOR BLOCK stop={cantor.A.Pos} traveled={travel:F3} projection={projected:F3}");
                }
                else Need(travel<.12f,"legacy or unqualified recovery remains stationary "+travel);
                if(wall!=null){wall.QueueFree();await Frames(3);}
                Need(cantor.A.Tag.Text.Contains("FALLING BACK")!=true||cantor.Delay<=dt,
                    "retreat expires with old clock");
                companions.Clear();
                await Until(()=>cantor.Windup>0,170,"actual normal next note resumes");
                Need(time-began>=delayAtContact-dt-.004f&&cantor.ContractStats.Warning==1.2f&&
                    cantor.ContractStats.Damage==Contracts.Enemy(12,9).Damage,
                    "normal new note same authored timing/damage");
                GD.Print($"CANTOR {stage} {(baseline?"baseline":"candidate")} travel={travel:F3} actualRecovery={elapsed:F3}s maxStep={maxMotion:F3}");
                if(close)
                {
                    int coins=j.Coins,xp=j.Xp,level=j.Level;
                    // Legitimate final wave: both remaining actual foes are
                    // defeated with normal attacks and ordinary swept motion.
                    for(int i=0;i<1200&&(ally.Hp>0||cantor.Hp>0);i++)
                    {
                        var f=ally.Hp>0?ally:cantor;focus=f;
                        var delta=Flat(f.A.Pos-body.Position);
                        if(recovery<=0&&cooldown[0]<=0&&f.A.Pos.DistanceTo(body.Position)<=20)Attack(1);
                        else if(recovery<=0&&f.A.Pos.DistanceTo(body.Position)<=3.25f)Attack(0);
                        await Tick(delta.Length()>2?delta.Normalized()*4.5f:Vector3.Zero);
                    }
                    Need(ally.Hp<=0&&cantor.Hp<=0,"actual both named enemies defeated");
                    TickContracts();
                    Need(j.ContractCleared(12)&&!ContractActive&&j.Coins>=coins&&
                        (j.Level>level||j.Xp>xp),"actual original final receipt and reward");
                }
                await Frames(3);
            }
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong cleanup=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-cleanup<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio owner retired");
            GD.Print("CANTOR RETREAT COMPLETE");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}
