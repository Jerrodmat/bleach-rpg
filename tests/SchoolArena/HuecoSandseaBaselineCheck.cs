using Godot;
using System.IO;
using System.Text.Json;
using System.Security.Cryptography;
namespace Adventure;

public partial class WorldArt
{
    internal readonly record struct SandseaProp(int Kind,Vector3 Root,float Value,int SeedOrCount);
    internal Dictionary<Vector2I,List<SandseaProp>> SandseaPropsQa{get;}=[];
    internal Dictionary<Vector2I,(Transform3D Pose,Color Tint)[][]> SandseaPrimitivesQa{get;}=[];
    static bool SandseaCellForQa(Vector2I p)=>p.X is 5 or 6&&p.Y is 3 or 4;
    partial void SandseaBeginForQa(Vector2I key){if(SandseaCellForQa(key))SandseaPropsQa[key]=[];}
    partial void SandseaPropForQa(Vector2I key,int kind,Vector3 root,float value,int seedOrCount)
    {if(SandseaCellForQa(key))SandseaPropsQa[key].Add(new(kind,root,value,seedOrCount));}
    partial void SandseaBatchForQa(Vector2I key,List<(Transform3D Pose,Color Tint)>[] groups)
    {if(SandseaCellForQa(key))SandseaPrimitivesQa[key]=groups.Select(g=>g.ToArray()).ToArray();}
}

public partial class HuecoSandseaBaselineCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/hueco-sandsea-baseline-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Hueco sandsea baseline profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();Callable.From(()=>{_=CheckHuecoSandseaBaseline();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckHuecoSandseaBaseline()
    {
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException("Hueco sandsea baseline: "+why);}
        static float[] V(Vector3 v)=>[v.X,v.Y,v.Z];
        static float[] C(Color v)=>[v.R,v.G,v.B,v.A];
        static object Pose(Transform3D t)=>new{origin=V(t.Origin),basis=new[]{V(t.Basis.X),V(t.Basis.Y),V(t.Basis.Z)}};
        static object Bounds(Aabb a)=>new{min=V(a.Position),max=V(a.End)};
        static bool Outside(Vector3 p,float clearance=0)=>p.X<576-clearance||p.X>832+clearance||p.Z<320-clearance||p.Z>576+clearance;
        static bool Overlap(Aabb a)=>a.End.X>=576&&a.Position.X<=832&&a.End.Z>=320&&a.Position.Z<=576;
        static Aabb Fit(IEnumerable<Vector3> pts)
        {
            var v=pts.ToArray();Need(v.Length>0,"native geometry array");var a=v[0];var b=v[0];
            foreach(var p in v){a=new(Mathf.Min(a.X,p.X),Mathf.Min(a.Y,p.Y),Mathf.Min(a.Z,p.Z));b=new(Mathf.Max(b.X,p.X),Mathf.Max(b.Y,p.Y),Mathf.Max(b.Z,p.Z));}
            return new(a,b-a);
        }
        static Aabb WorldBounds(Aabb a,Transform3D pose)=>Fit(from x in new[]{a.Position.X,a.End.X}
            from y in new[]{a.Position.Y,a.End.Y} from z in new[]{a.Position.Z,a.End.Z} select pose*new Vector3(x,y,z));
        bool raised=WorldArt.HuecoSandseaTerrainRequested;
        Vector2I[] keys=[new(5,3),new(5,4),new(6,3),new(6,4)];
        StaticBody3D Cell(Vector2I key)=>world.GetNode<StaticBody3D>($"Block_{key.X}_{key.Y}");
        StaticBody3D Core()=>world.GetNode<StaticBody3D>("Architecture");
        var held=new HashSet<Key>();
        void KeyState(Key key,bool pressed){if(pressed?!held.Add(key):!held.Remove(key))return;Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed});}
        void StopKeys(){foreach(var key in held.ToArray())KeyState(key,false);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        void HideFoes(){foreach(var f in foes){f.Recover();ClearWarning(f);f.Hp=0;f.Respawn=10000;f.A.Root.Hide();}}
        async Task Place(Vector3 at)
        {
            StopKeys();Close();ResetFlow();ResetTraversal();ResetReiatsu();focus=null;guard=false;recovery=dodge=ward=dash=0;HideFoes();
            world.Stream(at,Vector3.Zero);body.Position=at+Vector3.Up*.22f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();await Frames(12);
            Need(body.IsOnFloor()&&Mathf.Abs(body.Position.Y-at.Y)<.05f,"actual nav-only starting placement on original flat floor "+at);
        }
        var fixedSites=new List<object>();
        void Fixed(string label,Vector3 p,float clearance=20)
        {
            Need(Outside(p,clearance),"authored interaction/encounter overlaps candidate area: "+label+" at "+p);
            fixedSites.Add(new{label,position=V(p),clearance});
        }
        void SurveyInteractions()
        {
            fixedSites.Clear();
            foreach(var site in SpiritChronicle.For(2))for(int k=0;k<3;k++)
            {var p=site.Point(k);Fixed($"Chronicle/{site.Id}/{k}",new(p.X,p.Y,p.Z));}
            foreach(var visit in RealmVisits.For(2))Fixed("Realm visit/"+visit.Name,visit.Point);
            foreach(var post in Settlement.All.Where(p=>p.Realm==2))Fixed("Settlement/"+post.Name,new(post.X,0,post.Z));
            var d=DistrictLife.All[2];foreach(var site in new[]{d.Haven,d.Station,d.Danger})Fixed("District life/"+site.Name,new(site.X,0,site.Z),site.Radius+20);
            foreach(var p in Course)Fixed("Original movement course",p);
            foreach(var f in foes){Fixed("Native encounter home/"+f.WorldId,f.Home,35);Fixed("Native encounter actor/"+f.WorldId,f.A.Pos,35);}
            foreach(var p in eventSites)Fixed("Native event beacon",p);
            foreach(var (label,point) in new[]{("Mentor",mentorPos),("Gate",gatePos),("Raid",RaidSite),("West watch",westPost),
                ("Haru",HaruSite),("Moon trail",MoonTrail.Point),("Last shadow",LastShadow),("Courier",courierPos),
                ("Board",boardPos),("Memory",memoryPos),("Clue",CluePos),("Invasion",breachSite)})Fixed(label,point,35);
            for(int tier=Contracts.First;tier<=Contracts.Last;tier+=2)
                for(int step=0;step<3;step++)foreach(bool detour in new[]{false,true})Fixed($"Contract {tier}/{step}/{detour}",ContractSite(tier,step,detour),40);
            int nodes=0;
            foreach(var n in worldActors.FindChildren("*","Node3D",true,false).OfType<Node3D>())
            {Need(Outside(n.GlobalPosition),"actual spawned world actor node overlaps region "+n.Name+" "+n.GlobalPosition);nodes++;}
            Need(nodes>30&&fixedSites.Count>250,"actual populated world and fixed interaction survey");
            GD.Print($"HUECO SANDSEA no overlap: {fixedSites.Count} actual source locations incl all 47 contract tiers/direct/detour, {nodes} live world actor nodes, all real encounter homes/actors outside region.");
        }
        (bool Found,Vector3 At,Vector3 Normal,string Owner,string Shape) Ray(Vector3 from,Vector3 to)
        {
            using var q=PhysicsRayQueryParameters3D.Create(from,to,1,[body.GetRid()]);using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
            if(hit.Count==0)return default;
            var o=hit["collider"].AsGodotObject() as StaticBody3D??throw new InvalidOperationException("actual static collision owner");
            var s=o.ShapeOwnerGetOwner(o.ShapeFindOwner(hit["shape"].AsInt32())) as CollisionShape3D??throw new InvalidOperationException("actual native shape owner");
            return(true,hit["position"].AsVector3(),hit["normal"].AsVector3(),o.Name.ToString(),s.Shape!.GetClass().ToString());
        }
        object SurveyNativeCell(Vector2I key,ref int props,ref int primitiveCount,ref int shapeCount,ref int triangles,ref float peak,ref int sampleRays)
        {
            var block=Cell(key);var direct=block.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Mesh!=null).ToArray();
            Need(direct.Length==1&&direct[0].Name.ToString()=="Windward"&&direct[0].Mesh is ArrayMesh,"actual generic dune only, no named landmark art in "+key);
            Need(!block.GetChildren().Any(n=>n is OmniLight3D or CpuParticles3D or AudioStreamPlayer3D or Label3D),"no named landmark emitter or label");
            var dune=direct[0];var m=(ArrayMesh)dune.Mesh!;
            Need(m.GetSurfaceCount()==1&&dune.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off,"actual old Windward visual contract");
            using var arrays=m.SurfaceGetArrays(0);var vertices=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();var normals=arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();var ix=arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
            Need(vertices.Length==1156&&normals.Length==1156&&ix.Length==6144&&vertices.All(v=>v.IsFinite()),"actual four generic 17x17 old source quadrants");
            Need(world.SandseaPropsQa.TryGetValue(key,out var roots),"native actual prop branch observations");
            Need(world.SandseaPrimitivesQa.TryGetValue(key,out var groups),"native actual primitive author submissions");
            var cs=block.GetChildren().OfType<CollisionShape3D>().Where(c=>c.Shape!=null).ToArray();
            var meshCollider=cs.Single(c=>c.Shape is ConcavePolygonShape3D);
            Need(!meshCollider.Disabled&&meshCollider.Transform==dune.Transform&&meshCollider.Shape is ConcavePolygonShape3D concave&&
                concave.GetFaces().SequenceEqual(m.GetFaces()),"same actual native old Windward render/collision triangles");
            var rootRows=roots!.ToArray();var instances=groups!;
            int expectedBoxes=rootRows.Sum(p=>p.Kind==2?p.SeedOrCount:1);
            Need(cs.Length==expectedBoxes+1&&cs.Where(c=>c!=meshCollider).All(c=>c.Shape is BoxShape3D&&!c.Disabled),"only actual generic crystal/column/spine boxes plus one old dune shape");
            foreach(var root in rootRows)Need(vertices.Contains(root.Root)&&root.Kind is >=0 and <=2,"actual original generic prop root on an existing native dune vertex");
            var batches=block.GetChildren().OfType<MultiMeshInstance3D>().Where(b=>b.Multimesh?.Mesh!=null).ToArray();
            Need(batches.Length==instances.Count(g=>g.Length!=0)&&batches.Sum(b=>b.Multimesh!.InstanceCount)==instances.Sum(g=>g.Length),"actual native generic batch counts equal real author submissions");
            var shapeRows=new List<object>();foreach(var c in cs)
            {
                object data=c.Shape switch {BoxShape3D box=>new{kind="box",size=V(box.Size)},ConcavePolygonShape3D mesh=>new{kind="concave",faces=mesh.GetFaces().Select(V).ToArray()},_=>throw new InvalidOperationException("unexpected old generic shape")};
                shapeRows.Add(new{pose=Pose(c.GlobalTransform),disabled=c.Disabled,data});
            }
            var batchRows=instances.Select((g,k)=>new{kind=k,submissions=g.Select(p=>new{pose=Pose(p.Pose),color=C(p.Tint),aabb=Bounds(WorldBounds(new Aabb(new(-.5f,-.5f,-.5f),Vector3.One),p.Pose))}).ToArray()}).ToArray();
            // Exact visible vs original overlapping core slab samples. Native
            // props may overlap at grounded roots, so probe one top vertex per
            // source quadrant away from original prop footprints if possible.
            var top=new List<object>();
            foreach(var quarter in Enumerable.Range(0,4))
            {
                var candidates=vertices.Skip(quarter*289).Take(289).OrderByDescending(v=>v.Y).ToArray();
                bool verified=false;
                foreach(var p in candidates.Take(28))
                {
                    var hit=Ray(p+Vector3.Up*.075f,p-Vector3.Up*.12f);
                    if(hit.Found&&hit.Owner==block.Name.ToString()&&hit.Shape=="ConcavePolygonShape3D"&&Mathf.Abs(hit.At.Y-p.Y)<.05f)
                    {top.Add(new{sample=V(p),hit=V(hit.At),normal=V(hit.Normal),owner=hit.Owner,shape=hit.Shape});sampleRays++;verified=true;break;}
                }
                Need(verified,"actual old raised native dune ray in each source quadrant");
            }
            Need(vertices.Min(p=>p.Y)<0&&vertices.Max(p=>p.Y)>1,"actual old dune overlaps permanent flat floor below ground");
            props+=rootRows.Length;primitiveCount+=instances.Sum(g=>g.Length);shapeCount+=cs.Length;triangles+=ix.Length/3;peak=Mathf.Max(peak,vertices.Max(v=>v.Y));
            return new{key=new[]{key.X,key.Y},owner=block.Name.ToString(),visual=new{name=dune.Name.ToString(),pose=Pose(dune.GlobalTransform),aabb=Bounds(m.GetAabb()),vertices=vertices.Select(V).ToArray(),normals=normals.Select(V).ToArray(),indices=ix},
                sourceProps=rootRows.Select(p=>new{kind=p.Kind,root=V(p.Root),value=p.Value,seedOrCount=p.SeedOrCount}).ToArray(),primitiveSubmissions=batchRows,colliders=shapeRows,nativeDuneRays=top};
        }
        (string Json,int Props,int Primitives,int Shapes,int Triangles,float Peak,int DuneRays) ExportOld()
        {
            var core=Core();var floor=core.GetChildren().OfType<CollisionShape3D>().Single(c=>c.Shape is BoxShape3D b&&b.Size==new Vector3(2056,2,2056)&&c.Position==new Vector3(0,-1,0));
            Need(!floor.Disabled&&floor.Transform.Basis==Basis.Identity,"actual old giant permanent physical flat floor, overlaps old native dunes");
            var planes=world.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Mesh is PlaneMesh p&&p.Size==new Vector2(2308,2308)).ToArray();
            Need(planes.Length==1&&planes[0].Position==Vector3.Zero,"actual old giant permanent visual flat plane");
            int props=0,primitive=0,shapes=0,tris=0,rays=0;float peak=0;var cells=new List<object>();
            foreach(var key in keys)cells.Add(SurveyNativeCell(key,ref props,ref primitive,ref shapes,ref tris,ref peak,ref rays));
            Need(tris==8192&&rays==16&&props>0&&primitive>0,"actual four generic native dune cells and source prop totals");
            return(JsonSerializer.Serialize(new{schema="bleach-hueco-sandsea-native-baseline-v1",realm=2,
                bounds=Bounds(new Aabb(new(576,-100,320),new(256,200,256))),floor=new{owner=core.Name.ToString(),pose=Pose(floor.GlobalTransform),shape=V(((BoxShape3D)floor.Shape!).Size),visualPlaneSize=new[]{2308,2308}},
                cells,fixedSites,limitations="Actual native mesh/shape arrays plus original author submissions; no GPU/CPU image or performance claim. Baseline only."}),props,primitive,shapes,tris,peak,rays);
        }

        float[] SurveyNewFloor()
        {
            var core=Core();
            Need(!core.GetChildren().OfType<CollisionShape3D>().Any(c=>c.Shape is BoxShape3D b&&b.Size==new Vector3(2056,2,2056)&&c.Position==new Vector3(0,-1,0)),"no overlapping original full ground collision slab");
            Need(!world.GetChildren().OfType<MeshInstance3D>().Any(n=>n.Mesh is PlaneMesh p&&p.Size==new Vector2(2308,2308)),"no overlapping original full visual plane");
            var slabInfo=new[]{("West",new Vector3(-226,-1,0),new Vector3(1604,2,2056),new Vector3(-289,0,0),new Vector2(1730,2308)),
                ("East",new Vector3(930,-1,0),new Vector3(196,2,2056),new Vector3(993,0,0),new Vector2(322,2308)),
                ("North",new Vector3(704,-1,-354),new Vector3(256,2,1348),new Vector3(704,0,-417),new Vector2(256,1474)),
                ("South",new Vector3(704,-1,802),new Vector3(256,2,452),new Vector3(704,0,865),new Vector2(256,578))};
            foreach(var (name,at,size,visAt,visSize) in slabInfo)
            {
                var c=core.GetNode<CollisionShape3D>("SandseaFloor"+name);
                Need(!c.Disabled&&c.Transform.Basis==Basis.Identity&&c.Position==at&&c.Shape is BoxShape3D b&&b.Size==size,"exact nonoverlapping outside ground slab "+name);
                var vis=world.GetNode<MeshInstance3D>("SandseaPlane"+name);
                Need(vis.Position==visAt&&vis.Mesh is PlaneMesh pm&&pm.Size==visSize,"exact nonoverlapping outside visible plane "+name);
            }
            Need(core.GetChildren().OfType<CollisionShape3D>().Count(c=>c.Name.ToString().StartsWith("Sandsea",StringComparison.Ordinal))==8,"exact 4 outside ground slabs + 4 shared-edge heightfields");
            Need(world.GetChildren().OfType<MeshInstance3D>().Count(c=>c.Name.ToString().StartsWith("Sandsea",StringComparison.Ordinal))==8,"exact 4 outside visible slabs + 4 surface meshes");
            var result=new float[129*129];var seen=new bool[result.Length];var normalSamples=new Vector3[result.Length];
            foreach(var key in keys)
            {
                string name=$"{key.X}_{key.Y}";Vector3 center=new(key.X*128,0,key.Y*128);
                var c=core.GetNode<CollisionShape3D>("SandseaHeightfield_"+name);var vis=world.GetNode<MeshInstance3D>("SandseaTerrain_"+name);
                Need(!c.Disabled&&c.Position==center&&c.Transform.Basis==Basis.FromScale(new(2,1,2))&&c.Shape is HeightMapShape3D&&vis.Position==center&&vis.Mesh is ArrayMesh,"actual native tile/visible mesh exact owner and transform");
                var hs=(HeightMapShape3D)c.Shape!;var y=hs.MapData;
                using var ar=vis.Mesh!.SurfaceGetArrays(0);var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();var n=ar[(int)Mesh.ArrayType.Normal].AsVector3Array();var ix=ar[(int)Mesh.ArrayType.Index].AsInt32Array();
                Need(hs.MapWidth==65&&hs.MapDepth==65&&y.Length==4225&&v.Length==4225&&n.Length==4225&&ix.Length==24576,"actual native one 65x65 tile equals its 8192 visual triangles");
                for(int z=0;z<65;z++)for(int x=0;x<65;x++)
                {
                    int i=z*65+x,gx=x+64*(key.X-5),gz=z+64*(key.Y-3),g=gz*129+gx;
                    Need(v[i]==new Vector3(2*x-64,y[i],2*z-64)&&n[i].IsFinite(),"exact native mesh/heightfield vertex");
                    if(seen[g])Need(BitConverter.SingleToInt32Bits(result[g])==BitConverter.SingleToInt32Bits(y[i])&&normalSamples[g]==n[i],"byte-identical native shared seam height and exact continuous normal");
                    result[g]=y[i];normalSamples[g]=n[i];seen[g]=true;
                    float wx=576+gx*2,wz=320+gz*2;
                    if(Mathf.Min(Mathf.Min(Mathf.Abs(wx-640),Mathf.Abs(wx-768)),Mathf.Min(Mathf.Abs(wz-384),Mathf.Abs(wz-512)))<=14||gx<=4||gx>=124||gz<=4||gz>=124)
                        Need(y[i]==0,"exact protected 14m through-road or 8m original external rim sample y0");
                }
            }
            Need(seen.All(x=>x)&&Mathf.Abs(result.Max()-22)<.0001f,"actual complete shared native four-cell height grid");
            var bytes=new byte[result.Length*4];Buffer.BlockCopy(result,0,bytes,0,bytes.Length);
            string hash=Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
            Need(hash=="dcd34ffdb734fafd58e957f799c27d52fb00028a89a69dd763d7f940da442ec1","actual native terrain byte SHA matches exact reviewed offline 129x129 payload");
            Need(result[64*129+64]>21.7f,"actual cross-cell internal seam nonzero ridge crest, no arbitrary tile reset");
            return result;
        }
        static float Surface(float[] y,float wx,float wz)
        {
            float x=Mathf.Clamp((wx-576)/2,0,128),z=Mathf.Clamp((wz-320)/2,0,128);int i=Math.Min(127,Mathf.FloorToInt(x)),j=Math.Min(127,Mathf.FloorToInt(z));
            float u=x-i,v=z-j;int a=j*129+i;float h0=y[a],h1=y[a+1],h2=y[a+129],h3=y[a+130];
            return u+v<=1?h0+(h1-h0)*u+(h2-h0)*v:h3+(h2-h3)*(1-u)+(h1-h3)*(1-v);
        }
        void SurveyNewPhysics(float[] height)
        {
            var core=Core();var skip=new Godot.Collections.Array<Rid>(world.GetChildren().OfType<StaticBody3D>().Where(b=>b!=core).Select(b=>b.GetRid()));skip.Add(body.GetRid());
            float error=0,maxSlope=0;int rays=0;
            void Probe(Vector3 at,CollisionShape3D? expected=null)
            {
                using var q=PhysicsRayQueryParameters3D.Create(at+Vector3.Up*.075f,at-Vector3.Up*.13f,1,skip);
                using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
                Need(hit.Count>0&&hit["collider"].AsGodotObject()==core,"native terrain missing single Architecture owner at "+at);
                var shape=core.ShapeOwnerGetOwner(core.ShapeFindOwner(hit["shape"].AsInt32())) as CollisionShape3D;
                Need(shape?.Shape is HeightMapShape3D&&(expected==null||shape==expected)&&Mathf.Abs(hit["position"].AsVector3().Y-at.Y)<.05f,"actual visible/native terrain sample discrepancy at "+at+" shape "+shape?.Name);
                error=Mathf.Max(error,Mathf.Abs(hit["position"].AsVector3().Y-at.Y));rays++;
            }
            foreach(var key in keys)
            {
                string name=$"{key.X}_{key.Y}";var shape=core.GetNode<CollisionShape3D>("SandseaHeightfield_"+name);var mesh=world.GetNode<MeshInstance3D>("SandseaTerrain_"+name);
                using var ar=mesh.Mesh!.SurfaceGetArrays(0);var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();var ix=ar[(int)Mesh.ArrayType.Index].AsInt32Array();
                for(int z=1;z<64;z++)for(int x=1;x<64;x++)Probe(v[z*65+x]+mesh.Position,shape);
                for(int i=0;i<ix.Length;i+=3)
                {
                    var a=v[ix[i]];var b=v[ix[i+1]];var c=v[ix[i+2]];float angle=Mathf.RadToDeg(Mathf.Acos(Mathf.Clamp(Mathf.Abs((b-a).Cross(c-a).Normalized().Y),0,1)));
                    maxSlope=Mathf.Max(maxSlope,angle);Need(angle<42,"actual native visible anti-diagonal slope below 42 degrees");Probe((a+b+c)/3+mesh.Position,shape);
                }
            }
            // Real physics immediately either side of both raised internal
            // tile borders, including the four-way crest intersection.
            for(int i=1;i<128;i++)foreach(float offset in new[]{-.025f,0,.025f})
            {
                float x=704+offset,z=320+i*2;Probe(new(x,Surface(height,x,z),z));
                x=576+i*2;z=448+offset;Probe(new(x,Surface(height,x,z),z));
            }
            foreach(float dx in new[]{-.025f,0,.025f})foreach(float dz in new[]{-.025f,0,.025f})
            {float x=704+dx,z=448+dz;Probe(new(x,Surface(height,x,z),z));}
            Need(rays==48644+762+9,"actual dense native triangles/vertices plus shared physical seam samples");
            GD.Print($"HUECO SANDSEA TERRAIN: {rays} actual native heightfield surface/seam rays, max error {error:F6}m, steepest real triangle {maxSlope:F3}deg, exact reviewed sample SHA, no overlapping old flat or dune collider/plane.");
        }
        (string Json,int Props,int Primitives,int Shapes,int Triangles,float Peak,int DuneRays) ExportNew(float[] h)
        {
            int props=0,primitives=0,shapes=0;var cells=new List<object>();
            foreach(var key in keys)
            {
                var block=Cell(key);Need(!block.GetChildren().OfType<MeshInstance3D>().Any(n=>n.Mesh!=null),"no retired old Windward visible mesh or additional named map art in new cell");
                var cs=block.GetChildren().OfType<CollisionShape3D>().Where(c=>c.Shape!=null).ToArray();
                Need(cs.All(c=>c.Shape is BoxShape3D&&!c.Disabled),"only actual new generic prop boxes, no old concave dune collision");
                Need(world.SandseaPropsQa.TryGetValue(key,out var roots),"actual terrain-first prop roots observed");
                Need(world.SandseaPrimitivesQa.TryGetValue(key,out var groups),"actual terrain-first primitive author submissions");
                var rootRows=roots!.ToArray();var instances=groups!;
                Need(cs.Length==rootRows.Sum(p=>p.Kind==2?p.SeedOrCount:1),"only exact new helpers' prop colliders");
                // Compare actual original helper boxes to independently
                // re-sampled world surface. This proves no floating roots or
                // old flat-height collider for the six/seven rib segments.
                int si=0;
                void Box(Vector3 position,Vector3 size,Basis basis)
                {
                    var actual=cs[si++];Need(actual.Position.DistanceTo(position)<.004f&&actual.Transform.Basis.X.DistanceTo(basis.X)<.004f&&actual.Transform.Basis.Y.DistanceTo(basis.Y)<.004f&&actual.Transform.Basis.Z.DistanceTo(basis.Z)<.004f&&
                        ((BoxShape3D)actual.Shape!).Size.DistanceTo(size)<.004f,"actual seated source prop collider "+position+" versus "+actual.Position);
                    var bounds=WorldBounds(new Aabb(-size*.5f,size),actual.Transform);
                    Need(bounds.Position.X>=576&&bounds.End.X<=832&&bounds.Position.Z>=320&&bounds.End.Z<=576,"new prop collision stays inside approved domain");
                    foreach(float axis in new[]{640f,768f})Need(bounds.End.X<axis-14||bounds.Position.X>axis+14,"new prop box clear original north/south road");
                    foreach(float axis in new[]{384f,512f})Need(bounds.End.Z<axis-14||bounds.Position.Z>axis+14,"new prop box clear original east/west road");
                }
                foreach(var p in rootRows)
                {
                    Need(Mathf.Abs(p.Root.Y-Surface(h,p.Root.X,p.Root.Z))<.001f,"actual source-helper root seats on reviewed native triangular terrain");
                    if(p.Kind==0)
                    {
                        float scale=p.Value;Box(p.Root+new Vector3(.18f,2.8f-.48f,0)*scale,new Vector3(1.24f,6.4f,1.24f)*scale,Basis.Identity);
                    }
                    else if(p.Kind==1)
                    {
                        var tilt=new Basis(Vector3.Back,.29f);Box(p.Root+tilt.Y*(p.Value*.5f-1),new(3.3f,p.Value,3.3f),tilt);
                    }
                    else for(int i=0;i<p.SeedOrCount;i++)
                    {
                        float x=p.Root.X+i*1.57f-4,z=p.Root.Z+Mathf.Sin(i),height=(1-i*.08f)*4.5f;
                        Box(new Vector3(x,Surface(h,x,z)-.85f+height*.45f,z),new(.94f,height*.9f,1.21f),Basis.Identity);
                    }
                }
                Need(si==cs.Length,"exact actual source prop collision order");
                var batches=block.GetChildren().OfType<MultiMeshInstance3D>().Where(b=>b.Multimesh?.Mesh!=null).ToArray();
                Need(batches.Length==instances.Count(g=>g.Length!=0)&&batches.Sum(b=>b.Multimesh!.InstanceCount)==instances.Sum(g=>g.Length),"actual native candidate batch counts from exact source-author submissions");
                props+=rootRows.Length;primitives+=instances.Sum(g=>g.Length);shapes+=cs.Length;
                cells.Add(new{key=new[]{key.X,key.Y},owner=block.Name.ToString(),sourceProps=rootRows.Select(p=>new{kind=p.Kind,root=V(p.Root),value=p.Value,seedOrCount=p.SeedOrCount}).ToArray(),
                    primitiveSubmissions=instances.Select((g,k)=>new{kind=k,submissions=g.Select(p=>new{pose=Pose(p.Pose),color=C(p.Tint)}).ToArray()}).ToArray(),
                    colliders=cs.Select(c=>new{pose=Pose(c.GlobalTransform),size=V(((BoxShape3D)c.Shape!).Size),disabled=c.Disabled}).ToArray()});
            }
            Need(props==9&&primitives==190&&shapes==24,"actual intentional 9 terrain-first generic prop roots, 190 authored instances, 24 original-helper boxes");
            return(JsonSerializer.Serialize(new{schema="bleach-hueco-sandsea-native-candidate-v1",realm=2,grid=h,
                nativeOwner="Architecture",floor="4 outside slabs + 4 heightfields, no overlapping original plane/dune",cells,fixedSites,
                limitations="Actual native paired geometry/physics, no rendered GPU or frame-performance claim."}),props,primitives,shapes,32768,h.Max(),0);
        }
        async Task Tap(Key k){KeyState(k,true);await Frames(1);KeyState(k,false);await Frames();}
        async Task Click(string text)
        {
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(x=>x.IsVisibleInTree()&&!x.IsQueuedForDeletion()&&!x.Disabled&&x.Text==text);
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames(8);
        }
        async Task WalkFlat(Vector3 goal)
        {
            float initial=Flat(goal-body.Position).Length();int air=0;
            for(int k=0;k<1500&&Flat(goal-body.Position).Length()>1.2f;k++)
            {yaw=Facing(Flat(goal-body.Position));KeyState(Key.W,true);await Frames(1);if(!body.IsOnFloor())air++;}
            StopKeys();await Frames(8);Need(initial>3.6f&&Near(goal)&&body.IsOnFloor()&&air==0,"actual original named story walk "+goal);
        }
        async Task PaleBell()
        {
            var site=SpiritChronicle.All[7];var anchor=ChroniclePoint(site,0);await Place(anchor+Vector3.Back*8);
            Need(ChronicleReady&&ChronicleQuiet&&j.ChronicleStage(7)==0,"actual original Pale Bell story ready");
            int coins=j.Coins,xp=j.Xp,kills=j.Kills,clear=j.Cleared;
            await WalkFlat(anchor);Need(NearChronicle()?.Id==7,"actual original Pale Bell discovery");
            await Tap(Key.E);await Click("Follow the trace");Need(j.ChronicleStage(7)==1&&!j.ChroniclePathOpen(7),"actual original first Pale Bell trace");
            await WalkFlat(ChroniclePoint(site,1));KeyState(Key.Q,true);await Frames(10);KeyState(Key.Q,false);await Frames(8);
            Need(j.ChronicleStage(7)==1&&chronicleScan==-1,"interrupted original held Q cannot claim progress");
            KeyState(Key.Q,true);for(int i=0;i<100&&j.ChronicleStage(7)!=2;i++)await Frames(1);KeyState(Key.Q,false);await Frames();
            Need(j.ChronicleStage(7)==2&&!j.ChroniclePathOpen(7),"actual sustained Q trace");
            await WalkFlat(ChroniclePoint(site,2));await Tap(Key.E);await Click(site.Choices[(site.Correct+1)%3]);
            Need(j.ChronicleStage(7)==2&&j.Coins==coins&&j.Xp==xp&&!j.ChroniclePathOpen(7),"actual wrong memory rejected");
            await Click(site.Choices[site.Correct]);Need(j.ChronicleStage(7)==3&&j.ChroniclePathOpen(7)&&j.ChronicleCount(2)==1&&j.Coins==coins+8&&j.Xp==xp+18&&j.Kills==kills&&j.Cleared==clear,"actual unchanged exact original one-time Pale Bell reward");
            await Click("Return to field");Need(ChronicleRefuge(body.Position)&&FieldAtPlayer().Healing==8&&FieldAtPlayer().Regen==2,"actual original restored refuge");
            await Tap(Key.E);await Click("Return to field");Need(j.Coins==coins+8&&j.Xp==xp+18,"actual original reward not duplicated");
            GD.Print("HUECO SANDSEA actual original Pale Bell E/Q/E, wrong and interrupted attempts denied; one +8 coin/+18 XP, real refuge and original story.");
        }

        Vector3[] trail=[
                new(640, 0f, 448),
                new(642, 0f, 448),
                new(644, 0f, 448),
                new(646, 0f, 448),
                new(648, 0f, 448),
                new(650, 0f, 448),
                new(652, 0f, 448),
                new(654, 0f, 448),
                new(656, 0.289f, 448),
                new(658, 1.148f, 448),
                new(660, 2.43f, 450),
                new(662, 3.806f, 452),
                new(664, 5.172f, 454),
                new(666, 6.39f, 456),
                new(668, 7.723f, 458),
                new(670, 8.676f, 456),
                new(672, 9.009f, 458),
                new(674, 10.003f, 460),
                new(676, 10.977f, 460),
                new(678, 11.95f, 460),
                new(680, 12.924f, 460),
                new(682, 13.898f, 460),
                new(684, 14.872f, 460),
                new(686, 15.845f, 460),
                new(688, 16.368f, 460),
                new(690, 16.8f, 460),
                new(692, 18.3f, 458),
                new(694, 19.801f, 456),
                new(696, 21.095f, 454),
                new(698, 21.301f, 454),
                new(700, 21.773f, 452),
                new(702, 21.917f, 452),
                new(704, 21.995f, 452),
                new(706, 22f, 452)
        ];
        async Task ScenicTrail(float[] h,bool ascending)
        {
            var route=ascending?trail:trail.Reverse().ToArray();int waypoint=1,air=0,frames=0;float peak=body.Position.Y,distance=0,maxError=0;
            Need(Flat(body.Position-route[0]).Length()<1.5f&&body.IsOnFloor(),"actual trail starts on native sampled floor");
            for(;frames<3000&&waypoint<route.Length;frames++)
            {
                if(Flat(body.Position-route[waypoint]).Length()<.49f){waypoint++;continue;}
                yaw=Facing(Flat(route[waypoint]-body.Position));KeyState(Key.W,true);var prev=body.Position;await Frames(1);
                distance+=body.Position.DistanceTo(prev);peak=Mathf.Max(peak,body.Position.Y);if(!body.IsOnFloor())air++;
                float error=Mathf.Abs(body.Position.Y-Surface(h,body.Position.X,body.Position.Z));maxError=Mathf.Max(error,maxError);
            }
            StopKeys();await Frames(8);var goal=route[^1];
            Need(waypoint==route.Length&&body.IsOnFloor()&&Flat(body.Position-goal).Length()<1.4f&&Mathf.Abs(body.Position.Y-goal.Y)<.45f&&peak>21.4f&&distance>68&&air==0&&maxError<.38f,
                $"actual player scenic {(ascending?"ascent":"descent")} final {body.Position}, passed {waypoint}/{route.Length}, distance {distance:F2}m, peak {peak:F3}m, air {air}, max native floor difference {maxError:F3}");
            GD.Print($"HUECO SANDSEA actual scenic {(ascending?"ascent":"descent")} {distance:F2}m, peak {peak:F3}m, zero airborne, max actual sampled floor difference {maxError:F3}m, final {body.Position}");
        }
        async Task SummitFlight()
        {
            Vector3 ground=body.Position;float peak=ground.Y;await Tap(Key.F);Need(Flying,"actual summit F takeoff");
            KeyState(Key.Space,true);for(int i=0;i<200&&body.Position.Y<ground.Y+10;i++){await Frames(1);peak=Mathf.Max(peak,body.Position.Y);}
            KeyState(Key.Space,false);await Frames(10);Need(Flying&&!body.IsOnFloor()&&peak-ground.Y>9.5f,"actual Space flight above continuous ridge");
            KeyState(Key.Ctrl,true);for(int i=0;i<360&&Flying;i++)await Frames(1);KeyState(Key.Ctrl,false);await Frames(8);
            Need(!Flying&&body.IsOnFloor()&&Mathf.Abs(body.Position.Y-ground.Y)<.24f&&Flat(body.Position-ground).Length()<.6f,"actual Ctrl controlled descend and native summit landing");
            GD.Print($"HUECO SANDSEA real flight departure {ground}, peak {peak:F3}m, actual touchdown {body.Position}");
        }
        (Vector3 At,Vector3 Normal,string Owner,string Shape)[] SurveyRoads()
        {
            var hits=new List<(Vector3,Vector3,string,string)>();
            void Road(Vector3 p)
            {
                var hit=Ray(p+Vector3.Up*.2f,p-Vector3.Up*2);
                Need(hit.Found&&hit.Owner=="Architecture"&&(hit.Shape=="BoxShape3D"||raised&&hit.Shape=="HeightMapShape3D")&&Mathf.Abs(hit.At.Y)<.04f,"actual original protected floor road/seam "+p+" hit "+hit);
                hits.Add((hit.At,hit.Normal,hit.Owner,hit.Shape));
            }
            for(int i=0;i<=256;i+=2){foreach(int x in new[]{640,768})Road(new(x,0,320+i));foreach(int z in new[]{384,512})Road(new(576+i,0,z));}
            foreach(float dz in new[]{-.025f,0,.025f}){foreach(int x in new[]{640,768})Road(new(x,0,448+dz));foreach(int z in new[]{384,512})Road(new(704+dz,0,z));}
            Need(hits.Count==528,"actual old 528 road and internal seam rays");return hits.ToArray();
        }
        async Task RunRoad(Vector3 goal)
        {
            float initial=Flat(body.Position-goal).Length(),peak=0,height=0;int frames=0,air=0;bool shift=true;KeyState(Key.Shift,true);
            for(;frames<4000&&Flat(body.Position-goal).Length()>1.2f;frames++)
            {
                if(shift&&Flat(body.Position-goal).Length()<24){KeyState(Key.Shift,false);shift=false;}
                yaw=Facing(Flat(goal-body.Position));KeyState(Key.W,true);await Frames(1);
                peak=Mathf.Max(peak,TravelSpeed);height=Mathf.Max(height,Mathf.Abs(body.Position.Y));if(!body.IsOnFloor())air++;
            }
            StopKeys();await Frames(8);
            Need(initial>240&&body.IsOnFloor()&&body.Position.DistanceTo(goal)<3.6f&&peak>12&&height<.08f&&air==0,$"actual original world long road sweep to {goal}, final {body.Position}, peak {peak:F2}, frames {frames}, height {height:F3}, air {air}");
            GD.Print($"HUECO SANDSEA actual Shift+W original road {initial:F1}m, peak {peak:F2}m/s, zero airborne frames, final {body.Position}");
        }
        try
        {
            Need(OS.GetCmdlineUserArgs().Contains("hueco-sandsea-baseline"),"explicit read-only native baseline argument");
            string seed=ProjectSettings.GlobalizePath("user://hueco-sandsea-source.json");
            File.WriteAllText(seed,"""{"Route":1,"Awakened":true,"Level":20,"Training":3,"OriginStep":3,"Pages":4,"Realm":2,"Cleared":2,"Examined":[true,true,true],"MovementXp":450}""");
            var next=Journey.Load(seed);Need(next.ChronicleOpen&&next.Realm==2&&next.ChronicleTotal==0,"legal existing awakened Hueco frontier");
            var look=Wardrobe.Starter(1);look.Name="Hueco sandsea baseline QA";string slot=characters.Create(next,look)??throw new InvalidOperationException("isolated character slot");
            EnterJourney(slot,next,look);await Frames(12);Close();SurveyInteractions();HideFoes();
            await PaleBell();
            int coins=j.Coins,xp=j.Xp,kills=j.Kills,clear=j.Cleared;
            // Both modes start at the same actual protected road intersection.
            // Never stage the body inside a raised central terrain cell.
            await Place(new(640,0,384));var old=keys.Select(Cell).ToArray();
            float[] heights=raised?SurveyNewFloor():[];
            if(raised)SurveyNewPhysics(heights);
            var original=raised?ExportNew(heights):ExportOld();var roads=SurveyRoads();
            await Place(new(572,0,384));await RunRoad(new(836,0,384));await RunRoad(new(572,0,384));
            await Place(new(640,0,316));await RunRoad(new(640,0,580));await RunRoad(new(640,0,316));
            if(raised)
            {
                await Place(trail[0]);await ScenicTrail(heights,true);await SummitFlight();await ScenicTrail(heights,false);
            }
            await Place(new(-640,0,-512));await Frames(6);
            Need(old.All(b=>!GodotObject.IsInstanceValid(b)),"all four original target blocks retired by real streamer");
            float expected=raised?Surface(heights,704,448):0;
            var under=Ray(new(704,expected+.2f,448),new(704,expected-.2f,448));Need(under.Found&&under.Owner=="Architecture"&&Mathf.Abs(under.At.Y-expected)<.05f,"actual permanent authoritative core beneath all four retired scenery blocks");
            await Place(new(640,0,384));
            if(raised){var revisit=SurveyNewFloor();Need(revisit.SequenceEqual(heights),"exact immutable four-tile native grid after real retire/revisit");SurveyNewPhysics(revisit);}
            var again=raised?ExportNew(heights):ExportOld();var roads2=SurveyRoads();
            Need(original.Json==again.Json,"exact four old native visual/shape/root/primitive arrays on actual streamed retire/revisit");
            Need(roads.Zip(roads2).All(p=>p.First.Owner==p.Second.Owner&&p.First.Shape==p.Second.Shape&&p.First.At.DistanceTo(p.Second.At)<.004f&&p.First.Normal.DistanceTo(p.Second.Normal)<.004f),"actual exact old road/seam rays across revisit");
            Need(j.Coins==coins&&j.Xp==xp&&j.Kills==kills&&j.Cleared==clear&&j.ChronicleTotal==1&&j.ChronicleStage(7)==3&&ExistingCharacters().Single(s=>s.Path==slot).Journey.ChronicleStage(7)==3,"actual exploration cannot alter original story/reward state");
            string path=ProjectSettings.GlobalizePath(raised?"user://hueco-sandsea-native-candidate.json":"user://hueco-sandsea-native-baseline.json");File.WriteAllText(path,original.Json);
            string sha=Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(original.Json))).ToLowerInvariant();
            GD.Print($"HUECO SANDSEA {(raised?"TERRAIN":"BASELINE")} PASS 4 actual cells, {original.Triangles} exact native dune triangles, source props {original.Props}, primitive submissions {original.Primitives}, actual collision shapes {original.Shapes}, peak {original.Peak:F3}m, {original.DuneRays} old physical crest rays, {roads.Length} original road seam rays, 4 real player sprint passes, exact retire/revisit SHA {sha}.");
            GD.Print("ACTUAL READ-ONLY NATIVE EXPORT "+path);
            StopKeys();SetPhysicsProcess(false);await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var p in audio.GetChildren().OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}audio.QueueFree();await Frames(6);GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}finally{StopKeys();}
    }
}
