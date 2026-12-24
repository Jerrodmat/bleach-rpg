using Godot;

namespace Adventure;

public partial class Expedition
{
    const string BorrowedSecondTitle="Borrowed Second";
    static readonly Vector3 JunRoad=new(4.5f,0,13.5f);
    bool BorrowedSecondLive=>OS.GetCmdlineUserArgs().Contains("borrowed-second")&&j.BorrowedSecondEligible&&
        !duel&&!Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1&&!Guest&&!inDojo&&life>0;
    bool BorrowedSecondField=>BorrowedSecondLive&&j.Realm==1&&!HasFieldActivity&&!Participating&&invader==null&&
        !j.LocalRift&&!RaidActive&&!WarActive&&!ContractActive&&!InsideRaid(body.Position)&&!InDanger(body.Position);
    bool BorrowedSecondQuiet=>BorrowedSecondField&&!Released&&!Flying&&!AirWalking&&body.IsOnFloor()&&CanReadHere;

    string BorrowedSecondGoal()=>j.BorrowedSecond switch
    {
        BorrowedSecondStage.Recognized=>"Jun wears the silver watch seal on his uniform. The watch log records your borrowed second.",
        BorrowedSecondStage.Proven=>"Return to Jun on Seireitei’s south road. Let your release end and leave combat.",
        BorrowedSecondStage.Accepted when !j.BorrowedSecondWatchReady=>"M · Carry your mastered Station Watch.",
        BorrowedSecondStage.Accepted=>"Seireitei ordinary hostile · Use two core arts, then land the third grounded LMB hit while both arts are still cooling. A counter, airborne finisher or only one cooling art will not count.",
        _ when !j.BorrowedSecondWatchReady=>"M · Master Station Watch (5 qualifying live finishers), then carry it. Speak with Jun on Seireitei’s south road.",
        _=>"Speak with Jun, the watch captain walking Seireitei’s south road."
    };

    void OfferBorrowedSecond(VBoxContainer list,int road)
    {
        if(road!=0||j.Realm!=1||!BorrowedSecondLive)return;
        // Reuse the established moving-resident door, and its pause while
        // the relevant talk is open. Do not consume normal street-story E.
        PauseNameResident(road);
        Button(list,j.BorrowedSecond==BorrowedSecondStage.Recognized?"Remember · "+BorrowedSecondTitle:
            "Optional Fullbringer mentorship · "+BorrowedSecondTitle,OpenBorrowedSecondMentor);
    }

    void OpenBorrowedSecondMentor()
    {
        bool Here()=>BorrowedSecondQuiet&&NearbyResident()==0;
        if(!Here()){Close();Notify("Find Jun on foot, outside combat.");return;}
        var state=j.BorrowedSecond;
        string line=state switch
        {
            BorrowedSecondStage.Recognized=>"“See this seal? It is the spare hour you found. When someone asks how our watch keeps going, I tell them about the Fullbringer who made time for the next strike.”",
            BorrowedSecondStage.Proven=>"“Two arts already spent, then your watch turned both hands back on one real strike. That is not just power; that is judgment. Let me record the moment in the watch log.”",
            BorrowedSecondStage.Accepted=>"“Again: don't just swing with a watch in your pocket. Spend both arts, then earn the time back with the third grounded hit before they're ready.”",
            _=>"“The southern watch lost a bell between two blows. Your Station Watch can shorten an art's wait. Show me you can turn back two spent arts at once, when a patrol really needs it.”"
        };
        var list=Menu(BorrowedSecondTitle+" / Jun",line+"\n\n"+BorrowedSecondGoal()+
            "\n\nHonorary recognition only. No new power, experience, coins or gear.");
        PauseNameResident(0);
        if(state==BorrowedSecondStage.Offered&&j.BorrowedSecondWatchReady)
            Button(list,"Accept Jun’s field commission",()=>{
                if(!Here()||!j.BeginBorrowedSecond()){Close();return;}
                SaveJourney();Close();Notify("Borrowed Second · Spend two arts; land a ground finisher.");
            });
        else if(state==BorrowedSecondStage.Proven)
            Button(list,"Record the borrowed second",()=>{
                if(!Here()||!j.RecognizeBorrowedSecond()){Close();return;}
                RefreshBorrowedSecondBadge();SaveJourney();OpenBorrowedSecondMentor();
            });
        else if(state!=BorrowedSecondStage.Recognized&&!j.BorrowedSecondWatchReady)
            Button(list,"Station Watch · M",OpenFullbring);
        Button(list,"Leave",Close);
    }

    // Receives measured actual cooldown changes AFTER the existing effect.
    // No synthetic time, rewind or damage is authored in this feature.
    void WitnessBorrowedSecond(Foe victim,bool confirmedGroundFinisher,int slot,float rewind,int shortened)
    {
        if(!BorrowedSecondField||victim==practice||victim==bladeShadow||victim.Heavyweight||victim.FieldGuard||
            victim.ContractKind>=0||victim.WorldId is <1 or >6||Friendly(victim))return;
        if(!j.ProveBorrowedSecond(confirmedGroundFinisher,slot,rewind,shortened))return;
        SaveJourney();Notify("Borrowed Second · Two arts rewound. Report to Jun.");
    }

    void RefreshBorrowedSecondBadge()
    {
        if(!BorrowedSecondLive||j.Realm!=1||j.BorrowedSecond!=BorrowedSecondStage.Recognized||walkers.Count==0)return;
        var mount=walkers[0].Model.Rig.UpperBodyPivot;
        if(mount.GetNodeOrNull<Node3D>("BorrowedSecondSeal")!=null)return;
        var seal=new Node3D{Name="BorrowedSecondSeal",Position=new(-.22f,.25f,-.25f),RotationDegrees=new(90,0,0)};
        mount.AddChild(seal);
        var silver=new StandardMaterial3D{AlbedoColor=new Color("c9dae8"),Metallic=.75f,Roughness=.38f};
        var rim=new TorusMesh{InnerRadius=.073f,OuterRadius=.085f,Rings=28,RingSegments=8};
        seal.AddChild(new MeshInstance3D{Mesh=rim,MaterialOverride=silver});
        foreach(float angle in new[]{0f,58f})
            seal.AddChild(new MeshInstance3D{Mesh=new BoxMesh{Size=new(.012f,.014f,.065f)},Position=Vector3.Forward*.022f,
                RotationDegrees=new(0,angle,0),MaterialOverride=silver});
    }

    void AddBorrowedSecondJournal(VBoxContainer list)
    {
        if(!BorrowedSecondLive)return;
        Button(list,$"Fullbringer · {BorrowedSecondTitle} · {j.BorrowedSecond}",()=>{
            var page=Menu(BorrowedSecondTitle,BorrowedSecondGoal()+
                "\n\nOptional field mentorship. Your keepsake powers, XP, coins and existing advancement remain unchanged.");
            if(j.BorrowedSecond!=BorrowedSecondStage.Recognized)
                Button(page,j.Realm==1?"Mark Jun’s south road":"Mark the realm gate · Seireitei",()=>{
                    SetTownPin(j.Realm==1?"Jun · walks the south road":"Realm gate · Seireitei",j.Realm==1?JunRoad:gatePos);
                });
            Button(page,"Back to Journey",JourneyOverview);
        });
    }
}
