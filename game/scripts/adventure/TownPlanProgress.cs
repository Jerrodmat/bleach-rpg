using System.Text.Json.Serialization;

namespace Adventure;

internal enum TownQuarter { Central, Campus, OldTown, Market, Riverside, Heights, Residential, Industrial }

internal static class TownPlan
{
    // Block indices, not world metres. Landmark blocks take precedence at transitions.
    internal static TownQuarter Quarter(int blockX,int blockZ) => (blockX,blockZ) switch
    {
        (0,0) => TownQuarter.Central,
        (2,_) or (1,>=-1 and <=1) => TownQuarter.Riverside,
        (>=3,_) => TownQuarter.Industrial,
        (_,<=-3) => TownQuarter.Heights,
        (<0,-1 or -2) => TownQuarter.Campus,
        (0 or 1,-1 or -2) => TownQuarter.Market,
        (<0,0 or 1) => TownQuarter.OldTown,
        _ => TownQuarter.Residential
    };

    // The shared expedition clock advances one local minute per second.
    internal static float Hour(float seconds) => ((seconds%1440+840+1440)%1440)/60f;
    const float AfternoonShower=16.8f, MorningShower=2.5f, ShowerHalfWidth=.62f;
    static float Fade(float value,float start,float end)
    {
        float t=Math.Clamp((value-start)/(end-start),0,1);
        return t*t*(3-2*t);
    }
    internal static (float Dusk,float Night,float Rain,float Lights) Sky(float seconds)
    {
        float hour=Hour(seconds);
        float daylight=MathF.Abs(hour-12);
        float dusk=1-Fade(MathF.Abs(daylight-6),.1f,2.75f);
        float rain=1-Fade(MathF.Min(MathF.Abs(hour-AfternoonShower),MathF.Abs(hour-MorningShower)),.28f,ShowerHalfWidth);
        return (dusk,Fade(daylight,5.95f,7.15f),rain,Fade(daylight,5,6.6f));
    }
    // Art-only analytical moisture after the existing two showers. A time
    // jump/rewind/revisit gets the same result; nothing accumulates in a save.
    internal static (float Film,float Puddles) SurfaceWetness(float seconds)
    {
        float hour=Hour(seconds);
        static (float Film,float Puddles) Surface(float hour,float center)
        {
            float age=(hour-(center-ShowerHalfWidth)+24)%24;
            float dry=1-Fade(age,1.4f,2.45f);
            return(Fade(age,0,.55f)*dry,Fade(age,.1f,.65f)*dry);
        }
        var a=Surface(hour,AfternoonShower);
        var b=Surface(hour,MorningShower);
        float film=MathF.Max(MathF.Max(a.Film,b.Film),Sky(seconds).Rain);
        return(film,MathF.Min(film,MathF.Max(a.Puddles,b.Puddles)));
    }
    internal static string Clock(float seconds)
    {
        int minutes=(int)MathF.Floor(Hour(seconds)*60+.0001f)%1440;
        return $"{minutes/60:00}:{minutes%60:00}";
    }
}

public sealed partial class Journey
{
    // Persist discoveries per origin. Revisiting a place never pays twice.
    [JsonInclude] private int TownStamps { get; set; }
    internal bool VisitedTownSite(int id) => id is >=0 and <3 && (TownStamps & (1<<id))!=0;
    internal int TownVisits => System.Numerics.BitOperations.PopCount((uint)TownStamps & 7);
    internal string VisitTownSite(int id)
    {
        if(Route==0 || Realm!=0 || id is <0 or >2 || VisitedTownSite(id)) return "";
        TownStamps |= 1<<id;
        return TownVisits==3 ? Reward(25,10,"Karakura stamp rally complete   ·   +10 coins") :
            $"Karakura stamp rally   ·   {TownVisits} / 3";
    }
}
