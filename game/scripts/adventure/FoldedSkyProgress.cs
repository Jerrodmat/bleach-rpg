using System.Numerics;
using System.Text.Json.Serialization;

namespace Adventure;

public sealed partial class Journey
{
    // Only the finished drawing crosses a load. A disabled client running
    // this patch still round-trips the original inscription, even after a swap.
    [JsonInclude, JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)]
    private Schrift FoldedSkyInk { get; set; }

    internal bool CanFoldSky => Cleared==3 && VollstandigUnlocked && SurveyLetters>=2 &&
        CurrentSchrift is (Schrift.Horizon or Schrift.Tithe) && !IsTestRun && !IsDraftRehearsal;
    internal Schrift FoldedSky => Cleared==3 && VollstandigUnlocked && SurveyLetters>=2 &&
        FoldedSkyInk is (Schrift.Horizon or Schrift.Tithe) && SchriftCount(FoldedSkyInk)==SchriftBook.Goal
        ? FoldedSkyInk : Schrift.None;
    internal bool SkyPageBlank => FoldedSkyInk==Schrift.None;

    internal bool InkFoldedSky(FoldedSkyRun run)
    {
        if(!SkyPageBlank || !run.ReadyToInk(this))return false;
        FoldedSkyInk=run.Letter;
        return true;
    }
}

// A run belongs to one character, world and release object. The field passes
// one accepted action, never one mark per piercing or splash victim.
internal sealed class FoldedSkyRun
{
    readonly Journey owner;
    readonly ReleaseState bow;
    readonly int realm;
    internal Schrift Letter { get; }
    internal int Marks { get; private set; }
    internal bool Complete => Marks==3;
    internal int NextArt => (Letter==Schrift.Horizon)==(Marks!=1)?1:2;
    internal Vector2 Start { get; private set; }
    Vector2 previous,integrated,sampled;
    float clock,remaining;
    ulong frame;

    internal FoldedSkyRun(Journey j,ReleaseState release)
    {
        owner=j;bow=release;realm=j.Realm;Letter=j.CurrentSchrift;
    }
    internal bool Matches(Journey j)=>owner==j && j.CanFoldSky && j.SkyPageBlank &&
        j.CurrentSchrift==Letter && j.Realm==realm;
    internal bool Current(Journey j,ReleaseState release)=>Matches(j) && release==bow;
    internal bool ReadyToInk(Journey j)=>Complete && Matches(j) && Peak && bow.Remaining==remaining;
    bool Peak => bow.Active && bow.Vollstandig && float.IsFinite(bow.Remaining);
    static bool Finite(Vector2 p)=>float.IsFinite(p.X)&&float.IsFinite(p.Y);
    internal void Break()=>Marks=0;

    // Compare the real sliding displacement with the integrated travel.
    // A warp, skipped physics sample, changed release or clock jump tears
    // the fold. Repeated delivery in the same frame cannot add distance.
    internal bool Observe(Vector2 point,Vector2 slide,float now,float dt,ulong tick)
    {
        if(Marks==0 || Complete)return true;
        if(tick==frame && now==clock && Peak && bow.Remaining==remaining &&
            point==sampled && Finite(slide))return true;
        bool valid=Peak && Finite(point) && Finite(slide) && float.IsFinite(now) &&
            dt is >0 and <=.1f && tick==frame+1 && now>clock && bow.Remaining<remaining &&
            MathF.Abs(now-clock-dt)<.005f && MathF.Abs(remaining-bow.Remaining-dt)<.002f &&
            slide.Length()<=55*dt+.06f && Vector2.Distance(integrated+slide,point)<.06f;
        if(!valid){Break();return false;}
        integrated+=slide;sampled=point;clock=now;remaining=bow.Remaining;frame=tick;
        return true;
    }

    internal bool Land(Journey j,ReleaseState release,int slot,float farthest,Vector2 point,float now,ulong tick)
    {
        if(!Current(j,release)||!Peak||!Finite(point)||!float.IsFinite(now))
        {Break();return false;}
        if(Complete || slot!=NextArt || !float.IsFinite(farthest) ||
            (slot==1 ? farthest is <14 or >30 : farthest is <0 or >6))return false;
        if(Marks==0)
        {
            Start=integrated=sampled=point;clock=now;remaining=bow.Remaining;frame=tick;
        }
        else
        {
            if(tick!=frame || now!=clock || bow.Remaining!=remaining || point!=sampled)
            {Break();return false;}
            if(Vector2.Distance(previous,point)<6 || Marks==2&&Vector2.Distance(Start,point)>3)return false;
        }
        previous=point;Marks++;
        return true;
    }
}
