using System;

namespace Adventure;

public sealed partial class Journey
{
    public bool ReleaseUnlocked => Route==5 ? ResurreccionUnlocked : OriginComplete;
    public string ReleaseTitle => ActiveSchool?.Title ?? (Route==5 ? ArrancarTitle : ReleaseState.Name(Route));
    public string ReleaseDescription => ActiveSchool is {} school ?
        $"{school.Title} · {school.Stat}   /   {school.Starter.Name} → {school.Finale.Name} within 5 s. {school.Combo}." :
        Route==5 ? ArrancarDescription : ReleaseState.Guide(Route);
}

/// <summary>Transient PvE power. Only confirmed attacks against live foes can refill it.</summary>
public sealed class ReleaseState
{
    public const float Duration = 12;
    public int Charge { get; private set; }
    public float Remaining { get; private set; }
    public bool Active => Remaining > 0;
    public bool Bankai { get; private set; }
    public bool FinalForm { get; private set; }
    public bool Vollstandig { get; private set; }
    public bool Segunda { get; private set; }
    public float Gauge => Active ? Remaining / Duration : Charge / 100f;

    public static string Name(int form) => form switch
    {
        1 => "Shikai · Bellflower",
        2 => "Reishi Storm",
        3 => "Ravenous Instinct",
        4 => "Fullbring · Last Link",
        5 => "Resurrección · Halcón",
        _ => ""
    };

    public static string Guide(int form) => Name(form) + (form switch
    {
        1 => " — Finishers and counters send a second cut through nearby foes.",
        2 => " — Arrows pierce enemies and Star Arrow recovers twice as fast.",
        3 => " — Each hit steals life. Kills refresh Rend and your step.",
        4 => " — Punches strike every foe within 7 m of the target. Chain Snare resets on a finisher.",
        5 => " — Bala becomes a piercing beam and incoming damage drops by a third.",
        _ => ""
    });

    public void Land(bool unlockedNow, bool counter, bool finisher, bool art)
    {
        if (Active) return;
        Charge = unlockedNow ? 100 : Math.Min(100, Charge + (counter ? 36 : finisher ? 26 : art ? 20 : 14));
    }

    public bool Start()
    {
        if (Active || Charge < 100) return false;
        Charge = 0;
        Remaining = Duration;
        return true;
    }

    internal bool Advance(Journey j)
    {
        if(!Active || !j.ReleaseUnlocked || Bankai || Vollstandig || Segunda)return false;
        switch(j.Route)
        {
            case 1: return InvokeBankai(j);
            case 2 when FinalForm && j.VollstandigUnlocked:
                FinalForm=false;
                Vollstandig=true;
                break;
            case 2 when !FinalForm && j.FinalFormUnlocked:
                FinalForm=true;
                break;
            case 5 when j.SegundaEtapa: Segunda=true; break;
            default:return false;
        }
        Remaining=Duration;
        return true;
    }

    internal string NextForm(Journey j) => !Active ? "" : j.Route switch
    {
        1 when !Bankai && j.BankaiUnlocked => "Bankai",
        2 when FinalForm && j.VollstandigUnlocked => "Vollständig",
        2 when !FinalForm && !Vollstandig && j.FinalFormUnlocked => "Final Form",
        5 when !Segunda && j.SegundaEtapa => "Segunda Etapa",
        _ => ""
    };

    public bool InvokeBankai(Journey journey)
    {
        if(!Active || Bankai || !journey.BankaiUnlocked) return false;
        Bankai=true;
        Remaining=Duration;
        return true;
    }

    public void Tick(float seconds)
    {
        Remaining=Math.Max(0,Remaining-seconds);
        if(!Active)Bankai=FinalForm=Vollstandig=Segunda=false;
    }
}
