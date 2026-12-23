using System;
using System.Text.Json.Serialization;

namespace Adventure;

public sealed partial class Journey
{
    // Additive save option, never a second school ID or a story rewrite.
    // The ordinary true Sōō remains the default for all old saves.
    [JsonInclude] private bool PreferLegacyZabimaru { get; set; }

    School? Zabimaru => Route==1 ? Array.Find(Schools,s=>s.Name=="Spine Whip") : null;
    internal bool LegacyZabimaruUnlocked => BankaiUnlocked && Zabimaru is {} s && Proven(s);
    internal bool LegacyZabimaruSelected => LegacyZabimaruUnlocked &&
        PreferLegacyZabimaru && ActiveSchool?.Name=="Spine Whip";
    internal bool SelectLegacyZabimaru(bool legacy)
    {
        if(ActiveSchool?.Name!="Spine Whip" || !BankaiUnlocked ||
            (legacy && !LegacyZabimaruUnlocked))return false;
        PreferLegacyZabimaru=legacy;
        return true;
    }

    [JsonInclude] private bool PreferTwinZangetsu { get; set; }
    // The third optional selection uses the already-unlocked true twin school.
    [JsonInclude] private bool PreferDemiHollow { get; set; }

    School? Zangetsu => Route==1 ? Array.Find(Schools,s=>s.Name=="Night Arc") : null;
    internal bool TwinZangetsuUnlocked => BankaiUnlocked && Zangetsu is {} s && Proven(s);
    internal bool TwinZangetsuSelected => TwinZangetsuUnlocked &&
        PreferTwinZangetsu && ActiveSchool?.Name=="Night Arc";
    internal bool SelectTwinZangetsu(bool twin)
    {
        if(ActiveSchool?.Name!="Night Arc" || !BankaiUnlocked ||
            (twin && !TwinZangetsuUnlocked))return false;
        PreferTwinZangetsu=twin;
        PreferDemiHollow=false; // explicit original or regular twin selection
        return true;
    }

    internal bool DemiHollowSelected => TwinZangetsuSelected && PreferDemiHollow;
    internal bool SelectDemiHollow()
    {
        if(ActiveSchool?.Name!="Night Arc" || !TwinZangetsuUnlocked)return false;
        PreferTwinZangetsu=true;
        PreferDemiHollow=true;
        return true;
    }

    // Optional solo completion follows the canonical ice-flower depletion;
    // the compressed 12-second combat clock is a game adaptation.
    [JsonInclude] private bool PreferRimeCompletion { get; set; }

    School? RimeSchool => Route==1 ? Array.Find(Schools,s=>s.Name=="Rime Crown") : null;
    internal bool RimeCompletionUnlocked => BankaiUnlocked && RimeSchool is {} s && Proven(s);
    internal bool RimeCompletionSelected => RimeCompletionUnlocked &&
        PreferRimeCompletion && ActiveSchool?.Name=="Rime Crown";
    internal bool SelectRimeCompletion(bool complete)
    {
        if(ActiveSchool?.Name!="Rime Crown" || !BankaiUnlocked ||
            (complete && !RimeCompletionUnlocked))return false;
        PreferRimeCompletion=complete;
        return true;
    }

    internal void ValidateSchoolForms()
    {
        if(!LegacyZabimaruUnlocked)PreferLegacyZabimaru=false;
        if(!TwinZangetsuUnlocked)PreferTwinZangetsu=false;
        if(!PreferTwinZangetsu)PreferDemiHollow=false;
        if(!RimeCompletionUnlocked)PreferRimeCompletion=false;
    }
}
