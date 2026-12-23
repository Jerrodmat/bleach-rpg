using System.Text.Json.Serialization;

namespace Adventure;

// Read-only routing choice for an existing collectible; never discovers it.
internal enum RoostRouteAction { None, Here, RealmGate, Sealed, Opening }

public sealed partial class Journey
{
    [JsonInclude] private int RoostFlags { get; set; }
    [JsonInclude] private int SelectedSpirit { get; set; }
    public bool FoundRoost(int index) => index is >=0 and <6 && (RoostFlags & (1<<index))!=0;
    public bool HasCompanion(int id) => id is >=1 and <=3 && (FoundRoost(2*id-2) || FoundRoost(2*id-1));
    public int Companion => HasCompanion(SelectedSpirit) ? SelectedSpirit : 0;

    public bool ChooseCompanion(int id)
    {
        if (id==Companion || (id!=0 && !HasCompanion(id))) return false;
        SelectedSpirit=id;
        return true;
    }

    internal RoostRouteAction RoostRoute(int index)
    {
        if(Route==0||index is <0 or >=6||FoundRoost(index))return RoostRouteAction.None;
        if(OpeningActive)return RoostRouteAction.Opening;
        if(index/2==Realm)return RoostRouteAction.Here;
        return CanTravel(index/2)?RoostRouteAction.RealmGate:RoostRouteAction.Sealed;
    }

    public bool DiscoverRoost(int index)
    {
        if (Route==0 || index is <0 or >=6 || index/2!=Realm || FoundRoost(index)) return false;
        // Either site welcomes the local spirit. Its second site respects the player's choice.
        if (!HasCompanion(Realm+1)) SelectedSpirit=Realm+1;
        RoostFlags |= 1<<index;
        return true;
    }
}
