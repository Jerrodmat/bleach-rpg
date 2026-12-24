using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public bool FieldGuard=>DistrictLife.IsGuard(WorldId);
    }

    DistrictLife District=>DistrictLife.All[j.Realm];
    Foe hunter=null!, flanker=null!;
    bool Calm=>hunter.Hp<=0 && flanker.Hp<=0;
    int PeaceLeft=>Math.Max(0,Mathf.CeilToInt(Mathf.Min(hunter.Respawn,flanker.Respawn)));
    static Vector3 Center(FieldSite spot)=>new(spot.X,0,spot.Z);
    static bool Within(Vector3 p,FieldSite spot)=>spot.Contains(p.X,p.Y,p.Z);
    bool InDanger(Vector3 p)=>!duel&&Within(p,District.Danger);
    bool CanFightHere(Foe f,Vector3 p)=>!f.FieldGuard||InDanger(p);
    FieldEffect FieldAtPlayer()
    {
        if(duel||j.OpeningActive||inDojo)return new(Regen:1);
        bool ring=InDanger(body.Position);
        return FieldEffect.At(j.Realm,Within(body.Position,District.Haven)||ring&&Calm||ChronicleRefuge(body.Position),
            ring&&!Calm,j.HasDeed(0));
    }

    void BuildDistrictLife()
    {
        Foe Sentry(int id,string name,Vector3 offset)
        {
            var p=Center(District.Danger)+offset;
            bool lead=id==DistrictLife.FirstGuard;
            var actor=j.Realm switch{
                1=>new Actor(worldActors,1,name,look:lead?
                    new Look(1,4,0,Pigment:1,Fabric:0,Accent:5,Build:Look.Broad):
                    new Look(8,7,1,Pigment:0,Fabric:7,Accent:2,Female:true,Build:Look.Lean)),
                2 when !lead=>new Actor(worldActors,5,name,look:new Look(12,8,2,Pigment:2,Fabric:2,Accent:0,Mark:4)),
                _=>new Actor(worldActors,3,name,true,look:new Look(lead?4:12,3,lead?2:1,
                    Pigment:lead?0:1,Skin:j.Realm==2?7:lead?2:0,Iris:lead?3:5,
                    Fabric:j.Realm==2?1:0,Accent:lead?3:4))
            };
            actor.Pos=p;
            actor.Tag.Modulate=new("ffae85");
            var foe=new Foe(actor,p,Balance.FoeHp(j.Realm,false,j.Awakened),false){WorldId=id};
            foes.Add(foe);
            return foe;
        }
        hunter=Sentry(DistrictLife.FirstGuard,District.Hunter,new(-4,0,-1));
        flanker=Sentry(DistrictLife.LastGuard,District.Flanker,new(4,0,1));
        StopOrreryCalibration();
        BuildFieldArt();
        BuildMawBasinArt();
        BuildTravelers();
        BuildQuietRoad();
        BuildSkylineRelay();
        if(j.Realm==2)world.MoonwellRescued(j.HasDeed(1));
    }

    void CheckCalm()
    {
        if(!Calm)return;
        // A single downed guard returns on the usual hunt timer. Both down
        // together earn a shared, longer window for every visitor to the site.
        hunter.Respawn=flanker.Respawn=DistrictLife.CalmSeconds;
        syncWorldAt=0;
    }

    string HazardText=>j.Realm switch{
        0=>j.HasDeed(0)?"Static   ·   SP regen −30%":"Static   ·   SP regen −60%",
        1=>j.HasDeed(0)?"Resonance   ·   Damage taken +15%":"Resonance   ·   Damage taken +30%",
        _=>j.HasDeed(0)?"Thirst   ·   −2 HP/s to 25%":"Thirst   ·   −4 HP/s to 25%"
    };

    void FieldHud()
    {
        hud.FieldNotice="";
        if(duel)return;
        var p=body.Position;
        hud.FieldAlert=false;
        if(p.DistanceSquaredTo(Center(District.Danger))<24*24){
            hud.Zone=District.Danger.Name;
            hud.FieldAlert=!Calm;
            hud.FieldNotice=Calm?$"Calm   ·   {PeaceLeft}s"+(InDanger(p)?"   ·   +8 HP/s   ·   2× SP":""):
                InDanger(p)?HazardText:"Warning   ·   Guards attack all entrants";
        }else if(p.DistanceSquaredTo(Center(District.Haven))<19*19){
            hud.Zone=District.Haven.Name;
            hud.FieldNotice=Within(p,District.Haven)?"Refuge   ·   +8 HP/s   ·   2× SP regen":"Rest inside the turquoise circle";
        }else if(p.DistanceSquaredTo(Center(District.Station))<20*20){
            hud.Zone=District.Station.Name;
            hud.FieldNotice=j.HasDeed(0)?"Local hazard halved":"Help "+District.Worker+" to weaken the hazard";
        }
    }

    int? NearFieldSite()
    {
        if(duel||practice!=null)return null;
        if(Near(worker.Pos))return 0;
        if(Calm&&!j.HasDeed(1)&&Near(Center(District.Danger)))return 1;
        if(Near(keeper.Pos))return 2;
        return null;
    }

    string FieldPrompt(int step)=>step switch{
        0=>"E Speak with "+District.Worker,
        1=>"E "+District.Recovery,
        _=>"E Speak with "+District.Keeper
    };

    FieldSite Site(int step)=> step switch{0=>District.Station,1=>District.Danger,_=>District.Haven};
    void MarkField(int step)
    {
        var spot=Site(step);
        SetTownPin(spot.Name,Center(spot));
    }

    void FieldConversation(int step)
    {
        int realm=j.Realm;
        var d=District;
        bool done=j.HasDeed(step);
        string heading=step switch{0=>d.Worker,1=>d.Danger.Name,_=>d.Keeper};
        string story=step switch{
            0=>done?"The protection is holding. The guards will still see you.":d.Work,
            1=>"A small light rises from the dust. Take it back to "+d.Keeper+".",
            _=>j.HasDeed(1)?d.Epilogue:d.Request
        };
        string lead=j.NextDeed switch{
            0=>d.Station.Name+"   ·   Help "+d.Worker+" to halve the hazard.",
            1=>d.Danger.Name+"   ·   Defeat both guards, then use E at the center.",
            2=>d.Haven.Name+"   ·   Speak with "+d.Keeper+" for your reward.",
            _=>"Rescue complete. The refuge stays open to everyone."
        };
        var list=Menu(heading+"   /   "+d.Story,story+"\n\n"+lead);
        if(!done && (step!=2||j.NextDeed==2)){
            Button(list,step switch{0=>d.Action,1=>d.Recovery,_=>"Collect 60 XP and 25 coins"},()=>{
                Close();
                if(duel||realm!=j.Realm||NearFieldSite()!=step)return;
                if(realm==2&&step==0)StopOrreryCalibration();
                CommitFieldDeed(realm,step);
            });
        }
        if(j.NextDeed<3&&j.NextDeed!=step)Button(list,"Mark "+Site(j.NextDeed).Name,()=>MarkField(j.NextDeed));
        OfferOrreryCalibration(list,realm,step);
        OfferQuietRoad(list,realm,step);
        OfferIndigo(list,realm,step);
        OfferSkylineRelay(list,realm,step);
        OfferLastTransmission(list,realm,step);
        OfferMawChoice(list,realm,step);
        OfferWatchLantern(list,realm,step);
        Button(list,"District map",OpenFieldMap);
        Button(list,"Leave",Close);
    }

    // Keep the original mission effects and single durable deed in one
    // place. The assisted conversation and the optional physical proof
    // each validate their own actual field interaction before calling it.
    void CommitFieldDeed(int realm,int step)
    {
        string gained=j.RecordDeed(realm,step,Calm);
        if(gained==""){Notify("Choose a journey with Nao first.");return;}
        if(realm==2&&step==1)world.MoonwellRescued(true);
        Pulse(Center(Site(step))+Vector3.Up*.25f,4,cyan,.82f);
        audio.Play(AnimeSfxKind.KidoChime,1+.14f*step,-6);
        if(j.NextDeed<3){
            var next=Site(j.NextDeed);
            townPin=new(next.Name,Center(next));
            gained+="   ·   Q   "+next.Name;
        }
        Progress(gained);
    }
}
