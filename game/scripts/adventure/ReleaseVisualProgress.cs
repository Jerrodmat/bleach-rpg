namespace Adventure;

// The active release and its clock travel together when a player joins mid-fight.
internal enum Manifestation
{
    None, Shikai, Bankai, Bow, FinalForm, FinalForm2, Vollstandig,
    Instinct, Fullbring, Resurreccion, Segunda
}

internal readonly record struct ReleaseVisual(int Race, Motif Theme, Pattern Pattern, int Aspect,
    int Index=-1, bool Bankai=false, bool FinalForm=false, bool Vollstandig=false, bool Segunda=false,
    int Progress=0,bool LegacyZabimaru=false,bool TrueTwin=false,
    bool RimeCompletionPath=false,bool RimeComplete=false,bool DemiActive=false,bool ReforgedBankai=false)
{
    internal School? Equipped => School.Find(Race,Index);
    // Solo-only visual choice. Party Flags intentionally encode ordinary Bankai.
    internal bool IsLegacyZabimaru => Race==1 && Bankai && LegacyZabimaru && Equipped?.Name=="Spine Whip";
    internal bool IsTrueTwin => Race==1 && !Bankai && TrueTwin && Equipped?.Name=="Night Arc";
    internal bool IsRimePath => Race==1 && Bankai && RimeCompletionPath && Equipped?.Name=="Rime Crown";
    internal bool IsRimeComplete => IsRimePath && RimeComplete;
    internal bool IsDemiHollow => IsTrueTwin && DemiActive;
    internal bool IsReforgedBankai => Race==1 && Bankai && ReforgedBankai && Equipped?.Name=="Night Arc";
    internal SchoolLight? Light => Equipped is {} s ? SchoolLight.Designs[s.Name] : null;
    // Visual intensity above the base release. Evolution and attunement are
    // independent of the selected school, weapon and combat multipliers.
    internal float BurstPower => Race switch
    {
        1 when Bankai => 1f,
        1 when IsDemiHollow => .65f, // presentation intensity only
        2 when Vollstandig => 1f,
        2 when FinalForm => .55f,
        3 => Math.Clamp(Progress,0,5)/5f,
        4 => Math.Clamp(Progress,0,Journey.AttunementGoal)/(float)Journey.AttunementGoal,
        5 when Segunda => 1f,
        _ => 0f
    };
    // Age synchronizes animation only. The active release is an explicit player choice.
    internal Manifestation At(float age) => Race switch
    {
        1 => Bankai ? Manifestation.Bankai : Manifestation.Shikai,
        2 => Vollstandig ? Manifestation.Vollstandig : FinalForm ? Manifestation.FinalForm : Manifestation.Bow,
        3 => Manifestation.Instinct,
        4 => Manifestation.Fullbring,
        5 => Segunda ? Manifestation.Segunda : Manifestation.Resurreccion,
        _ => Manifestation.None
    };

    internal static string Label(Manifestation stage) => stage switch
    {
        Manifestation.FinalForm => "Final Form",
        Manifestation.FinalForm2 => "Final Form 2",
        Manifestation.Vollstandig => "Vollständig",
        Manifestation.Resurreccion => "Resurrección",
        Manifestation.Segunda => "Segunda Etapa",
        Manifestation.Instinct => "Ravenous Instinct",
        _ => stage.ToString()
    };

    // Party movement owns bits 0..11. Transmit bounded visual choices only.
    // Bits 20..22 carry the active form or the Hollow/Fullbring progress.
    // Bit 31 selects a catalog ID instead of the two default style nibbles.
    int Variant => Race switch
    {
        1 when Bankai => 1,
        2 => (FinalForm ? 1 : 0) | (Vollstandig ? 2 : 0),
        3 or 4 => Math.Clamp(Progress,0,5),
        5 => Math.Clamp(Aspect,0,2) + (Segunda ? 3 : 0),
        _ => 0
    };
    internal int Flags(float age) => (Equipped!=null ? int.MinValue|(Index<<12) :
        ((int)Theme << 12) | ((int)Pattern << 16)) |
        (Variant << 20) | (Math.Clamp((int)MathF.Round(age*20),0,240) << 23);

    internal static ReleaseVisual Read(int race, int flags, out float age)
    {
        age = Math.Min(240,(flags >> 23) & 255) * .05f;
        int variant=(flags >> 20) & 7;
        int aspect=race==5 && variant<6 ? variant%3 : 0;
        int index=flags<0 ? (flags>>12)&255 : -1;
        var school=index<0 ? null : School.Find(race,index);
        var theme=school?.Motif ?? (flags<0 ? Motif.Star : (Motif)((flags>>12)&15));
        var pattern=school?.Pattern ?? (flags<0 ? Pattern.Duel : (Pattern)((flags>>16)&15));
        return new(race,theme,pattern,aspect,school==null ? -1 : index,
            Bankai: race==1 && variant==1,
            FinalForm: race==2 && variant is 1 or 3,
            Vollstandig: race==2 && variant is 2 or 3,
            Segunda: race==5 && variant is >=3 and <=5,
            Progress: race is 3 or 4 && variant<=5 ? variant : 0);
    }
}
