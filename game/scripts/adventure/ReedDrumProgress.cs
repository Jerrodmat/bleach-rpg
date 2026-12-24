using System.Numerics;

namespace Adventure;

// A transient rehearsal of the actual wave footprint. No saved flag,
// currency transfer, practice target, skill grant or attack lives here.
internal sealed class ReedDrumStudy
{
    internal const int Roost=3, Skill=5+Roost;
    internal static readonly Vector3[] Reeds=[new(-3,0,5),new(3,0,5),new(0,0,-3.5f)];
    internal bool Pair {get;private set;}
    Vector3 last;
    ulong frame;

    internal static int Footprint(Vector3 from,Technique art,int clear)
    {
        if(art.Shape!=TechniqueShape.Wave)return 0;
        int hits=0;
        for(int i=0;i<Reeds.Length;i++)
            if((clear&(1<<i))!=0&&Vector3.Distance(from,Reeds[i])<=art.Range)hits|=1<<i;
        return hits;
    }

    static bool Ground(Vector3 p)=>MathF.Abs(p.X)<=7&&MathF.Abs(p.Y)<=.25f&&p.Z is >=-5 and <=13;

    // Only the walk from the first reading to the real roost is continuous.
    // A menu gap, flight, teleport or combat requires a fresh first reading.
    internal void Observe(Vector3 p,ulong tick,float dt,bool quietGround)
    {
        if(!Pair)return;
        if(!quietGround||!Ground(p)||!float.IsFinite(dt)||dt<=0||dt>.1f||
            (tick!=frame&&tick!=frame+1)||Vector3.Distance(p,last)>9*dt+.035f)
        {Pair=false;return;}
        last=p;frame=tick;
    }

    // Success means the existing physical E interaction may proceed. A soft
    // miss lets the player adjust aim without restarting the entire lesson.
    internal bool Measure(Vector3 p,ulong tick,bool sensing,bool quietGround,int footprint,bool atRoost)
    {
        if(!sensing||!quietGround||!Ground(p))return false;
        if(!Pair)
        {
            if(footprint==3&&!atRoost&&p.Z>=5){Pair=true;frame=tick;last=p;}
            return false;
        }
        if((tick!=frame&&tick!=frame+1)||Vector3.Distance(last,p)>.04f)
        {Pair=false;return false;}
        if(!atRoost||footprint!=7)return false;
        Pair=false;return true;
    }
}

public sealed partial class Journey
{
    internal bool CanStudyTempleDrum=>Realm==1&&Route>0&&Awakened&&Cleared>=1&&!OpeningActive&&!IsTestRun&&
        Settled(1)&&RoostRoute(ReedDrumStudy.Roost)==RoostRouteAction.Here&&!LearnedSkill(ReedDrumStudy.Skill);
}
