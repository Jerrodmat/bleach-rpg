using System.Numerics;
using System.Text.Json.Serialization;

namespace Adventure;

// Original local duty. These receipts do not own XP, items, mastery, enemy
// health, movement modes, old district deeds or any existing quest authority.
internal enum WatchLanternStage
{
    Offered, Commissioned, Wayfinder, Warden, WayfinderProven, WardenProven,
    WayfinderSpring, WayfinderWharf, WardenSpring, WardenWharf
}
internal enum WatchLanternRole { None, Wayfinder, Warden }
internal enum WatchLanternSite { None, Spring, Wharf }
internal static class WatchLanternBook
{
    internal static bool Enabled;
    internal static WatchLanternRole Role(WatchLanternStage stage)=>stage switch{
        WatchLanternStage.Wayfinder or WatchLanternStage.WayfinderProven or
            WatchLanternStage.WayfinderSpring or WatchLanternStage.WayfinderWharf=>WatchLanternRole.Wayfinder,
        WatchLanternStage.Warden or WatchLanternStage.WardenProven or
            WatchLanternStage.WardenSpring or WatchLanternStage.WardenWharf=>WatchLanternRole.Warden,
        _=>WatchLanternRole.None};
    internal static WatchLanternSite Site(WatchLanternStage stage)=>stage switch{
        WatchLanternStage.WayfinderSpring or WatchLanternStage.WardenSpring=>WatchLanternSite.Spring,
        WatchLanternStage.WayfinderWharf or WatchLanternStage.WardenWharf=>WatchLanternSite.Wharf,
        _=>WatchLanternSite.None};
    internal static bool Accepted(WatchLanternStage s)=>s is WatchLanternStage.Wayfinder or WatchLanternStage.Warden;
    internal static bool Proven(WatchLanternStage s)=>s is WatchLanternStage.WayfinderProven or WatchLanternStage.WardenProven;
    internal static string RoleName(WatchLanternRole role)=>role==WatchLanternRole.Wayfinder?"Wayfinder of the Watch":"Warden of the Watch";
    internal static string SiteName(WatchLanternSite site)=>site==WatchLanternSite.Spring?"Fourth Division Spring":"Rukongai Dye Wharf";
}

// Real existing Dye Wharf's open central/southern cart lane. Avoid the rear
// cloth racks, vats (|local x| >= 7.46 at z=-4.13) and side shelves.
internal static class WatchLanternRoute
{
    internal static readonly Vector3[] Waypoints=[
        new(35,0,-213), new(30,0,-219), new(40,0,-219), new(35,0,-208)
    ];
    internal static readonly Vector3 BellCenter=new(95,0,33),BellStart=new(95,0,48);
    internal static readonly Vector3 SpringLamp=new(-91,0,39),WharfLamp=new(39,0,-209);
    internal const float HoldSeconds=.65f,StopRadius=1.45f;
    internal static float Gap(Vector3 a,Vector3 b)=>new Vector2(a.X-b.X,a.Z-b.Z).Length();
    internal static bool Finite(Vector3 p)=>float.IsFinite(p.X)&&float.IsFinite(p.Y)&&float.IsFinite(p.Z);
    internal static bool Near(Vector3 p,Vector3 target,float radius)=>
        Finite(p)&&MathF.Abs(p.Y-target.Y)<=1.1f&&Gap(p,target)<=radius;
    internal static bool BellInterior(Vector3 p)=>Finite(p)&&MathF.Abs(p.Y)<=1.1f&&Gap(p,BellCenter)<=12;
    internal static Vector3 Lamp(WatchLanternSite site)=>site==WatchLanternSite.Spring?SpringLamp:WharfLamp;
}

internal sealed class WatchLanternRun
{
    internal WatchLanternRole Role {get;}
    internal bool Complete {get;private set;}
    internal string Failure {get;private set;}="";
    internal int Waypoint {get;private set;}
    internal float Held {get;private set;}
    internal bool BellEntered {get;private set;}
    internal int ParryGuard {get;private set;}
    internal int DodgeGuard {get;private set;}
    Vector3 last;
    float elapsed;
    internal WatchLanternRun(WatchLanternRole role,Vector3 start)
    {
        Role=role;last=start;
        if(role==WatchLanternRole.Wayfinder&&!WatchLanternRoute.Near(start,WatchLanternRoute.Waypoints[0],2.2f)||
            role==WatchLanternRole.Warden&&(!WatchLanternRoute.Near(start,WatchLanternRoute.BellStart,2.2f)||
                WatchLanternRoute.BellInterior(start))||role==WatchLanternRole.None)
            Fail("Begin at the marked start.");
    }
    internal void Fail(string reason)
    {
        if(Complete||Failure.Length>0)return;
        Failure=reason;Held=0;
    }
    internal void Step(Vector3 before,Vector3 after,float dt,bool eligible,bool still,bool healthy)
    {
        if(Complete||Failure.Length>0)return;
        if(!eligible||!WatchLanternRoute.Finite(before)||!WatchLanternRoute.Finite(after)||
            !float.IsFinite(dt)||dt<=0||dt>.1f||Vector3.Distance(before,last)>.8f||
            Vector3.Distance(before,after)>MathF.Max(2,112*dt))
        {Fail("Watch interrupted · Return to the start and retry.");return;}
        last=after;elapsed+=dt;
        if(Role==WatchLanternRole.Wayfinder)
        {
            if(elapsed>90||WatchLanternRoute.Gap(after,WatchLanternRoute.Waypoints[0])>19)
            {Fail("The lantern went out · Stay on the marked cart lane.");return;}
            // Keep the carried flame stable while crossing and at the
            // illuminated post. A flyover/map click cannot advance it.
            if(still&&WatchLanternRoute.Near(after,WatchLanternRoute.Waypoints[Waypoint],WatchLanternRoute.StopRadius))
            {
                Held=Math.Min(WatchLanternRoute.HoldSeconds,Held+dt);
                if(Held>=WatchLanternRoute.HoldSeconds)
                {
                    Held=0;Waypoint++;
                    if(Waypoint==WatchLanternRoute.Waypoints.Length)Complete=true;
                }
            }
            else Held=0;
            return;
        }
        if(!healthy){Fail("A guard was wounded · Let both recover and retry without striking.");return;}
        if(elapsed>100||WatchLanternRoute.Gap(after,WatchLanternRoute.BellCenter)>24)
        {Fail("The watch was abandoned · Retry at the south gate.");return;}
        bool inside=WatchLanternRoute.BellInterior(after),wasInside=WatchLanternRoute.BellInterior(before);
        if(!BellEntered)
        {
            if(!wasInside&&inside)BellEntered=true;
            return;
        }
        if(wasInside&&!inside)
        {
            if(ParryGuard!=0&&DodgeGuard!=0&&ParryGuard!=DodgeGuard)Complete=true;
            else Fail("Left before proving both defenses · Retry at the south gate.");
        }
    }
    // Called only by the game's real Perfect defense, after its existing
    // timing validation. Require different native field guards, no damage.
    internal bool Defense(int guardId,string label,Vector3 position,bool healthy)
    {
        if(Role!=WatchLanternRole.Warden||!BellEntered||Complete||Failure.Length>0||!healthy||
            !DistrictLife.IsGuard(guardId)||!WatchLanternRoute.BellInterior(position)||
            Vector3.Distance(position,last)>.8f)return false;
        if(label=="Perfect parry"&&ParryGuard==0&&guardId!=DodgeGuard){ParryGuard=guardId;return true;}
        if(label=="Perfect dodge"&&DodgeGuard==0&&guardId!=ParryGuard){DodgeGuard=guardId;return true;}
        return false;
    }
}

public sealed partial class Journey
{
    [JsonInclude] private int WatchLanternReceipt {get;set;}
    internal WatchLanternStage WatchLantern=>WatchLanternReceipt is >=0 and <=9?(WatchLanternStage)WatchLanternReceipt:WatchLanternStage.Offered;
    internal bool WatchLanternAvailable=>Realm==1&&Route!=0&&Awakened&&!OpeningActive&&!IsTestRun&&
        HasDeed(0)&&HasDeed(1)&&HasDeed(2);
    internal bool CommissionWatchLantern()
    {
        if(!WatchLanternBook.Enabled||!WatchLanternAvailable||WatchLantern!=WatchLanternStage.Offered)return false;
        WatchLanternReceipt=(int)WatchLanternStage.Commissioned;return true;
    }
    internal bool ChooseWatchLantern(WatchLanternRole role)
    {
        if(!WatchLanternBook.Enabled||!WatchLanternAvailable||
            WatchLantern is not (WatchLanternStage.Commissioned or WatchLanternStage.Wayfinder or WatchLanternStage.Warden)||
            role is not (WatchLanternRole.Wayfinder or WatchLanternRole.Warden))return false;
        WatchLanternReceipt=(int)(role==WatchLanternRole.Wayfinder?WatchLanternStage.Wayfinder:WatchLanternStage.Warden);return true;
    }
    internal bool ProveWatchLantern(WatchLanternRun run)
    {
        if(!WatchLanternBook.Enabled||!WatchLanternAvailable||!WatchLanternBook.Accepted(WatchLantern)||
            !run.Complete||WatchLanternBook.Role(WatchLantern)!=run.Role)return false;
        WatchLanternReceipt=(int)(run.Role==WatchLanternRole.Wayfinder?WatchLanternStage.WayfinderProven:WatchLanternStage.WardenProven);return true;
    }
    internal bool PlaceWatchLantern(WatchLanternSite site)
    {
        if(!WatchLanternBook.Enabled||!WatchLanternAvailable||!WatchLanternBook.Proven(WatchLantern)||
            site is not (WatchLanternSite.Spring or WatchLanternSite.Wharf))return false;
        WatchLanternReceipt=(int)(WatchLanternBook.Role(WatchLantern)==WatchLanternRole.Wayfinder?
            site==WatchLanternSite.Spring?WatchLanternStage.WayfinderSpring:WatchLanternStage.WayfinderWharf:
            site==WatchLanternSite.Spring?WatchLanternStage.WardenSpring:WatchLanternStage.WardenWharf);
        return true;
    }
}
