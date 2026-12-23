using Godot;

namespace Adventure;

public partial class Expedition
{
    string PartyObjectives()
    {
        var entries = new List<string>();
        foreach (var (id,m) in PartyMembers)
        {
            string name = m.Name + (id == LocalId ? "   ·   You" : "");
            int[]? card = id == LocalId ? StoryCard() : storyCards.GetValueOrDefault(id);
            if (card == null || card[0] != j.Realm)
            {
                entries.Add(name+"   /   Arriving");
                continue;
            }
            string task = (PartyTask)card[2] switch
            {
                PartyTask.Read => $"Read chapter {card[1]+1} in J",
                PartyTask.Drills => "Complete Nao’s drills",
                PartyTask.Awaken => "Finish the awakening hunt",
                PartyTask.Release => "Complete the release trial",
                PartyTask.Aya => "Recover Aya’s paper crane",
                PartyTask.Ren => "Recover Ren’s seal",
                PartyTask.Patrol => "Close a party rift",
                PartyTask.Master => "Prove race mastery",
                PartyTask.Platform => j.Realm == 0 ? "Answer Neri under rail sign 01" : "Return to Karakura for Neri",
                PartyTask.Finished => "Story complete",
                PartyTask.Travel => "Ready for the next realm",
                PartyTask.Investigate => "Inspect the "+j.Clue,
                PartyTask.Guardian => "Face "+j.BossName,
                PartyTask.Hunt => "Hunt "+j.EnemyName,
                _ => "Choose an origin"
            };
            string hunts = card[5] != 0 ? "Guardian ready" : $"Hunts {card[3]}/{card[4]}";
            if (card[5] != 0 && Guardian is {} boss)
            {
                float distance = (id == LocalId ? body.Position : m.Position).DistanceTo(boss.A.Pos);
                hunts = distance <= SharedStoryProgress.Radius ? "Guardian · In range" :
                    $"Move closer · {Mathf.CeilToInt(distance)} m";
            }
            entries.Add($"{name}   /   {Journey.RouteName(m.Route)}   ·   Story {card[1]}/{Journey.StoryLength}   ·   Memory {card[6]}/{Journey.PartyHuntGoal}\n"+
                $"{hunts}   ·   {task}");
        }
        string memoryLine = j.PartyHunts == Journey.PartyHuntGoal ? $"“{j.PartyMemory}”" :
            $"Hunt alongside a teammate to earn a memory, 15 XP and 5 coins in {j.RealmName}.";
        return string.Join("\n\n",entries) +
            $"\n\nParty memory    /    {j.RealmName}   ·   {j.PartyHunts}/{Journey.PartyHuntGoal}\n{memoryLine}";
    }

    void OpenSharedStory()
    {
        if (!PartyJoined) return;
        var list = Menu("Shared story   /   "+j.RealmName,
            $"Stay within {SharedStoryProgress.Radius} m to share hunts, clues and relics. Accept your own requests and collect your own rewards. Finish your clue and hunt before the guardian falls to unlock the gate. Your choices and mastery stay yours.");
        partyGoals = new Label { Text=PartyObjectives(), Modulate=new Color("9ce8dc"),
            AutowrapMode=TextServer.AutowrapMode.WordSmart };
        list.AddChild(partyGoals);
        if (j.Route > 0) Button(list,j.StoryLabel,OpenStory);
        Button(list,"Back to party",OpenParty);
        Button(list,"Return to the field",Close);
    }
}
