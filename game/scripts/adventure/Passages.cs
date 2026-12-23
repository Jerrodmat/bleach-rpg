using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    Destination? PassageStop()
    {
        if (duel || Online || PartyJoined || OnlineBusy) return null;
        return PassageDestination(j.LocalPassage);
    }

    static Destination? PassageDestination(Passage passage) => passage switch
    {
            Passage.Ballpark => new("Team bus   /   Left field",PitchBench.Point),
            Passage.NorthGate => new("Relief watch   /   North gate",RealmVisits.For(1)[2].Point),
            Passage.Approach => new("Courier   /   Sōkyoku approach",RealmVisits.For(1)[1].Point),
            Passage.Moonwell => new("Echo cairns   /   Moonwell",MoonTrail.Point),
            Passage.Ribs => new("Scout escort   /   Leviathan Ribs",RealmVisits.For(2)[1].Point),
            _ => null
    };

    // These aftermath sites, unlike the ballpark, have two irreversible
    // destination choices. Preview their actual existing reward before choice.
    string PassageChoiceReward(Passage first,Passage second)
    {
        string availability=j.Cleared>j.Realm?"Available now":"Available after defeating "+j.BossName;
        return "\n\nYour choice is permanent. "+availability+" in solo play: a free return ride between the realm gate and one destination.\n"+
            "First choice: "+PassageDestination(first)?.Name+"\nSecond choice: "+PassageDestination(second)?.Name;
    }

    Destination? AftermathPassageStop()=>j.Realm is 1 or 2?PassageStop():null;

    string PassagePromptSuffix(string normal) => AftermathPassageStop() is {} stop && (Near(gatePos)||Near(stop.Point))
        ? normal+"   /   Free ride" : normal;

    void OfferPassage(VBoxContainer list)
    {
        if (PassageStop() is not {} stop) return;
        bool outbound=Near(gatePos);
        if (!outbound && !Near(stop.Point)) return;
        var destination=outbound ? stop : new Destination("Realm gate",gatePos);
        Button(list,"Free ride   ·   "+destination.Name,()=>{
            Close();
            if (PassageStop()!=stop || !Near(outbound?gatePos:stop.Point)) return;
            if (HasFieldActivity || invader!=null || Participating || Flying)
            {
                Notify("Land and finish your current activity first.");
                return;
            }
            if (TownActivityLock() is { Length: > 0 } reason) { Notify(reason); return; }
            Vector3 landing=destination.Point+Vector3.Back*1.9f;
            world.Stream(landing,Vector3.Zero);
            ResetFlow();
            PlacePartyPlayer(landing);
            CheckTownPin();
            audio.Play(AnimeSfxKind.KidoChime);
            Notify(destination.Name+"   ·   Your friends saved you a seat.");
        });
    }
}
