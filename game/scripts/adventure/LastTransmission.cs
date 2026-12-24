using Godot;
namespace Adventure;

public partial class Expedition
{
    // Existing lots, not new ground: transmitter local (0,+19) on its
    // center paved approach and freight yard local (0,+19) on open apron.
    // Both are outside existing hazards, physical hulls and quest sites.
    static readonly Vector3 TransmissionHill=new(92,0,-145),TransmissionFreight=new(348,0,-17);
    readonly TransmissionListen transmissionListen=new();
    Node3D? transmissionCache;
    Label3D? transmissionLabel;
    bool TransmissionLocal=>LastTransmissionBook.Enabled&&j.LastTransmissionAvailable&&!duel&&!Online&&!OnlineBusy&&
        !PartyJoined&&!Guest&&!inDojo&&practice==null&&life>0;
    bool TransmissionQuiet=>TransmissionLocal&&!HasFieldActivity&&!Participating&&invader==null&&
        !j.LocalRift&&!MovementCombat&&TownActivityLock().Length==0;
    bool TransmissionGround=>body.IsOnFloor()&&!Flying&&!AirWalking;
    Vector3 TransmissionPoint=>LastTransmissionBook.Hill(j.LastTransmission)?TransmissionHill:TransmissionFreight;
    Vector3 TransmissionReceiver=>Center(DistrictLife.All[0].Station);
    bool TransmissionListeningHere=>TransmissionQuiet&&TransmissionGround&&body.Position.DistanceTo(TransmissionReceiver)<2.4f&&
        Flat(body.Velocity).Length()<.45f&&panel==null&&Input.IsKeyPressed(Key.Q);
    bool TransmissionNearCache=>TransmissionLocal&&(LastTransmissionBook.Delivering(j.LastTransmission)||LastTransmissionBook.Open(j.LastTransmission))&&
        Near(TransmissionPoint);
    bool TransmissionCacheHere=>TransmissionNearCache&&TransmissionQuiet&&TransmissionGround;
    void TrackTransmission()
    {
        if(!TransmissionLocal)return;
        if(j.LastTransmission==TransmissionStage.Offered)SetTownPin("Mio · Last transmission",Center(District.Haven));
        else if(LastTransmissionBook.Listening(j.LastTransmission))SetTownPin("Daichi · Hold Q at the receiver",TransmissionReceiver);
        else SetTownPin(LastTransmissionBook.Site(j.LastTransmission),TransmissionPoint);
    }

    void OfferLastTransmission(VBoxContainer list,int realm,int step)
    {
        if(realm!=0||step!=2||!TransmissionLocal)return;
        Button(list,"Optional epilogue · The last transmission",OpenLastTransmission);
        list.GetChild<Button>(-1).Name="LastTransmissionOffer";
    }
    void OpenLastTransmission()
    {
        if(!TransmissionQuiet||!TransmissionGround||NearFieldSite()!=2){Close();return;}
        var current=j.LastTransmission;
        var list=LedgerShell("LastTransmission","Mio   /   A signal for travelers",
            current==TransmissionStage.Offered?
            "Daichi cleared the voices on our old radio. The crew has one spare weatherproof supply chest. Where should we leave it for travelers? Both sites are on existing roads. Your choice is permanent; it never adds another supply charge.":
            $"The crew will serve {LastTransmissionBook.Site(current)}. "+
            (LastTransmissionBook.Open(current)?"The chest is open to you. Refill your usual single supply when empty.":LastTransmissionBook.Listening(current)?
             "Daichi still needs a clear signal. Stand at his receiver, still and grounded; hold Q until the signal is steady.":"The voice is clear. Deliver the charter to the chosen cache with E."),out _);
        if(current==TransmissionStage.Offered)
        {
            void Choose(bool hill,string label,string description)
            {
                var card=LedgerCard(list,label,"89dfd4",Motif.Star,hill?"TransmissionHillCard":"TransmissionFreightCard");
                LedgerText(card,description,16,"d8e4ee");
                Button(card,"Choose "+(hill?"Hilltop":"Freight apron"),()=>{
                    if(!TransmissionQuiet||!TransmissionGround||NearFieldSite()!=2||!j.ChooseTransmission(hill)){Close();return;}
                    transmissionListen.Reset();SaveJourney();TrackTransmission();
                });
                card.GetChild<Button>(-1).Name=hill?"TransmissionHill":"TransmissionFreight";
            }
            Choose(true,"HILLTOP STATION","A refill point on the long northern route near the radio tower.");
            Choose(false,"EAST FREIGHT YARD","A refill point on the far eastern apron, outside the old danger circle.");
        }
        else Button(list,"Track next destination",TrackTransmission);
        Button(list,"Leave",Close);
    }
    void BuildTransmissionCache()
    {
        transmissionListen.Reset();transmissionCache=null;transmissionLabel=null;
        if(!LastTransmissionBook.Enabled||j.Realm!=0||duel)return;
        transmissionCache=new Node3D{Name="LastTransmissionCache",Visible=false};worldActors.AddChild(transmissionCache);
        void Part(Vector3 p,Vector3 size,string color)=>transmissionCache.AddChild(new MeshInstance3D{
            Position=p,Mesh=new BoxMesh{Size=size},MaterialOverride=new StandardMaterial3D{AlbedoColor=new Color(color)},
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        Part(new(0,.25f,0),new(.90f,.5f,.62f),"394c51");
        Part(new(0,.53f,0),new(.97f,.09f,.69f),"91c4b8");
        Part(new(0,.25f,.33f),new(.15f,.22f,.035f),"d9bd7b");
        transmissionLabel=Actor.Label(transmissionCache,"",1.35f,new Color("afffea"));
        transmissionLabel.VisibilityRangeEnd=45;transmissionLabel.VisibilityRangeBegin=1;
        RefreshTransmissionCache();
    }
    void RefreshTransmissionCache()
    {
        if(!IsInstanceValid(transmissionCache))return;
        bool shown=TransmissionLocal&&(LastTransmissionBook.Delivering(j.LastTransmission)||LastTransmissionBook.Open(j.LastTransmission));
        transmissionCache!.Visible=shown&&body.Position.DistanceSquaredTo(TransmissionPoint)<90*90;
        if(!shown)return;
        transmissionCache.Position=TransmissionPoint;
        transmissionLabel!.Text=LastTransmissionBook.Open(j.LastTransmission)?"◆ SUPPLY CACHE":"◇ DELIVER CHARTER";
    }
    void TickTransmission(float dt)
    {
        if(TransmissionLocal&&LastTransmissionBook.Listening(j.LastTransmission))
        {
            if(transmissionListen.Step(dt,TransmissionListeningHere)&&j.HearTransmission())
            {
                transmissionListen.Reset();SaveJourney();TrackTransmission();
                Notify("Signal steady · Deliver the charter at the chosen cache");
            }
        }
        else transmissionListen.Reset();
        RefreshTransmissionCache();
    }
    void TransmissionHud()
    {
        if(!TransmissionLocal||!LastTransmissionBook.Listening(j.LastTransmission)||body.Position.DistanceTo(TransmissionReceiver)>5)return;
        hud.FieldNotice=TransmissionListeningHere?$"Radio signal · Hold Q {transmissionListen.Held:0.0}/{LastTransmissionBook.ListenSeconds:0.0}s":
            "Radio signal · Stand still, grounded at Daichi's receiver and hold Q";
    }
    string TransmissionPrompt()=>!TransmissionNearCache?"":!TransmissionCacheHere?"Cache · Land and finish combat first":
        LastTransmissionBook.Open(j.LastTransmission)?"E Supply cache":"E Deliver the supply charter";
    bool InteractTransmission()
    {
        if(!TransmissionNearCache)return false;
        if(!TransmissionCacheHere){Notify(TransmissionPrompt());return true;}
        bool hill=LastTransmissionBook.Hill(j.LastTransmission);
        if(LastTransmissionBook.Delivering(j.LastTransmission))
        {
            if(j.DeliverTransmission(hill)){SaveJourney();RefreshTransmissionCache();Notify("Supply cache opened · Refill your existing single charge here");}
            return true;
        }
        var list=LedgerShell("TransmissionCache","Supply cache   /   "+LastTransmissionBook.Site(j.LastTransmission),
            j.SupplyPacked?"Your one supply is already packed. This cache never adds or replaces a charge.":
            "Mio’s crew stocks only recipes you already earned. Take one empty-slot refill; it activates as usual at half HP in combat.",out _);
        if(!j.SupplyPacked)
            foreach(int origin in Enumerable.Range(1,5).Where(j.SupplyRecipe))
            {
                int recipe=origin;
                Button(list,"Pack "+FieldSupply.For(recipe).Description,()=>{
                    if(!TransmissionCacheHere||!j.PackTransmissionSupply(hill,recipe)){Close();return;}
                    SaveJourney();Notify("Packed · "+j.PackedSupply.Description);Close();
                });
                list.GetChild<Button>(-1).Name="TransmissionPack"+recipe;
            }
        Button(list,"Leave",Close);return true;
    }
}
