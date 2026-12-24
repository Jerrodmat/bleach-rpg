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
        ClearKyokaHypnosis();
        ClearAntithesis();
        sequence.Clear();
        if(IsInstanceValid(schoolMark))schoolMark!.QueueFree();
        schoolTarget=null;
        schoolMark=null;
    }

    void ResetAbilities()
    {
        motionTime=evadeUntil=0;
        ClearBenihimeWard();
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
        // The network keeps its pre-existing client cue. The local preview
        // below reads the very same target selection and bonus predicate as
        // CastTechnique, never a guessed nearest foe or a new combat gate.
        if(!Online)return LocalSchoolLinkHint(school);
        var cue=sequence.Cue(time,new SchoolCast(time,0,InFlight,ward>0,0,0,energy,j.Stats));
        var end=j.KeyForArt(12);
        string key=Released ? end : release.Charge==100 ? "V → "+end : "Charge V";
        return school.Pattern==Pattern.Blitz ? $"◆ {key}   {cue}" : $"◆ {key}   {cue} · {sequence.Left(time):0.0}s";
    }

    Foe? TechniqueTarget(int id,Technique art,Area? area)
    {
        bool aimed=area.HasValue ? area!=Area.Sweep : art.Shape==TechniqueShape.Shot;
        Foe? target=null;
        if(aimed && focus is {Hp:>0})target=focus;
        else if(id==12)target=MarkedInRange(art.Range);
        return target??(aimed?Closest(art.Range,true):WaveTarget(art.Range));
    }

    bool TechniqueTargetInReach(Foe? target,Technique art)=>target!=null &&
        !(body.Position.DistanceTo(target.A.Pos)>art.Range) && ClearTownPath(body.Position,target.A.Pos);
    bool TechniqueTargetOpen(Foe target)=>!Shielded(target) &&
        (!Friendly(target) || target==allyFocus && target==focus);

    string LocalSchoolLinkHint(School school)
    {
        float left=school.Pattern==Pattern.Blitz?Mathf.Max(0,sequence.Left(time)-(SchoolSequence.Window-2)):sequence.Left(time);
        string rem=$"{Mathf.Floor(left*10)/10:0.0}s";
        string Wait(string reason)=>$"◇ LINK · {reason} · {rem}";
        if(!j.LearnedSkill(12)||j.KeyForArt(12)=="Equip via F1")return Wait(inDojo?"G · Equip finale outside":"Equip finale in F1");
        if(!Released)return Wait(release.Charge==100?"Activate V":"Charge V");
        if(school.Name=="Black Antlers"&&!release.Segunda)return Wait("Invoke Segunda Etapa (V)");
        if(panel!=null||OnlineBusy||Participating||life<=0)return Wait("Unavailable");
        var art=j.TechniqueFor(12,release.Segunda);
        if(extraCooldowns[12]>0)return Wait($"Finale CD {Mathf.Ceil(extraCooldowns[12]*10)/10:0.0}s");
        if(!art.Affordable(life,energy))return Wait(energy<art.Cost?$"Need {art.Cost} SP":life<=art.LifeCost?
            $"Need over {art.LifeCost} HP":"Spirit full");
        var target=TechniqueTarget(12,art,school.Play.AreaFor(12));
        if(!TechniqueTargetInReach(target,art))return Wait($"Aim within {art.Range} m");
        if(target==null||target==practice||!TechniqueTargetOpen(target))return Wait("Find an open live foe");
        // CastTechnique pays the move's HP/SP first. Ward/range/target HP
        // are evaluated before this cast's effects and damage, just as here.
        var hit=new SchoolCast(time,body.Position.DistanceTo(target.A.Pos),InFlight,ward>0,
            (life-art.LifeCost)/MaxLife,(float)target.Hp/target.Max,energy-art.Cost,j.Stats);
        if(!sequence.Qualifies(school,target,hit))return Wait(sequence.Missing(school,target,hit));
        if(guard)return Wait("Release guard");
        if(Mathf.Max(recovery,dodge)>0)return Wait($"Recover {Mathf.Ceil(Mathf.Max(recovery,dodge)*10)/10:0.0}s");
        // A state sample, not a reservation: the target and exact rules are
        // checked again on the actual input frame. A failed finale is still
        // allowed and still consumes its setup exactly as before.
        hud.SchoolLinkReady=true;
        return $"◆ LINK {j.KeyForArt(12)} · +{school.Bonus}% · {rem}";
    }

    // Optional native fixture observer; erased, including call sites, in
    // normal builds that do not compile IndigoFormsCheck.
    partial void ObserveIndigoPerkForQa(Journey.ArtPerk perk,bool before);
    partial void ObserveTrainingFolioContactForQa(ReleaseHit hit,Journey.ArtPerk perk,bool before);

    void AbilityContact(int id,Foe target,bool linked,float distance)
    {
        if(duel || !j.Awakened)return;
        var hit=new ReleaseHit(id,flow.Step,id==0?flow.Aerial:InFlight,id==0 && flow.Countering,linked,distance,ward>0);
        if(id is not (11 or 12))sequence.Contact(target,hit.Counter,id is 1 or 2 or 4);
        PlayContact(id,hit);
        var perk=passive.Trigger(j,time,hit,true,allowBond:CompanionBondSolo);
        bool classicFamiliar=j.ActiveTalent==Talent.Companion&&(!CompanionBondSolo||j.ActiveCompanionBond==0);
        if(classicFamiliar)ObserveCompanionBondForQa(hit,perk,true);
        ObserveTrainingFolioContactForQa(hit,perk,true);
        if(perk==default)return;
        ObserveIndigoPerkForQa(perk,true);
        GrantPerk(perk);
        ObserveIndigoPerkForQa(perk,false);
        ObserveTrainingFolioContactForQa(hit,perk,false);
        if(classicFamiliar)ObserveCompanionBondForQa(hit,perk,false);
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

    void InputTechnique(int id)
    {
        // Native multiplayer cadence/authority has not been replay-tested
        // here. Retain its original immediate-input behavior.
        if(Online){CastTechnique(id);return;}
        if(duel || panel!=null || OnlineBusy || life<=0 || guard || Participating ||
            id is <5 or >Journey.SkillCount || !j.LearnedSkill(id))return;
        if(recovery>0 || dodge>0)
        {
            // Same last-160-ms acceptance as core actions; no link cancel,
            // no longer recovery, cooldown or resource bypass.
            if(Mathf.Max(recovery,dodge)<=.16f)flow.Queue(id,time);
            return;
        }
        // The latest ready hotbar input replaces an earlier waiting action.
        flow.ClearBuffered();
        CastTechnique(id);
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
        if(Form==1 && id is 11 or 12 && SchoolSignatureTitles.Name(j.ActiveSchool?.Name,id,Released && release.Bankai,
            Released && release.LegacyZabimaru,Released && release.TrueTwin,Released && release.DemiActive,
                Released && release.ReforgedBankai) is {} title)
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
            target=TechniqueTarget(id,art,area);
            if (!TechniqueTargetInReach(target,art))
            {
                Notify(shot ? $"Aim at an enemy within {art.Range} m" : $"Move within {art.Range} m of an enemy");
                return;
            }
            if (target==null || !TechniqueTargetOpen(target))
            {
                Notify("Wait for an opening");
                return;
            }
        }

        // Snapshot only an admitted, explicitly armed same-target finale.
        // The ordinary SchoolSequence.Cast/ClearSetup still consumes its setup.
        var antithesis=id==12?CaptureAntithesis(target,art.Heal):null;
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
        if(Form==5&&Released&&school?.Name=="Wolf Arsenal"&&id is 11 or 12&&target!=null)
            player.CueStarrkNamedPose(target.A.Pos-body.Position);
        if(Form==4&&Released&&(school?.Name is "Cross Pendant" or "Empty Pendant")&&id is 11 or 12&&target!=null)
            player.CueGinjoNamedPose(id);
        if(Form==5&&Released&&school?.Name=="Pink Marionette"&&id is 11 or 12&&target!=null)
            player.CueForniNamedPose(id);
        player.TwinCrossCue=Released && release.TrueTwin && !release.DemiActive && id==12;
        var tone=id switch
        {
            6 => new Color("59d3ff"), 7 => new Color("976cff"), 8 or 13 => new Color("ffc65a"),
            9 or 10 => new Color("ff675c"), _ => SpiritTone
        };
        bool signature=Form==1 && SchoolSignatures.Has(school?.Name);
        // Reserve only the already-admitted Rewrite finale's existing
        // ordinary cue until that same cast knows the actual Echo payoff.
        bool deferBookRewriteAudio=target!=null&&Form==4&&id==12&&school?.Name=="Folded Page";
        // This admitted solo Pack Salvo already gathers its real contact
        // list synchronously in ApplyDamage. Defer only its existing
        // ordinary audio owner, without any timeline or damage change.
        bool deferWolfPackAudio=id==12&&Form==5&&Released&&school?.Name=="Wolf Arsenal"&&
            !Online&&!OnlineBusy&&!Guest&&!inDojo&&practice==null;
        if(!signature)
        {
            // One sound owner at the cast cue, independent of the selected visual.
            // A captured Antithesis attempt is already an admitted local
            // finale. Reserve its one normal cue until the existing same
            // synchronous accepted budget knows if the return succeeded.
            bool factionCue=(id is 11 or 12) && (antithesis!=null||deferWolfPackAudio||deferBookRewriteAudio||PlayFactionCue(school?.Name,false,id==12));
            if(!factionCue)audio.Play(AnimeSfxKind.KidoChime,id==12?.78f:1.12f,-8);
        }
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
            // The actual existing bonus also selects the already-authored
            // divergent-book visual below. No more cue than the ordinary
            // cast owned; a failed Echo still uses the old exact sound.
            if(deferBookRewriteAudio&&!(bonus>0&&audio.PlayBookRewrite(j.Attunement(j.Treasure)>=Journey.AttunementGoal))&&
                !PlayFactionCue(school?.Name,false,true))
                audio.Play(AnimeSfxKind.KidoChime,.78f,-8);
            bool radial=area==Area.Sweep || area==null && !shot;
            bool deferRimeHoldAudio=id==12&&Form==1&&school?.Name=="Rime Crown"&&Released&&
                release.RimeComplete&&!Online&&!OnlineBusy&&!inDojo;
            bool deferShinsoAcceptedAxis=ShinsoAcceptedAxisActive(id,school);
            AbilityEffect(id,body.Position,target.A.Pos,radial?art.Range:0,bonus>0,deferRimeHoldAudio,deferShinsoAcceptedAxis);
            player.Root.Rotation=new(0,Facing(target.A.Pos-body.Position),0);
            bool tailoredVisual=signature || (Form==1 && ZanSecondarySignatures.Has(school?.Name)) || (Form==3 && HollowInkEffects.Has(school?.Name)) ||
                (Form==4 && FullbringSignatureEffects.Has(school?.Name)) ||
                (Form==2 && QuincySignatureEffects.Has(school?.Name)) ||
                (Form==5 && HasArrancarSignature(school?.Name) && (school?.Name!="Black Antlers" || release.Segunda)) || AQSecondarySignatures.Has(Form,school?.Name);
            if (!tailoredVisual && (area==Area.Point || area==null && shot))
                Beam(body.Position,target.A.Pos,tone,id==12?.34f:.17f);
            ApplyDamage((int)art.Shape,target,power,art.Range,techniqueId:id,schoolBonus:bonus,antithesis:antithesis,
                deferRimeHoldAudio:deferRimeHoldAudio,deferWolfPackAudio:deferWolfPackAudio,
                deferShinsoAcceptedAxis:deferShinsoAcceptedAxis);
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
            if(antithesis?.Budget.Applied==true)
            {
                var budget=antithesis.Budget;
                hud.TrainingHint=$"Antithesis · {budget.ReturnDamage} HP returned · +{budget.Heal:0.#} HP"+
                    (bonus>0?$" · +{bonus}% pair":"");
                trainingHintUntil=time+2;
            }
        }
        // An accepted wound exchange already allocated exactly this
        // effective recovery at the real primary contact. Never heal twice.
        float beforeArtHeal=life;
        if(antithesis?.Budget.Applied!=true)life=Mathf.Min(MaxLife,life+art.Heal);
        if(life>beforeArtHeal&&BenihimeRestructureActingActive(id,school))
            player.RegaliaFx?.CueBenihimeRestructureHeal(life-beforeArtHeal);
        energy=Mathf.Min(100,energy+art.Spirit);
        ward=Mathf.Max(ward,art.Ward);
        // Only at the real live opener's ward assignment (practice and failed
        // casts already returned). Protection stays owned by the generic ward.
        if(id==11 && art.Ward>0)BeginBenihimeWard(art.Ward);
        if (art.Step) dash=0;
    }
}
