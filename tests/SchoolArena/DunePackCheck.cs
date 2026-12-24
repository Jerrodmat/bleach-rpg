using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class DunePackCheck:Expedition
{
    public override void _Ready()
    {
        SetPhysicsProcess(false);
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/dune-pack-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://"))
            .StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.Ordinal))
        {GD.PrintErr("Use isolated Dune Pack test profile");GetTree().Quit(1);return;}
        Callable.From(()=>{_=RunDunePack();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task RunDunePack()
    {
        const float dt=1f/60f;
        bool enabled=OS.GetCmdlineUserArgs().Contains("--dune-pack");
        static void Need(bool ok,string reason){if(!ok)throw new InvalidOperationException(reason);}
        async Task Frame(){await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string file=ProjectSettings.GlobalizePath("user://dune-pack.json");
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Realm":2,"Cleared":2}""");
            j=Journey.Load(file);
            Need(j.Route==1&&j.Realm==2&&j.Awakened,"Hueco profile");
            j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();SetupNetwork();
            for(int i=0;i<5;i++)await Frame();
            var h=foes.Single(x=>x.WorldId==1);
            var blade=foes.Single(x=>x.WorldId==2);
            var caster=foes.Single(x=>x.WorldId==3);
            foreach(var f in foes.Where(x=>x!=h&&x!=blade&&x!=caster)){f.Hp=0;f.A.Root.Hide();}
            int xp=j.Xp,coins=j.Coins;
            var center=new Vector3(0,0,-10.8f);
            void Reset()
            {
                time+=12;focus=null;guard=false;life=MaxLife;energy=100;flow=new();
                clashReady=dodge=dash=recovery=ward=0;
                body.Position=center;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                foreach(var f in new[]{h,blade,caster})
                {
                    ClearWarning(f);f.Recover();f.Hp=f.Max;f.Delay=f.NextCast=0;
                    f.A.Root.Show();
                }
                h.A.Pos=center+Vector3.Forward*4.2f;
                blade.A.Pos=center+Vector3.Back*1.5f;
                caster.A.Pos=center+Vector3.Forward*7.5f;
                Need(HuecoHunter(h)&&FieldCastActor(caster)&&FieldCastActor(blade)&&
                     Engaged(caster)&&Engaged(blade)&&Engaged(h)&&ClearTownPath(caster.A.Pos,center),
                     "real engaged ordinary trio");
            }
            void Tick(params Foe[] actors)
            {
                time+=dt;
                foreach(var f in actors)TickFoe(f,dt);
            }
            void CastStarted()
            {
                Need(Mathf.Abs(caster.CastUntil-time-1.55f)<.001f&&
                     Mathf.Abs(caster.NextCast-time-9)<.001f&&caster.HadoWarning==null,
                     "original tracking Bala, full warning and cooldown");
            }
            void CastYield()
            {
                if(enabled)Need(caster.CastUntil==0&&caster.NextCast==0,"new cast waits without cost");
                else CastStarted();
            }
            Reset();await Frame();
            Tick(blade);
            Need(blade.Windup==EnemyDuration(blade)&&blade.Warning!=null&&InsideAttack(blade),"natural flanker strike");
            var warning=blade.Warning;
            focus=caster;
            Tick(blade,caster);
            Need(blade.Warning==warning&&Mathf.Abs(blade.Windup-(blade.Duration-dt))<.001f,"switch keeps original tell");
            CastYield();
            ClearWarning(blade);
            if(enabled){Tick(caster);CastStarted();}
            float due=caster.CastUntil;
            focus=null;
            int ticks=0;
            while(caster.CastUntil>0&&++ticks<130)Tick(caster);
            Need(caster.CastUntil==0&&time>=due&&time<due+dt+.001f&&
                 Mathf.Abs(MaxLife-life-IncomingDamage(caster)*FieldAtPlayer().Incoming)<.02f,
                 "unlock preserves committed Bala hit and original damage");
            GD.Print("DUNE PACK ordinary blade -> focus -> interrupt -> full Bala PASS");

            async Task Lunge(bool move,bool late=false)
            {
                Reset();await Frame();
                Tick(h);
                Need(h.HunterLunge&&h.Warning!=null&&h.Windup==EnemyDuration(h)&&InsideAttack(h),
                     "ordinary fixed Hunter lunge");
                var mark=h.HunterLanding;
                int frame=0;
                while(h.Windup>0&&frame++<75)
                {
                    await Frame();
                    body.Velocity=(move&&body.Position.X<3.25f?Vector3.Right*6.4f:Vector3.Zero)+Vector3.Down;
                    body.MoveAndSlide();
                    if(late&&h.Windup<=dt)
                    {
                        blade.A.Pos=mark+Vector3.Right*5.3f;
                        float flankGap=Flat(body.Position-blade.A.Pos).Length();
                        Need(flankGap<EnemyRadius(blade)-.4f&&
                            !EnemyProgress.Overlap(EnemyRadius(blade),EnemyRadius(h),
                                Flat(blade.A.Pos-mark).LengthSquared(),0),"outside disc overlap with reachable flank");
                        Tick(blade,h);
                        Need(h.HunterRestUntil>time&&
                            (enabled?blade.Warning==null&&blade.A.Tag.Text=="CIRCLING":
                                blade.Warning!=null&&blade.Windup==EnemyDuration(blade)&&InsideAttack(blade)),
                            "last-tick flank beside a missed lunge");
                        GD.Print($"DUNE PACK late flank gap={flankGap:F3} enabled={enabled}");
                    }
                    else Tick(h);
                }
                Need(frame<75&&h.Warning==null&&h.A.Pos.DistanceTo(mark)<.02f&&
                     Mathf.Abs(h.Delay-HunterStrike(h).Recovery)<.001f,"actual landing and recovery");
                if(move)Need(body.Position.X is >=3.2f and <3.5f&&life==MaxLife&&
                    Mathf.Abs(h.HunterRestUntil-time-HunterStrike(h).Recovery)<.001f,"walk out earns original opening");
                else Need(h.HunterRestUntil==0&&Mathf.Abs(MaxLife-life-HunterStrike(h).Damage*FieldAtPlayer().Incoming)<.02f,
                          "standing takes full lunge, no opening");
            }
            await Lunge(true,true);
            await Lunge(true);
            // A real flanker at the player's side must spend the opening
            // circling, then get a complete new warning.
            blade.A.Pos=body.Position+Vector3.Back*1.4f;
            float until=h.HunterRestUntil;
            Tick(h,blade);
            if(enabled)
            {
                Need(blade.Windup==0&&blade.Warning==null&&blade.A.Tag.Text=="CIRCLING"&&
                    blade.A.LocalMotion.LengthSquared()>.01f,"visible spacing instead of immediate hit");
                while(time+dt<until)
                {
                    Tick(h,blade);
                    Need(blade.Windup==0&&h.HunterRestUntil==until,"no stacked flank during earned opening");
                }
                int chase=0;
                while(blade.Windup<=0&&chase++<150)Tick(blade);
                Need(time>=until&&chase<150,"natural re-entry after original deadline");
            }
            Need(blade.Warning!=null&&blade.Windup==EnemyDuration(blade)&&InsideAttack(blade),"complete flank warning");
            GD.Print($"DUNE PACK sidestep -> melee re-entry relative to rest end {time-until:F3} sec");

            await Lunge(true);
            caster.A.Pos=body.Position+Vector3.Forward*7.5f;
            focus=caster;
            Tick(h,caster);CastYield();
            if(enabled)
            {
                focus=null;Tick(h,caster);
                Need(caster.CastUntil==0&&caster.NextCast==0,"no queued cast following unlock");
                body.Position+=Vector3.Right*1.4f;body.ResetPhysicsInterpolation();
                focus=caster;Tick(h,caster);CastStarted();
                Need(h.HunterRestUntil>time,"no global reservation away from the landing");
            }
            await Lunge(false);
            focus=caster;Tick(h,caster);CastStarted();
            Reset();focus=caster;Tick(caster);CastStarted();
            float fixedDue=caster.CastUntil;
            focus=blade;Tick(blade,caster);
            Need(caster.CastUntil==fixedDue&&blade.Warning==null,"reverse order preserves caster-first spacing");
            Need(j.Coins==coins&&j.Xp==xp,"no added rewards");
            GD.Print($"DUNE PACK COMPLETE enabled={enabled} active melee, miss, leave, hit and reverse order");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
