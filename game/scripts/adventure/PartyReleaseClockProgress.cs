using System;

namespace Adventure;

// Replica presentation only. The real player ReleaseState remains sole
// combat authority. Unreliable movement snapshots already contain age.
internal struct PartyReleaseClock
{
    internal const float Grace=.15f; // 3 ordinary 50ms movement sends
    float deadline;
    bool armed;

    internal void Renew(float now,float age)
    {
        if(!float.IsFinite(now)||!float.IsFinite(age))return;
        deadline=now+ReleaseState.Duration-Math.Clamp(age,0,ReleaseState.Duration)+Grace;
        armed=true;
    }

    internal void Clear()=>armed=false;

    internal bool Expire(float now)
    {
        if(!armed||!float.IsFinite(now)||now<deadline)return false;
        armed=false;
        return true;
    }
}
