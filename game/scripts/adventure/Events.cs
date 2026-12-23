using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    static readonly string[] roads=["North","East","South","West"];
    readonly EventProgress eventState=new();
    readonly Vector3[] eventSites=new Vector3[4];
    readonly Node3D[] beacons=new Node3D[4];
    readonly MeshInstance3D[] wicks=new MeshInstance3D[4];
    readonly Label3D[] inscriptions=new Label3D[4];
    Node3D? waylights;
    float eventSync;
    bool trackingLights;
    Color EventTint=>j.Realm switch {0=>new("ffb95e"),1=>new("66ebff"),_=>new("e9a3ff")};
    string EventTitle=>j.Realm switch {0=>"Last train",1=>"The wardens’ watch",_=>"Salt in the sky"};
    string EventRule=>j.Realm switch {
        0=>"The platform clock has stopped. Light all four roads in any order to guide the last passengers home.",
        1=>"The guard has lost its signal fires. Light the north and south roads first, then east and west.",
        _=>"A sandstorm buried the moonstones. Light the east and west roads first, then north and south."
    };

    void BuildEvents()
    {
        if(IsInstanceValid(waylights))waylights!.QueueFree();
        waylights=new Node3D();
        worldActors.AddChild(waylights);
        trackingLights=false;
        eventState.Reset(EventProgress.Cycle(WorldTime));
        eventSync=0;
        var iron=Glow(new Color("292139"));
        var gold=Glow(new Color("b98751"));
        int sides=j.Realm==0?8:j.Realm==1?4:6;
        for(int i=0;i<4;i++){
            var road=Vector3.Forward.Rotated(Vector3.Up,-i*Mathf.Pi/2);
            eventSites[i]=road*(19+5*j.Realm)+road.Cross(Vector3.Up)*3.6f;
            var root=beacons[i]=new Node3D{Position=eventSites[i]};
            waylights.AddChild(root);
            MeshInstance3D Part(Mesh mesh,Material material,float y){
                var p=new MeshInstance3D{Mesh=mesh,MaterialOverride=material,Position=Vector3.Up*y};
                root.AddChild(p);return p;
            }
            Part(new CylinderMesh{TopRadius=.22f,BottomRadius=.45f,Height=.68f,RadialSegments=sides},iron,.34f);
            Part(new CylinderMesh{TopRadius=.41f,BottomRadius=.27f,Height=.13f,RadialSegments=sides},gold,.73f);
            wicks[i]=Part(new CylinderMesh{TopRadius=.21f,BottomRadius=.28f,Height=.65f,RadialSegments=sides},Glow(EventTint),1.25f);
            Part(new CylinderMesh{TopRadius=.12f,BottomRadius=.5f,Height=.25f,RadialSegments=sides},iron,1.76f);
            Part(new SphereMesh{Radius=.08f,Height=.16f},gold,1.94f);
            inscriptions[i]=Actor.Label(root,roads[i],2.35f,EventTint);
            inscriptions[i].VisibilityRangeBegin=4;
            inscriptions[i].VisibilityRangeEnd=9;
            inscriptions[i].FontSize=32;
        }
    }

    void TickEvents(float dt)
    {
        int round=EventProgress.Cycle(WorldTime);
        if(!Guest&&round!=eventState.Round){
            eventState.Reset(round);
            eventSync=0;
        }
        if(OnlineHost&&PartyJoined&&(eventSync-=dt)<=0){
            SendLights(-1,0);
            eventSync=1;
        }
        bool active=EventProgress.Seconds(WorldTime)>0;
        waylights!.Visible=j.Awakened&&active;
        if(!waylights.Visible)return;
        for(int i=0;i<4;i++){
            bool lit=(eventState.Mask&(1<<i))!=0;
            bool next=eventState.Available(j.Realm,i);
            var wick=wicks[i];
            wick.Visible=next||lit;
            wick.Scale=Vector3.One*(lit?1:.56f+.16f*Mathf.Sin(WorldTime*4+i));
            wick.Rotation=Vector3.Up*(WorldTime*.72f+i);
            inscriptions[i].Text=lit?"◆  Lit":next?roads[i]+"  /  Waylight":"H   ·   Sealed";
            inscriptions[i].VisibilityRangeEnd=next&&trackingLights?55:9;
        }
    }

    int NearbyLight()
    {
        if(!j.Awakened||practice!=null||duel||EventProgress.Seconds(WorldTime)==0)return -1;
        for(int i=0;i<4;i++)
            if(Near(eventSites[i])&&(eventState.Mask&(1<<i))==0)return i;
        return -1;
    }
    string EventPrompt(){
        int i=NearbyLight();
        return i<0?"":eventState.Available(j.Realm,i)?"E Light "+roads[i]+" beacon":"E Read seal";
    }
    void InteractEvent(){
        int road=NearbyLight();
        if(road<0)return;
        if(!eventState.Available(j.Realm,road)){OpenEvents();return;}
        if(Guest){
            if(PartyJoined)RpcId(1,nameof(RequestLight),j.Realm,eventState.Round,road);
            return;
        }
        LightRoad(road,1,body.Position);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void RequestLight(int realm,int round,int road){
        long id=Multiplayer.GetRemoteSenderId();
        if(!OnlineHost||!PartyJoined||realm!=j.Realm||round!=eventState.Round||
           !PartyMembers.TryGetValue(id,out var m)||m.Hp<=0||m.Form==0)return;
        LightRoad(road,id,m.Position);
    }
    void LightRoad(int road,long id,Vector3 position){
        if(road is <0 or >3||!eventState.Light(WorldTime,eventState.Round,j.Realm,road,id,position.DistanceTo(eventSites[road])))return;
        if(OnlineHost)SendLights(road,id);
        LightResponse(road,id==1,eventState.Helped(1));
    }
    void SendLights(int road,long source){
        foreach(long peer in PartyMembers.Keys)
            if(peer!=1)RpcId(peer,nameof(ReceiveLights),j.Realm,eventState.Round,eventState.Mask,road,source==peer,eventState.Helped(peer));
    }
    [Rpc(MultiplayerApi.RpcMode.Authority,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void ReceiveLights(int realm,int round,int mask,int road,bool mine,bool helped){
        if(!Guest||!PartyJoined||Multiplayer.GetRemoteSenderId()!=1||realm!=j.Realm||mask is <0 or >15)return;
        if(round==eventState.Round&&mask==eventState.Mask)return;
        eventState.Reset(round,mask);
        if(road is >=0 and <4)LightResponse(road,mine,helped);
    }
    void LightResponse(int road,bool mine,bool helped){
        Pulse(eventSites[road],2.4f,EventTint);
        audio.Play(AnimeSfxKind.KidoChime,1+eventState.Lit*.1f,-8);
        if(mine){
            trackingLights=true;
            switch(Form){
                case 1:ward=Mathf.Max(ward,4);break;
                case 2:energy=Mathf.Min(100,energy+30);break;
                case 3:life=Mathf.Min(MaxLife,life+25);break;
                case 4:cooldown[0]=cooldown[1]=0;break;
                case 5:cooldown[0]=dash=0;break;
            }
            Notify(EventProgress.Gift(Form));
        }
        if(!eventState.Complete)return;
        // Give LookAt a nonvertical axis while the four beams lean inward.
        foreach(var p in eventSites)Beam(p,p*.85f+Vector3.Up*14,EventTint,.19f);
        trackingLights=false;
        if(!helped)return;
        life=Mathf.Min(MaxLife,life+30);energy=100;
        string result=j.FinishWaylights();
        if(result.Length>0)Progress(result);
        else Notify("Waylights   ·   +30 HP and full spirit");
    }

    string EventHint(){
        if(!j.Awakened||duel||practice!=null||eventState.Complete||EventProgress.Seconds(WorldTime)==0)return "";
        if(!trackingLights)return j.OriginComplete&&!j.LocalRift?"\nH   Waylights":"";
        float best=float.MaxValue;
        int index=0;
        for(int i=0;i<4;i++){
            float gap=body.Position.DistanceTo(eventSites[i]);
            if(eventState.Available(j.Realm,i)&&gap<best){index=i;best=gap;}
        }
        var offset=Flat(eventSites[index]-body.Position).Rotated(Vector3.Up,-yaw);
        int dir=Mathf.PosMod(Mathf.RoundToInt(Mathf.Atan2(offset.X,-offset.Z)*4/Mathf.Pi),8);
        return $"\nH   Waylights   {eventState.Lit}/4   ·   {EventProgress.Seconds(WorldTime)}s\n{roads[index]}   {"↑↗→↘↓↙←↖"[dir]}   {Mathf.RoundToInt(best)} m";
    }
    void OpenEvents(){
        if(duel)return;
        bool active=!eventState.Complete&&EventProgress.Seconds(WorldTime)>0;
        string status=active?$"{eventState.Lit}/4 lit   ·   {EventProgress.Seconds(WorldTime)} s left":
            $"Next round in {EventProgress.Rest(WorldTime)} s";
        var list=Menu("Waylights   /   "+EventTitle,$"{j.RealmName}   ·   {status}\n\n{EventRule}\n\n"+
            "Press E beside each lantern. Work alone or split up. Light at least one to share in the reward when all four shine.\n\n"+
            EventProgress.Gift(Form)+(j.Awakened?" at each light.\n":".\n")+
            (j.WaylightsCleared?"First reward collected.":"First clear here   ·   35 XP and 15 coins.")+
            " Each clear restores 30 HP and fills spirit.");
        if(active&&j.Awakened)Button(list,trackingLights?"Stop tracking":"Track nearest unlit beacon",()=>{trackingLights=!trackingLights;Close();});
        Button(list,"Return",Close);
    }
}
