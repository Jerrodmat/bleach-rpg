using Godot;

namespace Adventure;

public partial class Expedition
{
    // An explicit, transient navigation intention; never a save field, never
    // changes Realm, CanTravel, LocalPassage, PlacePartyPlayer or a reward.
    Journey? returnRoutesPinOwner;
    int returnRoutesPinRealm=-1;
    Node3D? returnRoutesRuiBoard;
    RememberedReturnRoute[] RememberedReturnRoutes()=>Enumerable.Range(0,3)
        .Select(j.RememberedRoute).OfType<RememberedReturnRoute>().ToArray();
    bool ReturnRoutesLocal=>ReturnRoutesBook.Enabled&&j.Route!=0&&j.Awakened&&!j.OpeningActive&&!j.IsTestRun&&
        !duel&&!inDojo&&!Online&&!OnlineBusy&&!PartyJoined&&!Guest&&life>0;
    bool ReturnRoutesQuiet=>ReturnRoutesLocal&&!HasFieldActivity&&!Participating&&invader==null&&
        !Flying&&!AirWalking&&body.IsOnFloor()&&TownActivityLock(reading:true).Length==0;

    void ClearReturnRoutesPinIntent(){returnRoutesPinOwner=null;returnRoutesPinRealm=-1;}
    string ReturnRoutesLabel(RememberedReturnRoute route)=>
        route.Choice+"\n"+(PassageDestination(route.Route)?.Name??"")+
        (route.Earned?"   ·   Earned free ride":"   ·   Guardian still blocks this ride");

    // Later real scene: Rui the existing Karakura sign painter now carries
    // small original branch-coded route notices after the other realms'
    // choices are earned. No new collider, NPC identity, or AI authority.
    void BuildReturnRoutesRuiBoard()
    {
        emptyCup=null;
        returnRoutesRuiBoard=null;
        if(returnRoutesPinOwner!=j)ClearReturnRoutesPinIntent();
        if(!ReturnRoutesLocal||j.Realm!=0||walkers.Count<2)return;
        var routes=RememberedReturnRoutes().Where(r=>r.Realm!=0&&r.Earned).ToArray();
        if(routes.Length==0)return;
        var board=new Node3D{Name="RuiRememberedRouteNotices",Position=new(.17f,.24f,.24f),Rotation=new(.09f,0,-.24f)};
        returnRoutesRuiBoard=board;
        walkers[1].Model.Rig.UpperBodyPivot.AddChild(board);
        void Piece(string name,Vector3 p,Vector3 size,string color,float roll=0)
        {
            board.AddChild(new MeshInstance3D{Name=name,Position=p,Rotation=new(0,0,roll),
                Mesh=new BoxMesh{Size=size},MaterialOverride=new StandardMaterial3D{AlbedoColor=new Color(color),Roughness=.88f},
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
        Piece("RoutePaper",new(0,.005f,0),new(.23f,.02f,.31f),"e6d3ac");
        foreach(var route in routes)
        {
            float z=route.Realm==1?-.065f:.065f;
            switch(route.Route)
            {
                case Passage.NorthGate:
                    for(int n=-1;n<=1;n++)Piece("ReliefDiamond"+(n+1),new(n*.057f,.022f,z),new(.037f,.006f,.037f),"c19d58",Mathf.Pi/4);
                    break;
                case Passage.Approach:
                    Piece("IndigoCourierMark",new(0,.022f,z),new(.16f,.006f,.031f),"404f88");
                    break;
                case Passage.Moonwell:
                    for(int n=-1;n<=1;n++)Piece("EchoCairn"+(n+1),new(n*.049f,.022f,z),new(.039f,.006f,.039f),"5faea9");
                    break;
                case Passage.Ribs:
                    for(int n=-1;n<=1;n+=2)Piece("FangPath"+n,new(n*.039f,.022f,z),new(.017f,.006f,.077f),"fff3d8",n*.25f);
                    break;
            }
        }
    }

    string ReturnRoutesRuiLine()
    {
        var lines=new List<string>{"The crossings did not erase your work. I painted the routes that the watchers and scouts promised you."};
        if(j.RememberedRoute(1) is {Earned:true} society)
            lines.Add(society.Route==Passage.NorthGate?
                "Three gold diamonds mark the relief watch at the north gate. The guards stayed at their posts.":
                "I kept the indigo courier's mark small. She took the quiet approach so her runners could follow the false seal.");
        if(j.RememberedRoute(2) is {Earned:true} hueco)
            lines.Add(hueco.Route==Passage.Moonwell?
                "The scout sent a rubbing of three echo cairns. Their singing decoy kept the pack out of the hunter's reach.":
                "Two white fangs mark the ribs. The pack stood together and opened a road.");
        if(lines.Count==1)lines.Add("The letters tell me which road will be open, but no ride is promised while its guardian stands.");
        lines.Add("Choose a remembered route. I'll mark the actual crossing, then the existing local departure gate when you arrive. You still choose and take each ride yourself.");
        return string.Join("\n\n",lines);
    }

    void OfferReturnRoutesResident(VBoxContainer list,int road)
    {
        if(road==0)OfferEmptyCup(list);
        if(!ReturnRoutesQuiet||j.Realm!=0||road!=1||RememberedReturnRoutes().All(r=>r.Realm==0))return;
        Button(list,"Remembered roads · Rui's route notices",()=>{
            if(!ReturnRoutesQuiet||j.Realm!=0||NearbyResident()!=1){Close();return;}
            OpenReturnRoutes(true);
        });
        list.GetChild<Button>(-1).Name="ReturnRoutesRuiOffer";
    }
    void OfferReturnRoutesGate(VBoxContainer list)
    {
        if(!ReturnRoutesLocal||RememberedReturnRoutes().Length==0)return;
        Button(list,"Read remembered return routes",()=>OpenReturnRoutes(false));
        list.GetChild<Button>(-1).Name="ReturnRoutesGateOffer";
    }
    void ReturnRoutesJournal(VBoxContainer list)
    {
        if(!ReturnRoutesLocal)return;
        var routes=RememberedReturnRoutes();if(routes.Length==0)return;
        var card=LedgerCard(list,"REMEMBERED ROADS","89dfd4",Motif.Bell,"ReturnRoutesJournalCard");
        foreach(var route in routes)
            LedgerText(card,route.RealmName+" · "+ReturnRoutesLabel(route),15,route.Earned?"d8e4ee":"b8c0d2");
        if(returnRoutesPinOwner==j&&returnRoutesPinRealm>=0)
            LedgerText(card,"Across the gate · "+Journey.RealmLabel(returnRoutesPinRealm),15,"89dfd4");
        Button(card,"Open the return-route ledger",()=>OpenReturnRoutes(false));
        card.GetChild<Button>(-1).Name="ReturnRoutesJournalOpen";
    }
    void OpenReturnRoutes(bool rui)
    {
        if(!ReturnRoutesLocal||rui&&(!ReturnRoutesQuiet||j.Realm!=0||NearbyResident()!=1)){Close();return;}
        var routes=RememberedReturnRoutes();
        var list=LedgerShell("ReturnRoutesLedger",rui?"RUI   /   REMEMBERED ROADS":"REMEMBERED ROADS   /   SOUL LEDGER",
            rui?ReturnRoutesRuiLine():"These are the roads that your earlier decisions opened. An unfinished guardian still bars any ride marked waiting. This ledger only remembers your existing choices; it never unlocks a passage or travels for you.",out _);
        if(rui)PauseNameResident(1);
        foreach(var route in routes)
        {
            int realm=route.Realm;
            var card=LedgerCard(list,route.RealmName,route.Earned?"89dfd4":"f4c574",Motif.Bell,"ReturnRoutesCard"+realm);
            LedgerText(card,ReturnRoutesLabel(route),16,"d8e4ee").Name="ReturnRoutesChoice"+realm;
            if(!route.Earned)
                LedgerText(card,"Return when that realm's guardian is defeated. No ride has been earned yet.",15,"f4c574");
            else
            {
                Button(card,realm==j.Realm?"Pin departure gate · existing free ride":"Track realm gate · carry this route",()=>TrackReturnRoute(realm,false));
                card.GetChild<Button>(-1).Name="ReturnRoutesTrack"+realm;
                if(realm==j.Realm)
                {
                    Button(card,"Mark the actual route stop on foot",()=>TrackReturnRoute(realm,true));
                    card.GetChild<Button>(-1).Name="ReturnRoutesWalk"+realm;
                }
            }
        }
        Button(list,"Leave",Close);
    }

    void TrackReturnRoute(int realm,bool walk)
    {
        if(!ReturnRoutesQuiet||j.RememberedRoute(realm) is not {Earned:true} route||
            PassageDestination(route.Route) is not {} stop){Close();Notify("Leave combat or finish the guardian before tracking this ride.");return;}
        if(realm==j.Realm)
        {
            // Exact existing local authority is checked again even for a
            // pin; no route is manufactured from the remote read-model.
            if(PassageStop()!=stop){Close();return;}
            ClearReturnRoutesPinIntent();
            SetTownPin(walk?stop:new Destination("Free ride · "+stop.Name,gatePos));return;
        }
        if(walk)return;
        returnRoutesPinOwner=j;returnRoutesPinRealm=realm;
        SetTownPin("Realm gate · "+route.RealmName,gatePos);
    }
    void ReturnRoutesAfterCrossing()
    {
        // Invoked strictly after an actual accepted existing gate travel and
        // Build/Guide reset. Only carry the user's matching pending route.
        // Any unrelated crossing or archive change consumes the intention.
        int realm=returnRoutesPinRealm;
        bool same=returnRoutesPinOwner==j;
        ClearReturnRoutesPinIntent();
        if(!ReturnRoutesLocal||!same||realm!=j.Realm||
            j.RememberedRoute(realm) is not {Earned:true} route||
            PassageDestination(route.Route) is not {} stop||PassageStop()!=stop)return;
        townPin=new("Free ride · "+stop.Name,gatePos);
        Notify("Remembered route · Follow Q to the existing departure gate");
    }
}
