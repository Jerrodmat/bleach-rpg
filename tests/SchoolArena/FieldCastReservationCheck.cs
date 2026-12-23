using Godot;
using System.IO;
namespace Adventure;

public partial class FieldCastReservationCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/field-cast-reservation-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated field cast test.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(() => { _=CheckFieldCastReservation(); }).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckFieldCastReservation()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int realm=1;realm<=2;realm++)
            {
                string file=ProjectSettings.GlobalizePath("user://field-cast-"+realm+".json");
                File.WriteAllText(file,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=5,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=realm,Cleared=realm
                }));
                j=Journey.Load(file);Need(j.Route==5&&j.Realm==realm&&j.Awakened,"actual awakened field profile");
                j.StartTestRun();wardrobe=Wardrobe.Starter(5);Build();
                if(realm==1)SetupNetwork();
                await Frames(4);
                var a=foes.Single(f=>f.WorldId==3);var b=foes.Single(f=>f.WorldId==6);
                foreach(var other in foes.Where(x=>x!=a&&x!=b)){other.Hp=0;other.A.Root.Hide();}
                var origin=new Vector3(0,0,-10);
                var dir=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(v=>
                    ClearTownPath(origin,origin+v*7.5f)&&ClearTownPath(origin,origin-v*8.7f));
                Need(dir!=Vector3.Zero,"actual two clear aim corridors");
                void Reset()
                {
                    time+=20;clashReady=0;
                    body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                    a.A.Pos=origin+dir*7.5f;b.A.Pos=origin-dir*8.7f;
                    foreach(var f in new[]{a,b})
                    {
                        f.Hp=f.Max;f.Recover();ClearWarning(f);f.Delay=0;f.NextCast=0;f.A.Root.Show();
                    }
                    focus=allyFocus=null;guard=false;dodge=dash=ward=recovery=0;evadeUntil=0;
                    flow=new();release=new();life=MaxLife;energy=100;
                }
                void Lock(Foe f)
                {
                    if(focus!=null)ToggleFocus();
                    yaw=Facing(Flat(f.A.Pos-body.Position));ToggleFocus();
                    Need(focus==f,"actual lock-on selection of intended distant enemy");
                }
                Reset();await Frames(2);
                Need(Engaged(a)&&Engaged(b)&&!Friendly(a)&&!Friendly(b),"both real field sentries engaged");
                Lock(a);time+=dt;TickFoe(a,dt);
                float firstStart=time,firstDeadline=a.CastUntil;
                Need(Mathf.Abs(firstDeadline-time-1.55f)<.02f&&Mathf.Abs(a.NextCast-time-9f)<.02f,
                    "actual first original cast tell and cooldown");
                if(realm==1)Need(a.HadoWarning!=null,"existing first fixed Hado lane");
                Lock(b);time+=dt;
                TickFoe(a,dt);TickFoe(b,dt);
                Need(a.CastUntil==firstDeadline,"changing lock does not cancel a legitimate commitment");
                if(baseline)
                    Need(b.CastUntil>time&&b.CastUntil-a.CastUntil<.05f&&b.NextCast>time,
                        "baseline second cast bypasses existing group spacing");
                else
                    Need(b.CastUntil==0&&b.NextCast==0&&b.Warning==null,
                        "the new focus waits without consuming its cast or creating a hidden hitbox");
                float bStart=b.CastUntil>time?time:0;
                int overlap=0,frames=0;
                float aHit=-1,bHit=-1,aDamage=0,bDamage=0;
                while((aHit<0||bHit<0)&&frames++<250)
                {
                    if(a.CastUntil>time&&b.CastUntil>time)overlap++;
                    time+=dt;
                    float hp=life;bool aCasting=a.CastUntil>0;
                    TickFoe(a,dt);
                    if(aCasting&&a.CastUntil==0){aHit=time;aDamage=hp-life;}
                    hp=life;bool bCasting=b.CastUntil>0;
                    TickFoe(b,dt);
                    if(!bCasting&&b.CastUntil>time&&bStart==0)
                    {
                        bStart=time;
                        Need(Mathf.Abs(b.CastUntil-time-1.55f)<.02f&&Mathf.Abs(b.NextCast-time-9f)<.02f,
                            "the deferred cast keeps its entire normal tell and cooldown");
                    }
                    if(bCasting&&b.CastUntil==0){bHit=time;bDamage=hp-life;}
                }
                Need(aHit>=firstDeadline-.02f&&bHit>0&&aDamage>0&&bDamage>0&&
                    Mathf.Abs(aDamage-bDamage)<.02f,"both real standing hits retain same original damage");
                if(baseline)Need(overlap>80&&bHit-aHit<.05f,"baseline attacks can resolve virtually together");
                else Need(overlap==0&&bStart>=aHit-.002f&&bHit-aHit>=1.55f-dt-.002f,
                    "actual reserved casts serialize with full readable second tell");
                GD.Print($"FIELD CAST {(baseline?"BASELINE":"PASS")} realm={realm} overlapFrames={overlap} hitGap={bHit-aHit:F3} "+
                    $"damageA={aDamage:F2} damageB={bDamage:F2} firstTell={firstDeadline-firstStart:F2}");
                await Frames(3);

                // Existing interruption path releases the reservation,
                // not a new hidden cooldown or global cast timer.
                Reset();Lock(a);time+=dt;TickFoe(a,dt);
                Need(a.CastUntil>time,"real interruptable cast");
                Lock(b);ClearWarning(a);time+=dt;TickFoe(b,dt);
                Need(a.CastUntil==0&&b.CastUntil>time&&Mathf.Abs(b.CastUntil-time-1.55f)<.02f,
                    "existing clear allows next focus immediately");
                await Frames(3);

                // A geographically disengaged old caster may not have been
                // ticked yet. Its stale cast must not block a local target.
                Reset();Lock(a);time+=dt;TickFoe(a,dt);
                Need(a.CastUntil>time,"real previous cast");
                body.Position=origin-dir*1.8f;body.ResetPhysicsInterpolation();
                Need(!Engaged(a)&&Engaged(b)&&a.CastUntil>time&&ClearTownPath(body.Position,b.A.Pos),
                    "previous enemy has left actual local detection");
                Lock(b);time+=dt;TickFoe(b,dt);
                Need(b.CastUntil>time,"disengaged stale cast cannot reserve unrelated fight");
                TickFoe(a,dt);Need(a.CastUntil==0,"original disengagement clears cast normally");
                ClearWarning(b);await Frames(3);
            }
            GD.Print(baseline?"FIELD CAST BASELINE COMPLETE 2":"FIELD CAST RESERVATION COMPLETE 2");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
