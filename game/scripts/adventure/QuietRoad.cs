using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    const string QuietRoadTitle="The Quiet Road";
    static readonly Color QuietRoadGold=new("ffd398"),QuietRoadMint=new("a6f4dc");
    Foe? quietRoadPatrol;
    QuietRoadRun? quietRoadRun;
    Node3D? quietRoadStart,quietRoadExit,quietRoadLure,quietRoadEcho,quietRoadTraveler;
    bool QuietRoadLive=>j.Realm==2&&j.QuietRoadAvailable&&!duel&&!Online&&!OnlineBusy&&!inDojo;
    bool QuietRoadFree=>QuietRoadLive&&!HasFieldActivity&&invader==null&&!Participating;
    bool QuietRoadQuiet=>QuietRoadFree&&CanReadHere;
    static Vector3 QuietPoint(System.Numerics.Vector3 p)=>new(p.X,p.Y,p.Z);
    static System.Numerics.Vector3 QuietValue(Vector3 p)=>new(p.X,p.Y,p.Z);
    QuietRoadRoute QuietRoute=>new(quietRoadPatrol?.WorldId??0);
    bool QuietPatrol(Foe f)=>f.WorldId is 1 or 2 && !f.Boss&&!f.FieldGuard&&f.ContractKind<0&&
        f.InvasionRole==RiftPhase.Quiet&&!Friendly(f);
    bool QuietFresh(Foe f)=>QuietPatrol(f)&&f.Hp==f.Max&&f.Max>0&&f.Windup<=0;

    Node3D QuietRoadMarker(string name,Color tint)
    {
        var root=new Node3D{Name=name,Visible=false};
        worldActors.AddChild(root);
        root.AddChild(new MeshInstance3D{
            Mesh=new TorusMesh{InnerRadius=1.28f,OuterRadius=1.36f,Rings=24,RingSegments=8},
            Position=Vector3.Up*.095f,MaterialOverride=Glow(tint),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        for(int i=0;i<3;i++)
        {
            var v=Vector3.Forward.Rotated(Vector3.Up,Mathf.Tau*i/3);
            root.AddChild(new MeshInstance3D{Mesh=new PrismMesh{Size=new(.21f,.55f,.21f)},
                Position=v*1.35f+Vector3.Up*.28f,MaterialOverride=Glow(tint),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
        var tag=Actor.Label(root,name,1.72f,tint);tag.VisibilityRangeEnd=25;tag.FontSize=30;
        return root;
    }

    void BuildQuietRoad()
    {
        quietRoadRun=null;quietRoadPatrol=null;
        quietRoadStart=quietRoadExit=quietRoadLure=quietRoadEcho=quietRoadTraveler=null;
        if(!QuietRoadLive)return;
        quietRoadStart=QuietRoadMarker("Quiet Road · Start",QuietRoadGold);
        quietRoadExit=QuietRoadMarker("Quiet Road · Safe crossing",QuietRoadMint);
        quietRoadLure=QuietRoadMarker("Quiet Road · Draw it here",QuietRoadGold);
        // No new NPC/foe; a small wandering echo at the existing Moonwell
        // records the chosen non-lethal outcome after the return.
        quietRoadEcho=new Node3D{Name="SavedQuietRoadEcho",Position=new(90,0,35),Visible=false};
        worldActors.AddChild(quietRoadEcho);
        quietRoadEcho.AddChild(new MeshInstance3D{
            Mesh=new SphereMesh{Radius=.19f,Height=.44f},Position=Vector3.Up*.72f,
            MaterialOverride=Glow(QuietRoadMint),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        var echoTag=Actor.Label(quietRoadEcho,"",1.32f,QuietRoadMint);echoTag.Name="EchoTag";
        echoTag.VisibilityRangeEnd=14;echoTag.FontSize=28;
        quietRoadTraveler=new Node3D{Name="TravelingQuietRoadEcho",Visible=false};
        worldActors.AddChild(quietRoadTraveler);
        quietRoadTraveler.AddChild(new MeshInstance3D{
            Mesh=new SphereMesh{Radius=.24f,Height=.68f},MaterialOverride=Glow(QuietRoadMint),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        quietRoadTraveler.AddChild(new MeshInstance3D{
            Mesh=new TorusMesh{InnerRadius=.27f,OuterRadius=.30f,Rings=20,RingSegments=8},
            Position=Vector3.Up*.11f,MaterialOverride=Glow(QuietRoadGold),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        RefreshQuietRoad();
    }

    void SelectQuietPatrol()
    {
        if(quietRoadRun!=null)return;
        // Keep the same patrol between retries, even while it is wounded.
        // Changing allegiance cannot force a friendly patrol to be attacked.
        if(quietRoadPatrol!=null&&foes.Contains(quietRoadPatrol)&&QuietPatrol(quietRoadPatrol))return;
        quietRoadPatrol=foes.Where(QuietPatrol)
            .OrderBy(f=>QuietFresh(f)?0:1).ThenBy(f=>f.A.Pos.DistanceSquaredTo(body.Position)).FirstOrDefault();
    }

    // A wounded living watcher's health does not regenerate on an ordinary
    // retreat. Keep the current choice on normal retries; Nima can explicitly
    // direct the player to the other intact, quiet hostile road instead.
    bool QuietWatcherWounded=>quietRoadPatrol is {} f&&QuietPatrol(f)&&f.Hp>0&&f.Hp<f.Max;
    Foe? QuietAlternateRoad()=>quietRoadRun==null&&QuietWatcherWounded?
        foes.FirstOrDefault(f=>f!=quietRoadPatrol&&QuietFresh(f)&&!Engaged(f)):null;
    string QuietWoundedHint()=>QuietAlternateRoad()!=null?
        "Watcher wounded · Return to Nima for the other road":
        "Watcher wounded · Leave and return to Hueco Mundo";

    void RefreshQuietRoad()
    {
        if(!IsInstanceValid(quietRoadStart))return;
        if(!QuietRoadLive||!j.QuietRoadAccepted)
        {
            quietRoadStart!.Hide();quietRoadExit!.Hide();quietRoadLure!.Hide();
        }
        else
        {
            SelectQuietPatrol();
            var route=QuietRoute;
            quietRoadStart!.Visible=route.Valid;
            quietRoadExit!.Visible=route.Valid&&quietRoadRun is {Mode:QuietRoadStage.Stealth,Started:true};
            quietRoadLure!.Visible=route.Valid&&quietRoadRun is {Mode:QuietRoadStage.Lure,Burst:true};
            if(route.Valid)
            {
                quietRoadStart.Position=QuietPoint(route.Start);
                quietRoadExit.Position=QuietPoint(route.Exit);
                quietRoadLure.Position=QuietPoint(route.Lure);
            }
        }
        if(quietRoadTraveler!=null)
        {
            // Visible echo travels beside you when hidden; on a diversion
            // it waits on the outer flank, opposite the inner lure ring.
            // The art remembers the *actual* earned proof at the exit;
            // it does not resolve the encounter or spawn an enemy.
            quietRoadTraveler.Visible=QuietRoadLive&&QuietRoute.Valid&&
                (quietRoadRun!=null||j.QuietRoadProven);
            if(quietRoadTraveler.Visible)
            {
                var route=QuietRoute;
                var point=j.QuietRoadProven?QuietPoint(route.Exit):
                    quietRoadRun is {Mode:QuietRoadStage.Stealth}?
                        body.Position+Vector3.Right.Rotated(Vector3.Up,yaw)*.78f:
                        QuietPoint(route.Home+route.Outward*3-System.Numerics.Vector3.UnitZ*4);
                quietRoadTraveler.Position=point+Vector3.Up*(1.16f+.11f*Mathf.Sin(WorldTime*3));
            }
        }
        if(quietRoadEcho!=null)
        {
            quietRoadEcho.Visible=QuietRoadLive&&j.QuietRoadComplete;
            if(quietRoadEcho.Visible)
            {
                var tag=quietRoadEcho.GetNode<Label3D>("EchoTag");
                tag.Text=j.QuietRoad==QuietRoadStage.StealthComplete?"◆ A silent passage":"◆ A borrowed voice";
            }
        }
    }

    void OfferQuietRoad(VBoxContainer list,int realm,int step)
    {
        if(realm!=2||step!=2||!QuietRoadQuiet)return;
        if(!IsInstanceValid(quietRoadStart))BuildQuietRoad();
        Button(list,(j.QuietRoadComplete?"Remember · ":"Optional journey · ")+QuietRoadTitle,OpenQuietRoad);
    }

    void OpenQuietRoad()
    {
        if(!QuietRoadQuiet||NearFieldSite()!=2){Close();return;}
        var stage=j.QuietRoad;
        string text=stage switch{
            QuietRoadStage.StealthProof=>"The little echo passed the living watcher without a sound. No mask broke; no hunger was fed.",
            QuietRoadStage.LureProof=>"You borrowed the watcher's hunger and led it off the path without hurting it. The echo crossed in the quiet left behind.",
            QuietRoadStage.StealthComplete=>"The echo rests beside the well. It remembers how you walked past a living Hollow without changing the road.",
            QuietRoadStage.LureComplete=>"The echo rests beside the well. It remembers that a loud spirit can choose to protect instead of consume.",
            _=>"A small wandering echo cannot cross a Dune Stalker's road. I need the patrol alive. Choose to slip past it or draw it back toward you. This is not a bounty.\n\n"+
                "Silent passage: start at the road ring; press R once to suppress pressure. Walk within 7 m of the actual watcher without being detected, then to the far mint ring in the same suppression. Stay on the ground.\n\n"+
                "Diversion: start at the same ring; press R once and approach the patrol from the inner side. Press R again within 6 m to stagger it with your pressure, not your sword. Retreat to the amber ring and let the live, unhurt patrol follow you away from the passage.\n\n"+
                "The little echo travels with a silent walker, or waits on the outer flank while a diversion draws the watcher inward. Return here once for 75 XP and 30 coins. You can retry or change your choice."
        };
        if(j.QuietRoadAccepted&&QuietWatcherWounded)
            text+="\n\n"+QuietWoundedHint()+". No killing blow is needed.";
        var page=Menu("Nima   /   "+QuietRoadTitle,text);
        if(j.QuietRoadProven)
            Button(page,"Bring the echo to the well · 75 XP / 30 coins",()=>{
                if(!QuietRoadQuiet||NearFieldSite()!=2){Close();return;}
                string reward=j.ClaimQuietRoad();Close();if(reward.Length==0)return;
                RefreshQuietRoad();Pulse(keeper.Pos,2.2f,QuietRoadMint,.7f);
                audio.Play(AnimeSfxKind.KidoChime,1.26f,-9);
                Progress(reward);OpenQuietRoad();
            });
        else if(!j.QuietRoadComplete)
        {
            void Choose(QuietRoadStage mode)
            {
                if(!QuietRoadQuiet||NearFieldSite()!=2||!j.ChooseQuietRoad(mode)){Close();return;}
                quietRoadRun=null;SelectQuietPatrol();RefreshQuietRoad();
                Progress("Quiet Road accepted · No attack is required");
                if(QuietRoute.Valid)SetTownPin("Quiet Road · Start",QuietPoint(QuietRoute.Start));
                else {Close();Notify("Wait for an unfriendly road patrol");}
            }
            Button(page,"Silent passage · Suppress and slip past",()=>Choose(QuietRoadStage.Stealth));
            Button(page,"Diversion · Burst and draw it away",()=>Choose(QuietRoadStage.Lure));
            if(j.QuietRoadAccepted&&QuietAlternateRoad() is {} alternate)
            {
                string road=alternate.WorldId==1?"west":"east";
                Button(page,"Keep your choice · Use the other "+road+" road",()=>{
                    if(!QuietRoadQuiet||NearFieldSite()!=2||!j.QuietRoadAccepted||
                        QuietAlternateRoad()!=alternate){Close();return;}
                    quietRoadPatrol=alternate;
                    RefreshQuietRoad();
                    SetTownPin("Quiet Road · Start",QuietPoint(QuietRoute.Start));
                });
            }
        }
        Button(page,"Return to field",Close);
    }

    string QuietRoadPrompt()
    {
        if(!QuietRoadLive||!j.QuietRoadAccepted||!QuietRoute.Valid||!QuietRoute.NearStart(QuietValue(body.Position)))return "";
        if(quietRoadRun!=null)return "E Reset the Quiet Road";
        if(QuietWatcherWounded)return QuietWoundedHint();
        if(quietRoadPatrol==null||!QuietFresh(quietRoadPatrol)||Engaged(quietRoadPatrol)||!QuietRoadQuiet)
            return "Quiet Road · Wait for a fresh, quiet patrol";
        return "E Begin "+(j.QuietRoad==QuietRoadStage.Stealth?"silent passage":"diversion");
    }
    bool InteractQuietRoad()
    {
        if(QuietRoadPrompt().Length==0)return false;
        if(quietRoadRun!=null){FailQuietRoad("Passage reset · Begin again at the ring");return true;}
        if(!QuietRoadQuiet||quietRoadPatrol==null||!QuietFresh(quietRoadPatrol)||Engaged(quietRoadPatrol)||!body.IsOnFloor())
        {Notify(QuietWatcherWounded?QuietWoundedHint():"Wait for the live patrol to settle");return true;}
        quietRoadRun=new(j.QuietRoad,QuietRoute,time,life);
        Notify("R · Suppress before leaving the starting ring");
        return true;
    }

    void FailQuietRoad(string why)
    {
        quietRoadRun=null;RefreshQuietRoad();
        if(QuietRoadLive)Notify(why);
    }

    void QuietRoadBurst(Foe foe)
    {
        // Called only after ToggleReiatsu() actually staggered this ordinary
        // foe, never from a raw input, UI button, simulated hit or damage.
        if(quietRoadRun is not {Started:true,Burst:false,Mode:QuietRoadStage.Lure} run||
            foe!=quietRoadPatrol||!QuietFresh(foe)||!QuietRoadFree||
            !run.Route.Contains(QuietValue(body.Position))||!ClearTownPath(body.Position,foe.A.Pos)||
            run.Route.Projection(QuietValue(body.Position))>=run.Route.Projection(QuietValue(foe.A.Pos))-.4f)return;
        run.MarkBurst(time,QuietValue(foe.A.Pos));RefreshQuietRoad();
        Notify("Patrol staggered · Retreat to the amber ring while it follows");
    }

    void TickQuietRoad()
    {
        // Bone Choir can be defeated without rebuilding the current realm.
        if(QuietRoadLive&&!IsInstanceValid(quietRoadStart))BuildQuietRoad();
        RefreshQuietRoad();
        if(quietRoadRun is not {} run)return;
        if(!QuietRoadFree||!j.QuietRoadAccepted||j.QuietRoad!=run.Mode||
            quietRoadPatrol is not {} f||!foes.Contains(f)||!QuietPatrol(f)||
            life<=0||body.Position.DistanceSquaredTo(QuietPoint(run.Route.Home))>24*24)
        {FailQuietRoad("Passage ended · Return to the starting ring");return;}
        if(f.Hp!=f.Max||f.Max<=0||life<run.PreviousLife-.05f)
        {FailQuietRoad("The passage must remain unharmed · Try again");return;}
        run.PreviousLife=life;
        var pos=QuietValue(body.Position);var enemy=QuietValue(f.A.Pos);
        if(time>run.Deadline||!run.Route.Contains(pos)||Flying||AirWalking)
        {FailQuietRoad("The echo lost your trail · Start again on the ground");return;}
        if(!run.Started)
        {
            if(!run.Route.NearStart(pos)){FailQuietRoad("Suppress at the starting ring first");return;}
            if(reiatsu.Hidden>0&&body.IsOnFloor()){run.Begin(time);RefreshQuietRoad();}
            return;
        }
        bool visible=ClearTownPath(body.Position,f.A.Pos);
        bool engaged=Engaged(f);
        if(!run.Burst)
        {
            if(reiatsu.Hidden<=0||engaged||f.Windup>0)
            {FailQuietRoad("The watcher noticed the echo · Try again");return;}
            if(run.Mode==QuietRoadStage.Stealth&&body.IsOnFloor()&&
                run.Route.Witness(pos,enemy,DetectionRadius(f),visible,engaged))run.Witness();
            if(run.Mode==QuietRoadStage.Stealth&&run.Witnessed&&run.Route.NearExit(pos)&&body.IsOnFloor())
                CompleteQuietRoad(run);
            return;
        }
        if(reiatsu.Loud<=0){FailQuietRoad("The borrowed pressure faded · Try again");return;}
        if(body.IsOnFloor()&&run.Route.DrawnAway(pos,enemy,run.BurstEnemy,engaged,visible))
            CompleteQuietRoad(run);
    }

    void CompleteQuietRoad(QuietRoadRun run)
    {
        if(!j.ProveQuietRoad(run.Mode))return;
        quietRoadRun=null;RefreshQuietRoad();
        Pulse(body.Position,1.8f,QuietRoadMint,.65f);
        audio.Play(AnimeSfxKind.KidoChime,1.22f,-9);
        if(townPin==null||townPin.Value.Name=="Quiet Road · Start")
            townPin=new("Nima · Return the echo",Center(District.Haven));
        Progress(run.Mode==QuietRoadStage.Stealth?
            "Silent passage proved · The patrol is unharmed · Return to Nima":
            "Diversion proved · The patrol is unharmed · Return to Nima");
    }

    void QuietRoadFieldHud()
    {
        if(!QuietRoadLive||!j.QuietRoadAccepted||!QuietRoute.Valid||hud.FieldAlert||
            body.Position.DistanceSquaredTo(QuietPoint(QuietRoute.Home))>30*30)return;
        hud.Zone=QuietRoadTitle;
        hud.FieldNotice=quietRoadRun switch{
            null=>QuietWatcherWounded?QuietWoundedHint():
                quietRoadPatrol!=null&&QuietFresh(quietRoadPatrol)?"E at the gold starting ring":"Let the road patrol recover",
            {Started:false}=>"R · Suppress at the starting ring",
            {Mode:QuietRoadStage.Stealth,Witnessed:false}=>$"Pass near the living patrol · Hidden {reiatsu.Hidden:0.0}s",
            {Mode:QuietRoadStage.Stealth}=>$"Reach the mint ring · Hidden {reiatsu.Hidden:0.0}s",
            {Burst:false}=>$"Approach from inside · R again within 6 m",
            _=>$"Retreat to amber ring · Wait for pursuit {reiatsu.Loud:0.0}s"
        };
    }
}
