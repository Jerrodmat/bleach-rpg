namespace Adventure;

// Old English keys are persisted in Journey files and used by combat lookups.
// Display titles may change without rewriting a save or a party roster.
internal static partial class ReleaseTitles
{
    internal static (string Title,string? Advanced) For(string key) =>
        Blades.TryGetValue(key,out var blade)?blade:
        Bows.TryGetValue(key,out var bow)?bow:Masks[key];

    internal static string StageTitle(ReleaseVisual visual,Manifestation stage)
    {
        var s=visual.Equipped;
        if(s==null)return ReleaseVisual.Label(stage);
        if(stage==Manifestation.Shikai)return $"Shikai · {s.Title}";
        if(stage==Manifestation.Bankai)return $"Bankai · {s.AdvancedTitle??s.Title}";
        if(stage is Manifestation.Bow or Manifestation.FinalForm or Manifestation.Vollstandig)
        {
            var title=stage==Manifestation.Vollstandig ? s.AdvancedTitle??s.Title : s.Title;
            if(s.Name=="Polar Shift" && stage==Manifestation.Vollstandig)title="The Antithesis";
            return $"{ReleaseVisual.Label(stage)} · {title}";
        }
        if(stage is Manifestation.Resurreccion or Manifestation.Segunda)
        {
            // The catalog entry includes the advanced form's name. Its first release
            // still uses Murciélago until the player actually invokes Segunda Etapa.
            string name=s.Name=="Black Antlers" ? Masks["Dark Pinion"].Title : s.Title;
            return $"{ReleaseVisual.Label(stage)} · {name}";
        }
        return s.Title;
    }
}
