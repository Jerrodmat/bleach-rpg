using Godot;

namespace Adventure;

public partial class Expedition
{
    private string Scoreline => $"You    {duelSet.Wins}    —    {duelSet.Losses}    Rival";
    private string ReadyStatus => duelSet.Ready ? "Waiting for your opponent" :
        duelSet.OpponentReady ? "Your opponent is ready" : "Both players must be ready";

    private void RoundCard()
    {
        bool first = duelSet.Result == "";
        string title = first ? "LAN duel   /   Ready check" : duelSet.Result;
        string summary = first
            ? "Each player has four duel arts. Your basic combo follows your form.\n\n" +
              $"1    {hud.SkillNames[0]}   /   Aim within 20 m\n2    Sweep   /   Strike within 6 m\n" +
              $"3    Ward   /   Heal 40 HP and halve damage for 5 s\n4    {hud.SkillNames[3]}   /   Aim within 20 m for 48 damage\n\n" +
              $"Clash strength    /    You vs rival\nBasic   {MeleeForce} vs {rivalMeleeForce}      ·      Arts   {ArtForce} vs {rivalArtForce}\n" +
              "Tap X in the gold bands for close attacks. Stronger attacks break through with reduced damage."
            : $"{(life <= 0 || rivalLife <= 0 ? "Knockout" : "Time up")}   ·   {Mathf.CeilToInt(life)} HP left   /   Rival {Mathf.CeilToInt(rivalLife)} HP\n" +
              $"{duelSet.Hits} hits    ·    {duelSet.Parries} parries    ·    {duelSet.Healing} HP restored\n\n" +
              "Training tip    /    " + duelSet.Advice;
        var list = Menu(title, $"{wardrobe.Name}   ·   {j.Race}      /      {rival!.Tag.Text}   ·   {Journey.RouteName(rivalForm)}\n\n{summary}");
        var status = new Label
        {
            Text = Scoreline + "\n" + ReadyStatus, Modulate = cyan,
            HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        status.AddThemeConstantOverride("line_spacing", 5);
        list.AddChild(status);
        if (!duelSet.Ready)
            Button(list, duelSet.Complete ? "Rematch   /   New best of three" : $"Ready   /   Round {duelSet.Round}", ReadyDuel);
        Button(list, "Return to adventure", () => LeaveDuel("Back in " + j.RealmName));
    }

    private void ReadyDuel()
    {
        if (!duel || rival == null || !duelSet.Confirm(duelSet.Serial, false)) return;
        RpcId(rivalId, nameof(DuelReady), duelSet.Serial);
        ShowReadyState();
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void DuelReady(int serial)
    {
        if (FromRival() && rival != null && duelSet.Confirm(serial, true)) ShowReadyState();
    }

    private void ShowReadyState()
    {
        if (!duelSet.CountingDown)
        {
            RoundCard();
            return;
        }
        Close();
        ResetRound();
        duelClock = DuelProgress.CountdownSeconds;
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void DuelGo(int serial)
    {
        if (!hosting && FromRival()) BeginRound(serial);
    }

    private void BeginRound(int serial)
    {
        if (!duelSet.Start(serial)) return;
        // Never let movement or a queued attack during the lobby carry into a round.
        Close();
        ResetRound();
        duelClock = DuelProgress.RoundSeconds;
        Notify($"Round {duelSet.Round}    ·    Fight");
    }

    private void EndRound()
    {
        if (!hosting || !DuelActive) return;
        RpcId(rivalId, nameof(DuelRoundOver), duelSet.Serial, life, rivalLife);
        CommitRound(duelSet.Serial, life, rivalLife);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void DuelRoundOver(int serial, float hostHp, float guestHp)
    {
        if (!hosting && FromRival()) CommitRound(serial, guestHp, hostHp);
    }

    private void CommitRound(int serial, float hp, float otherHp)
    {
        if (!duelSet.Finish(serial, hp, otherHp)) return;
        life = hp;
        rivalLife = otherHp;
        body.Velocity = Vector3.Zero;
        Array.Clear(duelHits);
        RoundCard();
    }
}
