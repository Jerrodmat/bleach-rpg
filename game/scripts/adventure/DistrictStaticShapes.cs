using Godot;

namespace Adventure;

public partial class WorldArt
{
    // Experimental, captured only for a freshly built ordinary world.
    // Resources are immutable once shared. The original static bodies,
    // individual shape nodes, transforms, masks and physics shape indices
    // are untouched. No global pool, no saved or networked setting.
    internal static bool DistrictStaticShapeCacheRequested=
        OS.GetCmdlineUserArgs().Contains("--district-static-shape-cache");
    bool districtStaticShapeCache;
    sealed class StaticBoxEntry(BoxShape3D shape)
    {
        public readonly BoxShape3D Shape=shape;
        public int LiveBlocks;
    }
    readonly Dictionary<Vector3,StaticBoxEntry> districtStaticShapes=[];
    readonly Dictionary<ulong,HashSet<Vector3>> districtStaticBlockSizes=[];
    HashSet<Vector3>? activeDistrictStaticSizes;

    void BeginDistrictStaticBoxes(StaticBody3D block)
    {
        if(!districtStaticShapeCache)return;
        activeDistrictStaticSizes=[];
        districtStaticBlockSizes.Add(block.GetInstanceId(),activeDistrictStaticSizes);
    }

    BoxShape3D DistrictStaticBox(Vector3 size)
    {
        var sizes=activeDistrictStaticSizes;
        // Called only by the original Collider helper. Only the synchronous
        // streamed block build scope may share. Core/dynamic/direct
        // slope/terrain/boundary/duel shapes retain independent resources.
        if(!districtStaticShapeCache||sizes==null||size.X<=0||size.Y<=0||size.Z<=0||
            !float.IsFinite(size.X)||!float.IsFinite(size.Y)||!float.IsFinite(size.Z))
            return new BoxShape3D{Size=size};
        if(!districtStaticShapes.TryGetValue(size,out var entry))
            districtStaticShapes.Add(size,entry=new(new BoxShape3D{Size=size}));
        if(sizes.Add(size))entry.LiveBlocks++;
        return entry.Shape;
    }

    void ReleaseDistrictStaticBoxes(StaticBody3D block)
    {
        if(!districtStaticShapeCache||!districtStaticBlockSizes.Remove(block.GetInstanceId(),out var sizes))return;
        foreach(var size in sizes)
        {
            var entry=districtStaticShapes[size];
            if(--entry.LiveBlocks==0)districtStaticShapes.Remove(size);
        }
        // Attached shapes keep normal Godot references until the body's
        // existing QueueFree completes; never explicitly Dispose a shared
        // resource while a native CollisionShape3D can still own it.
    }

    public override void _ExitTree()
    {
        districtStaticBlockSizes.Clear();
        districtStaticShapes.Clear();
        activeDistrictStaticSizes=null;
        // A detached world cannot retain ownership, and unexpected node
        // re-entry safely uses independent allocations. Real realm changes
        // construct a fresh WorldArt and capture the flag on Build.
        districtStaticShapeCache=false;
        districtPrimitives.Clear();
        streamedPrimitiveScope=false;
        districtPrimitiveCache=false;
        DistrictStaticExitForQa();
    }
    partial void DistrictStaticExitForQa();
}
