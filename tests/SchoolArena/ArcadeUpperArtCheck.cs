using Godot;
namespace Adventure;

public partial class ArcadeUpperArtCheck:Node3D
{
    static void Need(bool ok,string why){if(!ok)throw new Exception(why);}
    async Task Frames(int n=5){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    async Task DrainAudio(Node owner)
    {
        foreach(var p in owner.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>())
        {p.Stop();p.Stream=null;}
        foreach(var p in owner.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>())
        {p.Stop();p.Stream=null;}
        ulong began=Time.GetTicksMsec();int frames=0;
        do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
        while(frames<4||Time.GetTicksMsec()-began<250);
    }
    static readonly int[] floors=[3,2,6,4,2,5];
    static Vector3 Center(int shop)=>new(shop<3?-20:20,0,-(new[]{20,36,53}[shop%3]));
    static Basis Turn(int shop)=>new(Vector3.Up,(shop<3?1:-1)*Mathf.Pi*.5f);
    static Vector3 P(int shop,float x,float y,float z)=>Center(shop)+Turn(shop)*new Vector3(x,y,z);
    static float Height(int shop)=>floors[shop]*3.3f+1.5f;
    readonly record struct RayHit(bool Hit,Vector3 At,Vector3 Normal);
    RayHit Ray(Vector3 a,Vector3 b)
    {
        using var q=PhysicsRayQueryParameters3D.Create(a,b,1);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count==0?default:new(true,hit["position"].AsVector3(),hit["normal"].AsVector3());
    }
    RayHit[] Paths()
    {
        var hits=new List<RayHit>();
        hits.Add(Ray(new(0,1.1f,8),new(0,1.1f,-60)));
        hits.Add(Ray(new(-10,1.1f,0),new(10,1.1f,0)));
        hits.Add(Ray(new(-9.7f,1.1f,-10),new(-9.7f,1.1f,-60)));
        hits.Add(Ray(new(9.7f,1.1f,-10),new(9.7f,1.1f,-60)));
        hits.Add(Ray(new(0,2,0),new(0,-2,0)));
        hits.Add(Ray(new(-9.7f,2,-31),new(-9.7f,-2,-31)));
        hits.Add(Ray(new(9.7f,2,-31),new(9.7f,-2,-31)));
        for(int shop=0;shop<6;shop++)
        {
            float h=Height(shop);
            hits.Add(Ray(P(shop,3,h+8,2),P(shop,3,h-3,2)));
            hits.Add(Ray(P(shop,-3,h+8,-3),P(shop,-3,h-3,-3)));
        }
        return hits.ToArray();
    }
    async Task<Vector3[]> RoofTravel()
    {
        var capsule=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        capsule.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(capsule);await Frames();
        var ends=new List<Vector3>();
        for(int shop=0;shop<6;shop++)
        {
            float h=Height(shop);
            foreach(var site in new[]{(X:3f,Z:2f,H:h),(X:-3f,Z:-3f,H:h+2)})
            {
                capsule.GlobalPosition=P(shop,site.X,site.H+5,site.Z);capsule.ResetPhysicsInterpolation();
                using var contact=capsule.MoveAndCollide(Vector3.Down*10);
                Need(contact!=null&&Mathf.Abs(capsule.GlobalPosition.Y-site.H)<.035f,
                    $"actual shop {shop} rooftop landing was changed");
                ends.Add(capsule.GlobalPosition);
            }
            capsule.GlobalPosition=P(shop,3,h+.11f,2);capsule.ResetPhysicsInterpolation();
            using(var contact=capsule.MoveAndCollide(Turn(shop)*Vector3.Forward*4))
            {
                Need(contact==null&&capsule.GlobalPosition.DistanceTo(P(shop,3,h+.11f,-2))<.006f,
                    $"actual shop {shop} existing roof walk blocked");
                ends.Add(capsule.GlobalPosition);
            }
        }
        capsule.QueueFree();await Frames();return ends.ToArray();
    }
    static string Shape(Shape3D? shape)=>shape switch
    {
        BoxShape3D box=>"box:"+box.Size,
        CylinderShape3D cy=>"cylinder:"+cy.Height+":"+cy.Radius,
        SphereShape3D s=>"sphere:"+s.Radius,
        CapsuleShape3D cap=>"capsule:"+cap.Height+":"+cap.Radius,
        ConcavePolygonShape3D m=>"tri:"+string.Join(";",m.GetFaces()),
        ConvexPolygonShape3D cv=>"convex:"+string.Join(";",cv.Points),
        _=>shape?.GetClass().ToString()??"null"
    };
    static (Transform3D,string,bool)[] Shapes(StaticBody3D block)=>block.GetChildren()
        .OfType<CollisionShape3D>().Select(c=>(c.Transform,Shape(c.Shape),c.Disabled)).ToArray();
    static int Instances(StaticBody3D block)=>block.GetChildren().OfType<MultiMeshInstance3D>().Sum(m=>m.Multimesh.InstanceCount);
    readonly record struct GeometryData(Vector3[] Vertices,Vector3[] Normals,Color[] Colors,Vector2[] Tags);
    static GeometryData Data(MeshInstance3D m)
    {
        Need(m.Mesh is ArrayMesh&&m.Mesh.GetSurfaceCount()==1,"native real single art surface");
        using var ar=m.Mesh!.SurfaceGetArrays(0);
        return new(ar[(int)Mesh.ArrayType.Vertex].AsVector3Array(),ar[(int)Mesh.ArrayType.Normal].AsVector3Array(),
            ar[(int)Mesh.ArrayType.Color].AsColorArray(),ar[(int)Mesh.ArrayType.TexUV2].AsVector2Array());
    }
    static bool Same(GeometryData a,GeometryData b)=>a.Vertices.SequenceEqual(b.Vertices)&&a.Normals.SequenceEqual(b.Normals)&&
        a.Colors.SequenceEqual(b.Colors)&&a.Tags.SequenceEqual(b.Tags);
    static GeometryData Checked(MeshInstance3D m,int min,int max)
    {
        var a=Data(m);var v=a.Vertices;var n=a.Normals;
        Need(v.Length%3==0&&v.Length/3>=min&&v.Length/3<=max&&n.Length==v.Length&&a.Colors.Length==v.Length&&a.Tags.Length==v.Length&&
            v.All(p=>float.IsFinite(p.X+p.Y+p.Z))&&n.All(p=>p.LengthSquared()>.9f),
            $"actual {m.Name} body/window budget {v.Length/3} tris");
        for(int i=0;i<v.Length;i+=3)
            Need((v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(n[i])<-.98f,"actual upper-window normal back-facing");
        return a;
    }
    static (MeshInstance3D Wall,MeshInstance3D Panes,GeometryData W,GeometryData G) Inspect(WorldArt world,int oldInstances,int oldMeshes)
    {
        var core=world.GetNode<StaticBody3D>("Architecture");
        var wall=core.GetNode<MeshInstance3D>("Karakura_UpperArcadeWalls");
        var panes=core.GetNode<MeshInstance3D>("Karakura_UpperArcadeWindows");
        Need(core.GetChildren().OfType<MeshInstance3D>().Count()==oldMeshes+2&&
            world.FindChildren("Karakura_UpperArcade*","MeshInstance3D",true,false).Count==2&&
            wall.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off&&panes.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off&&
            wall.GetChildCount()==0&&panes.GetChildCount()==0,"actual two core-owned bounded batches only");
        Need(oldInstances-Instances(core)==224,
            $"actual original 16 upper floors ×14 primitive parts not replaced {oldInstances}->{Instances(core)}");
        Need(wall.MaterialOverride is StandardMaterial3D {VertexColorUseAsAlbedo:true,VertexColorIsSrgb:true}&&
            panes.MaterialOverride is ShaderMaterial sh&&sh.Shader.Code.Contains("UV2.x")&&
            sh.Shader.Code.Contains("uniform float dark;"),"actual original pigment and time-bound upper glass materials");
        var w=Checked(wall,6050,6700);var g=Checked(panes,640,640);
        var widths=new HashSet<int>();var heights=new HashSet<int>();
        for(int shop=0;shop<6;shop++)
        {
            var ids=Enumerable.Range(0,w.Tags.Length).Where(i=>(int)w.Tags[i].X==shop).ToArray();
            Need(ids.Length>1100&&ids.Any(i=>w.Tags[i].Y==-1)&&
                ids.Where(i=>w.Tags[i].Y>=1).Select(i=>w.Tags[i].Y).Distinct().Count()==floors[shop]-1,
                $"actual upper sculpt/roof geometry at shop {shop}");
            var bound=ids.Select(i=>Turn(shop).Transposed()*(w.Vertices[i]-Center(shop))).ToArray();
            Need(bound.All(p=>Mathf.Abs(p.X)<7.10f&&Mathf.Abs(p.Z)<7.03f&&p.Y>5.04f&&p.Y<Height(shop)+2.02f),
                $"actual upper trim encroached on original roof/ground envelope {shop}");
            for(int floor=1;floor<floors[shop];floor++)
            {
                var groups=Enumerable.Range(0,g.Tags.Length).Where(i=>Mathf.FloorToInt(g.Tags[i].X)==shop&&g.Tags[i].Y==floor)
                    .GroupBy(i=>g.Tags[i].X).ToArray();
                Need(groups.Length==20&&groups.All(q=>q.Count()==6),$"actual twenty separate opaque panes at {shop}/{floor}");
                foreach(var q in groups)
                {
                    int code=Mathf.RoundToInt((q.Key-shop)*32)-1,face=code/5,pane=code%5;
                    Need(code>=0&&code<20,"unstable room seed");
                    var local=q.Select(i=>Turn(shop).Transposed()*(g.Vertices[i]-Center(shop))).ToArray();
                    float across(Vector3 p)=>face switch{0=>p.X,1=>p.Z,2=>-p.X,_=>-p.Z};
                    float outward(Vector3 p)=>face switch{0=>p.Z,1=>-p.X,2=>-p.Z,_=>p.X};
                    float width=local.Max(across)-local.Min(across),height=local.Max(p=>p.Y)-local.Min(p=>p.Y);
                    float wantW=shop switch{0=>1.69f,1=>1.94f,2=>1.44f,3=>1.77f,4=>1.84f,_=>2.02f};
                    if((shop is 1 or 4)&&(pane is 0 or 4))wantW-=.34f;
                    if(shop==3&&pane==2)wantW-=.31f;
                    if(shop==5&&(pane&1)==1)wantW-=.22f;
                    float wantH=shop switch{0=>1.76f,1=>1.65f,2=>2.08f,3=>1.91f,4=>1.70f,_=>1.57f};
                    float depth=(face%2==0?6.78f:6.86f)+.057f;
                    float step=face%2==0?2.42f:2.25f;
                    Need(Mathf.Abs(width-wantW)<.005f&&Mathf.Abs(height-wantH)<.005f&&
                        Mathf.Abs((local.Max(across)+local.Min(across))*.5f-(pane-2)*step)<.005f&&
                        local.All(p=>Mathf.Abs(outward(p)-depth)<.005f),"actual room pane shape/position differs");
                    if(pane==2){widths.Add(Mathf.RoundToInt(width*100));heights.Add(Mathf.RoundToInt(height*100));}
                }
            }
        }
        Need(widths.Count>=5&&heights.Count==6,"actual material/pane archetype diversity lost");
        GD.Print($"KARAKURA upper six identities and roof finishes: {w.Vertices.Length/3} masonry tris + {g.Vertices.Length/3} panes, original instances {oldInstances}->{Instances(core)}.");
        return(wall,panes,w,g);
    }

    public override async void _Ready()
    {
        bool prior=WorldArt.ArcadeUpperArtEnabled,facadePrior=WorldArt.ArcadeFacadeArtEnabled;
        try
        {
            WorldArt.ArcadeFacadeArtEnabled=true;
            WorldArt.ArcadeUpperArtEnabled=false;
            var old=new WorldArt();AddChild(old);old.Build(0);await Frames();
            var oldCore=old.GetNode<StaticBody3D>("Architecture");
            Need(old.FindChildren("Karakura_UpperArcade*","MeshInstance3D",true,false).Count==0,"classic upper branch render changed");
            var before=Shapes(oldCore);int parts=Instances(oldCore),meshCount=oldCore.GetChildren().OfType<MeshInstance3D>().Count();
            var storefront=Data(oldCore.GetNode<MeshInstance3D>("Karakura_ArcadeFacadeArt"));
            var rays=Paths();var travel=await RoofTravel();
            Need(rays.Length==19&&!rays[0].Hit&&!rays[1].Hit&&rays[4].Hit,"actual classic road controls");
            for(int i=0;i<6;i++)
                Need(rays[7+i*2].Hit&&rays[8+i*2].Hit&&Mathf.Abs(rays[7+i*2].At.Y-Height(i))<.03f&&
                    Mathf.Abs(rays[8+i*2].At.Y-(Height(i)+2))<.03f,"actual old roof and penthouse surfaces");
            await DrainAudio(old);old.QueueFree();await Frames(6);

            WorldArt.ArcadeUpperArtEnabled=true;
            var world=new WorldArt();AddChild(world);world.Build(0);await Frames();
            var art=Inspect(world,parts,meshCount);
            var core=world.GetNode<StaticBody3D>("Architecture");
            Need(before.SequenceEqual(Shapes(core))&&Same(storefront,Data(core.GetNode<MeshInstance3D>("Karakura_ArcadeFacadeArt"))),
                "actual colliders or already-authored ART24 storefront geometry changed");
            Need(rays.Zip(Paths()).All(p=>p.First.Hit==p.Second.Hit&&(!p.First.Hit||
                p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f))&&
                travel.Zip(await RoofTravel()).All(p=>p.First.DistanceTo(p.Second)<.003f),
                "actual 19 road/roof rays or 18 physical land/walk paths changed");
            var shader=(ShaderMaterial)art.Panes.MaterialOverride!;
            var existing=core.GetChildren().OfType<MultiMeshInstance3D>().Select(m=>
                (m.Multimesh.Mesh as PrimitiveMesh)?.Material as ShaderMaterial)
                .First(m=>m!=null&&m.Shader.Code.Contains("float glare="))!;
            foreach(float seconds in new[]{0,168,240,480})
            {
                world.TickTown(seconds,new(0,0,8),false);
                float wanted=TownPlan.Sky(seconds+world.LocalTimeOffset).Lights;
                Need(Mathf.Abs(shader.GetShaderParameter("dark").AsSingle()-wanted)<.0001f&&
                    Mathf.Abs(existing.GetShaderParameter("dark").AsSingle()-wanted)<.0001f,
                    "actual day/rain/dusk/night update diverged from existing town windows");
            }
            world.Stream(new(0,0,-640),Vector3.Zero);await Frames(6);
            Need(GodotObject.IsInstanceValid(art.Wall)&&GodotObject.IsInstanceValid(art.Panes)&&
                world.FindChildren("Karakura_UpperArcade*","MeshInstance3D",true,false).Count==2,
                "actual permanent core art disappeared/duplicated streaming");
            world.Stream(new(0,0,8),Vector3.Zero);await Frames(6);
            Need(Same(art.W,Data(art.Wall))&&Same(art.G,Data(art.Panes)),"actual core arrays drifted on return");
            await DrainAudio(world);world.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(art.Wall)&&!GodotObject.IsInstanceValid(art.Panes),"upper art escaped realm retirement");

            var again=new WorldArt();AddChild(again);again.Build(0);await Frames();
            var fresh=Inspect(again,parts,meshCount);
            Need(Same(art.W,fresh.W)&&Same(art.G,fresh.G)&&before.SequenceEqual(Shapes(again.GetNode<StaticBody3D>("Architecture")))&&
                Same(storefront,Data(again.GetNode<StaticBody3D>("Architecture").GetNode<MeshInstance3D>("Karakura_ArcadeFacadeArt"))),
                "deterministic RNG/mesh/storefront/collision parity on rebuild");
            await DrainAudio(again);again.QueueFree();await Frames(6);
            GD.Print("PASS Karakura six upper facade identities, exact old shapes/ART24/RNG rebuild, 19 real rays/18 real roof land and walk paths, original time-bound lighting, two core batches/retirement. NO actual GPU appearance claim.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{WorldArt.ArcadeUpperArtEnabled=prior;WorldArt.ArcadeFacadeArtEnabled=facadePrior;}
    }
}
