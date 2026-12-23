using Godot;
namespace Adventure;

public partial class IronBellDojoArtCheck:Node3D
{
    static readonly Vector3 Center=new(95,0,33);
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
    readonly record struct Hit(bool Found,Vector3 At,Vector3 Normal);
    Hit Ray(Vector3 from,Vector3 to)
    {
        using var q=PhysicsRayQueryParameters3D.Create(from,to,1);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count==0?default:new(true,hit["position"].AsVector3(),hit["normal"].AsVector3());
    }
    Hit[] Rays()
    {
        var r=new List<Hit>{Ray(Center+Vector3.Up*5,Center-Vector3.Up*3)};
        foreach(var dir in new[]{Vector3.Left,Vector3.Right,Vector3.Forward,Vector3.Back})
        {
            var at=Center+dir*11.9f;
            r.Add(Ray(at+Vector3.Up*5,at-Vector3.Up*3));
        }
        r.Add(Ray(new(80,1.2f,33),new(110,1.2f,33)));
        r.Add(Ray(new(95,1.2f,51),new(95,1.2f,21)));
        r.Add(Ray(new(95,.6f,25),new(95,.6f,15)));
        r.Add(Ray(new(95,4.25f,25),new(95,4.25f,15)));
        r.Add(Ray(new(95,9.3f,25),new(95,9.3f,15)));
        r.Add(Ray(new(95,10.2f,25),new(95,10.2f,15)));
        r.Add(Ray(new(95,16,25),new(95,16,15)));
        foreach(int s in new[]{-1,1})
            r.Add(Ray(new(95+s*14.96f,1.2f,33),new(95+s*14.96f,1.2f,43)));
        return r.ToArray();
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
                $"old physical {label} route mismatch: {capsule.GlobalPosition}");
            ends.Add(capsule.GlobalPosition);
        }
        Move(new(80,.12f,33),Vector3.Right*30,false,"east-west courtyard combat");
        Move(new(110,.12f,33),Vector3.Left*30,false,"west-east courtyard combat");
        Move(new(95,.12f,51),Vector3.Forward*30,false,"south approach across painted ring");
        Move(Center+Vector3.Up*6,Vector3.Down*10,true,"original court ground landing");
        Need(Mathf.Abs(ends[^1].Y)<.035f,"court original physical floor grade");
        Move(new(95,.12f,25),Vector3.Forward*10,true,"old bell platform collision");
        Move(new(95,4f,25),Vector3.Forward*10,true,"existing bell collider");
        Move(new(95,16,25),Vector3.Forward*10,false,"air above old roof");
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
    static (Transform3D,string,bool)[] Shapes(StaticBody3D block)=>block.GetChildren().OfType<CollisionShape3D>()
        .Select(c=>(c.Transform,Shape(c.Shape),c.Disabled)).ToArray();
    static StaticBody3D Dojo(WorldArt w)=>w.GetNode<StaticBody3D>("Block_1_0");
    static int Instances(StaticBody3D b)=>b.GetChildren().OfType<MultiMeshInstance3D>().Sum(m=>m.Multimesh.InstanceCount);
    static (Color,float,Color,float,float) Lights(WorldArt world)
    {
        var sun=world.GetChildren().OfType<DirectionalLight3D>().Single();
        var env=world.GetChildren().OfType<WorldEnvironment>().Single().Environment!;
        return(sun.LightColor,sun.LightEnergy,env.AmbientLightColor,env.AmbientLightEnergy,env.FogDensity);
    }
    static int Glow(StaticBody3D b)=>b.GetChildren().OfType<MultiMeshInstance3D>().Where(m=>
        (m.Multimesh.Mesh as PrimitiveMesh)?.Material is ShaderMaterial sh&&sh.Shader.Code.Contains("uniform int kind")&&sh.GetShaderParameter("kind").AsInt32()==7)
        .Sum(m=>m.Multimesh.InstanceCount);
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
                (v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(n[i])<-.98f,"actual bell/seal face winding normal");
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
        Need(edges.Values.All(c=>c==2),"actual bell shell not continuously welded");
        return edges.Count;
    }
    static (MeshInstance3D Bell,MeshInstance3D Seal,Geometry B,Geometry S) Inspect(WorldArt w,int oldParts,int oldMeshes)
    {
        var core=Dojo(w);var bell=core.GetNode<MeshInstance3D>("IronBellDojoSculpt");var seal=core.GetNode<MeshInstance3D>("IronBellDojoSeal");
        Need(core.GetChildren().OfType<MeshInstance3D>().Count()==oldMeshes+2&&oldParts-Instances(core)==283&&
            w.FindChildren("IronBellDojo*","MeshInstance3D",true,false).Count==2&&bell.Position==Center&&
            seal.Position==Center&&bell.CastShadow==GeometryInstance3D.ShadowCastingSetting.On&&
            seal.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off&&
            bell.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,VertexColorIsSrgb:true}&&
            seal.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,VertexColorIsSrgb:true,Roughness:1},
            $"actual two bounded dojo meshes, old parts {oldParts}->{Instances(core)}");
        var b=Data(bell,3832);var s=Data(seal,416);
        Vector3[] Group(Geometry a,int tag,int index)=>Enumerable.Range(0,a.V.Length).Where(i=>a.T[i]==new Vector2(tag,index)).Select(i=>a.V[i]).ToArray();
        float Radius(Vector3 p)=>new Vector2(p.X,p.Z+17.8f).Length();
        var shell=Group(b,0,0);var mouth=shell.Where(p=>Mathf.Abs(p.Y-2.51f)<.0001f).ToArray();
        Need(shell.Length==1984*3&&Closed(shell)==2976&&
            shell.Min(p=>p.Y)==2.51f&&shell.Max(p=>p.Y)==9.1f&&shell.All(p=>Radius(p)<=2.966f)&&
            mouth.Length>100&&mouth.All(p=>Radius(p)>2.519f)&&mouth.Any(p=>Mathf.Abs(Radius(p)-2.52f)<.001f)&&
            mouth.Any(p=>Mathf.Abs(Radius(p)-2.84f)<.001f)&&shell.Any(p=>p.Y==8.65f&&Radius(p)<.0001f)&&
            shell.Any(p=>p.Y==9.1f&&Radius(p)<.0001f),
            "actual open lower bell mouth, closed dark recessed interior and distinct flared cast profile");
        var hanger=Group(b,1,0);Need(hanger.Length==144*3&&Closed(hanger)==216&&
            hanger.Min(p=>p.Y)==8.73f&&hanger.Max(p=>p.Y)==10.18f,
            "actual joined crown/ceiling suspension");
        for(int sector=0;sector<7;sector++)
        for(int row=0;row<3;row++)
        for(int col=-1;col<=1;col++)
        {
            int id=sector*9+row*3+col+1;var boss=Group(b,2,id);
            float radius=row switch{0=>2.47f,1=>2.38f,_=>2.28f};
            Need(boss.Length==24*3&&boss.Min(Radius)<radius-.035f&&boss.Max(Radius)>radius+.16f&&Closed(boss)==36,
                $"actual embedded and visibly raised old bell boss {id}");
        }
        var striker=Group(b,3,0);
        Need(striker.Length==192*3&&Closed(striker)==288&&striker.Min(p=>p.X)==-4.28f&&striker.Max(p=>p.X)==4.28f&&
            striker.All(p=>Mathf.Abs(p.Y-4.25f)<.351f&&Mathf.Abs(p.Z+14.53f)<.351f),
            "actual connected original external timber log, no interior clapper");
        Need(b.C.Distinct().Count()>12,"actual bronze/patina band pigment separation");
        Need(s.V.All(v=>Mathf.Abs(v.Y-.031f)<.0001f)&&s.N.All(n=>n.Dot(Vector3.Up)>.999f),"actual flush matte exercise seal");
        float Rad(Vector3 p)=>new Vector2(p.X,p.Z).Length();
        foreach(var (tag,radius,width) in new[]{(4,11.9f,.27f),(5,11.16f,.28f),(6,4.24f,.16f)})
        {
            for(int i=0;i<64;i++)
            {
                var band=Group(s,tag,i);
                Need(band.Length==6&&Mathf.Abs(band.Min(Rad)-(radius-width*.5f))<.001f&&
                    Mathf.Abs(band.Max(Rad)-(radius+width*.5f))<.001f,
                    $"actual original non-emitting annulus radius {radius} segment {i}");
            }
        }
        for(int i=0;i<64;i+=4)
        {
            var tick=Group(s,7,i);float d=i%16==0?1.13f:.55f;
            Vector3 axis=new(Mathf.Sin(i*Mathf.Tau/64),0,Mathf.Cos(i*Mathf.Tau/64));
            Need(tick.Length==6&&Mathf.Abs(tick.Min(p=>p.Dot(axis))-(10.43f-d*.5f))<.001f&&
                Mathf.Abs(tick.Max(p=>p.Dot(axis))-(10.43f+d*.5f))<.001f,"actual old radial practice marks");
        }
        GD.Print($"IRON BELL native {b.V.Length/3} structural + {s.V.Length/3} flush seal triangles, closed shell 2,976 welded edges; old parts {oldParts}->{Instances(core)}.");
        return(bell,seal,b,s);
    }
    public override async void _Ready()
    {
        bool prior=IronBellDojoArt.Enabled;
        try
        {
            var danger=DistrictLife.All[1].Danger;
            Need(danger.Name=="Iron Bell Dojo"&&danger.X==95&&danger.Z==33&&danger.Radius==12&&danger.Contains(95,0,33),
                "actual unchanged field radius");
            IronBellDojoArt.Enabled=false;
            var old=new WorldArt();AddChild(old);old.Build(1);old.Stream(Center,Vector3.Zero);await Frames(6);
            var core=Dojo(old);var shapes=Shapes(core);int parts=Instances(core),meshes=core.GetChildren().OfType<MeshInstance3D>().Count(),glow=Glow(core);
            var lights=Lights(old);
            Need(old.FindChildren("IronBellDojo*","MeshInstance3D",true,false).Count==0&&glow>0,"literal classic dojo and old lamp batch");
            var rays=Rays();var motion=await Travel();
            Need(rays.Length==14&&rays.Take(5).All(r=>r.Found)&&!rays[5].Found&&!rays[6].Found&&
                rays[7].Found&&rays[8].Found&&!rays[9].Found&&rays[10].Found&&!rays[11].Found&&rays[12].Found&&rays[13].Found,
                "actual old court, bell, beam, practice posts and clear flight ray controls");
            await DrainAudio(old);old.QueueFree();await Frames(6);

            IronBellDojoArt.Enabled=true;
            var w=new WorldArt();AddChild(w);w.Build(1);w.Stream(Center,Vector3.Zero);await Frames(6);
            var art=Inspect(w,parts,meshes);
            Need(shapes.SequenceEqual(Shapes(Dojo(w)))&&glow==Glow(Dojo(w))&&Lights(w)==lights&&
                danger==DistrictLife.All[1].Danger&&danger.Contains(95,0,44.9f)&&!danger.Contains(95,0,45.1f),
                "exact original collider, belfry, lamps and combat area radius");
            Need(rays.Zip(Rays()).All(p=>p.First.Found==p.Second.Found&&(!p.First.Found||
                p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f))&&
                motion.Zip(await Travel()).All(p=>p.First.DistanceTo(p.Second)<.003f),
                "actual 14 original rays or 7 real approach/landing/air capsule paths changed");
            var m=art.Bell.Mesh;var s=art.Seal.Mesh;
            w.Stream(new(-640,0,-640),Vector3.Zero);await Frames(6);
            Need(!GodotObject.IsInstanceValid(art.Bell)&&!GodotObject.IsInstanceValid(art.Seal),"actual dojo art escaped block retirement");
            w.Stream(Center,Vector3.Zero);await Frames(6);var again=Inspect(w,parts,meshes);
            Need(again.Bell.Mesh==m&&again.Seal.Mesh==s&&Same(art.B,again.B)&&Same(art.S,again.S)&&
                shapes.SequenceEqual(Shapes(Dojo(w))),"actual cached mesh + original deterministic physical rebuild");
            await DrainAudio(w);w.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(again.Bell)&&!GodotObject.IsInstanceValid(again.Seal),"actual dojo art escaped realm");
            GD.Print("PASS Iron Bell Dojo: actual 14 rays/7 capsule paths, exact original field ring, bell/belfry collider, 63 raised bosses, authentic open externally struck bell, two shared batches. NO GPU screenshot claim.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{IronBellDojoArt.Enabled=prior;}
    }
}
