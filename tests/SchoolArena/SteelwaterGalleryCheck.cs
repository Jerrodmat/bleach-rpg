using Godot;
using System.IO;
using System.Text.Json;
using System.Security.Cryptography;
namespace Adventure;

public partial class WorldArt
{
    internal readonly record struct SteelwaterBatch(string Kind,Aabb MeshBounds,(Transform3D Pose,Color Tint)[] Rows);
    internal Dictionary<ulong,List<SteelwaterBatch>> SteelwaterBatchesQa{get;}=[];
    partial void SteelwaterSubmittedForQa(MultiMeshInstance3D node,List<(Transform3D Pose,Color Tint)> source)
    {
        if(node.GetParent() is not StaticBody3D block||block.Name.ToString()!="Block_3_-1")return;
        if(!SteelwaterBatchesQa.TryGetValue(block.GetInstanceId(),out var list))
            SteelwaterBatchesQa[block.GetInstanceId()]=list=[];
        list.Add(new(node.Multimesh!.Mesh!.GetClass().ToString(),node.Multimesh.Mesh.GetAabb(),source.ToArray()));
    }
}

public partial class SteelwaterGalleryCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/steelwater-gallery-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Steelwater baseline QA profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();Callable.From(()=>{_=CheckSteelwaterGallery();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckSteelwaterGallery()
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("Steelwater baseline: "+why);}
        static float[] V(Vector3 p)=>[p.X,p.Y,p.Z];
        static float[] C(Color p)=>[p.R,p.G,p.B,p.A];
        static object Pose(Transform3D t)=>new{origin=V(t.Origin),basis=new[]{V(t.Basis.X),V(t.Basis.Y),V(t.Basis.Z)}};
        static object Bounds(Aabb b)=>new{min=V(b.Position),max=V(b.End)};
        var held=new HashSet<Key>();
        void KeyState(Key key,bool pressed){if(pressed?!held.Add(key):!held.Remove(key))return;Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed});}
        void Stop(){foreach(var key in held.ToArray())KeyState(key,false);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Tap(Key key){KeyState(key,true);await Frames(1);KeyState(key,false);await Frames();}
        async Task Click(string label)
        {
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>().Single(n=>
                n.IsVisibleInTree()&&!n.IsQueuedForDeletion()&&!n.Disabled&&n.Text==label);
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames(8);
        }
        StaticBody3D Block()=>world.GetNode<StaticBody3D>("Block_3_-1");
        MeshInstance3D Art()=>Block().GetNode<MeshInstance3D>("ChronicleVista_SteelwaterGantry");
        MeshInstance3D Glow()=>Block().GetNode<MeshInstance3D>("ChronicleVistaGlow_SteelwaterGantry");
        // Proposed future gallery centerline, in exact original art's local
        // coordinates. Only native test queries this volume. No new surface.
        Vector3[] route=[
            new(13.6f,0,16.5f),new(13.6f,.13f,14.5f),new(13.6f,.13f,13.5f),
            new(13.6f,6,1.2f),new(13.6f,6,0),new(12.4f,6,0),
            new(-12.4f,6,0),new(-13.6f,6,0),new(-13.6f,6,-1.2f),
            new(-13.6f,10.4f,-11.3f),new(-13.6f,10.4f,-12.5f),
            new(-12.4f,10.4f,-12.5f),new(12.2f,10.4f,-12.5f)
        ];
        void HideFoes(){foreach(var f in foes){f.Recover();ClearWarning(f);f.Hp=0;f.Respawn=10000;f.A.Root.Hide();}}
        async Task Stage(Vector3 at)
        {
            Stop();Close();ResetFlow();ResetTraversal();ResetReiatsu();focus=null;guard=false;recovery=dodge=ward=dash=0;
            world.Stream(at,Vector3.Zero);body.Position=at+Vector3.Up*.21f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            await Frames(12);Need(body.IsOnFloor()&&Mathf.Abs(body.Position.Y-at.Y)<.06f,"actual grounded staging "+at+" at "+body.Position);
        }
        async Task Walk(Vector3 p,float close=.65f,int frames=1700)
        {
            float start=Flat(p-body.Position).Length();
            for(int i=0;i<frames&&Flat(p-body.Position).Length()>close;i++)
            {
                yaw=Facing(Flat(p-body.Position));KeyState(Key.W,true);await Frames(1);
                Need(body.IsOnFloor()&&!Flying&&!AirWalking,"actual continuous grounded W " + body.Position);
            }
            Stop();await Frames(8);
            Need(Flat(p-body.Position).Length()<close+.6f&&body.IsOnFloor(),"actual W reaches "+p+" at "+body.Position);
            GD.Print($"STEELWATER OLD physical walk {start:F2}m -> {p} reached {body.Position}");
        }
        bool enabled=SteelwaterGalleryArt.Enabled;
        // The original baseline proposal extends to the metal deck edge.
        // The actual added endcap is physical, so its playable capsule
        // centerline stops short. Off retains every original baseline sample.
        Vector3[] WalkableRoute()=>enabled?[..route.Take(route.Length-1),new(11.45f,10.4f,-12.5f)]:route;
        const string GallerySolid="Vista_SteelwaterMaintenanceGallery_Solid_";
        (bool Found,Vector3 At,Vector3 Normal,string Owner,string Shape) Ray(Vector3 from,Vector3 to)
        {
            using var query=PhysicsRayQueryParameters3D.Create(from,to,1,[body.GetRid()]);
            using var hit=GetWorld3D().DirectSpaceState.IntersectRay(query);
            if(hit.Count==0)return default;
            var collision=hit["collider"].AsGodotObject() as CollisionObject3D??throw new InvalidOperationException("native collision body");
            var shape=collision.ShapeOwnerGetOwner(collision.ShapeFindOwner(hit["shape"].AsInt32())) as CollisionShape3D??
                throw new InvalidOperationException("native collision shape");
            string kind=shape.Name.ToString().StartsWith("Vista_",StringComparison.Ordinal)?shape.Name.ToString():shape.Shape!.GetClass().ToString();
            return(true,hit["position"].AsVector3(),hit["normal"].AsVector3(),collision.Name.ToString(),kind);
        }
        var probeList=new List<object>();var blockers=new List<object>();
        int NativeClearance(Transform3D transform)
        {
            probeList.Clear();blockers.Clear();int tests=0;
            using var capsule=new CapsuleShape3D{Radius=.34f,Height=1.86f};
            using var q=new PhysicsShapeQueryParameters3D
            {
                Shape=capsule,CollisionMask=1,CollideWithBodies=true,CollideWithAreas=false,Margin=.002f,Exclude=[body.GetRid()]
            };
            void Probe(Vector3 sample,string label)
            {
                q.Transform=new(Basis.Identity,transform*sample+Vector3.Up*(.93f+.055f));
                // Test floor clearance and entire original 1.86m capsule
                // against actual old native collision, not a fitted proxy.
                var hits=GetWorld3D().DirectSpaceState.IntersectShape(q,16);
                tests++;var names=new List<string>();
                foreach(var hit in hits)
                {
                    var obj=hit["collider"].AsGodotObject() as CollisionObject3D;
                    if(obj==null)throw new InvalidOperationException("native clearance collider");
                    var s=obj.ShapeOwnerGetOwner(obj.ShapeFindOwner(hit["shape"].AsInt32())) as CollisionShape3D;
                    names.Add(obj.Name+"/"+s?.Name);
                }
                var row=new{label,local=V(sample),world=V(transform*sample),hits=names};
                probeList.Add(row);if(names.Count>0)blockers.Add(row);
            }
            var walkable=WalkableRoute();
            for(int i=1;i<walkable.Length;i++)
            {
                var a=walkable[i-1];var b=walkable[i];var d=b-a;
                var lateral=new Vector3(-d.Z,0,d.X).Normalized();
                int steps=Mathf.CeilToInt(d.Length()/.22f);
                for(int n=0;n<=steps;n++)
                    foreach(float edge in new[]{-.68f,0,.68f})
                        Probe(a.Lerp(b,n/(float)steps)+lateral*edge,"future-route/"+i);
            }
            // Extra corner disks prove the shoulders can rotate through the
            // future landings, not just sample narrow artificial center lines.
            foreach(int index in new[]{4,7,10})
                for(int n=0;n<16;n++)
                    Probe(route[index]+new Vector3(Mathf.Cos(n*Mathf.Tau/16),0,Mathf.Sin(n*Mathf.Tau/16))*.72f,"future-turn/"+index);
            Need(tests>1000,"dense actual capsule clearance sample count");
            GD.Print($"STEELWATER old native planned volume: {tests} capsule samples, blockers={blockers.Count}; baseline export records any obstruction.");
            return tests;
        }
        var fixedSites=new List<object>();var overlaps=new List<object>();
        void Fixed(Transform3D inverse,string label,Vector3 at,float radius=0)
        {
            var p=inverse*at;
            // Expanded one capsule/interaction buffer around the gallery's
            // exact broad footprint (front entry extends beyond old base).
            bool inside=Mathf.Abs(p.X)<=16.2f+radius&&p.Z>=-15.3f-radius&&p.Z<=18.1f+radius;
            var row=new{label,point=V(at),local=V(p),radius,inside};
            fixedSites.Add(row);if(inside)overlaps.Add(row);
        }
        void SurveyInteractions(Transform3D pose)
        {
            fixedSites.Clear();overlaps.Clear();var inv=pose.AffineInverse();
            foreach(var site in SpiritChronicle.For(0))for(int i=0;i<3;i++)
            {var p=site.Point(i);Fixed(inv,$"Chronicle/{site.Id}/{i}",new(p.X,p.Y,p.Z),3.6f);}
            foreach(var post in Settlement.All.Where(p=>p.Realm==0))Fixed(inv,"Settlement/"+post.Name,new(post.X,0,post.Z),3.6f);
            foreach(var s in new[]{District.Haven,District.Station,District.Danger})Fixed(inv,"District life/"+s.Name,new(s.X,0,s.Z),s.Radius);
            foreach(var p in Course)Fixed(inv,"Original movement course",p,3.6f);
            foreach(var f in foes){Fixed(inv,"Native encounter home/"+f.WorldId,f.Home,12);Fixed(inv,"Native encounter actor/"+f.WorldId,f.A.Pos,12);}
            foreach(var p in eventSites)Fixed(inv,"Native event beacon",p,3.6f);
            foreach(var p in BusPoints)Fixed(inv,"Native bus route",p,3.6f);
            foreach(var p in StampSites)Fixed(inv,"Native stamp rally/"+p.Name,p.Point,3.6f);
            foreach(var (label,point) in new[]{("Mentor",mentorPos),("Gate",gatePos),("Raid",RaidSite),("West watch",westPost),
                ("Haru",HaruSite),("Last shadow",LastShadow),("Courier",courierPos),("Board",boardPos),
                ("Memory",memoryPos),("Clue",CluePos),("Invasion",breachSite),("School chime",SchoolChime),
                ("Shop counter",ShopCounter),("River lookout",RiverLookout)})
                Fixed(inv,label,point,3.6f);
            for(int tier=Contracts.First;tier<=Contracts.Last;tier+=2)
                for(int step=0;step<3;step++)foreach(bool detour in new[]{false,true})
                    Fixed(inv,$"Contract {tier}/{step}/{detour}",ContractSite(tier,step,detour),12);
            // Use the actual live world actors as a second independent check;
            // trails, props, and transient actors are not inferred from lore.
            int actors=0;
            foreach(var n in worldActors.FindChildren("*","Node3D",true,false).OfType<Node3D>())
            {
                var p=inv*n.GlobalPosition;
                if(Mathf.Abs(p.X)<=15.25f&&p.Z>=-14&&p.Z<=16.5f)
                    overlaps.Add(new{label="live world node/"+n.Name,point=V(n.GlobalPosition),local=V(p)});
                actors++;
            }
            Need(fixedSites.Count>250&&actors>30,"populated native world and full contract coverage");
            GD.Print($"STEELWATER native interactions {fixedSites.Count} source anchors, {actors} live actor descendants, overlapping={overlaps.Count}");
        }
        object ReadMesh(MeshInstance3D node,string role)
        {
            var mat=node.MaterialOverride as BaseMaterial3D;
            var surfaces=new List<object>();
            for(int i=0;i<node.Mesh!.GetSurfaceCount();i++)
            {
                using var a=node.Mesh.SurfaceGetArrays(i);
                var n=a[(int)Mesh.ArrayType.Normal];var c=a[(int)Mesh.ArrayType.Color];var idx=a[(int)Mesh.ArrayType.Index];
                surfaces.Add(new{vertices=a[(int)Mesh.ArrayType.Vertex].AsVector3Array().Select(V).ToArray(),
                    normals=n.VariantType==Variant.Type.PackedVector3Array?n.AsVector3Array().Select(V).ToArray():Array.Empty<float[]>(),
                    colors=c.VariantType==Variant.Type.PackedColorArray?c.AsColorArray().Select(C).ToArray():Array.Empty<float[]>(),
                    indices=idx.VariantType==Variant.Type.PackedInt32Array?idx.AsInt32Array():Array.Empty<int>()});
            }
            return new{name=node.Name.ToString(),role,world=Pose(node.GlobalTransform),
                material=new{kind=node.MaterialOverride?.GetClass().ToString()??"none",vertexColorSrgb=mat?.VertexColorIsSrgb??false,
                    vertexColorAlbedo=mat?.VertexColorUseAsAlbedo??false,unshaded=mat?.ShadingMode==BaseMaterial3D.ShadingModeEnum.Unshaded,
                    roughness=mat?.Roughness??.88f,tint=C(mat?.AlbedoColor??Colors.White)},surfaces};
        }
        object ShapeData(Shape3D? shape)=>shape switch{
            BoxShape3D b=>new{kind="box",size=V(b.Size)},
            CylinderShape3D c=>new{kind="cylinder",radius=c.Radius,height=c.Height},
            SphereShape3D s=>new{kind="sphere",radius=s.Radius},
            ConvexPolygonShape3D h=>new{kind="convex",points=h.Points.Select(V).ToArray()},
            ConcavePolygonShape3D c=>new{kind="concave",faces=c.GetFaces().Select(V).ToArray()},
            _=>throw new InvalidOperationException("unrecognized native collision type "+shape?.GetClass())
        };
        (string Json,int NativeSolids,int Instances,int OldTriangles) Capture()
        {
            var block=Block();var art=Art();var glow=Glow();var transform=art.GlobalTransform;
            Need(transform.Origin.DistanceTo(new(419,0,-93))<.002f&&art.Transform==glow.Transform,
                "actual reserved Steelwater lot and shared old glow transform");
            Need(art.Mesh is ArrayMesh&&glow.Mesh is ArrayMesh&&art.Mesh.GetSurfaceCount()==1&&glow.Mesh.GetSurfaceCount()==1,
                "actual authored landmark batches");
            var oldCollision=block.GetChildren().OfType<CollisionShape3D>()
                .Where(c=>!c.Name.ToString().StartsWith(GallerySolid,StringComparison.Ordinal)).ToArray();
            Need(oldCollision.Length==51,"exact existing 51 native cell colliders");
            var gantry=oldCollision.Where(c=>c.Name.ToString().StartsWith("Vista_SteelwaterGantry_Solid_",StringComparison.Ordinal)).ToArray();
            Need(gantry.Length==27&&gantry.All(c=>!c.Disabled),"native exact named old gantry hulls");
            var rows=oldCollision.Select(c=>new{name=c.Name.ToString().StartsWith("Vista_",StringComparison.Ordinal)?c.Name.ToString():"other",
                pose=Pose(c.GlobalTransform),data=ShapeData(c.Shape),enabled=!c.Disabled}).ToArray();
            Need(world.SteelwaterBatchesQa.TryGetValue(block.GetInstanceId(),out var setterRows),"actual streamed instance submissions");
            var m=block.GetChildren().OfType<MultiMeshInstance3D>().Where(n=>n.Multimesh!=null).ToArray();
            // Other original batched detail/tree meshes may be separate from
            // Flush. Captured submission counts still must match a subset.
            int instances=setterRows!.Sum(b=>b.Rows.Length);
            Need(instances==1281&&m.Sum(n=>n.Multimesh!.InstanceCount)>=instances,"native actual authored instance count");
            var batches=setterRows.Select(b=>new{kind=b.Kind,meshBounds=Bounds(b.MeshBounds),rows=b.Rows.Select(r=>new{pose=Pose(r.Pose),linearColor=C(r.Tint)})}).ToArray();
            using var arrays=art.Mesh!.SurfaceGetArrays(0);var v=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            // Native original opaque mast ends at y37; the separate luminous
            // tip spans y37.01..37.79. Neither mesh may stand in for the other.
            Need(v.Length==1944&&v.All(p=>p.IsFinite())&&Mathf.Abs(v.Max(p=>p.Y)-37f)<.001f,
                "actual substantial existing gantry silhouette");
            using var glowArrays=glow.Mesh!.SurfaceGetArrays(0);var lv=glowArrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            Need(lv.Length==36&&lv.All(p=>p.IsFinite())&&Mathf.Abs(lv.Min(p=>p.Y)-37.01f)<.001f&&
                Mathf.Abs(lv.Max(p=>p.Y)-37.79f)<.001f,"actual original mast glow silhouette");
            var meshes=new[]{ReadMesh(art,"landmark"),ReadMesh(glow,"luminous")};
            // Stable native geometry footprint and authored setter rows only;
            // no serialized auto-generated names/instance handles.
            string json=JsonSerializer.Serialize(new{
                schema="bleach-steelwater-native-v1",realm=0,id="SteelwaterGantry",site=V(new(384,0,-128)),
                pose=Pose(transform),meshes,shapes=rows,batches,
                limitations="Actual native CPU arrays/collision + original setter submissions, not shader pixels/GPU readback."
            });
            return(json,gantry.Length,instances,v.Length/3);
        }
        var rays=new List<object>();
        void GroundRay(string role,Vector3 local,Vector3 worldPoint,float expected)
        {
            // Old base remains physically below the new ramp. Start below its
            // underside for this exact retained-floor ray, never skip the shape.
            float above=enabled&&role=="old base entrance" ? .075f : 2f;
            var h=Ray(worldPoint+Vector3.Up*above,worldPoint-Vector3.Up*2);
            Need(h.Found&&Mathf.Abs(h.At.Y-expected)<.055f,"actual old surface "+role+" expected "+expected+" got "+h.At);
            rays.Add(new{role,local=V(local),point=V(h.At),normal=V(h.Normal),owner=h.Owner,shape=h.Shape});
        }
        void BaselineRays(Transform3D pose)
        {
            rays.Clear();
            for(int i=-12;i<=12;i+=2)GroundRay("old plinth under future gallery",new(i,.92f,0),pose*new Vector3(i,.92f,0),.92f);
            foreach(float z in new[]{11f,13f,14f})GroundRay("old base entrance",new(13.6f,.13f,z),pose*new Vector3(13.6f,.13f,z),.13f);
            GroundRay("original outside toe",new(13.6f,0,16.5f),pose*new Vector3(13.6f,0,16.5f),0);
            for(int n=-32;n<=32;n+=2)
            {
                GroundRay("unchanged north-south arterial",Vector3.Zero,new(384,0,-128+n),0);
                GroundRay("unchanged east-west arterial",Vector3.Zero,new(384+n,0,-128),0);
            }
            var crown=pose*new Vector3(2.5f,32.25f,-7.5f);GroundRay("original gantry crown",new(2.5f,32.25f,-7.5f),crown,32.25f);
            Need(rays.Count==84,"actual expected old road/landmark rays");
        }
        string NewCapture()
        {
            var block=Block();
            var shapes=block.GetChildren().OfType<CollisionShape3D>()
                .Where(c=>c.Name.ToString().StartsWith(GallerySolid,StringComparison.Ordinal)).ToArray();
            var meshes=block.GetChildren().OfType<MeshInstance3D>()
                .Where(c=>c.Name.ToString().Contains("SteelwaterMaintenanceGallery",StringComparison.Ordinal)).ToArray();
            if(!enabled){Need(shapes.Length==0&&meshes.Length==0,"off: no added gallery render or physics");return "{}";}
            Need(shapes.Length==23&&shapes.All(c=>!c.Disabled),"on: exact eight deck and fifteen rail shapes");
            Need(meshes.Length==2&&meshes.All(m=>m.Mesh is ArrayMesh&&m.Mesh.GetSurfaceCount()==1&&m.Transform==Art().Transform),
                "on: only two additional owned batches at exact original pose");
            int verts=meshes.Sum(m=>m.Mesh!.GetAabb().Size.IsFinite()?MeshVertexCount(m):0);
            Need(verts>12000&&verts<72000,"new authored detailed bounded gallery triangles");
            GD.Print($"STEELWATER native gallery two extra batches, {verts/3} triangles, {shapes.Length} physical shapes");
            return JsonSerializer.Serialize(new{meshes=meshes.Select(m=>ReadMesh(m,m.Name.ToString().Contains("Glow")?"luminous":"gallery")).ToArray(),
                shapes=shapes.Select(s=>new{name=s.Name.ToString(),pose=Pose(s.GlobalTransform),data=ShapeData(s.Shape)}).ToArray()});
        }
        int MeshVertexCount(MeshInstance3D m)
        {using var a=m.Mesh!.SurfaceGetArrays(0);return a[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length;}
        var galleryRays=new List<object>();
        void GalleryRays(Transform3D transform)
        {
            galleryRays.Clear();if(!enabled)return;
            float maxSlope=0,maxError=0;int misses=0,pairedSeams=0;
            var walkable=WalkableRoute();
            // Exact authored joints only: toe/street, toe/base, base/ramp,
            // three ramp/landing seams and two bridge/landing spans. Interior
            // rays and the landing middle/corner samples must always hit.
            int[] joints=[0,1,2,3,5,6,8,9,11];
            bool FloorProbe(Vector3 point,bool exactSeam=false)
            {
                var w=transform*point;var h=Ray(w+Vector3.Up*1.25f,w-Vector3.Up*.55f);
                if(!h.Found&&exactSeam)
                {
                    misses++;galleryRays.Add(new{local=V(point),exactSeamMiss=true});return false;
                }
                Need(h.Found&&Mathf.Abs(h.At.Y-w.Y)<.025f,"actual precise continuous walking surface at "+point+" => "+h.At);
                maxError=Mathf.Max(maxError,Mathf.Abs(h.At.Y-w.Y));
                float angle=Mathf.RadToDeg(Mathf.Acos(Mathf.Clamp(h.Normal.Y,-1,1)));
                maxSlope=Mathf.Max(angle,maxSlope);
                Need(angle<26.1f,"actual native floor slope <=26 degrees");
                galleryRays.Add(new{local=V(point),actual=V(h.At),normal=V(h.Normal),shape=h.Shape});
                return true;
            }
            for(int k=1;k<walkable.Length;k++)
            {
                Vector3 a=walkable[k-1],b=walkable[k],d=b-a;
                var side=new Vector3(-d.Z,0,d.X).Normalized();
                var forward=new Vector3(d.X,0,d.Z).Normalized();
                int n=Mathf.CeilToInt(d.Length()/.28f);
                for(int i=0;i<=n;i++)foreach(float offset in new[]{-.68f,0,.68f})
                {
                    var p=a.Lerp(b,i/(float)n)+side*offset;
                    bool seam=i==0&&joints.Contains(k-1)||i==n&&joints.Contains(k);
                    bool hit=FloorProbe(p,seam);
                    if(seam)
                    {
                        // Independently require native support within 2mm on
                        // BOTH sides of the exact boundary, even if the exact
                        // zero-area ray hit. A substantive gap fails. No skipped
                        // interior sample and no tolerance for a wrong height.
                        Need(FloorProbe(p-forward*.002f)&&FloorProbe(p+forward*.002f),
                            "actual two-sided millimetre-scale native seam support");
                        pairedSeams++;
                        if(!hit)GD.Print($"STEELWATER actual exact seam ray precision at {p}; both +/-2mm rays hit.");
                    }
                }
            }
            Need(pairedSeams>=45,"actual dense paired native seam rays");
            int rails=0;
            foreach(var (a,b) in new[]{(route[2],route[3]),(route[5],route[6]),(route[8],route[9]),(route[11],route[12])})
            {
                var d=b-a;var side=new Vector3(-d.Z,0,d.X).Normalized();
                foreach(float t in new[]{.16f,.5f,.84f})foreach(int sign in new[]{-1,1})
                {
                    var p=a.Lerp(b,t)+Vector3.Up*.6f;
                    var h=Ray(transform*p,transform*(p+side*sign*1.65f));
                    Need(h.Found&&h.Shape.StartsWith(GallerySolid,StringComparison.Ordinal)&&
                        Mathf.Abs((transform.AffineInverse()*h.At-p).Length()-1.1f)<.035f,
                        "actual continuous native rail side protection "+p);
                    rails++;galleryRays.Add(new{rail=true,local=V(p),actual=V(h.At),shape=h.Shape});
                }
            }
            // The terminal cap is a barrier, NOT a walking-surface sample.
            var cap=Ray(transform*new Vector3(11.45f,11,-12.5f),transform*new Vector3(12.6f,11,-12.5f));
            Need(cap.Found&&cap.Shape.StartsWith(GallerySolid,StringComparison.Ordinal)&&
                Mathf.Abs((transform.AffineInverse()*cap.At).X-12.10f)<.035f,"actual native terminal cap protection");
            galleryRays.Add(new{cap=true,actual=V(cap.At),shape=cap.Shape});
            Need(galleryRays.Count>900&&rails==24,"dense walking surface and paired native rails");
            GD.Print($"STEELWATER native {galleryRays.Count} deck/rail rays; max height error {maxError:F6}m, max slope {maxSlope:F3} degrees; 24 side protection rays + terminal cap; {pairedSeams} paired +/-2mm seam probes, exact precision misses={misses}.");
        }
        async Task GalleryWalk(Transform3D transform)
        {
            if(!enabled)return;
            var inverse=transform.AffineInverse();
            await Stage(transform*new Vector3(13.6f,0,17.8f));
            var path=WalkableRoute();
            int frames=0;float distance=0,peak=0;
            async Task Reach(Vector3 p,bool requireHeight=true)
            {
                var target=transform*p;
                for(int i=0;i<650&&Flat(target-body.Position).Length()>.20f;i++)
                {
                    var before=body.Position;yaw=Facing(Flat(target-body.Position));KeyState(Key.W,true);
                    await Frames(1);frames++;distance+=body.Position.DistanceTo(before);
                    peak=Mathf.Max(peak,body.Position.Y);
                    Need(body.IsOnFloor()&&!Flying&&!AirWalking&&body.Position.Y>-.04f,
                        "actual continuously grounded gallery walk "+inverse*body.Position+" toward "+p);
                }
                Stop();await Frames(8);
                Need(Flat(target-body.Position).Length()<.52f&&body.IsOnFloor()&&
                    (!requireHeight||Mathf.Abs(body.Position.Y-p.Y)<.17f),
                    "actual native gallery waypoint reached "+p+" at "+inverse*body.Position);
            }
            foreach(var p in path)
            {
                if(p==route[6])
                {
                    await Reach(new(0,6,0)); // same real front bridge, no reposition.
                    // Walk straight toward the real front rail and keep W
                    // held. A decorative-only rail would allow a fall here.
                    var sideTarget=transform*new Vector3(0,6,2);
                    yaw=Facing(Flat(sideTarget-body.Position));KeyState(Key.W,true);
                    for(int i=0;i<100;i++)
                    {
                        await Frames(1);
                        Need(body.IsOnFloor()&&!Flying&&!AirWalking,"physical front rail prevents falling");
                    }
                    Stop();await Frames(8);
                    var stopped=inverse*body.Position;
                    Need(stopped.Z>.50f&&stopped.Z<.86f&&Mathf.Abs(stopped.Y-6)<.04f,
                        "player capsule actually hits native front rail "+stopped);
                    await Reach(new(0,6,0));
                }
                await Reach(p);
            }
            Need(Mathf.Abs(body.Position.Y-10.4f)<.04f&&peak>=10.39f,
                "actual maintained upper gallery summit after ground-only ascent");
            // Actual endcap must stop a full player capsule at the elevated
            // terminal, rather than merely passing a horizontal ray.
            var end=transform*new Vector3(12.8f,10.4f,-12.5f);
            yaw=Facing(Flat(end-body.Position));KeyState(Key.W,true);
            for(int i=0;i<100;i++)
            {await Frames(1);Need(body.IsOnFloor()&&!Flying&&!AirWalking,"actual elevated endcap prevents falling");}
            Stop();await Frames(8);
            var capStop=inverse*body.Position;
            Need(capStop.X>11.55f&&capStop.X<11.86f&&Mathf.Abs(capStop.Y-10.4f)<.045f,
                "actual terminal cap stops native player capsule "+capStop);
            await Reach(path[^1]);
            GD.Print($"STEELWATER actual terminal cap player stop at {capStop}");
            GD.Print($"STEELWATER actual gallery ground ascent {distance:F2}m, peak {peak:F3}m, zero airborne, rail retained in live capsule movement.");
            // Flight takeoff/landing on the actual new upper gallery; original
            // crown remains separately proved by old native floor ray.
            Vector3 summit=body.Position;float flightPeak=summit.Y;
            await Tap(Key.F);Need(Flying,"actual summit F takeoff");
            KeyState(Key.Space,true);
            for(int i=0;i<105;i++){await Frames(1);flightPeak=Mathf.Max(flightPeak,body.Position.Y);}
            KeyState(Key.Space,false);Need(flightPeak>summit.Y+3.5f,"actual vertical ascent above gallery");
            KeyState(Key.Ctrl,true);
            for(int i=0;i<360&&Flying;i++)await Frames(1);
            Stop();await Frames(10);
            Need(body.IsOnFloor()&&!Flying&&Mathf.Abs(body.Position.Y-10.4f)<.045f&&
                Flat(body.Position-summit).Length()<.50f,"actual controlled landing on original upper gallery deck");
            GD.Print($"STEELWATER actual upper deck F/Space/Ctrl peak {flightPeak:F3}m touchdown {body.Position.Y:F3}m");
            distance=0;frames=0;
            foreach(var p in path.Reverse().Skip(1))await Reach(p);
            await Reach(new(13.6f,0,17.8f));
            Need(Mathf.Abs(body.Position.Y)<.045f&&body.IsOnFloor(),"actual complete ground-only descent to original street");
            GD.Print($"STEELWATER actual gallery ground descent {distance:F2}m, zero airborne, no position injection between endpoints.");
        }
        async Task OriginalUnderpass(Transform3D pose)
        {
            // Fully mounted native old plinth; only place at one end of
            // scene to avoid unrelated approach blockers. Continuous actual
            // unmodified floor physics and player W follow on original route.
            await Stage(pose*new Vector3(-10,.92f,0));await Walk(pose*new Vector3(10,.92f,0),.65f);
            Need(Mathf.Abs(body.Position.Y-.92f)<.05f,"actual original under-gallery physical route height");
            await Walk(pose*new Vector3(-10,.92f,0),.65f);
            GD.Print("STEELWATER native original 20m plinth aisle both directions, entirely grounded.");
        }
        string stage="initialize";
        try
        {
            string seed=ProjectSettings.GlobalizePath("user://steelwater-seed.json");
            File.WriteAllText(seed,"""{"Route":1,"Awakened":true,"Level":20,"Training":3,"OriginStep":3,"Pages":2,"Realm":0,"Cleared":0,"Examined":[true,false,false],"Coins":50,"Xp":37}""");
            var next=Journey.Load(seed);Need(next.ChronicleOpen&&next.Realm==0&&next.ChronicleTotal==0,"legal original Karakura state");
            var look=Wardrobe.Starter(1);look.Name="Steelwater QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("isolated character slot");
            EnterJourney(slot,next,look);await Frames(12);Close();
            var site=SpiritChronicle.All[1];var anchor=ChroniclePoint(site,0);
            Need(site.Name=="The silent workshop"&&site.Correct==1&&anchor==new Vector3(384,0,-128)&&
                ChroniclePoint(site,1)==new Vector3(384,0,-106)&&ChroniclePoint(site,2)==new Vector3(384,0,-150),"exact original three ground story points");
            await Stage(anchor+Vector3.Back*8);
            var pose=Art().GlobalTransform;
            stage="capture old world and proposed future capsule volume";
            SurveyInteractions(pose);var baseline=Capture();BaselineRays(pose);
            var gallery=NewCapture();GalleryRays(pose);
            int samples=NativeClearance(pose);
            string path=ProjectSettings.GlobalizePath("user://steelwater-native-gallery.json");
            string digest=Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(baseline.Json)));
            Need(digest=="E921B7D433F1FCDB374E1B1E7DB01CE0D2C4909E56B52A2FCF3CE691CC8C0461",
                "actual exact original native capture unchanged against validated v110, got "+digest);
            using(var doc=JsonDocument.Parse(baseline.Json))
            using(var added=JsonDocument.Parse(gallery))
                File.WriteAllText(path,JsonSerializer.Serialize(new{capture=doc.RootElement,gallery=added.RootElement,enabled,
                    proposal=route.Select(V).ToArray(),walkableRoute=WalkableRoute().Select(V).ToArray(),
                    nativeClearanceProbes=probeList,blockers,fixedSites,overlaps,rays,galleryRays,sha256=digest}));
            GD.Print($"STEELWATER NATIVE BASELINE export {path}, SHA {digest}, solids={baseline.NativeSolids}, primitives={baseline.Instances}, tris={baseline.OldTriangles}");
            Need(blockers.Count==0&&overlaps.Count==0,"proposed route blocked or overlaps existing named encounter; inspect exact exported data, no terrain edits");
            HideFoes();
            stage="actual gallery grounded round trip and flight";await GalleryWalk(pose);
            stage="original physical plinth under future gallery";
            await OriginalUnderpass(pose);
            stage="original arterial pass both directions";
            await Stage(new(352,0,-128));await Walk(new(416,0,-128));
            Need(Mathf.Abs(body.Position.Y)<.05f,"actual original road flat");
            await Walk(new(352,0,-128));Need(Mathf.Abs(body.Position.Y)<.05f,"actual return road flat");
            stage="stream away and rebuild";
            var first=Art();await Stage(new(-896,0,896));await Frames(6);
            Need(!GodotObject.IsInstanceValid(first),"old actual streamed owner retired");
            await Stage(anchor+Vector3.Back*8);await Frames(6);
            var second=Capture();Need(second.Json==baseline.Json,"deterministic original geometry, every shape and native submission rebuilt");
            Need(NewCapture()==gallery,"deterministic added gallery arrays and hulls on actual stream revisit");
            GalleryRays(Art().GlobalTransform);
            Need(NativeClearance(Art().GlobalTransform)==samples&&blockers.Count==0,"native replay exact proposed clear volume");
            stage="original Silent Workshop story";
            await Stage(anchor+Vector3.Back*8);
            int coins=j.Coins,xp=j.Xp,level=j.Level,kills=j.Kills,cleared=j.Cleared;
            await Walk(anchor);Need(NearChronicle()?.Id==1&&ChroniclePrompt().StartsWith("E Investigate"),"actual existing discovery prompt");
            await Tap(Key.E);await Click("Follow the trace");
            Need(j.ChronicleStage(1)==1&&!j.ChroniclePathOpen(1)&&townPin?.Point==ChroniclePoint(site,1),"actual original trace pin");
            await Walk(ChroniclePoint(site,1));KeyState(Key.Q,true);await Frames(10);KeyState(Key.Q,false);await Frames(8);
            Need(j.ChronicleStage(1)==1&&chronicleScan==-1,"actual short held Q grants nothing");
            KeyState(Key.Q,true);for(int i=0;i<100&&j.ChronicleStage(1)!=2;i++)await Frames(1);KeyState(Key.Q,false);await Frames();
            Need(j.ChronicleStage(1)==2&&townPin?.Point==ChroniclePoint(site,2),"actual complete held Q and final pin");
            await Walk(ChroniclePoint(site,2));await Tap(Key.E);await Click(site.Choices[0]);
            Need(j.ChronicleStage(1)==2&&j.Coins==coins&&j.Xp==xp&&!j.ChroniclePathOpen(1),"actual wrong answer no credit");
            await Click(site.Choices[1]);Need(j.ChronicleStage(1)==3&&j.ChroniclePathOpen(1)&&j.Coins==coins+8&&j.Xp==xp+18&&
                j.Level==level&&j.Kills==kills&&j.Cleared==cleared&&townPin==null,"old one-time story reward and original progression");
            await Click("Return to field");
            Need(ChronicleRefuge(body.Position)&&FieldAtPlayer().Healing==8&&FieldAtPlayer().Regen==2,"actual original healed refuge");
            await Tap(Key.E);await Click("Return to field");
            var saved=ExistingCharacters().Single(s=>s.Path==slot);
            Need(j.Coins==coins+8&&j.Xp==xp+18&&saved.Journey.ChronicleStage(1)==3&&saved.Journey.Coins==coins+8,
                "actual old durable memory and no repeat reward");
            Stop();SetPhysicsProcess(false);
            GD.Print($"WORLD44 STEELWATER GALLERY {(enabled?"ON":"OFF")} PASS: {baseline.NativeSolids} original landmark hulls, {baseline.Instances} authored instance submissions, {baseline.OldTriangles} actual landmark tris, {samples} native walkable-volume probes twice, {rays.Count} rays, original grounded plinth paths, source/actors clear, deterministic retire/rebuild, original Silent Workshop E/Q/E and save; optional gallery material native tests, no GPU claim.");
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var p in audio.GetChildren().OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}
            audio.QueueFree();await Frames(6);GetTree().Quit();
        }
        catch(Exception e){GD.PushError("STEELWATER FAILED "+stage+": "+e);GetTree().Quit(1);}
        finally{Stop();}
    }
}
