using Godot;
namespace Adventure;

public partial class BrokenOrreryArtCheck:Node3D
{
    static readonly Vector3 Center=new(-38,0,166);
    static readonly int[] columns=[0,1,2,5,6];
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
    static Vector3 Foot(int s,int i)
    {
        float a=(i+.5f)*Mathf.Pi/8;
        return new(Mathf.Sin(a)*s*20,0,Mathf.Cos(a)*20);
    }
    static float Height(int i)=>26-i*3.5f;
    static int Id(int s,int i)=>(s<0?0:10)+i;
    readonly record struct Hit(bool Found,Vector3 At,Vector3 Normal);
    Hit Ray(Vector3 from,Vector3 to)
    {
        using var q=PhysicsRayQueryParameters3D.Create(from,to,1);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count==0?default:new(true,hit["position"].AsVector3(),hit["normal"].AsVector3());
    }
    Hit[] Rays()
    {
        var r=new List<Hit>{Ray(Center+Vector3.Up*8,Center-Vector3.Up*3)};
        foreach(var axis in new[]{Vector3.Left,Vector3.Right,Vector3.Forward,Vector3.Back})
        {
            var p=Center+axis*22;
            r.Add(Ray(Center+Vector3.Up*1.2f,p+Vector3.Up*1.2f));
            r.Add(Ray(p+Vector3.Up*6,p-Vector3.Up*3));
        }
        foreach(int s in new[]{-1,1})
        foreach(int i in columns)
            r.Add(Ray(Center+Vector3.Up*1.5f,Center+Foot(s,i)+Vector3.Up*1.5f));
        foreach(int i in new[]{0,6})
            r.Add(Ray(Center+Vector3.Up*.6f,Center+Foot(1,i)+Vector3.Up*.6f));
        r.Add(Ray(Center+Vector3.Up*36,Center+Foot(1,0)*1.1f+Vector3.Up*36));
        r.Add(Ray(Center+Vector3.Up*8.5f,Center+Foot(1,6)*1.1f+Vector3.Up*8.5f));
        return r.ToArray();
    }
    async Task<Vector3[]> Travel()
    {
        var capsule=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        capsule.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(capsule);await Frames();
        var ends=new List<Vector3>();
        void Move(Vector3 p,Vector3 d,bool blocked,string name)
        {
            capsule.GlobalPosition=p;capsule.ResetPhysicsInterpolation();
            using var contact=capsule.MoveAndCollide(d);
            Need((contact!=null)==blocked&&(blocked||capsule.GlobalPosition.DistanceTo(p+d)<.008f),
                $"old actual observatory {name} route mismatch: {capsule.GlobalPosition}");
            ends.Add(capsule.GlobalPosition);
        }
        Move(Center+Vector3.Left*22+Vector3.Up*.12f,Vector3.Right*44,false,"east-west open approach");
        Move(Center+Vector3.Forward*22+Vector3.Up*.12f,Vector3.Back*44,false,"north-south open approach");
        Move(Center+Vector3.Up*8,Vector3.Down*12,true,"ritual floor landing");
        Need(Mathf.Abs(ends[^1].Y)<.04f,"actual original flat station");
        foreach(int i in new[]{0,6})Move(Center+Vector3.Up*.12f,Foot(1,i)*1.1f,true,"original solid plinth");
        Move(Center+Vector3.Up*36,Foot(1,0)*1.1f,false,"clear air above crown");
        Move(Center+Vector3.Up*8.5f,Foot(1,6)*1.1f,false,"original flight above broken post");
        capsule.QueueFree();await Frames();return ends.ToArray();
    }
    static string Shape(Shape3D? s)=>s switch
    {
        BoxShape3D b=>"box:"+b.Size,CylinderShape3D cy=>"cylinder:"+cy.Height+":"+cy.Radius,
        ConvexPolygonShape3D cv=>"convex:"+string.Join(";",cv.Points),
        ConcavePolygonShape3D cc=>"tri:"+string.Join(";",cc.GetFaces()),
        SphereShape3D a=>"sphere:"+a.Radius,CapsuleShape3D cp=>"capsule:"+cp.Height+":"+cp.Radius,
        _=>s?.GetClass().ToString()??"null"
    };
    static (Transform3D,string,bool)[] Shapes(StaticBody3D b)=>b.GetChildren().OfType<CollisionShape3D>()
        .Select(c=>(c.Transform,Shape(c.Shape),c.Disabled)).ToArray();
    static StaticBody3D Site(WorldArt w)=>w.GetNode<StaticBody3D>("Block_0_1");
    static int Instances(StaticBody3D b)=>b.GetChildren().OfType<MultiMeshInstance3D>().Sum(m=>m.Multimesh.InstanceCount);
    static int Glow(StaticBody3D b)=>b.GetChildren().OfType<MultiMeshInstance3D>().Where(m=>
        (m.Multimesh.Mesh as PrimitiveMesh)?.Material is ShaderMaterial sh&&sh.Shader.Code.Contains("dark*1.34"))
        .Sum(m=>m.Multimesh.InstanceCount);
    static (Vector3[],Vector3[],int[]) Dune(StaticBody3D b)
    {
        var dune=b.GetNode<MeshInstance3D>("Windward");
        using var ar=dune.Mesh!.SurfaceGetArrays(0);
        return(ar[(int)Mesh.ArrayType.Vertex].AsVector3Array(),ar[(int)Mesh.ArrayType.Normal].AsVector3Array(),
            ar[(int)Mesh.ArrayType.Index].AsInt32Array());
    }
    static bool Same((Vector3[],Vector3[],int[]) a,(Vector3[],Vector3[],int[]) b)=>
        a.Item1.SequenceEqual(b.Item1)&&a.Item2.SequenceEqual(b.Item2)&&a.Item3.SequenceEqual(b.Item3);
    static (Color,float,Color,float,float) Environment(WorldArt world)
    {
        var sun=world.GetChildren().OfType<DirectionalLight3D>().Single();
        var env=world.GetChildren().OfType<WorldEnvironment>().Single().Environment!;
        return(sun.LightColor,sun.LightEnergy,env.AmbientLightColor,env.AmbientLightEnergy,env.FogDensity);
    }
    static string[] Instrument(StaticBody3D block)
    {
        var axis=Center+new Vector3(0,16,1);
        var rings=block.GetChildren().OfType<MeshInstance3D>()
            .Where(n=>n.Mesh is TorusMesh&&n.Position.DistanceTo(axis)<.001f).ToArray();
        Need(rings.Length==3,"actual original three moving brass rings");
        var owners=new List<string>();
        for(int i=0;i<3;i++)
        {
            var m=rings[i];var torus=(TorusMesh)m.Mesh!;var sh=(ShaderMaterial)m.MaterialOverride!;
            float r=12-i*2.52f;float inclination=.52f+i*.53f,speed=i==1?-.24f:.127f+i*.068f,phase=i*.87f;
            Need(Mathf.Abs(torus.InnerRadius-(r-.21f))<.0001f&&Mathf.Abs(torus.OuterRadius-(r+.21f))<.0001f&&
                torus.Rings==112&&torus.RingSegments==8&&m.CustomAabb==new Aabb(new(-13,-13,-13),new(26,26,26))&&
                m.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off&&
                Mathf.Abs(sh.GetShaderParameter("inclination").AsSingle()-inclination)<.0001f&&
                Mathf.Abs(sh.GetShaderParameter("speed").AsSingle()-speed)<.0001f&&
                Mathf.Abs(sh.GetShaderParameter("phase").AsSingle()-phase)<.0001f&&
                sh.Shader.Code.Contains("phase+TIME*speed")&&sh.Shader.Code.Contains("discard"),
                "actual old gimbal ring mesh/animation parameters unchanged");
            owners.Add($"{m.Transform}|{torus.InnerRadius}|{torus.OuterRadius}|{inclination}|{speed}|{phase}|{sh.GetShaderParameter("alloy")}|{sh.Shader.Code}");
        }
        var eclipse=block.GetChildren().OfType<MeshInstance3D>().Single(n=>n.Position.DistanceTo(axis)<.001f&&n.Mesh is SphereMesh);
        var sphere=(SphereMesh)eclipse.Mesh!;var finish=(ShaderMaterial)eclipse.MaterialOverride!;
        Need(sphere.Radius==4.2f&&sphere.Height==8.4f&&sphere.RadialSegments==48&&sphere.Rings==24&&
            finish.Shader.Code.Contains("NORMAL.y*14."),"actual original eclipse owner");
        owners.Add($"{eclipse.Transform}|{finish.Shader.Code}");
        var dust=block.GetChildren().OfType<CpuParticles3D>().Single(n=>n.Position.DistanceTo(Center+new Vector3(0,13,.9f))<.001f);
        var light=block.GetChildren().OfType<OmniLight3D>().Single(n=>n.Position.DistanceTo(Center+new Vector3(0,5,1))<.001f);
        Need(dust.Amount==104&&Math.Abs(dust.Lifetime-3.6)<.0001&&
            light.LightColor.IsEqualApprox(new Color("ffc070"))&&Mathf.Abs(light.LightEnergy-4.1f)<.0001f&&light.OmniRange==14,
            "actual original orrery drift and lamp");
        owners.Add($"{dust.Transform}|{dust.Amount}|{dust.Lifetime}|{dust.Direction}|{dust.InitialVelocityMin}|{dust.InitialVelocityMax}|{light.Transform}|{light.LightColor}|{light.LightEnergy}|{light.OmniRange}");
        return owners.ToArray();
    }
    readonly record struct Geometry(Vector3[] V,Vector3[] N,Color[] C,Vector2[] T);
    static bool Same(Geometry a,Geometry b)=>a.V.SequenceEqual(b.V)&&a.N.SequenceEqual(b.N)&&a.C.SequenceEqual(b.C)&&a.T.SequenceEqual(b.T);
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
        Need(edges.Values.All(c=>c==2),"actual observatory shell not continuously welded");
        return edges.Count;
    }
    static (MeshInstance3D Mesh,Geometry Art) Inspect(WorldArt w,int oldParts,int oldMeshes)
    {
        var block=Site(w);var m=block.GetNode<MeshInstance3D>("BrokenOrreryObservatory");
        Need(block.GetChildren().OfType<MeshInstance3D>().Count()==oldMeshes+1&&oldParts-Instances(block)==57&&
            w.FindChildren("BrokenOrreryObservatory","MeshInstance3D",true,false).Count==1&&
            m.Position==Center&&m.Mesh is ArrayMesh&&m.Mesh.GetSurfaceCount()==1&&m.GetChildCount()==0&&
            m.CastShadow==GeometryInstance3D.ShadowCastingSetting.On,$"actual one new mesh, old parts {oldParts}->{Instances(block)}");
        if(WorldArt.HuecoBoneArt)
            Need(m.MaterialOverride is ShaderMaterial sh&&sh.Shader.Code.Contains("float runoff=")&&
                block.GetChildren().OfType<MultiMeshInstance3D>().Any(n=>(n.Multimesh.Mesh as PrimitiveMesh)?.Material==m.MaterialOverride),
                "actual same bone stone plaster material");
        else Need(m.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,VertexColorIsSrgb:false},"original blue linear pigment");
        using var ar=m.Mesh!.SurfaceGetArrays(0);
        var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();var n=ar[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var c=ar[(int)Mesh.ArrayType.Color].AsColorArray();var t=ar[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        Need(v.Length==5120*3&&v.Length==n.Length&&v.Length==c.Length&&v.Length==t.Length,
            $"actual observatory triangle count {v.Length/3}");
        for(int i=0;i<v.Length;i+=3)
            Need(float.IsFinite(v[i].X+v[i].Y+v[i].Z)&&float.IsFinite(v[i+1].X+v[i+1].Y+v[i+1].Z)&&
                float.IsFinite(v[i+2].X+v[i+2].Y+v[i+2].Z)&&
                (v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(n[i])<-.98f,"actual ruin winding/normal");
        Vector3[] Group(int part,int id)=>Enumerable.Range(0,v.Length).Where(k=>t[k]==new Vector2(part,id)).Select(k=>v[k]).ToArray();
        foreach(int side in new[]{-1,1})
        foreach(int i in columns)
        {
            float h=Height(i);var foot=Foot(side,i);int id=Id(side,i);
            var column=Group(0,id);var local=column.Select(p=>p-foot).ToArray();
            Need(column.Length==448*3&&Closed(column)==672&&local.All(p=>Mathf.Abs(p.X)<2.201f&&Mathf.Abs(p.Z)<2.201f&&
                p.Y>=-.001f&&p.Y<=h+.001f)&&local.Any(p=>Mathf.Abs(p.Y-h)<.001f),
                $"actual original column/base envelope {side}/{i}");
            Need(local.Any(p=>Mathf.Abs(p.X-.27f)<.002f&&Mathf.Abs(p.Z-1.42f)<.002f&&p.Y>h*.15f&&p.Y<h*.79f)&&
                local.Any(p=>Mathf.Abs(p.X+.27f)<.002f&&Mathf.Abs(p.Z+1.42f)<.002f&&p.Y>h*.15f&&p.Y<h*.79f),
                "actual dimensional negative meridian channel, not flat sticker");
            if(i==0)
            {
                var crown=Group(1,id);var cap=Group(3,id);
                var root=foot+Vector3.Up*h;var tip=foot+new Vector3(1.3f*side,h+7,0);
                Need(crown.Length==48*3&&Closed(crown)==72&&crown.Any(p=>p.DistanceTo(root)<.002f)&&
                    crown.Any(p=>p.DistanceTo(tip)<.002f)&&cap.Length==32*3&&Closed(cap)==48&&
                    cap.All(p=>Mathf.Abs(p.X-foot.X)<=1.806f&&Mathf.Abs(p.Z-foot.Z)<=1.806f&&
                        Mathf.Abs(p.Y-(h+1))<.141f),"actual old monumental crown/collar and mineral endpoints");
            }
            if(i>2)
            for(int k=0;k<3;k++)
            {
                var frag=Group(2,id*3+k);var p=foot+new Vector3(side*k*.55f,h+2.58f+3.68f*k,.61f*k);
                var size=new Vector3(2.93f-k*.51f,1.83f,2.55f);var basis=new Basis(Vector3.Back,side*.26f*(k+1));
                var q=frag.Select(a=>basis.Transposed()*(a-p)).ToArray();
                Need(frag.Length==32*3&&Closed(frag)==48&&q.All(a=>Mathf.Abs(a.X)<=size.X*.5f+.002f&&
                    Mathf.Abs(a.Y)<=size.Y*.5f+.002f&&Mathf.Abs(a.Z)<=size.Z*.5f+.002f)&&
                    q.Select(a=>Mathf.RoundToInt(a.Y*1000)).Distinct().Count()>8,
                    "actual jagged closed broken fragment in original float/rotation envelope");
            }
        }
        var cross=Group(4,0);
        Need(cross.Length==96*3&&Closed(cross)==144&&cross.All(p=>Mathf.Abs(p.X)<4.001f&&
            Mathf.Abs(p.Y-23.57f)<.871f&&Mathf.Abs(p.Z-19.63f)<1.271f),"actual old lintel envelope");
        GD.Print($"BROKEN ORRERY native {v.Length/3} structural tris, 10 recessed piers, 12 fractured suspended pieces, original parts {oldParts}->{Instances(block)}.");
        return(m,new(v,n,c,t));
    }
    public override async void _Ready()
    {
        bool prior=BrokenOrreryArt.Enabled;
        try
        {
            var station=DistrictLife.All[2].Station;
            Need(station.Name=="Broken Orrery"&&station.X==-38&&station.Z==166&&station.Radius==5&&station.Contains(-38,0,166),
                "actual original earned station");
            BrokenOrreryArt.Enabled=false;
            var old=new WorldArt();AddChild(old);old.Build(2);old.Stream(Center,Vector3.Zero);await Frames(6);
            var block=Site(old);var shape=Shapes(block);var dune=Dune(block);var instrument=Instrument(block);var env=Environment(old);
            int parts=Instances(block),meshes=block.GetChildren().OfType<MeshInstance3D>().Count(),glow=Glow(block);
            Need(glow>0&&old.FindChildren("BrokenOrreryObservatory","MeshInstance3D",true,false).Count==0,"literal classic observatory");
            var rays=Rays();var walk=await Travel();
            Need(rays.Length==23&&rays[0].Found&&Enumerable.Range(0,4).All(i=>!rays[1+2*i].Found&&rays[2+2*i].Found)&&
                rays.Skip(9).Take(12).All(h=>h.Found)&&!rays[21].Found&&!rays[22].Found,"actual old route/solid pillars and flight controls");
            await DrainAudio(old);old.QueueFree();await Frames(6);

            BrokenOrreryArt.Enabled=true;
            var w=new WorldArt();AddChild(w);w.Build(2);w.Stream(Center,Vector3.Zero);await Frames(6);
            var art=Inspect(w,parts,meshes);
            Need(shape.SequenceEqual(Shapes(Site(w)))&&Same(dune,Dune(Site(w)))&&instrument.SequenceEqual(Instrument(Site(w)))&&
                glow==Glow(Site(w))&&Environment(w)==env&&station==DistrictLife.All[2].Station,
                "exact old terrain, solid piers/base, animated ring/eclipses and lamp/quest state");
            Need(rays.Zip(Rays()).All(p=>p.First.Found==p.Second.Found&&(!p.First.Found||
                p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f))&&
                walk.Zip(await Travel()).All(p=>p.First.DistanceTo(p.Second)<.003f),
                "actual 23 original rays or seven physical station paths diverged");
            var resource=art.Mesh.Mesh;
            w.Stream(new(640,0,-640),Vector3.Zero);await Frames(6);
            Need(!GodotObject.IsInstanceValid(art.Mesh),"actual orrery mesh escaped streamed block");
            w.Stream(Center,Vector3.Zero);await Frames(6);var rebuilt=Inspect(w,parts,meshes);
            Need(rebuilt.Mesh.Mesh==resource&&Same(art.Art,rebuilt.Art)&&shape.SequenceEqual(Shapes(Site(w)))&&
                instrument.SequenceEqual(Instrument(Site(w))),"actual cached mesh, unchanged instrument and collider revisit");
            await DrainAudio(w);w.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(rebuilt.Mesh),"actual orrery escaped realm retirement");
            GD.Print("PASS Broken Orrery: 23 actual rays/7 capsule routes, exact old station, terrain, moving rings/eclipse/light, and one cached sculpted original stone mesh. NO GPU claim.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{BrokenOrreryArt.Enabled=prior;}
    }
}
