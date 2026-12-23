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
    internal bool LegacyZabimaru { get; private set; }
    internal bool TrueTwin { get; private set; }
    internal bool ReforgedBankai { get; private set; }
    internal bool RimeCompletionPath { get; private set; }
    internal bool RimeComplete { get; private set; }
    bool rimeHoldSpent;
    internal bool RimeHoldReady => Active && RimeComplete && !rimeHoldSpent;
    internal static int RimeFlowersAtAge(float age) => age>=6f ? 0 : age>=4f ? 1 : age>=2f ? 2 : 3;
    internal int RimeFlowers => RimeCompletionPath && Bankai && Active ?
        RimeFlowersAtAge(Duration-Remaining):3;
    internal bool RimeCanComplete => Active && Bankai && RimeCompletionPath && !RimeComplete && RimeFlowers==0;
    internal bool TryCompleteRime()
    {
        if(!RimeCanComplete)return false;
        RimeComplete=true; // Never restart the clock or grant spirit.
        return true;
    }
    internal bool ClaimRimeHold(bool eligible)
    {
        if(!eligible || !RimeHoldReady)return false;
        rimeHoldSpent=true;
        return true;
    }
    bool twinPairSpent;
    internal bool DemiPath { get; private set; }
    internal bool DemiPrimed { get; private set; }
    internal bool DemiActive { get; private set; }
    internal bool TwinPairReady => Active && TrueTwin && (!DemiPath || DemiActive) && !twinPairSpent;
    internal bool TryPrimeDemi(bool confirmedCounter)
    {
        if(!confirmedCounter || !Active || !TrueTwin || !DemiPath || DemiPrimed || DemiActive)return false;
        DemiPrimed=true;
        return true;
    }
    internal bool TryInvokeDemi()
    {
        if(!Active || !TrueTwin || !DemiPath || !DemiPrimed || DemiActive)return false;
        DemiActive=true; // same Shikai clock, no Bankai or spirit reset.
        return true;
    }
    // Existing solo Demi path plus one actual confirmed paired finale is
    // the game-original readiness condition. The known combined Bankai is
    // given exactly the ordinary Bankai duration and bonus, never a new power.
    internal bool CanInvokeReforgedBankai(Journey j,bool allowSolo=true) =>
        allowSolo && Active && !Bankai && TrueTwin && DemiPath && DemiActive &&
        twinPairSpent && j.ReleaseUnlocked && j.BankaiUnlocked && j.DemiHollowSelected;
    internal bool TryInvokeReforgedBankai(Journey j,bool allowSolo)
    {
        if(!CanInvokeReforgedBankai(j,allowSolo))return false;
        TrueTwin=DemiPath=DemiPrimed=DemiActive=false;
        ReforgedBankai=Bankai=true;
        // One ordinary Bankai renewal, after the single Shikai pair was spent.
        // Do not restore the pair token, step, cooldowns, or additional charge.
        Remaining=Duration;
        return true;
    }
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

    public bool Start(Journey? journey=null,bool allowTwin=true)
    {
        if (Active || Charge < 100) return false;
        Charge = 0;
        ReforgedBankai=false;
        TrueTwin=allowTwin && journey?.TwinZangetsuSelected==true;
        DemiPath=TrueTwin && journey?.DemiHollowSelected==true;
        DemiPrimed=DemiActive=false;
        twinPairSpent=false;
        RimeCompletionPath=RimeComplete=rimeHoldSpent=false;
        Remaining = Duration;
        return true;
    }

    internal bool Advance(Journey j,bool allowLegacy=true,bool allowRime=true)
    {
        if(!Active || !j.ReleaseUnlocked || Bankai || TrueTwin || Vollstandig || Segunda)return false;
        switch(j.Route)
        {
            case 1: return InvokeBankai(j,allowLegacy,allowRime);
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

    internal string NextForm(Journey j,bool allowLegacy=true,bool allowRime=true) => !Active ? "" : j.Route switch
    {
        1 when DemiPath && DemiPrimed && !DemiActive => "V · Demi-Hollow",
        1 when CanInvokeReforgedBankai(j,allowLegacy&&allowRime) => "V · Reforged Bankai",
        1 when TrueTwin => "",
        1 when RimeCompletionPath && RimeCanComplete => "V · Complete Daiguren Hyōrinmaru",
        1 when !Bankai && j.BankaiUnlocked && allowRime && j.RimeCompletionSelected => "Daiguren · solo completion path",
        1 when !Bankai && j.BankaiUnlocked && allowLegacy && j.LegacyZabimaruSelected => "Bankai · Hihiō Zabimaru (solo)",
        1 when !Bankai && j.BankaiUnlocked => "Bankai",
        2 when FinalForm && j.VollstandigUnlocked => "Vollständig",
        2 when !FinalForm && !Vollstandig && j.FinalFormUnlocked => "Final Form",
        5 when !Segunda && j.SegundaEtapa => "Segunda Etapa",
        _ => ""
    };

    public bool InvokeBankai(Journey journey,bool allowLegacy=true,bool allowRime=true)
    {
        if(!Active || Bankai || TrueTwin || !journey.BankaiUnlocked) return false;
        Bankai=true;
        // Snapshot the eligible preference when the player actually advances.
        LegacyZabimaru=allowLegacy && journey.LegacyZabimaruSelected;
        RimeCompletionPath=allowRime && journey.RimeCompletionSelected;
        RimeComplete=rimeHoldSpent=false;
        Remaining=Duration;
        return true;
    }

    internal int BankaiBonus(int power) => !Active || !Bankai ? 0 :
        LegacyZabimaru ? (int)((long)power*15/100) : power/4;
    internal int LegacyFinisherSpirit(bool primaryLive,bool groundFinisher) =>
        Active && Bankai && LegacyZabimaru && primaryLive && groundFinisher ? 12 : 0;

    internal bool ClaimTwinPair(bool livePrimary)
    {
        if(!livePrimary || !TwinPairReady)return false;
        twinPairSpent=true;
        return true;
    }

    public void Tick(float seconds)
    {
        Remaining=Math.Max(0,Remaining-seconds);
        if(!Active)
        {
            Bankai=LegacyZabimaru=TrueTwin=ReforgedBankai=FinalForm=Vollstandig=Segunda=false;
            twinPairSpent=false;
            DemiPath=DemiPrimed=DemiActive=false;
            RimeCompletionPath=RimeComplete=rimeHoldSpent=false;
        }
    }
}
