using Godot;

namespace Adventure;

public partial class Expedition
{
    // Optional navigation only. The active ordinary wave and the first
    // living target already named by ContractHud remain the authority.
    // No target creation, targeting inputs, movement, checkpoint or award.
    internal static bool ContractWaveGuideRequested=
        OS.GetCmdlineUserArgs().Contains("--contract-wave-guide");
    static readonly Color ContractWaveGuideGold=new("ffda84");
    const float ContractWaveMarkerRange=220f;

    Foe? CurrentContractHudTarget()=>foes.Find(f=>f.ContractKind>=0&&f.Hp>0);

    Foe? ContractWaveGuideTarget()
    {
        if(!ContractWaveGuideRequested||!ContractActive||!ContractSoloChoice||Guest||
            duel||inDojo||j.OpeningActive||life<=0||contractRetry||
            contractChoicePending||writDuty!=null||contractEscort||scoutEscort!=null||
            practice!=null||courseGate!=null||RaidActive||WarActive||trackedPost!=null||invader!=null||
            !j.CanPlayContract(contractTier)||j.ContractStep(contractTier)!=contractStep)return null;
        return CurrentContractHudTarget();
    }

    string ContractWaveGuideName(Foe target)=>$"Wave {contractStep+1} / 3 · {FoeName(target)}";
}
