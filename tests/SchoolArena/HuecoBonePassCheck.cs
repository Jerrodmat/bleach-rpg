using Godot;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Adventure;

// Native world construction/material/resource check. Actual shader pixels and
// timing MUST be evaluated by the matched PC renderer, not headless claims.
public partial class HuecoBonePassCheck : Node3D
{
    static void Need(bool pass,string reason){if(!pass)throw new InvalidOperationException(reason);}
    static bool Near(float a,float b)=>Mathf.Abs(a-b)<.0002f;
    async Task Frames(int n){for(int k=0;k<n;k++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    public override async void _Ready()
    {
        try
        {
            bool off=OS.GetCmdlineUserArgs().Contains("--hueco-bone-off");
            Need(WorldArt.HuecoBoneArt!=off,"native launch mode");
            var world=new WorldArt();AddChild(world);world.Build(2);
            world.BuildGarganta(new Vector3(-10,0,-8.65f));
            world.Stream(new Vector3(0,0,-90),Vector3.Zero);
            await Frames(6);
            var skies=world.GetChildren().OfType<WorldEnvironment>().Single().Environment!;
            var sun=world.GetChildren().OfType<DirectionalLight3D>().Single();
            var sky=(ShaderMaterial)skies.Sky!.SkyMaterial!;
            var ground=world.GetChildren().OfType<MeshInstance3D>().Single(n=>n.Mesh is PlaneMesh m &&
                m.Material is ShaderMaterial sh&&sh.Shader.Code.Contains("hueco_moon_art"));
            var sand=(ShaderMaterial)((PlaneMesh)ground.Mesh!).Material!;
            var portal=world.GetNode<MeshInstance3D>("Garganta");
            var tear=(ShaderMaterial)portal.MaterialOverride!;
            var particles=world.GetChildren().OfType<CpuParticles3D>().First();
            Need(sky.GetShaderParameter("hueco_bone_art").AsBool()!=off &&
                sand.GetShaderParameter("hueco_bone_art").AsBool()!=off &&
                sand.GetShaderParameter("hueco_moon_art").AsBool() &&
                tear.GetShaderParameter("hueco_bone_portal").AsBool()!=off,
                "native exact legacy/candidate material switches");
            // StartSpiritRealm is the final rendered environment owner.
            var dust=(particles.Mesh as BoxMesh)?.Material as StandardMaterial3D;
            GD.Print($"HUECO FINAL PALETTE off={off} sun={sun.LightColor.ToHtml()} energy={sun.LightEnergy:F4} "+
                $"ambient={skies.AmbientLightColor.ToHtml()} ambient_energy={skies.AmbientLightEnergy:F4} "+
                $"fog={skies.FogLightColor.ToHtml()} density={skies.FogDensity:F4} height_density={skies.FogHeightDensity:F4} "+
                $"rotation={sun.RotationDegrees} shadow_radius={sun.DirectionalShadowMaxDistance:F2} "+
                $"shadow_blur={sun.ShadowBlur:F2} particles={particles.Amount} dust={dust?.AlbedoColor.ToHtml()}");
            Need(Near(sun.LightEnergy,off?1.44f:1.15f)&&sun.LightColor.IsEqualApprox(new Color(off?"b7e5ff":"fff1df")),
                "final native sun color and energy");
            Need(skies.AmbientLightColor.IsEqualApprox(new Color(off?"99b3ee":"b0adbd"))&&
                Near(skies.AmbientLightEnergy,off?.43f:.32f),"final native ambient palette");
            Need(skies.FogLightColor.IsEqualApprox(new Color(off?"405987":"65616f"))&&
                Near(skies.FogDensity,off?.0033f:.0027f)&&Near(skies.FogHeightDensity,off?.019f:.012f),
                "final native fog palette and density");
            Need(sun.RotationDegrees.IsEqualApprox(new Vector3(-37,-19,0))&&
                Near(sun.DirectionalShadowMaxDistance,88)&&Near(sun.ShadowBlur,1.5f)&&sun.ShadowEnabled&&
                particles.Amount==370&&Math.Abs(particles.Lifetime-5.0)<.0002&&
                dust!=null&&dust.AlbedoColor.IsEqualApprox(new Color(off?"9fbad0":"d9d5d3")),
                "existing shadow radius/direction and particle budget, final dust palette");
            Need(portal.Mesh is QuadMesh q&&q.Size==new Vector2(6.2f,4.3f)&&
                portal.Position.IsEqualApprox(new Vector3(-10,1.89f,-8.65f))&&
                portal.GetChildren().OfType<Label3D>().Count()==1&&
                portal.FindChildren("*","CollisionShape3D",true,false).Count==0,
                "same actual portal quad, label, position and no collider");
            Need(sand.Shader.Code.Contains("fwidth(phase)")&&sand.Shader.Code.Contains("MODEL_NORMAL_MATRIX*NORMAL")&&
                tear.Shader.Code.Contains("float tear=")&&sky.Shader.Code.Contains("texture(hueco_vista"),
                "candidate shader source registered, previous vista path retained");
            var meshes=world.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>()
                .Where(n=>!n.IsQueuedForDeletion()&&n.Mesh!=null).ToArray();
            var batches=world.FindChildren("*","MultiMeshInstance3D",true,false).OfType<MultiMeshInstance3D>()
                .Where(n=>!n.IsQueuedForDeletion()&&n.Multimesh?.Mesh!=null).ToArray();
            var finishes=batches.Select(n=>(n.Multimesh!.Mesh as PrimitiveMesh)?.Material as ShaderMaterial)
                .Where(m=>m!=null&&m.Shader.Code.Contains("float runoff=")).ToArray();
            Need(off?finishes.Length==0:finishes.Length>4&&finishes.Select(m=>m!.GetInstanceId()).Distinct().Count()==1,
                "shared single plaster/crystal material, no new layers");
            var court=world.GetNode<StaticBody3D>("Block_0_-1");
            Need(court.GetChildren().OfType<MeshInstance3D>().Any(n=>n.Name=="Leviathan"&&n.MaterialOverride is StandardMaterial3D)&&
                court.GetChildren().OfType<MeshInstance3D>().Any(n=>n.Position.IsEqualApprox(new Vector3(0,27.86f,-162))&&
                    n.MaterialOverride is ShaderMaterial can&&can.Shader.Code.Contains("float beam=")),
                "actual Leviathan and indoor false-sky special materials preserved");
            var dunes=meshes.Where(n=>n.MaterialOverride==sand&&n.Mesh is ArrayMesh).ToArray();
            Need(dunes.Length>=2,"flat and existing dunes share the same material");
            var colliders=world.FindChildren("*","CollisionShape3D",true,false).OfType<CollisionShape3D>()
                .Where(n=>!n.IsQueuedForDeletion()&&n.Shape!=null).ToArray();
            Need(colliders.Length>30,"actual collision landscape present");
            // Cross-process geometry digest ignores material IDs/colors and
            // must be identical in both modes. All authored collision shapes,
            // mesh/batch positions, native mesh bounds and instance transforms.
            var signature=new StringBuilder();
            void Num(float x)=>signature.Append(x.ToString("R",CultureInfo.InvariantCulture)).Append(',');
            void Vec(Vector3 v){Num(v.X);Num(v.Y);Num(v.Z);}
            void Pose(Transform3D t){Vec(t.Origin);Vec(t.Basis.X);Vec(t.Basis.Y);Vec(t.Basis.Z);}
            void Bounds(Aabb a){Vec(a.Position);Vec(a.Size);}
            foreach(var c in colliders)
            {
                signature.Append(c.Shape!.GetType().Name).Append(':');Pose(c.GlobalTransform);
                switch(c.Shape)
                {
                    case BoxShape3D box:Vec(box.Size);break;
                    case CylinderShape3D cy:Num(cy.Radius);Num(cy.Height);break;
                    case SphereShape3D sp:Num(sp.Radius);break;
                    case CapsuleShape3D cap:Num(cap.Radius);Num(cap.Height);break;
                    case ConcavePolygonShape3D concave:foreach(var v in concave.GetFaces())Vec(v);break;
                    case ConvexPolygonShape3D convex:foreach(var v in convex.Points)Vec(v);break;
                }
            }
            foreach(var m in meshes){Pose(m.GlobalTransform);Bounds(m.Mesh!.GetAabb());}
            int instances=0;
            foreach(var b in batches)
            {
                Pose(b.GlobalTransform);Bounds(b.Multimesh!.Mesh!.GetAabb());
                instances+=b.Multimesh.InstanceCount;
                for(int i=0;i<b.Multimesh.InstanceCount;i++)Pose(b.Multimesh.GetInstanceTransform(i));
            }
            foreach(float z in new[]{8f,-35f,-84f,-101f})
            {
                using var query=PhysicsRayQueryParameters3D.Create(new(0,24,z),new(0,-4,z),1);
                using var hit=GetWorld3D().DirectSpaceState.IntersectRay(query);
                Need(hit.Count>0&&Mathf.Abs(hit["position"].AsVector3().Y)<.14f,
                    "actual central travel path remains at grade "+z);
                Vec(hit["position"].AsVector3());
            }
            string hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(signature.ToString())));
            GD.Print($"HUECO BONE {(off?"LEGACY":"CANDIDATE")} meshes={meshes.Length} batches={batches.Length} "+
                $"instances={instances} colliders={colliders.Length} sharedStone={finishes.Length} GEOMETRY_SHA256={hash}");
            // Ink sky toggle remains independently reversible; no scene rebuild.
            world.SetInkAtmosphere(0);world.TickSpiritRealm(new Vector3(0,0,-90));
            Need(sky.GetShaderParameter("hueco_bone_art").AsBool()!=off&&
                Near(sky.GetShaderParameter("ink_atmosphere").AsSingle(),0),"independent native sky art switch");
            GD.Print("HUECO BONE PASS native root, authored geometry budget, material parameters; matched A/B PC image gate pending");
            // Drain fixture-owned audio before retiring its world. The
            // dummy audio driver needs real time to release queued playbacks.
            foreach(var p in world.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>())
            {p.Stop();p.Stream=null;}
            foreach(var p in world.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>())
            {p.Stop();p.Stream=null;}
            ulong began=Time.GetTicksMsec();int drainFrames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);drainFrames++;}
            while(drainFrames<4||Time.GetTicksMsec()-began<250);
            world.QueueFree();
            for(int i=0;i<6;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
            Need(!GodotObject.IsInstanceValid(world),"Hueco bone test world did not retire");
            GD.Print("HUECO BONE OWNER RETIRED");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
