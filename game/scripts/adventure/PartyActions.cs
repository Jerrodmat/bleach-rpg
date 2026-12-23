using Godot;

namespace Adventure;

public partial class Expedition
{
    Node3D? rallyFlag;
    float rallyUntil;

    void SetPartyReady(bool ready)
    {
        if(!PartyJoined)return;
        if(OnlineHost)BroadcastReady(1,ready);
        else RpcId(1,nameof(RequestReady),ready);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void RequestReady(bool ready)
    {
        if(OnlineHost)BroadcastReady(Multiplayer.GetRemoteSenderId(),ready);
    }

    void BroadcastReady(long id,bool ready)
    {
        if(!ApplyReady(id,ready))return;
        foreach(long peer in companions.Keys)if(peer!=1)RpcId(peer,nameof(MemberReady),id,ready);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void MemberReady(long id,bool ready)
    {
        if(Online&&!OnlineHost&&Multiplayer.GetRemoteSenderId()==1)ApplyReady(id,ready);
    }
    bool ApplyReady(long id,bool ready)
    {
        if(!companions.TryGetValue(id,out var m)||!seats.SetReady(id,ready))return false;
        m.Ready=ready;
        if(InPartyMenu)OpenParty();
        if(PartyReady)Notify("Everyone is ready.");
        return true;
    }

    void SendPartyAid()
    {
        if(!PartyJoined)return;
        if(partyClock<aidAvailable){Notify($"Aid recharges in {Mathf.CeilToInt(aidAvailable-partyClock)} s.");return;}
        var ally=companions.Where(x=>x.Key!=LocalId&&x.Value.Hp>0&&x.Value.Hp<x.Value.MaxHp&&
            body.Position.DistanceTo(x.Value.Position)<=PartyProgress.AidRange)
            .OrderBy(x=>x.Value.Hp/x.Value.MaxHp).FirstOrDefault();
        if(ally.Value==null){Notify("No wounded ally within 12 m.");return;}
        if(OnlineHost)TryAssistance(1,ally.Key);
        else RpcId(1,nameof(RequestPartyAction),ally.Key);
    }

    void SendRally()
    {
        if(!PartyJoined)return;
        if(OnlineHost)TryAssistance(1,0);
        else RpcId(1,nameof(RequestPartyAction),0);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void RequestPartyAction(long target)
    {
        if(OnlineHost)TryAssistance(Multiplayer.GetRemoteSenderId(),target);
    }
    void TryAssistance(long sender,long target)
    {
        if(!companions.TryGetValue(sender,out var from)||from.Hp<=0)return;
        if(target==0){
            if(!seats.TryRally(sender,partyClock))return;
        }
        else if(!companions.TryGetValue(target,out var to)||
            !seats.TryAid(sender,target,from.Position.DistanceTo(to.Position),to.Hp,to.MaxHp,partyClock))return;
        foreach(long peer in companions.Keys)
            if(peer!=1)RpcId(peer,nameof(PartyAction),sender,target,from.Position);
        ShowPartyAction(sender,target,from.Position);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void PartyAction(long sender,long target,Vector3 source)
    {
        if(Online&&!OnlineHost&&Multiplayer.GetRemoteSenderId()==1&&ValidPartyPos(source))ShowPartyAction(sender,target,source);
    }

    void ShowPartyAction(long sender,long target,Vector3 source)
    {
        if(!companions.TryGetValue(sender,out var from))return;
        if(target==0){
            rallyFlag?.QueueFree();
            rallyFlag=new Node3D{Position=Flat(source)};
            partyStage!.AddChild(rallyFlag);
            var gold=new Color("ffcc69");
            var tag=Actor.Label(rallyFlag,"◆  "+from.Name+"   /   Regroup",3.5f,gold);
            tag.VisibilityRangeEnd=150;
            rallyFlag.AddChild(new MeshInstance3D{Mesh=new TorusMesh{InnerRadius=1.1f,OuterRadius=1.22f},
                MaterialOverride=Glow(gold),Position=Vector3.Up*.12f});
            rallyUntil=partyClock+30;
            Notify(from.Name+" marked a rally point for 30 s.");
            return;
        }
        if(!companions.TryGetValue(target,out var to))return;
        if(sender==LocalId)aidAvailable=partyClock+PartyProgress.AidDelay;
        if(target==LocalId)life=Mathf.Min(MaxLife,life+PartyProgress.AidHeal);
        Pulse(to.Position,1.5f,cyan);
        Beam(source,to.Position,cyan,.09f);
        Notify($"{from.Name} aided {to.Name}   ·   up to {PartyProgress.AidHeal} HP");
    }

    void OpenParty()
    {
        if(!Online)return;
        var list=Menu($"Party   /   {companions.Count} of {PartyProgress.Limit}",
            !PartyJoined?"Waiting for the leader’s roster…" :
            $"{j.RealmName}     /     "+(PartyReady?"Everyone is ready.":"Ready up to travel together.")+
            "\nWorld stays live in menus. Your choices save locally.");
        partyPanel=panel;
        partyRoster=new Label{Text=RosterText(),Modulate=new Color("a3ebe1"),
            AutowrapMode=TextServer.AutowrapMode.WordSmart};
        list.AddChild(partyRoster);
        if(PartyJoined){
            bool ready=seats.IsReady(LocalId);
            Button(list,ready?"Ready   ·   Undo":"Ready up",()=>SetPartyReady(!ready));
            Button(list,"Shared story",OpenSharedStory);
            Button(list,"Regroup here   ·   U   /   30 s marker",()=>{Close();SendRally();});
            Button(list,"Aid most wounded ally   ·   Y   /   35 HP within 12 m",()=>{Close();SendPartyAid();});
            if(OnlineHost){
                Button(list,"Invite a friend",OpenInvite);
                if(companions.Count>1)Button(list,"Manage members",ManageParty);
            }
            Button(list,"Return to the field",Close);
        }
        Button(list,OnlineHost?"Disband party":"Leave party",()=>LeaveOnline("Returned to solo play."));
    }

    void ManageParty()
    {
        if(!OnlineHost)return;
        var list=Menu("Manage party","Removing a member returns them to solo play.");
        foreach(var (id,m) in companions){
            if(id==1)continue;
            Button(list,"Remove "+m.Name+"   /   "+Journey.RouteName(m.Form),()=>{
                if(OnlineHost&&companions.ContainsKey(id))Multiplayer.MultiplayerPeer.DisconnectPeer((int)id);
                OpenParty();
            });
        }
        Button(list,"Back",OpenParty);
    }

    string RosterText()=>string.Join("\n",companions.OrderBy(kv=>seats.Number(kv.Key)).Select(kv=>{
        var m=kv.Value;
        return $"{(kv.Key==1?"◆":"◇")}  {m.Name}{(kv.Key==LocalId?" (you)":"")}   ·   {Journey.RouteName(m.Form)} Lv {m.Level}    /    {Mathf.CeilToInt(m.Hp)} HP    ·    {(m.Ready?"Ready":"Waiting")}";
    }));
}
