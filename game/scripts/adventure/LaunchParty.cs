using Godot;

namespace Adventure;

public partial class Expedition
{
    // Grant a short, single-use request only after the host has accepted a
    // strike, or sent a launcher whose guard/dodge is resolved by the guest.
    sealed partial class PartyMember
    {
        public Foe? LaunchTarget;
        public bool LaunchAttacker;
        public float LaunchExpiry;
    }

    void OfferPartyLaunch(Foe f,long id,bool attacking)
    {
        if(exchange!=null || !PartyMembers.TryGetValue(id,out var m))return;
        m.LaunchTarget=f;
        m.LaunchAttacker=attacking;
        m.LaunchExpiry=time+.55f;
    }

    void RequestLaunch(Foe f,bool attacking) =>
        RpcId(1,nameof(ConfirmLaunch),j.Realm,f.WorldId,attacking);

    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void ConfirmLaunch(int realm,int key,bool attacking)
    {
        long id=Multiplayer.GetRemoteSenderId();
        if(!OnlineHost || realm!=j.Realm || !PartyMembers.TryGetValue(id,out var m) ||
            m.Hp<=0 || attacking && m.Form==0 || m.LaunchTarget is not {} f ||
            !foes.Contains(f) || m.LaunchAttacker!=attacking || f.WorldId!=key || time>m.LaunchExpiry)return;
        m.LaunchTarget=null;
        StartExchange(f,id,m.Position,attacking);
    }

    void ShareExchange(Exchange e)
    {
        foreach(long peer in PartyMembers.Keys)
            if(peer!=1)RpcId(peer,nameof(ShowExchange),j.Realm,e.Enemy.WorldId,e.Participant,
                e.PlayerAttacks,e.Striker,e.Victim,e.Finish,e.Path.Top,e.Path.Landing);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void ShowExchange(int realm,int key,long participant,bool attacking,Vector3 start,
        Vector3 victim,Vector3 finish,float top,float landing)
    {
        if(!Guest || realm!=j.Realm || Multiplayer.GetRemoteSenderId()!=1 ||
            !PartyMembers.ContainsKey(participant) || !ValidPartyPos(start) || !ValidPartyPos(victim) ||
            !ValidPartyPos(finish) || !float.IsFinite(top) || !float.IsFinite(landing) ||
            top>TraversalCeiling || landing<0 || landing>top ||
            foes.Find(x=>x.WorldId==key && x.Heavyweight && x.Hp>0) is not {} f)return;
        if(exchange!=null)EndExchange(true,announce:false);
        BeginExchange(new(f,participant,attacking,time,start,victim,finish,new(top,landing)));
    }

    void ShareInterrupt(Exchange e)
    {
        if(Guest && e.Participant==LocalId)
            RpcId(1,nameof(EscapeExchange),j.Realm,e.Enemy.WorldId);
        if(OnlineHost)
            foreach(long peer in PartyMembers.Keys)
                if(peer!=1)RpcId(peer,nameof(StopExchange),j.Realm,e.Enemy.WorldId);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void EscapeExchange(int realm,int key)
    {
        if(OnlineHost && realm==j.Realm && exchange is {} e && e.Enemy.WorldId==key &&
            e.Participant==Multiplayer.GetRemoteSenderId())EndExchange(true);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void StopExchange(int realm,int key)
    {
        if(Guest && realm==j.Realm && Multiplayer.GetRemoteSenderId()==1 &&
            exchange?.Enemy.WorldId==key)EndExchange(true,announce:false);
    }
}
