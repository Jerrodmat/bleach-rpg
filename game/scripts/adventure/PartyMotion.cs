using Godot;

namespace Adventure;

public partial class Expedition
{
    static bool ValidHp(float health,float max)=>max is >=1 and <=2000 && health>=0 && health<=max;
    static bool ValidPartyPos(Vector3 pos)=>pos.IsFinite() && Mathf.Abs(pos.X)<=WorldArt.Limit && Mathf.Abs(pos.Z)<=WorldArt.Limit && pos.Y is >=-5 and <=TraversalCeiling+.01f;

    void TickParty(float dt)
    {
        if(!Online||partyStage==null)return;
        partyClock+=dt;
        if(!PartyJoined){
            if(partyClock>20)LeaveOnline("No response from the party leader.");
            return;
        }
        if(OnlineHost&&awaitingHello.Count>0){
            foreach(var id in awaitingHello.Where(kv=>kv.Value<partyClock).Select(kv=>kv.Key).ToArray()){
                awaitingHello.Remove(id);
                Multiplayer.MultiplayerPeer.DisconnectPeer((int)id);
            }
        }
        if(partyClock>=partySendAt){
            partySendAt=partyClock+.05f;
            SyncPartyPlayer();
            partyStrip?.QueueRedraw();
            if(InPartyMenu&&partyRoster!=null)partyRoster.Text=RosterText();
        }
        foreach(var (id,m) in companions){
            if(id==LocalId||m.Model is not {} model)continue;
            var delta=m.Position-model.Pos;
            var velocity=delta.LimitLength(1)*15;
            model.Pos=delta.LengthSquared()>81?m.Position:model.Pos.Lerp(m.Position,1-Mathf.Exp(-dt*18));
            model.Root.Rotation=Vector3.Up*Mathf.LerpAngle(model.Root.Rotation.Y,m.Facing,1-Mathf.Exp(-dt*22));
            model.VerticalSpeed=velocity.Y;
            model.LocalMotion=Flat(velocity).Rotated(Vector3.Up,-m.Facing);
            model.Dashing=m.Sprinting;model.InAir=m.Air;
            TickReplicaRelease(m,dt);
            model.Pose(partyClock,dt,Flat(delta).LengthSquared()>.012f,m.Guarding);
            Follow(ref m.Follower,m.Companion,partyStage,model.Pos,m.Facing,m.Hidden,dt);
        }
        if(rallyFlag!=null&&partyClock>=rallyUntil){rallyFlag.QueueFree();rallyFlag=null;}
        TickSharedStory(dt);
    }

    void SyncPartyPlayer()
    {
        var me=companions[LocalId];
        if(me.Trophy!=j.Trophy||me.Standing!=j.PatrolIdentity||me.Level!=j.CombatLevel||me.Form!=Form||me.Cleared!=j.Cleared||me.Style!=swordStyle||
            me.Name!=wardrobe.Name||me.Look!=CurrentLook||me.BasicBonus!=j.Stats.Bonus(Discipline.Zanjutsu)||
            me.ArtBonus!=j.Stats.Bonus(Discipline.Arts)||me.TrainingSignature!=j.ActiveSignature||
            me.AirBonus!=j.Stats.Bonus(Discipline.Hoho)||me.CounterBonus!=j.Stats.Bonus(Discipline.Hakuda)){
            var profile=LocalPartyMember();
            profile.Ready=me.Ready;
            companions[LocalId]=me=profile;
            if(OnlineHost){
                foreach(long peer in companions.Keys)if(peer!=1)SendMember(peer,1,me);
            }else SendProfile();
        }
        me.Position=body.Position;me.Facing=player.Root.Rotation.Y;
        me.Hp=life;me.MaxHp=MaxLife;me.Hidden=reiatsu.Hidden>0;
        int flags=(guard?1:0)|(player.Dashing?2:0)|(player.InAir?4:0)|(me.Hidden?8:0)|(Released?16:0)
            |(j.Mobility.Style<<5)|(Traveling?256:0)|(AirWalking||Flying?512:0)|(j.Companion<<10);
        // A keepsake can gain attunement mid-cast. Send the form that
        // actually burst so peers don't rebuild its weapon between hits.
        if(Released)flags|=(player.RegaliaFx?.Visual??CurrentVisual).Flags(ReleaseAge);
        int attack=player.Swing>0&&player.Skill>0?3+player.Skill:player.StrikeStep;
        if(OnlineHost)RelayMovement(LocalId,me,flags,attack);
        else RpcId(1,nameof(PartyMotion),LocalId,j.Realm,me.Position,me.Facing,life,MaxLife,flags,attack);
    }

    void RelayMovement(long id,PartyMember m,int flags,int attack)
    {
        foreach(long peer in companions.Keys)
            if(peer!=1&&peer!=id)RpcId(peer,nameof(PartyMotion),id,j.Realm,m.Position,m.Facing,m.Hp,m.MaxHp,flags,attack);
    }

    // Only the remote presentation clock is extrapolated; the player and
    // host combat still use their original authoritative ReleaseState.
    void ApplyReplicaRelease(PartyMember m,int flags)
    {
        var model=m.Model!;
        var aura=m.Spirit!;
        bool active=(flags&16)!=0;
        aura.Visible=!m.Hidden;
        aura.Scale=Vector3.One*(m.Form==4 && active?1.35f:1);
        aura.InRelease(active);
        if(active && !m.Hidden && m.Form is >=1 and <=5)
        {
            var visual=ReleaseVisual.Read(m.Form,flags,out float age);
            m.ReleaseClock.Renew(partyClock,age);
            if(model.RegaliaFx is not {Ending:false} fx || fx.Visual!=visual)
                model.WearRelease(visual,age);
            else if(visual.At(age)!=fx.Stage)fx.Change(age);
        }
        else
        {
            m.ReleaseClock.Clear();
            if(m.Hidden)model.ClearRelease();
            else model.RegaliaFx?.Fold();
        }
    }

    void TickReplicaRelease(PartyMember m,float dt)
    {
        // Losing the last unreliable movement sample cannot leave a
        // released weapon/aura forever. A later valid active sample
        // can still renew the existing stage or start a fresh one.
        if(m.ReleaseClock.Expire(partyClock))
        {
            m.Model!.RegaliaFx?.Fold();
            m.Spirit!.Scale=Vector3.One;
            m.Spirit.InRelease(false);
        }
        m.Model!.AdvanceRelease(dt);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Unreliable)]
    void PartyMotion(long id,int realm,Vector3 pos,float angle,float hp,float max,int flags,int attack)
    {
        long sender=Multiplayer.GetRemoteSenderId();
        if(!Online||sender!=(OnlineHost?id:1)||id==LocalId||realm!=j.Realm||
            !companions.TryGetValue(id,out var m)||m.Model is not {} model||
            !ValidPartyPos(pos)||!ValidHp(hp,max)||!float.IsFinite(angle)||attack is <0 or >7)return;
        if(hp<m.Hp)model.React(1,false);
        m.Position=pos;m.Facing=angle;m.Hp=hp;m.MaxHp=max;
        m.Guarding=(flags&1)!=0;m.Sprinting=(flags&2)!=0;m.Air=(flags&4)!=0;m.Hidden=(flags&8)!=0;
        m.Companion=(flags>>10)&3;
        model.TravelStyle=Math.Min(4,(flags>>5)&7);
        model.FastTravel=(flags&256)!=0;
        // Air walking uses the standing pose. The same support flag combined
        // with the airborne pose denotes sustained flight.
        model.Flying=m.Air && (flags&512)!=0;
        model.Rig.ReishiFootholdDisc.Visible=!m.Air && (flags&512)!=0;
        ApplyReplicaRelease(m,flags);
        if(attack!=m.Attack){
            if(attack is >=1 and <=3)model.BeginStrike(attack,m.Air);
            if(attack>=4){model.StrikeStep=0;model.Skill=attack-3;model.Swing=.34f;m.Spirit!.Burst();}
            m.Attack=attack;
        }
        if(OnlineHost){
            CheckDiscovery(id,m);
            RelayMovement(id,m,flags,attack);
        }
    }
}
