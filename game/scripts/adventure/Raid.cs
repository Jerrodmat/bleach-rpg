using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    static readonly Vector3 RaidSite=new(0,0,57);
    const float RaidRadius=SignatureProgress.Radius;
    string RaidName=>raid.Dread?RaidProgress.DreadName(j.Realm):"The Bell Eater";
    readonly HashSet<long> raidContributors=new();
    Foe? raidBoss;
    bool RaidActive=>raidBoss!=null;
    RaidProgress raid=new();
    float raidSync, raidAbandon, sentRaidHeight, nextHeightSync;
    readonly record struct RaidView(RaidPhase Phase,bool Second,bool Relay,int Lights,float Until,int Round,int Echo);
    RaidView raidView;

    bool InRaid(Vector3 pos)=>Flat(pos-RaidSite).LengthSquared()<=RaidRadius*RaidRadius;
    bool DreadThreat(RaidPhase phase,int beat,Vector3 pos)=>
        RaidProgress.Threat(j.Realm,phase,beat,pos.X-RaidSite.X,pos.Z-RaidSite.Z);
    bool RaidVulnerable(Vector3 pos)=>RaidActive&&raidView.Phase==RaidPhase.Exposed&&
        (!raid.Dread||WorldTime<raidView.Until)&&InRaid(pos);
    int RaidDamage(int raw,Vector3 pos,long participant=1)
    {
        if(raidBoss is not {} f || !RaidVulnerable(pos))return 0;
        int dealt=raid.Damage(f.Hp,f.Max,raw);
        if(dealt>0)raidContributors.Add(participant);
        return dealt;
    }
    string? RaidLock=>Guest?"Only the party leader can call the Bell Eater.":
        ContractActive?"Leave the contract in F2 first.":
        j.Cleared<=j.Realm?$"Defeat {j.BossName} in this realm first.":
        WarActive?"Finish the faction battle first.":
        j.LocalRift?"Close the east rift first.":
        PartyMembers.Count>1&&!PartyReady?"Everyone must ready up in O.":null;

    void OpenRaid()
    {
        if(duel)return;
        string reward=j.RaidCleared?"Encore   ·   8 coins":"First clear   ·   30 coins, rank 2 trophy and fast return to Nao";
        var list=Menu("South raid   /   "+RaidName,
            "Enter the gold circle on the south road. Touch both seals in sequence alone or hold them together with allies. If you miss, one person can link both on the retry.\n\n"+
            "Avoid the waves and attack when the shield falls. At half health the seals turn. A normal solo Bell Eater answers your position once with a second, painted wave before the shield falls. Together those two hits carry the old one-wave damage. Party, oath and Dread rules are unchanged. Stay inside at victory for credit.\n\n"+
            (raid.Dread?DreadRules:reward+(j.Level<100?(j.RaidCleared?" · 12 XP":" · 65 XP"):""))+
            "\n"+(RaidActive?RaidHint():RaidLock??"Wins   "+j.RaidWins)+
            (factionOath is {} oath?"\n"+oath.Hint(raid.Second,j):""));
        if(RaidActive&&!Guest)Button(list,"End raid",()=>{Close();EndRaid(false);});
        else if(!RaidActive&&RaidLock==null)Button(list,"Call the Bell Eater",()=>StartRaid(false));
        if(PetalAvailable)OfferPetalBreak(list);
        if(!RaidActive)Button(list,"Dread raid   /   "+RaidProgress.DreadName(j.Realm)+"   ·   2–3 players",OpenDread);
        Button(list,"Faction oaths   /   Solo mastery",OpenFactionOaths);
        Button(list,"Boss trophies   /   "+j.Trophy.Name,OpenTrophies);
        Button(list,"Return to field",Close);
    }

    string? DreadLock=>RaidLock??(j.Cleared<3?"Defeat all three story guardians first.":
        !j.RaidCleared?"Defeat the Bell Eater here first.":null);
    string DreadRules=>$"After each wave, dodge one attack from {j.BossName}. Below half health, dodge two. Red zones hit at every height.\n\n"+
        $"You get {RaidProgress.MaxRounds} openings of {RaidProgress.Opening} s per half. An empty arena ends the fight after 3 s. Deal damage and finish inside for credit.";
    void OpenDread()
    {
        var list=Menu("Dread   /   "+RaidProgress.DreadName(j.Realm),
            $"Bring 2–3 high-level fighters or an optimized level 100 build.\n"+
            $"{RaidProgress.Health(j.Realm,true):N0} HP   ·   +{RaidProgress.DreadAllyPercent}% per ally   ·   {RaidProgress.DreadWaveDamage(j.Realm)} damage per wave\n\n"+
            DreadRules+$"\n\n{RaidProgress.DreadCoins} coins per clear"+(j.Level<100?$" · {RaidProgress.DreadXp} XP":"")+
            (j.TrophyRank(j.Realm)<5?"   ·   Upgrade "+new BossTrophy(j.Realm+1,1).Name:"   ·   Trophy maxed")+
            "\n"+DreadLock);
        if(DreadLock==null)Button(list,"Start Dread raid",()=>StartRaid(true));
        if(OfferHymnRefrain)Button(list,"Solo   /   Violet Refrain",OpenHymnRefrain);
        Button(list,"Back to South raid",OpenRaid);
    }

    void StartRaid(bool dread,bool oath=false)
    {
        if(duel||RaidActive||(dread?DreadLock:RaidLock)!=null)return;
        if(oath&&(dread||FactionOathLock()!=null))return;
        Close();
        StopCourse();
        EndPractice();
        SpawnRaid(dread,!dread&&!oath&&!Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1);
        factionOath=oath?new FactionOathRun(j.Allegiance,j.Route,j.Realm):null;
        raidAbandon=time+75;
        PublishRaid();
    }

    void SpawnRaid(bool dread,bool responsive=false)
    {
        raid=new(j.Realm,dread,responsive);
        var actor=new Actor(worldActors,3,RaidName,true,true){Pos=RaidSite};
        if(dread)actor.DressGuardian(j.Realm);
        raidBoss=new(actor,RaidSite,RaidProgress.Health(j.Realm,dread),false){WorldId=10};
        foes.Add(raidBoss);
        BuildRaidArena();
        Notify("Raid   ·   Follow the south road to the gold circle");
    }

    void ResetRaid()
    {
        petalRead=null;
        factionOath=null;
        hymnRefrain=null;
        if(raidBoss is not {} f)return;
        ForgetFoe(f);
        if(pursuitTarget==f){pursuitTarget=null;chasing=false;pursuitOffset=Vector3.Zero;}
        foes.Remove(f);
        f.A.Root.QueueFree();
        raidArena.QueueFree();
        raidBoss=null;
        raidContributors.Clear();
        raid=new();
        raidView=default;
    }

    void EndRaid(bool won,bool expired=false)
    {
        if(!RaidActive||Guest)return;
        bool Credit(long id,float hp,Vector3 pos)=>won&&hp>0&&InRaid(pos)&&(!raid.Dread||raidContributors.Contains(id));
        foreach(var (id,m) in PartyMembers)
            if(id!=1)RpcId(id,nameof(RaidResult),j.Realm,won,Credit(id,m.Hp,m.Position),expired);
        FinishRaid(won,Credit(1,life,body.Position),expired);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void RaidResult(int realm,bool won,bool credit,bool expired)
    {
        if(!Guest||!PartyJoined||Multiplayer.GetRemoteSenderId()!=1||realm!=j.Realm||!RaidActive)return;
        FinishRaid(won,credit,expired);
    }

    void FinishRaid(bool won,bool credit,bool expired)
    {
        bool dread=raid.Dread;
        var oath=factionOath;
        bool petals=petalRead?.Won==true;
        ResetRaid();
        if(!won){Notify(expired?"Final opening missed   ·   Dread raid failed":"Raid ended   ·   Try again anytime");return;}
        Pulse(RaidSite,6,cyan);
        audio.Play(AnimeSfxKind.KidoChime);
        if(credit&&j.Awakened)
        {
            string reward=j.WinRaid(dread);
            if(oath!=null&&!dread&&!Online&&!OnlineBusy)
            {
                string proof=j.ClaimFactionOath(oath);
                reward+=" · "+(proof.Length>0?proof:"Oath not fulfilled · normal raid reward kept");
            }
            Progress(petals?reward+" · Petal Break complete":reward);
        }
        else Notify(dread?"Raid assist   ·   Deal damage and finish inside for credit":"Raid assist   ·   Awaken and finish inside for credit");
    }

    void RaidHit(Foe f)
    {
        if(f!=raidBoss||Guest)return;
        if(f.Hp<=0){EndRaid(true);return;}
        if(f.Hp<=f.Max/2&&!raid.Second){
            if(exchange?.Enemy==f)EndExchange(true);
            raid.BeginSeals(time,true);
            PublishRaid();
        }
        raidSync=0;
    }

    void TickRaid(float dt)
    {
        if(raidBoss is not {} f)return;
        if(exchange?.Enemy==f){DrawRaid();return;}
        int players=0,mask=0;
        var nearest=Vector3.Zero;
        float best=float.MaxValue;
        void Check(Vector3 p)
        {
            if(!InRaid(p))return;
            players++;
            float distance=f.A.Pos.DistanceSquaredTo(p);
            if(distance<best){nearest=p;best=distance;}
            for(int side=0;side<2;side++)
                if(p.DistanceSquaredTo(SealSite(side))<=SealRadius*SealRadius)mask|=1<<side;
        }
        if(life>0)Check(body.Position);
        foreach(var (id,m) in PartyMembers)if(id!=LocalId&&m.Hp>0)Check(m.Position);
        var start=f.A.Pos;
        if(!Guest){
            if(players>0)raidAbandon=time+(raid.Dread?3:18);
            else if(time>=raidAbandon){EndRaid(false);return;}
            // Seals stay on the floor. The Bell Eater follows the closest
            // participant vertically while vulnerable, then locks its wave.
            float y=raid.Phase==RaidPhase.Exposed && players>0 ? nearest.Y : 0;
            if(raid.Phase is RaidPhase.Seals or RaidPhase.Exposed &&
                AerialProgress.Pursue(true,start.Y,y)){
                float gap=Mathf.Abs(start.Y-y);
                float step=AerialProgress.ChaseDistance(gap,dt,gap>7);
                f.A.Pos=RaidSite+Vector3.Up*Mathf.MoveToward(start.Y,Mathf.Clamp(y,0,TraversalCeiling),step);
            }
            int beat=raid.Beat;
            bool wasReply=raid.ReplyActive;
            // Solo mode uses the same actual planar position sampled for
            // damage below. This is the end of the first committed warning.
            float radial=players==1?Flat(nearest-RaidSite).Length():float.PositiveInfinity;
            var blast=raid.Tick(time,players,mask,radial);
            if(raid.Phase==RaidPhase.Failed){EndRaid(false,true);return;}
            if(blast.HasValue){
                float beforeWave=life;
                float radius=blast==RaidPhase.Retreat?5:RaidRadius;
                bool ring=blast==RaidPhase.Gather;
                int damage=raid.Impact(blast.Value,wasReply||raid.ReplyActive,wasReply);
                var origin=blast==RaidPhase.Seals?RaidSite:f.A.Pos;
                if(raid.Dread){
                    bool Threat(Vector3 p)=>DreadThreat(blast.Value,beat,p);
                    if(Threat(body.Position))Hurt(damage,f);
                    // Same real host parry and one same-tick Shelter token
                    // as PartyBlast. Never skip a different beat or expand
                    // the original full-height threat geometry.
                    long protectedAlly=OnlineHost?ShelterAlly(f,m=>Threat(m.Position)):0;
                    foreach(var (id,m) in PartyMembers)
                        if(id!=1&&id!=protectedAlly&&Threat(m.Position))HitPartyMember(id,m,f,damage);
                }
                else if(OnlineHost)PartyBlast(f,origin,radius,ring,damage,blast==RaidPhase.Retreat);
                else if(InsideBlast(body.Position,origin,radius,ring))LauncherHit(f,damage,blast==RaidPhase.Retreat);
                if(factionOath is {} oath&&!raid.Dread&&(blast is RaidPhase.Retreat or RaidPhase.Gather))
                    oath.ResolveWave(raid.Second,!Online&&life>0&&InRaid(body.Position)&&life>=beforeWave);
            }
            if(petalRead!=null)ReadPetalWave(blast);
            if(CurrentRaidView!=raidView || time>=raidSync ||
                f.A.Pos.Y!=sentRaidHeight && time>=nextHeightSync)PublishRaid();
        }else f.A.Pos=start.Lerp(f.Destination,1-Mathf.Exp(-dt*24));
        BossMotion(f,(f.A.Pos-start)/dt);
        if(raid.Dread)f.A.AnimateGuardian(j.Realm,WorldTime,raidView.Phase!=RaidPhase.Exposed);
        var axis=Flat(nearest-RaidSite);
        if(axis.LengthSquared()>.01f)f.A.Root.Rotation=Vector3.Up*Mathf.LerpAngle(f.A.Root.Rotation.Y,Facing(axis),1-Mathf.Exp(-dt*8));
        f.A.Pose(WorldTime,dt,false);
        DrawRaid();
    }

    RaidView CurrentRaidView=>new(raid.Phase,raid.Second,raid.Relay,raid.Lights,raid.Until,raid.Round,raid.Echo);

    void PublishRaid()
    {
        if(raidBoss is not {} f)return;
        SetRaidView(CurrentRaidView);
        raidSync=time+.65f;
        nextHeightSync=time+.08f;
        sentRaidHeight=f.A.Pos.Y;
        // Periodic full state admits late joiners without replaying earlier waves.
        foreach(long id in PartyMembers.Keys)
            if(id!=1)RpcId(id,nameof(RaidState),j.Realm,f.Hp,(int)raid.Phase,raid.Second,raid.Relay,raid.Lights,raid.Until,f.A.Pos.Y,
                raid.Dread,raid.Round,raid.Echo);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void RaidState(int realm,int hp,int phase,bool second,bool relay,int lights,float until,float height,bool dread,int round,int echo)
    {
        if(!Guest||!PartyJoined||Multiplayer.GetRemoteSenderId()!=1||realm!=j.Realm||
            !Enum.IsDefined((RaidPhase)phase)||!float.IsFinite(until)||hp<1||hp>RaidProgress.Health(realm,dread)||
            round is <0 or >RaidProgress.MaxRounds||echo is <0 or >1||RaidActive&&raid.Dread!=dread||
            (RaidPhase)phase==RaidPhase.Echo&&(!dread||round==0)||
            !float.IsFinite(height)||height is <0 or >TraversalCeiling)return;
        if(raidBoss==null)SpawnRaid(dread);
        if(raidBoss!.Hp>hp){
            raidBoss.A.React(1,false);
            if(InRaid(body.Position)){
                int dealt=raidBoss.Hp-hp;
                DamageNumber(raidBoss,dealt,dealt>=30);
            }
        }
        raidBoss.Hp=hp;
        raidBoss.Destination=RaidSite+Vector3.Up*height;
        if((RaidPhase)phase is RaidPhase.Retreat or RaidPhase.Gather)raidBoss.A.Pos=raidBoss.Destination;
        SetRaidView(new((RaidPhase)phase,second,relay,lights,until,round,echo));
    }
}
