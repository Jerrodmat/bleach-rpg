using System.Text.Json.Serialization;

namespace Adventure;

internal enum DispatchCase { Unread, Copied, Forgery, Posted, Confidential }
internal enum ScoutPack { Missing, Tracked, Sheltered, Decoy, Defended }

// A short walk through the level center of Leviathan Ribs. The same coordinates
// drive the visible sand and the test for standing in a shadow. No countdown.
internal static class RibShadows
{
    internal const int Count = 3;
    internal static int SafeSide(int row) => row==1 ? 1 : -1;
    internal static (float X,float Z) Spot(int row,int side) => (38+side*4,-88+row*5);
    internal static int Step(int row,float x,float y,float z)
    {
        if (row is <0 or >=Count || MathF.Abs(y)>1.1f) return 0;
        int side = x<38 ? -1 : 1;
        var spot = Spot(row,side);
        if ((x-spot.X)*(x-spot.X)+(z-spot.Z)*(z-spot.Z)>1.6f*1.6f) return 0;
        return side==SafeSide(row) ? 1 : -1;
    }
}

public sealed partial class Journey
{
    [JsonInclude] internal DispatchCase Dispatch { get; private set; }
    [JsonInclude] internal ScoutPack Scouts { get; private set; }
    internal bool HasRealmAftermath => !OpeningActive && Awakened && RealmVisitStep(Realm)==3;

    internal bool TraceOrder(DispatchCase action)
    {
        if (!HasRealmAftermath || Realm!=1) return false;
        bool valid = (Dispatch,action) is
            (DispatchCase.Unread,DispatchCase.Copied) or
            (DispatchCase.Copied,DispatchCase.Forgery) or
            (DispatchCase.Forgery,DispatchCase.Posted or DispatchCase.Confidential);
        if (valid) Dispatch=action;
        return valid;
    }

    internal bool GuidePack(ScoutPack action)
    {
        if (!HasRealmAftermath || Realm!=2) return false;
        bool valid = (Scouts,action) is
            (ScoutPack.Missing,ScoutPack.Tracked) or
            (ScoutPack.Tracked,ScoutPack.Sheltered) or
            (ScoutPack.Sheltered,ScoutPack.Decoy or ScoutPack.Defended);
        if (valid) Scouts=action;
        return valid;
    }
}
