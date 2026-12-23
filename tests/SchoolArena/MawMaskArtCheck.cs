using Godot;
namespace Adventure;

public partial class MawMaskArtCheck:Node3D
{
    static readonly Vector3 Center=new(-90,0,38);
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
    static Vector3 P(float x,float y,float z)=>Center+new Vector3(x,y,z);
    static Vector3 Horn(int s,float t)=>new(s*(9+12*Mathf.Sin(t*2.34f)),18+18*t*t,19-7*t);
    readonly record struct Hit(bool Found,Vector3 At,Vector3 Normal);
    Hit Ray(Vector3 from,Vector3 to)
    {
        using var q=PhysicsRayQueryParameters3D.Create(from,to,1);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count==0?default:new(true,hit["position"].AsVector3(),hit["normal"].AsVector3());
    }
    Hit[] Rays()
    {
        var hits=new List<Hit>{Ray(P(0,7,0),P(0,-4,0))};
        foreach(var axis in new[]{Vector3.Right,Vector3.Left,Vector3.Forward,Vector3.Back})
        {
            var at=Center+axis*11;
            hits.Add(Ray(at+Vector3.Up*5,at-Vector3.Up*4));
        }
        hits.Add(Ray(P(-13,1.2f,0),P(13,1.2f,0)));
        hits.Add(Ray(P(0,1.2f,-13),P(0,1.2f,12)));
        hits.Add(Ray(P(0,1,8),P(0,1,20)));
        hits.Add(Ray(P(0,9,8),P(0,9,20)));
        foreach(int s in new[]{-1,1})hits.Add(Ray(P(s*11,7,8),P(s*11,7,20)));
        hits.Add(Ray(P(0,42,8),P(0,42,25)));
        foreach(int s in new[]{-1,1})hits.Add(Ray(P(0,1.2f,12.4f),P(s*25,1.2f,12.4f)));
        return hits.ToArray();
    }
    async Task<Vector3[]> Travel()
    {
        var capsule=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        capsule.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(capsule);await Frames();
        var ends=new List<Vector3>();
        void Move(Vector3 p,Vector3 d,bool blocked,string label)
        {
            capsule.GlobalPosition=p;capsule.ResetPhysicsInterpolation();
            using var contact=capsule.MoveAndCollide(d);
            Need((contact!=null)==blocked&&(blocked||capsule.GlobalPosition.DistanceTo(p+d)<.008f),
                $"actual old Maw Basin {label} path mismatch: {capsule.GlobalPosition}");
            ends.Add(capsule.GlobalPosition);
        }
        Move(P(-13,.12f,0),Vector3.Right*26,false,"cross combat field");
        Move(P(0,.12f,-13),Vector3.Back*25,false,"approach old combat front");
        Move(P(0,.12f,12),Vector3.Forward*25,false,"retreat across field");
        Move(P(0,8,0),Vector3.Down*12,true,"old field floor landing");
        Need(Mathf.Abs(ends[^1].Y)<.035f,"actual original flat danger field");
        Move(P(0,.12f,8),Vector3.Back*15,true,"original lower jaw physical obstacle");
        Move(P(0,9,8),Vector3.Back*15,true,"original upper head physical obstacle");
        foreach(int side in new[]{-1,1})Move(P(side*11,7,8),Vector3.Back*12,true,"original cheek physical obstacle");
        Move(P(0,42,8),Vector3.Back*17,false,"clear air above old longest horn");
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
    static StaticBody3D Site(WorldArt w)=>w.GetNode<StaticBody3D>("Block_-1_0");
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
    static (Vector3[],Color[],string,string) Kites(StaticBody3D b)
    {
        var model=b.GetChildren().OfType<MeshInstance3D>().Single(m=>m.Position.DistanceTo(P(0,23,6))<.001f&&
            m.MaterialOverride is ShaderMaterial sh&&sh.Shader.Code.Contains("float id=COLOR.r*16."));
        Need(model.Mesh is ArrayMesh&&model.CustomAabb==new Aabb(new(-19,-6,-19),new(38,19,38))&&
            model.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off,"actual old BoneKites owner/animation bounds");
        using var ar=model.Mesh!.SurfaceGetArrays(0);
        var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();var c=ar[(int)Mesh.ArrayType.Color].AsColorArray();
        Need(v.Length==306&&c.Length==306&&c.Select(color=>color.R).Distinct().Count()==17,"actual 17 old animated bird shapes");
        var dust=b.GetChildren().OfType<CpuParticles3D>().Single(p=>p.Position.DistanceTo(P(14,1.7f,9))<.001f);
        var light=b.GetChildren().OfType<OmniLight3D>().Single(l=>l.Position.DistanceTo(P(0,6.5f,11))<.001f);
        Need(dust.Amount==104&&Math.Abs(dust.Lifetime-3.6)<.0001&&light.LightColor.IsEqualApprox(new Color("ff3d25"))&&
            Mathf.Abs(light.LightEnergy-4.1f)<.0001f&&light.OmniRange==16,"actual old dust and red lamp");
        return(v,c,((ShaderMaterial)model.MaterialOverride!).Shader.Code,
            $"{dust.Transform}|{dust.Amount}|{dust.Lifetime}|{dust.Direction}|{dust.InitialVelocityMin}|{dust.InitialVelocityMax}|{light.Transform}|{light.LightColor}|{light.LightEnergy}|{light.OmniRange}");
    }
    static bool Same((Vector3[],Color[],string,string) a,(Vector3[],Color[],string,string) b)=>
        a.Item1.SequenceEqual(b.Item1)&&a.Item2.SequenceEqual(b.Item2)&&a.Item3==b.Item3&&a.Item4==b.Item4;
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
        Need(edges.Values.All(c=>c==2),"actual mask volume not continuously welded");
        return edges.Count;
    }
    static (MeshInstance3D Mesh,Geometry G) Inspect(WorldArt w,int oldParts,int oldMeshes)
    {
        var b=Site(w);var m=b.GetNode<MeshInstance3D>("MawBasinSculptedMask");
        Need(b.GetChildren().OfType<MeshInstance3D>().Count()==oldMeshes+1&&oldParts-Instances(b)==66&&
            w.FindChildren("MawBasinSculptedMask","MeshInstance3D",true,false).Count==1&&m.Position==Center&&
            m.Mesh is ArrayMesh&&m.Mesh.GetSurfaceCount()==1&&m.GetChildCount()==0&&
            m.CastShadow==GeometryInstance3D.ShadowCastingSetting.On,$"actual one mask mesh, old parts {oldParts}->{Instances(b)}");
        if(WorldArt.HuecoBoneArt)
            Need(m.MaterialOverride is ShaderMaterial sh&&sh.Shader.Code.Contains("float runoff=")&&
                b.GetChildren().OfType<MultiMeshInstance3D>().Any(a=>(a.Multimesh.Mesh as PrimitiveMesh)?.Material==m.MaterialOverride),
                "actual existing moon-ash stone material");
        else Need(m.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,VertexColorIsSrgb:false},"old blue linear palette");
        using var ar=m.Mesh!.SurfaceGetArrays(0);
        var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();var n=ar[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var c=ar[(int)Mesh.ArrayType.Color].AsColorArray();var t=ar[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        Need(v.Length==2184*3&&v.Length==n.Length&&v.Length==c.Length&&v.Length==t.Length,
            $"actual mask triangle budget {v.Length/3}");
        for(int i=0;i<v.Length;i+=3)
            Need(float.IsFinite(v[i].X+v[i].Y+v[i].Z)&&float.IsFinite(v[i+1].X+v[i+1].Y+v[i+1].Z)&&
                float.IsFinite(v[i+2].X+v[i+2].Y+v[i+2].Z)&&
                (v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(n[i])<-.98f,"actual mask winding/normal");
        Vector3[] Group(int part,int id)=>Enumerable.Range(0,v.Length).Where(k=>t[k]==new Vector2(part,id)).Select(k=>v[k]).ToArray();
        var shell=Group(0,0);
        Need(shell.Length==128*3&&Closed(shell)==192&&shell.All(p=>Mathf.Abs(p.X)<=13.501f&&p.Y>=1.499f&&
            p.Y<=24.501f&&p.Z>=16.199f&&p.Z<=24.501f),"actual original main shell bounds");
        foreach(var (i,count) in new[]{(0,32),(1,24),(2,32),(3,32)})
        {
            var q=Group(1,i);Need(q.Length==count*3&&Closed(q)==count*3/2,"actual closed sculpted face plate");
        }
        var maw=Group(1,3);
        Need(maw.Min(p=>p.Z)>=15.299f&&maw.Max(p=>p.Z)>18.19f&&maw.Any(p=>Mathf.Abs(p.X)<.001f&&p.Y>5.3f&&p.Y<5.5f),
            "actual dark recessed backing of the old solid maw, no fake portal");
        foreach(int side in new[]{-1,1})
        {
            foreach(var (id,count) in new[]{(0,32),(1,32),(2,32),(3,24),(4,32)})
            {
                var q=Group(2,side*10+id);
                Need(q.Length==count*3&&Closed(q)==count*3/2&&q.All(p=>Mathf.Sign(p.X)==side),
                    $"actual closed dimensional eye/cheek plate {side}/{id}");
            }
            var seat=Group(2,side*10+4);
            Need(seat.Min(p=>p.Z)>11.52f&&seat.Min(p=>p.Z)<11.541f&&seat.Max(p=>p.Z)>13.19f&&
                seat.Any(p=>Mathf.Abs(p.X-side*5.3f)<.001f&&Mathf.Abs(p.Y-15.97f)<.001f),
                "actual recessed old red slit seat meets its existing z11.54 back face");
            var toothRoot=new List<(Vector3 Root,Vector3 Tip,float Width)>{
                (new(side*3,21.2f,14.6f),new(side*1.6f,10,10.64f),4.4f),
                (new(side*9,12.5f,14.3f),new(side*5.7f,3,12),3.9f)};
            for(int j=0;j<4;j++)
            {
                float x=(1.02f+j*1.91f)*side;
                toothRoot.Add((new(x,12.1f,13.3f),new(x*.92f,9.2f-j*.81f,12.5f),2.19f));
                toothRoot.Add((new(x,.5f,14.6f),new(x*.94f,2.8f+j*.48f,13.85f),2.11f));
            }
            void Spike(Vector3[] q,Vector3 root,Vector3 tip,float width)
            {
                var axis=(tip-root).Normalized();float len=root.DistanceTo(tip);
                float T(Vector3 p)=>(p-root).Dot(axis)/len;
                Need(q.Length==48*3&&Closed(q)==72&&q.Any(p=>p.DistanceTo(root)<.002f)&&q.Any(p=>p.DistanceTo(tip)<.002f)&&
                    q.All(p=>T(p)>=-.001f&&T(p)<=1.001f&&(p-root.Lerp(tip,T(p))).Length()<=width*.5f+.002f),
                    "actual faceted spike original centerline and width");
            }
            for(int i=0;i<10;i++)
            {
                var a=toothRoot[i];Spike(Group(3,(side<0?0:10)+i),a.Root,a.Tip,a.Width);
            }
            int end=side<0?10:7;float total=end*.1f;
            var horn=Group(4,side);int tri=end*32+16;
            Need(horn.Length==tri*3&&Closed(horn)==tri*3/2&&horn.Any(p=>p.DistanceTo(Horn(side,0))<.002f)&&
                horn.Any(p=>p.DistanceTo(Horn(side,total))<.002f),"actual continuous closed asymmetric hooked horn");
            for(int i=0;i<end;i++)
            {
                float time=i*.1f;var at=Horn(side,time);
                var tangent=(Horn(side,Mathf.Min(total,time+.005f))-Horn(side,Mathf.Max(0,time-.005f))).Normalized();
                float rad=(5.95f-.46f*i)*.5f+.08f;
                var ring=horn.Where(p=>Mathf.Abs((p-at).Dot(tangent))<.004f&&
                    Mathf.Abs(p.DistanceTo(at)-rad)<.004f).Select(p=>(Mathf.RoundToInt(p.X*1000),Mathf.RoundToInt(p.Y*1000),Mathf.RoundToInt(p.Z*1000)))
                    .Distinct().Count();
                Need(ring>=8,$"actual original curved horn collar center and diameter {side}/{i}: {ring}");
            }
            Spike(Group(5,side),Horn(side,total),side<0?new(-11,40,10):new(20,29,14),side<0?1.86f:2.48f);
        }
        Need(v.Max(p=>p.Y)==40&&c.Distinct().Count()>12,"actual distinct long horn/face bone-ink coloring");
        GD.Print($"MAW BASIN native {v.Length/3} sculpt tris, sealed jaw/socket volumes + 2 continuous welded horns; old parts {oldParts}->{Instances(b)}.");
        return(m,new(v,n,c,t));
    }

    public override async void _Ready()
    {
        bool prior=MawMaskArt.Enabled;
        try
        {
            var danger=DistrictLife.All[2].Danger;
            Need(danger.Name=="Maw Basin"&&danger.X==-90&&danger.Z==38&&danger.Radius==12&&danger.Contains(-90,0,38),
                "actual unchanged earned Maw Basin danger");
            MawMaskArt.Enabled=false;
            var old=new WorldArt();AddChild(old);old.Build(2);old.Stream(Center,Vector3.Zero);await Frames(6);
            var b=Site(old);var shape=Shapes(b);var dune=Dune(b);var kites=Kites(b);var env=Environment(old);
            int parts=Instances(b),meshes=b.GetChildren().OfType<MeshInstance3D>().Count(),glow=Glow(b);
            Need(glow>=10&&old.FindChildren("MawBasinSculptedMask","MeshInstance3D",true,false).Count==0,"literal old mask/glows");
            var rays=Rays();var paths=await Travel();
            Need(rays.Length==14&&rays.Take(5).All(h=>h.Found)&&!rays[5].Found&&!rays[6].Found&&
                rays.Skip(7).Take(4).All(h=>h.Found)&&!rays[11].Found&&rays[12].Found&&rays[13].Found,
                "actual old field, jaw, head, cheeks and shard control rays");
            Need(Mathf.Abs(rays[7].At.Z-(Center.Z+13.04f))<.04f&&Mathf.Abs(rays[8].At.Z-(Center.Z+15.5f))<.04f,
                "actual original lower jaw and upper solid backing");
            await DrainAudio(old);old.QueueFree();await Frames(6);

            MawMaskArt.Enabled=true;
            var w=new WorldArt();AddChild(w);w.Build(2);w.Stream(Center,Vector3.Zero);await Frames(6);
            var art=Inspect(w,parts,meshes);
            Need(shape.SequenceEqual(Shapes(Site(w)))&&Same(dune,Dune(Site(w)))&&Same(kites,Kites(Site(w)))&&
                glow==Glow(Site(w))&&Environment(w)==env&&danger==DistrictLife.All[2].Danger,
                "exact old terrain, solid mask/shard physics, original red glows/birds/dust/lamp and quest");
            Need(rays.Zip(Rays()).All(p=>p.First.Found==p.Second.Found&&(!p.First.Found||
                p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f))&&
                paths.Zip(await Travel()).All(p=>p.First.DistanceTo(p.Second)<.003f),
                "actual 14 rays or 9 physical old combat/obstacle/flight paths changed");
            var resource=art.Mesh.Mesh;
            w.Stream(new(640,0,-640),Vector3.Zero);await Frames(6);
            Need(!GodotObject.IsInstanceValid(art.Mesh),"actual mask escaped streamed block");
            w.Stream(Center,Vector3.Zero);await Frames(6);var again=Inspect(w,parts,meshes);
            Need(again.Mesh.Mesh==resource&&Same(art.G,again.G)&&shape.SequenceEqual(Shapes(Site(w)))&&
                Same(kites,Kites(Site(w))),"cached original sculpt and unchanged old animated bird owner rebuild");
            await DrainAudio(w);w.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(again.Mesh),"mask escaped realm retirement");
            GD.Print("PASS MAW BASIN sculpt: actual 14 rays/9 capsule routes, unchanged combat field/obstacles/terrain/kites/glow and 1 cached original mesh; no GPU claim.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{MawMaskArt.Enabled=prior;}
    }
}
