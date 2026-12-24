namespace Adventure;

internal enum MasteredRival { Hunter=1,Flanker=2,Sentry=3 }
internal static class MasteredRivalBook
{
    internal static bool Enabled;
    // Only the real returning journey can authorize training. A sandbox
    // clone or a locked catalogue preview can never grant this ability.
    internal static bool Available(Journey source,School? school)=>Enabled&&school!=null&&!source.IsTestRun&&
        !source.OpeningActive&&source.Awakened&&source.Schools.Contains(school)&&source.CanStudy(school)&&source.Proven(school);
    internal static MasteredRival Next(MasteredRival current)=>current switch{
        MasteredRival.Hunter=>MasteredRival.Flanker,MasteredRival.Flanker=>MasteredRival.Sentry,_=>MasteredRival.Hunter};
    internal static string Caption(MasteredRival rival)=>rival switch{
        MasteredRival.Flanker=>"Flanker · curved approach",MasteredRival.Sentry=>"Sentry · wide sweep",_=>"Hunter · direct pressure"};
}
