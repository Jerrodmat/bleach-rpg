using System;
using System.Collections.Generic;

namespace Adventure;

// Read-only projection of single-primary pre-defense technique damage. This
// is not DPS, a promise about a particular foe, or a simulated/committed build.
internal readonly record struct BuildDamageLine(string Key,int Id,string Phase,string Name,Discipline Stat,
    int Cost,float Cooldown,int Equipped,int Draft,string Note);

public sealed partial class Journey
{
    internal BuildDamageLine[] BuildDamageComparison(TrainingStats draft)
    {
        var rows=new List<BuildDamageLine>();
        if(Route==0 || !Awakened)return rows.ToArray();
        var equipped=Stats;
        var school=ActiveSchool;
        // Same raw school damage, stat scaling and ordinary Segunda multiplier
        // as CastTechnique -> ApplyDamage. Sample is unwarded, not a foe model.
        // All situational/passive/trophy/identity/defense effects are excluded.
        void Add(string key,int id,string phase,bool released,bool second=false,bool paired=false)
        {
            if(!LearnedSkill(id))return;
            var art=TechniqueFor(id,second);
            if(!art.Attack)return;
            var chosen=id is 11 or 12?school:null;
            var stat=AttackStat(chosen?.Stat??Discipline.Arts,released,second);
            SchoolCast Sample(TrainingStats s)=>new(0,0,false,false,1,1,100,s);
            bool PairAllowed(TrainingStats s)=>chosen!=null && (chosen.Pattern!=Pattern.Sting||Sample(s).Armor<30);
            int Damage(TrainingStats s)
            {
                int bonus=paired&&PairAllowed(s)?chosen!.Bonus:0;
                int raw=chosen==null?art.Damage(Power):SchoolSequence.Damage(chosen,id,Power,Sample(s),bonus);
                int result=s.Damage(raw,stat);
                // ApplyDamage adds one fifth after stat scaling during Segunda.
                return released&&second&&Route==5?result+result/5:result;
            }
            string note=paired&&chosen!=null
                ? $"Only after a qualifying link: {chosen.Condition}. +{chosen.Bonus}% before rounding."
                : id==12?"Requires the indicated V stage; shown without a qualified link.":
                id==14?"Current optional race technique; outside release.":"Single primary, outside release.";
            if(chosen?.Pattern==Pattern.Sting)
            {
                note+=$" Unwarded armor: {Sample(equipped).Armor} → {Sample(draft).Armor}.";
                if(paired&&(!PairAllowed(equipped)||!PairAllowed(draft)))
                    note+=" Armor ≥30 prevents the bonus; shown at ordinary finale damage for that build.";
            }
            rows.Add(new(key,id,phase,art.Name,stat,art.Cost,art.Cooldown,
                Damage(equipped),Damage(draft),note));
        }
        Add("Opener",11,"OUTSIDE V · OPENER",false);
        if(ReleaseUnlocked)
        {
            if(school?.Name!="Black Antlers")
            {
                Add("Finale",12,"FIRST V · FINALE",true);
                if(school!=null)Add("Pair",12,"FIRST V · QUALIFIED FINALE",true,paired:true);
            }
            // Black Antlers specifically requires Segunda for its finale;
            // every unlocked Segunda has its existing stage multiplier, and
            // some origin kits change move and/or stat too.
            if(Route==5&&SegundaEtapa)
            {
                Add("SecondFinale",12,"SECOND V · SEGUNDA ETAPA",true,true);
                if(school!=null)Add("SecondPair",12,"SEGUNDA · QUALIFIED FINALE",true,true,true);
            }
        }
        if(ActiveDiscipline is {} active&&active.MinLevel<=CombatLevel)
            Add("Technique",14,"OUTSIDE V · OPTIONAL TECHNIQUE",false);
        return rows.ToArray();
    }
}
