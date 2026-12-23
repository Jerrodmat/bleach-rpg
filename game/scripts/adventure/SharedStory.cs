using Godot;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe { public float SharedDeathUntil; }

    // Cards describe the current state of each player's own save. No one sends
    // a quest reward, dialogue response or save data to another character.
    readonly Dictionary<long, int[]> storyCards = new();
    readonly Dictionary<long, long> guardianReceipts = new();
    SharedStoryProgress sharedStory = new();
    long deedSerial;
    float reportIn;
    Label? partyGoals;
    int[] StoryCard() => [j.Realm, j.StoryChapter, (int)j.SharedTask, j.Kills, j.Goal,
        j.BossReady ? 1 : 0, j.PartyHunts, j.Route];

    bool PartyNeedsBoss
    {
        get
        {
            if (!OnlineHost || !PartyJoined) return false;
            if (j.BossReady) return true;
            foreach (var (id, card) in storyCards)
                if (id != 1 && PartyMembers.ContainsKey(id) && card[0] == j.Realm && card[5] != 0 &&
                    !guardianReceipts.ContainsKey(id)) return true;
            return false;
        }
    }

    void ResetSharedStory()
    {
        storyCards.Clear();
        guardianReceipts.Clear();
        sharedStory = new();
        deedSerial = 0;
        reportIn = 0;
        partyGoals = null;
    }

    void TickSharedStory(float dt)
    {
        if (!PartyJoined || (reportIn -= dt) > 0) return;
        reportIn = .7f;
        foreach (long id in storyCards.Keys.ToArray())
            if (!PartyMembers.ContainsKey(id)) { storyCards.Remove(id); guardianReceipts.Remove(id); }
        storyCards[LocalId] = StoryCard();
        if (OnlineHost)
        {
            foreach (long to in PartyMembers.Keys)
                if (to != 1)
                    foreach (var (id, card) in storyCards)
                        if (id != to && card[0] == j.Realm) RpcId(to, nameof(StoryRoster), id, card);
        }
        else RpcId(1, nameof(ReportStory), storyCards[LocalId], sharedStory.LastDeed);
        if (IsInstanceValid(partyGoals)) partyGoals!.Text = PartyObjectives();
    }

    bool ValidCard(long id, int[] card) => PartyMembers.TryGetValue(id,out var member) &&
        card is { Length: 8 } && card[0] == j.Realm && card[1] is >=0 and <=Journey.StoryLength &&
        Enum.IsDefined((PartyTask)card[2]) && card[3] >= 0 && card[3] <= card[4] && card[4] is 3 or 4 &&
        card[5] is 0 or 1 && (card[5] == 0 || (member.Form > 0 && card[4] == 4 &&
            (card[3] == 4 || (card[0] is 1 or 2 && member.Cleared == card[0])))) &&
        card[6] is >=0 and <=Journey.PartyHuntGoal && card[7] == member.Route;

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    void ReportStory(int[] card, long receipt)
    {
        long id = Multiplayer.GetRemoteSenderId();
        if (!OnlineHost || !PartyJoined || !ValidCard(id,card) || receipt < 0 || receipt > deedSerial) return;
        // The next guardian must not spawn from an in-flight pre-kill report.
        if (guardianReceipts.TryGetValue(id,out long pending) && receipt >= pending)
            guardianReceipts.Remove(id);
        storyCards[id] = card;
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    void StoryRoster(long id, int[] card)
    {
        if (OnlineHost || !PartyJoined || Multiplayer.GetRemoteSenderId()!=1 || !ValidCard(id,card)) return;
        storyCards[id] = card;
    }

    void SharePartyKill(Foe foe, long killerId, int slot)
    {
        if (!OnlineHost || !PartyJoined || foe == practice || foe.InvasionRole != RiftPhase.Quiet ||
            foe.SharedDeathUntil > time || !PartyMembers.ContainsKey(killerId)) return;
        // Protect a single KO from simultaneous hit callbacks. Normal foes
        // respawn after 17 seconds, well after this short debounce.
        foe.SharedDeathUntil = time + .5f;
        ShareDeed(foe.Boss ? SharedDeed.Guardian : SharedDeed.Hunt, foe.A.Pos, killerId);
    }

    void ShareDiscovery(bool relic)
    {
        if (!PartyJoined) return;
        if (OnlineHost) ShareDeed(relic ? SharedDeed.Relic : SharedDeed.Clue, relic ? memoryPos : CluePos, 1);
        else RpcId(1, nameof(ReportDiscovery), j.Realm, relic);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    void ReportDiscovery(int realm,bool relic)
    {
        long source = Multiplayer.GetRemoteSenderId();
        if (!OnlineHost || !PartyJoined || j.Realm != realm || !PartyMembers.TryGetValue(source,out var m) ||
            m.Hp <= 0 || (!relic && m.Form == 0)) return;
        // A reliable interaction can beat the movement packet that puts its
        // sender at the site. Recheck on motion, still requiring host range.
        m.Discovery = (realm, relic, partyClock + .35f);
        CheckDiscovery(source,m);
    }

    void CheckDiscovery(long source, PartyMember m)
    {
        if (m.Discovery is not {} pending) return;
        if (pending.Realm != j.Realm || partyClock > pending.Until || m.Hp <= 0)
        {
            m.Discovery = null;
            return;
        }
        var site = pending.Relic ? memoryPos : CluePos;
        if (m.Position.DistanceTo(site) > 6) return;
        m.Discovery = null;
        ShareDeed(pending.Relic ? SharedDeed.Relic : SharedDeed.Clue,site,source);
    }

    void ShareDeed(SharedDeed deed,Vector3 site,long source)
    {
        bool discovery = deed is SharedDeed.Clue or SharedDeed.Relic;
        var nearby = new List<long>();
        foreach (var (id, m) in PartyMembers)
        {
            Vector3 position = id == 1 ? body.Position : m.Position;
            if (SharedStoryProgress.Eligible(m.Route,id == 1 ? life : m.Hp,position.DistanceTo(site),id == source))
                nearby.Add(id);
        }
        long serial = ++deedSerial;
        bool together = nearby.Count > 1;
        // Send to guests before local Progress(), which can refit the host
        // or spawn a guardian. Discovery has already been applied by its finder.
        foreach (long id in nearby)
        {
            if (id == 1 || (discovery && id == source)) continue;
            if (deed == SharedDeed.Guardian) guardianReceipts[id] = serial;
            RpcId(id,nameof(ReceiveDeed),serial,j.Realm,(int)deed,together,id==source);
        }
        if (nearby.Contains(1) && !(discovery && source == 1))
            ApplyDeed(serial,j.Realm,deed,together,source==1);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    void ReceiveDeed(long serial,int realm,int kind,bool together,bool finisher)
    {
        if (OnlineHost || !PartyJoined || Multiplayer.GetRemoteSenderId()!=1) return;
        ApplyDeed(serial,realm,(SharedDeed)kind,together,finisher);
    }

    void ApplyDeed(long serial,int realm,SharedDeed deed,bool together,bool finisher)
    {
        if (serial <= sharedStory.LastDeed || realm != j.Realm || j.Route == 0 || !Enum.IsDefined(deed)) return;
        bool feeding = finisher && Form == 3 && deed is SharedDeed.Hunt or SharedDeed.Guardian;
        int count = j.PartyHunts;
        string result = sharedStory.Receive(j,serial,realm,deed,together,finisher && Released);
        if (feeding) life = Mathf.Min(MaxLife,life+16);
        if (deed == SharedDeed.Relic && j.Errands[realm] == 2) memory.Hide();
        if (OnlineHost && deed == SharedDeed.Hunt && !WarActive && !RaidActive && j.PatrolKill() && j.LocalRift)
            result = "Party rift   ·   Defend the east road";
        if (result.Length > 0) Progress((finisher ? "" : "Party   ·   ") + result);
        else if (deed is SharedDeed.Guardian or SharedDeed.Hunt) SaveJourney();
        if (count < j.PartyHunts)
        {
            hud.TrainingHint = j.PartyHunts == Journey.PartyHuntGoal
                ? "O   ·   New party memory"
                : $"O   ·   Party memory   {j.PartyHunts}/{Journey.PartyHuntGoal}";
            trainingHintUntil = time + 3;
        }
        reportIn = 0;
    }
}
