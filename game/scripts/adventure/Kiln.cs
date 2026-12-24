using Godot;

namespace Adventure;

public partial class Expedition
{
    const string KilnTitle="The Kiln’s Second Hand";
    static readonly bool KilnRequested=OS.GetCmdlineUserArgs().Contains("tavi-kiln");

    // ChronicleVistaArt.IvoryVista at cell (3,1), local +Z facing northwest.
    // Stand on the middle apron tile, then fly into the open span between piers.
    static readonly Vector3 KilnGate=new(3*WorldLayout.BlockSize+38,0,WorldLayout.BlockSize+38);
    static readonly Vector3 KilnFront=new Vector3(-1,0,-1).Normalized();
    static readonly Vector3 KilnSlab=KilnGate+KilnFront*8.4f+Vector3.Up*.27f;
    static readonly Vector3 KilnHigh=KilnGate+Vector3.Up*13;
    static readonly Vector3 KilnShop=PostPosition(Settlement.All.Single(s=>s.Origin==5));
    static Vector3 KilnIla(KilnStage stage)=>stage==KilnStage.Workshop?KilnShop+Vector3.Back*8:KilnSlab;

    bool KilnLocal=>KilnRequested&&Form==5&&j.Realm==2&&j.SegundaEtapa&&j.ResurreccionUnlocked&&
        !j.OpeningActive&&!j.IsTestRun&&!j.IsDraftRehearsal&&!duel&&!inDojo&&!Online&&!OnlineBusy&&
        !Guest&&!PartyJoined&&PartyMembers.Count<=1;
    bool KilnLive=>KilnLocal&&j.KilnAvailable;
    bool KilnQuiet=>KilnLive&&life>0&&!HasFieldActivity&&!Participating&&invader==null&&
        TownActivityLock().Length==0&&CanReadHere;
    bool KilnGround=>body.IsOnFloor()&&!InFlight&&!Flying&&!AirWalking;
    bool KilnHover=>Flying&&!Traveling&&Flat(body.Position-KilnHigh).LengthSquared()<=3*3&&
        Mathf.Abs(body.Position.Y-KilnHigh.Y)<=2.5f&&body.GetRealVelocity().LengthSquared()<2.25f&&
        ClearTownPath(body.Position,KilnHigh);

    static Destination KilnGoal(KilnStage stage)=>stage switch
    {
        KilnStage.Impression=>new("Broken Ivory Gate · Apron tile",KilnSlab),
        KilnStage.Foot=>new("Between the piers · Fly to 13 m",KilnHigh),
        KilnStage.Workshop=>new("Ila · Cistern workshop",KilnIla(stage)),
        KilnStage.Beacon=>new("Ila · Ivory beacon",KilnIla(stage)),
        _=>new("Tavi · Pale Cistern",KilnShop)
    };

    void OfferKilnPin(VBoxContainer list)
    {
        if(!KilnLocal||j.Kiln==KilnStage.Invalid)return;
        var owner=j;var page=panel;
        string goal=j.Settled(5)?KilnGoal(j.Kiln).Name:"Reopen the Pale Cistern";
        Button(list,KilnTitle+"   /   Pin "+goal,()=>{
            if(owner==j&&page==panel&&KilnLocal)SetTownPin(KilnGoal(j.Kiln));
        });
    }

    void OfferKiln(VBoxContainer list,Outpost post)
    {
        if(post.Site.Origin!=5||!KilnLive)return;
        var owner=j;var page=panel;
        Button(list,KilnTitle+"   /   Ask Tavi",()=>{
            if(owner!=j||page!=panel)return;
            if(!KilnQuiet||!KilnGround||NearbyPost()!=post){Close();Notify("Land at Tavi’s stall in safety.");return;}
            OpenKiln(post);
        });
    }

    void OpenKiln(Outpost post)
    {
        var stage=j.Kiln;
        string story=stage switch
        {
            KilnStage.Offered=>"“Ila was the first to drink here. She remembered her sister Ena’s name. She still can’t remember her own trade.”\n\n"+
                "Tavi rolls a cup between his palms. “Ena signed every pot with a thumbprint. There’s another mark underneath. Can your second shadow lift it?”\n\n"+
                "Fill the release gauge with live hits. Here on foot, press V for Resurrección, then V again for Segunda Etapa. Speak to Tavi while it lasts.",
            KilnStage.Impression=>"“Two shadows, two hands. See the ridges? Someone pressed a comb into the glaze.”\n\n"+
                "Find the middle tile on the northwest apron of the Broken Ivory Gate, southeast of the Pale Bell. Land and use E. The impression survives the end of your release.",
            KilnStage.Foot=>"“The mark at the gate is the underside of a pot. You need to see the other side.”\n\n"+KilnFlightHint,
            KilnStage.Read=>"“Ila recognized her broken comb. Ena threw the cups and Ila glazed them. She wants to sign her work again.”\n\n"+
                "There’s enough glaze for one firing. Open a workshop across from Tavi and Ila will teach her craft here. Fire a beacon and she’ll tend a waymark for lost travelers at the Broken Ivory Gate. Her new home is permanent.",
            KilnStage.Workshop=>"“An apprentice broke a cup this morning. Ila handed her the pieces and asked her to make a flower. Look across the road.”",
            _=>"“We used to count travelers who never came back. Now we count the little marks they leave on Ila’s beacon.”"
        };
        var list=Menu(KilnTitle+"   /   Tavi",story);
        var owner=j;var page=panel;
        void Commit(KilnStage choice)
        {
            if(owner!=j||page!=panel)return;
            Close();
            if(!KilnQuiet||!KilnGround||NearbyPost()!=post||j.Kiln!=stage)return;
            bool ok=stage==KilnStage.Offered?j.BeginKiln(release):j.FireKiln(choice);
            if(!ok){Notify("Bring both shadows to Tavi in Segunda Etapa.");return;}
            SetTownPin(KilnGoal(j.Kiln));SaveJourney();
        }
        if(stage==KilnStage.Offered&&Released&&release.Segunda)
            Button(list,"Lift the impression in Segunda Etapa",()=>Commit(KilnStage.Impression));
        else if(stage==KilnStage.Read)
        {
            Button(list,"Open Ila’s workshop at the cistern",()=>Commit(KilnStage.Workshop));
            Button(list,"Fire the beacon at the gate",()=>Commit(KilnStage.Beacon));
        }
        else if(stage!=KilnStage.Offered)OfferKilnPin(list);
        Button(list,"Return to the field",Close);
    }

    const string KilnFlightHint="F to fly. Hold Space to rise. Hover between the piers at 13 m, release movement and press E beside the seal. Ctrl lowers you.";
    bool KilnAtSlab=>Near(KilnSlab)&&KilnGround&&ClearTownPath(body.Position,KilnSlab);
    bool KilnAtIla=>kilnIla!=null&&kilnIla.Root.Visible&&Near(kilnIla.Pos)&&
        KilnGround&&ClearTownPath(body.Position,kilnIla.Pos);

    string KilnPrompt()
    {
        if(!KilnLive)return "";
        if(j.Kiln==KilnStage.Impression&&Near(KilnSlab))
            return KilnAtSlab?"E Compare the impression":"Land on the apron tile";
        if(j.Kiln==KilnStage.Foot&&Flat(body.Position-KilnGate).LengthSquared()<15*15)
            return KilnHover?"E Read the reverse seal":"F Fly · Space rise · Hover by the seal at 13 m";
        if(j.Kiln is (KilnStage.Workshop or KilnStage.Beacon)&&KilnAtIla)return "E Speak with Ila";
        return "";
    }

    void ReadKilnGate(string hint="")
    {
        if(!KilnQuiet){Notify("Leave combat and finish the current activity first.");return;}
        var owner=j;var stage=j.Kiln;
        if(stage is KilnStage.Workshop or KilnStage.Beacon)
        {
            if(!KilnAtIla)return;
            var chat=Menu(KilnTitle+"   /   Ila",stage==KilnStage.Workshop?
                "“My first pupil wants to borrow the broken comb. I told her to find a twig and make a mark that’s hers.”":
                "“I used to sign a cup where nobody looked. Now you can see my mark all the way from the road.”");
            Button(chat,"Return to the field",Close);return;
        }
        if(stage==KilnStage.Impression&&KilnAtSlab)
        {
            var list=Menu(KilnTitle+"   /   The underside",
                "Ena’s long thumbprint runs between two narrow strokes. Three lines in all. A stamp on the arch faces the sky.\n\n"+KilnFlightHint);
            var page=panel;
            Button(list,"Press the clay against the tile",()=>{
                if(page!=panel||owner!=j)return;
                Close();
                if(!KilnQuiet||!KilnAtSlab||!j.PressKilnSeal())return;
                SetTownPin(KilnGoal(j.Kiln));SaveJourney();
            });
            Button(list,"Leave",Close);return;
        }
        if(stage!=KilnStage.Foot||!KilnHover){Notify("Hover by the seal at 13 m.");return;}
        var sky=Menu(KilnTitle+"   /   The reverse",hint+
            "Seen from above, the long middle stroke curls into Ena’s thumbprint. Only the two short outer cuts belong to the comb. Which tool left them?");
        var top=panel;
        void Answer(bool broken)
        {
            if(top!=panel||owner!=j)return;
            Close();
            if(!KilnQuiet||j.Kiln!=stage||!KilnHover)return;
            if(!j.ReadKilnSeal(broken)){ReadKilnGate("A whole comb would cut three matching grooves.\n\n");return;}
            SetTownPin(KilnGoal(j.Kiln));SaveJourney();
        }
        Button(sky,"A whole three-tooth comb",()=>Answer(false));
        Button(sky,"A comb missing its middle tooth",()=>Answer(true));
        Button(sky,"Leave",Close);
    }
}
