using Godot;
using System.IO;
namespace Adventure;

public partial class TollEchoAdvanceCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/toll-echo-advance-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Tollkeeper echo test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        base._Ready();Callable.From(()=>{_=CheckTollEchoAdvance();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckTollEchoAdvance()
    {
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";Key held=Key.None;bool guarding=false;
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static void KeyState(Key key,bool pressed)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,Pressed=pressed});
        static void Tap(Key key){KeyState(key,true);KeyState(key,false);}
        void Move(Key key)
        {
            if(held==key)return;
            if(held!=Key.None)KeyState(held,false);
            held=key;if(held!=Key.None)KeyState(held,true);
        }
        void Guard(bool active)
        {
            if(active==guarding)return;guarding=active;
            Input.ParseInputEvent(new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=active});
        }
        async Task Wait(int frames){for(int i=0;i<frames;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> done,int frames,string why)
        {for(int i=0;i<frames&&!done();i++)await Wait(1);Need(done(),why+" at "+body.Position);}

        try
        {
            for(int sample=0;sample<4;sample++)
            {
                bool advance=sample==0,retreat=sample==1,side=sample==2,stand=sample==3;
                string label=advance?"advance":retreat?"retreat":side?"sidestep":"stand";
                stage="actual full-health guardian "+label;
                string seed=ProjectSettings.GlobalizePath("user://toll-seed-"+sample+".json");
                // Private staged BossReady profile for this native encounter.
                // No guardian HP, attack, cooldown, phase or damage is injected.
                File.WriteAllText(seed,
                    """
                    {"Route":2,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Pages":2,
                     "Realm":0,"Cleared":0,"Examined":[true,false,false],"Progress":[4,0,0]}
                    """);
                var next=Journey.Load(seed);var look=Wardrobe.Starter(2);look.Name="Toll echo QA "+label;
                Need(next.BossReady&&next.Route==2&&next.Cleared==0,"actual valid isolated encounter profile");
                string slot=characters.Create(next,look)??throw new InvalidOperationException("isolated character slot");
                EnterJourney(slot,next,look);Close();
                var boss=Guardian??throw new InvalidOperationException("missing authored Tollkeeper");
                Need(boss.Hp==boss.Max&&boss.Max==Balance.FoeHp(0,true,true)&&ReturningToll,"real full HP Quincy guardian");
                // Only isolate unrelated patrols, no artificial guardian damage.
                foreach(var other in foes.Where(x=>x!=boss)){other.Hp=0;other.Respawn=9999;other.A.Root.Hide();}
                await Wait(8);
                if(focus!=null)ToggleFocus();
                // One navigation-only position before the encounter. After
                // the first cast there is no body.Position assignment.
                body.Position=boss.Home+Vector3.Back*18f;
                body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(boss.A.Pos-body.Position);player.Root.Rotation=Vector3.Up*yaw;
                await Wait(3);
                Need(body.IsOnFloor()&&!Engaged(boss)&&ClearTownPath(boss.A.Pos,body.Position),
                    "actual pre-aggro clear 18m bow lane");
                ToggleFocus();Need(focus==boss,"actual target lock");
                int beforeCoins=j.Coins,beforeXp=j.Xp,beforeLevel=j.Level;
                float beforeLife=life;
                int beforeCast=boss.Hp;Vector3 lockedBow=boss.A.Pos;
                Tap(Key.Key1);await Until(()=>boss.Echo!=null,6,"actual confirmed Star Arrow returns echo");
                Need(boss.Hp<beforeCast&&boss.Hp>SignatureProgress.Gate(boss.Max)&&boss.Windup<=0,
                    "actual initial hit above signature gate");
                var mark=boss.Echo!;var lockedMark=mark.Position;var center=lockedMark-Vector3.Up*.085f;
                var axis=Flat(lockedBow-center).Normalized();
                float deadline=boss.EchoEnd,nextArt=boss.NextArt;
                Need(boss.EchoRadius==2.35f&&boss.EchoDuration==1.05f&&boss.EchoDamage==17&&
                    Mathf.Abs((nextArt-deadline)-2.55f)<.004f&&
                    mark.Mesh is PlaneMesh plane&&plane.Size.IsEqualApprox(Vector2.One*4.7f)&&
                    InsideBlast(body.Position,center,2.35f,false),"actual old light echo shape, timer, damage and cooldown");
                if(!baseline)
                {
                    var marker=mark.GetChildren().OfType<MeshInstance3D>().Single(x=>x.Name.ToString()=="TollEcho_Advance");
                    var vertices=marker.Mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    Need(vertices.Length==6&&vertices.All(v=>v.Dot(axis)>boss.EchoRadius&&
                        Flat(v).Length()>boss.EchoRadius)&&GuardianHint().Contains("Advance past mint edge"),
                        "actual arrow outside original danger, directed toward locked bow");
                }
                stage="real response to fixed return "+label;
                for(int k=0;k<120&&boss.Echo!=null;k++)
                {
                    Need(boss.Echo==mark&&mark.Position==lockedMark&&boss.EchoEnd==deadline,
                        "original echo never retargets");
                    float projection=Flat(body.Position-center).Dot(axis);
                    float distance=Flat(body.Position-center).Length();
                    if(advance)Move(projection<boss.EchoRadius+1?Key.W:Key.None);
                    else if(retreat)Move(projection>-(boss.EchoRadius+1)?Key.S:Key.None);
                    else if(side)Move(distance<boss.EchoRadius+1?Key.A:Key.None);
                    else Move(Key.None);
                    await Wait(1);
                }
                Move(Key.None);
                Need(boss.Echo==null&&boss.NextArt==nextArt,"actual original echo resolved; cooldown unchanged");
                var moved=Flat(body.Position-center);float forward=moved.Dot(axis);
                bool hit=InsideBlast(body.Position,center,2.35f,false);
                if(advance)Need(forward>=2.40f&&moved.Length()>2.35f&&!hit&&body.IsOnFloor(),
                    $"actual forward exit {forward:F2}m");
                if(retreat)Need(forward< -2.35f&&!hit&&body.IsOnFloor(),"actual retreat escaped");
                if(side)Need(Mathf.Abs(forward)<2.35f&&moved.Length()>2.35f&&!hit&&body.IsOnFloor(),
                    "actual sidestep escaped without advance");
                if(stand)Need(hit,"actual standing inside fixed mark");
                Need(Mathf.Abs((beforeLife-life)-(stand?17:0))<.08f,
                    $"actual unchanged echo damage {beforeLife-life:F2}");
                bool expectedOpen=advance&&!baseline;
                Need(expectedOpen?
                    boss.OpenUntil-time>=1.0f&&boss.OpenUntil-time<=1.06f&&boss.Windup<=0&&
                    boss.A.Tag.Text=="EXPOSED"&&boss.A.LocalMotion.LengthSquared()<.01f:
                    boss.OpenUntil<=time,
                    $"actual directional opening expected {expectedOpen}, remaining {boss.OpenUntil-time:F3}");
                if(expectedOpen)Need(Mathf.Abs(boss.ParriedUntil)<.01f&&GuardianHint().Contains("+20%"),
                    "ordinary existing damage opening, not fake parry");
                await Wait(2);
                Need(!IsInstanceValid(mark),"single owner mark+advance arrow retired");

                if(advance)
                {
                    stage="actual admitted ranged punish";
                    if(focus!=boss){if(focus!=null)ToggleFocus();ToggleFocus();}
                    Need(focus==boss&&recovery<=0&&!Released&&j.CurrentSchrift==Schrift.Anchor&&j.Allegiance==Banner.None&&reiatsu.Hidden<=0,
                        "actual ordinary unreleased basic conditions");
                    int hp=boss.Hp;
                    InputStrike(0);
                    Need(pending is {Target:var target}&&target==boss&&flow.Step==1&&!flow.Aerial&&!flow.Countering,
                        "actual ordinary basic shot queued");
                    int raw=j.Stats.Damage(pending!.Power,Discipline.Zanjutsu);
                    int expected=SignatureProgress.Damage(hp,boss.Max,expectedOpen?raw*6/5:raw,false,false);
                    await Until(()=>boss.Hp<hp,45,"actual damaging punish");
                    Need(hp-boss.Hp==expected,$"actual existing +20% damage path {hp-boss.Hp}, expected {expected}");
                    if(expectedOpen)Need(boss.OpenUntil>time&&boss.Echo==null&&boss.NextArt==nextArt,
                        "actual punish cannot stack echo or extend cooldown");

                    stage="real full guardian fight and three signature escapes";
                    int currentBeat=-1,seen=0,resolved=0;float beatLife=0;
                    int previousHp=boss.Hp;
                    for(int k=0;k<7200&&j.Cleared==0;k++)
                    {
                        Need(panel==null&&boss.Hp>0,"actual live guardian fight");
                        Need(boss.Hp<=previousHp+1,"no knockout/guardian HP reset");previousHp=boss.Hp;
                        if(focus!=boss){if(focus!=null)ToggleFocus();ToggleFocus();}
                        float gap=Flat(body.Position-boss.A.Pos).Length();
                        if(!boss.SignatureLocked&&currentBeat>=0)
                        {
                            Need(Mathf.Abs(life-beatLife)<.08f,"actual final signature beat avoided");
                            resolved|=1<<currentBeat;currentBeat=-1;
                        }
                        if(Participating&&exchange is {} active&&!active.PlayerAttacks)
                        {
                            Move(Key.None);
                            if(LaunchProgress.CanEscape(time-active.Start)&&energy>=StepCost&&dash<=0)
                            {Guard(false);Tap(Key.Shift);}
                            else Guard(true);
                        }
                        else if(boss.SignatureLocked)
                        {
                            Guard(false);
                            if(currentBeat!=boss.SignatureBeat)
                            {
                                if(currentBeat>=0)
                                {
                                    Need(Mathf.Abs(life-beatLife)<.08f,"actual prior signature beat avoided");
                                    resolved|=1<<currentBeat;
                                }
                                currentBeat=boss.SignatureBeat;seen|=1<<currentBeat;beatLife=life;
                            }
                            float wanted=currentBeat switch{0=>5.3f,1=>2.8f,_=>5.8f};
                            Move(gap<wanted-.35f?Key.S:gap>wanted+.35f?Key.W:Key.None);
                        }
                        else if(boss.Echo!=null&&body.Position.DistanceTo(boss.Echo.Position)<boss.EchoRadius+.45f)
                        {Guard(false);Move(Key.S);}
                        else if(boss.Windup>0&&InsideAttack(boss))
                        {
                            if(boss.Windup<.14f){Move(Key.None);Guard(true);}
                            else {Guard(false);Move(Key.A);}
                        }
                        else
                        {
                            Guard(false);Move(gap>10?Key.W:Key.None);
                            if(recovery<=0&&dodge<=0)
                            {
                                if(gap<5.5f&&j.Unlocked(2)&&cooldown[1]<=0&&energy>=20)InputStrike(2);
                                else if(gap<18&&j.Unlocked(1)&&cooldown[0]<=0&&energy>=10)InputStrike(1);
                                else if(gap<17)InputStrike(0);
                            }
                        }
                        await Wait(1);
                    }
                    Move(Key.None);Guard(false);
                    Need(seen==7&&resolved==7&&j.Cleared==1&&boss.Hp<=0,
                        $"actual three beats seen/resolved {seen}/{resolved}, actual full victory hp={boss.Hp}");
                    Need(j.Coins==beforeCoins+40&&j.Level==beforeLevel&&j.Xp==beforeXp+60&&
                        j.TrophyRank(0)==1&&j.CanTravel(1)&&j.Kills==0,
                        "actual original 60XP/40coins guardian victory, trophy and realm gate");
                    await Wait(30);
                    Need(!foes.Contains(boss)&&boss.Echo==null&&boss.Sigil==null&&
                        !IsInstanceValid(boss.A.Root),"all actual guardian-owned threat/actor art retired");
                    var saved=characters.List(()=>look).Single(x=>x.Path==slot);
                    Need(saved.Journey.Cleared==1&&saved.Journey.Coins==beforeCoins+40&&saved.Journey.CanTravel(1),
                        "actual private victory saved with original reward");
                }
                GD.Print($"TOLL ECHO {(baseline?"BASELINE":"PASS")} {label} projection={forward:F2} open={expectedOpen}");
            }
            GD.Print(baseline?"TOLL ECHO ADVANCE BASELINE COMPLETE 4":"TOLL ECHO ADVANCE COMPLETE 4");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError("TOLL ECHO FAILED "+stage+": "+e);GetTree().Quit(1);}
        finally{Move(Key.None);Guard(false);}
    }
}
