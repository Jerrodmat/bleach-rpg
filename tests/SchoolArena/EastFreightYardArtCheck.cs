using Godot;
namespace Adventure;

public partial class EastFreightYardArtCheck:Node3D
{
    static readonly Vector3 Center=new(348,0,-36);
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
    static int CarrierId(int side,int j)=>(side<0?0:2)+(j<0?0:1);
    static int ContainerId(int side,int row,int level)=>(side<0?0:16)+(row+1)*3+level;
    readonly record struct Hit(bool Found,Vector3 At,Vector3 Normal);
    Hit Ray(Vector3 from,Vector3 to)
    {
        using var q=PhysicsRayQueryParameters3D.Create(from,to,1);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count==0?default:new(true,hit["position"].AsVector3(),hit["normal"].AsVector3());
    }
    Hit[] Rays()
    {
        var a=new List<Hit>{Ray(P(0,5,0),P(0,-4,0))};
        foreach(var dir in new[]{Vector3.Left,Vector3.Right,Vector3.Forward,Vector3.Back})
        {
            var p=Center+dir*11;
            a.Add(Ray(p+Vector3.Up*5,p-Vector3.Up*4));
        }
        a.Add(Ray(P(-13,1.2f,0),P(13,1.2f,0)));
        a.Add(Ray(P(0,1.2f,13),P(0,1.2f,-12)));
        a.Add(Ray(P(0,1.2f,-12),P(0,1.2f,-24)));
        foreach(int s in new[]{-1,1})a.Add(Ray(P(0,1.2f,0),P(s*25,1.2f,0)));
        foreach(int s in new[]{-1,1})a.Add(Ray(P(s*16,5,0),P(s*16,-3,0)));
        a.Add(Ray(P(0,20,-3),P(0,10,-3)));
        a.Add(Ray(P(0,13,2),P(0,13,-7)));
        foreach(int s in new[]{-1,1})a.Add(Ray(P(s*21,15,0),P(s*21,-2,0)));
        a.Add(Ray(P(0,17,12),P(0,17,-12)));
        return a.ToArray();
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
                $"old physical freight {label} route mismatch: {capsule.GlobalPosition}");
            ends.Add(capsule.GlobalPosition);
        }
        Move(P(-13,.12f,0),Vector3.Right*26,false,"open combat crossing");
        Move(P(0,.12f,13),Vector3.Forward*25,false,"open yard approach");
        Move(P(0,.12f,-12),Vector3.Back*25,false,"open retreat");
        Move(P(0,8,0),Vector3.Down*12,true,"old field floor");
        Need(Mathf.Abs(ends[^1].Y)<.04f,"actual old level field");
        Move(P(0,.12f,-12),Vector3.Forward*12,true,"original warehouse wall");
        Move(P(0,1.2f,0),Vector3.Right*25,true,"original container solid");
        Move(P(0,22,-3),Vector3.Down*15,true,"old gantry deck landing");
        Need(Mathf.Abs(ends[^1].Y-16.04f)<.04f,"actual old deck height");
        foreach(int s in new[]{-1,1})
        {
            Move(P(s*21,12,0),Vector3.Down*10,true,"original two-container stack landing");
            Need(Mathf.Abs(ends[^1].Y-6.19f)<.04f,"actual old container top height");
        }
        Move(P(0,17,12),Vector3.Forward*24,false,"air above old crane");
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
    static StaticBody3D Site(WorldArt w)=>w.GetNode<StaticBody3D>("Block_3_0");
    static int Instances(StaticBody3D b)=>b.GetChildren().OfType<MultiMeshInstance3D>().Sum(m=>m.Multimesh.InstanceCount);
    static int Glow(StaticBody3D b)=>b.GetChildren().OfType<MultiMeshInstance3D>().Where(m=>
        (m.Multimesh.Mesh as PrimitiveMesh)?.Material is ShaderMaterial sh&&sh.Shader.Code.Contains("dark*1.34"))
        .Sum(m=>m.Multimesh.InstanceCount);
    static (Vector3,Color,float,float)[] Lights(StaticBody3D b)=>b.GetChildren().OfType<OmniLight3D>()
        .Select(l=>(l.Position,l.LightColor,l.LightEnergy,l.OmniRange)).ToArray();
    static string[] Hook(WorldArt w)
    {
        var hook=Site(w).GetNode<Node3D>("Chain hoist");
        Need(hook.Position.DistanceTo(P(4,12.6f,-3))<.001f&&hook.GetChildCount()==6,"actual original swinging hoist");
        var result=new List<string>();
        foreach(var m in hook.GetChildren().OfType<MeshInstance3D>())
        {
            Need(m.Mesh is BoxMesh&&m.MaterialOverride is StandardMaterial3D&&m.VisibilityRangeEnd==142,
                "actual old original hook part owner");
            result.Add($"{m.Transform}|{((BoxMesh)m.Mesh).Size}|{((StandardMaterial3D)m.MaterialOverride).AlbedoColor}");
        }
        foreach(float seconds in new[]{19,37,71})
        {
            w.TickTown(seconds,Center,false);
            var expected=new Vector3(.046f*MathF.Sin(.78f*seconds),0,.085f*MathF.Cos(.83f*seconds));
            Need(hook.Rotation.DistanceTo(expected)<.0001f,"actual original animated chain-hoist phase");
            result.Add(hook.Rotation.ToString());
        }
        return result.ToArray();
    }
    readonly record struct Geometry(Vector3[] V,Vector3[] N,Color[] C,Vector2[] T);
    static bool Same(Geometry a,Geometry b)=>a.V.SequenceEqual(b.V)&&a.N.SequenceEqual(b.N)&&a.C.SequenceEqual(b.C)&&a.T.SequenceEqual(b.T);
    static Geometry Data(MeshInstance3D m,int tris)
    {
        Need(m.Mesh is ArrayMesh&&m.Mesh.GetSurfaceCount()==1&&m.GetChildCount()==0,"actual single mesh surface");
        using var ar=m.Mesh!.SurfaceGetArrays(0);
        var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();var n=ar[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var c=ar[(int)Mesh.ArrayType.Color].AsColorArray();var t=ar[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        Need(v.Length==tris*3&&v.Length==n.Length&&v.Length==c.Length&&v.Length==t.Length,
            $"actual {m.Name} triangle budget {v.Length/3}");
        for(int i=0;i<v.Length;i+=3)
            Need(float.IsFinite(v[i].X+v[i].Y+v[i].Z)&&float.IsFinite(v[i+1].X+v[i+1].Y+v[i+1].Z)&&
                float.IsFinite(v[i+2].X+v[i+2].Y+v[i+2].Z)&&
                (v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(n[i])<-.98f,"actual industrial facade/frame winding");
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
        Need(edges.Values.All(c=>c==2),"actual closed frame volume not welded");
        return edges.Count;
    }
    static (MeshInstance3D Gantry,MeshInstance3D Skin,Geometry G,Geometry S) Inspect(WorldArt w,int parts,int meshCount)
    {
        var block=Site(w);var gantry=block.GetNode<MeshInstance3D>("EastFreightGantrySculpt");
        var skin=block.GetNode<MeshInstance3D>("EastFreightContainerSkins");
        Need(block.GetChildren().OfType<MeshInstance3D>().Count()==meshCount+2&&parts-Instances(block)==376&&
            w.FindChildren("EastFreight*","MeshInstance3D",true,false).Count==2&&gantry.Position==Center&&skin.Position==Center&&
            gantry.CastShadow==GeometryInstance3D.ShadowCastingSetting.On&&skin.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off&&
            skin.VisibilityRangeEnd==136&&skin.VisibilityRangeEndMargin==10&&
            gantry.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,VertexColorIsSrgb:true}&&
            skin.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,VertexColorIsSrgb:true},
            $"actual two bounded industrial meshes, exact removed instances {parts}->{Instances(block)}");
        var g=Data(gantry,3536);var s=Data(skin,7056);
        Vector3[] Group(Geometry d,int part,int id)=>Enumerable.Range(0,d.V.Length).Where(k=>d.T[k]==new Vector2(part,id)).Select(k=>d.V[k]).ToArray();
        // Original KarakuraBlock deterministic quadrant seed; no other
        // RNG calls precede these 14 paint choices. Compare actual
        // vertex pigment, not Dummy renderer MultiMesh color readback.
        const int seed=7919+3*11939-571-193;
        var rng=new Random(seed);string[] colors=["913631","276474","a66b34","30517a"];
        int containers=0;
        foreach(int side in new[]{-1,1})
        for(int row=-1;row<=1;row++)
        for(int level=0;level<2+(row==side?1:0);level++)
        {
            int id=ContainerId(side,row,level);containers++;
            var center=new Vector3(side*21,1.55f+level*3.1f,row*14);
            var oldPaint=new Color(colors[rng.Next(colors.Length)]);
            var profile=Group(s,0,id);var local=profile.Select(p=>p-center).ToArray();
            Need(profile.Length==380*3&&local.All(p=>Mathf.Abs(p.X)>=2.254f&&Mathf.Abs(p.X)<=2.328f&&
                Mathf.Abs(p.Y)<1.381f&&Mathf.Abs(p.Z)<6.081f)&&
                local.Any(p=>Mathf.Abs(Mathf.Abs(p.X)-2.255f)<.001f)&&local.Any(p=>Mathf.Abs(Mathf.Abs(p.X)-2.327f)<.001f)&&
                Enumerable.Range(0,s.V.Length).Any(k=>s.T[k]==new Vector2(0,id)&&s.C[k].IsEqualApprox(oldPaint)),
                "actual continuous corrugation and original per-container RNG pigment");
            var ends=Group(s,1,id);var marks=Group(s,2,id);
            Need(ends.Length==108*3&&ends.All(p=>Mathf.Abs(p.Z-center.Z)>6.5f&&Mathf.Abs(p.Z-center.Z)<6.583f&&
                Mathf.Abs(p.X-center.X)<2.13f&&Mathf.Abs(p.Y-center.Y)<1.406f),"actual closed end panels and attached lock/hinge envelope");
            Need(marks.Length==16*3&&marks.All(p=>Mathf.Abs(p.X-center.X)>=2.319f&&Mathf.Abs(p.X-center.X)<2.418f&&
                Mathf.Sign(p.X-center.X)==-side&&Mathf.Abs(p.Z-center.Z-4.8f)<.411f),"actual original seated interior placard");
        }
        Need(containers==14,"actual all fourteen original container bodies");
        void Bar(Vector3[] q,Vector3 a,Vector3 b)
        {
            Need(q.Length==32*3&&Closed(q)==48&&q.Any(p=>p.DistanceTo(a)<.002f)&&q.Any(p=>p.DistanceTo(b)<.002f),
                "actual closed dimensional original structural bar endpoints");
        }
        foreach(int side in new[]{-1,1})
        {
            foreach(int j in new[]{-1,1})
            {
                int id=CarrierId(side,j);var leg=Group(g,3,id);var carrier=Group(g,4,id);
                Need(leg.Length==96*3&&carrier.Length==240*3,"actual original leg/carrier count");
                Bar(leg.Take(96).ToArray(),new(side*16,.8f,-3+5*j),new(side*16,13,-3+1.2f*j));
                Bar(leg.Skip(96).Take(96).ToArray(),new(side*16,2,-3+4.58f*j),new(side*16,10.5f,-3-2*j));
                Bar(leg.Skip(192).Take(96).ToArray(),new(side*16,1,-3+j*.33f),new(side*16,13,-3+j*.33f));
                Need(carrier.All(p=>Mathf.Abs(p.X-side*16)<.781f&&Mathf.Abs(p.Z-(-3+j*4.65f))<.681f&&
                    p.Y>.85f&&p.Y<2.89f),"actual wheel/band relief inside old carrier extent");
                for(int k=0;k<4;k++)Need(Closed(carrier.Skip(144+k*144).Take(144).ToArray())==72,
                    "actual closed wheel disc or axle hub");
            }
            float z=-3+side*1.32f;var beam=Group(g,5,side);
            Need(beam.Length==64*3,"actual real paired main/upper beam volumes");
            Bar(beam.Take(96).ToArray(),new(-18.5f,13,z),new(18.5f,13,z));
            Bar(beam.Skip(96).Take(96).ToArray(),new(-18.5f,15.5f,z),new(18.5f,15.5f,z));
            for(int k=-9;k<9;k++)Bar(Group(g,6,side*100+k+9),
                new(k*2,k%2==0?13:15.5f,z),new(k*2+2,k%2==0?15.5f:13,z));
            for(int k=-9;k<=9;k++)
            {
                float half=k%2==0?.295f:.305f;
                var plate=Group(g,7,side*100+k+9);
                Need(plate.Length==24*3&&plate.Any(p=>p.Z-z>half+.01f)&&plate.Any(p=>p.Z-z<-half-.01f)&&
                    plate.All(p=>Mathf.Abs(p.Z-z)<half+.021f),"actual visible attached brace junction plates");
            }
        }
        GD.Print($"EAST FREIGHT actual {g.V.Length/3} gantry + {s.V.Length/3} steel skin triangles, old parts {parts}->{Instances(block)}.");
        return(gantry,skin,g,s);
    }

    public override async void _Ready()
    {
        bool prior=EastFreightYardArt.Enabled;
        try
        {
            var danger=DistrictLife.All[0].Danger;
            Need(danger.Name=="East freight yard"&&danger.X==348&&danger.Z==-36&&danger.Radius==12&&danger.Contains(348,0,-36),
                "actual unchanged earned freight danger");
            EastFreightYardArt.Enabled=false;
            var old=new WorldArt();AddChild(old);old.Build(0);old.Stream(Center,Vector3.Zero);await Frames(6);
            var b=Site(old);var shape=Shapes(b);var hook=Hook(old);var lights=Lights(b);
            int parts=Instances(b),meshes=b.GetChildren().OfType<MeshInstance3D>().Count(),glow=Glow(b);
            Need(glow>0&&lights.Length>0&&old.FindChildren("EastFreight*","MeshInstance3D",true,false).Count==0,
                "literal classic freight construction and glow");
            var rays=Rays();var paths=await Travel();
            Need(rays.Length==17&&rays.Take(5).All(x=>x.Found)&&!rays[5].Found&&!rays[6].Found&&
                rays.Skip(7).Take(9).All(x=>x.Found)&&!rays[16].Found,"actual original freight lane, warehouse, deck, stack and overhead controls");
            Need(Mathf.Abs(rays[12].At.Y-16.04f)<.03f&&Mathf.Abs(rays[14].At.Y-6.19f)<.03f&&Mathf.Abs(rays[15].At.Y-6.19f)<.03f,
                "actual literal old gantry/container landing grade");
            await DrainAudio(old);old.QueueFree();await Frames(6);

            EastFreightYardArt.Enabled=true;
            var w=new WorldArt();AddChild(w);w.Build(0);w.Stream(Center,Vector3.Zero);await Frames(6);
            var art=Inspect(w,parts,meshes);
            Need(shape.SequenceEqual(Shapes(Site(w)))&&hook.SequenceEqual(Hook(w))&&lights.SequenceEqual(Lights(Site(w)))&&
                glow==Glow(Site(w))&&danger==DistrictLife.All[0].Danger,"exact old collider/hoist animation/lamps/Danger site");
            Need(rays.Zip(Rays()).All(p=>p.First.Found==p.Second.Found&&(!p.First.Found||
                p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f))&&
                paths.Zip(await Travel()).All(p=>p.First.DistanceTo(p.Second)<.003f),
                "actual 17 original rays or ten old physical combat/landing/flight paths changed");
            var g=art.Gantry.Mesh;var s=art.Skin.Mesh;
            w.Stream(new(-640,0,-640),Vector3.Zero);await Frames(6);
            Need(!GodotObject.IsInstanceValid(art.Gantry)&&!GodotObject.IsInstanceValid(art.Skin),"actual yard meshes escaped stream");
            w.Stream(Center,Vector3.Zero);await Frames(6);var again=Inspect(w,parts,meshes);
            Need(again.Gantry.Mesh==g&&again.Skin.Mesh==s&&Same(art.G,again.G)&&Same(art.S,again.S)&&
                shape.SequenceEqual(Shapes(Site(w)))&&hook.SequenceEqual(Hook(w))&&lights.SequenceEqual(Lights(Site(w))),
                "actual shared cached steel mesh and original deterministic yard/hoist rebuild");
            await DrainAudio(w);w.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(again.Gantry)&&!GodotObject.IsInstanceValid(again.Skin),"yard mesh escaped realm");
            GD.Print("PASS East Freight Yard: actual 17 rays/10 capsule routes, original field/container paint RNG/colliders/moving hoist/lamps, two sculpted surfaces. NO GPU claim.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{EastFreightYardArt.Enabled=prior;}
    }
}
