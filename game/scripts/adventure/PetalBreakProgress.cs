namespace Adventure;

public sealed partial class Journey
{
    internal bool CanReadPetals=>!IsTestRun&&!IsDraftRehearsal&&Route==1&&Realm==2&&Cleared==3&&
        RaidCleared&&BankaiUnlocked&&Stats.Technique(Discipline.Arts)&&
        ActiveSchool is {Name:"Orchid Rain"} s&&Proven(s);
}

// A Gather is a ticket for one exact opening, never for the next shield or half.
internal sealed class PetalRead
{
    internal bool Won {get;private set;}
    internal bool Open {get;private set;}
    internal bool Spread {get;private set;}
    internal string Miss {get;private set;}="";
    float until;
    bool second;
    static bool Core(float gap)=>gap>=0&&gap<RaidProgress.GatherInnerRadius;
    void Fail(string reason)
    {
        Open=Spread=false;
        Miss=reason;
    }

    internal void Observe(RaidProgress raid,RaidPhase? impact,float now,bool grounded,float gap)
    {
        if(Won)return;
        if(Open&&(raid.Phase!=RaidPhase.Exposed||raid.Second!=second||raid.Until!=until||
            now>=until||gap>SignatureProgress.Radius))Fail("Lost opening");
        // The late responsive first beat leads to a reply, never directly to an opening.
        if(impact!=RaidPhase.Gather||raid.Phase!=RaidPhase.Exposed||!raid.Responsive||now>=raid.Until)return;
        if(!grounded||!Core(gap)){Fail("Missed center");return;}
        Open=true;Spread=false;Miss="";until=raid.Until;second=raid.Second;
    }

    internal void Hit(RaidProgress raid,float now,int id,int dealt,bool bankai,bool grounded,
        float gap,bool retreated,bool paired)
    {
        Observe(raid,null,now,grounded,gap);
        if(!Open||Won||dealt<=0)return;
        if(!bankai){Fail("Need Bankai");return;}
        if(!grounded){Fail("Airborne");return;}
        if(id==11)
        {
            if(!Core(gap)){Fail("Storm too far");return;}
            Spread=true;
        }
        if(id!=12)return;
        if(!Spread){Fail("Storm first");return;}
        if(!retreated){Fail("No recast");return;}
        if(!paired||gap is not (>=8 and <=SignatureProgress.Radius)){Fail("Need outer pair");return;}
        Won=true;Open=Spread=false;
    }
}
