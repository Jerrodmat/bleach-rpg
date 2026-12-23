using System;

namespace Adventure;

// The existing physical sign's two flash windows also own real audio
// onsets. A skipped or closed window is never replayed after the fact.
internal sealed class PlatformPulseProgress
{
    internal const float Period=1.8f,FirstEnd=.17f,SecondStart=.35f,SecondEnd=.52f;
    int last=-1;
    internal void Reset()=>last=-1;

    internal static int Window(float elapsed,bool repeat)
    {
        if(!float.IsFinite(elapsed)||elapsed<0||!repeat&&elapsed>=SecondEnd)return -1;
        int cycle=(int)MathF.Floor(elapsed/Period);
        float phase=elapsed-cycle*Period;
        return phase<FirstEnd?cycle*2:
            phase>=SecondStart&&phase<SecondEnd?cycle*2+1:-1;
    }

    internal bool Observe(float elapsed,bool repeat,out bool lit)
    {
        int window=Window(elapsed,repeat);
        lit=window>=0;
        if(window<=last)return false;
        last=window;
        return true;
    }
}
