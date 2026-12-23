using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    void CreditArt(int slot)
    {
        if (duel || !j.Awakened || !j.Unlocked(slot)) return;
        if (slot == 3 && !foes.Exists(f => f != practice && f.Hp > 0 && Engaged(f))) return;
        int before = j.ArtRank(slot);
        if (j.RecordArt(slot) && saveAt == 0) saveAt = time + 1;
        int rank = j.ArtRank(slot);
        for (int n = 1; n <= rank; n++) GrantPerk(j.PreviewPerk(slot,n));
        if (before == rank) return;
        audio.Play(AnimeSfxKind.KidoChime, 1.1f, -7);
        hud.TrainingHint = $"{j.Skill(slot)}   ·   Rank {rank}   /   {j.PreviewPerk(slot,rank).Describe(j.Route)}";
        trainingHintUntil = time + 4;
        SaveJourney();
    }

    void GrantPerk(Journey.ArtPerk perk)
    {
        energy = Mathf.Min(100,energy + perk.Spirit);
        life = Mathf.Min(MaxLife,life + perk.Heal);
        ward = Mathf.Max(ward,perk.Ward);
        if (perk.Step) dash = 0;
        if (perk.Slot > 0)
        {
            int index = perk.Slot-1;
            cooldown[index] = perk.Seconds == 0 ? 0 : Mathf.Max(0,cooldown[index]-perk.Seconds);
        }
    }

    void OpenArts()
    {
        if (duel || j.Route == 0) return;
        Close();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        var book = new ArtsBook();
        menus.AddChild(book);
        panel = book;
        book.Open(j,wardrobe.Forms[j.Route].AuraColor,OpenTraining,OpenMastery,slot=>OpenSkills(false,slot),Journal,Close);
    }
}
