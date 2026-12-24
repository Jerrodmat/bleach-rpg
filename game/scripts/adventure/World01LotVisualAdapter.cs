using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Adventure;

// WORLD-01: explicit three-lot central block vertical slice; no generic
// replacement of other buildings or streamed districts. This code is a
// separate opt-in from BroadcastStreetfrontArt and its earlier validated test.
public partial class WorldArt
{
    internal static bool World01BlockRequested=OS.GetCmdlineUserArgs().Contains("--karakura-world01-block");
    private bool world01Block;
    private bool world01Attempted;
    private bool world01Ready;

    internal readonly record struct World01Surface(string Name,int Indices,bool Albedo,bool Normal,bool Orm,int Alpha);
    internal sealed record World01LodRule(string Path,Aabb Bounds,World01Surface[] Surfaces,string SourceSha);
    internal sealed record World01AssetRule(string Key,World01LodRule Near,World01LodRule Medium,World01LodRule Far);
    internal sealed record World01Pair(ArrayMesh Near,ArrayMesh Medium,ArrayMesh Far,Aabb Bounds);
    internal enum World01Tier { Original,Far,Medium,Near }
    private enum World01Source { House,Garden }
    private readonly record struct World01Lot(Vector2I Place,int Turns,World01Source Source,string Key);
    // These are actual deterministic v123 source lots verified by the artist:
    // no player-contingent/generated world path or unknown archetype match.
    private static readonly World01Lot[] World01Lots=[
        new(new(-53,-20),0,World01Source.House,"StudioHouse"),
        new(new(-36,-36),2,World01Source.House,"CourtyardHouse"),
        new(new(-53,-36),-1,World01Source.Garden,"GardenCourt")];
    private readonly Dictionary<string,World01Pair> world01Assets=[];
    private readonly List<World01Mounted> world01Mounts=[];
    private sealed class World01Mounted
    {
        internal Vector3 Center;
        internal Node3D Fallback=null!;
        internal MeshInstance3D Near=null!,Medium=null!,Far=null!;
        internal MultiMeshInstance3D[] Batches=[];
        internal World01Tier Tier=World01Tier.Original;
    }
    private sealed class World01Capture
    {
        internal required World01Lot Lot;
        internal required StaticBody3D Owner;
        internal required Transform3D Transform;
        internal required World01Pair Pair;
        internal readonly List<(Transform3D Pose,Color Tint)>[] Rows=[[],[],[],[],[],[],[],[],[],[]];
        internal readonly List<(Transform3D Pose,Color Tint)> Trim=[];
        internal int[] Starts=[];
        internal int TrimStart;
    }

    // The original source SHA is retained as provenance; the native loader
    // validates exact imported geometry, bounds, maps and alpha rather than
    // hashing an unavailable raw GLB when running a packed Windows export.
    private static ArrayMesh ReadWorld01Lod(World01LodRule rule)
    {
        if(!ResourceLoader.Exists(rule.Path,"PackedScene"))
            throw new InvalidOperationException("missing "+rule.Path);
        var packed=GD.Load<PackedScene>(rule.Path)??throw new InvalidOperationException("bad "+rule.Path);
        var root=packed.Instantiate<Node3D>();
        try
        {
            var nodes=root.FindChildren("*","",true,false).Prepend(root).ToArray();
            var parts=nodes.OfType<MeshInstance3D>().ToArray();
            if(parts.Length!=1||nodes.Any(n=>n.GetScript().VariantType!=Variant.Type.Nil||
                n is CollisionObject3D or CollisionShape3D or NavigationRegion3D or NavigationLink3D or
                     NavigationObstacle3D or Skeleton3D or AnimationPlayer))
                throw new InvalidOperationException("not static visual only "+rule.Path);
            var part=parts[0];Transform3D pose=Transform3D.Identity;
            for(Node? n=part;n is Node3D n3;n=n.GetParent())
            {pose=n3.Transform*pose;if(n==root)break;}
            if(!pose.IsEqualApprox(Transform3D.Identity)||part.Skin!=null||part.MaterialOverride!=null||
                part.Mesh is not ArrayMesh mesh||mesh.GetSurfaceCount()!=rule.Surfaces.Length||
                !mesh.GetAabb().IsEqualApprox(rule.Bounds))
                throw new InvalidOperationException("identity/AABB/surface mismatch "+rule.Path);
            // Import may change primitive ordering, but names + exact index
            // counts + source authored material roles must match one-to-one.
            var pending=rule.Surfaces.ToList();
            for(int i=0;i<mesh.GetSurfaceCount();i++)
            {
                if(part.GetActiveMaterial(i) is not StandardMaterial3D mat||mat!=mesh.SurfaceGetMaterial(i))
                    throw new InvalidOperationException("material mismatch "+rule.Path);
                int at=pending.FindIndex(s=>s.Name==mat.ResourceName&&s.Indices==mesh.SurfaceGetArrayIndexLen(i));
                if(at<0)throw new InvalidOperationException("unknown authored surface "+mat.ResourceName);
                var spec=pending[at];pending.RemoveAt(at);
                static bool Valid(Texture2D? t)=>t!=null&&t.GetWidth()>0&&t.GetHeight()>0;
                if((int)mat.Transparency!=spec.Alpha||
                    (spec.Albedo&&!Valid(mat.AlbedoTexture))||
                    (spec.Normal&&(!mat.NormalEnabled||!Valid(mat.NormalTexture)))||
                    (spec.Orm&&(!Valid(mat.RoughnessTexture)||!Valid(mat.MetallicTexture))))
                    throw new InvalidOperationException("material texture/alpha mismatch "+mat.ResourceName);
            }
            // Retain immutable imported mesh/material resources; temporary
            // PackedScene instance freed now, not recreated during movement.
            return mesh;
        }
        finally{root.Free();}
    }
    private World01Pair ReadWorld01Pair(World01AssetRule rule)
    {
        if(world01Assets.TryGetValue(rule.Key,out var cached))return cached;
        var near=ReadWorld01Lod(rule.Near);var medium=ReadWorld01Lod(rule.Medium);var far=ReadWorld01Lod(rule.Far);
        // Shared exact enclosing bound across both tiers. Authored LODs may
        // trim small embellishments, no large envelope changes permitted.
        var a=near.GetAabb();var b=medium.GetAabb();var c=far.GetAabb();
        foreach(var lod in new[]{b,c})
            if((a.Position-lod.Position).Abs().Length()>.05f||(a.End-lod.End).Abs().Length()>.05f)
                throw new InvalidOperationException("LOD envelope differs "+rule.Key);
        var pair=new World01Pair(near,medium,far,a.Merge(b).Merge(c));
        world01Assets.Add(rule.Key,pair);return pair;
    }
    private bool World01BlockReady()
    {
        if(!world01Block)return false;
        if(world01Attempted)return world01Ready;
        world01Attempted=true;
        try
        {
            foreach(string key in World01Lots.Select(l=>l.Key).Distinct(StringComparer.Ordinal))
            {
                // Generated only from final verified original assets. A
                // missing rule, malformed asset or missing tier fails the
                // ENTIRE coherent block closed, before any old row capture.
                var rule=World01AssetRules.Single(r=>r.Key==key);
                _=ReadWorld01Pair(rule);
            }
            return world01Ready=true;
        }
        catch(Exception e)
        {
            world01Assets.Clear();world01Ready=false;
            GD.PushWarning("Optional WORLD01 block rejected; all original lots retained. "+e.Message);
            return false;
        }
    }
    private World01Capture? BeginWorld01Lot(World01Source source)
    {
        if(!world01Block||streamedPrimitiveScope||_solid.Name!="Architecture")return null;
        var placement=new Transform3D(_district,_district*new Vector3(lotX,0,lotZ));
        foreach(var lot in World01Lots)
        {
            if(lot.Source!=source||placement.Origin.DistanceTo(new(lot.Place.X,0,lot.Place.Y))>.001f||
                !_district.IsEqualApprox(new Basis(Vector3.Up,lot.Turns*Mathf.Pi*.5f)))continue;
            if(!World01BlockReady())return null;
            var capture=new World01Capture{Lot=lot,Owner=_solid,Transform=placement,Pair=world01Assets[lot.Key]};
            ResumeWorld01Capture(capture);return capture;
        }
        return null;
    }
    private void ResumeWorld01Capture(World01Capture? capture)
    {
        if(capture==null)return;
        capture.Starts=_instances.Select(rows=>rows.Count).ToArray();
        capture.TrimStart=streetDetails.Count;
    }
    private void CollectWorld01Capture(World01Capture? capture,bool preserveShrubs=false)
    {
        if(capture==null)return;
        if(capture.Owner!=_solid)throw new InvalidOperationException("WORLD01 source owner changed");
        // Only literal appended visual row spans from the original caller.
        // House Crown shrubs (kind2) are deliberately never captured.
        for(int k=0;k<_instances.Length;k++)
        {
            if(preserveShrubs&&k==2)continue;
            var source=_instances[k];int start=capture.Starts[k],count=source.Count-start;
            if(count==0)continue;
            capture.Rows[k].AddRange(source.GetRange(start,count));source.RemoveRange(start,count);
        }
        int trim=streetDetails.Count-capture.TrimStart;
        if(trim>0)
        {
            capture.Trim.AddRange(streetDetails.GetRange(capture.TrimStart,trim));
            streetDetails.RemoveRange(capture.TrimStart,trim);
        }
    }
    private void MountWorld01Capture(World01Capture? capture)
    {
        if(capture==null)return;
        var far=new Node3D{Name="World01Far_"+capture.Lot.Key};
        capture.Owner.AddChild(far);
        var batches=new List<MultiMeshInstance3D>();
        for(int k=0;k<capture.Rows.Length;k++)
        {
            var source=capture.Rows[k];if(source.Count==0)continue;
            var shape=districtBoxCache&&k==0&&townGround!=null?
                (districtWallBox??=new BoxMesh{Material=WallFinish()}):StreamedDistrictPrimitive(k);
            bool core=k==0;
            // All three sites are in quadrant0; if a later approved lot
            // crosses signs, retain the original source quadrant partition.
            if(core&&coreSpatialBoxes)
            {
                for(int q=0;q<4;q++)
                {
                    var subset=source.Where(row=>(row.Pose.Origin.X>=0?1:0)+(row.Pose.Origin.Z>=0?2:0)==q).ToList();
                    if(subset.Count==0)continue;
                    var part=SubmitDistrictBatch(shape,subset,true,q,far);
                    part.Name=$"OriginalKind{k}_Q{q}";batches.Add(part);
                }
            }
            else
            {
                var part=SubmitDistrictBatch(shape,source,core,-1,far);
                part.Name=$"OriginalKind{k}";batches.Add(part);
            }
        }
        if(capture.Trim.Count>0)
        {
            var shape=districtBoxCache&&townGround!=null?(districtWallBox??=new BoxMesh{Material=WallFinish()}):StreamedDistrictPrimitive(0);
            var trim=SubmitDistrictBatch(shape,capture.Trim,false,-1,far);
            trim.Name="OriginalTrim";trim.VisibilityRangeEnd=136;trim.VisibilityRangeEndMargin=10;
            trim.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;batches.Add(trim);
        }
        var pair=capture.Pair;
        // Original old source collider ownership is still capture.Owner;
        // replacement layers are only three cached visual mesh instances.
        var near=new MeshInstance3D{Name="World01Near_"+capture.Lot.Key,Mesh=pair.Near,
            CustomAabb=pair.Bounds,Transform=capture.Transform,Visible=false};
        var medium=new MeshInstance3D{Name="World01Medium_"+capture.Lot.Key,Mesh=pair.Medium,
            CustomAabb=pair.Bounds,Transform=capture.Transform,Visible=false};
        var distant=new MeshInstance3D{Name="World01Distant_"+capture.Lot.Key,Mesh=pair.Far,
            CustomAabb=pair.Bounds,Transform=capture.Transform,Visible=false};
        capture.Owner.AddChild(near);capture.Owner.AddChild(medium);capture.Owner.AddChild(distant);
        world01Mounts.Add(new World01Mounted{Center=capture.Transform*pair.Bounds.GetCenter(),
            Fallback=far,Near=near,Medium=medium,Far=distant,Batches=batches.ToArray()});
    }
    // Three authored quality levels plus exact source distant fallback.
    // Near enter/exit 28/34m, medium enter/exit 54/62m, authored far
    // enter/exit 94/105m. Supports direct jumps and independent lot state.
    internal static World01Tier World01TierAt(World01Tier current,float distance)
    {
        if(!float.IsFinite(distance)||distance<0)return World01Tier.Original;
        return current switch
        {
            World01Tier.Near=>distance>105?World01Tier.Original:distance>62?World01Tier.Far:
                distance>34?World01Tier.Medium:World01Tier.Near,
            World01Tier.Medium=>distance>105?World01Tier.Original:distance>62?World01Tier.Far:
                distance<28?World01Tier.Near:World01Tier.Medium,
            World01Tier.Far=>distance>105?World01Tier.Original:distance<28?World01Tier.Near:
                distance<54?World01Tier.Medium:World01Tier.Far,
            _=>distance<28?World01Tier.Near:distance<54?World01Tier.Medium:
                distance<94?World01Tier.Far:World01Tier.Original
        };
    }
    internal void UpdateWorld01Block(Vector3 cameraGlobal)
    {
        if(world01Mounts.Count==0)return;
        var camera=ToLocal(cameraGlobal);
        foreach(var lot in world01Mounts)
        {
            var tier=World01TierAt(lot.Tier,camera.DistanceTo(lot.Center));
            if(tier==lot.Tier)continue;
            bool original=tier==World01Tier.Original;
            lot.Near.Visible=false;lot.Medium.Visible=false;lot.Far.Visible=false;lot.Fallback.Visible=false;
            foreach(var m in lot.Batches)m.Multimesh.VisibleInstanceCount=original?m.Multimesh.InstanceCount:0;
            lot.Fallback.Visible=original;lot.Near.Visible=tier==World01Tier.Near;
            lot.Medium.Visible=tier==World01Tier.Medium;lot.Far.Visible=tier==World01Tier.Far;
            lot.Tier=tier;
        }
    }

    // Generated from actual final Dawn GLBs by tools/generate_world01_rules.py.
    // Keep empty until all original asset contracts have been verified.
    private static readonly World01AssetRule[] World01AssetRules=BuildWorld01AssetRules();
    private static partial World01AssetRule[] BuildWorld01AssetRules();
}
