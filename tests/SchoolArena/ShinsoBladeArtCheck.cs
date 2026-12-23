using Godot;
using System.IO;
namespace Adventure;

public partial class ShinsoBladeArtCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/shinso-blade-art-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated headless ShinsoBladeArt profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckShinsoBladeArt();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckShinsoBladeArt()
    {
        bool prior=ShinsoBladeArt.Enabled;
        static void Need(bool ok,string why){if(!ok)throw new Exception(why);}
        async Task Frames(int n=2){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        async Task Wait(float sec)=>await ToSignal(GetTree().CreateTimer(sec),SceneTreeTimer.SignalName.Timeout);
        static MeshInstance3D[] Fx(Node3D p)=>p.GetChildren().OfType<MeshInstance3D>().ToArray();
        static ShaderMaterial Mat(MeshInstance3D m)=>(ShaderMaterial)m.MaterialOverride;
        // AddChild's default fast naming assigns @MeshInstance3D@... to
        // duplicate sibling names. Inspect the real authored shader rather
        // than assuming a readable scene name survives overlapping casts.
        static bool IsSteel(MeshInstance3D m)=>m.MaterialOverride is ShaderMaterial material&&
            material.Shader is {} shader&&shader.Code.Contains("p.z*=stroke.x",StringComparison.Ordinal)&&
            shader.Code.Contains("uniform vec3 steel_axis",StringComparison.Ordinal);
        static Vector3 V(ShaderMaterial m,string key)=>m.GetShaderParameter(key).AsVector3();
        static Vector4 Stroke(ShaderMaterial m)=>m.GetShaderParameter("stroke").AsVector4();
        static float Phase(ShaderMaterial m)=>m.GetShaderParameter("phase").AsSingle();
        static bool Near(Vector4 a,Vector4 b)=>Mathf.Abs(a.X-b.X)+Mathf.Abs(a.Y-b.Y)+
            Mathf.Abs(a.Z-b.Z)+Mathf.Abs(a.W-b.W)<.0001f;
        static void SameAccent(MeshInstance3D old,MeshInstance3D fresh)
        {
            Need(old.Transform.IsEqualApprox(fresh.Transform)&&old.ExtraCullMargin==fresh.ExtraCullMargin&&
                old.CastShadow==fresh.CastShadow&&Mat(old).Shader.Code==Mat(fresh).Shader.Code,"old accent changed node/shader");
            using var a=old.Mesh!.SurfaceGetArrays(0);using var b=fresh.Mesh!.SurfaceGetArrays(0);
            Need(a[(int)Mesh.ArrayType.Vertex].AsVector3Array().SequenceEqual(b[(int)Mesh.ArrayType.Vertex].AsVector3Array())&&
                a[(int)Mesh.ArrayType.Color].AsColorArray().SequenceEqual(b[(int)Mesh.ArrayType.Color].AsColorArray())&&
                a[(int)Mesh.ArrayType.TexUV].AsVector2Array().SequenceEqual(b[(int)Mesh.ArrayType.TexUV].AsVector2Array()),
                "actual original accent geometry differs");
        }
        static void Geometry(MeshInstance3D m,MeshInstance3D old,bool peak,bool finisher,Vector3 axis)
        {
            var mat=Mat(m);var start=V(mat,"cast_start");var oldAxis=V(mat,"cast_axis");
            Need(m.Name=="ZanShinsoContinuousSteel"&&m.Position.IsEqualApprox(old.Position)&&
                m.Mesh!.GetSurfaceCount()==1&&m.GetChildCount()==0&&m.ExtraCullMargin==old.ExtraCullMargin&&
                m.CastShadow==old.CastShadow&&V(mat,"steel_start").IsEqualApprox(start)&&
                V(mat,"steel_axis").IsEqualApprox(oldAxis)&&oldAxis.IsEqualApprox(axis)&&
                mat.Shader.Code.Contains("p.z*=stroke.x")&&mat.Shader.Code.Contains("cull_back")&&
                !mat.Shader.Code.Contains("sampler"),"one actual steel mesh, original target axis/origin, culling");
            using var d=m.Mesh.SurfaceGetArrays(0);using var a=old.Mesh!.SurfaceGetArrays(0);
            var p=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var uv=d[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var c=d[(int)Mesh.ArrayType.Color].AsColorArray();
            int oldVerts=a[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length;
            int grain=peak?(finisher?18:14):0;
            Need(p.Length==144+12*grain&&uv.Length==p.Length&&c.Length==p.Length&&p.Length<oldVerts&&
                p.All(v=>float.IsFinite(v.X+v.Y+v.Z))&& uv.Take(144).All(v=>v.Y==0)&&
                uv.Skip(144).All(v=>v.Y==1)&&c.Take(144).Distinct().Count()>=6,
                $"steel packed budget old/new {oldVerts}/{p.Length}");
            // Weld the actual repeated facet corners; every edge of the
            // metal volume must have two oppositely directed face edges.
            var edges=new Dictionary<(Vector3,Vector3),(int N,int Sum)>();
            int Compare(Vector3 x,Vector3 y)
            {int n=x.X.CompareTo(y.X);if(n!=0)return n;n=x.Y.CompareTo(y.Y);return n!=0?n:x.Z.CompareTo(y.Z);}
            void Edge(Vector3 x,Vector3 y)
            {
                int sign=Compare(x,y)<0?1:-1;var key=sign==1?(x,y):(y,x);
                edges.TryGetValue(key,out var r);edges[key]=(r.N+1,r.Sum+sign);
            }
            for(int i=0;i<144;i+=3)
            {
                Need((p[i+1]-p[i]).Cross(p[i+2]-p[i]).LengthSquared()>1e-10f,"degenerate steel face");
                Edge(p[i],p[i+1]);Edge(p[i+1],p[i+2]);Edge(p[i+2],p[i]);
            }
            var section=p.Take(144).Where(v=>Mathf.Abs(v.Z-.45f)<.0001f).Distinct().ToArray();
            Need(edges.Count==72&&edges.Values.All(e=>e.N==2&&e.Sum==0)&&section.Length==6&&
                section.Max(v=>v.X)-section.Min(v=>v.X)>(peak?.19f:.13f)&&
                section.Max(v=>v.Y)-section.Min(v=>v.Y)>(peak?.09f:.06f)&&
                p.Take(144).Where(v=>v.Z==1).All(v=>v==Vector3.Back)&&
                p.Take(144).Any(v=>v==Vector3.Back),
                "one closed continuous solid with real thickness, wound edges, pointed tip");
            Need(m.CustomAabb.HasPoint(start)&&m.CustomAabb.HasPoint(start+axis),"old blade axis outside submitted cull bounds");
            GD.Print($"SHINSO STEEL actual {oldVerts}->{p.Length} vertices, {edges.Count} welded metal edges, section depth {section.Max(v=>v.Y)-section.Min(v=>v.Y):F3}, grains {grain}");
        }
        async Task Dispatch(bool peak,bool finish,bool activation,Vector3 axis)
        {
            var old=new Node3D();var fresh=new Node3D();AddChild(old);AddChild(fresh);
            var start=new Vector3(2,0,-3);var to=activation?start:start+axis;
            ShinsoBladeArt.Enabled=false;
            SchoolSignatures.Draw(old,"Viper Reed",start,to,Vector3.Forward,Vector3.Back,0,activation,peak,finish);
            ShinsoBladeArt.Enabled=true;
            SchoolSignatures.Draw(fresh,"Viper Reed",start,to,Vector3.Forward,Vector3.Right,0,activation,peak,finish);
            var a=Fx(old);var b=Fx(fresh);
            Need(a.Length==b.Length&&a.Length==(activation?2:3),"signature/old accents draw count");
            if(activation)
            {
                // Main release ribbon is camera-facing by design; compare
                // the original release on equal camera instead.
                foreach(var m in b)m.QueueFree();await Frames();
                SchoolSignatures.Draw(fresh,"Viper Reed",start,to,Vector3.Forward,Vector3.Back,0,true,peak,finish);
                b=Fx(fresh);Need(b.Length==a.Length,"V activation duplicate");
                SameAccent(a[0],b[0]);
            }
            else Geometry(b[0],a[0],peak,finish,axis);
            for(int i=1;i<a.Length;i++)SameAccent(a[i],b[i]);
            if(!activation)
            {
                await Wait(.035f);await Frames(1);
                var mat=Mat(b[0]);float phase=Phase(mat);
                Need(phase>0&&Near(Stroke(mat),ShinsoBladeArt.Sample(phase*(peak?.69f:.49f),peak)),
                    "actual tween did not feed the exact production steel pulse");
            }
            await Wait(1.0f);await Frames();
            Need(Fx(old).Length==0&&Fx(fresh).Length==0,"old and new native tween retirement");
            old.QueueFree();fresh.QueueFree();await Frames();
        }
        try
        {
            // Own the actual Expedition fixture's preallocated native
            // nodes even if an early art-only check fails.
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            // Compare all active slots and original V with alternate angles.
            await Dispatch(false,false,false,Vector3.Forward*7);
            await Dispatch(false,true,false,Vector3.Right*7);
            await Dispatch(true,false,false,Vector3.Forward*7);
            await Dispatch(true,true,false,Vector3.Left*7);
            await Dispatch(false,false,true,Vector3.Zero);
            await Dispatch(true,false,true,Vector3.Zero);
            Need(ShinsoBladeArt.Sample(.047f,true).X>.999f&&ShinsoBladeArt.Sample(.047f,false).X<.75f&&
                ShinsoBladeArt.Sample(.071f,true).X>.999f&&ShinsoBladeArt.Sample(.114f,true).X==0&&
                ShinsoBladeArt.Sample(.153f,false).X==0&&ShinsoBladeArt.Sample(.102f,true).Z>.999f&&
                ShinsoBladeArt.Sample(.102f,false).Z==0&&ShinsoBladeArt.Sample(.255f,true).Z==0,
                "real stage timing: faster Bankai and transient Bankai-only grain");
            // One bounded resource per geometry variant, each cast its own phase.
            var room=new Node3D();AddChild(room);
            SchoolSignatures.Draw(room,"Viper Reed",Vector3.Zero,Vector3.Forward*9,Vector3.Forward,Vector3.Back,0,false,true,true);
            SchoolSignatures.Draw(room,"Viper Reed",Vector3.One,Vector3.Left*7,Vector3.Left,Vector3.Right,0,false,true,true);
            var all=Fx(room);
            var waves=all.Where(IsSteel).ToArray();
            GD.Print($"SHINSO OVERLAP all={all.Length} steel={waves.Length} actual "+
                string.Join(" | ",all.Select(m=>$"{m.Name}:mesh={m.Mesh?.GetInstanceId()} material={m.MaterialOverride?.GetInstanceId()} steel={IsSteel(m)}")));
            Need(all.Length==6&&waves.Length==2,"two actual live steel and four old pressure/contact accents");
            ulong meshId=waves[0].Mesh!.GetInstanceId(),secondMaterial=Mat(waves[1]).GetInstanceId();
            Need(waves[1].Mesh?.GetInstanceId()==meshId&&Mat(waves[0]).GetInstanceId()!=secondMaterial&&
                Mat(waves[0]).Shader.GetInstanceId()==Mat(waves[1]).Shader.GetInstanceId(),
                "overlap actual mesh/material/shader ownership");
            Mat(waves[0]).SetShaderParameter("phase",.3f);Need(Phase(Mat(waves[1]))==0,"one cast altered another's phase");
            waves[0].QueueFree();await Frames();
            Need(!GodotObject.IsInstanceValid(waves[0])&&GodotObject.IsInstanceValid(waves[1])&&
                waves[1].Mesh!.GetInstanceId()==meshId&&Mat(waves[1]).GetInstanceId()==secondMaterial,
                "retiring one cast invalidated the other's actual resources");
            await Wait(1.05f);await Frames();
            Need(!GodotObject.IsInstanceValid(waves[1])&&Fx(room).Length==0,"overlap actual tween cleanup");
            room.QueueFree();await Frames();
            Need(!GodotObject.IsInstanceValid(room),"overlap room cleanup");

            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://shinso-steel-synthetic.json");
            File.WriteAllText(file,"""
                {"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,
                "SurveyRank":2,"Remembered":7,"BellflowerRank":3,
                "BladeQuestStarted":true,"BladeProofs":7,"BladePact":true}
                """);
            void Study()
            {
                j=Journey.Load(file);j.StartTestRun();
                int i=Array.FindIndex(j.Schools,s=>s.Name=="Viper Reed");
                Need(j.ReleaseUnlocked&&j.BankaiUnlocked&&i>=0&&j.Study(i)&&j.LearnedSkill(12),"real Viper Reed access");
            }
            Study();wardrobe=Wardrobe.Starter(1);Build();await Frames(4);
            foreach(bool bankai in new[]{false,true})
            {
                (int D1,int D2,float Energy,float Cd1,float Cd2,float Recovery,float Remaining)? baseline=null;
                foreach(bool art in new[]{false,true})
                {
                    ShinsoBladeArt.Enabled=art;Study();RefreshSkills();
                    release=new();EndRegalia();ResetFlow();ResetReiatsu();
                    guard=false;ward=dodge=dash=recovery=0;time=10;life=MaxLife;energy=100;saveAt=0;
                    Array.Clear(cooldown);Array.Clear(extraCooldowns);
                    foreach(var foe in foes)
                    {foe.Recover();ClearWarning(foe);foe.ClearArt();foe.Delay=40;foe.Respawn=0;foe.Hp=0;foe.A.Root.Hide();}
                    body.Position=new(0,0,-10);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                    var origin=body.Position;
                    Vector3 aim=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}
                        .FirstOrDefault(a=>ClearTownPath(origin,origin+a*6.5f));
                    Need(aim!=Vector3.Zero,"clear native Viper Reed lane");
                    var target=foes[2];target.Hp=target.Max=100000;target.A.Pos=origin+aim*6.5f;target.A.Root.Show();
                    Need(!target.Heavyweight&&!Friendly(target)&&!Shielded(target),"actual ordinary target");
                    focus=target;yaw=Facing(aim);player.Root.Rotation=Vector3.Up*yaw;
                    release.Land(true,false,false,false);ActivateRelease();if(bankai)ActivateRelease();
                    Need(Released&&release.Bankai==bankai,"actual intended V stage");
                    await Wait(1.1f);await Frames();
                    // Expedition physics is paused in this isolated fixture;
                    // advance the real model reveal just as that loop does.
                    player.AdvanceRelease(1.1f);player.Pose(1.1f,.016f,false);
                    energy=92;recovery=0;
                    int beforeHp=target.Hp;
                    async Task<int> Cast(int id)
                    {
                        var old=Fx(worldActors).Select(m=>m.GetInstanceId()).ToHashSet();
                        int hp=target.Hp;CastTechnique(id);
                        var fresh=Fx(worldActors).Where(m=>!old.Contains(m.GetInstanceId())&&IsSteel(m)).ToArray();
                        Need(hp>target.Hp&&fresh.Length==(art?1:0),"actual technique hit and art pickup");
                        if(art)
                        {
                            var steel=fresh[0];var mat=Mat(steel);
                            var anchor=player.RegaliaFx!.ShinsoBladeAnchor;
                            Need(anchor!=null,"actual released blade anchor unavailable");
                            // First sample is taken synchronously by the real
                            // accepted cast; shader start equals physical hilt.
                            var local=worldActors.ToLocal(anchor!.GlobalPosition)-steel.Position;
                            Need(V(mat,"steel_start").DistanceTo(local)<.002f&&
                                (V(mat,"steel_start")+V(mat,"steel_axis")).DistanceTo(
                                    V(mat,"cast_start")+V(mat,"cast_axis"))<.002f,
                                $"real steel origin detached from hilt or old hit endpoint: {V(mat,"steel_start")} vs {local}");
                            var cache=steel.Mesh;
                            player.AdvanceRelease(.016f);player.Pose(1,.016f,false);
                            await Frames(1);
                            float phase=Phase(mat);
                            if(phase*(bankai?.69f:.49f)<=(bankai?.114f:.153f))
                            {
                                local=worldActors.ToLocal(anchor.GlobalPosition)-steel.Position;
                                Need(V(mat,"steel_start").DistanceTo(local)<.002f,"real live hilt follow");
                            }
                            Need(steel.Mesh==cache&&Near(Stroke(mat),ShinsoBladeArt.Sample(phase*(bankai?.69f:.49f),bankai)),
                                "actual live cast material pulse");
                        }
                        if(!art){player.AdvanceRelease(.016f);player.Pose(1,.016f,false);await Frames(1);}
                        int damage=hp-target.Hp;
                        await Wait(1.0f);await Frames();
                        Need(fresh.All(n=>!GodotObject.IsInstanceValid(n)),"actual cast cleanup");
                        return damage;
                    }
                    int d1=await Cast(11);recovery=0;player.CancelStrike();
                    int d2=await Cast(12);
                    var sample=(d1,d2,energy,extraCooldowns[11],extraCooldowns[12],recovery,release.Remaining);
                    Need(beforeHp-target.Hp==d1+d2,"unexpected real extra damage");
                    if(art)Need(baseline.HasValue&&baseline.Value==sample,"actual old/new damage, SP, cooldown, recovery or release clock changed");
                    else baseline=sample;
                    GD.Print($"SHINSO actual {(bankai?"Bankai":"Shikai")} {(art?"connected steel":"classic")} {sample}");
                }
            }
            GD.Print("PASS four real stage/slot casts old/new, same damage/cost/cooldown/clock, connected physical hilt, native closed steel geometry, original pressure/contact/activation, phase/cleanup and shared immutable mesh.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{ShinsoBladeArt.Enabled=prior;}
    }
}
