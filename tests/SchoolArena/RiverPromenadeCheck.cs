using Godot;
using System.IO;
using System.Text.Json;
using System.Security.Cryptography;
namespace Adventure;

public partial class RiverPromenadeCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/river-promenade-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated River Promenade QA profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();Callable.From(()=>{_=CheckRiverPromenade();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckRiverPromenade()
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("River promenade: "+why);}
        bool prior=RiverPromenadeArt.Enabled;
        var held=new HashSet<Key>();
        void KeyState(Key k,bool pressed)
        {if(pressed?!held.Add(k):!held.Remove(k))return;Input.ParseInputEvent(new InputEventKey{Keycode=k,PhysicalKeycode=k,Pressed=pressed});}
        void Stop(){foreach(var k in held.ToArray())KeyState(k,false);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Tap(Key k){KeyState(k,true);await Frames(1);KeyState(k,false);await Frames();}
        async Task Click(string text)
        {
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion()&&!n.Disabled&&n.Text.Contains(text,StringComparison.Ordinal));
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames(6);
        }
        static float[] V(Vector3 p)=>[p.X,p.Y,p.Z];
        static float[] C(Color p)=>[p.R,p.G,p.B,p.A];
        static object Pose(Transform3D p)=>new{origin=V(p.Origin),basis=new[]{V(p.Basis.X),V(p.Basis.Y),V(p.Basis.Z)}};
        StaticBody3D Block(int z)=>world.GetNode<StaticBody3D>($"Block_2_{z}");
        static object Shape(Shape3D s)=>s switch{
            BoxShape3D b=>new{type="box",size=V(b.Size)},SphereShape3D b=>new{type="sphere",radius=b.Radius},
            CylinderShape3D b=>new{type="cylinder",radius=b.Radius,height=b.Height},
            CapsuleShape3D b=>new{type="capsule",radius=b.Radius,height=b.Height},
            ConvexPolygonShape3D b=>new{type="convex",points=b.Points.Select(V).ToArray()},
            ConcavePolygonShape3D b=>new{type="concave",triangles=b.GetFaces().Select(V).ToArray()},
            _=>throw new InvalidOperationException("uncaptured original shape "+s.GetClass())
        };
        object[] Shapes(StaticBody3D owner)=>owner.GetChildren().OfType<CollisionShape3D>().Select(s=>
            (object)new{pose=Pose(s.Transform),shape=Shape(s.Shape!),enabled=!s.Disabled}).ToArray();
        int Instances(StaticBody3D b)=>b.GetChildren().OfType<MultiMeshInstance3D>().Sum(m=>m.Multimesh!.InstanceCount);
        MeshInstance3D Art(StaticBody3D b,string name)=>b.GetNode<MeshInstance3D>(name);
        (bool Hit,Vector3 Point,Vector3 Normal,string Owner) Ray(Vector3 a,Vector3 b)
        {
            using var q=PhysicsRayQueryParameters3D.Create(a,b,1,[body.GetRid()]);
            using var h=GetWorld3D().DirectSpaceState.IntersectRay(q);
            if(h.Count==0)return default;
            var o=h["collider"].AsGodotObject() as CollisionObject3D??throw new InvalidOperationException("native ray body");
            return(true,h["position"].AsVector3(),h["normal"].AsVector3(),o.Name.ToString());
        }
        async Task Stage(Vector3 at,string why)
        {
            Need(!Flying&&!AirWalking&&courseGate==null,"staging only for unrelated initial navigation");
            Stop();Close();ResetFlow();ResetTraversal();ResetReiatsu();
            world.Stream(at,Vector3.Zero);body.Position=at+Vector3.Up*.22f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            await Frames(12);Need(body.IsOnFloor()&&Mathf.Abs(body.Position.Y-at.Y)<.09f,"actual original grounded start "+why);
        }
        float BankY(float x)=>RiverPromenadeArt.BankHeight(Mathf.Abs(x-256));
        Vector3 Low(int sign,float z)=>new(256+sign*19.33f,RiverPromenadeArt.BankHeight(19.33f),z);
        float NativeBankFloor(Vector3 p)
        {
            // Actual old floor from immediately above the expected slope,
            // below the real bridge at the low passage. No ignored collider.
            var h=Ray(p+Vector3.Up*.14f,p-Vector3.Up*.35f);
            Need(h.Hit&&Mathf.Abs(h.Point.Y-p.Y)<.035f&&h.Owner=="Architecture","actual existing bank floor "+p+" -> "+h.Point);
            return h.Point.Y;
        }
        object[] PhysicalSurvey()
        {
            var results=new List<object>();
            using var capsule=new CapsuleShape3D{Radius=.34f,Height=1.86f};
            using var q=new PhysicsShapeQueryParameters3D{Shape=capsule,CollisionMask=1,CollideWithBodies=true,
                CollideWithAreas=false,Margin=.002f,Exclude=[body.GetRid()]};
            int clear=0;float minHeadroom=float.MaxValue;
            foreach(int s in new[]{-1,1})
            {
                foreach(float z in new[]{-175,-128,-64,-25,-14,0,14,25,64,128,175})
                foreach(float u in new[]{18.3f,19.33f,20.2f,22,24,25.7f})
                {
                    // Upper slope is intentionally under the bridge deck at
                    // bridge bands. Preserve physical ownership, don't probe
                    // from inside old slab. Low route is separately measured.
                    if(Mathf.Abs(z-Mathf.Round(z/128)*128)<8.1f&&u>20.2f)continue;
                    var p=new Vector3(256+s*u,RiverPromenadeArt.BankHeight(u),z);
                    float y=NativeBankFloor(p);
                    results.Add(new{role="bank",point=V(p),y});
                }
                for(float z=-16;z<=16;z+=.5f)
                {
                    var p=Low(s,z);float y=NativeBankFloor(p);
                    q.Transform=new(Basis.Identity,new Vector3(p.X,y+.93f+.055f,p.Z));
                    var hits=GetWorld3D().DirectSpaceState.IntersectShape(q,8);
                    Need(hits.Count==0,"actual complete old capsule low-route clearance "+p);
                    clear++;
                    var h=Ray(new(p.X,y+1.87f,p.Z),new(p.X,2,p.Z));
                    if(Mathf.Abs(z)<7.5f)
                    {
                        Need(h.Hit&&Mathf.Abs(h.Point.Y-(-.62f))<.06f&&h.Point.Y-y>2.15f,
                            "actual original bridge underside and traversable human capsule");
                        minHeadroom=Mathf.Min(minHeadroom,h.Point.Y-y);
                    }
                    results.Add(new{role="low route",point=V(p),y,roof=h.Hit?V(h.Point):Array.Empty<float>()});
                }
            }
            for(int s=-1;s<=1;s+=2)for(int z=-6;z<=6;z+=3)
            {
                var h=Ray(new(256+s*17,3,z),new(256+s*17,-3,z));
                Need(h.Hit&&Mathf.Abs(h.Point.Y)<.035f,"actual unchanged old bridge deck ray");
                results.Add(new{role="bridge deck",point=V(h.Point),normal=V(h.Normal)});
            }
            Need(clear==130&&minHeadroom>2.15f,"actual dense physical low route evidence");
            GD.Print($"RIVER PROMENADE native {results.Count} original floor/deck rays, {clear} full capsule clearance probes, actual low route minimum underdeck ceiling {minHeadroom:F3}m");
            return results.ToArray();
        }
        string Capture()
        {
            var core=world.GetNode<StaticBody3D>("Architecture");
            var cells=new List<object>();
            foreach(int z in new[]{-1,0,1})
            {
                var b=Block(z);var current=Art(b,"Current");var plane=current.Mesh as PlaneMesh??
                    throw new InvalidOperationException("original current plane");
                var water=plane.Material as ShaderMaterial??throw new InvalidOperationException("original water shader");
                Need(current.Position==new Vector3(256,-2.98f,z*128)&&plane.Size==new Vector2(38,128),"actual unchanged current geometry");
                cells.Add(new{cell=z,shapes=Shapes(b),water=V(current.Position),plane=new[]{plane.Size.X,plane.Size.Y},code=water.Shader.Code});
            }
            return JsonSerializer.Serialize(new{core=Shapes(core),cells});
        }
        object ReadMesh(MeshInstance3D node,string role,Vector3 center)
        {
            Need(node.Mesh is ArrayMesh&&node.Mesh.GetSurfaceCount()==1&&node.Position==center&&
                node.MaterialOverride is StandardMaterial3D{VertexColorIsSrgb:true,VertexColorUseAsAlbedo:true},
                "actual two shared native original art surfaces");
            using var a=node.Mesh.SurfaceGetArrays(0);
            var v=a[(int)Mesh.ArrayType.Vertex].AsVector3Array();var n=a[(int)Mesh.ArrayType.Normal].AsVector3Array();
            var c=a[(int)Mesh.ArrayType.Color].AsColorArray();
            Need(v.Length%3==0&&v.Length==n.Length&&v.Length==c.Length&&v.All(p=>p.IsFinite())&&n.All(p=>p.IsFinite()),
                "actual native finite triangular color surface");
            Need(v.All(p=>Mathf.Abs(p.Z)<=64.001f), "actual cached cell does not cross old block edge");
            if(role=="stone")
            {
                Need(v.Length/3 is >4500 and <7200&&v.All(p=>Mathf.Abs(p.X)>=18-.001f&&Mathf.Abs(p.X)<=32+.001f),
                    "native bounded stone art budget and old slope/sidewalk extent");
                foreach(var p in v)
                {
                    float u=Mathf.Abs(p.X);
                    float y=u<=26.001f?RiverPromenadeArt.BankHeight(Mathf.Min(26,u)):0;
                    Need(Mathf.Abs(p.Y-y)<.045f,"art exactly conformal to old floor "+p);
                }
            }
            else Need(v.Length/3 is >300 and <600&&v.All(p=>Mathf.Abs(p.X)<18.81f&&Mathf.Abs(p.X)>17.98f),
                "native riparian reed art outside physical low walking lane");
            return new{role,name=node.Name.ToString(),position=V(node.Position),vertices=v.Select(V).ToArray(),
                normals=n.Select(V).ToArray(),colors=c.Select(C).ToArray()};
        }
        async Task Walk(Vector3 target,float close=.36f,int maxFrames=1400)
        {
            int frames=0;float dist=0;
            for(;frames<maxFrames&&Flat(target-body.Position).Length()>close;frames++)
            {
                var p=body.Position;yaw=Facing(Flat(target-p));KeyState(Key.W,true);await Frames(1);
                dist+=body.Position.DistanceTo(p);
                Need(body.IsOnFloor()&&!Flying&&!AirWalking,"actual continuous native grounded W route: "+body.Position+" toward "+target);
            }
            Stop();await Frames(8);
            Need(Flat(target-body.Position).Length()<close+.46f&&body.IsOnFloor()&&
                Mathf.Abs(body.Position.Y-target.Y)<.20f,"actual W route reached "+target+" at "+body.Position);
            GD.Print($"RIVER PROMENADE actual W {dist:F2}m, frames={frames}, arrived {body.Position}");
        }
        async Task BankRoute(int side)
        {
            float x=256+side*30;
            await Stage(new(x,0,-25),"existing upper sidewalk");
            await Walk(new(256+side*26,0,-25));
            await Walk(Low(side,-14),.20f);
            Need(body.Position.Y<-2.65f,"actual descent below upper road");
            await Walk(Low(side,14),.20f);
            Need(body.Position.Y<-2.65f&&body.IsOnFloor(),"actual 28m underbridge low traversal");
            await Walk(new(256+side*26,0,25),.24f);
            await Walk(new(x,0,25),.25f);
            Need(Mathf.Abs(body.Position.Y)<.05f,"actual regained original upper sidewalk");
        }
        async Task ExistingMapAndCourse()
        {
            // Real existing N and Z controls, no newly invented pin/credit.
            await Tap(Key.Z);Need(panel?.Name=="KarakuraMap","actual Z map");
            await Click("River bridge");Need(townPin?.Name=="River bridge"&&townPin?.Point==RiverLookout,"actual original pin");
            int movement=j.MovementScore,best=j.BestCircuitMs;
            await Tap(Key.N);Need(panel is MovementMenu,"actual N movement menu");
            await Click("Start course");Need(courseGate!=null&&checkpoint==0&&courseGate.Position==Course[0]&&
                townPin?.Point==RiverLookout,"actual original course and separate river pin");
            await Tap(Key.Backspace);
            Need(courseGate==null&&j.MovementScore==movement&&j.BestCircuitMs==best&&townPin?.Point==RiverLookout,
                "actual course cancel keeps old pin and rewards");
            // End of east bank route: walk the existing upper sidewalk and
            // real bridge deck, then enter the existing lookout radius.
            await Walk(new(286,0,0),.3f);await Walk(new(256,0,0),.4f);await Walk(RiverLookout,.45f);
            Need(townPin==null&&Near(RiverLookout),"actual original pin arrives via native bridge deck");
        }
        string stage="initialize";var output=new List<object>();
        try
        {
            string seed=ProjectSettings.GlobalizePath("user://river-promenade-legacy.json");
            File.WriteAllText(seed,"""{"Route":1,"Realm":0,"Awakened":true,"Level":12,"Training":3,"OriginStep":3,"Pages":2,"Coins":50,"Xp":37,"Examined":[false,false,false],"MovementXp":20}""");
            var look=Wardrobe.Starter(1);look.Name="River promenade QA";
            string? oldCapture=null;int[]? oldParts=null,oldMeshes=null;string? oldRays=null;
            foreach(bool enabled in new[]{false,true})
            {
                stage=enabled?"enabled capture and traversal":"original capture and traversal";
                RiverPromenadeArt.Enabled=enabled;
                var next=Journey.Load(seed);var slot=characters.Create(next,look)??throw new InvalidOperationException("isolated save");
                EnterJourney(slot,next,look);await Frames(12);Close();
                int coins=j.Coins,xp=j.Xp,chapter=j.StoryChapter,movement=j.MovementScore,best=j.BestCircuitMs;
                // Current three river cells near the real central lookout.
                await Stage(new(286,0,-25),"own native river cell");
                var orig=Capture();var cells=new[]{Block(-1),Block(0),Block(1)};
                int[] parts=cells.Select(Instances).ToArray(),meshes=cells.Select(b=>b.GetChildren().OfType<MeshInstance3D>().Count()).ToArray();
                var survey=PhysicalSurvey();string rayJson=JsonSerializer.Serialize(survey);
                if(!enabled)
                {
                    oldCapture=orig;oldParts=parts;oldMeshes=meshes;oldRays=rayJson;
                    Need(cells.All(c=>c.FindChildren("RiverPromenade*","MeshInstance3D",true,false).Count==0),"literal off has no new art");
                }
                else Need(orig==oldCapture&&rayJson==oldRays&&oldParts!=null&&oldMeshes!=null&&
                    Enumerable.Range(0,3).All(i=>parts[i]==oldParts[i]-20&&meshes[i]==oldMeshes[i]+2),
                    "exact original bank/bridge/old source physics/water + 20 nonphysical old primitives replaced per cell");
                object[] geometry=[];
                ArrayMesh? stone=null,reeds=null;MeshInstance3D? oldNode=null;
                if(enabled)
                {
                    var central=Block(0);oldNode=Art(central,"RiverPromenadeStone");
                    stone=(ArrayMesh)oldNode.Mesh!;reeds=(ArrayMesh)Art(central,"RiverPromenadeReeds").Mesh!;
                    Need(cells.All(b=>Art(b,"RiverPromenadeStone").Mesh==stone&&Art(b,"RiverPromenadeReeds").Mesh==reeds),
                        "actual all three cells share two cached mesh resources");
                    geometry=[ReadMesh(oldNode,"stone",new(256,0,0)),ReadMesh(Art(central,"RiverPromenadeReeds"),"reeds",new(256,0,0))];
                }
                output.Add(new{enabled,oldCapture=Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(orig))),
                    parts,meshes,survey,geometry});
                // Actual west/east original low routes, both old and new.
                await BankRoute(-1);await BankRoute(1);
                await ExistingMapAndCourse();
                Need(j.Coins==coins&&j.Xp==xp&&j.StoryChapter==chapter&&j.MovementScore==movement&&j.BestCircuitMs==best,
                    "no new reward, story or movement progress from visual skin/ordinary travel");
                if(enabled)
                {
                    await Stage(new(-896,0,896),"actual streamed departure");await Frames(6);
                    Need(!GodotObject.IsInstanceValid(oldNode),"original streamed art owner retired");
                    await Stage(new(286,0,-25),"actual streamed return");await Frames(6);
                    Need(Art(Block(0),"RiverPromenadeStone").Mesh==stone&&Art(Block(0),"RiverPromenadeReeds").Mesh==reeds&&Capture()==orig,
                        "actual cached source meshes rebuilt without changed old collision");
                    Need(JsonSerializer.Serialize(PhysicalSurvey())==rayJson,"actual native rays and old physical seam parity after stream");
                }
            }
            File.WriteAllText(ProjectSettings.GlobalizePath("user://river-promenade-native.json"),JsonSerializer.Serialize(output));
            GD.Print("WORLD47 RIVER PROMENADE PASS actual old/new physical low paths, both banks, dense original ray+capsule clearance, old river bridge pin/course, cached native art and stream owner; no GPU claim.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError("WORLD47 RIVER PROMENADE FAILED "+stage+": "+e);GetTree().Quit(1);}
        finally{Stop();RiverPromenadeArt.Enabled=prior;}
    }
}
