namespace Adventure;

public partial class Expedition
{
    // Called before Provoke changes how the victim is classified. Neither a
    // friendly hit nor a predicted network hit can ever trigger a role.
    string ApplyOathRole(Foe target,int slot,int dealt,bool linked,float distance,bool warded)
    {
        if(duel||Online||OnlineBusy||Guest||PartyJoined||PartyMembers.Count>1||inDojo||
            practice!=null||target==bladeShadow||Friendly(target)||life<=0||
            OathRole.For(j.ActiveTalent) is not {} role)return "";
        var hit=new ReleaseHit(slot,flow.Step,InFlight,false,linked,distance,warded);
        var perk=passive.Trigger(j,time,hit,true,role:new OathRoleContact(dealt,cooldown[role.Target-1]));
        if(perk==default)return "";
        GrantPerk(perk);
        string change=cooldown[role.Target-1]<=0?"ready":$"−{perk.Seconds:0.#} s";
        return $"{Passive.Book[(int)role.Id].Name} · {j.Skill(role.Target)} {change}";
    }
}
