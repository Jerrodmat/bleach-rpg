using Godot;
using System.IO;
using System.Security.Cryptography;
namespace Adventure;

public partial class KarakuraRainAfterglowCheck:Node3D
{
    // Native CPU-side material submissions and actual physics. This is not
    // framebuffer, shader raster or GPU performance evidence.
    static void Need(bool yes,string why){if(!yes)throw new Exception("Karakura afterglow: "+why);}
    static bool Near(float a,float b)=>Mathf.Abs(a-b)<.0002f;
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
    static ShaderMaterial Ground(WorldArt w)=>(ShaderMaterial)((PlaneMesh)w.GetChildren().OfType<MeshInstance3D>()
        .Single(n=>n.Mesh is PlaneMesh p&&p.Material is ShaderMaterial sh&&
            sh.Shader.Code.Contains("karakura_rain_afterglow")).Mesh!).Material!;
    static string Hash(Action<BinaryWriter> action)
    {
        using var bytes=new MemoryStream();using(var b=new BinaryWriter(bytes,System.Text.Encoding.UTF8,true))action(b);
        return Convert.ToHexString(SHA256.HashData(bytes.ToArray()));
    }
    static void Vec(BinaryWriter w,Vector3 v){w.Write(v.X);w.Write(v.Y);w.Write(v.Z);}
    static void Pose(BinaryWriter w,Transform3D t){Vec(w,t.Origin);Vec(w,t.Basis.X);Vec(w,t.Basis.Y);Vec(w,t.Basis.Z);}
    static void Bounds(BinaryWriter w,Aabb b){Vec(w,b.Position);Vec(w,b.Size);}
    readonly record struct SceneLayout(string Hash,int Colliders,int Meshes,int Batches,int Instances,int Lights,int Particles);
    static SceneLayout Layout(WorldArt world)
    {
        var shapes=world.FindChildren("*","CollisionShape3D",true,false).OfType<CollisionShape3D>()
            .Where(c=>c.Shape!=null&&!c.IsQueuedForDeletion()).ToArray();
        var meshes=world.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>()
            .Where(m=>m.Mesh!=null&&!m.IsQueuedForDeletion()).ToArray();
        var batches=world.FindChildren("*","MultiMeshInstance3D",true,false).OfType<MultiMeshInstance3D>()
            .Where(n=>n.Multimesh?.Mesh!=null&&!n.IsQueuedForDeletion()).ToArray();
        // Godot native class name is CPUParticles3D, not the C# proxy's
        // CpuParticles3D. Count actual native descendants using C# types.
        var descendants=world.FindChildren("*","",true,false);
        int lights=descendants.OfType<Light3D>().Count();
        int particles=descendants.OfType<CpuParticles3D>().Count();
        int instances=batches.Sum(n=>n.Multimesh!.InstanceCount);
        int rootLamps=world.GetChildren().OfType<OmniLight3D>().Count();
        int rootSun=world.GetChildren().OfType<DirectionalLight3D>().Count();
        int rootParticles=world.GetChildren().OfType<CpuParticles3D>().Count();
        Need(shapes.Length>100&&meshes.Length>10&&batches.Length>20&&lights>=11&&instances>1000&&particles>=2&&
            rootLamps>=10&&rootSun==1&&rootParticles>=2&&world.GetNodeOrNull<CpuParticles3D>("Sun shower")!=null,
            $"actual city scene and native material owner coverage: shapes={shapes.Length} meshes={meshes.Length} "+
            $"batches={batches.Length} instances={instances} lights={lights} particles={particles} "+
            $"root lamps={rootLamps} sun={rootSun} particles={rootParticles}");
        string h=Hash(b=>
        {
            foreach(var c in shapes)
            {
                Pose(b,c.GlobalTransform);b.Write(c.Shape!.GetClass().ToString());b.Write(c.Disabled);
                switch(c.Shape){
                    case BoxShape3D box:Vec(b,box.Size);break;
                    case CylinderShape3D cy:b.Write(cy.Height);b.Write(cy.Radius);break;
                    case CapsuleShape3D cp:b.Write(cp.Height);b.Write(cp.Radius);break;
                    case SphereShape3D sp:b.Write(sp.Radius);break;
                    case ConvexPolygonShape3D cv:foreach(var v in cv.Points)Vec(b,v);break;
                    case ConcavePolygonShape3D cc:foreach(var v in cc.GetFaces())Vec(b,v);break;
                }
            }
            // Scene submissions/counts, not undocumented Dummy renderer
            // per-instance getter readback. No geometry-producing code changed.
            foreach(var n in meshes){Pose(b,n.GlobalTransform);b.Write((int)n.CastShadow);Bounds(b,n.Mesh!.GetAabb());}
            foreach(var n in batches)
            {
                Pose(b,n.GlobalTransform);b.Write((int)n.CastShadow);Bounds(b,n.Multimesh!.Mesh!.GetAabb());
                b.Write(n.Multimesh.InstanceCount);
            }
        });
        return new(h,shapes.Length,meshes.Length,batches.Length,instances,lights,particles);
    }
    readonly record struct Hit(bool Found,Vector3 Position,Vector3 Normal);
    Hit Ray(Vector3 a,Vector3 b)
    {
        using var q=PhysicsRayQueryParameters3D.Create(a,b,1);
        using var r=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return r.Count==0?default:new(true,r["position"].AsVector3(),r["normal"].AsVector3());
    }
    Hit[] Rays()
    {
        var hits=new List<Hit>();
        foreach(float x in new[]{-4f,-2f,0f,2f,4f})
        foreach(float z in new[]{-4f,4f})
            hits.Add(Ray(new(x,5,z),new(x,-2,z)));
        Need(hits.All(h=>h.Found&&Mathf.Abs(h.Position.Y)<.08f&&h.Normal.Dot(Vector3.Up)>.9f),
            "actual unchanged road surface");
        return hits.ToArray();
    }
    async Task<Vector3[]> Walk()
    {
        var cap=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        cap.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(cap);await Frames();var positions=new List<Vector3>();
        try
        {
            void Cross(Vector3 p,Vector3 d,int steps)
            {
                cap.Position=p;cap.ResetPhysicsInterpolation();
                for(int i=0;i<steps;i++){
                    using var collision=cap.MoveAndCollide(d);
                    Need(collision==null&&cap.Position.DistanceTo(p+d*(i+1))<.008f,"actual central street passage");
                    positions.Add(cap.Position);
                }
            }
            Cross(new(0,.11f,8),Vector3.Forward,16);Cross(new(-4,.11f,0),Vector3.Right,8);
            return positions.ToArray();
        }
        finally{cap.QueueFree();await Frames();}
    }
    readonly record struct Weather(string Hash,bool RainParticles,float Rain,float Film,float Puddles);
    static Weather WeatherAt(WorldArt world,bool candidate,float seconds,float offset)
    {
        world.LocalTimeOffset=offset;
        world.TickTown(seconds,new(0,0,8),false);
        float local=seconds+offset;
        var phase=TownPlan.Sky(local);
        var moisture=TownPlan.SurfaceWetness(local);
        var ground=Ground(world);
        float film=ground.GetShaderParameter("retained_film").AsSingle();
        float puddles=ground.GetShaderParameter("retained_puddles").AsSingle();
        Need(ground.GetShaderParameter("town").AsBool()&&
            ground.GetShaderParameter("karakura_rain_afterglow").AsBool()==candidate&&
            ground.GetShaderParameter("karakura_painted_town").AsBool()==WorldArt.PaintedTownRequested&&
            Near(ground.GetShaderParameter("wet").AsSingle(),phase.Rain)&&
            Near(ground.GetShaderParameter("dark").AsSingle(),phase.Lights)&&
            Near(film,candidate?moisture.Film:0)&&Near(puddles,candidate?moisture.Puddles:0)&&
            film>=0&&film<=1&&puddles>=0&&puddles<=film,
            $"actual original weather and opt-in-only material inputs {TownPlan.Clock(local)}: {phase.Rain}/{film}/{puddles}");
        var env=world.GetChildren().OfType<WorldEnvironment>().Single().Environment!;
        var sun=world.GetChildren().OfType<DirectionalLight3D>().Single();
        var sky=(ShaderMaterial)env.Sky!.SkyMaterial!;
        var drops=world.GetNode<CpuParticles3D>("Sun shower");
        var petals=world.GetChildren().OfType<CpuParticles3D>().First();
        Need(Near(sun.LightEnergy,(1.64f-phase.Dusk*.45f)*(1-.76f*phase.Night)*(1-.65f*phase.Rain))&&
            Near(env.FogDensity,.0042f+phase.Rain*.006f+phase.Night*.0014f)&&
            Near(env.AmbientLightEnergy,.48f-.13f*phase.Night)&&
            Near(sky.GetShaderParameter("rain").AsSingle(),phase.Rain)&&
            petals.Emitting==(phase.Rain<.3f&&phase.Night<.9f)&&
            drops.Emitting==(phase.Rain>.1f&&drops.Visible)&&drops.Amount==1900&&
            !env.SsrEnabled,"actual existing weather particles/light/sky, no new SSR");
        string hash=Hash(w=>
        {
            foreach(string key in new[]{"evening","night","rain","morning"})
                w.Write(sky.GetShaderParameter(key).AsSingle());
            w.Write(sun.LightEnergy);w.Write(sun.LightColor.ToHtml());Vec(w,sun.RotationDegrees);
            w.Write(env.FogDensity);w.Write(env.AmbientLightEnergy);w.Write(env.FogLightColor.ToHtml());
            w.Write(env.AmbientLightColor.ToHtml());w.Write(env.GlowIntensity);w.Write(env.SsaoIntensity);
            w.Write(drops.Amount);w.Write(drops.Visible);w.Write(drops.Emitting);w.Write(petals.Emitting);
            foreach(var lamp in world.GetChildren().OfType<OmniLight3D>())
            {w.Write(lamp.Visible);w.Write(lamp.LightEnergy);Vec(w,lamp.Position);}
        });
        GD.Print($"wet-street native clock={TownPlan.Clock(local)} candidate={candidate} rain={phase.Rain:F3} film={film:F3} puddles={puddles:F3} particles={drops.Emitting}");
        return new(hash,drops.Emitting,phase.Rain,film,puddles);
    }
    // Pure source-side basin/motion-distance proxy; only the actual GPU A/B
    // can establish visible wet-street quality or per-pixel correctness.
    static void Proxy()
    {
        static float Smooth(float a,float b,float x){float t=Math.Clamp((x-a)/(b-a),0,1);return t*t*(3-2*t);}
        int n=0,wet=0,strong=0;float edge=0,middle=0;int edges=0,mids=0;
        for(int xi=-640;xi<=640;xi++)
        for(int zi=-49;zi<=49;zi++)
        {
            float x=xi*.1f,z=zi*.1f;
            float across=MathF.Min(MathF.Abs(x),MathF.Abs(z));
            if(across>=5)continue;
            float field=.47f*MathF.Sin(.78f*x+.33f*z)+.31f*MathF.Cos(.92f*z-.41f*x)+.22f*MathF.Sin(1.77f*x-1.39f*z);
            float mask=Smooth(.32f,.68f,field+.16f*Smooth(2.8f,4.6f,across));
            Need(mask>=0&&mask<=1,"bounded analytical proxy");
            n++;if(mask>.05f)wet++;if(mask>.7f)strong++;
            if(across>3.2f){edge+=mask;edges++;}
            if(across<1.5f){middle+=mask;mids++;}
        }
        float coverage=(float)wet/n,heavy=(float)strong/n;
        Need(coverage>.20f&&coverage<.35f&&heavy>.08f&&heavy<.20f&&edge/edges>middle/mids+.03f,
            $"source-only patch distribution {coverage:F3}/{heavy:F3}, curb {edge/edges:F3} vs lane {middle/mids:F3}");
        GD.Print($"source-side basin PROXY only: {n} samples, {coverage:P1} patch, {heavy:P1} strong");
        foreach(float sec in Enumerable.Range(-1440,4321).Select(s=>(float)s))
        {
            var a=TownPlan.SurfaceWetness(sec);
            var b=TownPlan.SurfaceWetness(sec+1440);
            Need(a.Film>=0&&a.Film<=1&&a.Puddles>=0&&a.Puddles<=a.Film&&
                Near(a.Film,b.Film)&&Near(a.Puddles,b.Puddles)&&a.Film+1e-6f>=TownPlan.Sky(sec).Rain,
                "pure analytical cycle, no moisture save/accumulation");
        }
    }
    // Revisit/wait/rewind/wrap order deliberately non-monotonic.
    static readonly (float Seconds,float Offset)[] Times=[(0,0),(168,0),(215,0),(260,0),(300,0),
        (750,0),(800,0),(880,0),(700,-485),(1655,0),(700,-700),(168,0)];
    async Task<(SceneLayout Layout,Hit[] Hits,Vector3[] Walk,Weather[] Weather)> Sample(bool candidate)
    {
        WorldArt.RainAfterglowRequested=candidate;
        var w=new WorldArt();AddChild(w);
        try
        {
            w.Build(0);await Frames(6);
            var g=Ground(w);
            Need(g.Shader.Code.Contains("if(channel<26. && road.y>8.")&&
                g.Shader.Code.Contains("along>5.8 && along<8.9 && across<4.48")&&
                g.Shader.Code.Contains("gloss_puddles=retained_puddles*basin")&&
                g.Shader.Code.Contains("ROUGHNESS=mix(mix(.47+.45*windshade,.34,gloss_film),.13,gloss_puddles)")&&
                g.Shader.Code.Contains("col*=1.-.33*wet;")&&!g.Shader.Code.Contains("hint_screen_texture"),
                "actual shader legacy lane masks and bounded new dielectric branch, no extra screen sample");
            var layout=Layout(w);var hits=Rays();var route=await Walk();
            // Flag captured once per world, not changed at runtime.
            WorldArt.RainAfterglowRequested=!candidate;
            var weather=Times.Select(t=>WeatherAt(w,candidate,t.Seconds,t.Offset)).ToArray();
            Need(weather[0].Rain==0&&weather[1].Rain>.99f&&weather[1].RainParticles&&
                weather[2].Rain==0&&!weather[2].RainParticles&&weather[5].Rain>.99f&&
                weather[6].Rain==0&&!weather[6].RainParticles,
                "actual two showers and particles off afterwards");
            if(candidate)
            {
                Need(weather[0].Film==0&&weather[1].Film>.99f&&weather[2].Film>.85f&&
                    weather[2].Puddles>.8f&&weather[3].Film>0&&weather[3].Film<weather[2].Film&&
                    weather[4].Film==0&&weather[6].Film>.8f&&weather[7].Film==0&&
                    Near(weather[8].Film,weather[2].Film)&&Near(weather[9].Puddles,weather[2].Puddles)&&
                    weather[10].Film==0&&Near(weather[11].Film,weather[1].Film),
                    "actual mounted material wet after rain, fades, local-offset seek, wrap and rewind");
            }
            else Need(weather.All(s=>s.Film==0&&s.Puddles==0),"actual exact flag-off material default");
            return(layout,hits,route,weather);
        }
        finally{await Retire(w);}
    }
    public override async void _Ready()
    {
        bool prior=WorldArt.RainAfterglowRequested;
        try
        {
            Need(prior==OS.GetCmdlineUserArgs().Contains("karakura-rain-afterglow"),"literal opt-in launch; production default off");
            Proxy();
            var a=await Sample(false);var b=await Sample(true);
            Need(a.Layout==b.Layout&&a.Hits.SequenceEqual(b.Hits)&&a.Walk.SequenceEqual(b.Walk)&&a.Walk.Length==24&&
                a.Weather.Select(w=>w.Hash).SequenceEqual(b.Weather.Select(w=>w.Hash)),
                "actual unchanged native scene/shape/light/particle/crossing and weather parity");
            WorldArt.RainAfterglowRequested=true;
            var duel=new WorldArt();AddChild(duel);
            try
            {
                duel.Build(0,true);await Frames(6);
                var m=Ground(duel);
                Need(!m.GetShaderParameter("town").AsBool()&&!m.GetShaderParameter("karakura_rain_afterglow").AsBool()&&
                    m.GetShaderParameter("retained_film").AsSingle()==0&&m.GetShaderParameter("retained_puddles").AsSingle()==0,
                    "actual original duel is outside wet-street scope");
            }
            finally{await Retire(duel);}
            foreach(int realm in new[]{1,2}){
                var w=new WorldArt();AddChild(w);
                try{
                    w.Build(realm);await Frames(6);
                    Need(w.GetChildren().OfType<MeshInstance3D>().Any(n=>n.Mesh is PlaneMesh p&&
                        p.Material is ShaderMaterial sh&&!sh.Shader.Code.Contains("karakura_rain_afterglow"))&&
                        w.GetChildren().OfType<MeshInstance3D>().All(n=>n.Mesh is not PlaneMesh p||
                            p.Material is not ShaderMaterial sh||!sh.Shader.Code.Contains("karakura_rain_afterglow")),
                        "actual other realm uses separate unchanged ground shader");
                }
                finally{await Retire(w);}
            }
            GD.Print($"PASS KARAKURA RAIN AFTERGLOW {a.Layout} actual unchanged 10 rays, 24 capsule steps, 12 clocks/particles/lights, both showers, no duel or other realms. Source proxy/native uniforms only; actual GPU A/B pending.");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
        finally{WorldArt.RainAfterglowRequested=prior;}
    }
}
