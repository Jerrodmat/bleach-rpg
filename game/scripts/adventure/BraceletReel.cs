using Godot;

namespace Adventure;

public partial class Expedition
{
    // A witness to an existing, successful Chain pull. The identity owner
    // changes on ResetFlow. Never carry the proof across a reset or a refit.
    sealed record BraceletPull(Foe Enemy,IdentityProgress Owner,Vector3 Origin,Vector3 Axis,
        float At,float Punch=-1);
    BraceletPull? braceletPull;
    static readonly bool BraceletReelEnabled=OS.GetCmdlineUserArgs().Contains("bracelet-reel");

    // One synchronous Pulse Reel only. Both the original primary and the
    // collateral must already be accepted. No sorting, replay or extra hit.
    sealed class BraceletBind(Foe pulled)
    {
        internal readonly Foe Pulled=pulled;
        internal bool Landed;
        internal float Bind;
        internal Label3D? Word;
    }

    bool BraceletField=>BraceletReelEnabled&&Form==4&&hud.ArtRoute==4&&j.Treasure==Keepsake.Bracelet&&
        !duel&&!inDojo&&!j.IsDraftRehearsal&&!j.OpeningActive&&!Online&&!OnlineBusy&&!PartyJoined&&
        PartyMembers.Count<=1&&life>0&&practice==null&&!Participating&&clash==null&&
        !ContractActive&&!WarActive&&!RaidActive&&!j.LocalRift;

    bool BraceletPatrol(Foe f)=>f.WorldId is >=1 and <=6&&f.Hp>0&&!f.Heavyweight&&
        !f.ContractElite&&f.ContractKind<0&&!f.FieldGuard&&f!=bladeShadow&&foes.Contains(f)&&
        !Friendly(f)&&CanFightHere(f,body.Position)&&ClearTownPath(body.Position,f.A.Pos);

    bool BraceletStillLocked(BraceletPull pull)=>BraceletField&&pull.Owner==identity&&
        pull.Enemy==focus&&BraceletPatrol(pull.Enemy)&&time>=pull.At;

    // Called after actual primary resolution and StrikeEffect. Require a
    // long snare and movement of the foe itself toward the original hand.
    // The ordinary cross-target Identity reward is never changed.
    void ObserveBraceletContact(Foe enemy,int slot,int dealt,PendingHit? hit)
    {
        var prior=braceletPull;
        braceletPull=null;
        if(dealt<=0||!BraceletField||focus!=enemy||!BraceletPatrol(enemy)||!body.IsOnFloor())return;
        if(slot==1&&identity.Prepared(time)&&enemy.Stun>0&&enemy.Shove.LengthSquared()>0)
        {
            var axis=Flat(body.Position-enemy.A.Pos);
            if(axis.Length()>AttackBeat.For(4,1).Range)
                braceletPull=new(enemy,identity,enemy.A.Pos,axis.Normalized(),time);
            return;
        }
        if(slot!=0||prior is not {Punch:<0}||!BraceletStillLocked(prior)||
            time>=prior.At+IdentityProgress.Window||!identity.Resting(time)||
            hit==null||hit.Target!=enemy||hit.Counter||flow.Countering||flow.Aerial||
            flow.Step is not (1 or 2)||!flow.Confirmed||lastHit!=enemy||flow.Started<prior.At||
            Flat(enemy.A.Pos-prior.Origin).Dot(prior.Axis)<=.05f)return;
        braceletPull=prior with {Punch=flow.Started};
    }

    BraceletBind? ReserveBraceletBind(Foe primary)
    {
        // Attack captured linked before CancelBasic cleared flow.Confirmed.
        // Only that captured boolean grants entry at the call site.
        var proof=braceletPull;
        if(proof is not {Punch:>=0}||!BraceletStillLocked(proof)||!body.IsOnFloor()||
            proof.Punch!=flow.Started||lastHit!=proof.Enemy||
            primary==proof.Enemy||!BraceletPatrol(primary))return null;
        return new(proof.Enemy);
    }

    // Stock recipient on every nonqualifying path. The transfer delays
    // only the one original bind and its pulse until the end of this cast.
    void ApplyBraceletBind(Foe victim,float seconds)
    {
        if(!victim.Heavyweight&&victim.Hp>0)
        {
            victim.Stun=Mathf.Max(victim.Stun,seconds);
            victim.Brace=Mathf.Max(victim.Brace,seconds);
        }
        Pulse(victim.A.Pos,1.2f,new Color("f5c278"));
    }

    void ResolveBraceletBind(BraceletBind transfer,Foe primary)
    {
        bool keep=transfer.Landed&&BraceletField&&transfer.Pulled==focus&&BraceletPatrol(transfer.Pulled);
        ApplyBraceletBind(keep?transfer.Pulled:primary,transfer.Bind);
        if(keep&&transfer.Word!=null)transfer.Word.Text+=" · Bound lock";
    }

    void BraceletReelHint(Foe? target)
    {
        var pull=braceletPull!;
        bool linked=pull.Punch>=0;
        if(!BraceletStillLocked(pull)||(linked?
            pull.Punch!=flow.Started||!flow.Confirmed||time>=flow.Started+flow.Beat.Recovery:
            !identity.Prepared(time)))
        {
            braceletPull=null;
            return;
        }
        if(target==null||target!=pull.Enemy||!body.IsOnFloor()||hud.Sensing||panel!=null||guard||dodge>0||
            flow.CounterUntil>time||CanPursue||target.Windup>0||SealedSlot==2||
            cooldown[1]>0||energy<20||!hud.SkillIds.Contains(2)||
            foes.Exists(f=>f.Hp>0&&f.Windup>0&&InsideAttack(f)))return;
        string key=j.KeyForArt(2);
        if(!linked&&hud.CombatHint.Length==0)
            hud.CombatHint=$"Snare · LMB then {key} to bind lock";
        else if(linked&&hud.CombatHint.StartsWith(flow.Beat.Name,StringComparison.Ordinal))
            hud.CombatHint+=$" · {key} Bind lock";
    }
}
