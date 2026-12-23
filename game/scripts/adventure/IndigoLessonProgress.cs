using System;
using System.Text.Json.Serialization;

namespace Adventure;

internal enum IndigoLesson { None=0, Still=1, Wind=2, StillProven=3, WindProven=4 }

public sealed partial class Journey
{
    // Append-only receipt. Older saves default to no optional lessons.
    [JsonInclude] private int IndigoThreads {get;set;}
    [JsonInclude] private int IndigoLessonStep {get;set;}
    int IndigoMask=>IndigoThreads is >=0 and <=3?IndigoThreads:0;
    internal IndigoLesson IndigoStudy=>IndigoLessonStep switch{
        1 or 3 when (IndigoMask&1)==0=>(IndigoLesson)IndigoLessonStep,
        2 or 4 when (IndigoMask&2)==0=>(IndigoLesson)IndigoLessonStep,
        _=>IndigoLesson.None};
    internal bool IndigoAvailable=>Awakened&&!OpeningActive&&Cleared>=2;
    internal bool IndigoAccepted=>IndigoStudy is IndigoLesson.Still or IndigoLesson.Wind;
    internal bool IndigoProven=>IndigoStudy is IndigoLesson.StillProven or IndigoLesson.WindProven;
    internal bool IndigoThread(IndigoLesson lesson)=>lesson switch{
        IndigoLesson.Still=>IndigoAvailable&&(IndigoMask&1)!=0,IndigoLesson.Wind=>IndigoAvailable&&(IndigoMask&2)!=0,_=>false};
    internal bool BeginIndigo(IndigoLesson lesson)
    {
        if(!IndigoAvailable||Realm!=1||IndigoProven||lesson is not (IndigoLesson.Still or IndigoLesson.Wind)||
            IndigoThread(lesson))return false;
        IndigoLessonStep=(int)lesson;return true;
    }
    internal bool ProveIndigo(IndigoLesson lesson)
    {
        if(!IndigoAvailable||Realm!=1||!IndigoAccepted||IndigoStudy!=lesson||IndigoThread(lesson))return false;
        IndigoLessonStep=(int)(lesson==IndigoLesson.Still?IndigoLesson.StillProven:IndigoLesson.WindProven);
        return true;
    }
    internal Talent ClaimIndigo()
    {
        if(!IndigoAvailable||Realm!=1||!IndigoProven)return Talent.None;
        var lesson=IndigoStudy==IndigoLesson.StillProven?IndigoLesson.Still:IndigoLesson.Wind;
        if(IndigoThread(lesson))return Talent.None;
        IndigoThreads=IndigoMask|(lesson==IndigoLesson.Still?1:2);
        IndigoLessonStep=0;
        return lesson==IndigoLesson.Still?Talent.StillThread:Talent.WindThread;
    }
}
