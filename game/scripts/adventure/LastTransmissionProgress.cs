using System.Text.Json.Serialization;
namespace Adventure;

internal enum TransmissionStage { Offered,HillListen,FreightListen,HillDeliver,FreightDeliver,HillOpen,FreightOpen }
internal static class LastTransmissionBook
{
    internal static bool Enabled;
    internal const float ListenSeconds=1.25f;
    internal static bool Hill(TransmissionStage stage)=>stage is TransmissionStage.HillListen or TransmissionStage.HillDeliver or TransmissionStage.HillOpen;
    internal static bool Listening(TransmissionStage stage)=>stage is TransmissionStage.HillListen or TransmissionStage.FreightListen;
    internal static bool Delivering(TransmissionStage stage)=>stage is TransmissionStage.HillDeliver or TransmissionStage.FreightDeliver;
    internal static bool Open(TransmissionStage stage)=>stage is TransmissionStage.HillOpen or TransmissionStage.FreightOpen;
    internal static string Site(TransmissionStage stage)=>Hill(stage)?"Hilltop station · south walk":"East freight yard · south apron";
}
internal sealed class TransmissionListen
{
    internal float Held {get;private set;}
    internal void Reset()=>Held=0;
    internal bool Step(float dt,bool eligible)
    {
        if(!eligible||!float.IsFinite(dt)||dt<=0||dt>.1f){Reset();return false;}
        Held=Math.Min(LastTransmissionBook.ListenSeconds,Held+dt);
        return Held>=LastTransmissionBook.ListenSeconds;
    }
}

public sealed partial class Journey
{
    [JsonInclude] private int LastTransmissionRecord {get;set;}
    internal TransmissionStage LastTransmission=>LastTransmissionRecord is >=0 and <=6?(TransmissionStage)LastTransmissionRecord:TransmissionStage.Offered;
    internal bool LastTransmissionAvailable=>Realm==0&&Awakened&&!OpeningActive&&!IsTestRun&&HasDeed(0)&&HasDeed(1)&&HasDeed(2)&&
        Settlement.All.Any(site=>site.Realm==0&&Settled(site.Origin));
    internal bool ChooseTransmission(bool hill)
    {
        if(!LastTransmissionBook.Enabled||!LastTransmissionAvailable||LastTransmission!=TransmissionStage.Offered)return false;
        LastTransmissionRecord=(int)(hill?TransmissionStage.HillListen:TransmissionStage.FreightListen);return true;
    }
    internal bool HearTransmission()
    {
        if(!LastTransmissionBook.Enabled||!LastTransmissionAvailable||!LastTransmissionBook.Listening(LastTransmission))return false;
        LastTransmissionRecord=(int)(LastTransmissionBook.Hill(LastTransmission)?TransmissionStage.HillDeliver:TransmissionStage.FreightDeliver);return true;
    }
    internal bool DeliverTransmission(bool hill)
    {
        if(!LastTransmissionBook.Enabled||!LastTransmissionAvailable||!LastTransmissionBook.Delivering(LastTransmission)||
            LastTransmissionBook.Hill(LastTransmission)!=hill)return false;
        LastTransmissionRecord=(int)(hill?TransmissionStage.HillOpen:TransmissionStage.FreightOpen);return true;
    }
    // Same existing single-charge slot, ownership and auto-consumption.
    // The new cache only refills EMPTY; it does not replace an item.
    internal bool PackTransmissionSupply(bool hill,int origin)
    {
        if(!LastTransmissionBook.Enabled||!LastTransmissionAvailable||!LastTransmissionBook.Open(LastTransmission)||
            LastTransmissionBook.Hill(LastTransmission)!=hill||SupplyPacked||!SupplyRecipe(origin))return false;
        ProvisionOrigin=origin==Route?0:origin;Provisioned=true;return true;
    }
}
