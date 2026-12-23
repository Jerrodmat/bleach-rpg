using Godot;
using System.IO;

namespace Adventure;

// Actual Mirror Cut, real existing Recall movement, actual hostile pursuit
// and original incoming hit. Optional baseline works on pre-change source.
public partial class KyokaHypnosisCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/kyoka-hypnosis-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated hypnosis test.");GetTree().Quit(1);return;}
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckKyokaHypnosis();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckKyokaHypnosis()
    {
        const float dt=1f/60;
        const int hp=100000;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        Journey Profile()
        {
            string path=ProjectSettings.GlobalizePath("user://kyoka-hypnosis.json");
            // Existing earned-save migration, not a new release cheat.
            File.WriteAllText(path,"""
                {"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,
                 "SurveyRank":2,"Remembered":7,"BladeQuestStarted":true,"BladeProofs":7,"BladePact":true,"BellflowerRank":3}
                """);
            var state=Journey.Load(path);state.StartTestRun();
            int index=Array.FindIndex(state.Schools,s=>s.Name=="Still Mirror");
            Need(index>=0&&state.Study(index)&&state.ShikaiUnlocked&&state.BankaiUnlocked&&
                !state.OpeningActive&&state.PatrolIdentity.Side==Banner.None,"Actual unlock/neutral field profile");
            return state;
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            j=Profile();wardrobe=Wardrobe.Starter(1);Build();SetupNetwork();await Frames(4);
            var marked=foes.Single(f=>f.WorldId==4);var unmarked=foes.Single(f=>f.WorldId==1);
            var origin=new Vector3(0,0,-10);
            Vector3 axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                ClearTownPath(origin-a*6,origin+a*4)&&ClearTownPath(origin-a*2.7f+a.Cross(Vector3.Up)*3.2f,origin));
            Need(axis!=Vector3.Zero,"Actual open recall and pursuit corridor");
            Node3D? Reflection()=>worldActors.GetNodeOrNull<Node3D>("Canon_Kyoka_FalseReflection");
            for(int mode=0;mode<4;mode++)
            {
                bool shikai=mode is 1 or 3,bankai=mode==2,noOffset=mode==3;
                bool hypnosis=shikai&&!noOffset&&!baseline;
                j=Profile();Close();ResetFlow();release=new();EndRegalia();Refit();
                time=20+mode*20;life=MaxLife;energy=100;
                guard=false;ward=dodge=dash=recovery=0;Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes)
                {f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Hp=0;f.A.Root.Hide();}
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                marked.A.Pos=origin+axis*3.5f;marked.Hp=marked.Max=hp;marked.A.Root.Show();
                Need(!Friendly(marked)&&FieldCastActor(marked)&&!marked.Heavyweight,"Ordinary eligible hunter");
                focus=marked;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                await Frames(2);
                if(shikai||bankai){release.Land(true,false,false,false);ActivateRelease();if(bankai)ActivateRelease();}
                Need(Released==(shikai||bankai)&&release.Bankai==bankai,"Actual stage");
                CastTechnique(11);
                Need(marked.Hp<hp&&extraCooldowns[11]>0&&schoolTarget==marked&&sequence.Marked(marked,time),
                    "Actual Mirror Cut accepted, not a forged mark");
                float initialDamage=hp-marked.Hp;
                void Clock()
                {
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);ward=Mathf.Max(0,ward-dt);
                    extraCooldowns[11]=Mathf.Max(0,extraCooldowns[11]-dt);
                }
                async Task Move(int n,Vector3 walk)
                {
                    for(int i=0;i<n;i++)
                    {
                        await Frames(1);Clock();var before=body.Position;
                        var motion=walk;ApplySchoolMotion(ref motion,dt);
                        body.Velocity=motion;body.MoveAndSlide();AfterMovement(before,dt);
                        TickReaction(marked,dt);
                    }
                }
                // Real recoil and then step back into a useful 5.4m recall
                // range. Movement is still swept by CharacterBody3D.
                await Move(20,Vector3.Zero);
                if(!noOffset)await Move(26,-axis*6f);
                else await Move(28,axis*6f); // return to start without a useful recall displacement
                float departure=Flat(body.Position-origin).Dot(-axis);
                Need(noOffset?Mathf.Abs(departure)<.30f:departure>5f&&departure<5.8f,"Actual distinct recast origin "+departure);
                var falseSite=body.Position;
                marked.A.Pos=origin-axis*2.7f;
                marked.Delay=3;marked.NextCast=time+8;
                float sp=energy,cd=extraCooldowns[11];
                Need(recovery<=0&&CurrentPlay is {Trick:Adventure.Trick.Recall}&&Engaged(marked),
                    "Actual Recall window");
                CastTechnique(11);
                Need(Mathf.IsEqualApprox(energy,sp)&&Mathf.IsEqualApprox(extraCooldowns[11],cd)&&
                    Mathf.IsEqualApprox(recovery,.18f)&&CurrentPlay==null&&Reflection()==null,
                    "Normal one-time no-cost recast; no illusion before travel");
                await Move(10,Vector3.Zero);
                Need(Flat(body.Position-origin).Length()<.30f,"Existing actual Recall returned via swept movement");
                var ghost=Reflection();
                Need((ghost!=null)==hypnosis,"Only actual displaced Shikai recall produces reflection");
                if(ghost!=null)
                {
                    Need(ghost.GlobalPosition.DistanceTo(falseSite)<.02f&&
                        ghost.GetChildren().OfType<MeshInstance3D>().Count() is >=2 and <=33&&
                        ghost.FindChildren("*","CollisionObject3D",true,false).Count==0,
                        "False reflection anchored to departed position without collision");
                }
                float hpBefore=life;var start=marked.A.Pos;
                Need(Engaged(marked)&&marked.Windup<=0&&marked.CastUntil==0,"Real idle pursuit, no scripted steering");
                TickFoe(marked,dt);
                float first=(marked.A.Pos-start).Dot(axis);
                Need(hypnosis?first<-.014f:first>.014f,"Actual marked foe steered toward wrong/right player "+first);
                Need(life==hpBefore,"No free damage or incoming change from pursuit");

                // Another real ordinary hunter should follow the player, not
                // the false reflection. Keep unrelated foe physically clear.
                unmarked.A.Pos=origin-axis*2.7f+axis.Cross(Vector3.Up)*3.2f;
                unmarked.Max=hp;unmarked.Hp=hp-1;unmarked.A.Root.Show();
                unmarked.Delay=3;unmarked.NextCast=time+8;
                Need(Engaged(unmarked)&&!Friendly(unmarked),"Actual nearby unmarked patrol");
                var secondBefore=unmarked.A.Pos;var realDirection=Flat(body.Position-secondBefore).Normalized();
                TickFoe(unmarked,dt);
                Need((unmarked.A.Pos-secondBefore).Dot(realDirection)>.014f,"Unmarked patrol was wrongly hypnotised");
                unmarked.Hp=0;unmarked.A.Root.Hide();

                // A real ordinary warning/hit remains grounded in the
                // original footprint. No invulnerability from the illusion.
                marked.A.Pos=body.Position+axis*1.4f;marked.Delay=0;
                Warn(marked);Need(marked.Windup>0&&InsideAttack(marked),"Original committed red warning");
                float fullTell=marked.Duration,beforeLife=life,expectedLoss=0;
                int n=0;
                while(marked.Windup>0&&n++<90)
                {
                    await Frames(1);Clock();AfterMovement(body.Position,dt);
                    if(marked.Windup<=dt+.00001f)
                        expectedLoss=EnemyProgress.Strike(marked.WorldId,j.Realm).Damage*
                            FieldAtPlayer().Incoming*(ward>0?.5f:1);
                    TickFoe(marked,dt);
                }
                Need(marked.Windup<=0&&expectedLoss>0&&Mathf.Abs(beforeLife-life-expectedLoss)<.02f&&
                    Mathf.Abs(n*dt-fullTell)<.04f,"Actual original tell and damage not negated by reflection");
                if(hypnosis)Need(ghost!=null&&GodotObject.IsInstanceValid(ghost)&&!ghost.IsQueuedForDeletion(),
                    "Hit must happen while actual reflection still exists");
                for(int i=0;i<20;i++){await Frames(1);Clock();AfterMovement(body.Position,dt);}
                await Frames(2);Need(Reflection()==null&&(ghost==null||!GodotObject.IsInstanceValid(ghost)),
                    "False reflection expired and disposes its nodes");
                marked.A.Pos=origin-axis*2.7f;marked.Delay=3;
                var expired=marked.A.Pos;TickFoe(marked,dt);
                Need((marked.A.Pos-expired).Dot(axis)>.014f,"Marked patrol must regain real target");
                GD.Print($"KYOKA HYPNOSIS {(baseline?"BASELINE":"PASS")} mode={mode} hit={initialDamage:F0} recastSP={sp:F2} "+
                    $"depart={departure:F2} reflection={hypnosis} markedSteer={first:F3} trueDamage={beforeLife-life:F2} tell={fullTell:F3}");
            }
            GD.Print("KYOKA HYPNOSIS COMPLETE 4 actual stages/offset controls");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
