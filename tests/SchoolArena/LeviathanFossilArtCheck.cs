using Godot;
namespace Adventure;

public partial class LeviathanFossilArtCheck:Node3D
{
    static readonly Vector3 Site=new(38,0,-94);
    static void Need(bool ok,string why){if(!ok)throw new Exception("Leviathan fossil: "+why);}
    async Task Frames(int n=5){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    async Task Retire(WorldArt w)
    {
        foreach(var p in w.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>())
        {p.Stop();p.Stream=null;}
        foreach(var p in w.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>())
        {p.Stop();p.Stream=null;}
        ulong began=Time.GetTicksMsec();int n=0;
        do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);n++;}
        while(n<4||Time.GetTicksMsec()-began<250);
        w.QueueFree();await Frames(6);
    }
    static StaticBody3D Block(WorldArt w)=>w.GetNode<StaticBody3D>("Block_0_-1");
    static string Shape(Shape3D? s)=>s switch{
        BoxShape3D b=>"box:"+b.Size,CylinderShape3D cy=>"cylinder:"+cy.Radius+":"+cy.Height,
        ConvexPolygonShape3D v=>"convex:"+string.Join(";",v.Points),ConcavePolygonShape3D cc=>"tri:"+string.Join(";",cc.GetFaces()),
        SphereShape3D sp=>"sphere:"+sp.Radius,_=>s?.GetClass().ToString()??"null"};
    static (Transform3D,string,bool)[] Shapes(WorldArt w)=>Block(w).GetChildren().OfType<CollisionShape3D>()
        .Select(n=>(n.Transform,Shape(n.Shape),n.Disabled)).ToArray();
    static int Parts(WorldArt w)=>Block(w).GetChildren().OfType<MultiMeshInstance3D>().Sum(n=>n.Multimesh.InstanceCount);
    static int Direct(WorldArt w)=>Block(w).GetChildren().OfType<MeshInstance3D>().Count();
    static int Lights(WorldArt w)=>Block(w).FindChildren("*","",true,false).OfType<Light3D>().Count();

    // Verify the known authored 14 centerlines and physical sampled
    // cylinders against the actual mounted native scene, not a substitute.
    static Vector3 Point(int i,int s,float t)
    {
        float z=-73-i*5,radius=13.5f-i*.87f;
        float rise=radius*(1.3f+.15f*Mathf.Cos(i+s));
        float a=t*(1.486f+.037f*Mathf.Sin(i*1.2f+s));
        return new(38+s*radius*(Mathf.Cos(a)+.19f*Mathf.Sin(a*2)),rise*Mathf.Sin(a)-.45f,z-1.78f*t);
    }
    static void RibPhysical(WorldArt w)
    {
        var all=Block(w).GetChildren().OfType<CollisionShape3D>().ToArray();
        var owners=new HashSet<CollisionShape3D>();
        for(int i=0;i<7;i++)foreach(int s in new[]{-1,1})
        {
            int segments=(i==0&&s<0||i==4&&s>0)?3:7;
            for(int j=0;j<segments;j++)
            {
                var a=Point(i,s,j/7f);var b=Point(i,s,(j+1)/7f);
                float width=2.58f*(1-i*.055f)*Mathf.Pow(1-(j+.5f)/7f,.61f);
                var found=all.Where(c=>c.Shape is CylinderShape3D cy&&
                    c.Position.DistanceTo((a+b)*.5f)<.001f&&
                    Mathf.Abs(cy.Height-((b-a).Length()+.11f))<.001f&&Mathf.Abs(cy.Radius-width*.46f)<.001f&&
                    c.Basis.Y.DistanceTo((b-a).Normalized())<.001f).ToArray();
                Need(found.Length==1&&owners.Add(found[0]),"actual original sampled physical rib "+i+"/"+s+"/"+j);
            }
        }
        Need(owners.Count==90,"actual all 90 original rib cylinder owners");
    }
    readonly record struct Exterior(Vector3[] V,Vector3[] Norm,int[] Ix,Color Bone);
    static Exterior Ribs(WorldArt w,bool candidate)
    {
        var n=Block(w).GetNode<MeshInstance3D>("Leviathan");
        Need(n.Mesh is ArrayMesh a&&a.GetSurfaceCount()==1&&n.MaterialOverride is StandardMaterial3D,
            "actual original indexed outer rib mesh and material");
        using var ar=n.Mesh.SurfaceGetArrays(0);
        var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var normals=ar[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var ix=ar[(int)Mesh.ArrayType.Index].AsInt32Array();
        Need(v.Length==2556&&normals.Length==v.Length&&ix.Length==(candidate?4752:4766)*3,
            $"actual exterior topology unchanged except two old 7-triangle caps: {v.Length}/{ix.Length/3}");
        return new(v,normals,ix,((StandardMaterial3D)n.MaterialOverride!).AlbedoColor);
    }
    static bool SameOpenExterior(Exterior old,Exterior opened)
    {
        var kept=new List<int>();
        for(int j=0;j<old.Ix.Length;j+=3)
        {
            int a=old.Ix[j],b=old.Ix[j+1],c=old.Ix[j+2];
            bool Cap(int edge)=>a>=edge&&a<edge+9&&b>=edge&&b<edge+9&&c>=edge&&c<edge+9;
            if(Cap(81)||Cap(1755))continue;
            kept.Add(a);kept.Add(b);kept.Add(c);
        }
        return(old.V.SequenceEqual(opened.V)&&old.Norm.SequenceEqual(opened.Norm)&&
            kept.SequenceEqual(opened.Ix)&&old.Ix.Length-kept.Count==42&&old.Bone.IsEqualApprox(opened.Bone));
    }
    static MeshInstance3D Fossil(WorldArt w,Exterior original)
    {
        var n=Block(w).GetNode<MeshInstance3D>("LeviathanFossilResonators");
        Need(n.Mesh is ArrayMesh a&&a.GetSurfaceCount()==1&&n.MaterialOverride is StandardMaterial3D m&&
            m.VertexColorUseAsAlbedo&&n.FindChildren("*","CollisionShape3D",true,false).Count==0,
            "actual one bounded palette-aware fossil sculpture");
        using var ar=n.Mesh.SurfaceGetArrays(0);
        var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();var tags=ar[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        var normals=ar[(int)Mesh.ArrayType.Normal].AsVector3Array();var c=ar[(int)Mesh.ArrayType.Color].AsColorArray();
        Need(v.Length==2046*3&&v.Length==tags.Length&&v.Length==normals.Length&&v.Length==c.Length,
            $"actual bounded fossil triangles {v.Length/3}");
        for(int j=0;j<v.Length;j+=3)Need((v[j+1]-v[j]).Cross(v[j+2]-v[j]).Normalized().Dot(normals[j])<-.98f,
            "actual clockwise weathered 3D surfaces");
        for(int id=0;id<2;id++)
        {
            int i=id==0?0:4,s=id==0?-1:1,edge=id==0?81:1755;
            var center=Point(i,s,3f/7);var tangent=(Point(i,s,3f/7+.01f)-Point(i,s,3f/7-.01f)).Normalized();
            var rim=v.Where((_,k)=>tags[k]==new Vector2(0,id)).ToArray();
            var deepest=v.Where((_,k)=>tags[k]==new Vector2(3,id)).ToArray();
            Need(rim.Length==54&&deepest.Length==27&&
                original.V.Skip(edge).Take(9).All(p=>rim.Contains(p))&&
                deepest.Min(p=>(p-center).Dot(tangent))<-.46f&&deepest.Max(p=>(p-center).Dot(tangent))<-.38f,
                "actual same rim and recessed non-enterable cavity, not flat color cap");
            float Bright(Color q)=>q.R+q.G+q.B;
            Need(c.Where((_,k)=>tags[k]==new Vector2(0,id)).Average(Bright)>
                c.Where((_,k)=>tags[k]==new Vector2(3,id)).Average(Bright)+.6f,
                "actual pale cortex vs dark recessed fracture contrast");
        }
        for(int id=0;id<12;id++)
        {
            float z=-70-id*1.77f;
            var body=v.Where((_,k)=>tags[k]==new Vector2(4,id)).ToArray();
            var tooth=v.Where((_,k)=>tags[k]==new Vector2(5,id)).ToArray();
            Need(body.Length==144*3&&body.All(p=>Mathf.Abs(p.X-38)<=1.801f&&Mathf.Abs(p.Z-z)<=.766f)&&
                Mathf.Abs(body.Max(p=>p.Y)-.26f)<.001f&&tooth.Length==(id%3==0?0:72)&&
                (tooth.Length==0||tooth.Max(p=>p.Y)==.83f),
                "actual 12 low anatomical vertebrae and original eight neural tips, no new visual blockage");
        }
        return n;
    }
    readonly record struct Hit(bool Found,Vector3 At,Vector3 Normal);
    Hit Ray(Vector3 a,Vector3 b)
    {
        using var q=PhysicsRayQueryParameters3D.Create(a,b,1);
        using var r=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return r.Count==0?default:new(true,r["position"].AsVector3(),r["normal"].AsVector3());
    }
    static Vector3 Spot(int row,int s)
    {
        var (x,z)=RibShadows.Spot(row,s);return new(x,0,z);
    }
    Hit[] Rays()
    {
        var hits=new List<Hit>();
        foreach(int row in Enumerable.Range(0,3))foreach(int s in new[]{-1,1})
        {
            var p=Spot(row,s);var h=Ray(p+Vector3.Up*2,p+Vector3.Down*2);
            Need(h.Found&&Mathf.Abs(h.At.Y)<.05f,"actual clear existing scout shadow ground");
            hits.Add(h);
        }
        var site=Ray(Site+Vector3.Up*2,Site+Vector3.Down*2);
        Need(site.Found&&Mathf.Abs(site.At.Y)<.05f,"actual existing Rain Song site");hits.Add(site);
        for(int i=0;i<7;i++)foreach(int s in new[]{-1,1})
        {
            var p=(Point(i,s,0)+Point(i,s,1f/7))*.5f;
            var h=Ray(new(p.X,30,p.Z),new(p.X,-2,p.Z));
            Need(h.Found&&h.At.Y>.5f,$"actual original physical rib ray {i}/{s}: {h.At}");
            hits.Add(h);
        }
        return hits.ToArray();
    }
    async Task<Vector3[]> Paths()
    {
        var cap=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        cap.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(cap);await Frames();var points=new List<Vector3>();
        try
        {
            Vector3[] way=[Site,Spot(0,RibShadows.SafeSide(0)),Spot(1,RibShadows.SafeSide(1)),
                Spot(2,RibShadows.SafeSide(2)),new(38,0,-73)];
            for(int i=0;i<way.Length-1;i++)
            {
                cap.Position=way[i]+Vector3.Up*.11f;cap.ResetPhysicsInterpolation();
                using var hit=cap.MoveAndCollide(way[i+1]-way[i]);
                Need(hit==null&&cap.Position.DistanceTo(way[i+1]+Vector3.Up*.11f)<.01f,
                    $"actual original shadow approach lane {i}: {cap.Position}");
                points.Add(cap.Position);
            }
            return points.ToArray();
        }
        finally{cap.QueueFree();await Frames();}
    }
    public override async void _Ready()
    {
        bool prior=LeviathanFossilArt.Enabled;WorldArt? current=null;
        try
        {
            Need(prior==OS.GetCmdlineUserArgs().Contains("leviathan-fossil"),"literal opt-in default legacy");
            Need(RealmVisits.For(2)[1].Point==Site&&RealmVisits.For(2)[1].Scene.Contains("shortest rib")&&
                DuneMelody.Note(1)==2,"actual existing high-note story, unchanged");
            LeviathanFossilArt.Enabled=false;
            var old=new WorldArt();current=old;AddChild(old);old.Build(2);old.Stream(Site,Vector3.Zero);await Frames(6);
            var original=Ribs(old,false);RibPhysical(old);
            var shapes=Shapes(old);int parts=Parts(old),direct=Direct(old),lights=Lights(old);
            Need(Block(old).GetNodeOrNull<Node3D>("LeviathanFossilResonators")==null,"actual old closed fracture and sphere spine branch");
            var rays=Rays();var paths=await Paths();await Retire(old);current=null;
            LeviathanFossilArt.Enabled=true;
            var w=new WorldArt();current=w;AddChild(w);w.Build(2);LeviathanFossilArt.Enabled=false;
            w.Stream(Site,Vector3.Zero);await Frames(6);
            var opened=Ribs(w,true);RibPhysical(w);var art=Fossil(w,original);
            Need(SameOpenExterior(original,opened)&&shapes.SequenceEqual(Shapes(w))&&parts-Parts(w)==20&&Direct(w)==direct+1&&
                lights==Lights(w),$"actual exact original exterior/90 physical and 20 old contributions ->1 fossil surface: {parts-Parts(w)}");
            Need(rays.Zip(Rays()).All(p=>p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f)&&
                paths.Zip(await Paths()).All(p=>p.First.DistanceTo(p.Second)<.003f),
                "actual 21 physical rays and 4 native story/scout paths unchanged");
            var mesh=art.Mesh;w.Stream(new(640,0,640),Vector3.Zero);await Frames(6);
            Need(!GodotObject.IsInstanceValid(art),"actual fossil block retired");
            w.Stream(Site,Vector3.Zero);await Frames(6);
            Need(Fossil(w,original).Mesh==mesh&&SameOpenExterior(original,Ribs(w,true))&&shapes.SequenceEqual(Shapes(w)),
                "actual cached fossil and exact outer geometry/physics after revisiting");
            await Retire(w);current=null;
            GD.Print("PASS LEVIATHAN FOSSIL exact 2556 outer vertices/normals and only14 flat cap tris removed, 90 existing solid rib cylinders, 2046 new tris one surface, 21 rays/4 capsule paths, 20 old parts replaced, stream. Actual story passage/melody separately exercised.");
            GetTree().Quit();
        }
        catch(Exception ex){if(GodotObject.IsInstanceValid(current))await Retire(current!);GD.PushError(ex.ToString());GetTree().Quit(1);}
        finally{LeviathanFossilArt.Enabled=prior;}
    }
}
