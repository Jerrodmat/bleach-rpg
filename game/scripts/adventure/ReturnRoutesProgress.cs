namespace Adventure;

// Projection of saved existing route outcomes only. Deliberately no JSON
// fields, reward or travel methods. Actual local passage authority remains
// Journey.LocalPassage/PassageStop and the unchanged real gate interaction.
internal sealed record RememberedReturnRoute(int Realm,Passage Route,bool Earned,string Choice)
{
    internal string RealmName=>Realm switch{0=>"Karakura",1=>"Soul Society",_=>"Hueco Mundo"};
}
internal static class ReturnRoutesBook
{
    internal static bool Enabled;
}

public sealed partial class Journey
{
    internal RememberedReturnRoute? RememberedRoute(int realm)
    {
        if(!ReturnRoutesBook.Enabled||!Awakened||OpeningActive||Route==0||IsTestRun||!CanTravel(realm))return null;
        // Read only the same original predicates. In a remote realm this
        // determines the ledger's *display*, never the authority to ride.
        // A recorded ending whose guardian still stands is not an earned ride.
        Passage route=realm switch
        {
            0 when SevenLit=>Passage.Ballpark,
            1 when RealmVisitStep(1)==3=>PassageFor(Dispatch),
            2 when RealmVisitStep(2)==3=>PassageFor(Scouts),
            _=>Passage.None
        };
        if(route==Passage.None)return null;
        string choice=route switch
        {
            Passage.Ballpark=>"Seven lamps lit · The team remembers",
            Passage.NorthGate=>"Posted the forgery · Relief watch",
            Passage.Approach=>"Warned the courier in private",
            Passage.Moonwell=>"Sang a decoy · Echo cairns",
            Passage.Ribs=>"Stood with the pack · Scout escort",
            _=>""
        };
        return new(realm,route,Cleared>realm,choice);
    }
}
