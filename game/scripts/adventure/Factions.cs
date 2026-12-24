using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public RiftPhase InvasionRole;
    }

    static readonly Vector3 breachSite = new(27, 0, 0);
    Foe? invader;
    Node3D? breach;

    string FoeName(Foe f) => inDojo ? "Reflection" : j.OpeningActive ? j.OpeningEnemy : f.IsRaid ? RaidName :
        f.FieldGuard ? (f.WorldId==DistrictLife.FirstGuard?District.Hunter:District.Flanker) :
        f.ContractKind>=0 ? f.ContractName :
        WarActive && f.WorldId==6 ? "Dusk patrol" : f.InvasionRole switch
    {
        RiftPhase.Herald => "Rift Herald",
        RiftPhase.Rival => Journey.RivalName,
        _ => PatrolLabel(f)
    };

    string FactionHint()
    {
        if (WarActive) return WarHint();
        if (Guest)return invader==null?"":$"\n◆  East rift   ·   {FoeName(invader)}   {hostRiftTime}s";
        if (!j.Awakened) return "";
        if (j.Allegiance == Banner.None) return "\nI   District   ·   T   Factions";
        if (j.Invasion == RiftPhase.Quiet) return $"\nT   {j.FactionName}  ·  {j.PatrolCount}/{Journey.PatrolGoal}";
        if (!j.LocalRift) return $"\nRift paused   ·   {j.RiftRealm}";
        string target = j.Invasion == RiftPhase.Herald ? "Rift Herald" : Journey.RivalName;
        var delta = Flat((invader?.A.Pos ?? breachSite)-body.Position).Rotated(Vector3.Up,-yaw);
        int direction = Mathf.PosMod(Mathf.RoundToInt(Mathf.Atan2(delta.X,-delta.Z)*4/Mathf.Pi),8);
        string act=j.Invasion==RiftPhase.Herald?"1/2 Herald":"2/2 Rival";
        if(invader is {} rival&&RiftRivalEmpowered(rival))act+=" · Reversed pressure";
        return $"\n◆  {act} · {target}   ·   {j.RiftSeconds}s   {"↑↗→↘↓↙←↖"[direction]}  {Mathf.RoundToInt(delta.Length())} m" +
            (j.Invasion == RiftPhase.Rival && j.RivalResistance >= 0 ? "\n" + j.RivalRead : "");
    }

    string? FactionMembershipLock()
    {
        if(WarActive||RaidActive)return "Finish the current battle before changing factions.";
        if(j.Invasion!=RiftPhase.Quiet)return "Membership locked during an invasion.";
        if(foes.Exists(f=>f!=practice&&f.Hp>0&&Engaged(f)))return "Finish combat before changing factions.";
        return null;
    }

    void OpenFactions()
    {
        if(duel)return;
        if(!j.Awakened){Notify("Awaken before joining a faction.");return;}
        string? locked=FactionMembershipLock();
        string title=j.Allegiance==Banner.None?"Choose a faction":j.FactionName+"   /   "+j.Standing;
        string notice=locked??(j.Allegiance==Banner.None?
            "Pledge to one faction. Both offer allied patrols. Switching later resets patrol kills, but earned renown stays.":
            "Changing factions resets patrol kills. Your renown with both factions stays earned.");
        var list=LedgerShell("FactionChoice",title,"T   /   "+notice,out var surface);
        var grid=LedgerColumns(list,surface);grid.Name="FactionChoiceGrid";

        void Change(Banner side)
        {
            if(FactionMembershipLock() is {} reason){Notify(reason);return;}
            if(!j.JoinFaction(side))return;
            Close();
            audio.Play(AnimeSfxKind.KidoChime);
            Progress(side==Banner.None?"Left patrol duty":$"Joined {j.FactionName}   ·   Hunt three enemies");
        }
        void Offer(Banner side,string name,string attack,string color,Motif motif)
        {
            bool selected=j.Allegiance==side;
            int renown=j.Reputation(side),bonus=j.FactionBonus(side);
            string key=side==Banner.Home?"Home":"Lantern";
            var card=LedgerCard(grid,selected?"YOUR ALLEGIANCE":side==Banner.Home?"HOME FACTION":"LANTERN PACT",
                color,motif,"Faction"+key);
            LedgerText(card,name,23,"fff4df");
            var damage=LedgerText(card,$"+{bonus}% {attack} damage",23,color);
            damage.Name="FactionBonus"+key;damage.SetMeta("bonus",bonus);
            LedgerText(card,$"{Journey.FactionRankAt(renown)}   ·   Renown {renown}/6",16,"d8e4ee").Name="FactionRank"+key;
            LedgerProgress(card,"FactionRenown"+key,renown,6,new Color(color));
            int next=2*(renown/2+1);
            string milestone=renown==6?"Warden   ·   Maximum renown":
                $"Next: {Journey.FactionRankAt(next)}   ·   {next-renown} renown to +{Journey.FactionBonusAt(next)}%";
            LedgerText(card,milestone,15,"b9c9dc").Name="FactionMilestone"+key;
            LedgerText(card,side==Banner.Home?"Strengthens your basic attacks.":"Strengthens your damaging arts.",15,"d8e4ee");
            Button(card,selected?"Pledged":j.Allegiance==Banner.None?$"Pledge to {name}":$"Switch to {name}",()=>Change(side));
            var button=card.GetChild<Button>(-1);
            button.Name="FactionPledge"+key;button.Disabled=selected||locked!=null;
            button.TooltipText=locked??(selected?"This faction is active.":"Renown stays earned; current patrol kills reset if switching.");
            if(OathRole.Enabled)
            {
                var role=side==Banner.Home?OathRole.Home:OathRole.Lantern;
                var passive=Passive.Book[(int)role.Id];
                string state=j.ActiveTalent==role.Id?"Equipped":role.Earned(j)?"Available":"Requirements";
                Button(card,$"{passive.Name}   ·   {state}   /   F1",()=>OpenSkills(false,selectedPassive:role.Id));
                card.GetChild<Button>(-1).Name="OathRole"+key;
            }
        }
        Offer(Banner.Home,j.HomeFaction,"basic","f4c574",Motif.Fang);
        Offer(Banner.Lantern,"Lantern Pact","art","89dfd4",Motif.Star);
        if(j.Allegiance!=Banner.None)
        {
            Button(list,"Leave faction   ·   Keep earned renown",()=>Change(Banner.None));
            list.GetChild<Button>(-1).Disabled=locked!=null;
        }

        var rift=LedgerCard(list,"EAST RIFT   /   YOUR NEXT PATROL","c7aaff",Motif.Rift,"FactionRiftCard");
        string status=j.Invasion!=RiftPhase.Quiet?(!j.LocalRift?$"Rift paused   ·   {j.RiftRealm}":
            FactionHint().Trim()):j.Allegiance==Banner.None?"Choose a faction to begin":"Defeat regular enemies to open the east rift";
        if(status.Length==0&&j.Invasion!=RiftPhase.Quiet)
            status=$"{j.Invasion}   ·   {j.RiftRealm}   ·   {j.RiftSeconds} s";
        LedgerText(rift,status,18,"fff4df").Name="FactionRiftStatus";
        if(j.Invasion==RiftPhase.Quiet && j.Allegiance!=Banner.None)
        {
            LedgerText(rift,$"Patrol {j.PatrolCount}/{Journey.PatrolGoal}",15,"d8e4ee");
            LedgerProgress(rift,"FactionPatrol",j.PatrolCount,Journey.PatrolGoal,new Color("c7aaff"));
        }
        LedgerText(rift,$"After {Journey.PatrolGoal} regular defeats, defeat the Herald and Ena within {Journey.RiftDuration} seconds. Victory earns 1 renown, escape costs 1 (0–6). Every two renown improve your rank.",15,"d8e4ee");
        string story=j.RiftWins>0?"I kept the scar you gave me. Try that move again.":
            j.RiftLosses>0?"You left the crossing to me once. Will you do it again?":
            "Three missing scouts and I'll come looking for you.";
        LedgerText(rift,$"{Journey.RivalName}   ·   {j.RiftWins} wins / {j.RiftLosses} escapes\n“{story}”   ·   {j.RivalRead}",15,"d8e4ee");
        LedgerText(rift,"Ena takes 45% less damage from your previous winning attack. Solo: if she learned basic attacks, a timed parry of Crescent opens one normal-power counter. At 55% HP her Gran Rey Cero can fire without a lock-on. She can rise to match a nearby flying opponent; the beam stays at its committed height. Sidestep, descend, or time a dodge, then strike during recovery.",15,"d8e4ee");

        var aid=LedgerCard(list,"PATROL SUPPORT   /   BOTH FACTIONS","b8cce2",Motif.Wing,"FactionPatrolSupport");
        var standing=j.PatrolIdentity;
        string awareness=standing.Side==Banner.None?"Patrol detection   ·   9 m":
            $"Rival detection   ·   {standing.Radius(standing.Side==Banner.Home?2:1,9)} m";
        LedgerText(aid,awareness+"   ·   Red zones attack everyone.",15,"d8e4ee");
        LedgerText(aid,"Allied patrols within 24 m help and block 30% of damage within 4 m. Outrank them for 36 m and 50%. In solo ordinary hunts, Ctrl+Tab selects an ally; Ctrl+E calls it before the first hit. A direct hit provokes them.",15,"d8e4ee");
        Button(list,"Faction oaths   ·   Solo mastery trials",OpenFactionOaths);
        if(FormationCitationBook.Enabled)Button(list,$"Formation citations   ·   {j.FormationCitationCount}/2 earned",OpenFormationCitations);
        Button(list,"West watch   ·   Territory",OpenWar);
        Button(list,"Return",Close);
    }

    void BuildFactions()
    {
        // Build has already detached the old world and cleared the foe collection.
        breach = null;
        invader = null;
        if (j.LocalRift&&!Guest) SpawnInvasion();
    }

    void SpawnInvasion(RiftPhase? replica=null)
    {
        var phase=replica??j.Invasion;
        bool rival = phase == RiftPhase.Rival;
        if (breach == null)
        {
            breach = new Node3D { Position = breachSite + Vector3.Up * 2 };
            worldActors.AddChild(breach);
            var violet = Glow(new Color("ba79ff"));
            for (int i=0;i<2;i++)
            {
                var rim = new TorusMesh { InnerRadius = 1.83f, OuterRadius = 1.9f, Rings = 32, RingSegments = 6 };
                breach.AddChild(new MeshInstance3D { Mesh = rim, MaterialOverride = violet,
                    RotationDegrees = new(0,0,90), Scale = new(.55f,1,1) });
            }
        }
        var spawn = breachSite + Vector3.Left * 2;
        var actor = rival ? new Actor(worldActors,5,Journey.RivalName,
            look:Look.Portrait(5,true).Style with { Hair=13, Fabric=0, Accent=8, Aura=8, Detail=j.RiftWins%4 }) :
            new Actor(worldActors,3,"Rift Herald",true);
        actor.Pos = spawn;
        if (rival) actor.Skill = 2; // Animate Crescent when the common enemy windup resolves.
        actor.Tag.Modulate = new Color("f1c2ff");
        invader = new Foe(actor,spawn,rival ? j.RivalHp : 55 * (1 + j.Realm),false) { InvasionRole = phase, WorldId=rival?9:8 };
        foes.Add(invader);
        Pulse(spawn,2.7f,new Color("ba79ff"),.5f);
        audio.Play(AnimeSfxKind.GargantaTear, rival ? 1.1f : .82f, -9);
    }

    void RemoveInvader(Foe enemy)
    {
        if (focus == enemy) { focus=null; reticle?.Hide(); }
        if (pending?.Target == enemy) CancelBasic();
        if (lastHit == enemy) lastHit = null;
        if (counterTarget == enemy) counterTarget = null;
        ClearWarning(enemy);
        enemy.Hp = 0;
        foes.Remove(enemy);
        enemy.A.Root.QueueFree();
        invader = null;
    }

    void TickFactions(float dt)
    {
        if (!j.LocalRift && breach == null) return;
        if (j.LocalRift && practice == null)
        {
            int before = j.RiftSeconds;
            string result = j.AdvanceRift(dt);
            if (result.Length > 0) Progress(result);
            else if (before != j.RiftSeconds && j.RiftSeconds % 5 == 0 && saveAt == 0) saveAt = time;
        }
        if (!j.LocalRift)
        {
            if (invader != null) RemoveInvader(invader);
            breach?.QueueFree();
            breach = null;
            return;
        }
        if (invader == null) SpawnInvasion();
        float sway = Mathf.Sin(time * 2) * .3f;
        breach!.GetChild<Node3D>(0).Rotation = new(sway,0,Mathf.Pi/2);
        breach.GetChild<Node3D>(1).Rotation = new(-sway,.75f,Mathf.Pi/2);
    }

    int FactionDamage(Foe enemy, int slot, int damage,bool actualCounter=false)
    {
        if (duel || enemy == practice) return damage;
        bool rival = enemy.InvasionRole == RiftPhase.Rival;
        if(rival&&slot==0&&damage>0&&actualCounter&&ConsumeRivalCrescentParry(enemy))
            return j.FactionStrike(slot,damage,false); // normal faction power, no new multiplier
        if (rival && slot == j.RivalResistance)
        {
            Pulse(enemy.A.Pos + Vector3.Up*.82f, .8f, new Color("ba79ff"), .23f);
            audio.Play(AnimeSfxKind.PerfectParry,.74f,-15);
        }
        return j.FactionStrike(slot,damage,rival);
    }

    bool FactionKill(Foe enemy, int slot, ref string reward)
    {
        FormationDefeat(enemy,ref reward);
        if (enemy.InvasionRole != RiftPhase.Quiet)
        {
            string result = j.DefeatInvader(enemy.InvasionRole,slot);
            reward = reward.Length == 0 ? result : reward + "   ·   " + result;
            RemoveInvader(enemy);
            return true;
        }
        if (!enemy.Boss && enemy != practice && !WarActive && !RaidActive && j.PatrolKill() && j.LocalRift)
        {
            hud.TrainingHint = "Rift opened   ·   East road";
            trainingHintUntil = time + 4;
        }
        return false;
    }
}
