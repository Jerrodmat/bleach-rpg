using Godot;

namespace Adventure;

public partial class Expedition
{
    readonly DojoTrialProgress dojoTrial=new();
    bool DojoTrialReflection(Foe f)=>inDojo&&foes.Count==1&&f==foes[0];

    void CycleDojoTrial()
    {
        if(!inDojo)return;
        mirrorRelay?.Leave();
        dojoTrial.Cycle();
        if(dojoTrial.Mode!=DojoTrialMode.Free)dojoDuel=true;
        ResetDojo();
        Notify(dojoTrial.Mode==DojoTrialMode.Free?"Free spar · H for lessons":
            dojoTrial.Name+" lesson · Real rival active");
    }

    void DojoTrialDefense(Foe source,string label)
    {
        if(mirrorRelay is {Active:true})MirrorRelayDefense(source,label);
        if(dojoTrial.Defense(dojoDuel,DojoTrialReflection(source),label))
            Notify("Precision confirmed · LMB counter before the opening ends");
    }

    void DojoTrialLaunch(Foe source)
    {
        // Only the already-accepted Jump-linked Lift calls this hook; the
        // source's actual upward speed confirms the ordinary launch occurred.
        if(dojoTrial.Launch(dojoDuel,DojoTrialReflection(source),source.Vertical>0))
            Notify("Launch confirmed · Follow with an airborne three-hit string");
    }

    void DojoTrialContact(Foe source,int slot,bool extra,int techniqueId,int schoolBonus)
    {
        if(!extra&&mirrorRelay is {Active:true})MirrorRelayContact(source,slot);
        // Called only by the accepted primary's positive dojoDamage update,
        // not from DojoSuccess or an optimistic paired-cast indicator.
        bool qualified=techniqueId==12&&j.ActiveSchool is {} school&&schoolBonus==school.Bonus;
        if(!dojoTrial.Contact(dojoDuel,DojoTrialReflection(source),true,!extra&&slot==0,
            flow.Countering,counterTarget==source,flow.Aerial,flow.Step,qualified))return;
        if(dojoTrial.Complete)
        {
            // The ordinary paired finale already owns its celebration.
            if(dojoTrial.Mode==DojoTrialMode.Air)Pulse(source.A.Pos,2.25f,SpiritTone,.36f);
            Notify(dojoTrial.Name+" lesson complete · H next / R repeat");
        }
        else Notify(dojoTrial.Mode==DojoTrialMode.Counter?"Counter confirmed · Land your school's qualified pair":
            "Ground opener confirmed · Space during its linked recovery");
    }

    string DojoTrialInstruction(string pair)
    {
        if(dojoTrial.Complete)return "Lesson complete · H for next / R repeat.";
        if(!dojoDuel)return "F · Resume the rival to continue.";
        return dojoTrial.Mode switch
        {
            DojoTrialMode.Counter when dojoTrial.Step==0=>"Tap RMB at impact or Shift as the red ring closes.",
            DojoTrialMode.Counter when dojoTrial.Step==1=>"LMB · Land the actual counter. If the opening expires, defend precisely again.",
            DojoTrialMode.Counter=>pair,
            DojoTrialMode.Air when dojoTrial.Step==0=>"LMB · Land the first grounded strike.",
            DojoTrialMode.Air when dojoTrial.Step==1=>"Space after a confirmed ground hit · Lift the rival.",
            _=>"LMB · Land the third strike of an airborne combo."
        };
    }
}
