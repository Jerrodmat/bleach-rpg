using System.Text.Json.Serialization;

namespace Adventure;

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

    public bool DiscoverRoost(int index)
    {
        if (Route==0 || index is <0 or >=6 || index/2!=Realm || FoundRoost(index)) return false;
        // Either site welcomes the local spirit. Its second site respects the player's choice.
        if (!HasCompanion(Realm+1)) SelectedSpirit=Realm+1;
        RoostFlags |= 1<<index;
        return true;
    }
}
