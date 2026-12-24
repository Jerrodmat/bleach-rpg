using Godot;

namespace Adventure;

public partial class WorldArt
{
    // Read the exact native terrain authority for art-only road clearance probes.
    internal static float SandseaPropSurfaceForQa(float x,float z)=>HuecoSandseaHeight(x,z);
}

public partial class HuecoSandseaPropV2Check:Node3D
{
    static readonly Vector2I[] Cells=[new(5,3),new(5,4),new(6,3),new(6,4)];
    static readonly Vector3 Center=new(704,0,448);
    static readonly int[,] Count={{18618,4194},{3156,948},{2820,534}};
    static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException("Hueco V2 props: "+why);}
    async Task Frames(int n=6){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    static StaticBody3D Cell(WorldArt world,Vector2I c)=>world.GetNode<StaticBody3D>($"Block_{c.X}_{c.Y}");
    record struct BoxRow(string Cell,Transform3D Pose,Vector3 Size,bool Disabled);
    static BoxRow[] Boxes(WorldArt world)=>Cells.SelectMany(c=>Cell(world,c).GetChildren().OfType<CollisionShape3D>()
        .Select(x=>new BoxRow(c.ToString(),x.GlobalTransform,((BoxShape3D)x.Shape!).Size,x.Disabled))).ToArray();
    static Node3D[] Art(WorldArt world)=>Cells.SelectMany(c=>Cell(world,c).GetChildren().OfType<Node3D>()
        .Where(x=>x.HasMeta("sandsea_v2_kind"))).ToArray();
    static int Generic(WorldArt world)=>Cells.Sum(c=>Cell(world,c).GetChildren().OfType<MultiMeshInstance3D>().Sum(n=>n.Multimesh?.InstanceCount??0));
    record struct RayRow(bool Hit,Vector3 At,Vector3 Normal,string Owner);
    RayRow Ray(Vector3 a,Vector3 b)
    {
        using var q=PhysicsRayQueryParameters3D.Create(a,b,1);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
        if(hit.Count==0)return default;
        return new(true,hit["position"].AsVector3(),hit["normal"].AsVector3(),((Node)hit["collider"].AsGodotObject()).Name.ToString());
    }
    RayRow[] Paths(BoxRow[] boxes)
    {
        var rows=new List<RayRow>();
        // Native protected cross-roads: original 14m corridor and exact flat y0.
        foreach(float x in new float[]{640,768})foreach(float z in Enumerable.Range(0,9).Select(i=>328f+30*i))
            rows.Add(Ray(new(x,6,z),new(x,-2,z)));
        foreach(float z in new float[]{384,512})foreach(float x in Enumerable.Range(0,9).Select(i=>584f+30*i))
            rows.Add(Ray(new(x,6,z),new(x,-2,z)));
        Need(rows.All(r=>r.Hit&&Mathf.Abs(r.At.Y)<.03f&&r.Owner=="Architecture"),"actual 36 flat physical road rays");
        // Existing original prop boxes: same ray path above each exact owner.
        foreach(var box in boxes)rows.Add(Ray(box.Pose.Origin+Vector3.Up*(box.Size.Y+7),box.Pose.Origin-Vector3.Up*(box.Size.Y+7)));
        Need(rows.Skip(36).All(r=>r.Hit),"existing prop/terrain physical ray paths");
        return rows.ToArray();
    }
    static void CheckPaths(RayRow[] a,RayRow[] b)
    {
        Need(a.Length==b.Length&&a.Zip(b).All(p=>p.First.Hit==p.Second.Hit&&p.First.Owner==p.Second.Owner&&
            p.First.At.DistanceTo(p.Second.At)<.002f&&p.First.Normal.DistanceTo(p.Second.Normal)<.002f),
            "identical actual physics owner, position and normal across art off/on");
    }
    static void ValidateArt(WorldArt world)
    {
        var art=Art(world);
        Need(art.Length==24&&Generic(world)==0,"actual 24 authored owners replace original four-cell generic batches, no duplicates");
        var mat=art[0].GetNode<MeshInstance3D>("LOD0").MaterialOverride;
        Need(mat is StandardMaterial3D standard&&standard.AlbedoTexture?.GetWidth()==1024,"shared original atlas material");
        int[] kinds=new int[3];
        var minRoad=float.PositiveInfinity;
        void Probe(Vector3 p)
        {
            float h=WorldArt.SandseaPropSurfaceForQa(p.X,p.Z);
            float agl=p.Y-h;
            if(agl<0||agl>2.3f)return;
            float lane=Mathf.Min(Mathf.Min(Mathf.Abs(p.X-640),Mathf.Abs(p.X-768)),
                Mathf.Min(Mathf.Abs(p.Z-384),Mathf.Abs(p.Z-512)))-14;
            float rim=Mathf.Min(Mathf.Min(p.X-576,832-p.X),Mathf.Min(p.Z-320,576-p.Z))-8;
            minRoad=Mathf.Min(minRoad,Mathf.Min(lane,rim));
        }
        foreach(var owner in art)
        {
            int kind=owner.GetMeta("sandsea_v2_kind").AsInt32();Need(kind is >=0 and <=2,"valid original asset kind");kinds[kind]++;
            var lod0=owner.GetNode<MeshInstance3D>("LOD0");var lod1=owner.GetNode<MeshInstance3D>("LOD1");
            float distance=owner.GetMeta("sandsea_v2_lod_distance").AsSingle();
            Need(owner.GetChildCount()==2&&owner.FindChildren("*","CollisionObject3D",true,false).Count==0&&
                lod0.Transform==Transform3D.Identity&&lod1.Transform==Transform3D.Identity&&lod0.CustomAabb==lod1.CustomAabb&&
                lod0.VisibilityRangeBegin==0&&lod0.VisibilityRangeEnd==distance&&lod1.VisibilityRangeBegin==distance&&lod1.VisibilityRangeEnd==0,
                "exact paired near/far visual ownership, visual only and matching native range bounds");
            foreach(var (m,lod) in new[]{(lod0,0),(lod1,1)})
            {
                Need(m.Mesh is ArrayMesh mesh&&mesh.GetSurfaceCount()==1&&mesh.SurfaceGetArrayIndexLen(0)==Count[kind,lod]&&m.MaterialOverride==mat,
                    "actual exact source triangle count + shared single atlas");
                using var arrays=m.Mesh!.SurfaceGetArrays(0);
                var verts=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();var ix=arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
                var transformed=verts.Select(v=>m.GlobalTransform*v).ToArray();
                foreach(var v in transformed)Probe(v);
                for(int i=0;i<ix.Length;i+=3)
                {
                    var a=transformed[ix[i]];var b=transformed[ix[i+1]];var c=transformed[ix[i+2]];
                    Probe((a+b+c)/3);Probe((a+b)/2);Probe((b+c)/2);Probe((c+a)/2);
                }
            }
        }
        Need(kinds.SequenceEqual(new[]{4,2,18})&&minRoad>1,"24 actual native mesh samples remain clear of original through-road/rim by >1m");
        GD.Print($"HUECO V2 24 static owners / 48 native LOD nodes; low sample margin {minRoad:F3}m from protected road/rim; GPU visibility and continuous triangle clearance not asserted");
    }
    public override async void _Ready()
    {
        bool priorTerrain=WorldArt.HuecoSandseaTerrainRequested,priorArt=WorldArt.HuecoSandseaPropsV2Requested;
        try
        {
            Need(WorldArt.HuecoBoneArt,"use canonical Hueco bone palette in this fixture");
            WorldArt.HuecoSandseaTerrainRequested=true;WorldArt.HuecoSandseaPropsV2Requested=false;
            var old=new WorldArt();AddChild(old);old.Build(2);old.Stream(Center,Vector3.Zero);await Frames();
            Need(Art(old).Length==0&&Generic(old)>0,"default retains actual generic terrain-seated visuals");
            var baseline=Boxes(old);Need(baseline.Length==24&&baseline.All(b=>!b.Disabled),"24 original physical prop boxes");
            var rays=Paths(baseline);
            old.QueueFree();await Frames();
            WorldArt.HuecoSandseaPropsV2Requested=true;
            var current=new WorldArt();AddChild(current);current.Build(2);current.Stream(Center,Vector3.Zero);await Frames();
            ValidateArt(current);Need(baseline.SequenceEqual(Boxes(current)),"all original exact collider transforms, sizes, enable states unchanged");
            CheckPaths(rays,Paths(Boxes(current)));
            var owners=Art(current);
            current.Stream(new(-768,0,-768),Vector3.Zero);await Frames();
            Need(owners.All(n=>!GodotObject.IsInstanceValid(n))&&Cells.All(c=>!current.HasNode($"Block_{c.X}_{c.Y}")),"all actual authored owners retire via original district streamer");
            current.Stream(Center,Vector3.Zero);await Frames();
            ValidateArt(current);Need(baseline.SequenceEqual(Boxes(current)),"exact physical boxes after reload");
            CheckPaths(rays,Paths(Boxes(current)));
            current.QueueFree();await Frames();
            WorldArt.HuecoSandseaTerrainRequested=false;
            var wrong=new WorldArt();AddChild(wrong);wrong.Build(2);wrong.Stream(Center,Vector3.Zero);await Frames();
            Need(Art(wrong).Length==0&&Generic(wrong)>0,"art flag alone never changes standard terrain or unrelated world");
            wrong.QueueFree();await Frames();
            GD.Print("PASS HUECO V2 art-off/on, exact original props/physics/rays, explicit 48 LOD nodes, stream retirement and reload, 24 placement low-road samples, terrain flag required. No GPU claim.");
            GetTree().Quit(0);
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{WorldArt.HuecoSandseaTerrainRequested=priorTerrain;WorldArt.HuecoSandseaPropsV2Requested=priorArt;}
    }
}
