using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    Destination? PassageStop()
    {
        if (duel || Online || PartyJoined || OnlineBusy) return null;
        return j.LocalPassage switch
        {
            Passage.Ballpark => new("Team bus   /   Left field",PitchBench.Point),
            Passage.NorthGate => new("Relief watch   /   North gate",RealmVisits.For(1)[2].Point),
            Passage.Approach => new("Courier   /   Sōkyoku approach",RealmVisits.For(1)[1].Point),
            Passage.Moonwell => new("Echo cairns   /   Moonwell",MoonTrail.Point),
            Passage.Ribs => new("Scout escort   /   Leviathan Ribs",RealmVisits.For(2)[1].Point),
            _ => null
        };
    }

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
