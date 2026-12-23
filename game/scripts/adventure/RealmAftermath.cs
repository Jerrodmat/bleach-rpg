using Godot;

namespace Adventure;

public partial class Expedition
{
    static readonly Destination DyeRack = new("Rukongai Dye Wharf · cloth rack",new(35,0,-229));
    static readonly Destination MoonTrail = new("Moonwell · scout marks",new(90,0,29));
    static readonly Vector3 LastShadow = ShadowPoint(RibShadows.Count-1,-1);
    string AftermathTitle => j.Realm==1 ? "The wrong seal" : "Shelter in the ribs";
    bool CanExploreAftermath() => j.HasRealmAftermath && !duel && !Participating &&
        !ContractActive && invader==null && TownActivityLock(reading:true).Length==0;
    bool ExtraTrailSite() => (j.Realm==1 && j.Dispatch!=DispatchCase.Unread && Near(DyeRack.Point) ||
        j.Realm==2 && j.Scouts==ScoutPack.Sheltered && Near(LastShadow) ||
        j.Realm==2 && j.Scouts is (ScoutPack.Defended or ScoutPack.Decoy) &&
        (Near(LastShadow) || Near(MoonTrail.Point))) && CanExploreAftermath();

    void OfferAftermath(VBoxContainer list,int realm,int site) =>
        Button(list,"Optional   ·   "+AftermathTitle,()=>ExploreAftermath(realm,site));

    void ExploreAftermath(int realm,int site,string hint="")
    {
        bool Here() => j.Realm==realm && CanExploreAftermath() && (site==3 ? ExtraTrailSite() : NearVisit()==site);
        if (!Here()) { Close(); return; }
        var trail = RealmVisits.For(realm);
        VBoxContainer Page(string text) => Menu(AftermathTitle,hint.Length==0 ? text : hint+"\n\n"+text);
        void Pin(VBoxContainer menu,Destination target) => Button(menu,"Pin "+target.Name,()=>{
            if (Here()) SetTownPin(target.Name,target.Point);
            else Close();
        });
        void Lead(VBoxContainer menu,int index) => Pin(menu,new(trail[index].Name,trail[index].Point));
        void Act(VBoxContainer menu,string label,Func<bool> change) => Button(menu,label,()=>{
            if (!Here() || !change()) { Close(); return; }
            SaveJourney();
            BuildRealmAftermath();
            ExploreAftermath(realm,site);
        });
        VBoxContainer list;
        if (realm==1)
        {
            switch (j.Dispatch)
            {
                case DispatchCase.Unread:
                    list=Page("A second order calls every guard off the north road. The courier swears she never sent it. Look beneath the dispatch box in the Division courtyard.");
                    if (site==0) Act(list,"Rub charcoal across both impressions",()=>j.TraceOrder(DispatchCase.Copied));
                    else Lead(list,0);
                    break;
                case DispatchCase.Copied when site!=3:
                    list=Page("The charcoal lifts three diamonds from the relief order, but a single disc from the withdrawal. Kinu dyes watch uniforms with the same stamp. Compare them at the cloth rack behind her.");
                    Pin(list,DyeRack);
                    break;
                case DispatchCase.Copied:
                    list=Page("Kinu lifts the hem. Three diamonds repeat across each bolt. The relief order shows three diamonds. A single round mark seals the order to abandon the road. Which order is forged?");
                    Button(list,"The relief order   ·   three diamonds",()=>
                        ExploreAftermath(realm,site,"Kinu folds the hem against your rubbing. The three diamonds line up exactly. That seal is genuine."));
                    Act(list,"The withdrawal   ·   one disc",()=>j.TraceOrder(DispatchCase.Forgery));
                    break;
                case DispatchCase.Forgery:
                    list=Page("The dye on the false withdrawal is still wet. At the north gate you can post the proof and bring in relief guards, or warn the watch quietly so the couriers can trace the forger."+
                        PassageChoiceReward(Journey.PassageFor(DispatchCase.Posted),Journey.PassageFor(DispatchCase.Confidential)));
                    if (site!=2) Lead(list,2);
                    else
                    {
                        Act(list,"Post the forgery   ·   call the relief watch",()=>j.TraceOrder(DispatchCase.Posted));
                        Act(list,"Warn the courier in private   ·   keep watch",()=>j.TraceOrder(DispatchCase.Confidential));
                    }
                    break;
                default:
                    bool publicNotice=j.Dispatch==DispatchCase.Posted;
                    list=Page(publicNotice ?
                        "The relief captain has hung three gold diamonds over the north road. “Nobody left their post this time. Take the main road back to the courtyard. We’ll keep it clear.”" :
                        "A courier in indigo lowers her voice. “We traced the seal to a stolen coin. Use the approach by the hill. My runners will meet you there.”");
                    if (site!=2) Lead(list,2);
                    else Lead(list,publicNotice?0:1);
                    break;
            }
        }
        else
        {
            switch (j.Scouts)
            {
                case ScoutPack.Missing:
                    list=Page("The rain has uncovered a line of tiny tracks at Quartz Hollow. A larger print cuts through them. One scout calls for the scattered pack.");
                    if (site==0) Act(list,"Scatter wet sand into the hunter’s call",()=>j.GuidePack(ScoutPack.Tracked));
                    else Lead(list,0);
                    break;
                case ScoutPack.Tracked:
                    list=Page("Where the hunter draws breath the grains rise. Where sand falls the scouts can hide. Start at Leviathan Ribs and walk through three falling showers. Hold Q to read the wind.");
                    if (site!=1) Lead(list,1);
                    else Button(list,"Lead the scouts south through the shadows",()=>{
                        bool ready=Here();
                        Close();
                        if (!ready) return;
                        shadowRow=0;
                        yaw=Mathf.Pi;
                        pitch=.32f;
                        Notify("Walk into the falling sand   ·   Q to read the shadows");
                    });
                    break;
                case ScoutPack.Sheltered:
                    list=Page("The pack huddles in the third shadow. The hunter sniffs at the ridge. Throw a singing shard to draw it away, or face it and raise the pack’s cry as one."+
                        PassageChoiceReward(Journey.PassageFor(ScoutPack.Decoy),Journey.PassageFor(ScoutPack.Defended)));
                    if (site!=3) Pin(list,new("Third rib shadow",LastShadow));
                    else
                    {
                        Act(list,"Throw the shard beyond the ridge",()=>j.GuidePack(ScoutPack.Decoy));
                        Act(list,"Stand with the pack and roar",()=>j.GuidePack(ScoutPack.Defended));
                    }
                    break;
                default:
                    list=Page(j.Scouts==ScoutPack.Decoy ?
                        "“It chased the echo all night,” the scout laughs. “Every one of us made it to Moonwell. Follow the little blue cairns to the water.”" :
                        "“We sounded like a hundred hunters. It tucked its tail and ran.” The scout points to twin white fangs marking each safe step into Moonwell.");
                    if (Near(MoonTrail.Point)) Lead(list,1);
                    else Pin(list,MoonTrail);
                    break;
            }
        }
        OfferPassage(list);
        Button(list,"Leave",Close);
    }
}
