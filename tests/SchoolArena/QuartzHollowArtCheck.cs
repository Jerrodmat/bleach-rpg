using Godot;
namespace Adventure;

public partial class QuartzHollowArtCheck:Node3D
{
    static readonly Vector3 Center=new(-38,0,-41);
    static readonly Vector3[] roots=[new(-48,0,-53),new(-24,0,-28),new(-54,0,-23),new(-20,0,-57)];
    static readonly float[] scales=[2.12f,1.42f,.98f,.7f];
    static void Need(bool ok,string why){if(!ok)throw new Exception(why);}
    async Task Frames(int n=5){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    async Task DrainAudio(Node owner)
    {
        foreach(var p in owner.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>())
        {p.Stop();p.Stream=null;}
        foreach(var p in owner.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>())
        {p.Stop();p.Stream=null;}
        ulong began=Time.GetTicksMsec();int n=0;
        do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);n++;}
        while(n<4||Time.GetTicksMsec()-began<250);
    }
    static Vector3 Dir(float index)=>new(Mathf.Cos(index*Mathf.Tau/19),0,Mathf.Sin(index*Mathf.Tau/19));
    static (Vector3 Root,Vector3 Tip,float Width) Crystal(int i)
    {
        var dir=Dir(i);var root=Center+dir*(8+1.3f*Mathf.Sin(i*8));
        float h=.57f+.28f*(i%4);if(i is 8 or 14 or 16)h*=3.2f;
        return(root,root+dir*.45f+Vector3.Up*h,.62f+h*.18f);
    }
    readonly record struct Hit(bool Found,Vector3 At,Vector3 Normal);
    Hit Ray(Vector3 from,Vector3 to)
    {
        using var q=PhysicsRayQueryParameters3D.Create(from,to,1);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count==0?default:new(true,hit["position"].AsVector3(),hit["normal"].AsVector3());
    }
    Hit[] Rays()
    {
        var hits=new List<Hit>{Ray(Center+Vector3.Up*5,Center-Vector3.Up*3)};
        foreach(float i in new[]{2f,11.5f})
        {
            var axis=Dir(i);
            hits.Add(Ray(Center+Vector3.Up*1.2f,Center+axis*12+Vector3.Up*1.2f));
            hits.Add(Ray(Center+axis*12+Vector3.Up*5,Center+axis*12-Vector3.Up*3));
        }
        foreach(int i in new[]{8,14,16})
        {
            var c=Crystal(i);
            hits.Add(Ray(Center+Vector3.Up*.55f,c.Root+Dir(i)*.4f+Vector3.Up*.55f));
        }
        for(int tree=0;tree<4;tree++)
        {
            var p=roots[tree]+Vector3.Right*(scales[tree]*.18f)+Vector3.Up*1.2f;
            hits.Add(Ray(p-Vector3.Right*2.8f,p));
        }
        hits.Add(Ray(Center+Vector3.Up*6.5f,Center+Dir(14)*12+Vector3.Up*6.5f));
        return hits.ToArray();
    }
    async Task<Vector3[]> Travel()
    {
        var capsule=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        capsule.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(capsule);await Frames();
        var ends=new List<Vector3>();
        void Move(Vector3 at,Vector3 delta,bool blocked,string label)
        {
            capsule.GlobalPosition=at;capsule.ResetPhysicsInterpolation();
            using var contact=capsule.MoveAndCollide(delta);
            Need((contact!=null)==blocked&&(blocked||capsule.GlobalPosition.DistanceTo(at+delta)<.008f),
                $"actual old {label} path mismatch: {capsule.GlobalPosition}");
            ends.Add(capsule.GlobalPosition);
        }
        foreach(float i in new[]{2f,11.5f})
        {
            var axis=Dir(i);
            Move(Center+Vector3.Up*.12f,axis*12,false,"clear ritual gap outward");
            Move(Center+axis*12+Vector3.Up*.12f,-axis*12,false,"clear ritual gap inward");
        }
        Move(Center+Vector3.Up*6,Vector3.Down*10,true,"existing clearing landing");
        Need(Mathf.Abs(ends[^1].Y)<.035f,"existing flat actual quest floor");
        Move(Center+Vector3.Up*.12f,Dir(14)*12,true,"original tallest crystal collider");
        Need(ends[^1].DistanceTo(Center)>5&&ends[^1].DistanceTo(Center)<11,"original ring blocks at its existing radius");
        Move(Center+Vector3.Up*6.5f,Dir(14)*12,false,"flight over original ring");
        capsule.QueueFree();await Frames();return ends.ToArray();
    }
    static string Shape(Shape3D? s)=>s switch
    {
        BoxShape3D b=>"box:"+b.Size,CylinderShape3D cy=>"cylinder:"+cy.Height+":"+cy.Radius,
        ConvexPolygonShape3D cv=>"convex:"+string.Join(";",cv.Points),
        ConcavePolygonShape3D cc=>"tri:"+string.Join(";",cc.GetFaces()),
        SphereShape3D a=>"sphere:"+a.Radius,CapsuleShape3D cap=>"capsule:"+cap.Height+":"+cap.Radius,
        _=>s?.GetClass().ToString()??"null"
    };
    static (Transform3D,string,bool)[] Shapes(StaticBody3D block)=>block.GetChildren().OfType<CollisionShape3D>()
        .Select(c=>(c.Transform,Shape(c.Shape),c.Disabled)).ToArray();
    static int Instances(StaticBody3D b)=>b.GetChildren().OfType<MultiMeshInstance3D>().Sum(m=>m.Multimesh.InstanceCount);
    static StaticBody3D Core(WorldArt w)=>w.GetNode<StaticBody3D>("Architecture");
    static (Vector3[],Vector3[],int[]) Dune(StaticBody3D b)
    {
        var dune=b.GetNode<MeshInstance3D>("Windward");
        using var ar=dune.Mesh!.SurfaceGetArrays(0);
        return(ar[(int)Mesh.ArrayType.Vertex].AsVector3Array(),ar[(int)Mesh.ArrayType.Normal].AsVector3Array(),
            ar[(int)Mesh.ArrayType.Index].AsInt32Array());
    }
    static bool Same((Vector3[],Vector3[],int[]) a,(Vector3[],Vector3[],int[]) b)=>
        a.Item1.SequenceEqual(b.Item1)&&a.Item2.SequenceEqual(b.Item2)&&a.Item3.SequenceEqual(b.Item3);
    static (Color,float,Color,float,float) Lights(WorldArt world)
    {
        var sun=world.GetChildren().OfType<DirectionalLight3D>().Single();
        var env=world.GetChildren().OfType<WorldEnvironment>().Single().Environment!;
        return(sun.LightColor,sun.LightEnergy,env.AmbientLightColor,env.AmbientLightEnergy,env.FogDensity);
    }
    readonly record struct Geometry(Vector3[] V,Vector3[] N,Color[] C,Vector2[] T);
    static bool Same(Geometry a,Geometry b)=>a.V.SequenceEqual(b.V)&&a.N.SequenceEqual(b.N)&&a.C.SequenceEqual(b.C)&&a.T.SequenceEqual(b.T);
    static Geometry Data(MeshInstance3D model,int triangles)
    {
        Need(model.Mesh is ArrayMesh&&model.Mesh.GetSurfaceCount()==1&&model.GetChildCount()==0,"actual bounded single mesh");
        using var ar=model.Mesh!.SurfaceGetArrays(0);
        var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();var n=ar[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var c=ar[(int)Mesh.ArrayType.Color].AsColorArray();var t=ar[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        Need(v.Length==triangles*3&&v.Length==n.Length&&v.Length==c.Length&&v.Length==t.Length,
            $"actual {model.Name} triangle budget {v.Length/3}");
        for(int i=0;i<v.Length;i+=3)
            Need(float.IsFinite(v[i].X+v[i].Y+v[i].Z)&&float.IsFinite(v[i+1].X+v[i+1].Y+v[i+1].Z)&&
                float.IsFinite(v[i+2].X+v[i+2].Y+v[i+2].Z)&&
                (v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(n[i])<-.98f,"actual quartz face winding normal");
        return new(v,n,c,t);
    }
    static int Closed(Vector3[] vertices)
    {
        string Key(Vector3 p)=>$"{Mathf.RoundToInt(p.X*10000)},{Mathf.RoundToInt(p.Y*10000)},{Mathf.RoundToInt(p.Z*10000)}";
        var edges=new Dictionary<string,int>();
        for(int i=0;i<vertices.Length;i+=3)
        for(int j=0;j<3;j++)
        {
            string a=Key(vertices[i+j]),b=Key(vertices[i+(j+1)%3]);
            string e=string.CompareOrdinal(a,b)<0?a+"|"+b:b+"|"+a;
            edges[e]=edges.GetValueOrDefault(e)+1;
        }
        Need(edges.Values.All(c=>c==2),"actual mineral facets are not a closed welded shell");
        return edges.Count;
    }
    static (MeshInstance3D Body,MeshInstance3D Glint,Geometry B,Geometry G) Inspect(WorldArt w,int oldParts,int oldMeshes)
    {
        var core=Core(w);var body=core.GetNode<MeshInstance3D>("QuartzHollowFacets");var glow=core.GetNode<MeshInstance3D>("QuartzHollowMineralThroats");
        Need(core.GetChildren().OfType<MeshInstance3D>().Count()==oldMeshes+2&&oldParts-Instances(core)==182&&
            w.FindChildren("QuartzHollow*","MeshInstance3D",true,false).Count==2&&body.Position==Vector3.Zero&&
            glow.Position==Vector3.Zero&&body.CastShadow==GeometryInstance3D.ShadowCastingSetting.On&&
            glow.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off,"actual original 182 instanced cones replaced by two bounded core meshes");
        if(WorldArt.HuecoBoneArt)
            Need(body.MaterialOverride is ShaderMaterial sh&&sh.Shader.Code.Contains("float runoff=")&&
                core.GetChildren().OfType<MultiMeshInstance3D>().Any(m=>(m.Multimesh.Mesh as PrimitiveMesh)?.Material==body.MaterialOverride),
                "actual same existing moon-ash bone stone material instance");
        else Need(body.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,VertexColorIsSrgb:false},
            "exact old blue legacy palette linear vertex finish");
        Need(glow.MaterialOverride is StandardMaterial3D g&&g.ShadingMode==BaseMaterial3D.ShadingModeEnum.Unshaded&&
            g.AlbedoColor.IsEqualApprox(new Color(WorldArt.HuecoBoneArt?"b9e3e5":"83e5ff").Darkened(.42f)),
            "quiet inset glint matches actual active realm palette");
        var b=Data(body,8844);var throats=Data(glow,18);
        Vector3[] Group(Geometry a,int tag,int index)=>Enumerable.Range(0,a.V.Length).Where(i=>a.T[i]==new Vector2(tag,index)).Select(i=>a.V[i]).ToArray();
        for(int tree=0;tree<4;tree++)
        {
            var trunk=roots[tree]-Vector3.Up*(scales[tree]*.48f);
            var tags=b.T.Where(t=>t.X==tree).Select(t=>t.Y).Distinct().Order().ToArray();
            Need(tags.SequenceEqual(Enumerable.Range(0,42).Select(i=>(float)i)),"actual original branch path count/seed identity");
            for(int i=0;i<42;i++)Need(Group(b,tree,i).Length==48*3,"actual full faceted branch segment");
            Need(Closed(Group(b,tree,0))==72,"actual tree trunk faceted closed shell");
            Need(Group(b,tree,0).Any(p=>p.DistanceTo(trunk)<.001f)&&
                Group(b,tree,2).Any(p=>p.DistanceTo(trunk+new Vector3(.2f,13.9f,1)*scales[tree])<.001f),
                "actual old rooted centerline and dramatic canopy endpoint");
        }
        for(int i=0;i<19;i++)
        {
            var points=Group(b,4,i);
            if(i is 1 or 2 or 3 or 11 or 12){Need(points.Length==0,"actual original walk-in gap closed");continue;}
            var c=Crystal(i);var axis=(c.Tip-c.Root).Normalized();float len=c.Root.DistanceTo(c.Tip);
            float T(Vector3 p)=>(p-c.Root).Dot(axis)/len;
            float R(Vector3 p)=>(p-c.Root.Lerp(c.Tip,T(p))).Length()/c.Width;
            Need(points.All(p=>T(p)>=-.001f&&T(p)<=1.001f&&R(p)<=.501f),
                $"actual original crystal centerline/width envelope {i}");
            if(i is not (8 or 14 or 16))
            {
                Need(points.Length==48*3&&points.Any(p=>p.DistanceTo(c.Tip)<.001f)&&Closed(points)==72,
                    "actual original short faceted terminated crystal");
                Need(Group(throats,4,i).Length==0,"non-singing crystal got new glow");
                continue;
            }
            float mouth=i switch{8=>.135f,14=>.165f,_=>.118f};
            var rim=points.Where(p=>Mathf.Abs(T(p)-1)<.001f).ToArray();
            Need(points.Length==84*3&&rim.Length>30&&Closed(points)==126&&
                rim.All(p=>R(p)>mouth-.001f)&&rim.Any(p=>Mathf.Abs(R(p)-mouth)<.001f)&&
                rim.Any(p=>Mathf.Abs(R(p)-.235f)<.001f)&&
                points.Any(p=>Mathf.Abs(T(p)-.67f)<.001f&&R(p)<.001f),
                "actual open aperture / deep closed throat on existing singing crystal");
            var inset=Group(throats,4,i);
            Need(inset.Length==6*3&&inset.All(p=>Mathf.Abs(T(p)-.695f)<.001f&&R(p)<=mouth*.46f+.001f),
                "actual inset mineral sits below open throat and inside its radius");
        }
        Need(b.C.Distinct().Count()>18,"actual readable mineral pigment facets");
        GD.Print($"QUARTZ HOLLOW native {b.V.Length/3} facets + {throats.V.Length/3} inset tris, old primitive parts {oldParts}->{Instances(core)}.");
        return(body,glow,b,throats);
    }
    public override async void _Ready()
    {
        bool prior=QuartzHollowArt.Enabled;
        try
        {
            QuartzHollowArt.Enabled=false;
            var old=new WorldArt();AddChild(old);old.Build(2);await Frames(6);
            var core=Core(old);var shapes=Shapes(core);var dune=Dune(core);var lights=Lights(old);
            int parts=Instances(core),meshes=core.GetChildren().OfType<MeshInstance3D>().Count();
            Need(old.FindChildren("QuartzHollow*","MeshInstance3D",true,false).Count==0&&RealmVisits.For(2)[0].Point==Center,
                "literal classic first Rain Song location");
            var rays=Rays();var travel=await Travel();
            Need(rays.Length==13&&rays[0].Found&&!rays[1].Found&&rays[2].Found&&!rays[3].Found&&rays[4].Found&&
                rays.Skip(5).Take(7).All(h=>h.Found)&&!rays[12].Found,"actual original ritual/crystal/root/flight ray controls");
            await DrainAudio(old);old.QueueFree();await Frames(6);
            QuartzHollowArt.Enabled=true;
            var w=new WorldArt();AddChild(w);w.Build(2);await Frames(6);
            var art=Inspect(w,parts,meshes);
            Need(shapes.SequenceEqual(Shapes(Core(w)))&&Same(dune,Dune(Core(w)))&&Lights(w)==lights&&
                RealmVisits.For(2)[0].Point==Center,
                "exact old Hueco core terrain, colliders, palette light and ritual point");
            Need(rays.Zip(Rays()).All(p=>p.First.Found==p.Second.Found&&(!p.First.Found||
                p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f))&&
                travel.Zip(await Travel()).All(p=>p.First.DistanceTo(p.Second)<.003f),
                "actual 13 original rays or 7 physical ritual-gap/landing/ring/air paths changed");
            var m=art.Body.Mesh;var glow=art.Glint.Mesh;
            w.Stream(new(640,0,640),Vector3.Zero);await Frames(6);
            Need(GodotObject.IsInstanceValid(art.Body)&&GodotObject.IsInstanceValid(art.Glint)&&
                w.FindChildren("QuartzHollow*","MeshInstance3D",true,false).Count==2,"actual permanent core mesh ownership");
            w.Stream(Center,Vector3.Zero);await Frames(6);
            Need(Same(art.B,Data(art.Body,8844))&&Same(art.G,Data(art.Glint,18)),"actual original core geometry stable on return");
            await DrainAudio(w);w.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(art.Body)&&!GodotObject.IsInstanceValid(art.Glint),"actual quartz nodes escaped realm retirement");
            var again=new WorldArt();AddChild(again);again.Build(2);await Frames(6);var rebuilt=Inspect(again,parts,meshes);
            Need(rebuilt.Body.Mesh==m&&rebuilt.Glint.Mesh==glow&&Same(art.B,rebuilt.B)&&Same(art.G,rebuilt.G)&&
                shapes.SequenceEqual(Shapes(Core(again)))&&Same(dune,Dune(Core(again))),"actual deterministic cached quartz rebuild");
            await DrainAudio(again);again.QueueFree();await Frames(6);
            GD.Print("PASS QUARTZ first Rain Song: actual 13 rays, 7 physical paths, original 4 tree roots and 14 crystals, 3 real apertures, same terrain/quest/active palette, two cached surfaces. NO GPU screenshot claim.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{QuartzHollowArt.Enabled=prior;}
    }
}
