using Godot;
namespace Adventure;

public partial class DyeWharfArtCheck:Node3D
{
    static readonly Vector3 Origin=new(35,0,-221), Objective=new(35,0,-229);
    static void Need(bool pass,string why){if(!pass)throw new Exception("Dye Wharf art: "+why);}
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
    static StaticBody3D Block(WorldArt w)=>w.GetNode<StaticBody3D>("Block_0_-2");
    static string Shape(Shape3D? s)=>s switch
    {
        BoxShape3D box=>"box:"+box.Size,CylinderShape3D cy=>"cylinder:"+cy.Radius+":"+cy.Height,
        ConvexPolygonShape3D v=>"convex:"+string.Join(";",v.Points),ConcavePolygonShape3D cc=>"tri:"+string.Join(";",cc.GetFaces()),
        SphereShape3D a=>"sphere:"+a.Radius,_=>s?.GetClass().ToString()??"null"
    };
    static (Transform3D,string,bool)[] Shapes(StaticBody3D b)=>b.GetChildren().OfType<CollisionShape3D>()
        .Select(c=>(c.Transform,Shape(c.Shape),c.Disabled)).ToArray();
    static int Parts(StaticBody3D b)=>b.GetChildren().OfType<MultiMeshInstance3D>().Sum(m=>m.Multimesh.InstanceCount);
    static int Meshes(StaticBody3D b)=>b.GetChildren().OfType<MeshInstance3D>().Count();
    readonly record struct Hit(bool Found,Vector3 At,Vector3 Normal);
    Hit Ray(Vector3 a,Vector3 b)
    {
        using var q=PhysicsRayQueryParameters3D.Create(a,b,1);
        using var r=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return r.Count==0?default:new(true,r["position"].AsVector3(),r["normal"].AsVector3());
    }
    Hit[] Rays()
    {
        var hits=new List<Hit>();
        for(int s=-1;s<=1;s+=2)
        {
            for(int i=0;i<2;i++)
            {
                var p=Origin+new Vector3(s*(6.12f+i*12.45f),10,-8.65f);
                var hit=Ray(p,p+Vector3.Down*12);
                Need(hit.Found&&Mathf.Abs(hit.At.Y-7.78f)<.03f,"actual original rack support top");hits.Add(hit);
            }
            for(int i=0;i<4;i++)
            {
                var p=Origin+new Vector3(s*(7.46f+i*2.84f),4,-4.13f);
                var hit=Ray(p,p+Vector3.Down*6);
                Need(hit.Found&&Mathf.Abs(hit.At.Y-1.42f)<.03f,"actual original solid vat top");hits.Add(hit);
            }
        }
        foreach(var p in new[]{Objective,Origin,Origin+new Vector3(0,0,8),Objective+Vector3.Right*4}){
            var hit=Ray(p+Vector3.Up*10,p+Vector3.Down*2);
            Need(hit.Found&&Mathf.Abs(hit.At.Y)<.03f,"actual open story lane under original painted cloth");hits.Add(hit);
        }
        return hits.ToArray();
    }
    async Task<Vector3[]> Routes()
    {
        var cap=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        cap.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(cap);await Frames();var ends=new List<Vector3>();
        try
        {
            void Move(Vector3 p,Vector3 d,bool block)
            {
                cap.Position=p+Vector3.Up*.11f;cap.ResetPhysicsInterpolation();
                using var hit=cap.MoveAndCollide(d);
                Need((hit!=null)==block&&(block||cap.Position.DistanceTo(p+Vector3.Up*.11f+d)<.01f),
                    $"actual old story/collider route {p} {d} ->{cap.Position}, blocked={hit!=null}");
                ends.Add(cap.Position);
            }
            Move(Origin+Vector3.Back*8,Vector3.Forward*16,false); // approach real E proof anchor
            foreach(int s in new[]{-1,1})
            {
                Move(Objective,Vector3.Right*s*4.5f,false);
                Move(Origin+new Vector3(s*4.8f,0,-8.65f),Vector3.Right*s*3,true); // actual support
                Move(Origin+new Vector3(s*5.1f,0,-4.13f),Vector3.Right*s*4,true); // actual vat
            }
            return ends.ToArray();
        }
        finally{cap.QueueFree();await Frames();}
    }
    static (MultiMesh Cloth,ShaderMaterial Finish) Cloth(WorldArt w,bool candidate)
    {
        var n=Block(w).GetChildren().OfType<MultiMeshInstance3D>().Single(n=>
            n.Multimesh.Mesh is PlaneMesh p&&p.Material is ShaderMaterial sh&&sh.Shader.Code.Contains("float fold=UV.x*14."));
        var mm=n.Multimesh;var plane=(PlaneMesh)mm.Mesh;var finish=(ShaderMaterial)plane.Material!;
        Need(mm.InstanceCount==15&&mm.UseColors&&!mm.UseCustomData&&mm.TransformFormat==MultiMesh.TransformFormatEnum.Transform3D&&
            plane.Size==Vector2.One&&plane.SubdivideWidth==5&&plane.SubdivideDepth==11&&Mathf.Abs(n.ExtraCullMargin-1.5f)<.0001f&&
            finish.GetShaderParameter("rukongai_watch_weave").AsBool()==candidate&&
            finish.Shader.Code.Contains("VERTEX.z+=hem*(.44+.4*wave+.11*sin(VERTEX.x*6.+TIME*1.6));")&&
            finish.Shader.Code.Contains("vec3 cloth=mix(COLOR.rgb,thread,.19*pattern+.72*piping);")&&
            finish.Shader.Code.Contains("min(abs(meters.x-.45),abs(meters.x+.45))")&&
            finish.Shader.Code.Contains("UV.y*bolt_height"),"actual original 15 cloth batch/geometry/wind and opt-in-only material");
        return(mm,finish);
    }
    static MeshInstance3D Model(WorldArt w)
    {
        var n=Block(w).GetNode<MeshInstance3D>("RukongaiWatchWeaveYard");
        Need(n.Mesh is ArrayMesh m&&m.GetSurfaceCount()==1&&n.Position==Origin&&
            n.MaterialOverride is StandardMaterial3D mat&&mat.VertexColorUseAsAlbedo,"actual one original authored yard surface");
        using var ar=n.Mesh.SurfaceGetArrays(0);
        var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var t=ar[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        var norm=ar[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var colors=ar[(int)Mesh.ArrayType.Color].AsColorArray();
        Need(v.Length==3304*3&&v.Length==t.Length&&v.Length==norm.Length&&v.Length==colors.Length&&colors.Distinct().Count()>12,
            $"actual bounded 3304 triangle sculpture; got {v.Length/3}");
        for(int i=0;i<v.Length;i+=3)Need((v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(norm[i])<-.98f,
            "actual outward dimensional face winding");
        var rack=v.Where((_,i)=>t[i].X==0).ToArray();
        Need(rack.Min(p=>p.X)==-20.22f&&rack.Max(p=>p.X)==20.22f&&rack.Min(p=>p.Y)==7.345f&&rack.Max(p=>p.Y)==7.785f,
            "actual 40m contiguous timber crossbeam within exact old silhouette height/span");
        Need(t.Where(q=>q.X==1).Select(q=>q.Y).Distinct().Count()==4,"actual attached four rack joinery groups");
        int id=0;
        for(int s=-1;s<=1;s+=2)for(int row=0;row<4;row++,id++)
        {
            Vector3 c=new(s*(7.46f+2.84f*row),0,-4.13f);
            var outer=v.Where((_,i)=>t[i].X==2&&t[i].Y==id).ToArray();
            var lip=v.Where((_,i)=>t[i].X==3&&t[i].Y==id).ToArray();
            var liquid=v.Where((_,i)=>t[i].X==4&&t[i].Y==id).ToArray();
            float Rad(Vector3 p)=>new Vector2(p.X-c.X,p.Z-c.Z).Length();
            Need(outer.Length==304*3&&lip.Length==64*3&&liquid.Length==16*3&&
                outer.All(p=>Rad(p)<=1.161f)&&lip.Max(p=>p.Y)==1.43f&&lip.Min(p=>p.Y)==1.31f&&
                lip.Any(p=>Rad(p)<.99f)&&lip.Any(p=>Rad(p)>1.13f)&&
                liquid.All(p=>p.Y==1.31f&&Rad(p)<.981f)&&liquid.Any(p=>Rad(p)<.001f),
                "actual distinct eight dimensional hollow-rim vats and lower solid-colored dye surface in old physical envelope");
        }
        return n;
    }
    static void SourceProxy()
    {
        // Independent source math sanity only. Native Dummy is not a shader
        // rasterizer. Actual GPU close/medium views must verify the triplets.
        static float Smooth(float a,float b,float x){float t=Math.Clamp((x-a)/(b-a),0,1);return t*t*(3-2*t);}
        static float Diamond(float x,float y)
        {
            float dy=MathF.Abs(((y/.95f+.5f)-MathF.Floor(y/.95f+.5f)-.5f)*.95f);
            float dx=MathF.Min(MathF.Abs(x),MathF.Min(MathF.Abs(x-.45f),MathF.Abs(x+.45f)));
            return 1-Smooth(.175f,.191f,dx+dy);
        }
        foreach(float h in new[]{2.96f,4.17f,5.38f})
        {
            int rows=(int)(h/.95f);
            for(int r=1;r<rows;r++)
            {
                float y=r*.95f;
                Need(Diamond(-.45f,y)>.99f&&Diamond(0,y)>.99f&&Diamond(.45f,y)>.99f&&
                    Diamond(-.225f,y)<.01f&&Diamond(.225f,y)<.01f&&Diamond(0,y+.3f)<.01f,
                    "source-only three separate diamond regions, at common real-world scale");
            }
        }
    }
    public override async void _Ready()
    {
        bool prior=DyeWharfArt.Enabled;
        WorldArt? current=null;
        try
        {
            Need(prior==OS.GetCmdlineUserArgs().Contains("rukongai-watch-weave"),"literal opt-in; legacy default");
            SourceProxy();
            DyeWharfArt.Enabled=false;
            var old=new WorldArt();current=old;AddChild(old);old.Build(1);old.Stream(Objective,Vector3.Zero);await Frames(6);
            var b=Block(old);var physical=Shapes(b);int parts=Parts(b),meshes=Meshes(b);Cloth(old,false);
            Need(b.GetNodeOrNull<Node3D>("RukongaiWatchWeaveYard")==null,"old literal timber/vat branch");
            var rays=Rays();var routes=await Routes();await Retire(old);current=null;
            DyeWharfArt.Enabled=true;
            var w=new WorldArt();current=w;AddChild(w);w.Build(1);
            DyeWharfArt.Enabled=false; // capture at Build, not at later stream
            w.Stream(Objective,Vector3.Zero);await Frames(6);
            b=Block(w);var cloth=Cloth(w,true);var model=Model(w);
            Need(physical.SequenceEqual(Shapes(b))&&parts-Parts(b)==50&&Meshes(b)==meshes+1,
                $"actual exact all collider shapes/order and 50 old pieces replaced by one mesh; parts delta {parts-Parts(b)}");
            Need(rays.Zip(Rays()).All(p=>p.First.Found==p.Second.Found&&
                p.First.At.DistanceTo(p.Second.At)<.002f&&p.First.Normal.DistanceTo(p.Second.Normal)<.002f)&&
                routes.Zip(await Routes()).All(p=>p.First.DistanceTo(p.Second)<.003f),
                "16 actual physics rays and 7 open/blocked passages unchanged");
            var mesh=model.Mesh;var shader=cloth.Finish;
            w.Stream(new(640,0,640),Vector3.Zero);await Frames(6);
            Need(!GodotObject.IsInstanceValid(model),"actual streamed yard retired");
            w.Stream(Objective,Vector3.Zero);await Frames(6);
            Need(Model(w).Mesh==mesh&&Cloth(w,true).Finish==shader&&physical.SequenceEqual(Shapes(Block(w))),
                "actual shared yard/cloth resource reused and original physical path on revisit");
            await Retire(w);current=null;
            GD.Print("PASS DYE WHARF ART actual 50 old pieces -> one 3304 tri yard, 15 old cloths/wind/source, 4 rack supports+8 vat bodies, 16 real rays/7 capsule routes, stream. Source triplet proxy not raster; run AftermathPassageCheck in both launch arms for actual quest authority.");
            GetTree().Quit();
        }
        catch(Exception ex){if(GodotObject.IsInstanceValid(current))await Retire(current!);GD.PushError(ex.ToString());GetTree().Quit(1);}
        finally{DyeWharfArt.Enabled=prior;}
    }
}
