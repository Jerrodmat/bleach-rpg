using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    static readonly Vector3 westPost = new(-24,0,0);
    static readonly Vector3[] westRings = [new(-21,0,0),new(-27,0,0)];
    WarCapture? capture;
    bool WarActive => capture != null;
    float westUpdate, westHeal;

    void ResetWar()
    {
        capture=null;
        westGuardPlan.Reset();
        westUpdate=0;
    }

    string WarLock => Guest ? "The party leader starts the push." :
        ContractActive ? "Leave the contract in F2 first." :
        !j.Awakened ? "Awaken before joining a faction." :
        j.Allegiance==Banner.None ? "Choose a faction in T to raise its banner." :
        RaidActive ? "Finish the raid before starting a push." :
        j.LocalRift ? "Close the east rift first." :
        practice!=null ? "Leave practice to begin." : "";

    void OpenWar()
    {
        if (duel) return;
        string goal=WarActive ? WarHint().Trim() : WarLock;
        string perk=j.WestHeld ? $"The post restores {WestSupplies} every 30 s while the road is clear." :
            "First claim here earns 30 XP, 20 coins, 1 renown (cap 6) and a permanent supply post.";
        var list=Menu("West watch   /   "+j.RealmName,
            $"Banner   ·   {j.WestBanner}\n{perk}\n\n"+
            $"Hold both circles on the west road for {WarCapture.HoldSeconds} seconds each. Knock enemies clear of red circles or defeat them. Take one at a time or split up. You keep progress if pushed back.\n\n"+
            (WestSolo?"Solo: Dusk commits to one occupied ring at a time. Take the other while clear, then return and fight or push the defender away.\n\n":"")+
            "Enter either circle to help. Pledge before battle to claim the post for your faction. Your banner stays up until you retake the post for another side. Leaving the realm ends the push.\n\n"+goal);
        if (!WarActive && WarLock.Length==0)
            Button(list,(j.WestOwner==j.Allegiance?"Reinforce":"Capture")+" for "+j.FactionName,StartWar);
        if (WarActive && !Guest) Button(list,"Stand down",()=>{Close(); EndWar(false);});
        if(FormationCitationBook.Enabled&&j.Awakened&&!WarActive)Button(list,"Formation citation · Fight beside your banner",OpenFormationCitations);
        if (j.Awakened && !WarActive) Button(list,"Factions   ·   T",OpenFactions);
        Button(list,"Return to the field",Close);
    }

    void StartWar()
    {
        if (duel || WarActive || WarLock.Length>0) return;
        Close();
        StopCourse();
        capture=new WarCapture();
        westGuardPlan.Reset();
        westUpdate=0;
        Notify("West watch   ·   Take both circles");
    }

    string WarHint()
    {
        if (capture==null) return "";
        int next=capture.Percent(0)==100 || (capture.Percent(1)<100 &&
            body.Position.DistanceSquaredTo(westRings[1])<body.Position.DistanceSquaredTo(westRings[0])) ? 1 : 0;
        string defense="";
        if(WestGuardRead() is int held)
        {
            int other=1-held;
            // Route the player only toward an actually unblocked, incomplete
            // ring. Never advertise a safe circle on a predicted AI position.
            if(capture.Blocked(held)&&!capture.Blocked(other)&&capture.Percent(other)<100)next=other;
            defense=$" · Dusk → {(held==0?"Near":"Far")}";
        }
        var offset=Flat(westRings[next]-body.Position).Rotated(Vector3.Up,-yaw);
        int dir=Mathf.PosMod(Mathf.RoundToInt(Mathf.Atan2(offset.X,-offset.Z)*4/Mathf.Pi),8);
        string action=!j.Awakened?"Awaken to help":capture.Blocked(next)?"Clear the ring":
            body.Position.DistanceTo(westRings[next])<=WarCapture.Radius?"Hold position":"Enter ring";
        return $"\nWest watch   {capture.Percent(0)}%  /  {capture.Percent(1)}%"+defense+
            $"\n{action}   {"↑↗→↘↓↙←↖"[dir]}   {Mathf.CeilToInt(offset.Length())} m";
    }

    string WestSupplies => j.WestOwner==Banner.Lantern ? "25 HP and 30 SP" : "40 HP";
    void TickWar(float dt)
    {
        if (duel) return;
        if (capture!=null && !Guest)
        {
            int Occupy(long id,int form,float hp,Vector3 p) =>
                capture.Occupy(id,form,hp,p.DistanceTo(westRings[0]),p.DistanceTo(westRings[1]));
            int allies=Occupy(1,Form,life,body.Position);
            if (OnlineHost) foreach(var (id,m) in PartyMembers)
                if (id!=1) allies |= Occupy(id,m.Form,m.Hp,m.Position);
            int enemies=0;
            foreach(var f in foes)
            {
                if (f.Hp<=0 || f==practice || Friendly(f)) continue;
                for (int i=0;i<2;i++)
                    if (f.A.Pos.DistanceTo(westRings[i])<=3.6f) enemies |= 1<<i;
            }
            capture.Advance(dt,allies,enemies);
            if(WestSolo&&WestDefender is {Hp:>0}&&life>0)
                westGuardPlan.Observe(time,allies,capture.Percent(0),capture.Percent(1));
            else westGuardPlan.Reset();
            if (capture.Won) EndWar(true);
            else if (OnlineHost && (westUpdate-=dt)<=0)
            {
                SendWar(true,false);
                westUpdate=.2f;
            }
        }
        if (capture==null && j.WestHeld && time>=westHeal && life>0 &&
            body.Position.DistanceTo(westPost)<4.5f &&
            (life<MaxLife || j.WestOwner==Banner.Lantern && energy<100) &&
            !foes.Exists(f=>f.Hp>0 && !Friendly(f) && f.A.Pos.DistanceTo(westPost)<7))
        {
            westHeal=time+30;
            bool lantern=j.WestOwner==Banner.Lantern;
            life=Mathf.Min(MaxLife,life+(lantern?25:40));
            if (lantern) energy=Mathf.Min(100,energy+30);
            Pulse(westPost,2,cyan);
            if (messageTime<=0) Notify(j.WestBanner+"   ·   Supplies restored");
        }
        ShowWar();
    }

    void SendWar(bool active,bool won)
    {
        if (!OnlineHost || capture==null) return;
        foreach(long id in PartyMembers.Keys)
            if (id!=1) RpcId(id,nameof(WestReport),j.Realm,active,
                capture.Percent(0),capture.Percent(1),capture.Contested,won,won && capture.Helped(id));
    }

    void EndWar(bool won)
    {
        if (capture==null) return;
        SendWar(false,won);
        FinishPush(won,capture.Helped(1));
    }

    [Rpc(MultiplayerApi.RpcMode.Authority,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void WestReport(int realm,bool active,int near,int far,int enemies,bool won,bool credit)
    {
        if (!Guest || !PartyJoined || Multiplayer.GetRemoteSenderId()!=1 || realm!=j.Realm) return;
        if (!active) { FinishPush(won,credit); return; }
        if (capture==null) Notify("West watch   ·   Help take the circles");
        capture ??= new WarCapture();
        capture.Mirror(near,far,enemies);
    }

    void FinishPush(bool won,bool credit)
    {
        ResetWar();
        if (!won) { Notify("West watch   ·   Stood down"); return; }
        Pulse(westPost,2.4f,cyan);
        audio.Play(AnimeSfxKind.KidoChime,1.25f,-6);
        if (!credit) { Notify("Watch secured   ·   Enter a circle next time to earn credit"); return; }
        if (j.Allegiance==Banner.None) { Notify("Watch secured   ·   Pledge in T to claim a post"); return; }
        Progress(j.ClaimWest());
    }
}
