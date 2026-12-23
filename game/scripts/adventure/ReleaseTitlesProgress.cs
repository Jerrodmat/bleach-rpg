namespace Adventure;

// Old English keys are persisted in Journey files and used by combat lookups.
// Display titles may change without rewriting a save or a party roster.
internal static partial class ReleaseTitles
{
    internal static (string Title,string? Advanced) For(string key) =>
        Blades.TryGetValue(key,out var blade)?blade:
        Bows.TryGetValue(key,out var bow)?bow:Masks[key];

    // Manifestation is a gameplay phase, not proof that a particular source
    // ability has that release. Keep phase prefixes so players can recognise
    // their control/progression state and retain the catalog title verbatim.
    static bool BladeTechnique(string key) => key is
        "Static Palm" or "Cicada Shell" or "Storm Verse" or "Sixfold Seal" or
        "Rain Clinic" or "Split Visor" or "Spirit Orchard" or "Black Zenith" or
        "Twin Bones" or "Passing Needle" or "Grasshopper" or "Four Gates" or
        "Storm Cat" or "Paper Hawk" or "Bear Print" or "Cinder Bird" or "Hunger Blade";

    static string BladePhase(School s, bool bankai)
    {
        if(!bankai)
        {
            var kind=BladeTechnique(s.Name)?"Shikai (game phase; technique)":s.Name switch
            {
                "Sacred Mirror"=>"Shikai (game phase; inherited blade)",
                "Bare Steel"=>"Shikai (game phase; exceptional blade)",
                _=>"Shikai"
            };
            return $"{kind} · {s.Title}";
        }
        string phase=s.Name switch
        {
            "Still Mirror"=>"Bankai (fan concept)",
            "Wild Cleaver"=>"Bankai (canon unnamed)",
            "Red Salve"=>"Bankai (game phase; Akeiro is Shikai)",
            "Black Script"=>"Bankai (game phase; Shin’uchi)",
            "Twin Harvest"=>"Bankai (novel)",
            "Backwards Sun"=>"Bankai (TYBW anime/novel)",
            "Fate Shuttle"=>"Bankai (TYBW anime)",
            "Furnace Hook"=>"Bankai (TV-only)",
            "Sacred Mirror" or "Bare Steel"=>"Bankai (game phase; unrevealed)",
            _ when BladeTechnique(s.Name)=>"Bankai (game phase; not a Bankai)",
            _ when s.AdvancedTitle==null=>"Bankai (game phase; canon unverified)",
            _=>"Bankai"
        };
        return $"{phase} · {s.AdvancedTitle??s.Title}";
    }

    static bool ArrancarTechnique(string key) => key is
        "Steel Skin" or "Echo Step" or "Pulse Hunter" or "Paired Suns" or
        "Chimera Heart" or "Royal Scar" or "Exile Box" or "Twin Flare" or
        "Rain Shark" or "Sky Panther";

    static bool BountAdaptation(string key) => key is
        "Storm Locket" or "Coal Ring" or "Silver Beads" or "Scale Belt" or
        "Bottle Caps" or "Folding Fan" or "Seed Earrings" or "Whale Brooch" or
        "Marked Cards" or "Mantis Pin" or "Blood Vial";

    internal static string StageTitle(ReleaseVisual visual,Manifestation stage)
    {
        var s=visual.Equipped;
        if(s==null)return ReleaseVisual.Label(stage);
        if(stage==Manifestation.Shikai && visual.IsDemiHollow)
            return "Demi-Hollowfied Zangetsu · Shikai";
        if(stage==Manifestation.Shikai && visual.IsTrueTwin)
            return "Shikai (reforged twin blades) · Zangetsu";
        if(stage==Manifestation.Bankai && visual.IsReforgedBankai)
            return "Reforged Bankai (solo) · Tensa Zangetsu";
        if(stage==Manifestation.Bankai && visual.IsLegacyZabimaru)
            return "Bankai (solo legacy recall) · Hihiō Zabimaru";
        if(stage==Manifestation.Bankai && visual.IsRimeComplete)
            return "Complete Bankai · Daiguren Hyōrinmaru";
        if(stage is Manifestation.Shikai or Manifestation.Bankai)
            return BladePhase(s,stage==Manifestation.Bankai);
        if(stage is Manifestation.Bow or Manifestation.FinalForm or Manifestation.Vollstandig)
        {
            var title=stage==Manifestation.Vollstandig ? s.AdvancedTitle??s.Title : s.Title;
            var phase=ReleaseVisual.Label(stage);
            if(stage==Manifestation.FinalForm)phase+=" (game progression)";
            if(stage==Manifestation.Vollstandig)
            {
                if(s.Name=="Polar Shift")
                {
                    title="The Antithesis";
                    phase+=" (form name unverified)";
                }
                else if(s.Name=="Forked Future")phase+=" (game-original)";
                else if(s.AdvancedTitle==null)phase+=" (game phase; form unverified)";
            }
            return $"{phase} · {title}";
        }
        if(stage is Manifestation.Resurreccion or Manifestation.Segunda)
        {
            // The catalog entry includes the advanced form's name. Its first release
            // still uses Murciélago until the player actually invokes Segunda Etapa.
            string name=s.Name=="Black Antlers" ? Masks["Dark Pinion"].Title : s.Title;
            var phase=ReleaseVisual.Label(stage);
            if(stage==Manifestation.Segunda && s.Name is not ("Dark Pinion" or "Black Antlers"))
                phase+=" (game-original)";
            else if(stage==Manifestation.Resurreccion && ArrancarTechnique(s.Name))
                phase+=" (game phase; technique)";
            return $"{phase} · {name}";
        }
        if(stage==Manifestation.Fullbring && BountAdaptation(s.Name))
            return $"Fullbring (game adaptation; TV-only Bount) · {s.Title}";
        return s.Title;
    }
}
