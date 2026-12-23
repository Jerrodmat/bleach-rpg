namespace Adventure;

internal enum Passage { None, Ballpark, NorthGate, Approach, Moonwell, Ribs }

public sealed partial class Journey
{
    // A saved decision names the destination. The guardian still owns the
    // existing safety gate; viewing either possible reward grants nothing.
    internal static Passage PassageFor(DispatchCase choice) => choice switch
    {
        DispatchCase.Posted=>Passage.NorthGate,DispatchCase.Confidential=>Passage.Approach,_=>Passage.None
    };
    internal static Passage PassageFor(ScoutPack choice) => choice switch
    {
        ScoutPack.Decoy=>Passage.Moonwell,ScoutPack.Defended=>Passage.Ribs,_=>Passage.None
    };
    internal Passage LocalPassage => OpeningActive || !Awakened || Cleared<=Realm ? Passage.None : Realm switch
    {
        0 when SevenLit => Passage.Ballpark,
        1 when HasRealmAftermath => PassageFor(Dispatch),
        2 when HasRealmAftermath => PassageFor(Scouts),
        _ => Passage.None
    };
}
