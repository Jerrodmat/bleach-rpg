using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class PatrolRallyCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/patrol-rally-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated patrol-rally-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckPatrolRally();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckPatrolRally()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Press(Key key,bool ctrl=false)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true,CtrlPressed=ctrl});await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false,CtrlPressed=ctrl});await Frames();
        }
        async Task GroundAt(Vector3 point)
        {
            ResetFlow();ResetReiatsu();time+=4;guard=false;ward=recovery=dodge=dash=evadeUntil=0;
            world.Stream(point,Vector3.Zero);body.Position=point+Vector3.Up*.22f;body.ResetPhysicsInterpolation();
            for(int i=0;i<12;i++){await Frames(1);body.Velocity=Vector3.Down*4;body.MoveAndSlide();}
            body.Velocity=Vector3.Zero;
            Need(body.IsOnFloor()&&!InFlight&&!Flying,"Actual native ground at "+point);
        }
        void HideAll()
        {
            foreach(var f in foes){f.Recover();ClearWarning(f);f.Hp=0;f.A.Root.Hide();}
        }
        Foe Alive(int id,Vector3 point)
        {
            var f=foes.Single(x=>x.WorldId==id);
            f.Recover();ClearWarning(f);f.Hp=f.Max;f.Delay=100;f.CastUntil=0;
            f.A.Pos=point;f.A.Root.Show();
            return f;
        }
        async Task<(Foe Ally,Foe Rival)> Setup(int id)
        {
            HideAll();await GroundAt(new(0,0,-10));life=MaxLife;
            var p=body.Position;
            var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}
                .FirstOrDefault(v=>ClearTownPath(p,p+8*v)&&ClearTownPath(p,p+v.Cross(Vector3.Up)*1.8f));
            Need(axis!=Vector3.Zero&&!InDanger(p)&&!InsideRaid(p),"Actual clear ordinary ground lanes");
            var ally=Alive(id,p+axis*8);var rival=Alive(2,p+axis.Cross(Vector3.Up)*1.8f);
            yaw=Facing(axis);
            Need(Friendly(ally)&&!Friendly(rival)&&Engaged(rival)&&
                ally.A.Pos.DistanceSquaredTo(p)>16&&ClearTownPath(ally.A.Pos,p),
                "Actual ally beyond cover, rival engaged");
            return (ally,rival);
        }
        async Task Select(Foe ally)
        {
            yaw=Facing(ally.A.Pos-body.Position);
            await Press(Key.Tab,true);
            Need(focus==ally&&allyFocus==ally,"Actual Ctrl+Tab selected intended allied patrol "+ally.WorldId);
        }
        float RealHit(Foe rival)
        {
            float hp=life;
            guard=false;ward=dodge=evadeUntil=0;
            ClearWarning(rival);Warn(rival);
            Need(rival.Windup>0&&InsideAttack(rival)&&Engaged(rival),"Actual committed opposing regular patrol tell");
            rival.Windup=.01f;time+=.03f;TickFoe(rival,.03f);
            Need(life>0&&life<hp&&combatUntil>time,"Actual hostile damage accepted");
            return hp-life;
        }
        void Approach(Foe ally)
        {
            float start=ally.A.Pos.DistanceTo(body.Position);
            for(int i=0;i<65&&ally.A.Pos.DistanceSquaredTo(body.Position)>16;i++)
            {time+=.1f;TickFoe(ally,.1f);}
            GD.Print($"PATROL RALLY approach {ally.WorldId} {start:0.00} -> {ally.A.Pos.DistanceTo(body.Position):0.00} m");
            Need(start>4&&ally.A.Pos.DistanceSquaredTo(body.Position)<=16&&ally.Duty.Escort==1&&
                ally.Duty.Until>time,"Actual existing escort physically reaches cover before expiry");
        }
        async Task RallyCase(int id,int percent,float raw,bool missingThreat)
        {
            var (ally,rival)=await Setup(id);await Select(ally);
            if(missingThreat)
            {
                rival.Hp=0;UpdateHud();
                var (offered,beam)=FindClash();
                GD.Print($"PATROL RALLY no threat: own='{PatrolRallyHint()}' HUD='{hud.CombatHint}' "+
                    $"clashTarget={offered?.WorldId} electiveBeam={beam}");
                Need(!foes.Any(f=>f.Hp>0&&!Friendly(f))&&PatrolRallyHint()=="Engage a rival patrol first"&&
                    hud.CombatHint=="Engage a rival patrol first","Actual selected ally shows blocked rally reason");
                await Press(Key.E,true);
                Need(ally.Duty.Escort==0&&focus==ally,"Actual command without opposing threat cannot assign");
                rival.Hp=rival.Max;rival.A.Root.Show();
            }
            UpdateHud();
            GD.Print($"PATROL RALLY ready: own='{PatrolRallyHint()}' HUD='{hud.CombatHint}'");
            Need(hud.CombatHint==$"Ctrl+E Rally · {percent}% cover within 4 m","Actual ready tactical hint advertises exact earned grade");
            int before=ally.Hp,opponent=rival.Hp;float hp=life,now=time;int xp=j.Xp,coins=j.Coins;
            int patrol=j.PatrolCount;
            await Press(Key.E,true);
            Need(ally.Duty.Escort==1&&ally.Assailant==rival.WorldId&&focus==null&&allyFocus==null&&
                Mathf.IsEqualApprox(ally.Duty.Until,now+9)&&life==hp&&ally.Hp==before&&rival.Hp==opponent,
                "Actual Ctrl+E recruits chosen ally before damage with original nine-second duty, no attack");
            float until=ally.Duty.Until;
            await Select(ally);UpdateHud();
            Need(hud.CombatHint=="An allied patrol is already responding","Actual active escort cue prevents manual refresh");
            await Press(Key.E,true);Need(ally.Duty.Until==until,"Repeated command cannot refresh existing duty");
            await Press(Key.Tab);Need(focus==null,"Existing Tab cancels ally lock");
            Approach(ally);
            int foeHp=rival.Hp;
            float actual=RealHit(rival);
            GD.Print($"PATROL RALLY accepted hit {actual:0.00} raw {raw:0.00} cover {percent}%");
            Need(Mathf.IsEqualApprox(actual,raw*(1-percent*.01f))&&rival.Hp==foeHp&&ally.Hp==before&&
                j.Xp==xp&&j.Coins==coins&&j.PatrolCount==patrol&&j.Invasion==RiftPhase.Quiet,
                "Actual prepared physical cover matches existing grade; no damage/kill/XP/coins/renown generated");
            Need(ally.Duty.Until>until,"Original landed-hit renewal still works");
            time=ally.Duty.Until+.01f;TickFoe(ally,.03f);
            Need(ally.Duty.Escort==0,"Original genuine duty expiry");
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://patrol-rally-source.json");
            // Returning Scout with two previously earned Home renown and no current
            // pledge. Actual faction menu and actual explicit membership are required.
            File.WriteAllText(file,"""{"Route":4,"Awakened":true,"Level":6,"Training":3,"OriginStep":3,"Pages":1,"Realm":0,"HomeRenown":2,"Defenses":2}""");
            var next=Journey.Load(file);var look=Wardrobe.Starter(4);look.Name="Patrol rally QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated character slot");
            EnterJourney(slot,next,look);await Frames();HideAll();await GroundAt(mentorPos+Vector3.Back);
            Need(j.Allegiance==Banner.None&&j.Reputation(Banner.Home)==2,"Legal returning unpledged player");
            await Press(Key.T);Need(panel?.Name=="FactionChoice","Actual T pledge menu");
            var b=panel!.FindChildren("FactionPledgeHome","",true,false).OfType<Button>().Single();
            Need(!b.Disabled,"Actual Home pledge is available");
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
            Need(panel==null&&j.Allegiance==Banner.Home&&j.PatrolIdentity.Rank==1&&j.Reputation(Banner.Home)==2,
                "Real explicit pledge restores already-earned Scout rank");
            // No new command: before the first actual hostile blow the distant
            // ally is not prepared. The original Hurt path assigns on contact.
            var (ally,rival)=await Setup(5);
            Need(ally.Duty.Escort==0,"Existing ordinary idle patrol");
            float raw=RealHit(rival);var (baseDamage,_)=EnemyProgress.Strike(rival.WorldId,j.Realm);
            Need(Mathf.IsEqualApprox(raw,baseDamage)&&ally.Duty.Escort==1&&
                ally.A.Pos.DistanceSquaredTo(body.Position)>16,
                "Original reactive first hit pays full damage and assigns ally normally");
            Approach(ally);
            life=MaxLife;
            Need(Mathf.IsEqualApprox(RealHit(rival),raw*.7f),"Original reactive escort still blocks 30% after arrival");
            time=ally.Duty.Until+.01f;TickFoe(ally,.03f);
            Need(ally.Duty.Escort==0,"Original reactive escort expires");
            await RallyCase(5,30,raw,true); // Scout peer uses true 30%.
            await RallyCase(1,50,raw,false); // Scout outranks Recruit: true 50%.
            // A normal E without the modifier remains the actual quest
            // interaction, and does not call the selected ally.
            (ally,rival)=await Setup(5);await Select(ally);
            await Press(Key.E);Need(ally.Duty.Escort==0,"Normal E never starts patrol rally");
            // Real direct art still provokes an explicitly selected friend,
            // and the existing personal grudge remains authoritative.
            ally.A.Pos=body.Position+(ally.A.Pos-body.Position).Normalized()*1.8f;
            yaw=Facing(ally.A.Pos-body.Position);energy=100;recovery=0;Array.Clear(cooldown);
            ally.Hp=ally.Max=10000;rival.Hp=rival.Max=10000;
            int prior=ally.Hp;
            Need(int.TryParse(j.KeyForArt(1),out int key),"Real existing core art");
            await Press((Key)((int)Key.Key0+key));
            Need(ally.Hp<prior&&ally.Duty.Angry(1,time)&&!Friendly(ally)&&ally.Duty.Escort==0,
                "Actual intentionally selected allied hit still causes original grudge");
            var saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(saved.Allegiance==Banner.Home&&saved.Reputation(Banner.Home)==2&&saved.PatrolCount==0&&
                j.Reputation(Banner.Home)==2&&j.RiftWins==2,"Existing archive and faction awards unchanged by manual rally");
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);Need(!GodotObject.IsInstanceValid(audio),"Actual isolated audio owner retired");
            GD.Print("PATROL RALLY PASS actual T pledge, Ctrl+Tab/Ctrl+E before first hit, physically arrived true 30/50% cover, genuine prior reactive hit/renewal/expiry, no threat/refresh/grudge bypass or rewards");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}
