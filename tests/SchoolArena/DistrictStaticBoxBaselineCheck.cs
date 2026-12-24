using Godot;
using System.IO;
using System.Text.Json;
namespace Adventure;

// Native A/B fixture: value observations only, no strong references to
// retired nodes/resources; compare exact pre-cache original manifest.
public partial class WorldArt
{
    internal bool CaptureDistrictStaticBoxesForQa;
    internal readonly record struct DistrictBoxObservation(string Owner,ulong OwnerId,ulong NodeId,ulong ShapeId,Rid ShapeRid,
        Transform3D Local,Vector3 Size,bool Disabled,uint Layer,uint Mask);
    internal readonly Dictionary<ulong,DistrictBoxObservation> StaticBoxesForQa=[];
    internal bool StaticCacheEnabledForQa=>districtStaticShapeCache;
    internal bool StaticCacheExitedForQa;
    internal bool StaticCacheEmptyOnExitForQa;
    internal bool RejectNextStaticBlockForQa;
    internal ulong RejectedStaticBlockIdForQa;
    internal int RejectedStaticBlockBoxesForQa;
    internal const string RejectedStaticBlockForQaMessage="WORLD52 isolated block construction failure";
    partial void DistrictStaticBlockBuiltForQa(StaticBody3D block)
    {
        if(!RejectNextStaticBlockForQa)return;
        ulong id=block.GetInstanceId();
        int boxes=StaticBoxesForQa.Values.Count(r=>r.OwnerId==id);
        if(boxes==0)return;
        RejectNextStaticBlockForQa=false;
        RejectedStaticBlockIdForQa=id;RejectedStaticBlockBoxesForQa=boxes;
        throw new InvalidOperationException(RejectedStaticBlockForQaMessage);
    }
    partial void DistrictStaticExitForQa()
    {
        StaticCacheExitedForQa=true;
        StaticCacheEmptyOnExitForQa=districtStaticShapes.Count==0&&districtStaticBlockSizes.Count==0&&
            activeDistrictStaticSizes==null&&!districtStaticShapeCache;
    }
    internal void VerifyStaticCacheForQa(Dictionary<ulong,HashSet<Vector3>> expected,
        Dictionary<Vector3,(ulong ShapeId,Rid ShapeRid,int Blocks)> distinct)
    {
        void Check(bool ok,string why){if(!ok)throw new InvalidOperationException("District static cache ownership: "+why);}
        Check(activeDistrictStaticSizes==null,"build scope cleared");
        if(!districtStaticShapeCache)
        {
            Check(districtStaticShapes.Count==0&&districtStaticBlockSizes.Count==0,"legacy path has no cache");
            return;
        }
        Check(districtStaticBlockSizes.Count==expected.Count&&districtStaticShapes.Count==distinct.Count,
            "exact live block and distinct size counts, no stale entries");
        foreach(var (id,keys) in expected)
            Check(districtStaticBlockSizes.TryGetValue(id,out var owned)&&keys.SetEquals(owned),"exact active block size ownership");
        foreach(var (size,actual) in distinct)
            Check(districtStaticShapes.TryGetValue(size,out var entry)&&entry.LiveBlocks==actual.Blocks&&
                entry.Shape.Size==size&&entry.Shape.GetInstanceId()==actual.ShapeId&&entry.Shape.GetRid()==actual.ShapeRid,
                "exact active size/physical resource/reference count");
    }
    partial void DistrictStaticBoxForQa(StaticBody3D owner,CollisionShape3D collider)
    {
        if(!CaptureDistrictStaticBoxesForQa||!owner.Name.ToString().StartsWith("Block_",StringComparison.Ordinal))return;
        var shape=(BoxShape3D)collider.Shape!;
        var id=collider.GetInstanceId();
        StaticBoxesForQa.Add(id,new(owner.Name.ToString(),owner.GetInstanceId(),id,shape.GetInstanceId(),shape.GetRid(),
            collider.Transform,shape.Size,collider.Disabled,owner.CollisionLayer,owner.CollisionMask));
    }
}

public partial class DistrictStaticBoxBaselineCheck:Node3D
{
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("District static box baseline: "+why);}
    static readonly Vector3 Start=new(0,0,8),Far=new(640,0,640);
    async Task Frames(int n=5){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    async Task Retire(WorldArt w)
    {
        foreach(var p in w.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}
        foreach(var p in w.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>()){p.Stop();p.Stream=null;}
        ulong started=Time.GetTicksMsec();int n=0;
        do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);n++;}
        while(n<4||Time.GetTicksMsec()-started<250);
        w.QueueFree();await Frames(6);Need(!GodotObject.IsInstanceValid(w)&&w.StaticCacheExitedForQa&&w.StaticCacheEmptyOnExitForQa,
            "actual old world retired and explicitly released all cache ownership");
    }
    static StaticBody3D[] Blocks(WorldArt w)=>w.GetChildren().OfType<StaticBody3D>()
        .Where(x=>x.Name.ToString().StartsWith("Block_",StringComparison.Ordinal)).OrderBy(x=>x.Name.ToString(),StringComparer.Ordinal).ToArray();
    static HashSet<string> Ring(Vector3 p,int size)
    {
        var center=WorldLayout.CellAt(p.X,p.Z);var keys=new HashSet<string>();
        for(int x=-size;x<=size;x++)for(int z=-size;z<=size;z++)
        {
            var cell=new DistrictCell(center.X+x,center.Z+z);
            if(cell.Streamable)keys.Add($"Block_{cell.X}_{cell.Z}");
        }
        return keys;
    }
    void Fill(WorldArt w,Vector3 point)
    {
        var target=Ring(point,2);
        for(int i=0;i<20;i++)
        {
            w.Stream(point,Vector3.Zero);
            if(target.IsSubsetOf(Blocks(w).Select(x=>x.Name.ToString())))break;
        }
        var found=Blocks(w);Need(target.IsSubsetOf(found.Select(x=>x.Name.ToString()))&&found.Length<=49,
            "actual full 5x5 resident ring within existing retain cap");
        int n=found.Length;w.Stream(point,Vector3.Zero);
        Need(Blocks(w).Length==n,"actual settled no additional builds");
    }
    sealed record BoxRow(string Owner,int Ordinal,ulong OwnerId,Rid BodyRid,ulong NodeId,ulong ShapeId,Rid ShapeRid,
        int ServerIndex,Transform3D Local,Transform3D NativePose,Vector3 Size,Vector3 NativeHalf,bool Disabled,uint Layer,uint Mask);
    static BoxRow[] Rows(WorldArt world,HashSet<string>? only=null)
    {
        var rows=new List<BoxRow>();
        foreach(var block in Blocks(world))
        {
            string owner=block.Name.ToString();if(only!=null&&!only.Contains(owner))continue;
            Rid bodyRid=block.GetRid();
            Need(bodyRid.IsValid,"actual valid static body RID");
            var nativeIndices=new Dictionary<ulong,int>();
            for(int i=0;i<PhysicsServer3D.BodyGetShapeCount(bodyRid);i++)
            {
                // A shared resource can occur at multiple indices of one
                // body. Resolve each actual CollisionShape3D owner, not RID.
                if(block.ShapeOwnerGetOwner(block.ShapeFindOwner(i)) is CollisionShape3D n)
                    Need(nativeIndices.TryAdd(n.GetInstanceId(),i),"one native shape index per actual static collision node");
            }
            foreach(var child in block.GetChildren().OfType<CollisionShape3D>())
            {
                if(!world.StaticBoxesForQa.TryGetValue(child.GetInstanceId(),out var old))continue;
                Need(child.Shape is BoxShape3D,"observed actual box still attached");
                var shape=(BoxShape3D)child.Shape!;
                Need(old.Owner==owner&&old.OwnerId==block.GetInstanceId()&&old.NodeId==child.GetInstanceId()&&old.ShapeId==shape.GetInstanceId()&&
                    old.ShapeRid==shape.GetRid()&&old.Local==child.Transform&&old.Size==shape.Size&&old.Disabled==child.Disabled&&
                    old.Layer==block.CollisionLayer&&old.Mask==block.CollisionMask&&
                    old.Size.X>0&&old.Size.Y>0&&old.Size.Z>0&&float.IsFinite(old.Size.X+old.Size.Y+old.Size.Z),
                    "exact native still-owned immutable geometry at "+owner);
                // Validate native PhysicsServer owner, attached handle,
                // submitted transform and box half extents (documented
                // PhysicsServer3D.ShapeSetData/ShapeGetData native format).
                Need(old.ShapeRid.IsValid&&nativeIndices.TryGetValue(child.GetInstanceId(),out _),
                    "actual attached native shape by physical node owner");
                int index=nativeIndices[child.GetInstanceId()];
                Need(PhysicsServer3D.BodyGetShape(bodyRid,index)==old.ShapeRid,"actual attached resource RID at exact index");
                var nativePose=PhysicsServer3D.BodyGetShapeTransform(bodyRid,index);
                var nativeHalf=PhysicsServer3D.ShapeGetData(old.ShapeRid).AsVector3();
                Need(nativePose==child.Transform&&nativeHalf.DistanceTo(shape.Size*.5f)<.00001f,
                    "actual physics server exact footprint and transform "+owner);
                rows.Add(new(owner,child.GetIndex(),old.OwnerId,bodyRid,old.NodeId,old.ShapeId,old.ShapeRid,index,
                    child.Transform,nativePose,shape.Size,nativeHalf,child.Disabled,block.CollisionLayer,block.CollisionMask));
            }
        }
        return rows.OrderBy(x=>x.Owner,StringComparer.Ordinal).ThenBy(x=>x.Ordinal).ToArray();
    }
    static bool Same(BoxRow a,BoxRow b)=>a.Owner==b.Owner&&a.Ordinal==b.Ordinal&&a.ServerIndex==b.ServerIndex&&
        a.Local==b.Local&&a.NativePose==b.NativePose&&a.Size==b.Size&&a.NativeHalf==b.NativeHalf&&
        a.Disabled==b.Disabled&&a.Layer==b.Layer&&a.Mask==b.Mask;
    static float[] V(Vector3 v)=>[v.X,v.Y,v.Z];
    static object Pose(Transform3D t)=>new{origin=V(t.Origin),basis=new[]{V(t.Basis.X),V(t.Basis.Y),V(t.Basis.Z)}};
    static int AllColliders(WorldArt world)=>Blocks(world).Sum(b=>b.GetChildren().OfType<CollisionShape3D>().Count());
    static object Report(int realm,string phase,WorldArt w,BoxRow[] rows)
    {
        var groups=rows.GroupBy(r=>r.Size).OrderByDescending(g=>g.Count()).ToArray();
        int uniqueIds=rows.Select(r=>r.ShapeId).Distinct().Count(),uniqueRids=rows.Select(r=>r.ShapeRid).Distinct().Count();
        int cross=groups.Count(g=>g.Select(r=>r.Owner).Distinct().Count()>1);
        int expected=w.StaticCacheEnabledForQa?groups.Length:rows.Length;
        Need(rows.Length>0&&expected==uniqueIds&&expected==uniqueRids&&
            (!w.StaticCacheEnabledForQa||groups.All(g=>g.Select(r=>r.ShapeId).Distinct().Count()==1&&g.Select(r=>r.ShapeRid).Distinct().Count()==1)),
            "exact expected immutable resource/RID count and one per exact size when enabled");
        VerifyCache(w);
        GD.Print($"STATIC BOX CANDIDATE enabled={w.StaticCacheEnabledForQa} realm={realm} phase={phase} blocks={Blocks(w).Length} allColliderNodes={AllColliders(w)} helperBoxes={rows.Length} exactSizes={groups.Length} duplicatePotential={rows.Length-groups.Length} crossBlockSizes={cross} unique native ids/RIDs={uniqueIds}/{uniqueRids} (resource counts, not FPS or GPU bytes)");
        foreach(var g in groups.Take(8))
            GD.Print($"STATIC BOX recurring realm={realm} phase={phase} exact={g.Key} count={g.Count()} owners={g.Select(r=>r.Owner).Distinct().Count()}");
        return new{phase,blocks=Blocks(w).Select(b=>b.Name.ToString()).ToArray(),allColliders=AllColliders(w),helperBoxes=rows.Length,
            exactSizes=groups.Length,duplicatePotential=rows.Length-groups.Length,crossBlockSizes=cross,uniqueIds,uniqueRids,
            histogram=groups.Select(g=>new{size=V(g.Key),count=g.Count(),owners=g.Select(r=>r.Owner).Distinct().Count()}).ToArray(),
            rows=rows.Select(r=>new{owner=r.Owner,ordinal=r.Ordinal,ownerId=r.OwnerId,bodyRid=r.BodyRid.Id,nodeId=r.NodeId,shapeId=r.ShapeId,shapeRid=r.ShapeRid.Id,serverIndex=r.ServerIndex,
                local=Pose(r.Local),nativePose=Pose(r.NativePose),size=V(r.Size),nativeHalf=V(r.NativeHalf),disabled=r.Disabled,layer=r.Layer,mask=r.Mask}).ToArray()};
    }
    static void VerifyCache(WorldArt w)
    {
        var rows=Rows(w);
        var expected=Blocks(w).ToDictionary(b=>b.GetInstanceId(),_=>new HashSet<Vector3>());
        foreach(var r in rows)expected[r.OwnerId].Add(r.Size);
        var grouped=rows.GroupBy(r=>r.Size).ToArray();
        if(w.StaticCacheEnabledForQa)
            Need(grouped.All(g=>g.Select(r=>r.ShapeId).Distinct().Count()==1&&g.Select(r=>r.ShapeRid).Distinct().Count()==1),
                "all resident exact sizes share only within this world");
        var distinct=grouped.ToDictionary(g=>g.Key,g=>(g.First().ShapeId,g.First().ShapeRid,g.Select(r=>r.OwnerId).Distinct().Count()));
        w.VerifyStaticCacheForQa(expected,distinct);
        GD.Print($"STATIC BOX live ownership verified blocks={expected.Count} helpers={rows.Length} native exact sizes={grouped.Length}");
    }
    static void CompareOriginal(JsonElement baseline,JsonElement actual,bool enabled)
    {
        Need(baseline.GetProperty("realm").GetInt32()==actual.GetProperty("realm").GetInt32(),"original realm");
        var old=baseline.GetProperty("phases").EnumerateArray().ToArray();
        var now=actual.GetProperty("phases").EnumerateArray().ToArray();
        Need(old.Length==now.Length&&old.Length==4,"original four complete phases");
        for(int p=0;p<old.Length;p++)
        {
            string phase=old[p].GetProperty("phase").GetString()!;
            foreach(string key in new[]{"phase","blocks","allColliders","helperBoxes","exactSizes","duplicatePotential","crossBlockSizes","histogram"})
                Need(JsonElement.DeepEquals(old[p].GetProperty(key),now[p].GetProperty(key)),"original exact "+phase+" "+key);
            var original=old[p].GetProperty("rows").EnumerateArray().ToArray();
            var candidate=now[p].GetProperty("rows").EnumerateArray().ToArray();
            Need(original.Length==candidate.Length,"original exact row length "+phase);
            for(int i=0;i<original.Length;i++)
                foreach(string key in new[]{"owner","ordinal","serverIndex","local","nativePose","size","nativeHalf","disabled","layer","mask"})
                    Need(JsonElement.DeepEquals(original[i].GetProperty(key),candidate[i].GetProperty(key)),
                        "original exact "+phase+" row="+i+" "+key);
            int expected=old[p].GetProperty(enabled?"exactSizes":"uniqueIds").GetInt32();
            Need(now[p].GetProperty("uniqueIds").GetInt32()==expected&&now[p].GetProperty("uniqueRids").GetInt32()==expected,
                "original measured exact resource reduction "+phase);
        }
        // Native route/capsule outcomes use the same <=3mm physical
        // tolerance as the original fixture, never replacement outcomes.
        static Vector3 VRead(JsonElement e)=>new(e[0].GetSingle(),e[1].GetSingle(),e[2].GetSingle());
        var oldRays=baseline.GetProperty("rays").EnumerateArray().ToArray();
        var newRays=actual.GetProperty("rays").EnumerateArray().ToArray();
        Need(oldRays.Length==newRays.Length,"original ray count");
        for(int i=0;i<oldRays.Length;i++)
        {
            var a=oldRays[i];var b=newRays[i];bool found=a.GetProperty("Found").GetBoolean();
            Need(found==b.GetProperty("Found").GetBoolean()&&(!found||
                (a.GetProperty("Owner").GetString()==b.GetProperty("Owner").GetString()&&
                VRead(a.GetProperty("at")).DistanceTo(VRead(b.GetProperty("at")))<.003f&&
                VRead(a.GetProperty("normal")).DistanceTo(VRead(b.GetProperty("normal")))<.003f)),
                "original actual ray owner/position/normal "+i);
        }
        var oldRoutes=baseline.GetProperty("capsuleRoutes").EnumerateArray().ToArray();
        var newRoutes=actual.GetProperty("capsuleRoutes").EnumerateArray().ToArray();
        Need(oldRoutes.Length==newRoutes.Length,"original capsule count");
        for(int i=0;i<oldRoutes.Length;i++)
        {
            var a=oldRoutes[i];var b=newRoutes[i];
            Need(a.GetProperty("Blocked").GetBoolean()==b.GetProperty("Blocked").GetBoolean()&&
                 VRead(a.GetProperty("end")).DistanceTo(VRead(b.GetProperty("end")))<.003f&&
                 VRead(a.GetProperty("normal")).DistanceTo(VRead(b.GetProperty("normal")))<.003f,
                 "original actual capsule endpoint/normal "+i);
        }
        GD.Print($"STATIC BOX original exact four-phase geometry and ray/capsule parity enabled={enabled}");
    }
    readonly record struct RaySample(bool Found,Vector3 At,Vector3 Normal,string Owner);
    RaySample Ray(Vector3 from,Vector3 to)
    {
        using var p=PhysicsRayQueryParameters3D.Create(from,to,1);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(p);
        return hit.Count==0?default:new(true,hit["position"].AsVector3(),hit["normal"].AsVector3(),
            (hit["collider"].AsGodotObject() as Node)?.Name.ToString()??"");
    }
    RaySample[] Rays()
    {
        var output=new List<RaySample>();
        foreach(int n in new[]{-160,-128,-64,-20,0,20,64,128,160})
        {
            output.Add(Ray(new(n,20,0),new(n,-2,0)));
            output.Add(Ray(new(0,20,n),new(0,-2,n)));
        }
        foreach(var (a,b) in new (Vector3,Vector3)[]{
            (new(0,1.1f,8),new(0,1.1f,-60)),(new(-10,1.1f,0),new(10,1.1f,0)),
            (new(-128,1.1f,116),new(-128,1.1f,140)),(new(-140,1.1f,128),new(-116,1.1f,128)),
            (new(-24,30,20),new(-24,-2,20)),(new(36,30,-36),new(36,-2,-36))})
            output.Add(Ray(a,b));
        return output.ToArray();
    }
    readonly record struct RouteSample(bool Blocked,Vector3 End,Vector3 Normal);
    async Task<RouteSample[]> Routes()
    {
        var cap=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        cap.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(cap);await Frames();var output=new List<RouteSample>();
        foreach(var (from,d) in new (Vector3,Vector3)[]{
            (new(0,.12f,8),Vector3.Forward*52),(new(-10,.12f,0),Vector3.Right*20),
            (new(0,.12f,-8),Vector3.Back*52),(new(-128,.12f,110),Vector3.Back*36),
            (new(-146,.12f,128),Vector3.Right*36),(new(0,8,0),Vector3.Down*12)})
        {
            cap.GlobalPosition=from;cap.ResetPhysicsInterpolation();using var k=cap.MoveAndCollide(d);
            output.Add(new(k!=null,cap.GlobalPosition,k?.GetNormal()??Vector3.Zero));
        }
        cap.QueueFree();await Frames();return output.ToArray();
    }
    static bool SameRay(RaySample a,RaySample b)=>a.Found==b.Found&&(!a.Found||(a.Owner==b.Owner&&
        a.At.DistanceTo(b.At)<.003f&&a.Normal.DistanceTo(b.Normal)<.003f));
    static bool SameRoute(RouteSample a,RouteSample b)=>a.Blocked==b.Blocked&&a.End.DistanceTo(b.End)<.003f&&
        a.Normal.DistanceTo(b.Normal)<.003f;
    public override async void _Ready()
    {
        string safe=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/district-static-box-baseline-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            safe+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated native district static box baseline profile.");GetTree().Quit(1);return;}
        try
        {
            var args=OS.GetCmdlineUserArgs();int realm=args.Contains("--hueco")?2:args.Contains("--society")?1:0;
            bool enabled=args.Contains("--district-static-shape-cache");
            string reference=ProjectSettings.GlobalizePath("user://district-static-box-reference.json");
            Need(File.Exists(reference),"exact original captured realm JSON copied to isolated profile");
            using var baseline=JsonDocument.Parse(File.ReadAllText(reference));
            var export=new List<object>();
            var w=new WorldArt{CaptureDistrictStaticBoxesForQa=true};AddChild(w);w.Build(realm);
            Need(w.StaticCacheEnabledForQa==enabled,"actual captured optional flag");
            Fill(w,Start);await Frames(6);
            var home=Ring(Start,2);Need(home.Count==24&&Blocks(w).Length==24,"actual default full centered expanded ring (core separate)");
            var initial=Rows(w,home);export.Add(Report(realm,"initial-ring",w,initial));
            var rays=Rays();var routes=await Routes();
            Need(rays.Count(r=>r.Found)>=12&&routes.Any(r=>!r.Blocked)&&routes.Last().Blocked,"actual native floor and open capsule route witnesses");
            var retired=w.GetNode<StaticBody3D>("Block_-1_1");var retiredRows=initial.Where(x=>x.Owner=="Block_-1_1").ToArray();
            Need(retiredRows.Length>0,"actual chosen old block includes observed native boxes");
            Fill(w,Far);await Frames(8);Need(!GodotObject.IsInstanceValid(retired),"actual block retirement, not a hidden node");
            var far=Rows(w);export.Add(Report(realm,"far-resident",w,far));
            var farSizes=far.Select(r=>r.Size).ToHashSet();
            Need(!far.Any(r=>r.OwnerId==retiredRows[0].OwnerId),"old body no longer owns any live shape record");
            Fill(w,Start);await Frames(8);var revisit=Rows(w,home);export.Add(Report(realm,"revisited-ring",w,revisit));
            var rebuild=revisit.Where(x=>x.Owner=="Block_-1_1").ToArray();
            Need(initial.Length==revisit.Length&&initial.Zip(revisit).All(p=>Same(p.First,p.Second))&&
                retiredRows.Length==rebuild.Length&&retiredRows.Zip(rebuild).All(p=>p.First.NodeId!=p.Second.NodeId&&
                    p.First.OwnerId!=p.Second.OwnerId&&((enabled&&farSizes.Contains(p.First.Size))||
                    (p.First.ShapeId!=p.Second.ShapeId&&p.First.ShapeRid!=p.Second.ShapeRid))),
                "actual exact deterministic rebuilt geometry, new body/nodes, zero-user resource identity not retained");
            var fullRevisit=Rows(w);
            var retained=far.ToDictionary(r=>r.NodeId);
            Need(fullRevisit.Where(r=>retained.ContainsKey(r.NodeId)).All(r=>
                r.ShapeId==retained[r.NodeId].ShapeId&&r.ShapeRid==retained[r.NodeId].ShapeRid),
                "actual retained live colliders keep original resource handle");
            Need(rays.Zip(Rays()).All(p=>SameRay(p.First,p.Second))&&routes.Zip(await Routes()).All(p=>SameRoute(p.First,p.Second)),
                "actual identical old ray/capsule routes after retirement and revisit");
            var firstIds=initial.Concat(far).Concat(fullRevisit).Select(x=>x.ShapeId).ToHashSet();
            var firstRids=initial.Concat(far).Concat(fullRevisit).Select(x=>x.ShapeRid).ToHashSet();
            await Retire(w);
            // A separately created world has its own actual near ring and
            // shape resources, not one hidden global shape ownership pool.
            var fresh=new WorldArt{CaptureDistrictStaticBoxesForQa=true};AddChild(fresh);fresh.Build(realm);await Frames(6);
            Need(fresh.StaticCacheEnabledForQa==enabled,"actual independent world captures flag");
            var near=Ring(Start,1);Need(Blocks(fresh).Length==near.Count,"actual independent near ring");
            var independent=Rows(fresh,near);export.Add(Report(realm,"independent-world-near-ring",fresh,independent));
            var originalNear=initial.Where(x=>near.Contains(x.Owner)).ToArray();
            Need(independent.Length==originalNear.Length&&independent.Zip(originalNear).All(p=>Same(p.First,p.Second))&&
                independent.All(r=>!firstIds.Contains(r.ShapeId)&&!firstRids.Contains(r.ShapeRid)),
                "separate actual world same geometry distinct native shape identities");
            // Explicit QA-only failure after a real authored block is fully
            // built/flushed but not attached. Exercise actual production
            // catch/QueueFree and refcount rollback, not a fake geometry row.
            fresh.RejectNextStaticBlockForQa=true;bool rejected=false;
            for(int i=0;i<20&&!rejected;i++)
            {
                try{fresh.Stream(Start,Vector3.Zero);}
                catch(InvalidOperationException e) when(e.Message==WorldArt.RejectedStaticBlockForQaMessage){rejected=true;}
            }
            Need(rejected&&fresh.RejectedStaticBlockIdForQa!=0&&fresh.RejectedStaticBlockBoxesForQa>0,
                "actual built block deliberately rejected through QA-only exception seam");
            await Frames(8);
            Need(!Blocks(fresh).Any(b=>b.GetInstanceId()==fresh.RejectedStaticBlockIdForQa)&&
                !GodotObject.IsInstanceIdValid(fresh.RejectedStaticBlockIdForQa),
                "actual failed constructed block not attached and freed");
            VerifyCache(fresh);
            GD.Print($"STATIC BOX actual failed block rollback boxes={fresh.RejectedStaticBlockBoxesForQa} enabled={enabled}");
            await Retire(fresh);
            string path=ProjectSettings.GlobalizePath($"user://district-static-box-candidate-realm{realm}.json");
            string json=JsonSerializer.Serialize(new{realm,enabled,phases=export,
                rays=rays.Select(r=>new{r.Found,at=V(r.At),normal=V(r.Normal),r.Owner}),
                capsuleRoutes=routes.Select(r=>new{r.Blocked,end=V(r.End),normal=V(r.Normal)})});
            using(var actual=JsonDocument.Parse(json))CompareOriginal(baseline.RootElement,actual.RootElement,enabled);
            File.WriteAllText(path,json);
            GD.Print($"WORLD52 STATIC BOX CANDIDATE PASS realm={realm} enabled={enabled} native exact original geometry/retire/revisit/world independence {rays.Length} rays {routes.Length} capsule routes JSON={path}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}
