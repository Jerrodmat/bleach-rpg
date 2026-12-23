using System;

namespace Adventure;

// Camera only. Match ReleaseRegalia.Tick's existing spread timings: gather
// until .13s, unfold at .32s, hold through .39s, dissolve by .87s. This does
// not pause control, grant i-frames, change release time or invent a cutscene.
internal static class ReleaseCameraProgress
{
    static float Ease(float start,float end,float value)
    {
        float t=Math.Clamp((value-start)/(end-start),0f,1f);
        return t*t*(3-2*t);
    }

    internal static float Reveal(float age,float burstPower,bool enabled,float actionPriority)
    {
        if(!enabled || burstPower<0 || age<=.13f || age>=.87f)return 0;
        float spread=Ease(.13f,.32f,age)*(1-Ease(.39f,.87f,age));
        float intensity=.085f+.050f*Math.Clamp(burstPower,0f,1f);
        return intensity*spread*(1-Math.Clamp(actionPriority,0f,1f));
    }
}
