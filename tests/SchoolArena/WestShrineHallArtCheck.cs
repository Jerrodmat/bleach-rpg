using Godot;
namespace Adventure;

public partial class WestShrineHallArtCheck:Node3D
{
    static readonly Vector3 Center=new(-164,0,36),Stamp=new(-164,8,41);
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
    static Vector3 P(float x,float y,float z)=>Center+new Vector3(-x,y,-z);
    static float RoofHeight(float z)=>17-Mathf.Abs(z+14)*3/7+.275f/Mathf.Cos(Mathf.Atan2(3,7));
    static Vector3 StampPoint()
    {
        var field=typeof(Expedition).GetField("StampSites",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic)!;
        var sites=(Array)field.GetValue(null)!;var value=sites.GetValue(0)!;
        Need((string)value.GetType().GetProperty("Name")!.GetValue(value)! == "West shrine","existing first stamp destination");
        return (Vector3)value.GetType().GetProperty("Point")!.GetValue(value)!;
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
        var hits=new List<Hit>{Ray(Stamp+Vector3.Up*8,Stamp-Vector3.Up*10)};
        foreach(float z in new[]{18,11,4})hits.Add(Ray(P(0,12,z),P(0,-2,z)));
        foreach(float x in new[]{-4,4})hits.Add(Ray(P(x,15,-5),P(x,0,-5)));
        hits.Add(Ray(P(0,11.5f,-5),P(0,11.5f,-15)));
        foreach(float z in new[]{-11,-17})
        foreach(float x in new[]{-3,3})hits.Add(Ray(P(x,25,z),P(x,10,z)));
        hits.Add(Ray(P(0,1.2f,26),P(0,1.2f,22)));
        hits.Add(Ray(P(-4,9,-5),P(4,9,-5)));
        hits.Add(Ray(P(0,20,-7),P(0,20,-23)));
        foreach(int side in new[]{-1,1})
            hits.Add(Ray(P(side*6.56f,11,-5),P(side*6.56f,11,-10)));
        return hits.ToArray();
    }
    async Task<Vector3[]> Travel()
    {
        var capsule=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        capsule.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(capsule);await Frames();
        var ends=new List<Vector3>();
        void Move(Vector3 p,Vector3 delta,bool blocked,string label)
        {
            capsule.GlobalPosition=p;capsule.ResetPhysicsInterpolation();
            using var contact=capsule.MoveAndCollide(delta);
            Need((contact!=null)==blocked&&(blocked||capsule.GlobalPosition.DistanceTo(p+delta)<.008f),
                $"actual old shrine {label} route mismatch: {capsule.GlobalPosition}");
            ends.Add(capsule.GlobalPosition);
        }
        Move(P(0,.12f,26),new(0,0,4),false,"outer gate approach");
        Move(P(0,.26f,21),new(0,7.2f,18),false,"original walkable shrine stair slope");
        Move(P(0,8.12f,.6f),new(0,0,5.6f),false,"upper gate to real stamp courtyard");
        Move(P(-4,8.12f,-5),Vector3.Left*8,false,"open stamp courtyard lateral");
        Move(P(0,11.5f,-5),Vector3.Back*8,true,"old solid prayer hall body");
        foreach(float z in new[]{-11,-17})
        {
            Move(P(3,24,z),Vector3.Down*15,true,"old pitched roof landing");
            Need(Mathf.Abs(ends[^1].Y-RoofHeight(z))<.20f,"actual old roof hull height");
        }
        Move(P(-4,RoofHeight(-11)+.26f,-11),Vector3.Left*8,false,"same old roof surface crossing");
        Move(P(0,20,-7),Vector3.Back*16,false,"clear high flight");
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
    static (Vector3,Color,float,float)[] Lights(StaticBody3D b)=>b.GetChildren().OfType<OmniLight3D>()
        .Select(l=>(l.Position,l.LightColor,l.LightEnergy,l.OmniRange)).ToArray();
    readonly record struct Geometry(Vector3[] V,Vector3[] N,Color[] C,Vector2[] T);
    static bool Same(Geometry a,Geometry b)=>a.V.SequenceEqual(b.V)&&a.N.SequenceEqual(b.N)&&a.C.SequenceEqual(b.C)&&a.T.SequenceEqual(b.T);
    static Geometry Data(MeshInstance3D m,int triangles)
    {
        Need(m.Mesh is ArrayMesh&&m.Mesh.GetSurfaceCount()==1&&m.GetChildCount()==0,"actual one bounded surface");
        using var ar=m.Mesh!.SurfaceGetArrays(0);
        var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();var n=ar[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var c=ar[(int)Mesh.ArrayType.Color].AsColorArray();var t=ar[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        Need(v.Length==triangles*3&&v.Length==n.Length&&v.Length==c.Length&&v.Length==t.Length,
            $"actual {m.Name} triangle count {v.Length/3}");
        for(int i=0;i<v.Length;i+=3)
            Need(float.IsFinite(v[i].X+v[i].Y+v[i].Z)&&float.IsFinite(v[i+1].X+v[i+1].Y+v[i+1].Z)&&
                float.IsFinite(v[i+2].X+v[i+2].Y+v[i+2].Z)&&
                (v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(n[i])<-.98f,"actual shrine winding/normal");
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
        Need(edges.Values.All(c=>c==2),"actual ridge/post volume not welded");
        return edges.Count;
    }
    static (MeshInstance3D Facade,MeshInstance3D Roof,Geometry F,Geometry R) Inspect(WorldArt w,int oldParts,int oldMeshes)
    {
        var block=Site(w);var facade=block.GetNode<MeshInstance3D>("WestShrineHallFacade");var roof=block.GetNode<MeshInstance3D>("WestShrineHallTiles");
        var turn=new Basis(Vector3.Up,Mathf.Pi);
        Need(block.GetChildren().OfType<MeshInstance3D>().Count()==oldMeshes+2&&oldParts-Instances(block)==141&&
            w.FindChildren("WestShrineHall*","MeshInstance3D",true,false).Count==2&&
            facade.Position.DistanceTo(Center)<.002f&&roof.Position.DistanceTo(Center)<.002f&&
            facade.Transform.Basis.IsEqualApprox(turn)&&roof.Transform.Basis.IsEqualApprox(turn)&&
            facade.CastShadow==GeometryInstance3D.ShadowCastingSetting.On&&roof.CastShadow==GeometryInstance3D.ShadowCastingSetting.On&&
            facade.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,VertexColorIsSrgb:true}&&
            roof.MaterialOverride==facade.MaterialOverride,$"actual two rotated shrine art meshes, old parts {oldParts}->{Instances(block)}");
        var f=Data(facade,1512);var r=Data(roof,3232);
        Vector3[] Group(Geometry a,int tag,int index)=>Enumerable.Range(0,a.V.Length).Where(k=>a.T[k]==new Vector2(tag,index)).Select(k=>a.V[k]).ToArray();
        Need(Group(f,0,0).Length==36&&Group(f,0,1).Length==36,"existing solid hall cladding retained");
        for(int bay=0;bay<6;bay++)
        {
            float x=-5.25f+bay*2.1f;var q=Group(f,1,bay);
            Need(q.Length==52*3&&q.All(p=>Mathf.Abs(p.X-x)<.991f&&p.Z>=-9.601f&&p.Z<=-9.369f)&&
                q.Any(p=>Mathf.Abs(p.Z+9.60f)<.001f)&&q.Any(p=>Mathf.Abs(p.Z+9.39f)<.001f)&&q.Any(p=>Mathf.Abs(p.Z+9.48f)<.001f),
                "actual closed shoji, attached frame and dimensional bevel");
        }
        for(int i=-3;i<=3;i++)
        {
            float x=i*2.1f;var post=Group(f,2,i);var plaque=Group(f,3,i);
            Need(post.Length==96*3&&Closed(post)==144&&post.Min(p=>p.Y)==8.95f&&post.Max(p=>p.Y)==14.055f&&
                post.All(p=>Mathf.Abs(p.X-x)<.181f&&Mathf.Abs(p.Z+9.24f)<.181f),"actual attached closed timber post");
            Need(plaque.Length==62*3&&plaque.Any(p=>Mathf.Abs(p.Z+8.865f)<.001f)&&
                plaque.All(p=>Mathf.Abs(p.X-x)<.816f&&p.Z>=-9.091f&&p.Z<=-8.864f),"actual gold crest and plaque");
        }
        foreach(int side in new[]{-1,1})
        {
            var slab=Group(r,7,side);
            var basis=new Basis(Vector3.Right,side*Mathf.Atan2(3,7));var center=new Vector3(0,15.5f,-14+side*3.5f);
            Need(slab.Length==36&&Closed(slab)==18&&slab.Select(p=>basis.Transposed()*(p-center)).All(p=>
                Mathf.Abs(p.X)<=8.501f&&Mathf.Abs(p.Y)<=.276f&&Mathf.Abs(p.Z)<=Mathf.Sqrt(58)*.5f+.001f),
                "actual exact pitched visible slab envelope");
            for(int i=-17;i<=17;i++)
            {
                var rib=Group(r,8,side*40+i+20);
                Need(rib.Length==40*3&&Closed(rib)==60&&rib.Any(p=>p.DistanceTo(new(i*.48f,17.28f,-14))<.001f)&&
                    rib.Any(p=>p.DistanceTo(new(i*.48f,14.28f,-14+side*7))<.001f)&&
                    rib.All(p=>Mathf.Abs(p.X-i*.48f)<.076f),"original roof rib endpoints and attached dimensional tile profile");
            }
            Need(Group(r,9,side).Length==24*3,"paired gable-edge trim");
            foreach(int band in new[]{10,11})
            {
                var eave=Group(r,band,side);
                Need(eave.Length==72*3&&Closed(eave)==108&&eave.All(p=>Mathf.Abs(p.X)<=8.831f&&
                    Mathf.Abs(p.Z-(-14+side*7))<.221f)&&eave.Max(p=>Mathf.Abs(p.X))>8.6f,
                    "actual continuous curved eave envelope");
            }
        }
        var ridge=Group(r,12,0);
        Need(ridge.Length==72*3&&Closed(ridge)==108&&ridge.All(p=>Mathf.Abs(p.X)<8.821f&&
            Mathf.Abs(p.Z+14)<.341f&&p.Y>17.19f&&p.Y<17.746f),
            "actual original ridge envelope");
        GD.Print($"WEST SHRINE actual facade {f.V.Length/3} tris, roof {r.V.Length/3}, old parts {oldParts}->{Instances(block)}.");
        return(facade,roof,f,r);
    }

    public override async void _Ready()
    {
        bool prior=WestShrineHallArt.Enabled;
        try
        {
            Need(StampPoint()==Stamp,"literal original first stamp point");
            WestShrineHallArt.Enabled=false;
            var old=new WorldArt();AddChild(old);old.Build(0);old.Stream(Stamp,Vector3.Zero);await Frames(6);
            var block=Site(old);var shapes=Shapes(block);int parts=Instances(block),meshes=block.GetChildren().OfType<MeshInstance3D>().Count();
            int glow=Glow(block);var lights=Lights(block);
            Need(glow>0&&lights.Length>0&&old.FindChildren("WestShrineHall*","MeshInstance3D",true,false).Count==0,
                "literal classic shrine and actual old lamp");
            var rays=Rays();var paths=await Travel();
            Need(rays.Length==16&&rays.Take(11).All(h=>h.Found)&&!rays[11].Found&&!rays[12].Found&&!rays[13].Found&&
                rays[14].Found&&rays[15].Found,"actual old shrine stair/court/body/roof and clear approach/air controls");
            for(int i=0;i<3;i++)Need(Mathf.Abs(rays[i+1].At.Y-(21-new[]{18,11,4}[i])*.4f)<.045f,
                "actual original 20m stair slope grade");
            for(int i=0;i<4;i++)Need(Mathf.Abs(rays[7+i].At.Y-RoofHeight(i<2?-11:-17))<.045f,"actual old pitched roof grade");
            await DrainAudio(old);old.QueueFree();await Frames(6);

            WestShrineHallArt.Enabled=true;
            var w=new WorldArt();AddChild(w);w.Build(0);w.Stream(Stamp,Vector3.Zero);await Frames(6);
            var art=Inspect(w,parts,meshes);
            Need(shapes.SequenceEqual(Shapes(Site(w)))&&glow==Glow(Site(w))&&lights.SequenceEqual(Lights(Site(w)))&&StampPoint()==Stamp,
                "exact old block/stair/roof/hall/post/quest and lamp");
            Need(rays.Zip(Rays()).All(p=>p.First.Found==p.Second.Found&&(!p.First.Found||
                p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f))&&
                paths.Zip(await Travel()).All(p=>p.First.DistanceTo(p.Second)<.003f),
                "actual 16 original rays or nine physical shrine approach/roof paths diverged");
            var f=art.Facade.Mesh;var r=art.Roof.Mesh;
            w.Stream(new(640,0,-640),Vector3.Zero);await Frames(6);
            Need(!GodotObject.IsInstanceValid(art.Facade)&&!GodotObject.IsInstanceValid(art.Roof),"actual shrine meshes escaped stream");
            w.Stream(Stamp,Vector3.Zero);await Frames(6);var again=Inspect(w,parts,meshes);
            Need(again.Facade.Mesh==f&&again.Roof.Mesh==r&&Same(art.F,again.F)&&Same(art.R,again.R)&&
                shapes.SequenceEqual(Shapes(Site(w)))&&lights.SequenceEqual(Lights(Site(w))),"cached hall/roof and deterministic original physical rebuild");
            await DrainAudio(w);w.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(again.Facade)&&!GodotObject.IsInstanceValid(again.Roof),"actual shrine mesh escaped realm");
            GD.Print("PASS West Shrine: actual 16 physics rays/9 capsule routes, original stamp/stair/roof/solid hall/lamps, two sculpted cached surfaces. NO GPU screenshot claim.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{WestShrineHallArt.Enabled=prior;}
    }
}
