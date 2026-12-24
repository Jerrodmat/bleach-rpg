using Godot;
using System.IO;

namespace Adventure;

public partial class OathRoleCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/oath-role-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://"))
            .StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use an isolated oath-role-test profile.");
            SetPhysicsProcess(false);GetTree().Quit(1);return;
        }
        base._Ready();SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckOathRoles();}).CallDeferred();
    }
    public override void _PhysicsProcess(double delta){}
}

public partial class Expedition
{
    // Paused host fixture. Position, terminal boss HP and elapsed time are
    // staged. All seals, wave outcomes, attacks, payments and kit changes
    // still run through production functions on a disposable character.
    protected async Task CheckOathRoles()
    {
        static void Need(bool ok,string label){if(!ok)throw new InvalidOperationException(label);}
        async Task Frames(int n=3)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        }
        async Task Factions()
        {
            _UnhandledInput(new InputEventKey{Keycode=Key.T,PhysicalKeycode=Key.T,Pressed=true});
            await Frames();Need(panel?.Name=="FactionChoice","T faction panel");
        }
        Godot.Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Godot.Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()).ToArray();
        Godot.Button Find(string key)=>Buttons().Single(b=>b.Name==key||b.Text.StartsWith(key,StringComparison.Ordinal));
        async Task Click(string key)
        {
            var button=Find(key);Need(!button.Disabled,"Enabled button "+key);
            button.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        void Place(Vector3 pos)
        {
            body.Position=pos;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
        }
        void Safe()
        {
            Close();focus=allyFocus=null;flow=new();pending=null;guard=false;
            time+=20;recovery=dodge=ward=dash=0;Array.Clear(cooldown);
            life=MaxLife;energy=100;Place(mentorPos+Vector3.Back);UpdateHud();
        }
        void Seals(bool second)
        {
            Need(raid.Second==second,"Raid half");
            Place(SealSite(0));TickRaid(.016f);
            Place(SealSite(1));TickRaid(.016f);
            Need(raid.Lights==3&&raid.Phase is RaidPhase.Retreat or RaidPhase.Gather,"Actual seals");
        }
        // Isolate the cast timers from physics while advancing exactly
        // the elapsed interval. No cooldown reset within the use probe.
        void Elapse(float dt)
        {
            time+=dt;ward-=dt;recovery=Mathf.Max(0,recovery-dt);
            for(int i=0;i<cooldown.Length;i++)cooldown[i]=Mathf.Max(0,cooldown[i]-dt);
        }
        void Avoid()
        {
            Place(RaidSite+Vector3.Back*(raid.Phase==RaidPhase.Retreat?6f:1f));
            Elapse(raid.Until+.001f-time);TickRaid(.016f);
            Need(raid.Phase==RaidPhase.Exposed&&RaidVulnerable(body.Position),"Safe opening");
        }
        void Approach(float metres)
        {
            focus=raidBoss!;Place(focus.A.Pos+Vector3.Back*metres);
            Need(InRaid(body.Position)&&ClearTownPath(body.Position,focus.A.Pos),"Clear contact lane");
        }
        void Basic()
        {
            var target=raidBoss!;
            int before=target.Hp;InputStrike(0);Need(pending?.Target==target,"Actual queued punch");
            Elapse(pending!.At+.0001f-time);Contact();
            Need(target.Hp<before,"Punch reached the boss");
        }
        async Task Earn(OathRole role,int index)
        {
            Safe();await Factions();await Click("FactionPledge"+role.Side);
            Need(j.Allegiance==role.Side&&!j.HasTalent(role.Id),"Pledge alone gives no role");
            await Factions();await Click("OathRole"+role.Side);
            Need(panel is SkillBook&&Find("PassiveEquip").Disabled,"T → F1 locked preview");
            Close();await Frames();await Factions();await Click("Faction oaths");
            await Click("Begin "+FactionOathRun.Name(role.Side,j.Route));
            Need(factionOath is {Count:0}&&RaidActive,"Solo oath started");
            world.Stream(RaidSite,Vector3.Zero);await Frames();
            int renown=j.Reputation(role.Side),coins=j.Coins;
            foreach(bool second in new[]{false,true})
            {
                Seals(second);Avoid();Approach(2);
                var target=raidBoss!;
                flow=new();guard=false;recovery=0;energy=100;Array.Clear(cooldown);
                PressSkillKey(Key.Key3);Need(ward>0,"Real core ward");recovery=0;
                target.Hp=second?1:target.Max/2+1;
                if(role.Side==Banner.Home)
                {
                    if(!second)
                    {
                        // Spend the last unmastered sweep first. It cannot
                        // prove the Home oath, even under a genuine ward.
                        target.Hp=target.Max;
                        PressSkillKey(Key.Key2);
                        Need(target.Hp<target.Max&&factionOath is {Count:0},"Accepted sweep grants no basic proof");
                        target.Hp=target.Max/2+1;recovery=0;
                    }
                    Basic();
                }
                else PressSkillKey(Key.Key1);
                if(!second)Need(raid.Second&&factionOath is {Count:1}&&j.ArtRank(role.Art)==2&&
                    !j.HasTalent(role.Id),"Rank 2 and one oath half are insufficient");
            }
            Need(!RaidActive&&j.RaidWins==index&&j.Coins==coins+(index==1?30:8)&&
                j.Reputation(role.Side)==renown+1&&j.OathCleared(role.Side,0)&&!j.CanStartFactionOath(role.Side)&&
                j.HasTalent(role.Id)&&j.ActiveTalent!=role.Id,"One ordinary raid reward, oath earned, no auto-equip");
            Safe();await Factions();await Click("OathRole"+role.Side);
            Need(panel!.FindChild("OathRoleGuide",true,false) is Label guide&&guide.Text==role.Guide(j)&&
                panel.FindChild("PassiveEffect",true,false) is Label effect&&effect.Text==role.Effect(j),"F1 role guide and effect");
            Need(Buttons().Any(b=>b.Name=="PassiveOption16")&&Buttons().Any(b=>b.Name=="PassiveOption17")&&
                Buttons().Any(b=>b.Name=="PassiveOption13")==TrainingFolioBook.Enabled,"ID-stable passive grid");
            await Click("PassiveEquip");Need(j.ActiveTalent==role.Id,"Explicit F1 equip");
            Close();OpenBattleSets();await Frames();await Click("RecordBattleSet"+index);
            Need(j.SavedBattleSet(index-1)?.Talent==role.Id,"Recorded kit");Close();
        }
        async Task Exercise(OathRole role,int index,float expected)
        {
            Safe();OpenBattleSets();await Frames();await Click("EquipBattleSet"+index+(index==1?"A":"B"));
            Need(j.ActiveTalent==role.Id&&j.Allegiance==Banner.Lantern,"Loadout keeps actual banner");
            StartRaid(false);Need(RaidActive,"Normal Bell Eater probe");
            world.Stream(RaidSite,Vector3.Zero);await Frames();
            bool front=role.Side==Banner.Home;
            Approach(front?2:8.5f);
            int hp=raidBoss!.Hp;
            // Closed shield control. A blocked hit must not reduce the CD
            // or spend the shared passive clock before the real opening.
            if(front)PressSkillKey(Key.Key4);else PressSkillKey(Key.Key3);
            float initial=cooldown[role.Target-1];Need(initial>expected,"Real running cooldown");
            Elapse(.4f);PressSkillKey(front?Key.Key2:Key.Key1);
            Need(cooldown[role.Art-1]>0,"Shield control actually cast");
            Need(raidBoss.Hp==hp&&Mathf.IsEqualApprox(cooldown[role.Target-1],initial-.4f),"No shielded grant");
            Elapse(cooldown[role.Art-1]+.01f);
            Seals(false);Avoid();Approach(front?2:8.5f);
            Need(cooldown[role.Art-1]<=0&&recovery<=0,"Next attack ready after normal wait");
            if(front)
            {
                Basic();Elapse(.04f);
                Need(flow.CanLink(time),"Actual early-link window after the strike");
            }
            else Need(ward>0,"Shot starts warded");
            initial=cooldown[role.Target-1];hp=raidBoss.Hp;PressSkillKey(front?Key.Key2:Key.Key1);
            Need(raidBoss.Hp<hp&&Mathf.IsEqualApprox(initial-cooldown[role.Target-1],expected),
                $"Accepted {role.Id} cooldown {initial} → {cooldown[role.Target-1]}");
            Need(hud.TrainingHint.Contains(role.Id.ToString()),"Live role feedback "+hud.TrainingHint);
            var hit=new ReleaseHit(role.Art,1,false,false,front,front?2:8.5f,!front);
            Need(passive.Trigger(j,time+4.99f,hit,true,role:new OathRoleContact(1,8))==default,
                "Shared passive clock rejects replay");
            GD.Print($"RPG02 {role.Id} PASS {hud.TrainingHint} · {initial} → {cooldown[role.Target-1]}");
            EndRaid(false);Safe();
        }
        try
        {
            Need(OathRole.Enabled,"Add -- oath-roles");
            string seed=ProjectSettings.GlobalizePath("user://oath-role-source.json");
            Directory.CreateDirectory(Path.GetDirectoryName(seed)!);
            File.WriteAllText(seed,"""{"Route":4,"Realm":0,"Level":10,"Awakened":true,"Training":3,"OriginStep":3,"Pages":5,"Cleared":1,"Examined":[true,false,false],"Casts":[14,14,15,0],"Uses":[50,50,50,50],"HomeRenown":1,"LanternRenown":3,"Coins":17,"ChosenTalent":1}""");
            var legacy=Journey.Load(seed);var look=Wardrobe.Starter(4);look.Name="Oath roles QA";
            string path=characters.Create(legacy,look)??throw new InvalidOperationException("Isolated character");
            CharacterArchive<Wardrobe>.Slot Reload()=>characters.List(()=>look).Single(c=>c.Path==path);
            EnterJourney(path,legacy,look);await Frames();
            Need(j.CanManageBattleSets&&j.ActiveTalent==Talent.Resolve,"Legacy loadout retained");
            await Earn(OathRole.Home,1);await Earn(OathRole.Lantern,2);
            OathRole.Enabled=false;var off=Reload();
            Need(off.Journey.ActiveTalent==Talent.None&&off.Journey.SavedBattleSet(0)!=null&&
                !off.Journey.EquipBattleSet(1,false)&&characters.Write(path,off.Journey,off.Wardrobe),
                "Disabled roles retain unavailable sets");
            OathRole.Enabled=true;var restored=Reload();
            EnterJourney(path,restored.Journey,restored.Wardrobe);await Frames();
            Need(j.ActiveTalent==Talent.Lampkeeper&&j.BattleSetAvailable(0)&&j.BattleSetAvailable(1),"Re-enabled archive");
            var before=(j.Coins,j.Xp,j.RaidWins,j.Reputation(Banner.Home),j.Reputation(Banner.Lantern));
            await Exercise(OathRole.Home,1,2.5f);await Exercise(OathRole.Lantern,2,3f);
            Need(before==(j.Coins,j.Xp,j.RaidWins,j.Reputation(Banner.Home),j.Reputation(Banner.Lantern)),
                "Role use never pays a reward");
            GD.Print("RPG02 OATH ROLES COMPLETE · two earned roles, two saved kits, real cooldown changes");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError("RPG02 OATH ROLES FAIL "+ex);GetTree().Quit(1);}
    }
}
