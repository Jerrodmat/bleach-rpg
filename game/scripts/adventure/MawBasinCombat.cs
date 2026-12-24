using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public MawPattern MawMove;
        public bool MawSpent,MawRecovering;
    }

    bool MawFight(Foe f)=>!Online&&!duel&&!inDojo&&!j.OpeningActive&&j.Awakened&&j.Realm==2&&
        !ContractActive&&!RaidActive&&!WarActive&&f.FieldGuard&&hunter!=null&&flanker!=null&&
        (f==hunter||f==flanker);

    bool MawPairReserved(Foe f)
    {
        if(!MawFight(f))return false;
        var partner=f==hunter?flanker:hunter;
        return partner.Hp>0&&(partner.Windup>0||partner.CastUntil>0);
    }

    static void CancelMawPattern(Foe f)
    {
        if(f.MawMove==MawPattern.None)return;
        f.MawMove=MawPattern.None;
        f.A.CancelStrike();
        f.A.LocalMotion=Vector3.Zero;
    }

    bool MawThreat(Foe f,Vector3 point)
    {
        var c=Center(District.Danger);
        var d=point-c;
        return InDanger(point)&&MawBasinProgress.Hits(f.MawMove,d.X,d.Y,d.Z)&&ClearTownPath(c,point);
    }

    string MawTell(Foe f)=>$"{MawBasinProgress.Name(f.MawMove)} · {(MawThreat(f,body.Position)?MawBasinProgress.Escape(f.MawMove):"Safe")}";

    string MawBasinHint()
    {
        if(j.Realm!=2||Online||!j.Awakened||duel||inDojo||j.OpeningActive||
            ContractActive||RaidActive||WarActive||hunter==null||flanker==null||!InDanger(body.Position)||Calm)return "";
        var foe=hunter.Hp>0?hunter:flanker;
        if(foe.MawMove!=MawPattern.None)return $"{MawTell(foe)} · {foe.Windup:0.0}s";
        if(foe.MawRecovering)return "Last guard open · Step in";
        return hunter.Hp>0&&flanker.Hp>0?"Maw Basin · Two guards":"Maw Basin · Last guard";
    }

    bool TickMawBasinAttack(Foe f,bool aggro,float dt)
    {
        if(!MawFight(f))return false;
        var partner=f==hunter?flanker:hunter;
        var a=f.A;
        var site=Center(District.Danger);
        // The committed shape persists while the original warning lives.
        // Leaving the basin is safe; an existing heavy interrupt can clear it.
        if(f.MawMove!=MawPattern.None)
        {
            var move=f.MawMove;
            f.Windup=Mathf.Max(0,f.Windup-dt);
            var mat=(ShaderMaterial)f.Warning!.MaterialOverride;
            mat.SetShaderParameter("progress",1-f.Windup/f.Duration);
            a.Tag.Text=MawTell(f);
            a.Pose(time,dt,false,true);
            if(f.Windup>0)return true;
            bool hit=MawThreat(f,body.Position);
            float before=life;var playerBefore=body.Position;
            ClearWarning(f);
            MawStrikeArt(move,site);
            a.Swing=.34f;
            var (damage,rest)=EnemyProgress.Strike(f.WorldId,j.Realm);
            if(hit)Hurt(damage,f);
            f.Delay=rest;
            f.MawRecovering=Mathf.IsEqualApprox(before,life)&&body.Position.IsEqualApprox(playerBefore)&&Engaged(f);
            MawChoiceImpact(f,move,hit);
            a.Tag.Text=f.MawRecovering?"OPEN · STEP IN":FoeName(f);
            a.Pose(time,dt,false);
            return true;
        }
        if(partner.Hp>0)f.MawSpent=false;
        if(f.MawRecovering)
        {
            if(!aggro||f.Delay<=0)f.MawRecovering=false;
            else
            {
                f.Delay=Mathf.Max(0,f.Delay-dt);
                a.Tag.Text="OPEN · STEP IN";
                a.LocalMotion=Vector3.Zero;
                a.Pose(time,dt,false);
                return true;
            }
        }
        if(!aggro||partner.Hp>0||f.MawSpent||f.Delay>dt||f.Windup>0||f.CastUntil>0||
            !Within(a.Pos,District.Danger)||!InDanger(body.Position))return false;
        // Exactly one arena phrase per solitary guard episode. Either kill
        // order is valid; no artificial health gate or forced immunity.
        f.MawMove=MawBasinProgress.Pattern(f.WorldId);
        f.MawSpent=true;
        f.Ring=false;
        f.Duration=f.Windup=MawBasinProgress.Tell;
        f.Warning=MawGround(f.MawMove,site,false);
        MawChoiceWarning(f,f.MawMove);
        Vector3 n=Flat(body.Position-a.Pos);
        if(n.LengthSquared()>.01f)a.Root.Rotation=Vector3.Up*Facing(n);
        a.LocalMotion=Vector3.Zero;
        a.Tag.Text=MawTell(f);
        a.Pose(time,dt,false,true);
        if(!audio.PlayMawWarning(f.MawMove==MawPattern.Teeth))
            audio.Play(AnimeSfxKind.BeamRoar,.68f,-11);
        return true;
    }
}
