namespace Adventure;

// Transient local practice only. The owners supply confirmed gameplay
// events, not key presses, optimistic cast labels, or guessed timing.
internal enum DojoTrialMode { Free, Counter, Air }

internal sealed class DojoTrialProgress
{
    internal const int Goal=3;
    internal DojoTrialMode Mode {get;private set;}
    internal int Step {get;private set;}
    internal bool Complete=>Mode!=DojoTrialMode.Free&&Step==Goal;
    internal string Name=>Mode switch{DojoTrialMode.Counter=>"Counter",DojoTrialMode.Air=>"Air combo",_=>"Free spar"};
    internal void Cycle(){Mode=(DojoTrialMode)(((int)Mode+1)%3);Reset();}
    internal void Reset()=>Step=0;

    internal bool Defense(bool active,bool same,string timing)
    {
        if(!active||!same||Mode!=DojoTrialMode.Counter||Step!=0||
            timing is not ("Perfect parry" or "Perfect dodge"))return false;
        Step++;return true;
    }

    internal bool Launch(bool active,bool same,bool lifted)
    {
        if(!active||!same||!lifted||Mode!=DojoTrialMode.Air||Step!=1)return false;
        Step++;return true;
    }

    internal bool Contact(bool active,bool same,bool accepted,bool coreBasic,bool counter,bool counterOnSource,bool aerial,int combo,bool qualifiedFinale)
    {
        if(!active||!same||!accepted)return false;
        bool proof=Mode switch
        {
            DojoTrialMode.Counter when Step==1=>coreBasic&&counter&&counterOnSource,
            DojoTrialMode.Counter when Step==2=>qualifiedFinale,
            DojoTrialMode.Air when Step==0=>coreBasic&&!counter&&!aerial&&combo==1,
            DojoTrialMode.Air when Step==2=>coreBasic&&!counter&&aerial&&combo==3,
            _=>false
        };
        if(!proof)return false;
        Step++;return true;
    }
}
