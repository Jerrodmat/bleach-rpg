using Godot;

namespace Adventure;

public partial class Expedition
{
    sealed partial class PartyMember
    {
        public string Name="";
        public int Form, Route, Level, Cleared, ArtBonus, BasicBonus, Style;
        public int AirBonus, CounterBonus;
        public TrainingSignature TrainingSignature;
        public BossTrophy Trophy;
        public Vector3 Position;
        public float Hp, MaxHp, Facing;
        public bool Ready, Hidden, Guarding, Sprinting, Air;
        public Look Look=Look.Default(0);
        public Actor? Model;
        public Pressure? Spirit;
        public int Attack;
        public PartyReleaseClock ReleaseClock;
        public int Companion;
        public PatrolStanding Standing;
        public TrailSpirit? Follower;
        public (int Realm, bool Relic, float Until)? Discovery;
        public int[] Profile => [Route,Form,Level,Cleared,ArtBonus,BasicBonus,Style,(int)TrainingSignature,AirBonus,CounterBonus,(int)Standing.Side,Standing.Rank,Trophy.Id,Trophy.Rank];
    }

    readonly Dictionary<long,PartyMember> companions=new();
    IReadOnlyDictionary<long,PartyMember> PartyMembers=>companions;
    PartyProgress seats=new();
    readonly Dictionary<long,float> awaitingHello=new();
    bool PartyReady=>seats.AllReady;
    bool PartyJoined=>Online && companions.ContainsKey(Multiplayer.GetUniqueId());
    long LocalId=>Multiplayer.GetUniqueId();
    Node3D? partyStage;
    float partyClock,partySendAt,aidAvailable;
    Node2D? partyStrip;
    Control? partyPanel;
    Label? partyRoster;
    bool InPartyMenu=>partyPanel!=null && panel==partyPanel;
    static readonly Color[] seatTone=[new("ffda91"),new("6df3e3"),new("cca8ff"),new("ffab9a")];

    void OnPartyStarted()
    {
        partyClock=partySendAt=aidAvailable=0;
        partyStage=new Node3D();
        AddChild(partyStage);
        partyStrip=new Node2D();
        hud.AddChild(partyStrip);
        partyStrip.Draw+=DrawParty;
        if(OnlineHost){
            seats.Add(1);
            companions[1]=LocalPartyMember();
        }
        ResetCoop();
        ResetSharedStory();
        if(!OnlineHost) SendProfile();
    }

    void OnPartyEnded()
    {
        partyStage?.QueueFree();partyStage=null;
        if(partyStrip!=null)partyStrip.Draw-=DrawParty;
        partyStrip?.QueueFree();partyStrip=null;
        partyPanel=null;partyRoster=null;
        rallyFlag=null;
        seats=new();
        companions.Clear();
        awaitingHello.Clear();
        ResetSharedStory();
        EndCoop();
    }

    void OnPartyConnected(long id) => awaitingHello[id]=partyClock+15;

    void OnPartyDisconnected(long id)
    {
        awaitingHello.Remove(id);
        if(!companions.ContainsKey(id))return;
        RemoveMember(id);
        // Several peers can drop in one ENet poll. Let their callbacks remove
        // closed connections before broadcasting the updated roster.
        var session=onlinePeer;
        Callable.From(()=>{
            if(!OnlineHost||onlinePeer!=session||companions.ContainsKey(id))return;
            foreach(long peer in companions.Keys)
                if(peer!=1)RpcId(peer,nameof(PartyDeparture),id);
        }).CallDeferred();
    }

    void RemoveMember(long id)
    {
        if(!seats.Remove(id)||!companions.Remove(id,out var member))return;
        member.Model?.Root.QueueFree();
        member.Follower?.Root.QueueFree();
        CoopDisconnect(id);
        Notify(member.Name+" left the party.");
        if(InPartyMenu)OpenParty();
    }

    [Rpc(MultiplayerApi.RpcMode.Authority,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void PartyDeparture(long id)
    {
        if(Online&&!OnlineHost&&Multiplayer.GetRemoteSenderId()==1)RemoveMember(id);
    }

    PartyMember LocalPartyMember()=>new(){
        Position=body.Position,Hp=life,MaxHp=MaxLife,Name=wardrobe.Name,Form=Form,Route=j.Route,
        Level=j.CombatLevel,Cleared=j.Cleared,Style=swordStyle,Look=CurrentLook,Standing=j.PatrolIdentity,
        TrainingSignature=j.ActiveSignature,Trophy=j.Trophy,AirBonus=j.Stats.Bonus(Discipline.Hoho),CounterBonus=j.Stats.Bonus(Discipline.Hakuda),
        ArtBonus=j.Stats.Bonus(Discipline.Arts),BasicBonus=j.Stats.Bonus(Discipline.Zanjutsu)
    };

    void SendProfile()
    {
        var m=LocalPartyMember();
        RpcId(1,nameof(RequestPartyEntry),j.Realm,m.Name,m.Profile,m.Look.Pack(),m.Hp,m.MaxHp);
    }

    static bool ValidProfile(int[] p)=>p is {Length:14} && p[0]>=0 && p[0]<=Journey.RouteCount &&
        new BossTrophy(p[12],p[13]).Valid && (p[12]==0 || p[1]>0) &&
        p[10] is >=0 and <=2 && p[11] is >=0 and <=3 && (p[10]==0?p[11]==0:p[1]>0) &&
        (p[1]==0||p[1]==p[0]) && p[2] is >=1 and <=100 && p[3] is >=0 and <=3 &&
        Kendo.Valid(p[6]) && p[7]>=0 && p[7]<=(p[2]<22?0:p[2]<60?4:8) &&
        new[]{p[4],p[5],p[8],p[9]}.All(b=>b>=0 && b<=CoopStrikeProgress.BonusLimit(p[2]));

    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void RequestPartyEntry(int realm,string name,int[] p,byte[] appearance,float hp,float maximum)
    {
        if(!OnlineHost)return;
        long id=Multiplayer.GetRemoteSenderId();
        bool joining=!companions.ContainsKey(id);
        if(joining&&!awaitingHello.Remove(id))return;
        if(joining&&ContractActive){
            RpcId(id,nameof(RejectParty),"The leader is in a contract. Join between hunts.");
            return;
        }
        // Older profile updates can arrive while the party crosses a gate.
        if(!joining&&realm!=j.Realm)return;
        if(realm!=j.Realm||!ValidProfile(p)||!ValidHp(hp,maximum)||name.Length>16||
            appearance.Length is <11 or >13 || (joining&&!seats.Add(id))){
            RpcId(id,nameof(RejectParty),realm!=j.Realm?"Meet the leader in "+j.RealmName+".":"Party entry unavailable.");
            return;
        }
        if(joining){
            foreach(var (other,m) in companions.OrderBy(kv=>seats.Number(kv.Key)))SendMember(id,other,m);
        }
        var pos=joining?PartySpawn(id):companions[id].Position;
        UpdateProfile(id,name,p,appearance,pos,hp,maximum);
        foreach(long peer in companions.Keys)
            if(peer!=1)SendMember(peer,id,companions[id]);
        if(joining)OnMemberReady(id);
    }

    void SendMember(long peer,long id,PartyMember m)=>RpcId(peer,nameof(PartyProfile),id,seats.Number(id),
        m.Name,m.Profile,m.Look.Pack(),m.Position,m.Hp,m.MaxHp,m.Ready);

    [Rpc(MultiplayerApi.RpcMode.Authority,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void RejectParty(string reason)
    {
        if(!Online||OnlineHost||Multiplayer.GetRemoteSenderId()!=1)return;
        var peer=Multiplayer.MultiplayerPeer;
        Callable.From(()=>{if(Online&&Multiplayer.MultiplayerPeer==peer)LeaveOnline(reason);}).CallDeferred();
    }

    [Rpc(MultiplayerApi.RpcMode.Authority,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void PartyProfile(long id,int number,string name,int[] p,byte[] appearance,Vector3 pos,float hp,float max,bool ready)
    {
        if(!Online||OnlineHost||Multiplayer.GetRemoteSenderId()!=1||!ValidProfile(p)||!ValidHp(hp,max)||!ValidPartyPos(pos))return;
        bool joining=!companions.ContainsKey(id);
        if(joining&&!seats.Add(id,number))return;
        seats.SetReady(id,ready);
        if(joining&&id==LocalId)PlacePartyPlayer(pos);
        UpdateProfile(id,name,p,appearance,pos,hp,max);
    }

    void UpdateProfile(long id,string name,int[] p,byte[] appearance,Vector3 pos,float hp,float max)
    {
        bool joining=!companions.TryGetValue(id,out var m);
        m??=new PartyMember();
        companions[id]=m;
        string clean=Wardrobe.Clean(name);
        var look=Look.Unpack(appearance,p[1]);
        bool refit=m.Model==null||m.Form!=p[1]||m.Look!=look;
        (m.Route,m.Form,m.Level,m.Cleared,m.ArtBonus,m.BasicBonus,m.Style)=(p[0],p[1],p[2],p[3],p[4],p[5],p[6]);
        (m.TrainingSignature,m.AirBonus,m.CounterBonus)=((TrainingSignature)p[7],p[8],p[9]);
        m.Standing=new((Banner)p[10],p[11]);
        m.Trophy=new(p[12],p[13]);
        m.Name=clean.Length>0?clean:"Wanderer";
        m.Ready=seats.IsReady(id);
        m.Look=look;
        m.Hp=hp;m.MaxHp=max;m.Position=pos;
        if(id!=LocalId){
            if(refit){
                m.Model?.Root.QueueFree();
                m.Model=new Actor(partyStage!,m.Form,m.Name,look:look){Pos=pos};
                m.Model.Root.ResetPhysicsInterpolation();
                m.Spirit=m.Model.AttachPressure();
            }
            m.Model!.SwordStyle=m.Style;
            m.Model.Tag.Text=(id==1?"◆  ":"")+m.Name;
            m.Model.Tag.Modulate=seatTone[seats.Number(id)];
        }
        if(joining&&id!=LocalId)Notify(m.Name+" joined the party.");
        if(InPartyMenu)OpenParty();
    }

    Vector3 PartySpawn(long id)=>new((seats.Number(id) switch{1=>-2,2=>2,_=>0}),0,seats.Number(id)==3?10:8);
    void PlacePartyPlayer(Vector3 p){
        body.Position=p;
        body.Velocity=Vector3.Zero;
        body.ResetPhysicsInterpolation();
        ClearCamera();
    }
    void RefreshPartyRealm()
    {
        if(!PartyJoined)return;
        rallyFlag?.QueueFree();rallyFlag=null;
        foreach(var (id,m) in companions){
            m.Position=PartySpawn(id);
            if(id==LocalId)PlacePartyPlayer(m.Position);
            else if(m.Model!=null){m.Model.Pos=m.Position;m.Model.Root.ResetPhysicsInterpolation();}
        }
        partySendAt=0;
    }
}
