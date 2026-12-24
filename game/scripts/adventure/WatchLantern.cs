using Godot;
namespace Adventure;

public partial class Expedition
{
    WatchLanternRun? watchLanternRun;
    readonly List<Node3D> watchLanternPosts=[];
    Node3D? watchBellPost,watchLanternArt;
    Label3D? watchLanternName;
    MeshInstance3D? watchLanternFlame;
    WatchLanternStage watchLanternVisualStage=(WatchLanternStage)(-1);
    static readonly Color WatchLanternGold=new("e0b56d"),WatchLanternMint=new("91f6d4");
    static Vector3 CharterWatchPoint(System.Numerics.Vector3 p)=>new(p.X,p.Y,p.Z);
    static System.Numerics.Vector3 CharterWatchValue(Vector3 p)=>new(p.X,p.Y,p.Z);
    bool WatchLanternLocal=>WatchLanternBook.Enabled&&j.WatchLanternAvailable&&!duel&&!Online&&!OnlineBusy&&
        !PartyJoined&&!Guest&&!inDojo&&life>0;
    bool WatchLanternField=>WatchLanternLocal&&!HasFieldActivity&&!Participating&&invader==null&&!j.LocalRift;
    bool WatchLanternGround=>body.IsOnFloor()&&!Flying&&!AirWalking&&!WallRunning;
    bool WatchLanternQuiet=>WatchLanternField&&WatchLanternGround&&TownActivityLock().Length==0;
    bool WatchHealthy=>hunter!=null&&flanker!=null&&hunter.Hp==hunter.Max&&flanker.Hp==flanker.Max&&
        hunter.Hp>0&&flanker.Hp>0&&!Friendly(hunter)&&!Friendly(flanker);
    WatchLanternRole WatchRole=>WatchLanternBook.Role(j.WatchLantern);
    Vector3 WatchStart=>WatchRole==WatchLanternRole.Wayfinder?CharterWatchPoint(WatchLanternRoute.Waypoints[0]):
        CharterWatchPoint(WatchLanternRoute.BellStart);
    bool WatchNearStart=>WatchLanternLocal&&WatchLanternBook.Accepted(j.WatchLantern)&&
        WatchLanternRoute.Near(CharterWatchValue(body.Position),CharterWatchValue(WatchStart),2.2f);
    bool WatchRunActive=>watchLanternRun is {Complete:false,Failure.Length:0};
    bool WatchNearLamp=>WatchLanternLocal&&WatchLanternBook.Site(j.WatchLantern)!=WatchLanternSite.None&&
        Near(CharterWatchPoint(WatchLanternRoute.Lamp(WatchLanternBook.Site(j.WatchLantern))));

    string WatchLanternObjective()
    {
        var stage=j.WatchLantern;
        if(stage==WatchLanternStage.Offered)return "Suzu · hear the charter at the spring";
        if(stage==WatchLanternStage.Commissioned)return "Kinu · choose your duty at Dye Wharf";
        if(WatchLanternBook.Proven(stage))return "Suzu · claim your role and decide who receives the lantern";
        var site=WatchLanternBook.Site(stage);
        if(site!=WatchLanternSite.None)return WatchLanternBook.RoleName(WatchRole)+" · Lantern at "+WatchLanternBook.SiteName(site);
        var run=watchLanternRun;
        if(run is null||run.Failure.Length>0)return WatchRole==WatchLanternRole.Wayfinder?
            "Dye Wharf · E at the first gold post": "Iron Bell Dojo · E at its south gate";
        if(WatchRole==WatchLanternRole.Wayfinder)return $"Wayfinder · Post {run.Waypoint+1}/4 · Stand still to steady the flame";
        if(!run.BellEntered)return "Warden · Enter the red circle on foot";
        if(run.ParryGuard!=0&&run.DodgeGuard!=0)return "Warden · Walk out of the red circle; both guards unharmed";
        return run.ParryGuard==0&&run.DodgeGuard==0?"Warden · Perfect parry and dodge on different guards":
            run.ParryGuard==0?"Warden · Perfect parry the other guard":"Warden · Perfect dodge the other guard";
    }

    void TrackWatchLantern()
    {
        if(!WatchLanternLocal)return;
        var stage=j.WatchLantern;
        var site=WatchLanternBook.Site(stage);
        if(site!=WatchLanternSite.None){SetTownPin("Watch lantern · "+WatchLanternBook.SiteName(site),CharterWatchPoint(WatchLanternRoute.Lamp(site)));return;}
        if(stage==WatchLanternStage.Offered||WatchLanternBook.Proven(stage))
        {SetTownPin("Suzu · Watch Lantern Charter",Center(District.Haven));return;}
        if(stage==WatchLanternStage.Commissioned)
        {SetTownPin("Kinu · Choose a watch duty",Center(District.Station));return;}
        if(WatchRole==WatchLanternRole.Wayfinder&&WatchRunActive)
        {SetTownPin("Watch lantern · Post "+(watchLanternRun!.Waypoint+1),CharterWatchPoint(WatchLanternRoute.Waypoints[watchLanternRun.Waypoint]));return;}
        if(WatchRole==WatchLanternRole.Warden&&WatchRunActive)
        {SetTownPin("Iron Bell Dojo · Warden proof",Center(District.Danger));return;}
        SetTownPin(WatchRole==WatchLanternRole.Wayfinder?"Dye Wharf · Wayfinder start":"Iron Bell Dojo · South gate",WatchStart);
    }

    void WatchLanternJournal(VBoxContainer list)
    {
        bool completed=WatchLanternBook.Enabled&&WatchLanternBook.Site(j.WatchLantern)!=WatchLanternSite.None&&
            !duel&&!j.OpeningActive&&!j.IsTestRun;
        if(!WatchLanternLocal&&!completed)return;
        var card=LedgerCard(list,"WATCH LANTERN CHARTER","e4bc7f",Motif.Star,"WatchLanternJournal");
        LedgerText(card,WatchLanternObjective(),16,"d8e4ee");
        if(watchLanternRun is {Failure.Length:>0} run)LedgerText(card,run.Failure,15,"f4c574");
        if(WatchLanternLocal)
        {
            Button(card,"Track this duty",TrackWatchLantern);card.GetChild<Button>(-1).Name="WatchLanternTrack";
        }
        else LedgerText(card,"Return to Soul Society to visit the lantern.",15,"b9c9dc");
    }

    void OfferWatchLantern(VBoxContainer list,int realm,int step)
    {
        if(realm!=1||step is not (0 or 2)||!WatchLanternLocal)return;
        Button(list,"Optional duty · Watch Lantern Charter",()=>OpenWatchLantern(step));
        list.GetChild<Button>(-1).Name="WatchLanternOffer";
    }
    void OpenWatchLantern(int step)
    {
        if(!WatchLanternQuiet||NearFieldSite()!=step){Close();return;}
        var stage=j.WatchLantern;var site=WatchLanternBook.Site(stage);
        string story=site!=WatchLanternSite.None?
            (WatchRole==WatchLanternRole.Wayfinder?
                "The apprentice traces your four-stop route in ink. \"You kept the flame alive without hurrying it. I know how to carry a message now.\"":
                "The apprentice bows toward the dojo. \"You went through the ring without breaking either guard. I know what a watchman's restraint looks like.\"")+
                "\n\nThe lantern now guides "+(site==WatchLanternSite.Spring?"patients returning to the spring.":"workers returning to the dye wharf.")+
                " Your charter is entered in the journal; it never grants a second reward.":
            stage==WatchLanternStage.Offered?
                (step==2?"The rescued recruit asks Suzu whether he may carry a lantern again. She opens a small ledger. Some watchers keep the paths lit; others learn to protect without raising a blade. Kinu can train you in either duty. Witness it yourself before the recruit follows.":"Suzu has the unfinished watch charter at the spring. Ask her to commission your duty."):
            WatchLanternBook.Proven(stage)?
                "Kinu has written your proof in the margin. Choose where the recruit will station the one finished lantern: the spring for returning patients, or the dye wharf for late workers. Your trained role and his assignment remain recorded.":
            step==0?
                "Kinu lays an unlit lantern on the table. A Wayfinder must walk it through four marked posts, keeping its flame steady; a Warden must walk the real Iron Bell ring and answer both guards with restraint. Both choices are service, not bounty.":
                "Suzu watches the recruit practice tying a lantern cord. Kinu can commission the route or the defensive proof. Finish your chosen duty and return to the spring.";
        var list=LedgerShell("WatchLantern","WATCH LANTERN CHARTER   /   "+(step==2?"Suzu":"Kinu"),story,out _);
        if(step==2&&stage==WatchLanternStage.Offered)
        {
            Button(list,"Accept the charter · Meet Kinu",()=>{
                if(!WatchLanternQuiet||NearFieldSite()!=2||!j.CommissionWatchLantern()){Close();return;}
                SaveJourney();TrackWatchLantern();
            });list.GetChild<Button>(-1).Name="WatchLanternCommission";
        }
        else if(step==0&&(stage==WatchLanternStage.Commissioned||WatchLanternBook.Accepted(stage)))
        {
            void Choose(WatchLanternRole role,string caption,string detail)
            {
                var card=LedgerCard(list,caption,role==WatchLanternRole.Wayfinder?"89dfd4":"e4bc7f",Motif.Star,"Watch"+role+"Card");
                LedgerText(card,detail,16,"d8e4ee");
                Button(card,"Choose "+role,()=>{
                    if(!WatchLanternQuiet||NearFieldSite()!=0||!j.ChooseWatchLantern(role)){Close();return;}
                    watchLanternRun=null;SaveJourney();RefreshWatchLantern();TrackWatchLantern();
                });card.GetChild<Button>(-1).Name="WatchLantern"+role;
            }
            Choose(WatchLanternRole.Wayfinder,"WAYFINDER · Keep the flame",
                "At the gold start post press E. Walk through the four marked posts in order. Stand still in each ring until its light steadies. No sprint, step, jump or flight while carrying the lantern; if interrupted, retry at the first post.");
            Choose(WatchLanternRole.Warden,"WARDEN · Keep both living",
                "At the dojo's south marker press E when both guards are healthy. Walk into the ring. Perfect parry one guard and perfect dodge the other; either order. Do not strike. When both are proved, walk out on the ground while both are still unwounded.");
        }
        else if(step==2&&WatchLanternBook.Proven(stage))
        {
            void Place(WatchLanternSite destination,string detail)
            {
                var card=LedgerCard(list,WatchLanternBook.SiteName(destination),"89dfd4",Motif.Star,"WatchLantern"+destination+"Card");
                LedgerText(card,detail,16,"d8e4ee");
                Button(card,"Station the lantern here",()=>{
                    if(!WatchLanternQuiet||NearFieldSite()!=2||!j.PlaceWatchLantern(destination)){Close();return;}
                    SaveJourney();RefreshWatchLantern();OpenWatchLantern(2);
                });card.GetChild<Button>(-1).Name="WatchLantern"+destination;
            }
            Place(WatchLanternSite.Spring,"Keep the return walk lit for the spring's patients.");
            Place(WatchLanternSite.Wharf,"Keep the cart lane lit for the late dye workers.");
        }
        if(stage!=WatchLanternStage.Offered||step!=2)Button(list,"Track next destination",TrackWatchLantern);
        LedgerText(list,"Your duty is a permanent story record. No extra XP, coins, items or combat bonuses.",15,"cad6e5");
        Button(list,"Leave",Close);
    }

    Node3D WatchLanternMarker(string name,Vector3 position)
    {
        var node=new Node3D{Name=name,Position=position,Visible=false};worldActors.AddChild(node);
        node.AddChild(new MeshInstance3D{Mesh=new TorusMesh{InnerRadius=1.32f,OuterRadius=1.45f,Rings=28,RingSegments=8},
            Position=Vector3.Up*.095f,MaterialOverride=Glow(WatchLanternGold),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        var label=Actor.Label(node,name,1.65f,WatchLanternGold);label.Name="WatchPostLabel";label.VisibilityRangeEnd=36;label.FontSize=29;
        return node;
    }
    void BuildWatchLantern()
    {
        watchLanternRun=null;watchLanternPosts.Clear();watchBellPost=watchLanternArt=null;watchLanternName=null;watchLanternFlame=null;
        watchLanternVisualStage=(WatchLanternStage)(-1);
        if(!WatchLanternBook.Enabled||j.Realm!=1||duel)return;
        for(int i=0;i<WatchLanternRoute.Waypoints.Length;i++)
            watchLanternPosts.Add(WatchLanternMarker("Watch lantern · "+(i+1)+"/4",CharterWatchPoint(WatchLanternRoute.Waypoints[i])));
        watchBellPost=WatchLanternMarker("Watch lantern · South gate",CharterWatchPoint(WatchLanternRoute.BellStart));
        // Non-colliding original lantern stands, no new movement surface.
        watchLanternArt=new Node3D{Name="WatchLanternCharterLantern",Visible=false};worldActors.AddChild(watchLanternArt);
        void Part(Vector3 p,Vector3 size,string tone)
        {
            watchLanternArt.AddChild(new MeshInstance3D{Position=p,Mesh=new BoxMesh{Size=size},
                MaterialOverride=new StandardMaterial3D{AlbedoColor=new Color(tone),Roughness=.83f},
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
        Part(new(0,.12f,0),new(.58f,.24f,.58f),"554b44");
        Part(new(0,.64f,0),new(.18f,.86f,.18f),"664b36");
        Part(new(0,1.15f,0),new(.52f,.12f,.52f),"7d6444");
        Part(new(0,1.66f,0),new(.57f,.13f,.57f),"624c38");
        foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
            Part(new(x*.21f,1.405f,z*.21f),new(.074f,.46f,.074f),"71523c");
        watchLanternFlame=new MeshInstance3D{Position=new(0,1.40f,0),
            Mesh=new BoxMesh{Size=new(.33f,.34f,.33f)},MaterialOverride=Glow(WatchLanternMint),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        watchLanternArt.AddChild(watchLanternFlame);
        watchLanternName=Actor.Label(watchLanternArt,"",2.06f,WatchLanternGold);
        watchLanternName.VisibilityRangeEnd=34;watchLanternName.FontSize=30;
        RefreshWatchLantern();
    }
    void RefreshWatchLantern()
    {
        if(!IsInstanceValid(watchLanternArt))return;
        var stage=j.WatchLantern;var site=WatchLanternBook.Site(stage);
        bool chosen=WatchLanternLocal&&WatchLanternBook.Accepted(stage);
        bool wayfinder=chosen&&WatchRole==WatchLanternRole.Wayfinder;
        int active=wayfinder&&WatchRunActive?watchLanternRun!.Waypoint:0;
        for(int i=0;i<watchLanternPosts.Count;i++)watchLanternPosts[i].Visible=wayfinder&&i==active;
        watchBellPost!.Visible=chosen&&WatchRole==WatchLanternRole.Warden&&!WatchRunActive;
        watchLanternArt!.Visible=WatchLanternLocal&&site!=WatchLanternSite.None;
        if(watchLanternArt.Visible&&watchLanternVisualStage!=stage)
        {
            watchLanternVisualStage=stage;
            watchLanternArt.Position=CharterWatchPoint(WatchLanternRoute.Lamp(site));
            watchLanternName!.Text="◆ "+WatchLanternBook.RoleName(WatchRole)+" · "+WatchLanternBook.SiteName(site);
            watchLanternFlame!.MaterialOverride=Glow(WatchRole==WatchLanternRole.Wayfinder?WatchLanternMint:WatchLanternGold);
        }
    }
    string WatchLanternPrompt()
    {
        if(WatchNearLamp)return WatchLanternQuiet?"E Read the watch lantern's charter":"Watch lantern · Land and leave combat first";
        if(!WatchNearStart)return "";
        if(WatchRunActive)return "E Restart watch duty";
        return WatchRole==WatchLanternRole.Warden&&!WatchHealthy?"Watch · Wait for two healthy guards":
            "E Begin "+(WatchRole==WatchLanternRole.Wayfinder?"wayfinder walk":"warden proof");
    }
    bool InteractWatchLantern()
    {
        if(WatchNearLamp)
        {
            if(!WatchLanternQuiet){Notify("Land and leave combat to read the charter");return true;}
            var role=WatchLanternBook.Role(j.WatchLantern);var site=WatchLanternBook.Site(j.WatchLantern);
            var list=LedgerShell("WatchLanternRecord",WatchLanternBook.RoleName(role),
                (role==WatchLanternRole.Wayfinder?"Four steady lights, one safe path.":"Two living guards, one shielded road.")+
                "\n\n"+(site==WatchLanternSite.Spring?
                    "Suzu leaves the lantern burning for those returning to the spring.":
                    "Kinu leaves the lantern burning for those returning to the wharf."),out _);
            Button(list,"Leave",Close);return true;
        }
        if(!WatchNearStart)return false;
        if(!WatchLanternQuiet||WatchRole==WatchLanternRole.Warden&&!WatchHealthy)
        {Notify("Grounded, quiet start · Wait for fresh guards if needed");return true;}
        watchLanternRun=new(WatchRole,CharterWatchValue(body.Position));
        Notify(WatchLanternObjective());RefreshWatchLantern();return true;
    }
    void WatchLanternMovement(Vector3 before,float dt)
    {
        if(!WatchRunActive)return;
        var run=watchLanternRun!;
        bool way=run.Role==WatchLanternRole.Wayfinder;
        bool eligible=WatchLanternField&&WatchLanternBook.Accepted(j.WatchLantern)&&WatchRole==run.Role&&WatchLanternGround&&
            (!way||!Traveling&&dodge<=0&&!MovementCombat);
        int post=run.Waypoint;
        run.Step(CharterWatchValue(before),CharterWatchValue(body.Position),dt,eligible,
            panel==null&&Flat(body.Position-before).Length()<.40f*dt,WatchHealthy);
        if(run.Complete)
        {
            if(j.ProveWatchLantern(run))
            {
                watchLanternRun=null;SaveJourney();RefreshWatchLantern();
                townPin=new("Suzu · Claim the Watch Lantern Charter",Center(District.Haven));
                Notify("Watch duty proved · Return to Suzu");
            }
            else run.Fail("Duty no longer available.");
        }
        else if(run.Failure.Length>0){Notify(run.Failure);RefreshWatchLantern();}
        else if(run.Waypoint!=post)
        {
            RefreshWatchLantern();
            townPin=new("Watch lantern · Post "+(run.Waypoint+1),CharterWatchPoint(WatchLanternRoute.Waypoints[run.Waypoint]));
            Notify($"Lantern steadied · {run.Waypoint}/4 posts");
        }
    }
    void WatchLanternDefense(Foe f,string label)
    {
        if(!WatchRunActive||!WatchLanternField||!WatchLanternGround||
            !WatchLanternBook.Accepted(j.WatchLantern)||WatchRole!=WatchLanternRole.Warden||
            (f!=hunter&&f!=flanker)||Friendly(f))return;
        if(watchLanternRun!.Defense(f.WorldId,label,CharterWatchValue(body.Position),WatchHealthy))
            Notify(WatchLanternObjective());
    }
    void WatchLanternHud()
    {
        if(!WatchLanternLocal||!WatchRunActive)return;
        var run=watchLanternRun!;
        var point=run.Role==WatchLanternRole.Wayfinder?CharterWatchPoint(WatchLanternRoute.Waypoints[run.Waypoint]):Center(District.Danger);
        if(body.Position.DistanceSquaredTo(point)>35*35)return;
        hud.FieldNotice=(run.Role==WatchLanternRole.Warden&&InDanger(body.Position)&&!Calm?HazardText+" · ":"")+WatchLanternObjective()+(run.Role==WatchLanternRole.Wayfinder&&run.Held>0?
            $"   ·   {run.Held:0.0}/{WatchLanternRoute.HoldSeconds:0.00}s":"");
    }
}
