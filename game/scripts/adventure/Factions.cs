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
        return $"\n◆  {target}   ·   {j.RiftSeconds}s   {"↑↗→↘↓↙←↖"[direction]}  {Mathf.RoundToInt(delta.Length())} m" +
            (j.Invasion == RiftPhase.Rival && j.RivalResistance >= 0 ? "\n" + j.RivalRead : "");
    }

    void OpenFactions()
    {
        if (duel) return;
        if (!j.Awakened) { Notify("Awaken before joining a faction."); return; }
        bool fighting = foes.Exists(f => f != practice && f.Hp > 0 && Engaged(f));
        bool locked = WarActive || RaidActive || j.Invasion != RiftPhase.Quiet || fighting;
        string story = j.RiftWins > 0 ? "I kept the scar you gave me. Try that move again." :
            j.RiftLosses > 0 ? "You left the crossing to me once. Will you do it again?" :
            "Three missing scouts and I'll come looking for you.";
        string title = j.Allegiance == Banner.None ? "Choose a faction" : j.FactionName + "   /   " + j.Standing;
        string notice = WarActive || RaidActive ? "Finish the current battle before changing factions." :
            j.Invasion != RiftPhase.Quiet ? FactionHint().Trim() + "   ·   Membership locked during invasion." :
            fighting ? "Finish combat before changing factions." :
            "Changing factions resets patrol kills. Each faction keeps its own renown.";
        var standing=j.PatrolIdentity;
        string awareness=standing.Side==Banner.None?"Patrol detection   ·   9 m":
            $"Rival detection   ·   {standing.Radius(standing.Side==Banner.Home?2:1,9)} m";
        var list = Menu(title, $"Rival   /   {Journey.RivalName}    ·    {j.RiftWins} wins   /   {j.RiftLosses} escapes\n" +
            $"“{story}”\n{j.RivalRead}\n\n" +
            $"After joining, defeat {Journey.PatrolGoal} regular enemies to open a rift on the east road. Defeat the Herald and Ena within {Journey.RiftDuration} seconds. " +
            "Ena takes 45% less damage from your previous winning attack.\n\n" +
            "Each victory gives 1 renown, each escape costs 1. Every two points change your rank.\n"+
            awareness+"   ·   Red zones attack everyone.\n"+
            "Patrols within 24 m come to your aid and block 30% of damage within 4 m. Outrank them for 36 m and 50%. Ctrl+Tab selects an ally. A direct hit provokes them.\n\n" + notice);
        void Offer(Banner side, string name, string specialty)
        {
            bool selected = j.Allegiance == side;
            var perk = side == Banner.None ? "" : $"   ·   {j.Reputation(side)}/6   ·   +{j.FactionBonus(side)}% {specialty}";
            Button(list, (selected ? "◆   " : "") + name + perk, () =>
            {
                if (locked || !j.JoinFaction(side)) return;
                Close();
                audio.Play(AnimeSfxKind.KidoChime);
                Progress(side == Banner.None ? "Left patrol duty" : $"Joined {j.FactionName}   ·   Hunt three enemies");
            });
            var button = list.GetChild<Godot.Button>(-1);
            button.Disabled = selected || locked;
            if (selected) button.AddThemeColorOverride("font_disabled_color", cyan);
        }
        Button(list,"West watch   ·   Territory",OpenWar);
        Offer(Banner.Home, j.HomeFaction, "basic damage");
        Offer(Banner.Lantern, "Lantern Pact", "art damage");
        if (j.Allegiance != Banner.None) Offer(Banner.None, "Leave faction", "");
        Button(list, "Return", Close);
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

    int FactionDamage(Foe enemy, int slot, int damage)
    {
        if (duel || enemy == practice) return damage;
        bool rival = enemy.InvasionRole == RiftPhase.Rival;
        if (rival && slot == j.RivalResistance)
        {
            Pulse(enemy.A.Pos + Vector3.Up*.82f, .8f, new Color("ba79ff"), .23f);
            audio.Play(AnimeSfxKind.PerfectParry,.74f,-15);
        }
        return j.FactionStrike(slot,damage,rival);
    }

    bool FactionKill(Foe enemy, int slot, ref string reward)
    {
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
