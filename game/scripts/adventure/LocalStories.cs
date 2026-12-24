using Godot;

namespace Adventure;

public partial class Expedition
{
    // Derive the next lead from the save. A map pin can be replaced or lost on travel.
    void AddLocalStory(VBoxContainer journal)
    {
        if (j.OpeningActive || duel || !j.Awakened) return;
        int realm=j.Realm;
        AddArrowStory(journal);
        var trail=RealmVisits.For(realm);
        Destination Stop(int i) => new(trail[i].Name,trail[i].Point);
        void Offer(string title,string lead,Destination place)
        {
            Button(journal,"Local story   ·   "+title,() => {
                string ride=PassageStop() is {} stop ? "\n\nFree ride from the realm gate   ·   "+stop.Name : "";
                var page=Menu(title,lead+"\n\n"+place.Name+"   ·   Hold Q to follow a pinned location."+ride);
                OfferPassage(page);
                Button(page,"Pin "+place.Name,() => {
                    if (realm==j.Realm) SetTownPin(place.Name,place.Point);
                    else Close();
                });
                Button(page,"Back to Journey",JourneyOverview);
            });
        }
        if (realm==0)
        {
            if(j.KarakuraTrailAvailable&&!j.BossReady)
                Button(journal,$"Local story   ·   Route 7   /   {(int)j.NextBusSite} of 4",OpenTownGuide);
            if (j.SevenLit) Offer("One more pitch   /   7","The scoreboard still shows her number. Visit the glove to hear their cheer again.",PitchBench);
            else if (j.TownVisits==3) Offer("One more pitch","Three stamps. One seat in the stands. Find the glove behind the mound.",PitchBench);
            else
            {
                int i=Enumerable.Range(0,StampSites.Length).First(k=>!j.VisitedTownSite(k));
                Offer($"One more pitch   /   {j.TownVisits} of 3","A red thread links a wish, a drum and a baseball. Collect the stamps in any order.",StampSites[i]);
            }
            return;
        }
        if (realm is not (1 or 2)) return;
        int step=j.RealmVisitStep(realm);
        if (step<3)
        {
            string answer=j.TrailAvailable && !j.BossReady ? " The western clue and all three memories will call "+j.BossName+"." : "";
            Offer($"{j.TrailTitle}   /   {step} of 3",j.TrailLead+"."+answer,Stop(step));
            return;
        }
        var (lead,place)=realm==1 ? j.Dispatch switch
        {
            DispatchCase.Unread => ("Two orders arrived. Only one came from the courier. Check the dispatch box.",Stop(0)),
            DispatchCase.Copied => ("Compare the charcoal rubbings with the pattern on the watch uniforms.",DyeRack),
            DispatchCase.Forgery => ("Decide who should see the false order.",Stop(2)),
            DispatchCase.Posted => ("You posted the proof. Look for the relief watch beneath three gold diamonds.",Stop(2)),
            _ => ("You kept the evidence quiet. Ask the courier what she learned.",Stop(2))
        } : j.Scouts switch
        {
            ScoutPack.Missing => ("The song has faded. Something else is calling from the quartz.",Stop(0)),
            ScoutPack.Tracked => ("Lead the scouts through the falling sand under the ribs.",Stop(1)),
            ScoutPack.Sheltered => ("The pack waits in the last shadow. The hunter is still close.",new Destination("Third rib shadow",LastShadow)),
            ScoutPack.Decoy => ("Your decoy worked. Follow the blue cairns to the scouts.",MoonTrail),
            _ => ("You stood with the pack. Follow the white fangs to the scouts.",MoonTrail)
        };
        Offer(AftermathTitle,lead,place);
    }
}
