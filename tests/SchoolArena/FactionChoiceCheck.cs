using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class FactionChoiceCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/faction-choice-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated faction-choice-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckFactionChoice();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckFactionChoice()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});await Frames();
        }
        T Find<T>(string name) where T:Control=>panel!.FindChildren(name,"",true,false).OfType<T>()
            .Single(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion());
        async Task Click(string name)
        {
            var b=Find<Button>(name);Need(!b.Disabled,"Actual pledge button available");
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        void CheckCard(string key,int renown,int bonus,string rank,bool selected)
        {
            var damage=Find<Label>("FactionBonus"+key);
            Need(damage.GetMeta("bonus").AsInt32()==bonus&&damage.Text.StartsWith($"+{bonus}%")&&
                Find<Label>("FactionRank"+key).Text==$"{rank}   ·   Renown {renown}/6",
                "Actual faction offer and earned standing");
            var bar=Find<Control>("FactionRenown"+key);
            Need(bar.GetMeta("done").AsInt32()==renown&&bar.GetMeta("total").AsInt32()==6,"Actual renown visual");
            var pledge=Find<Button>("FactionPledge"+key);
            Need(!selected||pledge.Text=="Pledged"&&pledge.Disabled,"Actual current faction indication");
        }
        async Task Layout(int width,int height,int columns)
        {
            panel!.Size=new(width,height);await Frames(8);
            var grid=Find<GridContainer>("FactionChoiceGrid");var scroll=Find<ScrollContainer>("LedgerScroll");
            Need(grid.Columns==columns&&scroll.HorizontalScrollMode==ScrollContainer.ScrollMode.Disabled,"Actual responsive choice card grid");
            var a=Find<PanelContainer>("FactionHome").GetGlobalRect();var b=Find<PanelContainer>("FactionLantern").GetGlobalRect();
            var bounds=scroll.GetGlobalRect();
            Need(a.Position.X>=bounds.Position.X-.5f&&a.End.X<=bounds.End.X+.5f&&b.Position.X>=bounds.Position.X-.5f&&
                b.End.X<=bounds.End.X+.5f&&(columns==2?b.Position.X>=a.End.X:b.Position.Y>=a.End.Y),
                "Actual distinct nonoverlapping faction cards");
            foreach(string key in new[]{"Home","Lantern"})
            {
                var label=Find<Label>("FactionBonus"+key);var button=Find<Button>("FactionPledge"+key);
                Need(label.GetThemeFontSize("font_size")>=20&&label.Size.X<=button.Size.X+1&&
                    button.GetThemeFont("font").GetStringSize(button.Text,fontSize:button.GetThemeFontSize("font_size")).X<=button.Size.X-8,
                    "Readable actual bonus and pledge label");
            }
            GD.Print($"FACTION CHOICE GRID {width}x{height} columns {columns}");
        }
        void Place(Vector3 p){world.Stream(p,Vector3.Zero);body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();}
        void Safe()
        {
            ResetFlow();ResetReiatsu();guard=false;recovery=dodge=dash=0;time+=4;Place(mentorPos+Vector3.Back);UpdateHud();
        }
        void Aim(Foe f)
        {
            world.Stream(f.A.Pos,Vector3.Zero);
            var dir=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}
                .FirstOrDefault(v=>ClearTownPath(f.A.Pos+v*2,f.A.Pos));
            Need(dir!=Vector3.Zero,"Actual clear hit lane "+f.WorldId);
            Place(f.A.Pos+dir*2);yaw=Facing(-dir);focus=f;guard=false;recovery=dodge=0;energy=100;cooldown[0]=0;
            Need(!Friendly(f)&&!f.Heavyweight&&!Shielded(f),"Actual ordinary unshielded opponent");
        }
        void CheckHit(Foe f,int attack,int bonus)
        {
            Aim(f);
            // Keep this live enemy alive for the comparison, not award a fake
            // kill. The actual damage path still applies discipline, faction
            // and ordinary hit effects before HP changes.
            f.Hp=f.Max=10000;int before=f.Hp;
            int raw=j.Stats.Damage(100,attack==0?Discipline.Zanjutsu:Discipline.Arts);
            int expected=(raw*(100+bonus)+50)/100;
            ApplyDamage(attack,f,100,8);
            Need(before-f.Hp==expected,"Actual accepted damage matches faction bonus");
        }
        void Kill(Foe f)
        {
            Aim(f);f.Hp=1;Attack(1);
            Need(f.Hp<=0&&cooldown[0]>0,"Actual terminal art hit "+f.WorldId);
            focus=null;
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://faction-choice-source.json");
            File.WriteAllText(file,"""{"Route":4,"Awakened":true,"Level":6,"Training":3,"OriginStep":3,"Pages":1,"Realm":0}""");
            var next=Journey.Load(file);Need(next.Allegiance==Banner.None&&next.Invasion==RiftPhase.Quiet&&!next.OpeningActive,
                "Legal newly awakened unpledged character");
            var look=Wardrobe.Starter(4);look.Name="Faction choice QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated character slot");
            EnterJourney(slot,next,look);await Frames();Safe();
            await Press(Key.T);Need(panel?.Name=="FactionChoice","Actual T first choice");
            CheckCard("Home",0,6,"Recruit",false);CheckCard("Lantern",0,6,"Recruit",false);
            Need(Find<Label>("FactionMilestoneHome").Text.EndsWith("2 renown to +9%")&&
                Find<Label>("FactionRiftStatus").Text=="Choose a faction to begin"&&
                !Find<Button>("FactionPledgeHome").Disabled&&!Find<Button>("FactionPledgeLantern").Disabled,
                "True prospective milestone and explicit first pledge");
            await Layout(1280,720,2);await Layout(820,620,1);
            Need(j.Allegiance==Banner.None&&j.PatrolCount==0,"View alone does not pledge or advance");
            await Click("FactionPledgeHome");Need(panel==null&&j.Allegiance==Banner.Home,"Real explicit pledge");
            await Press(Key.T);CheckCard("Home",0,6,"Recruit",true);
            Need(Find<Control>("FactionPatrol").GetMeta("done").AsInt32()==0,"Patrol begins only after actual pledge");
            await Press(Key.Escape);
            var enemies=foes.Where(f=>f.WorldId is 2 or 4 or 6).ToArray();
            Need(enemies.Length==3,"Actual opposing patrol roster after pledge");
            CheckHit(enemies[0],0,6);CheckHit(enemies[0],1,0);
            Kill(enemies[0]);Kill(enemies[1]);Need(j.PatrolCount==2&&j.Invasion==RiftPhase.Quiet,"Two real defeats credit patrol");
            Safe();await Press(Key.T);
            Need(Find<Control>("FactionPatrol").GetMeta("done").AsInt32()==2&&!Find<Button>("FactionPledgeLantern").Disabled,
                "Actual next patrol and initially available rival choice");
            // Keep the actual open button while a deterministic QA impact
            // creates a real invasion; callback must recheck at use.
            var stale=Find<Button>("FactionPledgeLantern");Kill(enemies[2]);
            Need(j.LocalRift&&j.Invasion==RiftPhase.Herald&&j.RiftSeconds==Journey.RiftDuration,"Real third kill opens east rift");
            stale.EmitSignal(Godot.Button.SignalName.Pressed);Need(j.Allegiance==Banner.Home,"Stale pledge cannot evade live invasion lock");
            await Press(Key.Escape);TickFactions(1f/60);await Frames();
            Safe();await Press(Key.T);
            Need(Find<Button>("FactionPledgeLantern").Disabled&&Find<Label>("FactionRiftStatus").Text.Contains("Herald"),
                "Actual active rift lock and next wave on faction page");
            await Press(Key.Escape);
            var herald=invader??throw new InvalidOperationException("Real Herald missing");
            Kill(herald);Need(j.Invasion==RiftPhase.Rival&&invader==null,"Actual Herald completion");
            TickFactions(1f/60);await Frames();
            var rival=invader??throw new InvalidOperationException("Real Ena missing");
            Kill(rival);Need(j.Invasion==RiftPhase.Quiet&&j.RiftWins==1&&j.Reputation(Banner.Home)==1&&
                j.RivalResistance==1,"Actual rift win grants original renown and adaptive resistance");
            TickFactions(1f/60);await Frames();

            // Let an already-defeated ordinary patrol complete the actual
            // existing respawn elapsed interval, then earn a new partial patrol.
            Safe();TickFoe(enemies[0],18);Need(enemies[0].Hp>0,"Real normal patrol respawn");
            Kill(enemies[0]);Need(j.PatrolCount==1,"Actual partial patrol before switching");
            Safe();await Press(Key.T);CheckCard("Home",1,6,"Recruit",true);
            CheckCard("Lantern",0,6,"Recruit",false);
            Need(Find<Label>("FactionMilestoneHome").Text.EndsWith("1 renown to +9%"),"Actual next threshold after win");
            await Click("FactionPledgeLantern");
            Need(j.Allegiance==Banner.Lantern&&j.PatrolCount==0&&j.Reputation(Banner.Home)==1&&
                j.Reputation(Banner.Lantern)==0&&j.RiftWins==1,"Real switch resets only patrol and preserves earned Home renown");
            var newEnemy=foes.First(f=>f.WorldId==1&&f.Hp>0);
            CheckHit(newEnemy,1,6);CheckHit(newEnemy,0,0);
            Safe();await Press(Key.T);CheckCard("Home",1,6,"Recruit",false);CheckCard("Lantern",0,6,"Recruit",true);
            var saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(saved.Allegiance==Banner.Lantern&&saved.Reputation(Banner.Home)==1&&saved.PatrolCount==0&&saved.RiftWins==1,
                "Actual archive persists explicit membership and independent renown");
            GD.Print("FACTION CHOICE PASS native T cards, real pledge/hits/3 kills/rift/lock/win/switch, earned rank and reset preserved; native 1280/820 layouts");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}
