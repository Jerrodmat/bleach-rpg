using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // Cosmetic only: this exact catalog school replaces its physical blade
    // with actual root-owned petal clusters. Do not infer by Petals motif.
    internal static readonly bool OrchidBasicPetalTraceEnabled=
        OS.GetCmdlineUserArgs().Contains("orchid-basic-petal-trace");
    const int OrchidTraceLanes=6;
    internal const int OrchidBasicTraceLaneCount=OrchidTraceLanes;
    readonly record struct OrchidFacet(MeshInstance3D Part,Vector3 Tail,Vector3 Tip);
    List<OrchidFacet>? orchidTraceSources;
    internal bool OrchidOwnsBasicTrace=>OrchidBasicPetalTraceEnabled&&Visual.Race==1&&
        Visual.Equipped?.Name=="Orchid Rain"&&!sealedVisible&&weapon.IsVisibleInTree();

    // One extraction on existing release construction; no new mesh/resource
    // or per-frame mesh-array extraction. Read the exact rendered vertices.
    void CaptureOrchidTraceFacets(Node3D part,bool bankai)
    {
        if(!OrchidBasicPetalTraceEnabled||Visual.Equipped?.Name!="Orchid Rain"||
           part is not MeshInstance3D mesh||mesh.Mesh is not ArrayMesh source||source.GetSurfaceCount()!=1)return;
        using var arrays=source.SurfaceGetArrays(0);
        var v=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        int expected=bankai?8*OrchidBankaiArt.FragmentsPerRank*6:18*16;
        if(v.Length!=expected)return;
        orchidTraceSources??=new(OrchidTraceLanes);
        if(orchidTraceSources.Count>3)return;
        for(int n=0;n<3;n++)
        {
            // Shikai Forge: each petal comprises two 8-vertex strokes;
            // first and final degenerate cross-sections are exact tail/tip.
            // Bankai: two triangles per petal; vertices 0/2 are tip/tail.
            int start=bankai?((1+n*2)*OrchidBankaiArt.FragmentsPerRank+2)*6:n*6*16;
            var tail=v[start+(bankai?2:0)];var tip=v[start+(bankai?0:12)];
            orchidTraceSources.Add(new(mesh,tail,tip));
        }
    }

    internal bool TryOrchidBasicTraceFacet(int lane,out Vector3 tail,out Vector3 tip,out float alpha)
    {
        tail=tip=Vector3.Zero;alpha=0;
        // During the existing Bankai blade-rank reveal the persistent streams
        // are not yet visible. Suppress a ghost cutting edge rather than trace
        // an undisplayed source. During fold no released streak is admitted.
        if(!OrchidOwnsBasicTrace||Ending||orchidTraceSources?.Count!=OrchidTraceLanes||
           lane<0||lane>=OrchidTraceLanes)return false;
        var source=orchidTraceSources[lane];var mesh=source.Part;
        if(!GodotObject.IsInstanceValid(mesh)||mesh.IsQueuedForDeletion()||!mesh.IsInsideTree()||
           !mesh.IsVisibleInTree()||mesh.Layers==0)return false;
        alpha=(mesh.MaterialOverride as StandardMaterial3D)?.AlbedoColor.A??1;
        if(alpha<=.002f)return false;
        tail=mesh.ToGlobal(source.Tail);tip=mesh.ToGlobal(source.Tip);
        return tail.DistanceSquaredTo(tip)>.000001f;
    }
}

internal sealed partial class Actor
{
    // Only allocated when an actual released Orchid basic draws. All six
    // strokes share the ordinary reusable ImmediateMesh and paint material.
    ReleaseRegalia? orchidTraceOwner;
    List<Edge>[]? orchidPetalEdges;
    float[]? orchidTraceAlpha;

    void ClearOrchidTrails()
    {
        orchidTraceOwner=null;
        if(orchidPetalEdges!=null)foreach(var line in orchidPetalEdges)line.Clear();
        if(orchidTraceAlpha!=null)Array.Clear(orchidTraceAlpha);
    }

    void TraceOrchidBasics(float dt,bool drawing,ReleaseRegalia owner)
    {
        if(orchidPetalEdges==null)
        {
            if(!drawing)return;
            orchidTraceAlpha=new float[ReleaseRegalia.OrchidBasicTraceLaneCount];
            orchidPetalEdges=Enumerable.Range(0,ReleaseRegalia.OrchidBasicTraceLaneCount).Select(_=>new List<Edge>(8)).ToArray();
        }
        var lanes=orchidPetalEdges!;
        var alphas=orchidTraceAlpha!;
        bool paint=false;
        for(int lane=0;lane<lanes.Length;lane++)
        {
            var line=lanes[lane];
            while(line.Count>0&&trailTime-line[0].Stamp>.098f)line.RemoveAt(0);
            if(!owner.TryOrchidBasicTraceFacet(lane,out var tail,out var tip,out float alpha))
            {
                line.Clear();alphas[lane]=0;
                continue;
            }
            alphas[lane]=alpha;
            if(drawing&&dt>0)
            {
                // A discontinuous global move must not become a long static
                // sheet across a realm/teleport. Ordinary movement is retained.
                if(line.Count>0&&(line[^1].Tip.DistanceTo(tip)>1.2f||
                   trailTime-line[^1].Stamp>.098f))line.Clear();
                line.Add(new(tail,tip,trailTime));
            }
            for(int i=1;i<line.Count;i++)
                if(line[i].Tip.DistanceSquaredTo(line[i-1].Tip)>.000004f)paint=true;
        }
        if(ribbonMesh?.GetSurfaceCount()>0)ribbonMesh.ClearSurfaces();
        if(!paint)return;
        EnsureStrikeRibbon();
        var mesh=ribbonMesh!;
        mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles,trailPaint);
        Color rose=new("f288bc"),shade=new("8f3f78"),glint=new("fff0f7");
        for(int lane=0;lane<lanes.Length;lane++)
        {
            var line=lanes[lane];
            for(int i=1;i<line.Count;i++)
            {
                var a=line[i-1];var b=line[i];
                if(a.Tip.DistanceSquaredTo(b.Tip)<=.000004f)continue;
                float Opacity(Edge e)=>alphas[lane]*Mathf.Max(0,1-(trailTime-e.Stamp)/.098f);
                float aa=Opacity(a),ab=Opacity(b);
                // Two narrow facets follow actual past-to-current cutting
                // vertices; the bright edge lies inside that exact span.
                void V(Vector3 p,Color c,float opacity){mesh.SurfaceSetColor(new(c,opacity));mesh.SurfaceAddVertex(p);}
                V(a.Hilt,shade,.18f*aa);V(a.Tip,rose,.72f*aa);V(b.Tip,rose,.82f*ab);
                V(a.Hilt,shade,.18f*aa);V(b.Tip,rose,.82f*ab);V(b.Hilt,shade,.30f*ab);
                V(a.Tip,glint,.60f*aa);V(b.Tip,glint,.89f*ab);V(b.Hilt.Lerp(b.Tip,.76f),rose,.12f*ab);
            }
        }
        mesh.SurfaceEnd();
    }
}
