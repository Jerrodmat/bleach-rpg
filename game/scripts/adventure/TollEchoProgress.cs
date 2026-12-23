using System;
using System.Numerics;

namespace Adventure;

// The physical advance is measured against the mark and the bow's locked
// position at the confirmed attack, never the guardian's later movement.
internal static class TollEchoAdvance
{
    static bool Finite(Vector3 p)=>float.IsFinite(p.X)&&float.IsFinite(p.Y)&&float.IsFinite(p.Z);
    static Vector2 Flat(Vector3 p)=>new(p.X,p.Z);

    internal static bool CanMark(Vector3 center,Vector3 bow,float radius)=>
        float.IsFinite(radius)&&radius>0&&Finite(center)&&Finite(bow)&&
        Vector2.Distance(Flat(center),Flat(bow))>=radius+1;

    internal static bool Qualifies(Vector3 center,Vector3 bow,Vector3 point,float radius)
    {
        if(!CanMark(center,bow,radius)||!Finite(point)||MathF.Abs(point.Y-center.Y)>2.25f)return false;
        var origin=Flat(center);var target=Flat(bow);var player=Flat(point);
        float original=Vector2.Distance(origin,target);
        var axis=(target-origin)/original;
        var moved=player-origin;
        // Projection crosses the inward edge, not just a side step, upward
        // evade or retreat. It must also close on the original bow position.
        return Vector2.Dot(moved,axis)>=radius+.05f&&
            Vector2.Distance(player,target)<=original-1;
    }
}
