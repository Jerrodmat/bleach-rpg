using Godot;
using System.IO;

namespace Adventure;

public partial class EscorpionStingCheck : Expedition
{
    public override void _Ready()
    {
        SetPhysicsProcess(false);
        string root=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/escorpion-sting-test"));
        string data=Path.GetFullPath(ProjectSettings.GlobalizePath("user://"));
        if(DisplayServer.GetName()!="headless"||!data.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.Ordinal))
        {
            GD.PrintErr("Use an isolated escorpion-sting-test profile.");
            GetTree().Quit(1);return;
        }
        Callable.From(()=>{_=CheckEscorpionSting();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
    internal void SendStingInput(InputEvent e)=>base._UnhandledInput(e);
}

public partial class Expedition
{
    protected async Task CheckEscorpionSting()
    {
        const float dt=1f/60;
        bool candidate=OS.GetCmdlineUserArgs().Contains("--escorpion-sting-chase");
        var scene=(EscorpionStingCheck)this;
        int count=0,code=0;
        string stage="init";
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.002f;
        async Task Frames(int n=1){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        void Edge(Key key,bool down)
        {
            using var e=new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=down};
            Input.ParseInputEvent(e);scene.SendStingInput(e);
        }
        void Tap(Key key){Edge(key,true);Edge(key,false);}
        void Click()
        {
            foreach(bool down in new[]{true,false})
            {
                using var e=new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=down};
                Input.ParseInputEvent(e);scene.SendStingInput(e);
            }
        }
        // Isolate one fixed target. Run only the production player movement,
        // collision and contact chain. Do not synthesize cost, damage or healing.
        async Task Tick()
        {
            await Frames();
            time+=dt;recovery=Mathf.Max(0,recovery-dt);dodge-=dt;dash-=dt;
            if(recovery<AttackBeat.KeyTolerance)recovery=0;
            cooldown[0]=Mathf.Max(0,cooldown[0]-dt);TickRelease(dt);footwork.Tick(dt);
            var input=MovementInput();
            var v=dodge>0?StepVelocity(dt,input):Vector3.Zero;
            var motion=Approach(v,dt);motion.Y=FlightSpeed(dt);
            var before=body.Position;
            body.Velocity=MoveAdventure(motion,WorldMotion(input,yaw).Normalized(),dt);
            body.MoveAndSlide();
            if(body.IsOnFloor())flow.Land();
            AfterMovement(before,dt);Contact();
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            foreach(string mode in new[]{"cut","master","stock-near","novice","beyond","other-aspect","expired","late",
                "unpayable","side","collateral","precision","pursuit","blocked","new-wall","evaded","segunda","phase"})
            {
                stage=mode;bool fused=mode is "segunda" or "phase";
                string file=ProjectSettings.GlobalizePath($"user://sting-{mode}.json");
                File.WriteAllText(file,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=5,Awakened=true,Level=8,Training=3,OriginStep=3,Pages=2,Realm=2,Cleared=fused?3:2,
                    ArrancarSchema=1,MaskCarving=fused?4:2,Signatures=fused?7:0,PriceStrokes=2,MovementXp=60,Remembered=7
                }));
                var original=File.ReadAllBytes(file);
                j=Journey.Load(file);
                int rank=mode switch{"novice"=>1,"master"=>3,_=>2};
                Need(j.Realm==2&&j.EquipAspect(mode=="other-aspect"?ArrancarAspect.Halcon:ArrancarAspect.Escorpion)
                    &&j.EquipMovement(new MovementBuild(0,0,rank,0)),"legal post-release checkpoint");
                Edge(Key.W,false);Edge(Key.D,false);await Frames(2);
                j.StartTestRun();wardrobe=Wardrobe.Starter(5);Build();if(count==0)SetupNetwork();
                await Frames(4);
                var target=foes.Single(f=>f.WorldId==3);
                var second=foes.Single(f=>f.WorldId==4);
                foreach(var other in foes.Where(f=>f!=target)){other.Hp=0;other.A.Root.Hide();}
                float distance=mode switch{"master"=>13.4f,"beyond"=>12.6f,"stock-near"=>8.5f,_=>11.4f};
                var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(v=>
                    ClearPhysicalMovementSegment(target.Home-v*distance,target.Home+v*1.5f));
                Need(axis!=Vector3.Zero,"clear approach");
                var start=target.Home-axis*distance;
                body.Position=start;body.ResetPhysicsInterpolation();yaw=Facing(axis);guard=false;time=10+count*20;
                life=MaxLife-30;saveAt=0;world.Stream(start,Vector3.Zero);
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&!Friendly(target)&&target.Max==target.Hp,"real grounded hunt");
                Tap(Key.Tab);Need(focus==target,"native lock");
                release.Land(true,false,false,false);
                Tap(Key.V);Need(Released&&Form==5&&!release.Segunda,"V release");
                if(mode=="collateral")
                {
                    second.Hp=second.Max;second.A.Pos=target.A.Pos-axis*.8f;second.A.Root.Show();
                }
                if(mode=="segunda"){Tap(Key.V);Need(release.Segunda,"evolved release");}
                Need(int.TryParse(j.KeyForArt(1),out int key),"equipped Bala");
                Tap((Key)((int)Key.Key0+key));
                int hp=target.Hp;float hpBeforeCut=life;
                Need(hp>0&&hp<target.Max&&Near(energy,90)&&cooldown[0]>0,"positive paid primary");
                var mark=target.Sting;
                Need(mode=="other-aspect"?mark==null:mark!=null&&Near(target.StingUntil,time+4),"existing diamond");
                if(mode=="collateral")
                {
                    Need(second.Sting!=null&&second.Hp<second.Max,"real marked collateral");
                    focus=second;
                }
                if(mode=="phase"){Tap(Key.V);Need(release.Segunda,"phase change");}
                if(mode=="precision")flow.RewardTiming(time);
                if(mode=="pursuit")OfferPursuit(target);
                if(mode=="unpayable")energy=StepCost-1;
                if(mode is "expired" or "late")
                {
                    float age=mode=="expired"?4.05f:3.7f;
                    time+=age;TickRelease(age);cooldown[0]=recovery=0;
                }
                async Task Wall(float along)
                {
                    var wall=new StaticBody3D{Position=start+axis*along+Vector3.Up,CollisionLayer=1};
                    wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{
                        Size=axis.X==0?new Vector3(4,2,.16f):new Vector3(.16f,2,4)}});
                    world.AddChild(wall);await Frames(2);
                    Need(!ClearPhysicalMovementSegment(body.Position,target.A.Pos),"wall active");
                }
                if(mode=="blocked")await Wall(4);
                var held=mode=="side"?Key.D:Key.W;
                Edge(held,true);await Frames(2);
                float before=energy;int price=StepCost,xp=j.MovementXp;
                Tap(Key.Shift);
                bool extended=candidate&&(mode is "cut" or "master" or "segunda" or "new-wall" or "evaded");
                if(mode=="unpayable")
                    Need(dodge<=0&&Near(before,energy)&&!HeightStep&&steps.Count(time)==0,"unpaid step declined");
                else
                {
                    Need(Near(dodge,Footwork.Duration)&&Near(energy,before-price)&&dash>0&&steps.Count(time)==1,
                        "one charged Sonído");
                    Need(HeightStep==(extended||mode=="pursuit")&&Pursuing==(mode=="pursuit"),"dispatch priority");
                    if(mode=="precision")Need(perfectUntil<=time&&flow.CounterUntil>time,"precision untouched");
                    if(mode=="new-wall")await Wall(6.8f);
                    for(int i=0;i<15&&dodge>0;i++)await Tick();
                    float moved=Flat(body.Position-start).Length();
                    Need(dodge<=0&&j.MovementXp==xp+(mode=="pursuit"?3:0)&&target.Sting==mark&&target.Hp==hp&&Near(life,hpBeforeCut),
                        "no free attack, heal, mark spend or pursuit XP");
                    if(mode=="blocked")Need(moved<4,"pre-existing wall");
                    else if(mode=="new-wall")Need(moved<6.8f&&moved>5.7f,"swept wall after dispatch");
                    else if(mode!="pursuit"&&mode!="side")
                        Need(Mathf.Abs(moved-(extended?distance-1.6f:6))<.12f,"step travel "+moved);
                    if(mode is "cut" or "master" or "segunda" or "evaded" or "stock-near")
                    {
                        Edge(held,false);await Frames(2);
                        Click();
                        bool reachable=extended||mode=="stock-near";
                        Need(reachable?pending is {} hit&&hit.Target==target&&Near(hit.At,time+AttackBeat.For(5,1).Contact):
                            pending==null,"manual cut on native reach and clock");
                        if(mode=="evaded")target.A.Pos+=axis*6;
                        for(int i=0;i<14&&pending!=null;i++)await Tick();
                        bool landed=reachable&&mode!="evaded";
                        Need(pending==null&&(landed?target.Hp<hp&&target.Sting==null&&Near(life,hpBeforeCut+(mode=="segunda"?15:8)):
                            target.Hp==hp&&target.Sting==mark&&Near(life,hpBeforeCut)),"contact must consume and heal only on hit");
                        GD.Print($"COMBAT-13 {mode} landed={landed} distance={moved:F2} cost={price} heal={life-hpBeforeCut}");
                    }
                }
                Edge(held,false);
                Need(original.SequenceEqual(File.ReadAllBytes(file)),"seed unchanged");
                count++;
            }
            GD.Print($"COMBAT-13 COMPLETE candidate={candidate} cases={count}");
        }
        catch(Exception ex){GD.PrintErr($"COMBAT-13 {stage} {ex}");code=1;}
        finally
        {
            try{if(j!=null){Edge(Key.W,false);Edge(Key.D,false);}}
            catch(Exception ex){GD.PrintErr($"COMBAT-13 cleanup {ex}");code=1;}
            finally{GetTree().Quit(code);}
        }
    }
}
