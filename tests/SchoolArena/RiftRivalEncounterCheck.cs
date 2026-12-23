using Godot;
using System.IO;

namespace Adventure;

public partial class RiftRivalEncounterCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/rift-rival-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated rift-rival test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckRiftRival();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckRiftRival()
    {
        const float dt=1f/60;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string path=ProjectSettings.GlobalizePath("user://rift-rival.json");
            File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(new{
                Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=0,Cleared=0
            }));
            j=Journey.Load(path);j.StartTestRun();wardrobe=Wardrobe.Starter(1);
            Build();SetupNetwork();await Frames(4);
            Need(j.JoinFaction(Banner.Home),"actual faction membership");
            // Actual accepted lethal hits (fixture power only), not synthetic
            // save flags for wave, timer, resistance or reward.
            async Task Kill(Foe f)
            {
                world.Stream(f.A.Pos,Vector3.Zero);await Frames(3);
                var step=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}
                    .FirstOrDefault(v=>ClearTownPath(f.A.Pos+v*2,f.A.Pos));
                Need(step!=Vector3.Zero,"clear lethal fixture lane "+f.WorldId);
                body.Position=f.A.Pos+step*2;body.ResetPhysicsInterpolation();
                yaw=Facing(-step);
                ApplyDamage(1,f,9999,8);
                Need(f.Hp<=0,"actual accepted kill "+f.WorldId);
            }
            foreach(var f in foes.Where(x=>x.WorldId is 2 or 4 or 6).ToArray())await Kill(f);
            Need(j.LocalRift&&j.Invasion==RiftPhase.Herald&&j.RiftSeconds==Journey.RiftDuration,"actual eastern rift trigger");
            TickFactions(dt);await Frames(2);
            var herald=invader??throw new InvalidOperationException("Herald did not spawn");
            Need(herald.InvasionRole==RiftPhase.Herald&&herald.WorldId==8,"actual first wave");
            // Drive the existing defeat callback, then let the same world
            // update spawn wave two at the live east breach.
            await Kill(herald);
            Need(j.Invasion==RiftPhase.Rival&&invader==null,"actual Herald transition");
            TickFactions(dt);await Frames(2);
            var rival=invader??throw new InvalidOperationException("Ena did not spawn");
            Need(rival.InvasionRole==RiftPhase.Rival&&rival.WorldId==9&&rival.Hp==j.RivalHp,"actual second wave");
            foreach(var f in foes.Where(x=>x!=rival)){f.Hp=0;f.A.Root.Hide();}
            var origin=rival.Home;
            var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                ClearTownPath(origin,origin+a*7)&&ClearTownPath(origin,origin+a*7+a.Cross(Vector3.Up)*2)&&
                ClearTownPath(origin+a*7,origin+a*7+a.Cross(Vector3.Up)*2));
            Need(axis!=Vector3.Zero,"real open eastern lane");
            var side=axis.Cross(Vector3.Up);
            void Reset(float gap,bool locked,bool late)
            {
                time+=20;clashReady=0;rival.Recover();ClearWarning(rival);rival.Delay=rival.NextCast=0;
                rival.A.Pos=origin;rival.Hp=late?rival.Max/2:rival.Max;
                body.Position=origin+axis*gap;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                focus=locked?rival:null;allyFocus=null;yaw=Facing(-axis);
                guard=false;dodge=dash=ward=recovery=0;evadeUntil=0;flow=new();release=new();
                life=MaxLife;energy=100;Array.Clear(cooldown);counterTarget=null;
            }
            void Tick()
            {
                time+=dt;dodge=Mathf.Max(0,dodge-dt);recovery=Mathf.Max(0,recovery-dt);
                TickFoe(rival,dt);
            }
            int ticks=0;
            float Finish()
            {
                float prior=life;ticks=0;
                while(rival.CastUntil>0&&ticks++<120)Tick();
                Need(rival.CastUntil==0&&ticks<120&&rival.HadoWarning==null,"one completed cast and warning cleanup");
                return prior-life;
            }
            Reset(7,true,false);await Frames(2);
            Need(Engaged(rival),"actual rival range at east crossing");
            Tick();
            Need(Mathf.Abs(rival.CastUntil-time-1.55f)<.02f&&Mathf.Abs(rival.NextCast-time-9f)<.02f,"unchanged original Cero clock");
            float stood=Finish();
            Need(stood>0,"real stationary cast damages");
            await Frames(40);
            Reset(7,true,false);Tick();
            bool lane=rival.HadoWarning!=null;
            if(!baseline)
            {
                Need(lane,"real fixed Gran Rey lane");
                var warning=rival.HadoWarning!;
                Need(warning.Name=="RiftGranReyLane"&&Mathf.Abs(((PlaneMesh)warning.Mesh).Size.X-2.7f)<.001f,
                    "exact lane width from real warning");
            }
            body.Position+=side*2;body.ResetPhysicsInterpolation();
            float avoided=Finish();
            if(baseline)Need(!lane&&Mathf.Abs(stood-avoided)<.02f,"baseline homing blast still hits sidestep");
            else
            {
                Need(avoided==0&&rival.A.Tag.Text=="OPEN · STEP IN","real sidestep wins recovery");
                var impact=worldActors.GetNodeOrNull<MeshInstance3D>("RiftRival_CommittedGranRey");
                Need(impact!=null&&impact.Mesh is ArrayMesh beam&&beam.GetAabb().Size.Length()<30,
                    "retiring real Cero art");
                Vector3 stationary=rival.A.Pos;
                body.Position=origin+axis*2;Tick();
                Need(rival.A.Pos.DistanceTo(stationary)<.001f&&rival.Delay>0&&rival.A.Tag.Text=="OPEN · STEP IN",
                    "ordinary recovery becomes actionable counter window");
                while(rival.Delay>0&&ticks++<240)Tick();
                Need(rival.Delay<=0&&rival.Windup==0,"full original recovery ends before next attack");
                Tick();Need(rival.Windup>0,"normal attack resumes after opportunity");
            }
            GD.Print($"RIFT RIVAL {(baseline?"BASELINE":"PASS")} stood={stood:F2} sidestep={avoided:F2} lane={lane}");

            Reset(7,false,false);Tick();
            Need(rival.CastUntil==0,"healthy unselected rival retains original pursuit");
            Reset(2,false,false);
            // Bring Ena through the actual health gate with accepted damage.
            // Only transient actor state/position is reset to replay the tell.
            int blows=0;
            while(rival.Hp*100>rival.Max*55&&blows++<20)ApplyDamage(1,rival,8,8);
            Need(rival.Hp>0&&rival.Hp*100<=rival.Max*55&&blows<20,"real half-health gate");
            rival.Recover();ClearWarning(rival);rival.A.Pos=origin;rival.Delay=rival.NextCast=0;
            body.Position=origin+axis*7;body.ResetPhysicsInterpolation();focus=null;guard=false;
            time+=20;recovery=dodge=dash=0;combatUntil=0;energy=100;counterTarget=null;
            Tick();
            if(baseline)Need(rival.CastUntil==0,"baseline low-health rival still needs lock");
            else
            {
                Need(rival.HadoWarning!=null&&rival.CastUntil>time&&
                    Mathf.Abs(rival.CastUntil-time-1.55f)<.02f&&Mathf.Abs(rival.NextCast-time-9)<.02f,
                    "actual half-health independent commitment");
                // Real Shift after the cast is committed, without an enemy
                // lock. Confirm the actual defense reward, not a forced flag.
                ticks=0;while(rival.CastUntil-time>.066f&&ticks++<120)Tick();
                Need(rival.CastUntil>time&&ticks<120,"late Cero dodge timing");
                PressShift();
                Need(counterTarget==rival&&precision=="Perfect dodge","real dodge earned native counter on threatened lane");
                Need(Finish()==0,"actual dodge avoids Cero");
            }
            ClearWarning(rival);
            int coins=j.Coins,renown=j.Reputation(j.Allegiance);
            await Kill(rival);
            Need(j.RiftWins==1&&j.Reputation(j.Allegiance)==renown+1&&j.Coins>=coins+30&&
                j.RivalResistance==1&&j.Invasion==RiftPhase.Quiet&&invader==null,
                "original reward, adaptive resistance and next-event eligibility");
            int after=j.Coins;
            Need(j.DefeatInvader(RiftPhase.Rival,1)==""&&j.Coins==after,"no double reward");
            TickFactions(dt);await Frames(3);
            Need(breach==null&&invader==null,"event cleanup");
            GD.Print(baseline?"RIFT RIVAL BASELINE COMPLETE":"RIFT RIVAL ENCOUNTER COMPLETE");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
