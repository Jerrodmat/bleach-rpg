using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    static Vector3 SkylinePoint(System.Numerics.Vector3 p)=>new(p.X,p.Y,p.Z);
    static System.Numerics.Vector3 SkylineValue(Vector3 p)=>new(p.X,p.Y,p.Z);
    static Vector3 SkylineGround=>SkylinePoint(SkylineFlightRun.Ground);
    static Vector3 SkylineDeck=>SkylinePoint(SkylineFlightRun.Deck);
    static readonly Color SkylineGold=new("ffcc80"),SkylineMint=new("8cf5d1");

    readonly SkylineFlightRun skylineFlight=new();
    Node3D? skylineLaunch,skylineDeck,skylineBeacon;
    Label3D? skylineDeckSign;

    bool SkylineLocal=>j.Realm==0&&j.SkylineRelayAvailable&&!duel&&!inDojo&&!Online&&!OnlineBusy&&!PartyJoined;
    bool SkylineQuiet=>SkylineLocal&&practice==null&&courseGate==null&&!ContractActive&&!RaidActive&&!WarActive&&
        invader==null&&!Participating&&CanReadHere&&life>0;
    bool SkylineOnDeck=>body.IsOnFloor()&&!Flying&&!AirWalking&&SkylineFlightRun.NearDeck(SkylineValue(body.Position));
    bool SkylineReady=>SkylineOnDeck&&SkylineQuiet&&skylineFlight.Phase==SkylineFlightPhase.Landed;

    Node3D MakeSkylineRing(string name,Vector3 point,float radius,Color tone,out Label3D sign)
    {
        var root=new Node3D{Name=name,Position=point,Visible=false};
        worldActors.AddChild(root);
        root.AddChild(new MeshInstance3D
        {
            Mesh=new TorusMesh{InnerRadius=radius-.065f,OuterRadius=radius,Rings=36,RingSegments=6},
            Position=Vector3.Up*.06f,MaterialOverride=Glow(tone),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        });
        sign=Actor.Label(root,"",1.72f,tone);
        sign.FontSize=34;sign.VisibilityRangeEnd=75;sign.VisibilityRangeBegin=1;
        return root;
    }

    void BuildSkylineRelay()
    {
        skylineFlight.Reset();skylineLaunch=skylineDeck=skylineBeacon=null;skylineDeckSign=null;
        if(j.Realm!=0||duel)return;
        skylineLaunch=MakeSkylineRing("SkylineRelayLaunch",SkylineGround,SkylineFlightRun.GroundRadius,SkylineGold,out var launchText);
        launchText.Text="GOLD · TAKEOFF";
        skylineDeck=MakeSkylineRing("SkylineRelayDeck",SkylineDeck,SkylineFlightRun.DeckRadius,SkylineMint,out var deckText);
        skylineDeckSign=deckText;
        // Small original repaired signal lamp; no added collision or platform.
        skylineBeacon=new Node3D{Name="SkylineRelayRestored",Position=new(-.84f,0,.76f),Visible=false};
        skylineDeck.AddChild(skylineBeacon);
        skylineBeacon.AddChild(new MeshInstance3D
        {
            Mesh=new CylinderMesh{Height=.54f,TopRadius=.055f,BottomRadius=.12f,RadialSegments=8},
            MaterialOverride=Glow(new("334353")),Position=Vector3.Up*.27f,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        });
        skylineBeacon.AddChild(new MeshInstance3D
        {
            Mesh=new PrismMesh{Size=new(.28f,.48f,.28f)},Position=Vector3.Up*.76f,
            MaterialOverride=Glow(SkylineMint),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        });
        RefreshSkylineRelay();
    }

    void RefreshSkylineRelay()
    {
        if(!IsInstanceValid(skylineLaunch)||!IsInstanceValid(skylineDeck))return;
        bool active=SkylineLocal&&j.SkylineRelay==SkylineRelayStage.Accepted;
        bool done=j.Realm==0&&j.SkylineRelay==SkylineRelayStage.Complete;
        world.SetHillRelayRestored(done);
        skylineLaunch!.Visible=active&&skylineFlight.Phase==SkylineFlightPhase.Ground;
        skylineDeck!.Visible=active||done;
        skylineBeacon!.Visible=done;
        skylineDeckSign!.Text=done?"◆ RELAY RESTORED":skylineFlight.Phase==SkylineFlightPhase.Landed
            ?"E · RESTORE RELAY":"MINT · LAND HERE 35.8m";
    }

    void ResetSkylineFlight()
    {
        skylineFlight.Reset();
        RefreshSkylineRelay();
    }

    void TickSkylineFlight(Vector3 before,float dt)
    {
        if(j.Realm!=0||j.SkylineRelay!=SkylineRelayStage.Accepted)return;
        if(skylineFlight.Step(SkylineValue(before),SkylineValue(body.Position),Flying,body.IsOnFloor(),
            AirWalking,SkylineQuiet,dt)||skylineDeck?.Visible!=SkylineLocal)RefreshSkylineRelay();
    }

    void OfferSkylineRelay(VBoxContainer list,int realm,int step)
    {
        if(realm!=0||step!=0||!SkylineLocal||!CanReadHere)return;
        Button(list,(j.SkylineRelay==SkylineRelayStage.Complete?"Remember · ":"Optional flight · ")+"Skyline relay",OpenSkylineRelay);
    }

    void OpenSkylineRelay()
    {
        if(!SkylineQuiet||NearFieldSite()!=0){Close();return;}
        bool done=j.SkylineRelay==SkylineRelayStage.Complete;
        var list=Menu("Daichi · Skyline relay",done?
            "“The rooftop signal is steady. I can hear the crossing bell without the static now. When a wandering soul looks up, there’s a light to follow.”":
            "“The radio mast still has one silent repeater. The service roof is 36 metres high, above the lattice. You can reach it without climbing the steel.”\n\n"+
            "Take off at the gold ring. F starts flight, hold Space to rise above the tower roof, use W to line up with the mint landing ring, then Ctrl to descend onto the actual roof. Land, then press E at the signal. No timer, no fight.\n\n"+
            "One-time reward: up to 20 movement mastery, capped by your existing rank progression. The restored lamp remains on the roof.");
        if(!done)
        {
            Button(list,j.SkylineRelay==SkylineRelayStage.New?"Accept flight · Mark launch ring":"Mark launch ring",()=>{
                if(!SkylineQuiet||NearFieldSite()!=0){Close();return;}
                if(j.SkylineRelay==SkylineRelayStage.New&&!j.BeginSkylineRelay()){Close();return;}
                ResetSkylineFlight();SaveJourney();
                SetTownPin("Skyline relay · Gold launch ring",SkylineGround);
            });
        }
        Button(list,"Leave",Close);
    }

    string SkylineRelayPrompt()
    {
        if(!SkylineLocal||!SkylineOnDeck||j.SkylineRelay==SkylineRelayStage.New)return "";
        if(j.SkylineRelay==SkylineRelayStage.Complete)return "E Inspect restored relay";
        return SkylineReady?"E Restore skyline relay":"E Read dormant relay";
    }

    bool InteractSkylineRelay()
    {
        if(SkylineRelayPrompt().Length==0)return false;
        if(j.SkylineRelay==SkylineRelayStage.Complete)
        {
            Notify("Skyline relay · A light for lost souls");
            return true;
        }
        if(!SkylineReady)
        {
            Notify("Begin at the gold ground ring and fly to the service roof");
            return true;
        }
        if(!j.FinishSkylineRelay(out int movement))return true;
        ResetSkylineFlight();
        if(townPin?.Name=="Skyline relay · Gold launch ring")townPin=null;
        Pulse(SkylineDeck,1.9f,SkylineMint,.72f);
        audio.Play(AnimeSfxKind.KidoChime,1.18f,-9);
        Progress(movement>0?$"Skyline relay restored · +{movement} movement · N to invest":
            "Skyline relay restored · Movement at cap");
        return true;
    }

    void SkylineRelayFieldHud()
    {
        if(!SkylineLocal||j.SkylineRelay!=SkylineRelayStage.Accepted||hud.FieldAlert||
            SkylineFlightRun.Gap(SkylineValue(body.Position),SkylineFlightRun.Deck)>42)return;
        hud.Zone="Hill transmitter · Skyline relay";
        hud.FieldNotice=skylineFlight.Phase switch
        {
            SkylineFlightPhase.Landed=>"E · Restore the rooftop relay",
            SkylineFlightPhase.AboveDeck=>"Ctrl · Descend onto mint ring, land, then E",
            SkylineFlightPhase.Climbing when body.Position.Y<SkylineDeck.Y+1=>
                $"Space · Rise above roof · {Mathf.CeilToInt(SkylineDeck.Y+1-body.Position.Y)}m",
            SkylineFlightPhase.Climbing=>"W · Align above mint deck ring",
            _ when SkylineFlightRun.NearGround(SkylineValue(body.Position))=>"F · Take off at gold ring",
            _=>"Reach gold launch ring · "+BearingTo(SkylineGround)
        };
    }
}
