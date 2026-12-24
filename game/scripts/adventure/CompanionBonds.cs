using Godot;
namespace Adventure;
public partial class Expedition
{
    bool CompanionBondSolo=>CompanionBondBook.Enabled&&!duel&&!Online&&!OnlineBusy&&!PartyJoined&&!Guest&&
        !inDojo&&practice==null&&!j.IsTestRun&&life>0;

    int CompanionBondRoost()
    {
        int spirit=j.Companion;
        if(!CompanionBondSolo||!j.CompanionBondKnown(spirit)||j.Realm!=spirit-1||roostLead!=null)return -1;
        for(int i=2*j.Realm;i<2*j.Realm+2;i++)if(Near(RoostSites[i]))return i;
        return -1;
    }
    string BondChoiceLock()=>!CompanionBondSolo||!body.IsOnFloor()||Flying||AirWalking||HasFieldActivity||
        Participating||invader!=null||SkillEditLocked()?"Land and finish combat or activity before changing a bond.":"";

    void TrackCompanionBond()
    {
        int spirit=j.Companion;
        if(!CompanionBondBook.Enabled||spirit==0)return;
        for(int i=2*(spirit-1);i<2*spirit;i++)
            if(!j.FoundRoost(i)){TrackRoost(i);return;}
        if(j.Realm!=spirit-1)
        {
            if(j.CanTravel(spirit-1))SetTownPin("Realm gate · "+Journey.RealmLabel(spirit-1),gatePos);
            return;
        }
        int target=Enumerable.Range(2*j.Realm,2).OrderBy(i=>RoostSites[i].DistanceSquaredTo(body.Position)).First();
        SetTownPin(CompanionName(spirit)+" · Bond",RoostSites[target]);
    }
    bool TryOpenCompanionBond()
    {
        int site=CompanionBondRoost();if(site<0)return false;
        OpenCompanionBond(site);return true;
    }
    void OpenCompanionBond(int site)
    {
        if(CompanionBondRoost()!=site){Close();return;}
        int spirit=j.Companion;bool selected=j.CompanionBondRemembered(spirit);
        var list=LedgerShell("CompanionBond",CompanionName(spirit)+"   /   Familiar bond",
            "Both of this spirit's roosts are discovered. Choose how its existing Familiar passive responds.",out _);
        var classic=LedgerCard(list,!selected?"YOUR CHOICE":"CLASSIC FAMILIAR","89dfd4",Motif.Wing,"ClassicBondCard");
        LedgerText(classic,CompanionBondBook.Effect(0),16,"d8e4ee");
        var bond=LedgerCard(list,selected?"YOUR CHOICE":CompanionBondBook.Name(spirit).ToUpperInvariant(),"f4c574",Motif.Star,"SpiritBondCard");
        LedgerText(bond,CompanionBondBook.Effect(spirit),16,"d8e4ee");
        string locked=BondChoiceLock();
        void Option(VBoxContainer card,bool choice,string label)
        {
            Button(card,label,()=>{
                if(CompanionBondRoost()!=site||BondChoiceLock().Length>0||!j.ChooseCompanionBond(spirit,choice))
                {Close();return;}
                // Never reset the existing passive tracker or equip another
                // talent/companion. Only save this explicit reversible choice.
                SaveJourney();OpenCompanionBond(site);
            });
            var button=card.GetChild<Button>(-1);button.Name=choice?"CompanionBondUse":"CompanionBondClassic";
            button.Disabled=selected==choice||locked.Length>0;
        }
        Option(classic,false,"Keep classic Familiar");Option(bond,true,"Choose this spirit bond");
        LedgerText(list,"One optional Familiar slot only · F1 equips it separately. Bonded solo hits share the existing 5 s cooldown. Classic stays available and is used elsewhere.",15,"b9c9dc");
        if(locked.Length>0)LedgerText(list,locked,15,"f4c574");
        Button(list,"Inspect Familiar   /   F1",()=>OpenSkills(false,selectedPassive:Talent.Companion));
        Button(list,"Return to field",Close);
    }

    // Optional test-only observer; erased entirely when not implemented.
    partial void ObserveCompanionBondForQa(ReleaseHit hit,Journey.ArtPerk perk,bool before);
    void ConfirmedCompanionBond(int id,float distance)
    {
        if(!CompanionBondSolo||j.ActiveCompanionBond==0)return;
        var hit=new ReleaseHit(id,flow.Step,InFlight,false,false,distance,ward>0);
        var witness=new BondContact(true,dash>AttackBeat.KeyTolerance,ward<1f,life<MaxLife-.05f);
        var perk=passive.Trigger(j,time,hit,true,allowBond:true,bond:witness);
        ObserveCompanionBondForQa(hit,perk,true);
        if(perk==default)return;
        GrantPerk(perk);
        ObserveCompanionBondForQa(hit,perk,false);
        hud.TrainingHint=CompanionBondBook.Name(j.ActiveCompanionBond)+"  ·  "+perk.Describe(j.Route);
        trainingHintUntil=time+1.8f;
    }
}
