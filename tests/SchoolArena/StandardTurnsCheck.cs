using Godot;
using System.IO;

namespace Adventure;

public partial class StandardTurnsCheck : Expedition
{
    public override void _Ready()
    {
        try
        {
            SetPhysicsProcess(false);
            Callable.From(()=>{_=CheckStandardTurns();}).CallDeferred();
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
    protected async Task CheckStandardTurns()
    {
        const float dt=1f/60f;
        int code=1;
        bool validated=false,enabled=false;
        string stage="setup";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        StaticBody3D? wall=null;
        var scene=(StandardTurnsCheck)this;
        void Edge(Key key,bool down)
        {
            Need(validated,"no action before validation");
            using var e=new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=down};
            Input.ParseInputEvent(e);scene.Deliver(e);
        }
        void Tap(Key key){Edge(key,true);Edge(key,false);}
        void Stop(){Edge(Key.A,false);Edge(Key.D,false);Edge(Key.W,false);}
        try
        {
            string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/standard-turns-test"));
            Need(DisplayServer.GetName()=="headless" && Path.GetFullPath(ProjectSettings.GlobalizePath("user://"))
                .StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.Ordinal),"isolated headless sandbox");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            enabled=OS.GetCmdlineUserArgs().Contains("--standard-turns");
            string seed=ProjectSettings.GlobalizePath("user://standard-turns.json");
            var receipts=new int[Contracts.Count];
            for(int i=0;i<9;i++)receipts[i]=3;
            receipts[9]=2;
            using(var stream=new FileStream(seed,FileMode.CreateNew,System.IO.FileAccess.Write,FileShare.None))
                System.Text.Json.JsonSerializer.Serialize(stream,new{
                    Route=2,Awakened=true,Level=43,Training=3,OriginStep=3,Realm=1,Cleared=3,
                    Examined=new[]{true,true,true},ContractReceipts=receipts
                });
            j=Journey.Load(seed);j.StartTestRun();
            Need(j.IsTestRun && j.Route==2 && j.Level==43 && j.Training==3 && j.Awakened &&
                !j.OpeningActive && j.Cleared==3 && j.Realm==1 && j.ContractTier==26 &&
                j.ContractStep(26)==2 && j.CanPlayContract(26),"validated local checkpoint");
            wardrobe=Wardrobe.Starter(2);Build();RefreshSkills();SetupNetwork();await Frames(4);
            Need(hud.SkillIds[0]==1 && hud.SkillIds[3]==4 && !Online && ContractSoloChoice,"local primary");
            validated=true;
            int coins=j.Coins,xp=j.Xp;


            async Task Run(string mode,int sign=1)
            {
                stage=mode+" setup";
                Stop();await Frames(2);
                LoadContractWave(26,2,true);await Frames(4);
                life=MaxLife;energy=100;guard=false;Array.Clear(cooldown);
                dodge=dash=ward=recovery=evadeUntil=perfectUntil=clashReady=0;
                var f=foes.Single(x=>x.ContractKind==7);
                Need(f.ContractTier==26 && f.ContractGuardian && f.ContractStats.Name=="The Empty Standard" &&
                    f.A.MovementAudioForm==3 && f.Hp==f.Max && f.Max==ContractHealth(Contracts.Enemy(26,7),1) &&
                    f.Banner!=null && f.Banner.Visible && f.Delay==0 && f.Home==new Vector3(0,0,384) &&
                    body.Position==f.Home+Vector3.Back*12 && Engaged(f),"real wave and deployment");
                bool teach=mode=="teach",breakIt=mode=="banner",obstacle=mode=="wall",
                    hitFirst=mode=="stay",missRead=mode=="repeat",both=mode is "right" or "left";
                // Focused threshold checkpoint only. A real paid Star Arrow
                // crosses one third during the first live tell in both routes.
                if(!teach)f.Hp=f.Max/3+1;
                body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor() && focus==null && Forward.Dot(Vector3.Forward)>.999f,"floor and camera");
                float hp=life;
                float Gap()=>Flat(body.Position-f.A.Pos).Length();
                async Task Tick()
                {
                    await Frames(1);scene.ControllerTick();
                    Need(f.Hp>0 && !contractRetry && Forward.Dot(Vector3.Forward)>.995f &&
                        (Participating || ClearTownPath(f.A.Pos,body.Position) && Engaged(f)),"clear tracking");
                }
                async Task Wait(Func<bool> goal,int cap,string why)
                {
                    for(int n=0;n<cap && !goal();n++)await Tick();
                    Need(goal(),why+" gap "+Gap()+" pos "+body.Position+" clock "+time);
                }
                void Pay(bool heavy)
                {
                    float sp=energy;int before=f.Hp;
                    Tap(heavy?Key.Key4:Key.Key1);
                    Need(f.Hp<before && f.Hp>0 && energy==sp-(heavy?40:10) &&
                        cooldown[heavy?3:0]==(heavy?16:2),"paid primary contact");
                }
                async Task Side(int direction,bool longer=false)
                {
                    Key button=direction>0?Key.D:Key.A;
                    var start=body.Position;
                    Edge(button,true);
                    for(int n=0;n<(longer?40:23);n++)await Tick();
                    Edge(button,false);
                    for(int n=0;n<8;n++)await Tick();
                    float dx=(body.Position.X-start.X)*direction;
                    Need(Mathf.Abs(dx-(longer?4.17f:2.36f))<.09f && body.IsOnFloor() && Flat(body.Velocity).Length()<.03f,
                        "native lateral move "+dx);
                }
                void Painted(bool second)
                {
                    Need(f.Warning!=null && f.Warning.IsVisibleInTree() && f.SecondBeat==second &&
                        f.Duration==(second?.92f:1.3f) && f.Windup==f.Duration && ContractThreat(f,body.Position),
                        "actual full current danger");
                    var shader=(ShaderMaterial)f.Warning!.MaterialOverride;
                    var axis=Vector3.Forward.Rotated(Vector3.Up,f.ContractHeading);
                    Need(shader.GetShaderParameter("interruptible").AsBool()!=second &&
                        shader.GetShaderParameter("echo").AsBool()==second &&
                        shader.GetShaderParameter("extent").AsVector2()==new Vector2(1.9f,5) &&
                        ((PlaneMesh)f.Warning.Mesh).Size==new Vector2(3.8f,10) &&
                        Flat(f.Warning.Position-f.ContractCenter).Length()<.002f &&
                        Flat(f.ContractCenter-f.A.Pos-axis*4.5f).Length()<.002f &&
                        Mathf.Abs(Mathf.AngleDifference(f.Warning.Rotation.Y,f.ContractHeading))<.002f &&
                        Mathf.Abs(Mathf.AngleDifference(f.A.Root.Rotation.Y,f.ContractHeading))<.002f,
                        "one authored paint, heading, dimensions and facing");
                }

                Edge(Key.W,true);
                await Wait(()=>f.Windup>0,42,"automatic first thrust");
                for(int cycle=0;cycle<(both?2:1);cycle++)
                {
                    stage=mode+" thrust "+cycle;
                    Painted(false);
                    float start=time;
                    var first=f.ContractCenter;var heading=f.ContractHeading;
                    var takeoff=f.A.Pos;
                    string firstCue=enabled&&!teach?(cycle==0?"BREAK BANNER · LEAD":"BREAK BANNER · CUTBACK"):"BREAK THE BANNER";
                    Need(ContractCall(f)==firstCue,"phase at commitment "+ContractCall(f));
                    if(cycle==0)
                    {
                        if(both)
                        {
                            Pay(false);
                            Need(f.Hp*3<=f.Max && ContractCall(f)==firstCue && !f.Broken,"paid threshold keeps read");
                        }
                        await Wait(()=>Gap()<6.48f,31,"normal approach");
                        Edge(Key.W,false);
                        for(int n=0;n<8;n++)await Tick();
                    }
                    if(breakIt)
                    {
                        Pay(true);
                        Need(f.Broken && ContractCall(f)=="BANNER DOWN","legal banner break");
                    }
                    if(!hitFirst)await Side(sign);
                    Need(f.Windup>0 && !f.SecondBeat && f.ContractCenter==first &&
                        f.ContractHeading==heading && f.A.Pos==takeoff &&
                        ContractThreat(f,body.Position)==hitFirst,"unaltered first lane and real escape");
                    var radial=Flat(body.Position-takeoff).Normalized();
                    if(obstacle)
                    {
                        // Screen only the proposed new heading, behind the walker.
                        var aim=radial.Rotated(Vector3.Up,sign*Mathf.Asin(1.1f/Gap()));
                        wall=new StaticBody3D{Position=takeoff+aim*8.8f+Vector3.Up};
                        wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(.45f,2,.45f)}});
                        AddChild(wall);await Frames(3);
                        Need(!ClearTownPath(takeoff,takeoff+aim*9.5f) &&
                            ClearTownPath(takeoff,takeoff+radial*9.5f),"wall isolates proposed aim");
                    }
                    await Wait(()=>f.SecondBeat || f.Windup<=0,90,"original first resolves");
                    Need(Mathf.Abs(time-start-1.3f)<dt+.003f &&
                        hp-life==(hitFirst?ContractAttack.Damage(7,f.ContractStats.Damage,false):0),
                        "first deadline and exact first share");
                    if(breakIt)
                    {
                        Need(!f.SecondBeat && f.Warning==null && !f.Banner!.Visible && f.Exposed &&
                            f.Delay==1.7f && Mathf.Abs(f.ExposedUntil-time-1.7f)<.002f &&
                            ContractDamage(f,100,body.Position)==125,"no copy and old punish");
                        Pay(false);
                        Need(f.Exposed && f.Warning==null,"paid break punish");
                        break;
                    }
                    stage=mode+" echo "+cycle;
                    Painted(true);
                    bool turn=enabled && !teach && !hitFirst && !obstacle;
                    string cue=turn?(cycle==0?"ECHO · TURN BACK":"ECHO · GO WIDE"):"DODGE THE ECHO";
                    var axis=Vector3.Forward.Rotated(Vector3.Up,f.ContractHeading);
                    float offset=Flat(body.Position-takeoff).Dot(axis.Cross(Vector3.Up));
                    float expected=turn?(cycle==0?sign:-sign)*1.1f:0;
                    Need(Mathf.Abs(offset-expected)<.015f && axis.Dot(radial)>.95f &&
                        ContractCall(f)==cue && ContractThreatHint()!.Contains(cue) &&
                        (!turn || f.A.Tag.Text==cue) && !f.Exposed,"live cue and measured offset "+offset);
                    var committed=f.ContractCenter;float echoHeading=f.ContractHeading,echoTime=time;
                    float previous=life;
                    bool longer=mode=="through";
                    await Side((cycle==0 && !missRead && !longer?-1:1)*sign,longer);
                    bool punishWrong=missRead && turn;
                    Need(f.Windup>0 && f.ContractCenter==committed && f.ContractHeading==echoHeading &&
                        f.A.Pos==takeoff && ContractThreat(f,body.Position)==punishWrong,"exit choice decides contact");
                    await Wait(()=>f.Windup<=0,40,"echo resolves");
                    Need(Mathf.Abs(time-echoTime-.92f)<dt+.003f && f.Warning==null && !f.Exposed &&
                        previous-life==(punishWrong?ContractAttack.Damage(7,f.ContractStats.Damage,true):0),
                        "unchanged echo clock and exact second share");
                    Need(!turn || f.A.Tag.Text!=cue,"resolved cue cleared");
                    if(!punishWrong)Need(f.Delay==1.7f,"ordinary recovery");
                    if(both && cycle==0)
                    {
                        float at=time;
                        await Wait(()=>f.Windup>0,115,"next first commitment");
                        Need(!f.SecondBeat && Mathf.Abs(time-at-1.7f)<2*dt && f.Hp*3<=f.Max,
                            "next phase after real recovery");
                    }
                }
                if(wall!=null){wall.QueueFree();wall=null;}
                Need(j.IsTestRun && j.ContractStep(26)==2 && j.Coins==coins && j.Xp==xp && f.Hp>0,
                    "no reward, receipt or kill");
                EndExchange(true);ResetContract();await Frames(3);
                Need(!ContractActive && !foes.Contains(f),"private wave cleanup");
                GD.Print($"COMBAT-32 {mode} copiedHit={missRead&&enabled}");
            }
            await Run("teach");
            await Run("left",-1);
            await Run("right");
            await Run("stay");
            await Run("wall");
            await Run("banner");
            await Run("through");
            await Run("repeat");
            code=0;
        }
        catch(Exception ex){GD.PushError($"COMBAT-32 {stage} {ex}");}
        finally
        {
            try
            {
                if(validated)Stop();
                if(wall!=null && IsInstanceValid(wall))wall.QueueFree();
                if(ContractActive){EndExchange(true);ResetContract();}
            }
            catch(Exception ex){code=1;GD.PushError(ex.ToString());}
            finally
            {
                try{if(code==0)GD.Print($"COMBAT-32 COMPLETE candidate={enabled} cases=8");}
                catch(Exception ex){code=1;GD.PushError(ex.ToString());}
                finally{GetTree().Quit(code);}
            }
        }
    }
}
