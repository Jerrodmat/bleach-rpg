namespace Adventure;

internal enum Passage { None, Ballpark, NorthGate, Approach, Moonwell, Ribs }

public sealed partial class Journey
{
    // Saved decisions are the ticket. A rematch never revokes it.
    internal Passage LocalPassage => OpeningActive || !Awakened || Cleared<=Realm ? Passage.None : Realm switch
    {
        0 when SevenLit => Passage.Ballpark,
        1 when HasRealmAftermath && Dispatch==DispatchCase.Posted => Passage.NorthGate,
        1 when HasRealmAftermath && Dispatch==DispatchCase.Confidential => Passage.Approach,
        2 when HasRealmAftermath && Scouts==ScoutPack.Decoy => Passage.Moonwell,
        2 when HasRealmAftermath && Scouts==ScoutPack.Defended => Passage.Ribs,
        _ => Passage.None
    };
}
