using System.Numerics;
using System.Text.Json.Serialization;

namespace Adventure;

public sealed partial class Journey
{
    // Bit 6 is opt-in; bits 0–5 are the actual six distinct ordinary
    // patrol IDs. Zero/missing is the original kill bounty, not a new job.
    const int PrecisionFlag=64;
    [JsonInclude] private int[] PrecisionBountyMasks {get;set;}=new int[3];

    internal bool PrecisionBounty(int realm)=>realm is >=0 and <3&&
        PrecisionBountyMasks is {Length:3}&&PrecisionBountyMasks[realm] is >=PrecisionFlag and <2*PrecisionFlag&&
        Jobs[realm] is >=0 and <=3;
    internal bool PrecisionPatrolProved(int id)=>id is >=1 and <=6&&PrecisionBounty(Realm)&&
        (PrecisionBountyMasks[Realm]&(1<<(id-1)))!=0;
    internal bool BeginBounty(bool precision)
    {
        if(Route==0||OpeningActive||Jobs[Realm]>=0||precision&&!Awakened)return false;
        ClearPrecisionBounty(Realm);
        Jobs[Realm]=0;
        if(precision)PrecisionBountyMasks[Realm]=PrecisionFlag;
        return true;
    }
    internal bool AbandonPrecisionBounty()
    {
        if(!PrecisionBounty(Realm)||Jobs[Realm]>=3)return false;
        Jobs[Realm]=-1;ClearPrecisionBounty(Realm);return true;
    }
    internal bool RecordBountyKill(int realm)
    {
        if(realm!=Realm||Jobs[realm] is <0 or >=3||PrecisionBounty(realm))return false;
        Jobs[realm]++;return true;
    }
    // Only actual same-source accepted primary counters call this from combat.
    internal bool RecordPrecisionPatrol(int id)
    {
        if(!Awakened||OpeningActive||!PrecisionBounty(Realm)||Jobs[Realm]>=3||
            id is <1 or >6||PrecisionPatrolProved(id))return false;
        PrecisionBountyMasks[Realm]|=1<<(id-1);
        Jobs[Realm]++;
        return true;
    }
    void ClearPrecisionBounty(int realm)
    {
        if(PrecisionBountyMasks is not {Length:3})PrecisionBountyMasks=new int[3];
        PrecisionBountyMasks[realm]=0;
    }
    internal void ValidatePrecisionBounties()
    {
        // Missing array on older saves preserves every ordinary bounty.
        if(PrecisionBountyMasks is not {Length:3})PrecisionBountyMasks=new int[3];
        for(int realm=0;realm<3;realm++)
        {
            int data=PrecisionBountyMasks[realm];
            if(data==0)continue;
            if(!Awakened||OpeningActive||data is <PrecisionFlag or >=2*PrecisionFlag||
                Jobs[realm] is <0 or >3||BitOperations.PopCount((uint)(data&63))!=Jobs[realm])
            {
                // Never turn malformed alternative proof into a payable
                // normal bounty. Other realms and old zero entries survive.
                PrecisionBountyMasks[realm]=0;Jobs[realm]=-1;
            }
        }
    }
}
