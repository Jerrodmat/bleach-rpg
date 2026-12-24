using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Adventure;

public partial class WorldArt
{
    // Only this single central Karakura landmark. Default OFF, captured once
    // per field world; no settings/save/network field or gameplay ownership.
    internal static bool BroadcastStreetfrontRequested=OS.GetCmdlineUserArgs().Contains("--karakura-broadcast-streetfront");
    private bool broadcastStreetfront;
    private Node3D? broadcastFar;
    private MeshInstance3D? broadcastNear,broadcastMedium;
    private readonly List<MultiMeshInstance3D> broadcastFarBatches=[];
    private Vector3 broadcastCenter;
    private BroadcastTier broadcastTier;
    internal enum BroadcastTier { Far,Medium,Near }
    private const string BroadcastFolder="res://models/karakura-broadcast/";
    private static readonly int[][] BroadcastIndices=[
        [72,17124,35124,36,12438,366,480,132,6,6,35706,120],
        [72,4836,14772,36,366,6,5946,3246]];
    private static readonly Aabb BroadcastLocalBounds=new(new(-6.725f,0,-6.285f),new(13.45f,18.8f,13.625f));

    private static ArrayMesh LoadBroadcastMesh(int lod)
    {
        string path=BroadcastFolder+$"Karakura_BroadcastStreetfront_LOD{lod}.glb";
        if(!ResourceLoader.Exists(path,"PackedScene"))throw new InvalidOperationException("missing "+path);
        var prefab=GD.Load<PackedScene>(path)??throw new InvalidOperationException("bad "+path);
        var root=prefab.Instantiate<Node3D>();
        try
        {
            // This is a visual-only, identity-coordinate one-mesh asset. No
            // collision, navigation, scripts, imported instance or animation.
            var nodes=root.FindChildren("*","",true,false).Prepend(root).ToArray();
            var parts=nodes.OfType<MeshInstance3D>().ToArray();
            if(parts.Length!=1||nodes.Any(n=>n.GetScript().VariantType!=Variant.Type.Nil||
                n is CollisionObject3D or CollisionShape3D or NavigationRegion3D or NavigationLink3D or
                     NavigationObstacle3D or AnimationPlayer or Skeleton3D))
                throw new InvalidOperationException("not isolated static geometry "+path);
            var part=parts[0];
            Transform3D pose=Transform3D.Identity;
            for(Node? n=part;n is Node3D n3;n=n.GetParent())
            {
                pose=n3.Transform*pose;
                if(n==root)break;
            }
            if(!pose.IsEqualApprox(Transform3D.Identity)||part.Skin!=null||part.MaterialOverride!=null||
                part.Mesh is not ArrayMesh mesh||mesh.GetSurfaceCount()!=BroadcastIndices[lod].Length||
                !mesh.GetAabb().IsEqualApprox(BroadcastLocalBounds))
                throw new InvalidOperationException("identity/mesh/AABB mismatch "+path);
            var indices=new List<int>();int transparent=0;
            for(int s=0;s<mesh.GetSurfaceCount();s++)
            {
                indices.Add(mesh.SurfaceGetArrayIndexLen(s));
                if(part.GetActiveMaterial(s) is not StandardMaterial3D mat||mat!=mesh.SurfaceGetMaterial(s))
                    throw new InvalidOperationException("unsupported imported material "+path);
                if(mat.Transparency!=BaseMaterial3D.TransparencyEnum.Disabled)transparent++;
                // The exact original normal/ORM/label textures are part of
                // the scene's surface material. Reject an absent imported map.
                string id=mat.ResourceName;
                if(id.StartsWith("01")||id.StartsWith("02")||id.StartsWith("03")||id.StartsWith("06")||
                    id.StartsWith("09")||id.StartsWith("10"))
                {
                    if(!ValidBroadcastTexture(mat.AlbedoTexture))
                        throw new InvalidOperationException("missing color map "+id);
                }
                if(id.StartsWith("01")||id.StartsWith("02")||id.StartsWith("03")||id.StartsWith("06"))
                {
                    if(!mat.NormalEnabled||!ValidBroadcastTexture(mat.NormalTexture))
                        throw new InvalidOperationException("missing normal map "+id);
                }
                if(id.StartsWith("01")||id.StartsWith("02")||id.StartsWith("03"))
                {
                    if(!ValidBroadcastTexture(mat.RoughnessTexture)||!ValidBroadcastTexture(mat.MetallicTexture))
                        throw new InvalidOperationException("missing authored ORM "+id);
                }
                if(id.StartsWith("05")&&(lod!=0||mat.Transparency!=BaseMaterial3D.TransparencyEnum.AlphaDepthPrePass))
                    throw new InvalidOperationException("glass alpha changed "+path);
            }
            if(!indices.OrderBy(x=>x).SequenceEqual(BroadcastIndices[lod].OrderBy(x=>x))||
                transparent!=(lod==0?1:0))
                throw new InvalidOperationException("source index/alpha mismatch "+path);
            // Keep exact imported mesh/material references. No duplicated
            // texture or mesh resources per tier transition.
            return mesh;
        }
        finally{root.Free();}
    }
    private static bool ValidBroadcastTexture(Texture2D? t)=>t!=null&&t.GetWidth()>0&&t.GetHeight()>0;

    private bool TryBroadcastStreetfront()
    {
        if(!broadcastStreetfront||broadcastFar!=null)return false;
        // Verify both resources before touching original apartment rows, RNG,
        // or physical placement. Failure is the literal original branch.
        ArrayMesh high,medium;
        try{high=LoadBroadcastMesh(0);medium=LoadBroadcastMesh(1);}
        catch(Exception e)
        {
            GD.PushWarning("Optional Broadcast streetfront rejected; original apartment remains: "+e.Message);
            return false;
        }

        var transform=new Transform3D(_district,_district*new Vector3(lotX,0,lotZ));
        var starts=_instances.Select(rows=>rows.Count).ToArray();int trimStart=streetDetails.Count;
        // EXACT existing caller, once. The two solid collider additions stay
        // direct children of Architecture; seeded RNG and source geometry
        // remain authoritative. Only these appended visual rows get ownership.
        Apartments(5);

        broadcastFar=new Node3D{Name="BroadcastStreetfront_FarOriginal"};
        _solid.AddChild(broadcastFar);
        for(int k=0;k<_instances.Length;k++)
        {
            var source=_instances[k];int count=source.Count-starts[k];
            if(count==0)continue;
            var own=source.GetRange(starts[k],count);
            source.RemoveRange(starts[k],count);
            var shape=districtBoxCache&&k==0&&townGround!=null
                ?(districtWallBox??=new BoxMesh{Material=WallFinish()})
                :StreamedDistrictPrimitive(k);
            bool core=k==0;int quadrant=coreSpatialBoxes&&core?0:-1;
            // All rows lie in the original negative-X/negative-Z lot; no
            // global flush or neighbor/tower geometry relocation.
            var batch=SubmitDistrictBatch(shape,own,core,quadrant,broadcastFar);
            batch.Name=$"OriginalKind{k}";
            broadcastFarBatches.Add(batch);
        }
        int trimCount=streetDetails.Count-trimStart;
        if(trimCount>0)
        {
            var own=streetDetails.GetRange(trimStart,trimCount);
            streetDetails.RemoveRange(trimStart,trimCount);
            var shape=districtBoxCache&&townGround!=null?(districtWallBox??=new BoxMesh{Material=WallFinish()}):StreamedDistrictPrimitive(0);
            // Exact source FinishKarakuraDetail trim semantics.
            var trim=SubmitDistrictBatch(shape,own,false,-1,broadcastFar);
            trim.Name="OriginalTrim";trim.VisibilityRangeEnd=136;trim.VisibilityRangeEndMargin=10;
            trim.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            broadcastFarBatches.Add(trim);
        }
        broadcastCenter=transform*new Vector3(0,8.0f,0);
        broadcastNear=new MeshInstance3D{Name="BroadcastStreetfront_Near",Mesh=high,Transform=transform,
            CustomAabb=BroadcastLocalBounds,Visible=false};
        broadcastMedium=new MeshInstance3D{Name="BroadcastStreetfront_Medium",Mesh=medium,Transform=transform,
            CustomAabb=BroadcastLocalBounds,Visible=false};
        _solid.AddChild(broadcastNear);_solid.AddChild(broadcastMedium);
        broadcastTier=BroadcastTier.Far;
        return true;
    }

    // Camera-based absolute 3D distance to the authored envelope center.
    // Near enter 28m / exit 34m, medium enter 54m / exit-to-far 62m.
    // Direct jumps work in both directions; band crossings do not oscillate.
    internal static BroadcastTier BroadcastTierAt(BroadcastTier current,float distance)
    {
        if(!float.IsFinite(distance)||distance<0)return BroadcastTier.Far;
        return current switch
        {
            BroadcastTier.Near=>distance>62?BroadcastTier.Far:distance>34?BroadcastTier.Medium:BroadcastTier.Near,
            BroadcastTier.Medium=>distance>62?BroadcastTier.Far:distance<28?BroadcastTier.Near:BroadcastTier.Medium,
            _=>distance<28?BroadcastTier.Near:distance<54?BroadcastTier.Medium:BroadcastTier.Far
        };
    }
    internal void UpdateBroadcastStreetfront(Vector3 cameraGlobal)
    {
        if(broadcastFar==null||broadcastNear==null||broadcastMedium==null)return;
        var camera=ToLocal(cameraGlobal);
        var next=BroadcastTierAt(broadcastTier,camera.DistanceTo(broadcastCenter));
        if(next==broadcastTier)return;
        bool far=next==BroadcastTier.Far;
        // Only one active tier; hidden original MultiMeshes additionally
        // submit zero visible instances. No allocation/reload per transition.
        broadcastNear.Visible=false;broadcastMedium.Visible=false;
        broadcastFar.Visible=false;
        foreach(var batch in broadcastFarBatches)
            batch.Multimesh.VisibleInstanceCount=far?batch.Multimesh.InstanceCount:0;
        broadcastFar.Visible=far;
        broadcastNear.Visible=next==BroadcastTier.Near;
        broadcastMedium.Visible=next==BroadcastTier.Medium;
        broadcastTier=next;
    }
}
