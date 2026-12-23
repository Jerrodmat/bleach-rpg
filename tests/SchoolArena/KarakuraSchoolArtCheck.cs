using Godot;
namespace Adventure;

public partial class KarakuraSchoolArtCheck:Node3D
{
    // Implemented only in the separate disposable QA overlay. Dummy cannot
    // reliably read per-instance setter uploads; no false GPU readback.
    static partial void SchoolQaArm(WorldArt world,ref bool installed);
    static partial void SchoolQaRead(WorldArt world,MultiMesh batch,ref bool found,ref Transform3D[] poses,ref Color[] tints);
    static readonly Vector3 Center=new(-159,0,-149.5f);
    static void Need(bool pass,string why){if(!pass)throw new Exception(why);}
    async Task Frames(int n=5){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    async Task Retire(WorldArt owner)
    {
        foreach(var p in owner.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>())
        {p.Stop();p.Stream=null;}
        foreach(var p in owner.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>())
        {p.Stop();p.Stream=null;}
        ulong began=Time.GetTicksMsec();int n=0;
        do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);n++;}
        while(n<4||Time.GetTicksMsec()-began<250);
        owner.QueueFree();await Frames(6);
        Need(!GodotObject.IsInstanceValid(owner),"actual school world retired");
    }
    readonly record struct Hit(bool Found,Vector3 At,Vector3 Normal);
    Hit Ray(Vector3 from,Vector3 to)
    {
        using var q=PhysicsRayQueryParameters3D.Create(from,to,1);
        using var r=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return r.Count==0?default:new(true,r["position"].AsVector3(),r["normal"].AsVector3());
    }
    Hit[] Rays()=>new[]{
        Ray(new(-180.8f,20,-141),new(-180.8f,-2,-141)),Ray(new(-180.8f,20,-146),new(-180.8f,-2,-146)),
        Ray(new(-180.8f,20,-151),new(-180.8f,-2,-151)),Ray(new(-180.8f,20,-156.8f),new(-180.8f,-2,-156.8f)),
        Ray(new(-150,20,-142),new(-150,-2,-142)),Ray(new(-159,1.2f,-137),new(-159,1.2f,-145)),
        Ray(new(-170,6,-137),new(-170,6,-145)),Ray(new(-159,1.2f,-162),new(-159,1.2f,-150)),
        Ray(new(-159,16,-135),new(-159,16,-163)),Ray(new(-170,1.2f,-133),new(-148,1.2f,-133))};
    async Task<Vector3[]> Routes()
    {
        var cap=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        cap.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(cap);await Frames();var ends=new List<Vector3>();
        void Move(Vector3 p,Vector3 d,bool blocked,string label)
        {
            cap.GlobalPosition=p;cap.ResetPhysicsInterpolation();using var c=cap.MoveAndCollide(d);
            Need((c!=null)==blocked&&(blocked||cap.GlobalPosition.DistanceTo(p+d)<.008f),$"old actual school {label}: {cap.GlobalPosition}");
            ends.Add(cap.GlobalPosition);
        }
        Move(new(-176,13.12f,-150),Vector3.Right*26,false,"roof lane");
        Move(new(-150,13.12f,-150),Vector3.Back*8,false,"roof to school chime");
        Move(new(-150,20,-142),Vector3.Down*10,true,"old roof landing");
        Move(new(-159,.12f,-137),Vector3.Forward*8,true,"closed front entrance");
        Move(new(-170,.12f,-133),Vector3.Right*22,false,"existing open front road");
        Move(new(-159,1.2f,-162),Vector3.Back*8,true,"closed rear body");
        Move(new(-180.8f,18,-146),Vector3.Down*20,true,"actual west staircase landing");
        cap.QueueFree();await Frames();return ends.ToArray();
    }
    static string Shape(Shape3D? s)=>s switch
    {
        BoxShape3D box=>"box:"+box.Size,CylinderShape3D cy=>"cylinder:"+cy.Radius+":"+cy.Height,
        ConvexPolygonShape3D cv=>"convex:"+string.Join(";",cv.Points),ConcavePolygonShape3D cc=>"tri:"+string.Join(";",cc.GetFaces()),
        SphereShape3D a=>"sphere:"+a.Radius,_=>s?.GetClass().ToString()??"null"
    };
    static (Transform3D,string,bool)[] Shapes(StaticBody3D b)=>b.GetChildren().OfType<CollisionShape3D>()
        .Select(c=>(c.Transform,Shape(c.Shape),c.Disabled)).ToArray();
    static StaticBody3D School(WorldArt w)=>w.GetNode<StaticBody3D>("Block_-1_-1");
    static int Parts(StaticBody3D b)=>b.GetChildren().OfType<MultiMeshInstance3D>().Sum(m=>m.Multimesh.InstanceCount);
    static (string Name,float[] Buffer)[] Trees(StaticBody3D b)=>b.GetChildren().OfType<MultiMeshInstance3D>()
        .Where(n=>n.Name.ToString() is "KarakuraTreeBark" or "KarakuraTreeCanopy")
        .Select(n=>(n.Name.ToString(),n.Multimesh.Buffer)).ToArray();
    static bool SameTrees((string Name,float[] Buffer)[] a,(string Name,float[] Buffer)[] b)=>
        a.Length==b.Length&&a.Zip(b).All(p=>p.First.Name==p.Second.Name&&p.First.Buffer.SequenceEqual(p.Second.Buffer));
    static (Transform3D[] Pose,Color[] Tint,string[] Code,int Panes) Glass(WorldArt w)
    {
        var transforms=new List<Transform3D>();var colors=new List<Color>();var shaders=new List<string>();
        var block=School(w);
        foreach(var n in block.GetChildren().OfType<MultiMeshInstance3D>())
        {
            var mm=n.Multimesh;
            if(mm.Mesh is not PrimitiveMesh p||p.Material is not ShaderMaterial s||!s.Shader.Code.Contains("varying flat float room"))continue;
            bool found=false;Transform3D[] poses=[];Color[] tints=[];
            SchoolQaRead(w,mm,ref found,ref poses,ref tints);
            Need(found&&poses.Length==mm.InstanceCount&&tints.Length==poses.Length&&mm.UseColors&&
                poses.All(p=>p.Origin.IsFinite()&&p.Basis.X.IsFinite()&&p.Basis.Y.IsFinite()&&p.Basis.Z.IsFinite()),
                "actual observed existing glazing submit data, not renderer readback");
            transforms.AddRange(poses);colors.AddRange(tints);shaders.Add(s.Shader.Code);
        }
        Need(transforms.Count>=92&&shaders.Count>0,"existing actual native glazing batch");
        int panes=0;
        foreach(int row in Enumerable.Range(0,4))
        foreach(int col in Enumerable.Range(-11,23))
        {
            var expected=new Transform3D(Basis.FromScale(new Vector3(1.55f,1.73f,17.24f)),
                Center+new Vector3(col*1.69f,1.75f+row*3.22f,0));
            var found=Enumerable.Range(0,transforms.Count).Where(i=>
            {
                var t=transforms[i];
                return t.Origin.IsEqualApprox(expected.Origin)&&t.Basis.X.IsEqualApprox(expected.Basis.X)&&
                    t.Basis.Y.IsEqualApprox(expected.Basis.Y)&&t.Basis.Z.IsEqualApprox(expected.Basis.Z);
            }).ToArray();
            Need(found.Length==1&&colors[found[0]].IsEqualApprox(new Color("7cb1be").SrgbToLinear()),
                $"actual original school pane {row}/{col} unchanged");
            panes++;
        }
        return(transforms.ToArray(),colors.ToArray(),shaders.ToArray(),panes);
    }
    static (Vector3[] V,Vector2[] Tags,Color[] Colors) Data(MeshInstance3D n,int tris)
    {
        Need(n.Mesh is ArrayMesh a&&a.GetSurfaceCount()==1,"actual authored one surface "+n.Name);
        using var d=n.Mesh.SurfaceGetArrays(0);var v=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var t=d[(int)Mesh.ArrayType.TexUV2].AsVector2Array();var c=d[(int)Mesh.ArrayType.Color].AsColorArray();
        var norm=d[(int)Mesh.ArrayType.Normal].AsVector3Array();
        Need(v.Length==tris*3&&v.Length==t.Length&&v.Length==c.Length&&v.Length==norm.Length&&c.Distinct().Count()>8&&
            norm.All(n=>Mathf.Abs(n.Length()-1)<.01f),$"actual original {n.Name} triangle budget {v.Length/3}");
        for(int i=0;i<v.Length;i+=3)Need((v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(norm[i])<-.98f,
            "actual clockwise dimensional wall surface");
        return(v,t,c);
    }
    static (MeshInstance3D Facade,MeshInstance3D Entry) Inspect(WorldArt w)
    {
        var b=School(w);var fa=b.GetNode<MeshInstance3D>("KarakuraSchoolClassroom");
        var entry=b.GetNode<MeshInstance3D>("KarakuraSchoolClockEntry");
        var f=Data(fa,7296);var e=Data(entry,1812);
        Need(fa.Position==Center&&entry.Position==Center&&fa.MaterialOverride==entry.MaterialOverride&&
            fa.MaterialOverride is ShaderMaterial wall&&wall.Shader.Code.Contains("karakura_painted_town")&&
            wall.Shader.Code.Contains("float fleck="),"existing world wall shader and two same actual mounted surfaces");
        // Front + rear window jambs and dimensional reveal around 92
        // unchanged native spanning panes. Original clock stays exact.
        Need(f.Tags.Where(t=>t.X==1).Select(t=>t.Y).Distinct().Count()==184&&
            f.Tags.Where(t=>t.X==2).Select(t=>t.Y).Distinct().Count()==184&&
            f.V.Where((p,i)=>f.Tags[i].X==1).Max(v=>Mathf.Abs(v.Z))>8.78f&&
            f.V.Where((p,i)=>f.Tags[i].X==1).Min(v=>Mathf.Abs(v.Z))<8.58f,
            "actual 184 front/back deep frame reveals around old 92 glass spans");
        var clock=e.V.Where((p,i)=>e.Tags[i].X==5).ToArray();
        Need(clock.Max(v=>v.Y)>11.71f&&clock.Min(v=>v.Y)<8.29f&&
            clock.Max(v=>v.Z)>9.18f&&clock.Min(v=>v.Z)<8.91f&&
            e.Tags.Where(t=>t.X==6).Select(t=>t.Y).Distinct().Count()==12&&
            e.Tags.Where(t=>t.X==7).Select(t=>t.Y).Distinct().Count()==3&&
            e.V.Where((p,i)=>e.Tags[i].X==7&&e.Tags[i].Y==0).Any(v=>v.DistanceTo(new(.52f,10.59f,9.22f))<.09f)&&
            e.V.Where((p,i)=>e.Tags[i].X==7&&e.Tags[i].Y==1).Any(v=>v.DistanceTo(new(-1.02f,10.4f,9.22f))<.07f)&&
            e.V.Max(v=>v.Z)<10.50f,"actual original diameter/face, fixed hands and same canopy envelope");
        return(fa,entry);
    }
    static bool SameGlass((Transform3D[] Pose,Color[] Tint,string[] Code,int Panes) a,
        (Transform3D[] Pose,Color[] Tint,string[] Code,int Panes) b)=>
        a.Panes==92&&b.Panes==92&&a.Pose.SequenceEqual(b.Pose)&&a.Tint.SequenceEqual(b.Tint)&&a.Code.SequenceEqual(b.Code);
    public override async void _Ready()
    {
        bool prior=KarakuraSchoolArt.Enabled,paint=WorldArt.PaintedTownRequested;
        try
        {
            WorldArt.PaintedTownRequested=OS.GetCmdlineUserArgs().Contains("karakura-painted-town");
            KarakuraSchoolArt.Enabled=false;
            var old=new WorldArt();bool installed=false;SchoolQaArm(old,ref installed);
            Need(installed,"disposable actual school glass submit observer required");
            AddChild(old);old.Build(0);old.Stream(Center,Vector3.Zero);await Frames(6);
            var b=School(old);var shapes=Shapes(b);var trees=Trees(b);var glass=Glass(old);
            int parts=Parts(b),meshCount=b.GetChildren().OfType<MeshInstance3D>().Count();
            Need(b.GetNodeOrNull<Node3D>("KarakuraSchoolClassroom")==null,"literal original school branch");
            var rays=Rays();var routes=await Routes();
            Need(rays.Length==10&&rays.Take(8).All(h=>h.Found)&&!rays[8].Found&&!rays[9].Found&&
                Mathf.Abs(rays[0].At.Y-13*4/19f)<.06f&&Mathf.Abs(rays[1].At.Y-13*9/19f)<.06f&&
                Mathf.Abs(rays[2].At.Y-13*14/19f)<.06f&&Mathf.Abs(rays[4].At.Y-13)<.04f,
                "actual original school stairs/roof/closed facade and clear roads/sky");
            await Retire(old);
            KarakuraSchoolArt.Enabled=true;var w=new WorldArt();installed=false;SchoolQaArm(w,ref installed);
            Need(installed,"candidate observer armed");AddChild(w);w.Build(0);w.Stream(Center,Vector3.Zero);await Frames(6);
            var model=Inspect(w);b=School(w);
            Need(shapes.SequenceEqual(Shapes(b))&&SameTrees(trees,Trees(b))&&SameGlass(glass,Glass(w))&&
                parts-Parts(b)==41&&b.GetChildren().OfType<MeshInstance3D>().Count()==meshCount+2,
                $"old exact school collider/trees/92 actual submitted glasses and only 41 old parts replaced, actual diff={parts-Parts(b)}");
            Need(rays.Zip(Rays()).All(p=>p.First.Found==p.Second.Found&&(!p.First.Found||
                p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f))&&
                routes.Zip(await Routes()).All(p=>p.First.DistanceTo(p.Second)<.003f),"actual 10 rays/7 capsule physical routes changed");
            var fa=model.Facade.Mesh;var en=model.Entry.Mesh;
            w.Stream(new(640,0,640),Vector3.Zero);await Frames(6);
            Need(!GodotObject.IsInstanceValid(model.Facade)&&!GodotObject.IsInstanceValid(model.Entry),"actual school district retirement");
            w.Stream(Center,Vector3.Zero);await Frames(6);var revived=Inspect(w);
            Need(revived.Facade.Mesh==fa&&revived.Entry.Mesh==en&&SameGlass(glass,Glass(w))&&
                shapes.SequenceEqual(Shapes(School(w)))&&SameTrees(trees,Trees(School(w))),
                "actual cached school art and original physical/glazing data survive streamed revisit");
            await Retire(w);GD.Print("PASS KARAKURA SCHOOL actual 41 old parts ->2 7296+1812 triangles, 92 exact observed original glazing submit transforms/color/shader, 184 real deep bays, fixed clock, existing roof/stair/trees, 10 rays/7 capsule routes and stream rebuild. Native CPU submissions, not Godot raster evidence.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{KarakuraSchoolArt.Enabled=prior;WorldArt.PaintedTownRequested=paint;}
    }
}
