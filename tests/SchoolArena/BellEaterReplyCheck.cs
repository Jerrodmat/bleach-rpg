using Godot;
using System.IO;
namespace Adventure;

public partial class BellEaterReplyCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/bell-eater-reply-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Bell Eater test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckBellEaterReply();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckBellEaterReply()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="initial";
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<3;sample++)
            {
                bool near=sample==0,escapeReply=sample!=2;
                string name=near?"close then out":escapeReply?"far then in":"far and stay";
                stage="setup "+name;
                string file=ProjectSettings.GlobalizePath("user://bell-"+sample+".json");
                // Staged post-story solo encounter, not a campaign clear.
                // The actual raid HP gates, attacks and victory below are
                // never staged or assigned by this fixture.
                File.WriteAllText(file,
                    """
                    {"Route":5,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,
                    "Realm":0,"Cleared":3,"Remembered":7}
                    """);
                j=Journey.Load(file);j.StartTestRun();wardrobe=Wardrobe.Starter(5);Build();
                if(sample==0)SetupNetwork();
                await Frames(4);
                time=10+40*sample;
                int coins=j.Coins,cleared=j.Cleared;
                StartRaid(false);Need(RaidActive&&!raid.Dread&&!Online&&factionOath==null,"actual regular solo call");
                var boss=raidBoss!;Need(boss.Hp==boss.Max&&boss.Max==RaidProgress.Health(0),"actual full health boss");
                foreach(var other in foes.Where(x=>x!=boss)){other.Hp=0;other.A.Root.Hide();}
                world.Stream(RaidSite,Vector3.Zero);await Frames(4);
                // Single local encounter staging, outside the seals. From
                // here all positioning uses the real CharacterBody movement.
                body.Position=RaidSite+Vector3.Left*7;
                body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;evadeUntil=perfectUntil=0;
                Array.Clear(cooldown);ResetFlow();
                async Task Tick(Vector3 motion=default)
                {
                    await Frames(1);
                    body.Velocity=motion+Vector3.Down*2;body.MoveAndSlide();
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);ward-=dt;dodge-=dt;
                    for(int i=0;i<cooldown.Length;i++)cooldown[i]=Mathf.Max(0,cooldown[i]-dt);
                    if(RaidActive)Contact();
                    TickRaid(dt);
                }
                async Task Until(Func<bool> done,int frames,string why)
                {for(int k=0;k<frames&&!done();k++)await Tick();Need(done(),why+" at "+body.Position+" phase "+raid.Phase);}
                async Task WalkTo(Vector3 point,float close=.65f)
                {
                    for(int k=0;k<250&&Flat(point-body.Position).Length()>close;k++)
                    {
                        var d=Flat(point-body.Position).Normalized();yaw=Facing(d);
                        await Tick(d*6.4f);
                    }
                    await Tick();
                    Need(Flat(point-body.Position).Length()<close+.3f&&body.IsOnFloor(),"actual grounded movement to "+point);
                }
                await Tick();Need(body.IsOnFloor(),"actual raid road floor");
                Need(ClearTownPath(SealSite(0),SealSite(1))&&ClearTownPath(RaidSite+Vector3.Back*7,RaidSite),
                    "actual clear movement lanes, no position injection afterward");
                async Task Link(bool second)
                {
                    Need(raid.Second==second,"actual raid half");
                    // Select the closer actual seal first; either order is
                    // already supported by the regular solo seal rule.
                    int first=body.Position.DistanceSquaredTo(SealSite(0))<body.Position.DistanceSquaredTo(SealSite(1))?0:1;
                    await WalkTo(SealSite(first));
                    Need(raid.Phase==RaidPhase.Seals&&raid.Relay&&raid.Lights==(1<<first),"actual first solo seal linked");
                    await WalkTo(SealSite(1-first));
                    Need(raid.Lights==3&&raid.Phase==(second?RaidPhase.Gather:RaidPhase.Retreat),"actual second seal commits the wave");
                }
                await Link(false);
                float initialLife=life;
                await WalkTo(RaidSite+Vector3.Back*6.4f);
                await Until(()=>raid.Phase==RaidPhase.Exposed,150,"actual first ordinary retreat avoided");
                Need(life==initialLife&&raid.Echo==0&&Mathf.Abs(raid.Until-time-4.5f)<.04f,
                    "old first-half full shield-down window");
                stage="actual damage reaches turned seals";
                focus=boss;int pre=boss.Hp;
                Attack(4);
                Need(boss.Hp<pre,"actual Cero damage during first opening");
                if(!raid.Second)
                {
                    await Until(()=>recovery<=0,60,"actual natural recovery");
                    Attack(1);
                }
                Need(raid.Second&&raid.Phase==RaidPhase.Seals&&boss.Hp==boss.Max/2,
                    "actual damage crosses half HP gate, no HP injection");
                if(focus!=null)ToggleFocus();
                stage="actual late Gather first beat";
                await Link(true);
                Need(raid.Phase==RaidPhase.Gather&&raid.Echo==0&&raidWave.Visible,
                    "actual turned seals begin the original Gather");
                if(!baseline)Need(RaidHint()!.Contains("Beat 1/2")&&RaidHint()!.Contains("Reply follows"),
                    "actual two-beat first cue before any response");
                await WalkTo(RaidSite+Vector3.Back*(near?.85f:6.4f));
                var pos=body.Position;float radial=Flat(pos-RaidSite).Length();
                Need(near?radial<2.35f:radial>5,"real first-commit response position");
                float beforeWave=life;int hp=boss.Hp;
                var oldView=raidView;
                await Until(()=>raidView!=oldView,160,"actual first late impact");
                float loss1=beforeWave-life;
                float original=raid.Impact(RaidPhase.Gather);
                Need(Mathf.Abs(loss1-(near?0:baseline?original:original*.5f))<.06f,
                    $"actual first damage share {loss1}, original {original}");
                if(baseline)
                {
                    Need(raid.Phase==RaidPhase.Exposed&&raid.Echo==0&&Mathf.Abs(raid.Until-time-4.5f)<.04f,
                        "baseline actual old single late wave exposes immediately");
                }
                else
                {
                    var reply=near?RaidPhase.Retreat:RaidPhase.Gather;
                    Need(raid.Phase==reply&&raid.Echo==1&&Mathf.Abs(raid.Until-time-1.35f)<.04f&&
                        !RaidVulnerable(body.Position)&&raidWave.Visible,
                        "actual observed prior position commits correct single locked reply while still shielded");
                    Need(RaidHint()!.Contains("Beat 2/2")&&
                        RaidHint()!.Contains(near?"Move out":"Close in"),"actual response-specific next cue");
                    var firstImpact=raidArena.GetChildren().OfType<MeshInstance3D>().Single(x=>x.Name.ToString().StartsWith("BellEater_PairedImpact"));
                    var firstMat=(ShaderMaterial)firstImpact.MaterialOverride;
                    Need(firstMat.GetShaderParameter("gather").AsBool()&&!firstMat.GetShaderParameter("reply").AsBool()&&
                        Mathf.Abs(firstMat.GetShaderParameter("inner").AsSingle()-2.35f)<.001f&&
                        Mathf.Abs(firstMat.GetShaderParameter("radius").AsSingle()-RaidRadius)<.001f&&
                        firstImpact.GlobalPosition.DistanceTo(boss.A.Pos+Vector3.Up*.13f)<.01f,
                        "real first prior Gather ring impact, not second pattern or wrong altitude");
                    Need(wavePaint.GetShaderParameter("echo_mark").AsBool()&&
                        Mathf.Abs(wavePaint.GetShaderParameter("inner").AsSingle()-(near?0:2.35f/RaidRadius))<.001f&&
                        Mathf.Abs(raidWave.Scale.X-(near?5:RaidRadius))<.01f,
                        "real reply warning shape and exact inner/outer dimensions");
                    // Actual admitted cast while shield remains closed.
                    focus=boss;float beforeSp=energy;Attack(1);
                    Need(energy<beforeSp&&boss.Hp==hp,"actual shielded cast cannot damage between beats");
                    if(focus!=null)ToggleFocus();
                    var locked=raidView;float replyDeadline=raid.Until;
                    stage="actual reply safe move or tank "+name;
                    if(near)await WalkTo(RaidSite+Vector3.Back*6.4f);
                    else if(escapeReply)await WalkTo(RaidSite+Vector3.Back*.85f);
                    Need(raidView==locked&&raid.Until==replyDeadline&&raid.Phase==reply,
                        "actual reposition cannot retarget or move the committed reply");
                    float beforeReply=life;
                    await Until(()=>raid.Phase==RaidPhase.Exposed,120,"actual reply impact opens shield");
                    float loss2=beforeReply-life;
                    Need(Mathf.Abs(loss2-(escapeReply?0:original*.5f))<.06f&&
                        Mathf.Abs(beforeWave-life-(near?0:escapeReply?original*.5f:original))<.06f,
                        $"actual reply/total damage {loss2}/{beforeWave-life}, old budget {original}");
                    Need(raid.Echo==0&&Mathf.Abs(raid.Until-time-4.5f)<.04f&&RaidVulnerable(body.Position)&&!raidWave.Visible,
                        "original complete shield-down duration begins after second beat");
                    Need(!IsInstanceValid(firstImpact),"first paired impact owned and retired before reply");
                    var secondImpact=raidArena.GetChildren().OfType<MeshInstance3D>().Single(x=>x.Name.ToString().StartsWith("BellEater_PairedImpact"));
                    var secondMat=(ShaderMaterial)secondImpact.MaterialOverride;
                    Need(secondMat.GetShaderParameter("reply").AsBool()&&
                        secondMat.GetShaderParameter("gather").AsBool()==!near&&
                        Mathf.Abs(secondMat.GetShaderParameter("radius").AsSingle()-(near?5:RaidRadius))<.001f,
                        "actual second prior impact shape matches locked response");
                    await Frames(25);
                    Need(!IsInstanceValid(secondImpact),"second isolated impact retires");
                }
                stage="actual punish and ordinary follow-up";
                await WalkTo(RaidSite+Vector3.Back*2.4f);
                focus=boss;
                await Until(()=>recovery<=0,60,"natural punish recovery");
                int beforePunish=boss.Hp;Attack(0);
                Need(pending?.Target==boss,"actual basic punish queued");
                await Until(()=>boss.Hp<beforePunish,60,"actual accepted punish against vulnerable boss");
                Need(boss.Hp>0&&raid.Phase==RaidPhase.Exposed,"actual nonterminal punish");
                if(focus!=null)ToggleFocus();
                await Until(()=>raid.Phase!=RaidPhase.Exposed,320,"actual next ordinary warning");
                var next=baseline||!near?RaidPhase.Retreat:RaidPhase.Gather;
                Need(raid.Phase==next&&raid.Echo==0&&Mathf.Abs(raid.Until-time-2)<.04f,
                    "actual alternation resumes opposite prior beat, ordinary 2s warning");
                float beforeLater=life;
                await WalkTo(RaidSite+Vector3.Back*(next==RaidPhase.Retreat?6.4f:.85f));
                await Until(()=>raid.Phase==RaidPhase.Exposed,150,"actual later single wave opens without another pair");
                Need(raid.Echo==0&&life==beforeLater&&Mathf.Abs(raid.Until-time-4.5f)<.04f,"no repeated added cadence, ordinary safe geometry");

                stage="actual victory reward and owner cleanup";
                var arena=raidArena;
                await WalkTo(RaidSite+Vector3.Back*2.4f);focus=boss;
                await Until(()=>recovery<=0&&cooldown[0]<=0,60,"actual next accepted art ready");
                if(RaidActive)Attack(1);
                if(RaidActive)
                {
                    await Until(()=>recovery<=0&&cooldown[1]<=0,60,"actual natural art recovery");
                    Attack(2);
                }
                Need(!RaidActive&&j.RaidWins==1&&j.RaidCleared&&j.TrophyRank(0)==2&&j.Coins==coins+30&&j.Cleared==cleared,
                    "actual regular raid victory/unchanged trophy and coins, no authored HP staging");
                await Frames(4);Need(!IsInstanceValid(arena),"actual raid-owned art freed on victory");
                GD.Print($"BELL {(baseline?"BASELINE":"PASS")} {name} first={loss1:F2} total={beforeWave-life:F2} original={original} cleared={j.RaidWins}");
            }
            GD.Print(baseline?"BELL EATER REPLY BASELINE COMPLETE 3":"BELL EATER REPLY COMPLETE 3");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError("BELL FAILED "+stage+": "+e);GetTree().Quit(1);}
    }
}
