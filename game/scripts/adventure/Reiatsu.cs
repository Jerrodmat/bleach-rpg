using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    ReiatsuProgress reiatsu = new();

    void RefreshReiatsu()
    {
        if (IsInstanceValid(spirit)) spirit.Visible = reiatsu.Hidden <= 0;
    }

    void ResetReiatsu()
    {
        reiatsu = new();
        RefreshReiatsu();
    }

    void TickReiatsu(float dt)
    {
        if (duel) return;
        bool hidden = reiatsu.Hidden > 0;
        reiatsu.Tick(dt);
        if (hidden && reiatsu.Hidden <= 0) RefreshReiatsu();
    }

    string ReiatsuHint()
    {
        if (duel || !j.Awakened) return "";
        if (InDanger(body.Position)&&!Calm) return "R   Guards see through suppression";
        if (reiatsu.Hidden > 0) return $"R   Burst · 15 SP   /   Hidden {Mathf.CeilToInt(reiatsu.Hidden)}s";
        if (reiatsu.Loud > 0) return $"R   Drawing foes · {Mathf.CeilToInt(reiatsu.Loud)}s";
        if (reiatsu.Recovery > 0) return $"R   Recovering · {Mathf.CeilToInt(reiatsu.Recovery)}s";
        return "R   Suppress · 10 SP";
    }

    float DetectionRadius(Foe foe) => j.PatrolIdentity.Radius(OnWatch(foe)?foe.WorldId:0,
        reiatsu.Radius(foe.Heavyweight, foe.InvasionRole == RiftPhase.Rival));

    void ToggleReiatsu()
    {
        if (duel) return;
        if (!j.Awakened) { Notify("Awaken before shaping your spiritual pressure."); return; }
        if (practice != null) { Notify("Finish practice to use spiritual pressure."); return; }
        switch (reiatsu.Press(energy))
        {
            case ReiatsuProgress.Action.LowSpirit:
                Notify("Not enough spirit.");
                return;
            case ReiatsuProgress.Action.Recovering:
                Notify(ReiatsuHint());
                return;
            case ReiatsuProgress.Action.Suppress:
                energy -= ReiatsuProgress.SuppressCost;
                RefreshReiatsu();
                if(!audio.PlayReiatsu(false))audio.Play(AnimeSfxKind.ShunpoZip, .68f, -12);
                Pulse(body.Position, 1.25f, SpiritTone.Darkened(.45f), .24f);
                Notify(!Calm&&body.Position.DistanceTo(Center(District.Danger))<24?
                    "Suppressed   ·   Red-zone guards can still see you":"Suppressed   ·   Strike an unaware foe for +35% or press R to burst");
                return;
        }

        energy -= ReiatsuProgress.BurstCost;
        RefreshReiatsu();
        spirit.Burst(intentional:true,power:Released ? player.RegaliaFx?.Visual.BurstPower??0 : 0);
        if(!audio.PlayReiatsu(true))audio.Play(AnimeSfxKind.BankaiBurst, 1.36f, -10);
        int staggered = 0;
        foreach (var foe in foes)
        {
            if (foe == practice || foe.Heavyweight || foe.Hp <= 0 || Friendly(foe) || foe.InvasionRole == RiftPhase.Rival || !CanFightHere(foe,body.Position)) continue;
            var delta = Flat(foe.A.Pos - body.Position);
            if (delta.Length() > ReiatsuProgress.ShockRadius) continue;
            ClearWarning(foe);
            foe.A.CancelStrike();
            foe.A.React(1, true);
            foe.Shove = delta.Normalized() * 12;
            foe.Stun = Mathf.Max(foe.Stun, ReiatsuProgress.Stagger);
            foe.Brace = Mathf.Max(foe.Brace, foe.Stun);
            QuietRoadBurst(foe);
            staggered++;
        }
        Notify($"Reiatsu burst   ·   {staggered} staggered   /   Drawing foes within 16 m");
    }

    int ReiatsuDamage(int power, Foe target)
    {
        if (duel || reiatsu.Hidden <= 0 || target == practice) return power;
        bool unaware = !target.FieldGuard && !target.Heavyweight && target.InvasionRole != RiftPhase.Rival &&
            target.Hp == target.Max && target.Windup <= 0 &&
            Flat(target.A.Pos-body.Position).Length() >= DetectionRadius(target);
        int damage = reiatsu.BreakCover(power, unaware);
        RefreshReiatsu();
        spirit.Burst();
        if (unaware)
        {
            Pulse(target.A.Pos, 1.4f, SpiritTone.Lightened(.34f), .22f);
            audio.Play(AnimeSfxKind.SwordClash, 1.32f, -10);
            var label = Actor.Label(worldActors, "AMBUSH   +35%", 0, new Color("ffe0a1"));
            label.Position = target.A.Pos + Vector3.Up * 3.28f;
            var tween = label.CreateTween();
            tween.TweenProperty(label, "position", label.Position + Vector3.Up * .67f, .77f);
            tween.TweenCallback(Callable.From(label.QueueFree));
        }
        return damage;
    }
}
