namespace Adventure;

public partial class Expedition
{
    bool bannerClashReply;
    int bannerClashWave;

    // Only a real committed, unbroken first Empty Standard thrust in the
    // current explicit solo contract. NOT an elective beam or echo clash.
    bool BannerClashFirst(Foe f)=>!Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1&&
        ContractActive&&f.ContractKind==7&&f.Hp>0&&f.Warning!=null&&f.Windup>0&&
        !f.SecondBeat&&!f.Broken;

    // The first clash paid only the first authored damage share. If it was
    // not won, the still-intact banner gets its original second warning.
    // Success retains the old interrupted exchange; a later ordinary hit
    // or second-beat clash cannot replay this consumed commitment.
    void ResolveBannerClash(Foe f,bool won,bool riposte=false)
    {
        bool reply=bannerClashReply;
        bannerClashReply=false;
        if(!reply||Online||OnlineBusy||PartyJoined||PartyMembers.Count>1||
            !ContractActive||contractSerial!=bannerClashWave||contractRetry||life<=0||
            f.Hp<=0||!foes.Contains(f)||f.ContractKind!=7||f.SecondBeat||f.Broken||
            f.Windup>0||!Engaged(f)||!ClearTownPath(f.A.Pos,body.Position))return;
        if(won)
        {
            // Same old successful clash/riposte. Only the existing banner
            // art reflects that its copied attack was interrupted.
            f.Broken=true;
            f.Banner?.Hide();
            Notify(riposte?"Clash won · Riposte · Echo stopped":"Banner silenced · Echo stopped");
            return;
        }
        StartContractAttack(f,body.Position,true);
        Notify("Banner echo · Dodge the copy");
    }
}
