using Godot;

namespace Adventure;

public partial class Expedition
{
    // Normal ClearTownPath intentionally ignores very short sight
    // queries, including some legal physical rush and dive segments.
    // Every actual movement segment must still be swept or a thin wall
    // can be crossed. Preserve the same feet/chest heights, mask and
    // body exclusion; only explicit motion callers use this helper.
    bool ClearPhysicalMovementSegment(Vector3 from,Vector3 to)
    {
        if(from==to)return true;
        bool ClearAt(float height)
        {
            using var ray=PhysicsRayQueryParameters3D.Create(from+Vector3.Up*height,to+Vector3.Up*height,1,[body.GetRid()]);
            ray.HitFromInside=true;
            using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
            return hit.Count==0;
        }
        return ClearAt(1f)&&ClearAt(.13f);
    }
}
