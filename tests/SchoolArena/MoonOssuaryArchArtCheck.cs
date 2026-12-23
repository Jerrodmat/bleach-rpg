using Godot;
using System.IO;
using System.Text.Json;
namespace Adventure;

public partial class MoonOssuaryArchArtCheck:Node3D
{
    static readonly Vector3 SitePoint=new(0,0,384);
    static readonly Vector3 Center=new(38,0,422);
    static void Need(bool ok,string detail){if(!ok)throw new InvalidOperationException("Moon Ossuary: "+detail);}
    static bool Near(float a,float b,float tol=.003f)=>Mathf.Abs(a-b)<tol;
    async Task Frames(int n=5){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    async Task Retire(WorldArt w)
    {
        foreach(var p in w.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}
        foreach(var p in w.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>()){p.Stop();p.Stream=null;}
        ulong began=Time.GetTicksMsec();int n=0;
        do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);n++;}
        while(n<4||Time.GetTicksMsec()-began<250);
        w.QueueFree();await Frames(6);
    }
    static StaticBody3D Block(WorldArt w)=>w.GetNode<StaticBody3D>("Block_0_3");
    static MeshInstance3D Art(WorldArt w)=>Block(w).GetNode<MeshInstance3D>("ChronicleVista_MoonOssuary");
    static MeshInstance3D Glow(WorldArt w)=>Block(w).GetNode<MeshInstance3D>("ChronicleVistaGlow_MoonOssuary");
    static string Shape(Shape3D? s)=>s switch
    {
        BoxShape3D b=>"box:"+b.Size,CylinderShape3D c=>"cylinder:"+c.Radius+":"+c.Height,
        SphereShape3D c=>"sphere:"+c.Radius,ConcavePolygonShape3D c=>"faces:"+string.Join(";",c.GetFaces()),
        ConvexPolygonShape3D c=>"points:"+string.Join(";",c.Points),_=>s?.GetClass().ToString()??"null"
    };
    static (string,Transform3D,string,bool)[] Shapes(WorldArt w)=>Block(w).GetChildren().OfType<CollisionShape3D>()
        .Select(c=>(c.Name.ToString().StartsWith("Vista_MoonOssuary_Solid_",StringComparison.Ordinal)?c.Name.ToString():"other",c.Transform,Shape(c.Shape),c.Disabled)).ToArray();
    static (Vector3,Color,float,float)[] Lights(WorldArt w)=>Block(w).GetChildren().OfType<OmniLight3D>()
        .Select(l=>(l.Position,l.LightColor,l.LightEnergy,l.OmniRange)).ToArray();
    readonly record struct Data(Vector3[] V,Vector3[] N,Color[] C);
    static Data MeshData(MeshInstance3D node)
    {
        Need(node.Mesh is ArrayMesh&&node.Mesh.GetSurfaceCount()==1&&node.GetChildCount()==0,"actual owned mesh");
        using var a=node.Mesh!.SurfaceGetArrays(0);
        var v=a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var n=a[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var c=a[(int)Mesh.ArrayType.Color].AsColorArray();
        Need(v.Length==n.Length&&v.Length==c.Length&&v.Length%3==0&&v.All(p=>float.IsFinite(p.X+p.Y+p.Z)),"actual finite vertex payload");
        return new(v,n,c);
    }
    static bool Same(Data a,Data b)=>a.V.SequenceEqual(b.V)&&a.N.SequenceEqual(b.N)&&a.C.SequenceEqual(b.C);
    static int Steps(int arch,int side)=>arch%2==0&&side==1?5:8;
    static Vector3 Point(int arch,int side,int k)
    {
        float z=-11.5f+arch*4.3f,h=28.5f-arch*2.2f,span=9.8f-arch*.48f;
        float a=(Mathf.Pi*.50f)*k/8;
        return new(side*(span*Mathf.Cos(a)+.31f*Mathf.Sin(k)),.3f+h*Mathf.Sin(a),z+.58f*Mathf.Sin(a));
    }
    static void Closed(Vector3[] q)
    {
        string Key(Vector3 p)=>$"{Mathf.RoundToInt(p.X*10000)}:{Mathf.RoundToInt(p.Y*10000)}:{Mathf.RoundToInt(p.Z*10000)}";
        string Edge(Vector3 a,Vector3 b){string x=Key(a),y=Key(b);return string.CompareOrdinal(x,y)<0?x+"|"+y:y+"|"+x;}
        var e=Enumerable.Range(0,q.Length/3).SelectMany(i=>new[]{
            Edge(q[i*3],q[i*3+1]),Edge(q[i*3+1],q[i*3+2]),Edge(q[i*3+2],q[i*3])});
        Need(e.GroupBy(x=>x).All(x=>x.Count()==2),"actual connected closed bone shell, no separate caps/gaps along ancient rib");
    }
    static void Inspect(WorldArt w,Data original,Data originalGlow)
    {
        var body=Art(w);var glow=Glow(w);var art=MeshData(body);
        Need(body.GlobalPosition.DistanceTo(Center)<.002f&&body.Transform==glow.Transform&&body.CastShadow==GeometryInstance3D.ShadowCastingSetting.On&&
            glow.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off&&
            body.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,VertexColorIsSrgb:true}&&
            glow.MaterialOverride is StandardMaterial3D{ShadingMode:BaseMaterial3D.ShadingModeEnum.Unshaded},
            "actual original landmark owner, shadow and luminous material");
        Need(art.V.Length==10956&&original.V.Length==5496&&art.C.Distinct().Count()>100&&Same(MeshData(glow),originalGlow),
            $"actual exact 10956-vertex sculpt budget and unchanged luminous jaw batch; got {art.V.Length}/{original.V.Length}");
        // The original base 12 triangles and final ten foreground jaw
        // shards preserve every vertex, normal and color in both modes.
        Data Slice(Data d,int from,int count)=>new(d.V.Skip(from).Take(count).ToArray(),d.N.Skip(from).Take(count).ToArray(),d.C.Skip(from).Take(count).ToArray());
        Need(Same(Slice(art,0,36),Slice(original,0,36))&&
            Same(Slice(art,art.V.Length-600,600),Slice(original,original.V.Length-600,600)),
            "exact untouched stone-foundation and ten original foreground jaw shards");
        int at=36;int halves=0;int oldSolids=Block(w).GetChildren().OfType<CollisionShape3D>()
            .Count(c=>c.Name.ToString().StartsWith("Vista_MoonOssuary_Solid_",StringComparison.Ordinal));
        Need(oldSolids==92,"all 92 individual original convex/ground/jaw colliders, no new hull");
        for(int i=0;i<5;i++)foreach(int side in new[]{-1,1})
        {
            int steps=Steps(i,side),spans=(steps+1)*2,count=spans*60+60;
            var q=Slice(art,at,count);
            Closed(q.V);
            for(int t=0;t<q.V.Length;t+=3)
                Need((q.V[t+1]-q.V[t]).Cross(q.V[t+2]-q.V[t]).Normalized().Dot(q.N[t])>.98f,"actual native face orientation");
            for(int row=0;row<spans;row++)
            {
                int k=row/2;
                Vector3 a=Point(i,side,k);
                var b=k==steps?a+Vector3.Up*1.58f:Point(i,side,k+1);
                Vector3 center=row%2==0?a:(a+b)*.5f;
                var ring=Enumerable.Range(0,10).Select(j=>q.V[(row*10+j)*6]).ToArray();
                float max=ring.Max(p=>p.DistanceTo(center)),min=ring.Min(p=>p.DistanceTo(center));
                Need(max>min*1.10f&&max<=1.785f&&min>=.30f&&
                    ring.All(p=>p.DistanceTo(center)<1.786f),
                    "actual sculpted noncircular ring within original taper width at authored centerline");
            }
            Vector3 tip=Point(i,side,steps)+Vector3.Up*1.58f;
            Need(q.V.Any(p=>p.DistanceTo(tip)<.001f)&&q.V.Max(p=>p.Y)>Point(i,side,steps).Y+.9f,
                "actual original asymmetrical broken end point");
            at+=count;halves++;
        }
        Need(halves==10&&at==art.V.Length-600,"all 10 connected authored half-ribs");
        var stage=SpiritChronicle.All[8];
        Need(stage.Name=="The water beneath bone"&&stage.Anchor==new System.Numerics.Vector3(0,0,384)&&
            stage.Point(1)==new System.Numerics.Vector3(22,0,384)&&stage.Point(2)==new System.Numerics.Vector3(-22,0,384)&&
            stage.Correct==2,"original three actual discovery/trace/refuge points and answer authority");
    }
    readonly record struct Hit(bool Found,Vector3 At,Vector3 Normal,string ShapeName);
    Hit Ray(Vector3 from,Vector3 to)
    {
        using var q=PhysicsRayQueryParameters3D.Create(from,to,1);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
        if(hit.Count==0)return default;
        var body=hit["collider"].AsGodotObject() as CollisionObject3D??throw new InvalidOperationException("Actual physical ray owner");
        var shape=body.ShapeOwnerGetOwner(body.ShapeFindOwner(hit["shape"].AsInt32())) as Node??throw new InvalidOperationException("Actual physical shape owner");
        string name=shape.Name.ToString();
        if(!name.StartsWith("Vista_MoonOssuary_Solid_",StringComparison.Ordinal))name="other";
        return new(true,hit["position"].AsVector3(),hit["normal"].AsVector3(),name);
    }
    Hit[] Rays(WorldArt w)
    {
        var pose=Art(w).GlobalTransform;var h=new List<Hit>();
        for(int i=0;i<5;i++)foreach(int side in new[]{-1,1})
        {
            var p=(Point(i,side,1)+Point(i,side,2))*.5f;
            var hit=Ray(pose*(p-Vector3.Right*side*3.8f),pose*(p+Vector3.Right*side*3.8f));
            Need(hit.Found&&hit.ShapeName.StartsWith("Vista_MoonOssuary_Solid_",StringComparison.Ordinal),"actual old native tapered rib contact "+i+" "+side);
            h.Add(hit);
        }
        foreach(float z in new[]{-12f,0,12.5f})
        {
            var hit=Ray(pose*new Vector3(0,2,z),pose*new Vector3(0,-1,z));
            Need(hit.Found&&hit.ShapeName=="Vista_MoonOssuary_Solid_0"&&Near(hit.At.Y,.13f,.03f),"actual open central foundation");
            h.Add(hit);
        }
        foreach(float x in new[]{0f,22f,-22f})
        {
            var p=SitePoint+Vector3.Right*x;
            var hit=Ray(p+Vector3.Up*2,p-Vector3.Up);
            Need(hit.Found&&Near(hit.At.Y,0,.04f),"actual level original story marker ground");h.Add(hit);
        }
        var pass=Ray(pose*new Vector3(0,1.2f,13),pose*new Vector3(0,1.2f,-13));
        Need(!pass.Found,"actual walk-through center remains unblocked");h.Add(pass);return h.ToArray();
    }
    async Task<Vector3[]> Paths(WorldArt w)
    {
        var pose=Art(w).GlobalTransform;var body=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,FloorSnapLength=.64f,FloorMaxAngle=Mathf.DegToRad(45f)};
        body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
        AddChild(body);await Frames();var ends=new List<Vector3>();
        try
        {
            body.GlobalPosition=pose*new Vector3(0,.25f,13);body.ResetPhysicsInterpolation();
            for(int i=0;i<6;i++){await Frames(1);body.Velocity=Vector3.Down*3;body.MoveAndSlide();}
            Need(body.IsOnFloor(),"actual standing on base in front of ribs");
            for(int i=0;i<480&&(pose.AffineInverse()*body.Position).Z>-13;i++)
            {
                await Frames(1);body.Velocity=-pose.Basis.Z*5+Vector3.Down*3;body.MoveAndSlide();
                Need(body.IsOnFloor(),"actual continuous clear center path beneath ancient bone");
            }
            Need((pose.AffineInverse()*body.Position).Z<-12.95f&&Near(body.Position.Y,.13f,.08f),"actual full ossuary aisle traverse");ends.Add(body.Position);
            body.MotionMode=CharacterBody3D.MotionModeEnum.Floating;
            for(int i=0;i<5;i++)foreach(int side in new[]{-1,1})
            {
                var root=Point(i,side,0);body.Position=pose*new Vector3(0,.22f,root.Z);body.ResetPhysicsInterpolation();
                using var c=body.MoveAndCollide(pose.Basis.X*14*side);
                Need(c!=null&&Mathf.Abs((pose.AffineInverse()*body.Position).X)>4,"real root blocks original physical capsule path");ends.Add(body.Position);
            }
            return ends.ToArray();
        }
        finally{body.QueueFree();await Frames();}
    }
    // Matching format for existing scripts/blender/render_chronicle_vistas.py.
    // Actual geometry arrays, not any GPU framebuffer or generated proxy.
    static void Export(WorldArt w,string name)
    {
        static float[] V(Vector3 p)=>[p.X,p.Y,p.Z];
        static float[] C(Color p)=>[p.R,p.G,p.B,p.A];
        object Read(MeshInstance3D node,string role)
        {
            var material=node.MaterialOverride as BaseMaterial3D;
            var t=node.GlobalTransform;var surfaces=new List<object>();
            for(int i=0;i<node.Mesh!.GetSurfaceCount();i++)
            {
                using var a=node.Mesh.SurfaceGetArrays(i);
                var n=a[(int)Mesh.ArrayType.Normal];var c=a[(int)Mesh.ArrayType.Color];var idx=a[(int)Mesh.ArrayType.Index];
                surfaces.Add(new {
                    vertices=a[(int)Mesh.ArrayType.Vertex].AsVector3Array().Select(V).ToArray(),
                    normals=n.VariantType==Variant.Type.PackedVector3Array?n.AsVector3Array().Select(V).ToArray():Array.Empty<float[]>(),
                    colors=c.VariantType==Variant.Type.PackedColorArray?c.AsColorArray().Select(C).ToArray():Array.Empty<float[]>(),
                    indices=idx.VariantType==Variant.Type.PackedInt32Array?idx.AsInt32Array():Array.Empty<int>()
                });
            }
            return new {name=node.Name.ToString(),role,world=new{origin=V(t.Origin),basis=new[]{V(t.Basis.X),V(t.Basis.Y),V(t.Basis.Z)}},
                material=new{kind=node.MaterialOverride?.GetClass().ToString()??"none",vertexColorSrgb=material?.VertexColorIsSrgb??false,
                    vertexColorAlbedo=material?.VertexColorUseAsAlbedo??false,unshaded=material?.ShadingMode==BaseMaterial3D.ShadingModeEnum.Unshaded,
                    roughness=material?.Roughness??.88f,tint=C(material?.AlbedoColor??Colors.White)},surfaces};
        }
        var meshes=new List<object>{Read(Art(w),"landmark"),Read(Glow(w),"luminous")};
        foreach(var terrain in Block(w).GetChildren().OfType<MeshInstance3D>().Where(x=>x.Name.ToString()=="Windward"))
            meshes.Add(Read(terrain,"contextTerrain"));
        string output=Path.Combine(ProjectSettings.GlobalizePath("user://"),"native-ossuary-"+name);Directory.CreateDirectory(output);
        File.WriteAllText(Path.Combine(output,"MoonOssuary.json"),JsonSerializer.Serialize(new {schema="bleach-chronicle-native-v1",
            realm=2,id="MoonOssuary",site=V(SitePoint),meshes,limitations="Actual CPU native arrays; no Godot shader, framebuffer or other world instances."}));
        GD.Print("NATIVE MOON OSSUARY EXPORT "+output);
    }
    public override async void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/moon-ossuary-arch-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Moon Ossuary QA profile.");GetTree().Quit(1);return;}
        bool prior=MoonOssuaryArchArt.Enabled;
        try
        {
            Need(prior==OS.GetCmdlineUserArgs().Contains("moon-ossuary-arches"),"literal optional default off");
            MoonOssuaryArchArt.Enabled=false;
            var old=new WorldArt();AddChild(old);old.Build(2);old.Stream(SitePoint,Vector3.Zero);await Frames();
            var shape=Shapes(old);var lights=Lights(old);var oldArt=MeshData(Art(old));var glow=MeshData(Glow(old));
            var rays=Rays(old);var paths=await Paths(old);Export(old,"before");await Retire(old);
            MoonOssuaryArchArt.Enabled=true;
            var w=new WorldArt();AddChild(w);w.Build(2);w.Stream(SitePoint,Vector3.Zero);await Frames();Inspect(w,oldArt,glow);
            Need(shape.SequenceEqual(Shapes(w))&&lights.SequenceEqual(Lights(w)),"all exact original cell collision shapes/order and illumination");
            var next=Rays(w);var moves=await Paths(w);
            Need(next.Length==17&&next.Length==rays.Length&&next.Zip(rays).All(x=>x.First.Found==x.Second.Found&&(!x.First.Found||
                (x.First.At.DistanceTo(x.Second.At)<.004f&&x.First.Normal.DistanceTo(x.Second.Normal)<.004f&&x.First.ShapeName==x.Second.ShapeName))),
                "actual paired 10 bone contacts, 3 foundation, 3 site ground, 1 aisle ray");
            Need(moves.Length==11&&moves.Length==paths.Length&&moves.Zip(paths).All(x=>x.First.DistanceTo(x.Second)<.025f),
                "actual paired continuous aisle passage and all ten original root blockers");
            var previous=Art(w);var rebuilt=MeshData(previous);Export(w,"after");
            w.Stream(new(0,0,-1024),Vector3.Zero);await Frames(6);Need(!GodotObject.IsInstanceValid(previous),"actual remote district retirement");
            w.Stream(SitePoint,Vector3.Zero);await Frames(6);Inspect(w,oldArt,glow);
            Need(Same(rebuilt,MeshData(Art(w)))&&shape.SequenceEqual(Shapes(w))&&lights.SequenceEqual(Lights(w)),"actual deterministic native rebuild; no stale physical owner");
            await Retire(w);GD.Print("MOON OSSUARY ARCH PASS: ten continuous original curved half-rib volumes, 92 exact old convex/base/jaw colliders, untouched glow and foundation/foreground, 17 native rays and 11 actual capsule approaches/obstructions, true streamed retire/revisit. Native CPU export only; no GPU claim.");GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{MoonOssuaryArchArt.Enabled=prior;}
    }
}
