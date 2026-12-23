using System;
using System.Collections.Generic;
using System.Numerics;

namespace Adventure;

internal enum Footing { Stand, Recoil, Close, Vault, Orbit, Pull, Launch, Scatter, Hold }
internal enum Area { Point, Line, Fan, Ring, Burst, Cross, Sweep, Fork }
internal enum Trick { Quickdraw, Parry, Recall, Feint, Snare, Guard, Catapult, Focus, Chase, Sacrifice, Advance, Retreat, Reversal, Anchor }

internal sealed record SchoolPlay(string Name,Footing Footing,Area Opener,Area Finale,Trick Trick)
{
    internal Area AreaFor(int id)=>id==11 ? Opener : Finale;
    internal bool Recast => Trick is Trick.Recall or Trick.Feint or Trick.Snare or Trick.Guard
        or Trick.Catapult or Trick.Sacrifice or Trick.Advance or Trick.Retreat;
    internal string Entry => Footing switch
    {
        Footing.Recoil=>"Backstep on hit",
        Footing.Close=>"Lunge into reach",
        Footing.Vault=>"Vault into the air",
        Footing.Orbit=>"Sidestep around the foe",
        Footing.Pull=>"Reel foes in",
        Footing.Launch=>"Launch foes",
        Footing.Scatter=>"Knock foes back",
        Footing.Hold=>"Bind foes briefly",
        _=>"Hold position"
    };
    internal string Extra => Trick switch
    {
        Trick.Quickdraw=>"Basic hit cuts 1 s from opener",
        Trick.Parry=>"Perfect defense cuts 3 s from ultimate",
        Trick.Recall when Name=="Still Mirror"=>"Return up to 6 m · solo Shikai can mislead one ordinary patrol",
        Trick.Recall when Name=="Polar Shift"=>"Return up to 6 m · solo V: opt to return part of marked wound",
        Trick.Recall=>"Return up to 6 m toward your start",
        Trick.Feint=>"Evade to the side",
        Trick.Snare=>"Bind one ordinary foe within 12 m",
        Trick.Guard=>"Spend 10 SP for a 2 s ward",
        Trick.Catapult=>"Spring into the air",
        Trick.Focus=>"Finish near your start for 12 SP",
        Trick.Chase=>"Basic hit readies step",
        Trick.Sacrifice=>"Trade 6% base HP for 20 SP",
        Trick.Advance=>"Rush the marked foe",
        Trick.Retreat=>"Leap back",
        Trick.Reversal=>"Core art hit readies step",
        _=>"Ground finisher grants a 2 s ward"
    };
    internal string Guide => Entry+" · "+(Recast?"Recast → ":"")+Extra;
    internal static string Description(Area area)=>area switch
    {
        Area.Line=>"Piercing line",
        Area.Fan=>"60° cone",
        Area.Ring=>"Ring at target range",
        Area.Burst=>"2.6 m target burst",
        Area.Cross=>"Cross through foe",
        Area.Sweep=>"All around you",
        Area.Fork=>"Jump to two nearby foes",
        _=>"Single target"
    };

    // Both client and host evaluate the same 3D footprint relative to the caster.
    // The primary was already checked by aim, range, path and vulnerability.
    internal static bool Contains(Area area,Vector3 center,Vector3 candidate,float range,float tolerance=0)
    {
        float r=candidate.Length(), distance=center.Length();
        if(!float.IsFinite(r+distance) || r>range+tolerance || area==Area.Point)return false;
        if(area==Area.Sweep)return true;
        var delta=candidate-center;
        if(area==Area.Burst)return delta.Length()<=2.6f+tolerance;
        if(area==Area.Fork)return delta.Length()<=5+tolerance;
        if(area==Area.Ring)return MathF.Abs(r-distance)<=1.3f+tolerance;
        if(distance<.01f)return false;
        var axis=center/distance;
        float along=Vector3.Dot(candidate,axis);
        float side=(candidate-along*axis).Length();
        return area switch
        {
            Area.Line=>along>0 && side<=1+tolerance,
            Area.Fan=>along>0 && side<=along*.57735f+tolerance,
            Area.Cross=>MathF.Abs(delta.Y)<=1.6f+tolerance &&
                (side<=.95f+tolerance || MathF.Abs(along-distance)<=.95f+tolerance),
            _=>false
        };
    }

    // Narrower footprints pay back precision. A wide hit on a high-power
    // projectile must not deliver the whole single-target budget to every foe.
    internal static int Splash(Area area,Technique art,int power,int count=1)
    {
        int percent=area switch
        {
            Area.Point=>0, Area.Sweep=>45, Area.Cross or Area.Fork=>55,
            Area.Fan or Area.Burst=>60, Area.Line or Area.Ring=>70, _=>0
        };
        if(area!=Area.Point && art.Shape==TechniqueShape.Wave)percent+=20;
        percent=Math.Min(percent,120/Math.Max(1,count));
        return (power*percent+50)/100;
    }
}

internal static partial class SchoolPlays
{
    // Use the same stable names as the save. Field order across partials is unspecified.
    static class Lookup
    {
        internal static readonly Dictionary<string,SchoolPlay> ByName=Build();
        static Dictionary<string,SchoolPlay> Build()
        {
            var result=new Dictionary<string,SchoolPlay>();
            foreach(var list in new[]{Blades,Bows,Hollows,Keepsakes,Masks})
                foreach(var play in list)result.Add(play.Name,play);
            return result;
        }
    }
    internal static SchoolPlay For(School school)=>Lookup.ByName[school.Name];
}
