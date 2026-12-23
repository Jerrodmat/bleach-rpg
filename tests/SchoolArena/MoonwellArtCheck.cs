using Godot;
namespace Adventure;

public partial class MoonwellArtCheck:Node3D
{
    static readonly Vector3 Center=new(90,0,38);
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
    static Vector3 Haru()=>(Vector3)typeof(Expedition).GetField("HaruSite",
        System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic)!.GetValue(null)!;
    readonly record struct Hit(bool Found,Vector3 At,Vector3 Normal);
    Hit Ray(Vector3 from,Vector3 to)
    {
        using var q=PhysicsRayQueryParameters3D.Create(from,to,1);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count==0?default:new(true,hit["position"].AsVector3(),hit["normal"].AsVector3());
    }
    Hit[] Rays()
    {
        var hits=new List<Hit>{Ray(P(0,6,0),P(0,-3,0))};
        foreach(var dir in new[]{Vector3.Right,Vector3.Left,Vector3.Forward,Vector3.Back})
        {
            var p=Center+dir*5.9f;
            hits.Add(Ray(p+Vector3.Up*5,p-Vector3.Up*3));
        }
        hits.Add(Ray(Haru()+Vector3.Up*5,Haru()-Vector3.Up*3));
        hits.Add(Ray(P(0,1.2f,-17),P(0,1.2f,0)));
        hits.Add(Ray(P(22,1.2f,0),P(0,1.2f,0)));
        hits.Add(Ray(P(0,1.2f,0),P(0,1.2f,20)));
        foreach(int s in new[]{-1,1})hits.Add(Ray(P(0,1.2f,0),P(s*13,1.2f,15)));
        hits.Add(Ray(P(20,1.2f,-17),P(22,1.2f,-17)));
        hits.Add(Ray(P(0,25,0),P(0,25,20)));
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
                $"old actual Moonwell {label} route mismatch: {capsule.GlobalPosition}");
            ends.Add(capsule.GlobalPosition);
        }
        Move(Haru()+Vector3.Up*.12f,Vector3.Back*17,false,"actual Haru road to refuge");
        Move(P(0,.12f,0),Vector3.Forward*17,false,"refuge to Haru road");
        Move(P(22,.12f,0),Vector3.Left*22,false,"open east caravan route");
        Move(P(0,.12f,0),Vector3.Back*20,false,"clear path below petrified arch");
        Move(P(0,8,0),Vector3.Down*12,true,"old flat refuge floor landing");
        Need(Mathf.Abs(ends[^1].Y)<.04f,"actual old refuge floor");
        foreach(int s in new[]{-1,1})Move(P(0,.12f,0),new(s*14,0,16),true,"original solid root");
        Move(P(0,25,0),Vector3.Back*20,false,"air above old canopy");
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
    static StaticBody3D Site(WorldArt w)=>w.GetNode<StaticBody3D>("Block_1_0");
    static int Instances(StaticBody3D b)=>b.GetChildren().OfType<MultiMeshInstance3D>().Sum(m=>m.Multimesh.InstanceCount);
    static int Glow(StaticBody3D b)=>b.GetChildren().OfType<MultiMeshInstance3D>().Where(m=>
        (m.Multimesh.Mesh as PrimitiveMesh)?.Material is ShaderMaterial sh&&sh.Shader.Code.Contains("dark*1.34"))
        .Sum(m=>m.Multimesh.InstanceCount);
    static (Vector3[],Vector3[],int[]) Dune(StaticBody3D b)
    {
        using var ar=b.GetNode<MeshInstance3D>("Windward").Mesh!.SurfaceGetArrays(0);
        return(ar[(int)Mesh.ArrayType.Vertex].AsVector3Array(),ar[(int)Mesh.ArrayType.Normal].AsVector3Array(),
            ar[(int)Mesh.ArrayType.Index].AsInt32Array());
    }
    static bool Same((Vector3[],Vector3[],int[]) a,(Vector3[],Vector3[],int[]) b)=>
        a.Item1.SequenceEqual(b.Item1)&&a.Item2.SequenceEqual(b.Item2)&&a.Item3.SequenceEqual(b.Item3);
    static string[] Camp(StaticBody3D b)
    {
        var awnings=b.GetChildren().OfType<MeshInstance3D>().Where(m=>m.Mesh is PlaneMesh plane&&plane.Size==new Vector2(9,10)).ToArray();
        Need(awnings.Length==3&&awnings.All(m=>m.MaterialOverride is ShaderMaterial sh&&sh.Shader.Code.Contains("TIME*1.8")),
            "actual original moving caravan fabric");
        var result=awnings.Select(m=>$"{m.Transform}|{((PlaneMesh)m.Mesh!).Size}|{((ShaderMaterial)m.MaterialOverride!).Shader.Code}").ToList();
        var dust=b.GetChildren().OfType<CpuParticles3D>().Single(p=>p.Position.DistanceTo(P(0,.2f,9))<.001f);
        var light=b.GetChildren().OfType<OmniLight3D>().Single(l=>l.Position.DistanceTo(P(0,7.1f,11))<.001f);
        Need(dust.Amount==104&&Math.Abs(dust.Lifetime-3.6)<.0001&&light.LightColor.IsEqualApprox(new Color("61ffde"))&&
            Mathf.Abs(light.LightEnergy-4.1f)<.0001f&&light.OmniRange==15,"actual original mint Moonwell lamp/drift");
        result.Add($"{dust.Transform}|{dust.Amount}|{dust.Direction}|{dust.InitialVelocityMin}|{dust.InitialVelocityMax}");
        foreach(var l in b.GetChildren().OfType<OmniLight3D>())
            result.Add($"{l.Transform}|{l.LightColor}|{l.LightEnergy}|{l.OmniRange}");
        return result.ToArray();
    }
    static ShaderMaterial Water(StaticBody3D b)
    {
        var pool=b.GetChildren().OfType<MeshInstance3D>().Single(m=>m.Position.DistanceTo(P(0,.03f,0))<.001f&&
            m.Mesh is CylinderMesh);
        var mesh=(CylinderMesh)pool.Mesh!;
        Need(mesh.TopRadius==8.6f&&mesh.BottomRadius==8.6f&&mesh.Height==.055f&&mesh.RadialSegments==64&&
            pool.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off&&pool.MaterialOverride is ShaderMaterial sh&&
            sh.Shader.Code.Contains("if(!rescued) EMISSION")&&sh.Shader.Code.Contains("moon(p+vec2(3.42,0.))"),
            "literal old two-to-one water reflection owner/geometry");
        return (ShaderMaterial)pool.MaterialOverride!;
    }
    readonly record struct Geometry(Vector3[] V,Vector3[] N,Color[] C,Vector2[] T);
    static bool Same(Geometry a,Geometry b)=>a.V.SequenceEqual(b.V)&&a.N.SequenceEqual(b.N)&&a.C.SequenceEqual(b.C)&&a.T.SequenceEqual(b.T);
    static Geometry Data(MeshInstance3D m,int tris)
    {
        Need(m.Mesh is ArrayMesh&&m.Mesh.GetSurfaceCount()==1&&m.GetChildCount()==0,"actual bounded single mesh");
        using var ar=m.Mesh!.SurfaceGetArrays(0);
        var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();var n=ar[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var c=ar[(int)Mesh.ArrayType.Color].AsColorArray();var t=ar[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        Need(v.Length==tris*3&&v.Length==n.Length&&v.Length==c.Length&&v.Length==t.Length,
            $"actual {m.Name} triangle budget {v.Length/3}");
        for(int i=0;i<v.Length;i+=3)
            Need(float.IsFinite(v[i].X+v[i].Y+v[i].Z)&&float.IsFinite(v[i+1].X+v[i+1].Y+v[i+1].Z)&&
                float.IsFinite(v[i+2].X+v[i+2].Y+v[i+2].Z)&&
                (v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(n[i])<-.98f,"actual stone/inlay winding");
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
        Need(edges.Values.All(c=>c==2),"actual dimensional Moonwell shell not welded");
        return edges.Count;
    }
    static (MeshInstance3D Body,MeshInstance3D Glyph,Geometry B,Geometry G) Inspect(WorldArt w,int parts,int meshes)
    {
        var block=Site(w);var body=block.GetNode<MeshInstance3D>("MoonwellPetrifiedArch");
        var glyph=block.GetNode<MeshInstance3D>("MoonwellRescueCrescents");
        Need(block.GetChildren().OfType<MeshInstance3D>().Count()==meshes+2&&parts-Instances(block)==59&&
            w.FindChildren("MoonwellPetrifiedArch","MeshInstance3D",true,false).Count==1&&
            w.FindChildren("MoonwellRescueCrescents","MeshInstance3D",true,false).Count==1&&
            body.Position==Center&&glyph.Position==Center&&body.CastShadow==GeometryInstance3D.ShadowCastingSetting.On&&
            glyph.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off&&glyph.MaterialOverride is ShaderMaterial gm&&
            gm.Shader.Code.Contains("if(rescued && warm>.5)discard")&&gm.Shader.Code.Contains("warm=UV2.x"),
            $"actual two original surfaces, old parts {parts}->{Instances(block)}");
        if(WorldArt.HuecoBoneArt)
            Need(body.MaterialOverride is ShaderMaterial sh&&sh.Shader.Code.Contains("float runoff=")&&
                block.GetChildren().OfType<MultiMeshInstance3D>().Any(n=>(n.Multimesh.Mesh as PrimitiveMesh)?.Material==body.MaterialOverride),
                "actual existing bone stone material");
        else Need(body.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,VertexColorIsSrgb:false},"old linear blue palette");
        var b=Data(body,2240);var g=Data(glyph,60);
        Vector3[] Group(Geometry a,int part,int slot)=>Enumerable.Range(0,a.V.Length).Where(k=>a.T[k]==new Vector2(part,slot)).Select(k=>a.V[k]).ToArray();
        for(int i=0;i<34;i++)
        {
            float a=i*Mathf.Tau/34;var p=new Vector3(Mathf.Cos(a)*8.81f,.012f,Mathf.Sin(a)*8.81f);
            var turn=new Basis(Vector3.Up,-a+Mathf.Pi*.5f);
            var q=Group(b,3,i);var local=q.Select(v=>turn.Transposed()*(v-p)).ToArray();
            Need(q.Length==32*3&&Closed(q)==48&&local.All(v=>Mathf.Abs(v.X)<.731f&&Mathf.Abs(v.Y)<.156f&&Mathf.Abs(v.Z)<.416f),
                "actual original faceted low rim stone envelope");
        }
        foreach(int side in new[]{-1,1})
        {
            var root=new Vector3(side*13,0,15);var fork=new Vector3(side*11.4f,9.7f,14);var arch=new Vector3(side*5,16,14);
            var tip=new Vector3(-side*2,18.5f,14);
            var q=Group(b,0,side);
            Need(q.Length==160*3&&Closed(q)==240&&q.Any(p=>p.DistanceTo(root-Vector3.Up)<.002f)&&q.Any(p=>p.DistanceTo(tip)<.002f),
                "actual joined petrified tree root-to-inner-tip arch");
            Need(q.Where(p=>Mathf.Abs(p.DistanceTo(fork)-1.36f)<.003f).Distinct().Count()>=8&&
                q.Where(p=>Mathf.Abs(p.DistanceTo(arch)-.78f)<.003f).Distinct().Count()>=8,
                "actual original fork/arch junction rings, not disconnected primitive cones");
            void Spike(Vector3[] points,Vector3 a,Vector3 z,float width)
            {
                var axis=(z-a).Normalized();float len=a.DistanceTo(z);
                float T(Vector3 p)=>(p-a).Dot(axis)/len;
                Need(points.Length==48*3&&Closed(points)==72&&points.Any(p=>p.DistanceTo(a)<.002f)&&
                    points.Any(p=>p.DistanceTo(z)<.002f)&&points.All(p=>T(p)>=-.001f&&T(p)<=1.001f&&
                        (p-a.Lerp(z,T(p))).Length()<=width*.5f+.002f),"actual original branching/root mineral centerline");
            }
            int id=side<0?0:3;
            Spike(Group(b,1,id),arch,new(side*6.4f,22.3f,14),1.34f);
            Spike(Group(b,1,id+1),fork,new(side*19,18,12),2.2f);
            Spike(Group(b,1,id+2),new(side*15,13.5f,13),new(side*21,13,8),1.33f);
            for(int i=0;i<5;i++)
            {
                var p=root+new Vector3(i*side-.73f,0,i-3);
                Spike(Group(b,2,(side<0?0:5)+i),p,p+new Vector3(side,2+i%3*1.4f,-.52f),1.42f);
            }
            int warm=side<0?1:0;var ring=Group(g,warm,side);
            Need(ring.Length==30*3&&ring.All(p=>Mathf.Sign(p.X)==side&&Mathf.Abs(p.Y-11.7f)<.601f&&Mathf.Abs(p.Z-13.08f)<.0001f)&&
                ring.Any(p=>Mathf.Abs(p.X)>.99f)&&ring.Any(p=>Mathf.Abs(p.X)<.43f),
                "actual real curved separate pale and warm crescent silhouettes in recessed pendant");
        }
        var pendant=Group(b,4,0);
        Need(pendant.Length==64*3&&Closed(pendant)==96&&pendant.All(p=>Mathf.Abs(p.X)<2.341f&&
            Mathf.Abs(p.Y-11.7f)<2.341f&&p.Z>=12.929f&&p.Z<=14.611f)&&pendant.Any(p=>p.Y==14.04f||Mathf.Abs(p.Y-14.04f)<.001f)&&
            pendant.Any(p=>p.Z==13.10f&&Mathf.Abs(p.X)<.001f),
            "actual dimensional pendant with dark recessed center, original suspension overlap");
        GD.Print($"MOONWELL native {b.V.Length/3} stone + {g.V.Length/3} crescent triangles, old parts {parts}->{Instances(block)}.");
        return(body,glyph,b,g);
    }
    static void State(WorldArt w,bool rescued)
    {
        var block=Site(w);var water=Water(block);
        var moon=(ShaderMaterial)block.GetNode<MeshInstance3D>("MoonwellRescueCrescents").MaterialOverride!;
        Need(water.GetShaderParameter("rescued").AsBool()==rescued&&moon.GetShaderParameter("rescued").AsBool()==rescued,
            "actual original reflection/new inlay state must agree");
    }

    // In-memory production progression APIs only, no user profile/file or
    // simulated rendered assertion. Existing real guard and story fixtures
    // verify the actual combat/interaction authority separately.
    static Journey JourneyAtHueco()
    {
        var j=new Journey();j.Choose(1);
        for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
        for(int realm=0;realm<2;realm++)
        {
            j.Investigate();for(int k=0;k<j.Goal;k++)j.Defeat();j.Defeat(true);j.Travel(realm+1);
        }
        Need(j.Realm==2&&!j.HasDeed(1),"in-memory original journey reaches Hueco without rescue");
        return j;
    }

    public override async void _Ready()
    {
        bool prior=MoonwellArt.Enabled;
        try
        {
            var refuge=DistrictLife.All[2].Haven;
            Need(refuge.Name=="Moonwell"&&refuge.X==90&&refuge.Z==38&&refuge.Radius==6&&Haru()==new Vector3(90,0,21)&&
                FieldEffect.At(2,true,false,false).Healing==8,"actual original refuge/return story location");
            MoonwellArt.Enabled=false;
            var old=new WorldArt();AddChild(old);old.Build(2);old.Stream(Center,Vector3.Zero);await Frames(6);
            var block=Site(old);var shapes=Shapes(block);var dune=Dune(block);var camp=Camp(block);
            int parts=Instances(block),meshes=block.GetChildren().OfType<MeshInstance3D>().Count(),glow=Glow(block);
            var oldWater=Water(block);var code=oldWater.Shader.Code;
            Need(glow>=28&&old.FindChildren("MoonwellPetrifiedArch","MeshInstance3D",true,false).Count==0&&
                !oldWater.GetShaderParameter("rescued").AsBool(),"literal classic reflection and old arch");
            var rays=Rays();var walk=await Travel();
            Need(rays.Length==13&&rays.Take(6).All(h=>h.Found)&&!rays[6].Found&&!rays[7].Found&&!rays[8].Found&&
                rays.Skip(9).Take(3).All(h=>h.Found)&&!rays[12].Found,"actual old refuge/road/roots/caravan/air controls");
            await DrainAudio(old);old.QueueFree();await Frames(6);

            MoonwellArt.Enabled=true;
            var w=new WorldArt();AddChild(w);w.Build(2);w.Stream(Center,Vector3.Zero);await Frames(6);
            var art=Inspect(w,parts,meshes);block=Site(w);
            Need(shapes.SequenceEqual(Shapes(block))&&Same(dune,Dune(block))&&camp.SequenceEqual(Camp(block))&&
                glow-Glow(block)==2&&Water(block).Shader.Code==code&&refuge==DistrictLife.All[2].Haven,
                "exact original terrain/refuge/camp/roots/awnings/lamp and only two old diamond glow parts replaced");
            Need(rays.Zip(Rays()).All(p=>p.First.Found==p.Second.Found&&(!p.First.Found||
                p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f))&&
                walk.Zip(await Travel()).All(p=>p.First.DistanceTo(p.Second)<.003f),
                "actual 13 original rays or eight physical refuge/side route/root/flight paths changed");
            var journey=JourneyAtHueco();
            Need(journey.RecordDeed(2,1,false)==""&&!journey.HasDeed(1),"existing rescue rejects non-calm state");
            w.MoonwellRescued(journey.HasDeed(1));State(w,false);
            var material=(ShaderMaterial)art.Glyph.MaterialOverride!;
            var water=Water(block);var mesh=art.Body.Mesh;var glyph=art.Glyph.Mesh;
            Need(journey.RecordDeed(2,1,true)!=""&&journey.HasDeed(1),"actual in-memory original rescue flag");
            w.MoonwellRescued(journey.HasDeed(1));State(w,true);
            Need(art.Body.Mesh==mesh&&art.Glyph.Mesh==glyph&&art.Glyph.MaterialOverride==material&&Water(block)==water,
                "actual two-to-one inlay/old reflection update changes material state only");
            w.Stream(new(-640,0,-640),Vector3.Zero);await Frames(6);
            Need(!GodotObject.IsInstanceValid(art.Body)&&!GodotObject.IsInstanceValid(art.Glyph),
                "actual Moonwell nodes leave streamed cell");
            w.MoonwellRescued(false);w.MoonwellRescued(journey.HasDeed(1));
            w.Stream(Center,Vector3.Zero);await Frames(6);
            var again=Inspect(w,parts,meshes);State(w,true);
            Need(again.Body.Mesh==mesh&&again.Glyph.Mesh==glyph&&again.Glyph.MaterialOverride==material&&
                Water(Site(w))==water&&Same(art.B,again.B)&&Same(art.G,again.G)&&shapes.SequenceEqual(Shapes(Site(w))),
                "actual existing quest state and same cached meshes/material persisted through unload");
            await DrainAudio(w);w.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(again.Body)&&!GodotObject.IsInstanceValid(again.Glyph),"Moonwell realm retirement");

            // Another world cannot inherit another journey's rescue.
            var fresh=new WorldArt();AddChild(fresh);fresh.Build(2);fresh.Stream(Center,Vector3.Zero);await Frames(6);
            var a=Inspect(fresh,parts,meshes);State(fresh,false);
            Need(a.Glyph.Mesh==glyph&&a.Glyph.MaterialOverride!=material,
                "immutable shared artwork but independent per-world state");
            await DrainAudio(fresh);fresh.QueueFree();await Frames(6);
            var restored=new WorldArt();restored.MoonwellRescued(journey.HasDeed(1));AddChild(restored);
            restored.Build(2);restored.Stream(Center,Vector3.Zero);await Frames(6);State(restored,true);
            await DrainAudio(restored);restored.QueueFree();await Frames(6);
            GD.Print("PASS MOONWELL actual 13 rays/8 capsule paths, original Haru/refuge, two-to-one same material state on original in-memory deed + streamed/recreated worlds, closed original arch. Native uniform/geometry evidence only; no GPU claim or actual guard-fight claim.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{MoonwellArt.Enabled=prior;}
    }
}
