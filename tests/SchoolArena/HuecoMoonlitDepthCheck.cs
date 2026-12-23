using Godot;
using System.IO;
using System.Security.Cryptography;
using Env=Godot.Environment;
namespace Adventure;

// Native real WorldArt A/B, physics/camera-independent art constraints and
// real player portrait properties. No framebuffer, gameplay or timing claim.
public partial class HuecoMoonlitDepthCheck:Node3D
{
    static void Need(bool ok,string why){if(!ok)throw new Exception("Hueco moonlit: "+why);}
    static bool Near(float a,float b)=>Mathf.Abs(a-b)<.0002f;
    async Task Frames(int count=4)
    {
        for(int i=0;i<count;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
    }
    static ShaderMaterial Ground(WorldArt w)=>(ShaderMaterial)((PlaneMesh)w.GetChildren().OfType<MeshInstance3D>()
        .Single(n=>n.Mesh is PlaneMesh m&&m.Material is ShaderMaterial sh&&sh.Shader.Code.Contains("hueco_moon_art")).Mesh!).Material!;
    static ShaderMaterial Sky(WorldArt w)=>(ShaderMaterial)w.GetChildren().OfType<WorldEnvironment>().Single().Environment!.Sky!.SkyMaterial!;
    static Env Environment(WorldArt w)=>w.GetChildren().OfType<WorldEnvironment>().Single().Environment!;
    static DirectionalLight3D Sun(WorldArt w)=>w.GetChildren().OfType<DirectionalLight3D>().Single();
    // These methods have no implementation or observer in shipped source.
    // The disposable QA stage alone supplies the actual submit-site overlay.
    static partial void MoonlitDepthQaArm(WorldArt world,ref bool installed);
    static partial void MoonlitDepthQaRead(WorldArt world,MultiMesh batch,ref bool found,
        ref Transform3D[] poses,ref Color[] tints);
    readonly record struct WorldEvidence(string Geometry,string Author,string Actors,string Other,Vector3[] Walk,
        int Meshes,int Batches,int Instances,int Colliders,int NativeReadbacks);
    static string Digest(Action<BinaryWriter> action)
    {
        using var bytes=new MemoryStream();
        using(var writer=new BinaryWriter(bytes,System.Text.Encoding.UTF8,true))action(writer);
        return Convert.ToHexString(SHA256.HashData(bytes.ToArray()));
    }
    static void Vec(BinaryWriter w,Vector3 v){w.Write(v.X);w.Write(v.Y);w.Write(v.Z);}
    static void Pose(BinaryWriter w,Transform3D t){Vec(w,t.Origin);Vec(w,t.Basis.X);Vec(w,t.Basis.Y);Vec(w,t.Basis.Z);}
    static void Bounds(BinaryWriter w,Aabb box){Vec(w,box.Position);Vec(w,box.Size);}
    static void MeshBytes(BinaryWriter w,Mesh mesh)
    {
        Bounds(w,mesh.GetAabb());w.Write(mesh.GetSurfaceCount());
        if(mesh is PrimitiveMesh||mesh is ArrayMesh a&&Enumerable.Range(0,a.GetSurfaceCount())
            .All(i=>a.SurfaceGetPrimitiveType(i)==Mesh.PrimitiveType.Triangles))
        {
            var pts=mesh.GetFaces();w.Write(pts.Length);foreach(var v in pts)Vec(w,v);
        }
        else w.Write(0);
        // Native root uses authored non-actor meshes. These are not rebuilt
        // by the variant; include actual vertex/index payload and bounds.
        if(mesh is ArrayMesh am)
            for(int s=0;s<am.GetSurfaceCount();s++)
            {
                using var data=am.SurfaceGetArrays(s);
                var verts=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var ix=data[(int)Mesh.ArrayType.Index].AsInt32Array();
                w.Write(verts.Length);foreach(var p in verts)Vec(w,p);
                w.Write(ix.Length);foreach(var k in ix)w.Write(k);
            }
    }
    static (string Hash,string Author,int Meshes,int Batches,int Instances,int Colliders,int NativeReadbacks)
        Geometry(WorldArt world)
    {
        var meshes=world.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>()
            .Where(n=>!n.IsQueuedForDeletion()&&n.Mesh!=null).ToArray();
        var batches=world.FindChildren("*","MultiMeshInstance3D",true,false).OfType<MultiMeshInstance3D>()
            .Where(n=>!n.IsQueuedForDeletion()&&n.Multimesh?.Mesh!=null).ToArray();
        var colliders=world.FindChildren("*","CollisionShape3D",true,false).OfType<CollisionShape3D>()
            .Where(n=>!n.IsQueuedForDeletion()&&n.Shape!=null).ToArray();
        int instances=batches.Sum(b=>b.Multimesh!.InstanceCount);
        // Actual per-instance submissions captured AFTER both setter calls
        // on the live native MultiMesh at Flush. Dummy may expose no native
        // buffer. Never turn empty readback into fake identity transforms.
        int nativeReadbacks=0,submitted=0;
        string author=Digest(w=>
        {
            foreach(var b in batches)
            {
                var mm=b.Multimesh!;Transform3D[] poses=[];Color[] tints=[];bool found=false;
                MoonlitDepthQaRead(world,mm,ref found,ref poses,ref tints);
                Need(found&&poses.Length==mm.InstanceCount&&tints.Length==mm.InstanceCount&&
                    mm.TransformFormat==MultiMesh.TransformFormatEnum.Transform3D&&mm.UseColors&&!mm.UseCustomData,
                    "actual live batch author submissions missing/incomplete");
                w.Write(poses.Length);
                for(int i=0;i<poses.Length;i++)
                {
                    var p=poses[i];var c=tints[i];
                    Need(p.Origin.IsFinite()&&p.Basis.X.IsFinite()&&p.Basis.Y.IsFinite()&&p.Basis.Z.IsFinite()&&
                        float.IsFinite(c.R)&&float.IsFinite(c.G)&&float.IsFinite(c.B)&&float.IsFinite(c.A),
                        "actual nonfinite submitted instance");
                    Pose(w,p);w.Write(c.R);w.Write(c.G);w.Write(c.B);w.Write(c.A);
                }
                submitted+=poses.Length;
                // A real renderer may expose readback. Compare rather than
                // trusting it as a second independent claim. The headless
                // dummy reports zero entries for per-instance setters.
                float[] buffer=mm.Buffer;
                if(buffer.Length==0)continue;
                Need(buffer.Length==poses.Length*16&&buffer.All(float.IsFinite),"unexpected native buffer shape");
                for(int i=0;i<poses.Length;i++)
                {
                    var p=poses[i];var v=p.Basis;var c=tints[i];
                    float[] expected=[v.X.X,v.Y.X,v.Z.X,p.Origin.X,
                        v.X.Y,v.Y.Y,v.Z.Y,p.Origin.Y,v.X.Z,v.Y.Z,v.Z.Z,p.Origin.Z,c.R,c.G,c.B,c.A];
                    for(int j=0;j<16;j++)
                        Need(Near(buffer[i*16+j],expected[j]),"native readback differs from exact submitted transform/color");
                }
                nativeReadbacks++;
            }
        });
        Need(submitted==instances,"actual active batch submission total");
        GD.Print($"MOONLIT AUTHOR SUBMISSIONS active={submitted} batches={batches.Length} "+
            $"native buffer readbacks={nativeReadbacks}/{batches.Length} "+
            (nativeReadbacks==batches.Length?"native readback verified":"dummy/unavailable readback explicitly not asserted")+
            $" AUTHOR_SHA256={author}");
        string hash=Digest(w=>
        {
            foreach(var c in colliders)
            {
                w.Write(c.Shape!.GetClass().ToString());Pose(w,c.GlobalTransform);w.Write(c.Disabled);
                switch(c.Shape)
                {
                    case BoxShape3D box:Vec(w,box.Size);break;
                    case CylinderShape3D cy:w.Write(cy.Radius);w.Write(cy.Height);break;
                    case SphereShape3D sp:w.Write(sp.Radius);break;
                    case CapsuleShape3D cap:w.Write(cap.Radius);w.Write(cap.Height);break;
                    case ConcavePolygonShape3D tri:foreach(var v in tri.GetFaces())Vec(w,v);break;
                    case ConvexPolygonShape3D cv:foreach(var v in cv.Points)Vec(w,v);break;
                }
            }
            foreach(var m in meshes)
            {
                Pose(w,m.GlobalTransform);w.Write((int)m.CastShadow);w.Write(m.VisibilityRangeEnd);
                MeshBytes(w,m.Mesh!);
            }
            foreach(var b in batches)
            {
                Pose(w,b.GlobalTransform);w.Write((int)b.CastShadow);w.Write(b.VisibilityRangeEnd);
                var mm=b.Multimesh!;MeshBytes(w,mm.Mesh!);w.Write(mm.InstanceCount);
                w.Write((int)mm.TransformFormat);w.Write(mm.UseColors);w.Write(mm.UseCustomData);
            }
        });
        Need(meshes.Length>20&&batches.Length>20&&instances>1000&&colliders.Length>100,"actual full streamed world");
        return(hash,author,meshes.Length,batches.Length,instances,colliders.Length,nativeReadbacks);
    }
    static string ActorMaterials(Actor actor)
    {
        var mats=actor.Root.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>()
            .Where(p=>p.Mesh!=null&&p.MaterialOverride is ShaderMaterial sh&&
                sh.Shader?.ResourcePath=="res://shaders/portrait.gdshader").ToArray();
        Need(mats.Length>12&&actor.Rig.BodyMaterial.Shader.ResourcePath=="res://shaders/portrait.gdshader"&&
            actor.Rig.BodyMaterial.GetShaderParameter("reaper_ink").AsBool(),"actual original actor cel and ink route");
        string[] keys=["pigment","surface_kind","panel","piping","reaper_ink","academy_blue","manga_fold_ink",
            "hero_paint_kind","face_shape","face_ink","short_jaw","glow","hit_flash_amount"];
        return Digest(w=>
        {
            foreach(var p in mats)
            {
                var m=(ShaderMaterial)p.MaterialOverride!;
                w.Write(m.Shader.ResourcePath);w.Write((int)p.CastShadow);
                Bounds(w,p.Mesh!.GetAabb());
                foreach(var key in keys)
                {
                    using var v=m.GetShaderParameter(key);
                    w.Write(key);w.Write((int)v.VariantType);w.Write(v.ToString());
                }
                if(m.NextPass is ShaderMaterial outline)
                {
                    w.Write(outline.Shader?.ResourcePath??"");
                    foreach(var key in new[]{"stroke_width","society_sun"})
                    {
                        using var v=outline.GetShaderParameter(key);w.Write(v.ToString());
                    }
                }
                else w.Write("");
            }
        });
    }
    static float Fog(Env e,float distance,float groundY)
    {
        // Godot 4.8 clustered ordinary fog process, mirrored scalar only.
        float amount=e.FogMode==Env.FogModeEnum.Depth
            ?Mathf.Pow(Mathf.SmoothStep(e.FogDepthBegin,e.FogDepthEnd,distance),e.FogDepthCurve)*e.FogDensity
            :1-Mathf.Exp(-distance*e.FogDensity);
        float height=1-Mathf.Exp(Mathf.Min(0,(groundY-e.FogHeight)*e.FogHeightDensity));
        return Mathf.Max(height,amount);
    }
    static string Other(WorldArt world)
    {
        var env=Environment(world);var sun=Sun(world);
        var sky=Sky(world);var dust=world.GetChildren().OfType<CpuParticles3D>().Single();
        return Digest(w=>
        {
            w.Write(env.FogEnabled);w.Write(env.FogSkyAffect);w.Write(env.GlowEnabled);w.Write(env.GlowIntensity);
            w.Write(env.SsaoEnabled);w.Write(env.SsaoRadius);w.Write(env.SsaoIntensity);w.Write(env.SsaoLightAffect);
            w.Write(env.VolumetricFogEnabled);w.Write((int)env.TonemapMode);w.Write(env.AmbientLightSource.ToString());
            w.Write(sun.ShadowEnabled);w.Write(sun.DirectionalShadowMaxDistance);w.Write(sun.ShadowBlur);w.Write(sun.ShadowBias);
            w.Write((int)sun.DirectionalShadowMode);w.Write(sun.DirectionalShadowSplit1);
            w.Write(sun.DirectionalShadowSplit2);w.Write(sun.DirectionalShadowSplit3);
            w.Write(sun.DirectionalShadowBlendSplits);w.Write(sun.DirectionalShadowFadeStart);
            w.Write(sky.Shader.Code);
            foreach(string key in new[]{"realm","town","ink_atmosphere","hueco_bone_art","hueco_vista_enabled"})
            {using var v=sky.GetShaderParameter(key);w.Write(v.ToString());}
            w.Write(dust.Amount);w.Write(dust.Lifetime);Vec(w,dust.Direction);Vec(w,dust.Gravity);
            w.Write(dust.InitialVelocityMin);w.Write(dust.InitialVelocityMax);Bounds(w,dust.Mesh!.GetAabb());
            var mat=(StandardMaterial3D)((BoxMesh)dust.Mesh).Material!;
            w.Write(mat.AlbedoColor.ToHtml());
            w.Write(world.GetChildren().OfType<DirectionalLight3D>().Count());
            w.Write(world.FindChildren("*","OmniLight3D",true,false).Count);
            w.Write(world.FindChildren("*","Camera3D",true,false).Count);
        });
    }
    static void ValidatePalette(WorldArt world,bool enabled)
    {
        bool bone=WorldArt.HuecoBoneArt;
        var env=Environment(world);var sun=Sun(world);var sand=Ground(world);
        Need(sand.GetShaderParameter("hueco_moonlit_depth").AsBool()==enabled&&
            sand.GetShaderParameter("hueco_moon_art").AsBool()&&sand.GetShaderParameter("hueco_bone_art").AsBool()==bone,
            "actual ground scope and fallback");
        Need(sand.Shader.Code.Contains("uniform bool hueco_moonlit_depth = false")&&
            sand.Shader.Code.Contains("&& !court")&&sand.Shader.Code.Contains("fwidth(phase)")&&
            sand.Shader.Code.Contains("?.032*neargrain*dune_ripple+.029*rib_fade*rib")&&
            sand.Shader.Code.Contains(":.10*neargrain*dune_ripple+.082*rib_fade*rib"),
            "existing derivative and old/new material phases");
        var dunes=world.FindChildren("Windward","MeshInstance3D",true,false).OfType<MeshInstance3D>().ToArray();
        Need(dunes.Length>=2&&dunes.All(m=>m.MaterialOverride==sand),"single actual ground/dune material");
        Need(!env.HasMeta(Actor.SocietySunKey)&&!env.VolumetricFogEnabled&&env.FogSkyAffect==0&&
            sun.ShadowEnabled&&Near(sun.DirectionalShadowMaxDistance,88)&&Near(sun.ShadowBlur,1.5f),
            "no actor route, new volumetric pass or shadow change");
        if(enabled)
        {
            Need(env.FogMode==Env.FogModeEnum.Depth&&Near(env.FogDepthBegin,24)&&Near(env.FogDepthEnd,185)&&
                Near(env.FogDepthCurve,1.28f)&&Near(env.FogDensity,.70f)&&Near(env.FogHeightDensity,0)&&
                env.FogLightColor.IsEqualApprox(new Color("4e4d58"))&&env.AmbientLightColor.IsEqualApprox(new Color("b7b2be"))&&
                Near(env.AmbientLightEnergy,.55f)&&sun.LightColor.IsEqualApprox(new Color("f0e9e2"))&&Near(sun.LightEnergy,.92f)&&
                sun.RotationDegrees.IsEqualApprox(new Vector3(-30,-76,0)),"actual final scene light and fog settings");
            Need(Near(Fog(env,20,0),0)&&Fog(env,40,0)<.015f&&Fog(env,80,0)<.15f&&
                Fog(env,112,0)>.30f&&Fog(env,167,0)>.65f,"actual configured fog near-field readability/deep gradient");
        }
        else
        {
            Need(env.FogMode==Env.FogModeEnum.Exponential&&Near(env.FogDensity,bone?.0027f:.0033f)&&
                Near(env.FogHeightDensity,bone?.012f:.019f)&&env.FogLightColor.IsEqualApprox(new Color(bone?"65616f":"405987"))&&
                env.AmbientLightColor.IsEqualApprox(new Color(bone?"b0adbd":"99b3ee"))&&
                Near(env.AmbientLightEnergy,bone?.32f:.43f)&&sun.LightColor.IsEqualApprox(new Color(bone?"fff1df":"b7e5ff"))&&
                Near(sun.LightEnergy,bone?1.15f:1.44f)&&sun.RotationDegrees.IsEqualApprox(new Vector3(-37,-19,0)),
                "exact real classic/default palette unchanged");
        }
        GD.Print($"MOONLIT SETTINGS enabled={enabled} Fog {env.FogMode} near20={Fog(env,20,0):F4} mid80={Fog(env,80,0):F4} far112={Fog(env,112,0):F4} rear167={Fog(env,167,0):F4}");
    }
    async Task<Vector3[]> Travel(WorldArt world,Actor player)
    {
        var capsule=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        capsule.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(capsule);await Frames();
        var ends=new List<Vector3>();
        try
        {
            // Actual same native capsule as Expedition. One staged gate
            // approach, 31 sequential physical steps, no per-step warp.
            capsule.GlobalPosition=new(0,.11f,-95);capsule.ResetPhysicsInterpolation();
            for(int i=0;i<31;i++)
            {
                using var contact=capsule.MoveAndCollide(Vector3.Forward);
                Need(contact==null&&capsule.GlobalPosition.DistanceTo(new Vector3(0,.11f,-96-i))<.006f,
                    $"actual open gate walk blocked at step {i}");
                player.Pos=capsule.GlobalPosition;
                player.LocalMotion=Vector3.Forward;
                player.Pose(i/60f,1f/60f,true);
                ends.Add(capsule.GlobalPosition);
            }
            foreach(float y in new[]{8f,15f})
            {
                capsule.GlobalPosition=new(0,y,-95);capsule.ResetPhysicsInterpolation();
                using var contact=capsule.MoveAndCollide(Vector3.Forward*31f);
                Need(contact==null&&capsule.GlobalPosition.DistanceTo(new Vector3(0,y,-126))<.006f,"actual old open flight corridor");
                ends.Add(capsule.GlobalPosition);
            }
            capsule.GlobalPosition=new(0,19,-95);capsule.ResetPhysicsInterpolation();
            using(var contact=capsule.MoveAndCollide(Vector3.Forward*31f))
            {
                Need(contact!=null&&capsule.GlobalPosition.Z>-112&&capsule.GlobalPosition.Z<-100,"actual old lintel block");
                ends.Add(capsule.GlobalPosition);
            }
            return ends.ToArray();
        }
        finally{capsule.QueueFree();await Frames();}
    }
    async Task<WorldEvidence> Sample(bool requested)
    {
        WorldArt.MoonlitDepthRequested=requested;
        var world=new WorldArt();AddChild(world);
        try
        {
            bool installed=false;MoonlitDepthQaArm(world,ref installed);
            Need(installed,"disposable submit-site QA overlay is required (not included in shipping source)");
            world.Build(2);world.BuildGarganta(new(-10,0,-8.65f));world.Stream(new(0,0,-90),Vector3.Zero);
            await Frames(6);
            ValidatePalette(world,requested&&WorldArt.HuecoBoneArt);
            var geo=Geometry(world);string other=Other(world);
            var player=new Actor(world,1,"Moonlit Academy QA",look:Look.Dusk with{Outfit=Look.Academy,Fabric=2,Accent=7,Mark=0});
            var dark=new Actor(world,1,"Moonlit Dusk QA",look:Look.Dusk with{Mark=0});
            try
            {
                string art=ActorMaterials(player)+ActorMaterials(dark);
                Vector3[] walk=await Travel(world,player);
                // Shader/palette still the exact same after real movement.
                world.TickSpiritRealm(new(0,0,-126));
                ValidatePalette(world,requested&&WorldArt.HuecoBoneArt);
                string post=ActorMaterials(player)+ActorMaterials(dark);
                return new(geo.Hash,geo.Author,art+post,other,walk,geo.Meshes,geo.Batches,geo.Instances,geo.Colliders,geo.NativeReadbacks);
            }
            finally{player.Root.QueueFree();dark.Root.QueueFree();}
        }
        finally{world.QueueFree();await Frames(6);}
    }
    async Task ForeignScope()
    {
        WorldArt.MoonlitDepthRequested=true;
        // Actual world construction under the flag: two other realms
        // and a Hueco duel ground must not acquire experimental ambient.
        foreach(var r in new[]{(Realm:0,Duel:false),(Realm:1,Duel:false),(Realm:2,Duel:true)})
        {
            var w=new WorldArt();AddChild(w);
            try
            {
                w.Build(r.Realm,r.Duel);await Frames();
                var env=Environment(w);
                if(r.Realm==2)Need(!Ground(w).GetShaderParameter("hueco_moonlit_depth").AsBool()&&
                    env.FogMode==Env.FogModeEnum.Exponential&&Near(env.FogDensity,WorldArt.HuecoBoneArt?.0058f:.008f),"actual duel legacy");
                else
                {
                    Need(!w.GetChildren().OfType<MeshInstance3D>().Any(n=>n.Mesh is PlaneMesh p&&p.Material is ShaderMaterial sh&&
                        sh.Shader.Code.Contains("hueco_moonlit_depth")),"no foreign realm ground changes");
                    if(r.Realm==1)Need(env.HasMeta(Actor.SocietySunKey)&&env.FogMode==Env.FogModeEnum.Depth&&
                        Near(env.FogDepthBegin,12)&&Near(env.FogDepthEnd,307)&&Near(env.AmbientLightEnergy,.49f),"actual Society profile");
                    else Need(env.FogMode==Env.FogModeEnum.Exponential&&!env.HasMeta(Actor.SocietySunKey),"actual Karakura profile");
                }
            }
            finally{w.QueueFree();await Frames(6);}
        }
    }
    public override async void _Ready()
    {
        bool prior=WorldArt.MoonlitDepthRequested;
        try
        {
            Need(prior==OS.GetCmdlineUserArgs().Contains("hueco-moonlit-depth"),"actual startup flag");
            WorldEvidence a=await Sample(false),b=await Sample(true);
            Need(a.Geometry==b.Geometry&&a.Meshes==b.Meshes&&a.Batches==b.Batches&&a.Instances==b.Instances&&a.Colliders==b.Colliders,
                "actual geometry/collision/render budget parity");
            Need(a.Author==b.Author&&a.NativeReadbacks==b.NativeReadbacks,
                "actual author-submitted transforms/tints and available readback parity");
            Need(a.Other==b.Other,"sky/particles/default render/actual shadow parity");
            Need(a.Actors==b.Actors,"actual light-independent player portrait/ink/material parity");
            Need(a.Walk.SequenceEqual(b.Walk)&&a.Walk.Length==34,"actual native gate walk/flight/lintel parity");
            await ForeignScope();
            GD.Print($"HUECO MOONLIT DEPTH PASS bone={WorldArt.HuecoBoneArt} native {a.Meshes} meshes/{a.Batches} batches/{a.Instances} instances/{a.Colliders} colliders GEOMETRY_SHA256={a.Geometry} AUTHOR_SHA256={a.Author} native_buffer_readbacks={a.NativeReadbacks}/{a.Batches}; 31-step gate walk, 2 flight heights and lintel block, actual two posed actor material parity and unchanged foreign worlds. GPU visual/performance gate pending.");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
        finally{WorldArt.MoonlitDepthRequested=prior;}
    }
}
