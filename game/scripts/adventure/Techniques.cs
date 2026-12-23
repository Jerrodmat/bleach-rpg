using BleachRpg.GodotGame.Audio;
using Godot;

namespace Adventure;

public partial class Expedition
{
    readonly float[] extraCooldowns = new float[Journey.SkillCount+1];
    static void BindOrdinary(Foe f,DisciplineArt? discipline)
    {
        if(discipline is not {Bind:>0} || f.Hp<=0 || f.Heavyweight || f.ContractElite)return;
        ClearWarning(f);
        f.A.CancelStrike();
        f.Shove=Vector3.Zero;
        f.Stun=Mathf.Max(f.Stun,discipline.Bind);
    }
    readonly SchoolSequence sequence = new();
    PassiveTracker passive = new();
    Label3D? schoolMark;
    Foe? schoolTarget;

    void ClearSetup()
    {
        sequence.Clear();
        if(IsInstanceValid(schoolMark))schoolMark!.QueueFree();
        schoolTarget=null;
        schoolMark=null;
    }

    void ResetAbilities()
    {
        motionTime=evadeUntil=0;
        ClearSetup();
        passive=new();
    }

    string SchoolHint()
    {
        if(schoolTarget==null)return "";
        if(!sequence.Marked(schoolTarget,time) || j.ActiveSchool is not {} school || school.SameTarget && schoolTarget.Hp<=0)
        {
            ClearSetup();
            return "";
        }
        var cue=sequence.Cue(time,new SchoolCast(time,0,InFlight,ward>0,0,0,energy,j.Stats));
        var end=j.KeyForArt(12);
        string key=Released ? end : release.Charge==100 ? "V → "+end : "Charge V";
        return school.Pattern==Pattern.Blitz ? $"◆ {key}   {cue}" : $"◆ {key}   {cue} · {sequence.Left(time):0.0}s";
    }

    void AbilityContact(int id,Foe target,bool linked,float distance)
    {
        if(duel || !j.Awakened)return;
        var hit=new ReleaseHit(id,flow.Step,id==0?flow.Aerial:InFlight,id==0 && flow.Countering,linked,distance,ward>0);
        if(id is not (11 or 12))sequence.Contact(target,hit.Counter,id is 1 or 2 or 4);
        PlayContact(id,hit);
        var perk=passive.Trigger(j,time,hit,true);
        if(perk==default)return;
        GrantPerk(perk);
        hud.TrainingHint=$"{Passive.Book[(int)j.ActiveTalent].Name}  ·  {perk.Describe(j.Route)}";
        trainingHintUntil=time+1.8f;
    }

    bool Shielded(Foe foe) => !CanFightHere(foe,body.Position) || foe.IsRaid && !RaidVulnerable(body.Position) || foe.Boss && foe.SignatureLocked;

    Foe? MarkedInRange(float range)
    {
        if(j.ActiveSchool is { SameTarget:true } && schoolTarget is { Hp:>0 } marked && sequence.Marked(marked,time) &&
            !Friendly(marked) && !Shielded(marked) && body.Position.DistanceTo(marked.A.Pos)<=range && ClearTownPath(body.Position,marked.A.Pos))
            return marked;
        return null;
    }

    Foe? WaveTarget(float range)
    {
        // The host needs a live primary when a wave also touches a local training dummy.
        Foe? nearest=null;
        foreach(var f in foes)
        {
            if (f.Hp<=0 || Shielded(f) || f==practice || Friendly(f)) continue;
            float gap=body.Position.DistanceTo(f.A.Pos);
            if (gap>range || !ClearTownPath(body.Position,f.A.Pos)) continue;
            nearest=f;
            range=gap;
        }
        return nearest??Closest(range);
    }

    void CastTechnique(int id)
    {
        if (duel || panel!=null || OnlineBusy || life<=0 || guard || dodge>0 || recovery>0 ||
            id is <5 or >Journey.SkillCount || !j.LearnedSkill(id)) return;
        if(id==11 && extraCooldowns[id]>0 && TryPlayAgain())return;
        if(extraCooldowns[id]>0)return;
        var art=j.TechniqueFor(id,release.Segunda);
        if(id==12 && j.ActiveSchool?.Name=="Black Antlers" && !release.Segunda)
        {
            Notify("Invoke Segunda Etapa with V during Resurrección to use this art.");
            return;
        }
        if(Form==1 && id is 11 or 12 && SchoolSignatureTitles.Name(j.ActiveSchool?.Name,id,Released && release.Bankai) is {} title)
            art=art with { Name=title };
        if(id==14 && j.ActiveDiscipline is {} discipline && discipline.MinLevel>j.CombatLevel)
        {
            Notify($"{art.Name} needs combat level {discipline.MinLevel} · Select another technique in F1");
            return;
        }
        if (id==12 && !Released) { Notify("Activate release (V) to use "+art.Name); return; }
        if (!art.Affordable(life,energy))
        {
            Notify(energy<art.Cost ? "Not enough spirit" : life<=art.LifeCost ?
                $"Need more than {art.LifeCost} HP" : "Spirit is full");
            return;
        }

        Foe? target=null;
        var school=id is 11 or 12 ? j.ActiveSchool : null;
        var area=school?.Play.AreaFor(id);
        bool shot=art.Shape==TechniqueShape.Shot;
        if (art.Attack)
        {
            bool aimed=area.HasValue ? area!=Area.Sweep : shot;
            if(aimed && focus is {Hp:>0})target=focus;
            else if(id==12)target=MarkedInRange(art.Range);
            target??=aimed ? Closest(art.Range,true) : WaveTarget(art.Range);
            if (target==null || body.Position.DistanceTo(target.A.Pos)>art.Range || !ClearTownPath(body.Position,target.A.Pos))
            {
                Notify(shot ? $"Aim at an enemy within {art.Range} m" : $"Move within {art.Range} m of an enemy");
                return;
            }
            if (Shielded(target) || Friendly(target) && (target!=allyFocus || target!=focus))
            {
                Notify("Wait for an opening");
                return;
            }
        }

        if (flow.Attacking) CancelBasic();
        extraCooldowns[id]=art.Cooldown;
        energy-=art.Cost;
        life-=art.LifeCost;
        recovery=.28f;
        spirit.Burst();
        if (!art.Attack && art.Step)
        {
            AbilityEffect(id,body.Position,body.Position,0);
            ward=Mathf.Max(ward,art.Ward);
            life=Mathf.Min(MaxLife,life+art.Heal);
            // Use normal collision, heading and invulnerability, without spending
            // another step or clearing the ordinary step cooldown.
            verticalStep=0;
            dodge=Footwork.Duration;
            BeginStep();
            return;
        }

        player.StrikeStep=0;
        player.Skill=art.Attack ? (int)art.Shape : 3;
        player.Swing=.34f;
        var tone=id switch
        {
            6 => new Color("59d3ff"), 7 => new Color("976cff"), 8 or 13 => new Color("ffc65a"),
            9 or 10 => new Color("ff675c"), _ => SpiritTone
        };
        bool signature=Form==1 && SchoolSignatures.Has(school?.Name);
        if(!signature)audio.Play(AnimeSfxKind.KidoChime,id==12?.78f:1.12f,-8);
        if(target==null)AbilityEffect(id,body.Position,body.Position,0);
        if (target!=null)
        {
            int power=art.Damage(j.Power), bonus=0;
            if(school!=null)
            {
                bool focused=id==12 && CurrentPlay?.Trick==Adventure.Trick.Focus && body.Position.DistanceTo(playOrigin)<=2;
                var hit=new SchoolCast(time,body.Position.DistanceTo(target.A.Pos),InFlight,ward>0,
                    life/MaxLife,(float)target.Hp/target.Max,energy,j.Stats);
                bool paired=sequence.Left(time)>0;
                bonus=target==practice?0:sequence.Cast(school,id,target,hit);
                if(id==12 && target!=practice && bonus==0 && (inDojo || !j.Proven(school)))
                    Notify(paired ? "No bonus   ·   "+school.Condition :
                        $"No bonus   ·   Hit with {j.KeyForArt(11)} first, then finish within 5 s");
                power=SchoolSequence.Damage(school,id,j.Power,hit,bonus);
                if(focused && target!=practice)energy=Mathf.Min(100,energy+12);
                if(id==11 && target!=practice)OpenPlay(school.Play,target);
                if(target==practice)ClearSetup();
                else if(sequence.Marked(target,time))
                {
                    if(IsInstanceValid(schoolMark))schoolMark!.QueueFree();
                    schoolTarget=target;
                    if(school.SameTarget || school.Play.Trick is Adventure.Trick.Snare or Adventure.Trick.Advance)
                    {
                        schoolMark=Actor.Label(target.A.Root,"◇",target.Heavyweight?3.7f:2.4f,new Color("ffd27c"));
                        schoolMark.FontSize=62;
                    }
                }
                else ClearSetup();
                if(id==12 && school.Pattern==Pattern.Sting)recovery=.68f;
            }
            bool radial=area==Area.Sweep || area==null && !shot;
            AbilityEffect(id,body.Position,target.A.Pos,radial?art.Range:0,bonus>0);
            player.Root.Rotation=new(0,Facing(target.A.Pos-body.Position),0);
            if (!signature && (area==Area.Point || area==null && shot)) Beam(body.Position,target.A.Pos,tone,id==12?.34f:.17f);
            ApplyDamage((int)art.Shape,target,power,art.Range,techniqueId:id,schoolBonus:bonus);
            // Training props cannot be farmed for healing or spirit.
            if (target==practice) return;
            if(bonus>0 && school!=null)
            {
                var perk=id==12?school.Payoff:default;
                GrantPerk(perk);
                hud.TrainingHint=$"{art.Name}  +{bonus}%  {perk.Describe(j.Route)}";
                trainingHintUntil=time+1.8f;
                if(inDojo && id==12)DojoSuccess(school);
            }
        }
        life=Mathf.Min(MaxLife,life+art.Heal);
        energy=Mathf.Min(100,energy+art.Spirit);
        ward=Mathf.Max(ward,art.Ward);
        if (art.Step) dash=0;
    }
}
