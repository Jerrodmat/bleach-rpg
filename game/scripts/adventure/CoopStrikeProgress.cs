using System;

namespace Adventure;

// The host owns target health and accepts at most one report per attack.
// A guest's local perks roll damage within a ceiling derived from its profile.
internal sealed class CoopStrikeProgress
{
    readonly float[] next = new float[5];
    readonly float[] nextTechnique = new float[Journey.SkillCount+1];
    float last;
    object? bindingTarget;
    bool quickdraw;
    float followUntil;

    internal void SchoolContact(int id,School? school,object target,float now)
    {
        if(id==0 && quickdraw && now<followUntil)
        {
            nextTechnique[11]-=1;
            quickdraw=false;
        }
        if(id is not (11 or 12))return;
        followUntil=now+SchoolSequence.Window;
        quickdraw=id==11 && school?.Play.Trick==Trick.Quickdraw;
        bindingTarget=id==11 && school?.Play.Trick==Trick.Snare ? target : null;
    }
    internal bool SpendBind(object target,float now)
    {
        if(target!=bindingTarget || !float.IsFinite(now) || now>=followUntil || now<last)return false;
        bindingTarget=null;
        return true;
    }
    public static int BonusLimit(int level)
    {
        int training = Math.Clamp(level / 2 - 3, 0, 20);
        return 10 + 6 * Math.Clamp(level, 0, 3) + training + Math.Min(training, 10);
    }

    public bool Accept(float now,int slot,int form,int level,float distance,bool pursuit=false)
    {
        if(slot is not (0 or 1 or 2 or 4)||form is <0 or >5||level is <1 or >100||
            !float.IsFinite(distance)||!float.IsFinite(now)||distance<0||
            now<last||now<next[slot]||slot>=2&&form==0||slot==4&&level<6)return false;
        float range=slot switch{
            0=>form==2?18:8, 1=>form==2?30:20, 2=>6, _=>form==5?30:9
        };
        // Allow one motion sample of skew and modest internet jitter.
        if(pursuit&&slot==0&&form==2)range+=4;
        if(distance>range+1.75f)return false;
        last=now+.075f;
        next[slot]=now+(slot switch{0=>.125f,1=>.16f,2=>.3f,_=>1f});
        return true;
    }
    public bool AcceptTechnique(float now,int id,int variant,int form,int level,int cleared,bool released,
        float distance,out Technique art)
    {
        art=Technique.Get(id,form,variant);
        var school=variant>=School.Offset ? School.Find(form,variant-School.Offset) : null;
        var discipline=id==14 && variant>0 ? Journey.FindDiscipline(form,variant-1) : null;
        if(!art.Attack || form is <1 or >5 || level is <1 or >100 || cleared is <0 or >3 ||
            (school!=null ? id is not (11 or 12) || cleared<school.Gate : id is not (12 or 14) && variant!=0) ||
            (id==12 && !released) ||
            (discipline!=null && (cleared<discipline.MinCleared || level<discipline.MinLevel)) ||
            (id is 7 or 8 or 13 && cleared<1) || (id==10 && cleared<2) ||
            (id==12 && form==1 && variant==3 && cleared<2) ||
            (id==12 && form==3 && variant==2 && cleared<1) ||
            (id==12 && school==null && form is 3 or 5 && variant>=3 && cleared<3) ||
            !float.IsFinite(distance) || distance<0 || distance>art.Range+1.75f ||
            !float.IsFinite(now) || now<last || now<nextTechnique[id]) return false;
        last=now+.075f;
        nextTechnique[id]=now+art.Cooldown-.15f;
        return true;
    }
    public static int LimitTechnique(Technique art,int rolled,int level,int bonus,bool released,bool primary,
        School? school=null,int splashCount=1)
    {
        // The profile reports Arts. During V the scaling stat varies with the release.
        int max=BonusLimit(level);
        int percent=released || school!=null ? max : Math.Clamp(bonus,0,max);
        int power=art.Damage(16+2*(Math.Clamp(level,1,100)-1));
        if(school!=null)
        {
            int setup=art==school.Finale ? school.Bonus : school.Pattern==Pattern.Sting ? 20 : 0;
            power=(power*(100+setup)+50)/100;
        }
        int trained=(power*(100+percent)+50)/100;
        if(school!=null && !primary)
            trained=SchoolPlay.Splash(art==school.Starter?school.Play.Opener:school.Play.Finale,art,trained,splashCount);
        if(primary)trained+=(trained*35+50)/100; // Breaking cover can ambush the primary.
        return Math.Clamp(rolled,0,(trained*115+50)/100); // Lantern renown can add 15%.
    }

    public static int Limit(int rolled,int level,int form,int slot,int bonus,int step,bool counter)
    {
        int basis=12+2*(Math.Clamp(level,1,100)-1)+(form>0?4:0);
        int percent=slot switch{4=>form==5?600:500,2=>200,1=>form is 2 or 5?300:200,
            _=>counter?320:step==3?175:step==2?105:85};
        // Leave headroom for releases, style, mutations and ambushes.
        int cap=basis*percent*(100+Math.Clamp(bonus,0,BonusLimit(level)))/10000;
        return Math.Clamp(rolled,0,Math.Max(1,cap*(form==1&&slot==0?3:2)));
    }
}
