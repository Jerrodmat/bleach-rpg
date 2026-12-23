namespace Adventure;

// The six roaming hunt slots alternate between the local watch and the Pact.
// Bosses, scripted duels, rifts and contract opponents keep their own rules.
internal readonly record struct PatrolStanding(Banner Side,int Rank)
{
    internal static Banner Colors(int id)=>id switch{
        1 or 3 or 5=>Banner.Home, 2 or 4 or 6=>Banner.Lantern, _=>Banner.None
    };
    internal int Attitude(int id)
    {
        var patrol=Colors(id);
        if(Side==Banner.None||patrol==Banner.None)return 0;
        return Side==patrol?-1:1;
    }
    internal float Radius(int id,float basis)
    {
        if(Attitude(id)<0)return 0;
        // Suppression still works on an ordinary patrol. Bursting deliberately draws attention.
        if(basis!=9)return basis;
        return basis+Attitude(id)*(1+Math.Clamp(Rank,0,3));
    }
    // Hunters, flankers and sentries have increasing seniority on both sides.
    internal static int Grade(int id)=>id is >=1 and <=6?(id-1)%3:-1;
    internal bool SeniorTo(int id)=>Attitude(id)<0&&Rank>Grade(id);
    internal int CallRange(int id)=>Attitude(id)<0?(SeniorTo(id)?36:24):0;
    internal int CoverPercent(int id)=>Attitude(id)<0?(SeniorTo(id)?50:30):0;
    internal float ThreatScore(int id,float distanceSquared)
    {
        // In a contested circle all are targets, but enemies seek decorated intruders first.
        float weight=DistrictLife.IsGuard(id)?(Side==Banner.None?1:1.12f+.12f*Rank):
            1+Attitude(id)*(.08f+.06f*Rank);
        return distanceSquared/(weight*weight);
    }
}

// Every patrol remembers individual offenders. A wound from a different
// player must never expose a friendly bystander to pursuit or splash damage.
internal sealed class PatrolDuty
{
    internal const int TemperSeconds=25;
    readonly Dictionary<long,float> offended=[];
    internal long Escort {get;private set;}
    internal int Priority {get;private set;}
    internal float Until {get;private set;}
    internal bool Angry(long player,float now)=>offended.TryGetValue(player,out float end)&&now<end;
    internal void Provoke(long player,float now)
    {
        offended[player]=now+TemperSeconds;
        if(Escort==player)Dismiss();
    }
    internal bool Available(long player,int rank,float now)=>!Angry(player,now)&&
        (Escort==player||now>=Until||rank>Priority);
    internal void Assign(long player,int rank,float now)
    {
        Escort=player; Priority=rank; Until=now+9;
    }
    internal void Dismiss(){Escort=0;Until=0;Priority=0;}
    internal void Forget(long player){
        offended.Remove(player);
        if(Escort==player)Dismiss();
    }
    internal void Reset(){offended.Clear();Dismiss();}
}

public sealed partial class Journey
{
    internal PatrolStanding PatrolIdentity => new(Allegiance,Reputation(Allegiance)/2);
}
