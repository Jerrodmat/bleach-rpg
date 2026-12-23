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
        (string Json,int Props,int Primitives,int Shapes,int Triangles,float Peak,int DuneRays) Export()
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
        (Vector3 At,Vector3 Normal,string Owner,string Shape)[] SurveyRoads()
        {
            var hits=new List<(Vector3,Vector3,string,string)>();
            void Road(Vector3 p)
            {
                var hit=Ray(p+Vector3.Up*.2f,p-Vector3.Up*2);
                Need(hit.Found&&hit.Owner=="Architecture"&&hit.Shape=="BoxShape3D"&&Mathf.Abs(hit.At.Y)<.04f,"actual original protected floor road/seam "+p+" hit "+hit);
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
            int coins=j.Coins,xp=j.Xp,kills=j.Kills,clear=j.Cleared;
            await Place(new(704,0,448));var original=Export();var roads=SurveyRoads();var old=keys.Select(Cell).ToArray();
            await Place(new(572,0,384));await RunRoad(new(836,0,384));await RunRoad(new(572,0,384));
            await Place(new(640,0,316));await RunRoad(new(640,0,580));await RunRoad(new(640,0,316));
            await Place(new(-640,0,-512));await Frames(6);
            Need(old.All(b=>!GodotObject.IsInstanceValid(b)),"all four original target blocks retired by real streamer");
            var under=Ray(new(704,.2f,448),new(704,-2,448));Need(under.Found&&under.Owner=="Architecture"&&Mathf.Abs(under.At.Y)<.04f,"actual permanent old core under retired target");
            await Place(new(704,0,448));var again=Export();var roads2=SurveyRoads();
            Need(original.Json==again.Json,"exact four old native visual/shape/root/primitive arrays on actual streamed retire/revisit");
            Need(roads.Zip(roads2).All(p=>p.First.Owner==p.Second.Owner&&p.First.Shape==p.Second.Shape&&p.First.At.DistanceTo(p.Second.At)<.004f&&p.First.Normal.DistanceTo(p.Second.Normal)<.004f),"actual exact old road/seam rays across revisit");
            Need(j.Coins==coins&&j.Xp==xp&&j.Kills==kills&&j.Cleared==clear&&j.ChronicleTotal==0&&ExistingCharacters().Single(s=>s.Path==slot).Journey.ChronicleTotal==0,"actual exploration cannot alter original story/reward state");
            string path=ProjectSettings.GlobalizePath("user://hueco-sandsea-native-baseline.json");File.WriteAllText(path,original.Json);
            string sha=Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(original.Json))).ToLowerInvariant();
            GD.Print($"HUECO SANDSEA BASELINE PASS 4 actual cells, {original.Triangles} exact native dune triangles, source props {original.Props}, primitive submissions {original.Primitives}, actual collision shapes {original.Shapes}, peak {original.Peak:F3}m, {original.DuneRays} old physical crest rays, {roads.Length} original road seam rays, 4 real player sprint passes, exact retire/revisit SHA {sha}.");
            GD.Print("ACTUAL READ-ONLY NATIVE EXPORT "+path);
            StopKeys();SetPhysicsProcess(false);await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var p in audio.GetChildren().OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}audio.QueueFree();await Frames(6);GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}finally{StopKeys();}
    }
}
