using System;

namespace Adventure;

// Presentation follows existing simulation time, never a wall-clock or a
// separate animation timeline. The final tell is not a new parry window.
internal static class GuardianPresentationProgress
{
    public const float OpeningFlashDuration=.27f;

    public static float ReleaseLead(int realm) => realm==1?.22f:.16f;

    public static float FinalBeat(float remaining,float lead) =>
        lead>0 ? Math.Clamp(1f-remaining/lead,0f,1f) : 0f;
}
