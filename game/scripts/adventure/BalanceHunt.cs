namespace Adventure;

public partial class Expedition
{
    // Awakening changes the hunt without reloading the world. A wounded
    // opponent keeps its remaining HP. A corpse gets the new cap on respawn.
    void RefreshHuntHealth()
    {
        int maximum = Balance.FoeHp(j.Realm, false, j.Awakened);
        foreach (var foe in foes)
        {
            if (foe.Heavyweight || foe.ContractKind>=0 || foe == practice || foe.InvasionRole != RiftPhase.Quiet) continue;
            if (foe.Hp == foe.Max) foe.Hp = maximum;
            foe.Max = maximum;
        }
    }
}
