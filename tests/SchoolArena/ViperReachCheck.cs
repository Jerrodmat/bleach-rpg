using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class ViperReachCheck : Expedition
{
    public override void _Ready()
    {
        SetPhysicsProcess(false);
        string box=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/viper-reach-test"));
        string user=Path.GetFullPath(ProjectSettings.GlobalizePath("user://"));
        if(DisplayServer.GetName()!="headless" || !user.StartsWith(box+Path.DirectorySeparatorChar,StringComparison.Ordinal))
        {
            GD.PrintErr("Use an isolated headless viper-reach-test sandbox.");
            GetTree().Quit(1);return;
        }
        Callable.From(()=>{_=CheckViperReach();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
    internal void ViperTick()=>base._PhysicsProcess(1.0/60);
    internal void ViperEdge(InputEvent e)=>base._UnhandledInput(e);
}

public partial class Expedition
{
    protected async Task CheckViperReach()
    {
        var scene=(ViperReachCheck)this;
        string[] rounds=["edge","advance","step"];
        int code=1,count=0;
        string test="init";
        bool ready=false;
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.001f;
        async Task Frames(int n=1){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Tick(int n=1){for(int i=0;i<n;i++){await Frames();scene.ViperTick();}}
        async Task Until(Func<bool> done,int limit,string why)
        {
            for(int i=0;i<limit&&!done();i++)await Tick();
            Need(done(),why);
        }
        void Send(InputEvent e,bool poll=false)
        {
            Need(ready && j!=null && j.IsTestRun,"validated test profile before input");
            if(poll)Input.ParseInputEvent(e);
            scene.ViperEdge(e);
        }
        void KeyEdge(Key key,bool down)
        {
            using var e=new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=down};
            Send(e,key==Key.W);
        }
        void Tap(Key key){KeyEdge(key,true);KeyEdge(key,false);}
        void Mouse(MouseButton button,bool down)
        {
            using var e=new InputEventMouseButton{ButtonIndex=button,Pressed=down,
                ButtonMask=down?(button==MouseButton.Left?MouseButtonMask.Left:MouseButtonMask.Right):0};
            Send(e,true);
        }
        void Click(){Mouse(MouseButton.Left,true);Mouse(MouseButton.Left,false);}
        void ReleaseInputs(){KeyEdge(Key.W,false);Mouse(MouseButton.Right,false);Mouse(MouseButton.Left,false);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string seed=ProjectSettings.GlobalizePath("user://viper-reach.json");
            byte[] original=System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new{
                Route=1,Awakened=true,Level=3,Training=3,OriginStep=3,Realm=2,Cleared=2,
                BellflowerRank=3,ShikaiShown=true,BladeQuestStarted=true,BladeProofs=7,BladePact=true,
                Uses=new[]{1,1,1,1}
            });
            using(var output=new FileStream(seed,FileMode.CreateNew,System.IO.FileAccess.Write))output.Write(original);
            foreach(bool bankai in new[]{false,true})
            foreach(string mode in rounds)
            {
                ready=false;test=(bankai?"bankai-":"shikai-")+mode;
                bool far=mode=="edge",step=mode=="step";
                j=Journey.Load(seed);
                int school=Array.FindIndex(j.Schools,s=>s.Name=="Viper Reed");
                Need(j.Awakened&&j.Route==1&&j.Level==3&&j.Realm==2&&j.Cleared==2&&!j.OpeningActive&&
                    j.BankaiProofCount==3&&j.SpiritBond==3&&j.BankaiUnlocked&&j.ReleaseUnlocked&&
                    school>=0&&j.Study(school)&&j.ActiveSchool is {Name:"Viper Reed"}&&j.EquipTalent(Talent.None)&&
                    j.PatrolIdentity.Side==Banner.None&&j.Movement.Footwork==0,
                    "graduate eligible for Viper Reed");
                j.StartTestRun();
                j.BindSkill(8,11);j.BindSkill(9,12);
                Need(j.KeyForArt(11)=="9"&&j.KeyForArt(12)=="0","actual school bindings");
                swordStyle=1;wardrobe=Wardrobe.Starter(1);Build();RefreshSkills();
                if(count==0)SetupNetwork();
                ready=true;ReleaseInputs();await Frames(4);
                int xp=j.Xp,coins=j.Coins;
                var target=foes.Single(f=>f.WorldId==3);
                var hunter=foes.Single(f=>f.WorldId==4);
                // Isolate two bouts. No injected HP, hostile clocks, meter, hit or counter.
                foreach(var f in foes.Where(f=>f!=hunter).ToArray()){f.A.Root.Hide();foes.Remove(f);}
                body.Position=target.Home+Vector3.Back*8;
                body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                hunter.A.Pos=body.Position+Vector3.Forward*1.9f;
                world.Stream(body.Position,Vector3.Zero);await Frames(3);
                body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&hunter.Hp==230&&target.Hp==230&&!Friendly(hunter)&&!Friendly(target)&&
                    !Released&&release.Charge==0&&!Online&&!inDojo&&Form==1,"isolated field");
                Tap(Key.V);Need(!Released,"empty V denied");
                Tap(Key.Tab);Need(focus==hunter,"hunter lock");
                int[] charge=[14,28,54,68,82,100];
                for(int n=0;n<6;n++)
                {
                    int before=hunter.Hp;
                    Click();
                    Need(pending?.Target==hunter&&flow.Beat==AttackBeat.Sword(1,n%3+1)&&
                        !flow.Aerial&&!flow.Countering,"ordinary one-handed strike");
                    await Until(()=>pending==null,24,"live strike deadline");
                    Need(flow.Confirmed&&lastHit==hunter&&hunter.Hp>0&&hunter.Hp<before&&
                        release.Charge==charge[n],"earned gauge "+n);
                    await Until(()=>recovery<=0,24,"strike recovery");
                }
                Tap(Key.Tab);Need(focus==null,"unlock hunter");
                Need(j.Rank(Discipline.Zanjutsu)==2&&j.Power==20,"stable one-handed training");
                Tap(Key.V);
                Need(Released&&!release.Bankai&&Near(release.Remaining,12)&&Near(energy,100)&&
                    CombatTechniqueName(11)=="Shinso: Extend","Shikai");
                await Tick(15);
                var first=player.RegaliaFx;
                Need(first?.ShinsoBladeAnchor!=null&&first.Visual.Equipped?.Name=="Viper Reed","Shikai steel");
                if(bankai)
                {
                    Tap(Key.V);
                    Need(release.Bankai&&Near(release.Remaining,12)&&energy==100&&player.RegaliaFx!=first,
                        "ordinary Bankai renewal");
                    await Tick(3);
                }
                var owner=player.RegaliaFx;
                var hilt=owner?.ShinsoBladeAnchor;
                Need(hilt!=null&&owner!.Peak==bankai&&hud.SkillIds[8]==11&&hud.SkillIds[9]==12&&
                    CombatTechniqueName(12)==(bankai?"Kamishini no Yari: Flash":"Shinso: Flash Thrust")&&
                    j.TechniqueFor(11).Range==18&&j.TechniqueFor(12).Range==20,"current weapon and reach");
                hunter.A.Root.Hide();foes.Remove(hunter);
                // Choose one lane between bouts. From this point the sentry and player
                // move only through the native controller, reactions and AI.
                var start=Flat(body.Position);
                var axis=new[]{Vector3.Forward,Vector3.Right,Vector3.Left,Vector3.Back}.FirstOrDefault(v=>
                    ClearPhysicalMovementSegment(start-v*3.3f,start+v*19.2f)&&
                    ClearPhysicalMovementSegment(start+v*4,start+v*4+v.Cross(Vector3.Up)*6.5f));
                Need(axis!=Vector3.Zero,"open field lane");
                yaw=Facing(axis);
                target.A.Pos=start+axis*(far?18.6f:11.6f);target.A.Root.Show();foes.Add(target);
                Tap(Key.Tab);
                float Gap()=>body.Position.DistanceTo(target.A.Pos);
                bool Owns()=>focus==target&&target.Hp>0&&foes.Contains(target)&&
                    player.RegaliaFx==owner&&owner?.ShinsoBladeAnchor==hilt&&
                    ClearTownPath(body.Position,target.A.Pos)&&Released&&release.Bankai==bankai;
                bool Marked()=>Owns()&&schoolTarget==target&&sequence.Marked(target,time);
                Need(Owns()&&FieldCastActor(target)&&EnemyProgress.Role(target.WorldId)==EnemyRole.Sentry,
                    "sentry lock");
                async Task ApproachTo(float stop)
                {
                    KeyEdge(Key.W,true);
                    await Until(()=>Gap()<=stop,55,"walk to "+stop);
                    KeyEdge(Key.W,false);
                    Need(Owns(),"same foe after walk");
                }
                void Denied(Key key,bool marked)
                {
                    float sp=energy,opening=extraCooldowns[11],finish=extraCooldowns[12],clock=release.Remaining;
                    int hp=target.Hp;
                    Need(recovery<=0&&dodge<=0&&Owns(),"range is the only block");
                    Tap(key);
                    Need(Owns()&&energy==sp&&extraCooldowns[11]==opening&&extraCooldowns[12]==finish&&
                        release.Remaining==clock&&target.Hp==hp&&recovery<=0&&motionTime<=0&&
                        flow.BufferedSlot==-1&&Marked()==marked,"denied edge keeps cooldown, SP and mark");
                }
                if(far)
                {
                    Need(Gap()>18&&Gap()<19,"beyond opener");
                    Denied(Key.Key9,false);
                    await ApproachTo(17.99f);
                    Need(Gap()>17.72f,"just inside opener reach");
                }
                float at=Gap(),beforeSP=energy;
                int hp0=target.Hp;
                var origin=body.Position;
                Tap(Key.Key9);
                int openingLoss=hp0-target.Hp;
                Need(Marked()&&openingLoss==(bankai?46:37)&&Near(energy,beforeSP-16)&&Near(recovery,.28f)&&
                    Near(extraCooldowns[11],5)&&Near(motionTime,.16f)&&CurrentPlay is {Trick:Adventure.Trick.Advance},
                    "one accepted thrust on the original primary");
                await Tick(17);
                Need(Marked()&&Engaged(target)&&recovery<=0&&motionTime<=0&&Gap()>12&&
                    Near(Flat(body.Position-origin).Length(),2.8f)&&target.Hp==hp0-openingLoss,
                    "recoil leaves the marked foe beyond Advance");
                Denied(Key.Key9,true);
                Need(!playSpent&&extraCooldowns[11]>0&&CurrentPlay is {Trick:Adventure.Trick.Advance},
                    "failed recast remains available");
                if(far)
                {
                    Need(Gap()>20,"recoil also put finale out of range");
                    Denied(Key.Key0,true);
                    await ApproachTo(19.8f);
                    Need(Gap()>19&&Gap()<=20&&Marked()&&!playSpent,"back in finale reach only");
                }
                else
                {
                    Need(target.CastUntil>time,"sentry tracking cast applies pressure");
                    await ApproachTo(11.8f);
                    await Tick(7);
                    Need(Marked()&&Gap()>10.9f&&Gap()<=12&&target.CastUntil>time,"now inside Advance");
                    var from=body.Position;
                    float cd=extraCooldowns[11],budget=energy;
                    Tap(Key.Key9);
                    Need(Marked()&&playSpent&&CurrentPlay==null&&Near(recovery,.18f)&&
                        extraCooldowns[11]==cd&&energy==budget&&Near(playMotion.Length(),5),
                        "one full recast without a second opener charge");
                    if(step)
                    {
                        await Tick(3);
                        float radial=Gap();int price=StepCost;
                        Need(Marked()&&motionTime>0&&Near(Flat(body.Position-from).Length(),1.5625f)&&
                            !TravelStep&&price>0,"interrupt the rush during travel");
                        budget=energy;
                        Tap(Key.Shift);
                        Need(dodge>0&&footwork.Orbiting&&Near(energy,budget-price)&&Marked(),
                            "target-locked paid Shunpo");
                        await Tick();
                        Need(motionTime<=0&&playSpent&&Marked(),"step cancels the remaining Advance");
                        await Tick(14);
                        Need(dodge<=0&&dash>0&&Mathf.Abs(Gap()-radial)<.15f&&Marked(),
                            "orbit has no deferred rush or refund");
                    }
                    else
                    {
                        await Tick(11);
                        Need(recovery<=0&&motionTime<=0&&Near(Flat(body.Position-from).Length(),5)&&
                            Marked()&&Gap()<at-4,"full rush meets Ambush");
                    }
                    Need(target.CastUntil>time&&target.Hp==hp0-openingLoss,"no recast hit or interruption");
                    Denied(Key.Key9,true);
                }
                bool linked=Mathf.Abs(Gap()-at)>=4;
                Need(linked==(!far&&!step)&&hud.SchoolLinkReady==linked&&Marked()&&
                    Gap()<=20&&recovery<=0&&energy>=24&&extraCooldowns[12]<=0,"actual Ambush preview");
                beforeSP=energy;int remaining=target.Hp;
                Tap(Key.Key0);
                int finalLoss=remaining-target.Hp;
                Need(Owns()&&finalLoss==(linked?(bankai?128:103):(bankai?95:76))&&
                    Near(energy,beforeSP-24)&&Near(extraCooldowns[12],6)&&Near(recovery,.28f)&&
                    !sequence.Marked(target,time)&&schoolTarget==null,"one paid point finale");
                Tap(Key.Key0);
                await Tick(12);
                Need(Owns()&&target.Hp==remaining-finalLoss&&Near(extraCooldowns[12],5.8f)&&
                    Near(hilt!.Scale.Y,1)&&j.Xp==xp&&j.Coins==coins,"same hilt at rest, no duplicate contact");
                Need(original.SequenceEqual(File.ReadAllBytes(seed)),"isolated test save");
                GD.Print($"COMBAT-46 {test} pass open={openingLoss} final={finalLoss} linked={linked}");
                count++;
            }
            code=0;
        }
        catch(Exception ex){GD.PrintErr($"COMBAT-46 {test} {ex}");code=1;}
        finally
        {
            try{if(ready)ReleaseInputs();}
            catch(Exception ex){GD.PrintErr($"COMBAT-46 cleanup {ex}");code=1;}
            finally
            {
                if(code==0)GD.Print($"COMBAT-46 COMPLETE cases={count}");
                GetTree().Quit(code);
            }
        }
    }
}
