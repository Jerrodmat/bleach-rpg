using Godot;
using BleachRpg.GodotGame.Audio;
using BleachRpg.Core.Combat;

namespace Adventure;

public partial class Expedition
{
    private DuelContestProgress? duelContest;
    private Node2D? contestGauge;
    private int contestNumber;
    private int feedbackTick;
    private string tapFeedback = "";

    private void QueueDuelImpact(int side, int slot, Vector3 aim, float contact)
    {
        int force = slot == 0 ? (side == 0 ? MeleeForce : rivalMeleeForce) : (side == 0 ? ArtForce : rivalArtForce);
        var impact = DuelImpact.From(side == 0 ? Form : rivalForm, slot, side == 0 ? flow : rivalChain, force);
        var hit = new DuelHit(time, time + Math.Max(contact, DuelImpact.Window), slot, aim, impact);
        duelHits[side] = hit;
        if (duelHits[1-side] is not { } other || !impact.Pairs(other.Impact, time - other.Start)
            || !InReach(slot, side == 1, aim) || !InReach(other.Slot, side == 0, other.Aim)) return;
        var a = duelHits[0]!.Impact;
        var b = duelHits[1]!.Impact;
        Array.Clear(duelHits);
        int id = ++contestNumber;
        RpcId(rivalId, nameof(DuelCollision), id, (int)a.Tier, a.Power, a.Damage, (int)b.Tier, b.Power, b.Damage);
        BeginDuelContest(id, a, b);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void DuelCollision(int id, int a, int powerA, float damageA, int b, int powerB, float damageB)
    {
        if (hosting || !FromRival() || !DuelActive || powerA <= 0 || powerB <= 0) return;
        BeginDuelContest(id, new((AttackTier)a, powerA, damageA), new((AttackTier)b, powerB, damageB));
    }

    private void BeginDuelContest(int id, DuelImpact a, DuelImpact b)
    {
        Close();
        duelContest = new(id, a, b);
        feedbackTick = 0;
        body.Velocity = Vector3.Zero;
        player.LocalMotion = Vector3.Zero;
        guard = rivalGuard = false;
        dodge = rivalDodgeUntil = duelStepUntil = 0;
        var delta = Flat(rival!.Pos - body.Position);
        player.Root.Rotation = Vector3.Up * Facing(delta);
        rival.Root.Rotation = Vector3.Up * Facing(-delta);
        clashFrom = body.Position + Vector3.Up * 1.25f;
        clashTo = rival.Pos + Vector3.Up * 1.25f;
        clashSpark = new MeshInstance3D { Mesh = new SphereMesh(), MaterialOverride = Glow(new Color("fff0b5")) };
        world.AddChild(clashSpark);
        if (a.Beam)
        {
            playerBeam = MakeRay(SpiritTone);
            hostileBeam = MakeRay(rivalTone==SpiritTone ? ember : rivalTone);
            playerBeam.Reparent(world);
            hostileBeam.Reparent(world);
            player.Skill = (hosting?a:b).Tier is AttackTier.Cero or AttackTier.GranRey ? 4 : 1;
            rival.Skill = (hosting?b:a).Tier is AttackTier.Cero or AttackTier.GranRey ? 4 : 1;
            player.Swing = rival.Swing = .34f;
        }
        else
        {
            player.Parry(true);
            rival.Parry(true);
        }
        audio.Play(a.Beam ? AnimeSfxKind.BeamRoar : AnimeSfxKind.SwordClash);
        hud.CombatHint = hud.Prompt = hud.Message = "";
        contestGauge = new Node2D();
        contestGauge.Draw += DrawDuelContest;
        menus.AddChild(contestGauge);
    }

    private bool DuelContestInput(InputEvent input)
    {
        if (duelContest is not { } contest) return false;
        if (input is not InputEventKey { Pressed:true, Echo:false } key) return true;
        if (key.Keycode == Key.Escape) LeaveDuel("Left duel.");
        else if (key.Keycode == Key.X && contest.Match.Close)
        {
            if (hosting) JudgeTap(false, contest.Tick);
            else RpcId(1, nameof(DuelTapRequest), contest.Id, contest.Tick);
        }
        return true;
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void DuelTapRequest(int id, int tick)
    {
        if (!hosting || !FromRival() || duelContest is not { } contest || id != contest.Id) return;
        // At most eight ticks of LAN delay compensation, never a future hit.
        JudgeTap(true, Math.Clamp(tick, Math.Max(0, contest.Tick - 8), contest.Tick));
    }

    private void JudgeTap(bool guest, int tick)
    {
        RpcId(rivalId, nameof(DuelTapReplay), duelContest!.Id, guest, tick);
        ShowDuelTap(guest, tick);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void DuelTapReplay(int id, bool guest, int tick)
    {
        if (!hosting && FromRival() && duelContest?.Id == id) ShowDuelTap(guest, tick);
    }

    private void ShowDuelTap(bool guest, int tick)
    {
        var contest = duelContest!;
        int score = contest.Tap(guest, tick);
        if (guest == hosting) return;
        feedbackTick = contest.Tick + 16;
        tapFeedback = score switch { 2 => "Perfect  +2", 1 => "Good  +1", _ => "Miss" };
        if (score == 0) return;
        audio.Play(AnimeSfxKind.SwordClash, 1.15f, -8);
        spirit.Burst();
    }

    // As in solo clashes, the 60 Hz simulation freezes ordinary attacks, motion
    // and cooldowns during a contest. Network events keep being dispatched.
    private bool TickDuelContest(float dt)
    {
        if (duelContest is not { } contest) return false;
        if (contest.Tick == 0) FrameClash();
        contest.Advance();
        float push = hosting ? contest.Push : -contest.Push;
        clashSpark.Position = clashFrom.Lerp(clashTo, .5f + push * .49f);
        float size = .23f + .04f * Mathf.Sin(contest.Tick * .4f);
        clashSpark.Scale = Vector3.One * (contest.Host.Beam ? 3 : 1.6f) * size;
        if (contest.Host.Beam)
        {
            void Aim(MeshInstance3D ray, Vector3 start, DuelImpact hit)
            {
                var end = clashSpark.Position;
                float width = size * Mathf.Clamp(hit.Power / 1300f, .7f, 2);
                ray.Position = start.Lerp(end, .5f);
                ray.Scale = new(width, width, Math.Max(.01f, start.DistanceTo(end)));
                if (Flat(start - end).LengthSquared() > .0001f) ray.LookAt(end);
            }
            Aim(playerBeam, clashFrom, hosting ? contest.Host : contest.Guest);
            Aim(hostileBeam, clashTo, hosting ? contest.Guest : contest.Host);
        }
        if (contest.Tick <= 9)
        {
            player.Pose(time + contest.Tick * dt, dt, false, !contest.Host.Beam);
            rival!.Pose(time + contest.Tick * dt, dt, false, !contest.Host.Beam);
        }
        contestGauge!.QueueRedraw();
        if (hosting && contest.Done)
        {
            float hp = Math.Max(0, life - (contest.Outcome < 0 ? contest.Damage : 0));
            float other = Math.Max(0, rivalLife - (contest.Outcome > 0 ? contest.Damage : 0));
            RpcId(rivalId, nameof(DuelContestEnd), contest.Id, hp, other);
            ApplyDuelOutcome(hp, other);
            if (hp <= 0 || other <= 0) EndRound();
        }
        return true;
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void DuelContestEnd(int id, float hostHp, float guestHp)
    {
        if (!hosting && FromRival() && duelContest?.Id == id) ApplyDuelOutcome(guestHp, hostHp);
    }

    private void ApplyDuelOutcome(float hp, float other)
    {
        var contest = duelContest!;
        ClearDuelContest();
        flow.Cancel();
        rivalChain.Cancel();
        player.CancelStrike();
        rival!.CancelStrike();
        string result = hp < life ? "Rival wins" : other < rivalLife ? "You win" : "Draw";
        if (!contest.Match.Close) result += $"   ·   {contest.Match.BlockedPercent}% blocked";
        Notify(result);
        if (hp < life) player.React(1, true);
        if (other < rivalLife) rival.React(-1, true);
        duelSet.RecordStrike(0, 0, rivalLife - other);
        life = hp;
        rivalLife = other;
    }

    private void ClearDuelContest()
    {
        if (duelContest is not { } contest) return;
        contestGauge?.QueueFree();
        contestGauge = null;
        if (clashView is { } view)
        {
            camera.Transform = view;
            camera.ResetPhysicsInterpolation();
            clashView = null;
        }
        clashSpark.QueueFree();
        if (contest.Host.Beam)
        {
            playerBeam.QueueFree();
            hostileBeam.QueueFree();
        }
        duelContest = null;
    }

    private void DrawDuelContest()
    {
        if (contestGauge is not { } ui || duelContest is not { } c) return;
        var screen = ui.GetViewportRect().Size;
        ui.DrawSetTransform(new(screen.X / 2, screen.Y * .70f), 0,
            Vector2.One * Math.Min(1, Math.Min(screen.X / 720, screen.Y / 630)));
        void Box(float x, float y, float w, float h, Color ink) => ui.DrawRect(new(x, y, w, h), ink);
        void Label(string text, float y, Color ink) => ui.DrawString(ThemeDB.FallbackFont, new(-310, y),
            text, HorizontalAlignment.Center, 620, 18, ink);
        string Name(DuelImpact impact) => impact.Tier == AttackTier.GranRey ? "Gran Rey Cero" : impact.Tier.ToString();
        var gold = new Color("ffcd79");
        var local = hosting ? c.Host : c.Guest;
        var other = hosting ? c.Guest : c.Host;
        Box(-320, -66, 640, 124, new Color("091321f5"));
        Box(-320, -66, 640, 2, gold);
        Label($"{Name(local)}   {local.Power}     /     {Name(other)}   {other.Power}", -35, gold);
        if (!c.Match.Close)
        {
            Label($"{Name(c.Match.FirstWins ? c.Host : c.Guest)} breaks through   ·   {c.Match.BlockedPercent}% blocked", 14, Colors.White);
            return;
        }
        float unit = 560f / c.Duration;
        Box(-280, -11, 560, 5, new Color("425061"));
        for (int i = 0; i < c.Beats.Count; i++)
        {
            float x = -280 + c.Beats[i] * unit;
            float w = SwordClashSession.GoodWindowTicks * unit;
            var ink = c.Hit(!hosting, i) ? cyan : gold;
            Box(x - w, -17, w * 2, 18, ink.Darkened(.4f));
            Box(x - w * .57f, -17, w * 1.14f, 18, ink);
        }
        Box(-282 + c.Tick * unit, -23, 4, 30, Colors.White);
        string hint = c.Tick < feedbackTick ? tapFeedback : "Tap X in each band";
        Label($"You   {c.Score(!hosting)}       /       {hint}       /       {c.Score(hosting)}   Rival", 36, Colors.White);
    }
}
