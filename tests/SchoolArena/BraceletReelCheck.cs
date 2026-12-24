using Godot;
using System.IO;

namespace Adventure;

public partial class BraceletReelCheck : Expedition
{
    public override void _Ready()
    {
        SetPhysicsProcess(false);
        string safe=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/bracelet-reel-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            safe+Path.DirectorySeparatorChar,StringComparison.Ordinal))
        {
            GD.PrintErr("Use an isolated headless Bracelet Reel sandbox.");GetTree().Quit(1);return;
        }
        Callable.From(()=>{_=CheckBraceletReel();}).CallDeferred();
    }
    internal void ControllerTick()=>base._PhysicsProcess(1.0/60);
}

public partial class Expedition
{
    protected async Task CheckBraceletReel()
    {
        string stage="load";
        var scene=(BraceletReelCheck)this;
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Tick(){await Frames(1);scene.ControllerTick();}
        async Task Until(Func<bool> done,int ticks,string why)
        {
            for(int i=0;i<ticks&&!done();i++)await Tick();
            Need(done(),why);
        }
        void Tap(Key key)
        {
            using var down=new InputEventKey{Keycode=key,Pressed=true};
            using var up=new InputEventKey{Keycode=key,Pressed=false};
            _UnhandledInput(down);_UnhandledInput(up);
        }
        void Punch()
        {
            using var e=new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true};
            _UnhandledInput(e);
        }
        try
        {
            bool enabled=OS.GetCmdlineUserArgs().Contains("bracelet-reel");
            Need(enabled==BraceletReelEnabled,"flag parity");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            var pairs=new Dictionary<string,string>();
            string[] cases=["direct","buffer","fifth","short","release-lock","late","no-sp","watch"];
            foreach(string test in cases)
            for(int reverse=0;reverse<2;reverse++)
            {
                stage=test+" reverse="+reverse;
                int initial=test=="fifth"?4:0;
                bool watch=test=="watch",shortPull=test=="short",buffer=test=="buffer";
                string seed=ProjectSettings.GlobalizePath("user://bracelet.json");
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=4,Awakened=true,Level=4,Training=3,OriginStep=3,Realm=2,Cleared=2,
                    Carried=watch?1:0,MemoriesOfHome=new[]{initial,0,0}
                }));
                j=Journey.Load(seed);
                Need(j.Route==4&&j.Realm==2&&j.Awakened&&j.Attunement(Keepsake.Bracelet)==initial&&
                    j.Treasure==(watch?Keepsake.Watch:Keepsake.Bracelet),"real keepsake checkpoint");
                Need(j.BindSkill(4,1)&&j.BindSkill(5,2)&&j.KeyForArt(1)=="5"&&j.KeyForArt(2)=="6","remapped core IDs");
                j.StartTestRun();
                if(pairs.Count==0&&reverse==0){wardrobe=Wardrobe.Starter(4);Build();SetupNetwork();}
                else{release=new();ResetReiatsu();RefreshSkills();FitKeepsake();}
                var pulled=foes.Single(f=>f.WorldId==3);
                var near=foes.Single(f=>f.WorldId==1);
                foreach(var other in foes.Where(f=>f!=pulled&&f!=near))
                {other.Hp=0;other.Respawn=9999;other.A.Root.Hide();}
                if((foes.IndexOf(near)<foes.IndexOf(pulled))!=(reverse==0))foes.Reverse();
                foreach(var actor in new[]{pulled,near})
                {actor.Recover();ClearWarning(actor);actor.Hp=actor.Max;actor.Respawn=0;}
                Need((foes.IndexOf(near)<foes.IndexOf(pulled))==(reverse==0),"primary order");
                // One authored open floor, full native patrol stats. Delay
                // only the two initial attacks so this probes the punch.
                body.Position=RaidSite;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                var start=RaidSite+Vector3.Forward*(shortPull?2.9f:4.8f);
                pulled.A.Pos=pulled.Home=start;
                near.A.Pos=near.Home=RaidSite+Vector3.Right*.23f+Vector3.Forward*.12f;
                pulled.Delay=near.Delay=1.75f;
                world.Stream(RaidSite,Vector3.Zero);
                time=20+10*pairs.Count+reverse;life=MaxLife;energy=100;guard=false;ward=dash=dodge=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();yaw=0;
                await Frames(4);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&pulled.Hp==230&&near.Hp==230&&ClearTownPath(body.Position,start),"real floor and health");
                Tap(Key.Tab);
                Need(focus==pulled&&Closest(6)==near,"locked far foe and closer off-axis body");
                Tap(Key.Key5);
                Need(energy==90&&cooldown[0]==2&&pulled.Hp is >0 and <230&&near.Hp==230&&
                    identity.Prepared(time)&&pulled.Shove.Length()>0,"actual paid Chain Snare");
                int afterSnare=pulled.Hp;
                await Until(()=>recovery<=0,18,"native art recovery");
                Need(Flat(pulled.A.Pos-start).Length()>.15f&&pulled.A.Pos.DistanceTo(body.Position)<3.25f,
                    "actual collision-checked pull into Snap jab");
                Punch();
                Need(pending?.Target==pulled&&flow.Step==1&&!flow.Aerial&&flow.Beat.Name=="Snap jab","real locked basic");
                if(buffer)
                {
                    Tap(Key.Key6);
                    Need(flow.BufferedSlot==2&&cooldown[1]==0,"standard 160ms input buffer");
                }
                await Until(()=>flow.Confirmed,10,"real primary contact");
                Need(lastHit==pulled&&pulled.Hp>0&&pulled.Hp<afterSnare&&near.Hp==230&&identity.Resting(time)&&
                    cooldown[0]<1&&energy==100,"native Chain pull reward occurs exactly at jab");
                bool witness=enabled&&!watch&&!shortPull;
                Need((braceletPull is {Punch:>=0})==witness,"positive primary only");
                if(witness)Need(hud.CombatHint.Contains("6 Bind lock"),"actual rebound HUD cue");
                int afterJab=pulled.Hp;
                Need(Closest(6)==near,"nearer primary at contact");
                if(buffer)await Until(()=>cooldown[1]>0,6,"buffered Reel dispatch");
                else
                {
                    await Until(()=>flow.CanLink(time),6,"existing confirmed link window");
                    if(test=="late")
                    {
                        await Until(()=>recovery<=0,12,"ordinary unlinked timing");
                        GD.Print($"COMBAT-11 {stage} ready t={time:R} started={flow.Started:R} recovery={recovery:R} end={flow.Started+flow.Beat.Recovery:R} confirmed={flow.Confirmed} canLink={flow.CanLink(time)}");
                        await Until(()=>recovery<=0&&!flow.CanLink(time),2,"late must be recovered and outside the link window");
                        GD.Print($"COMBAT-11 {stage} dispatch canLink={flow.CanLink(time)} t={time:R} recovery={recovery:R} end={flow.Started+flow.Beat.Recovery:R}");
                    }
                    if(test=="release-lock"){Tap(Key.Tab);Need(focus==null,"manual unlock");}
                    if(test=="no-sp")energy=19;
                    Need(Closest(6)==near,"stock area primary at dispatch "+near.A.Pos.DistanceTo(body.Position)+
                        " vs "+pulled.A.Pos.DistanceTo(body.Position));
                    Tap(Key.Key6);
                }
                bool rejected=test=="no-sp",transfer=enabled&&(test is "direct" or "buffer" or "fifth");
                if(rejected)
                {
                    Need(energy==19&&cooldown[1]==0&&pulled.Hp==afterJab&&near.Hp==230&&ward<=0&&
                        j.Attunement(Keepsake.Bracelet)==initial,"no spend, mastery or damage on rejection");
                }
                else
                {
                    Need(pulled.Hp>0&&pulled.Hp<afterJab&&near.Hp>0&&near.Hp<230&&energy==80&&
                        Mathf.Abs(cooldown[1]-5)<.001f&&braceletPull==null,"one native Reel, both actual hits");
                    int uses=watch?0:initial+1;
                    Need(j.Attunement(Keepsake.Bracelet)==uses,"one original attunement event");
                    float length=uses==5?1.5f:1f;
                    if(watch)Need(ward<=0&&Mathf.Abs(pulled.Stun-.39f)<.002f&&Mathf.Abs(near.Stun-.39f)<.002f&&Mathf.Abs(pulled.Brace-.74f)<.002f&&Mathf.Abs(near.Brace-.74f)<.002f,"different keepsake unchanged");
                    else
                    {
                        float promise=(uses==5?2f:1f)+(test=="late"?0:.5f);
                        if(test=="late")GD.Print($"COMBAT-11 {stage} result ward={ward:R} expected={promise:R} uses={uses}");
                        Need(Mathf.Abs(ward-promise)<.001f,"exact original linked or unlinked ward");
                        var bound=transfer?pulled:near;
                        var other=transfer?near:pulled;
                        // Buffered dispatch is followed by the ordinary reaction
                        // tick in this same frame. Direct input has no such tick.
                        float elapsed=buffer?1f/60:0;
                        Need(Mathf.Abs(bound.Stun-(length-elapsed))<.002f&&
                            Mathf.Abs(bound.Brace-(length-elapsed))<.002f&&
                            Mathf.Abs(other.Stun-(.39f-elapsed))<.002f&&Mathf.Abs(other.Brace-(.74f-elapsed))<.002f,
                            "exactly one bound and one regular displacement "+bound.Stun+" "+other.Stun);
                        int hits=pulled.Hp+near.Hp;
                        await Until(()=>recovery<=0,18,"Reel recovery");
                        float spiritBefore=energy;Tap(Key.Key6);
                        Need(energy==spiritBefore&&hits==pulled.Hp+near.Hp&&j.Attunement(Keepsake.Bracelet)==uses,
                            "cooldown blocks duplicate charge");
                    }
                }
                var record=$"{pulled.Hp}/{near.Hp} {energy:F2} {ward:F3} {cooldown[0]:F3}/{cooldown[1]:F3} "+
                    $"{pulled.Stun:F3}/{near.Stun:F3} {j.Attunement(Keepsake.Bracelet)} {j.Coins} {j.Xp}";
                if(reverse==0)pairs.Add(test,record);
                else Need(pairs[test]==record,"foe list order changed outcome "+pairs[test]+" vs "+record);
                GD.Print($"COMBAT-11 {stage} transfer={transfer} stats={record}");
            }
            await ToSignal(GetTree().CreateTimer(1.15),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            await Frames(20);audio.QueueFree();await Frames(6);
            GD.Print($"COMBAT-11 COMPLETE enabled={enabled} pairs={pairs.Count}");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}
