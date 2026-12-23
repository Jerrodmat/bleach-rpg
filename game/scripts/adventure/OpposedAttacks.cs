using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public float CastUntil, NextCast;
    }

    bool GranRey => Form==5 && Released && (int)j.Memories==7;
    int ArtPower(int slot)=>j.Power*(slot switch
    {
        1=>Form==2||Released&&Form==5?3:2,
        2=>2, 4=>GranRey?6:5, _=>1
    });

    AttackTier EnemyTier(Foe foe) => foe.InvasionRole==RiftPhase.Rival || foe.Boss&&j.Realm==2
        ? AttackTier.GranRey : foe.Boss||foe.InvasionRole==RiftPhase.Herald ? AttackTier.Cero : AttackTier.Bala;
    string IncomingName(Foe foe)=>!Online && foe.Boss && j.Realm<2
        ? (j.Realm==0 ? "Heilig Pfeil" : "Hadō")
        : EnemyTier(foe) switch
    {
        AttackTier.GranRey=>"Gran Rey Cero", AttackTier.Cero=>"Cero", _=>"Bala"
    };
    int IncomingDamage(Foe foe)=>(EnemyTier(foe) switch
    {
        AttackTier.GranRey=>48, AttackTier.Cero=>31, _=>13
    })+4*j.Realm;

    AttackContest ContestAgainst(Foe foe,int slot)
    {
        var tier=slot switch
        {
            0=>AttackTier.Blade,
            4=>GranRey?AttackTier.GranRey:AttackTier.Cero,
            _=>Form==5?AttackTier.Bala:AttackTier.Bolt
        };
        int strength=j.Stats.Damage(j.Power,j.AttackStat(slot==0?Discipline.Zanjutsu:Discipline.Arts,Released,release.Segunda));
        strength=j.MutatedDamage(strength,slot);
        strength=j.FactionStrike(slot,strength,foe.InvasionRole==RiftPhase.Rival);
        if(slot==0&&Form==1)strength=strength*Kendo.Styles[swordStyle].Damage/100;
        if(Released)strength=strength*11/10;
        int enemy=foe.ContractKind>=0?Contracts.Enemy(foe.ContractTier,foe.ContractKind).Strength:
            21+7*j.Realm+(foe.Boss?6:foe.InvasionRole==RiftPhase.Rival?3:0);
        return AttackContest.Compare(AttackContest.Rating(strength,tier),
            AttackContest.Rating(enemy,slot==0?AttackTier.Blade:EnemyTier(foe)));
    }

    // Only the locked enemy can start a ranged windup. Leaving the lock
    // doesn't erase a cast already in flight. A dodge can still evade it.
    bool TickCast(Foe foe,bool aggro,float distance,float dt)
    {
        if(foe.CastUntil==0)
        {
            if(!aggro||foe!=focus||!j.Awakened||time<clashReady||foe.NextCast>time||
                foe.Delay>0||foe.Windup>0||distance is <5 or >18||practice!=null)return false;
            foe.CastUntil=time+1.55f;
            foe.NextCast=time+9;
            Pulse(foe.A.Pos,1.3f,ember,.45f);
        }
        if(!aggro||distance>21){foe.CastUntil=0;return false;}
        foe.A.Root.Rotation=Vector3.Up*Facing(Flat(body.Position-foe.A.Pos));
        foe.A.Pose(time,dt,false);
        foe.A.Tag.Text=$"{IncomingName(foe)}   {Mathf.Max(0,foe.CastUntil-time):0.0}";
        if(time<foe.CastUntil)return true;
        foe.CastUntil=0;
        foe.A.Swing=.34f;
        foe.Delay=1.3f;
        Beam(foe.A.Pos,body.Position,ember,foe.Boss?.56f:.25f);
        Hurt(IncomingDamage(foe),foe);
        return true;
    }

    void BreakThrough(Foe foe,int slot,AttackContest impact)
    {
        // Settle this exchange once, without opening a timing session.
        clashReady=time+ClashProgress.Recovery;
        foe.Delay=1.2f;
        recovery=.32f;
        var center=clashFrom.Lerp(clashTo,impact.FirstWins?.73f:.27f);
        Pulse(center,1.35f,impact.FirstWins?SpiritTone:ember);
        audio.Play(slot==0?AnimeSfxKind.SwordClash:AnimeSfxKind.BeamRoar);
        if(slot!=0)
        {
            Beam(body.Position,impact.FirstWins?foe.A.Pos:center-Vector3.Up,SpiritTone,slot==4?.6f:.28f);
            Beam(foe.A.Pos,impact.FirstWins?center-Vector3.Up:body.Position,ember,.38f);
        }
        else HitSparks(center,Flat(clashTo-clashFrom).Normalized(),true);
        string label=slot==0?"Strike":impact.FirstWins?(slot==4&&GranRey?"Gran Rey Cero":j.Skill(slot)):IncomingName(foe);
        if(impact.FirstWins)
        {
            if(slot==0){flow.Strike(time,Form,false,swordStyle);player.BeginStrike(1);}
            else{player.Skill=slot;player.Swing=.34f;}
            int power=slot==0?j.Power*2:ArtPower(slot);
            ApplyDamage(slot,foe,power,slot==0?6:challenged?18:30,remaining:impact.Remaining);
        }
        else Hurt(clashDamage*impact.Remaining,foe);
        hud.TrainingHint=$"{(impact.FirstWins?"Your":"Enemy")} {label}   ·   {impact.BlockedPercent}% blocked";
        trainingHintUntil=time+3;
    }
}
