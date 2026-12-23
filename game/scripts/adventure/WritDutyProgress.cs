namespace Adventure;

// Optional solo route through the existing contract, not another ledger.
// Only ordinary contract checkpoint receipts are durable.
internal sealed class WritDutyProgress
{
    public const int Tier=26, MaxIntegrity=3;
    public const float EntryRadius=3.6f;
    public int Room {get;private set;}
    public bool Entered {get;private set;}
    public int Integrity {get;private set;}
    public bool Defending=>Room==1&&Entered&&Integrity>0;
    public bool Failed=>Room==1&&Entered&&Integrity==0;
    public bool CanClear=>Entered&&!Failed;
    public static string Title(int room)=>room switch
    {
        0=>"Outer watch",1=>"Archive writ",_=>"Banner court"
    };
    public void Begin(int room)
    {
        Room=room;Entered=room==0;Integrity=MaxIntegrity;
    }
    public bool Enter(float distance)
    {
        if(Room is <1 or >2||Entered||!float.IsFinite(distance)||distance<0||distance>=EntryRadius)return false;
        Entered=true;
        return true;
    }
    public bool Hit()
    {
        if(!Defending)return false;
        Integrity--;
        return true;
    }
}
