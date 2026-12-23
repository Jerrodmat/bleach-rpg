// Isolated visual study. Run on a copy of the project with the study scene.
using Godot;
using Env = Godot.Environment;

namespace Adventure;

public partial class AcademyStudy : Expedition
{
    public override void _Ready()
    {
        SetPhysicsProcess(false);
        SetProcessUnhandledInput(false);
        RunStudy();
    }
    // This study never enters the Expedition lifecycle.
    public override void _ExitTree() { }
}

public partial class Expedition
{
    protected async void RunStudy()
    {
        try
        {
            foreach (Node unused in new Node[]{ body, menus, audio }) unused.Free();
            hud.Visible = false;
            AddChild(hud);
            world = new WorldArt();
            AddChild(world);
            world.Build(1);
            foreach (var track in world.GetChildren().OfType<SpiritAmbience>()) track.QueueFree();
            worldActors = new Node3D();
            world.AddChild(worldActors);
            AddChild(camera);
            // Use the opening positions, with no input, HUD, networking or save calls.
            var hero = new Actor(worldActors, 1, "", look: Wardrobe.Starter(1).Forms[1] with { Hair=0 }) { Pos = new(0,0,8) };
            var guide = new Actor(worldActors, 1, "", look: Look.Portrait(1,true).Style) { Pos = new(-2,0,2) };
            guide.Root.Rotation = Vector3.Up * Mathf.Pi;
            openingCast.Add(guide);
            AcademyYard();
            foreach (var actor in openingCast.Append(hero))
                for (int i=0; i<28; ++i) actor.Pose(i/60f,1f/60,false);
            var aim = hero.Pos + Vector3.Up*1.48f;
            camera.Position = aim + (Vector3.Back*Mathf.Cos(.14f)+Vector3.Up*Mathf.Sin(.14f))*6;
            camera.LookAt(aim);
            camera.MakeCurrent();
            foreach (var p in world.GetChildren().OfType<CpuParticles3D>()) p.Visible = false;
            await CaptureStudy("baseline");
            world.StudyLight();
            await CaptureStudy("lighting");
            world.StudyTrees();
            await CaptureStudy("canopy");
            foreach(var l in world.FindChildren("*","Label3D",true,false).OfType<Label3D>())
                if(l.Text.Contains("ACADEMY")) l.Hide();
            world.StudySurface();
            await CaptureStudy("materials");
        }
        catch (Exception e) { GD.PushError(e.ToString()); }
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        GetTree().Quit();
    }

    async Task CaptureStudy(string name)
    {
        for(int i=0;i<6;i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using var img = GetViewport().GetTexture().GetImage();
        GD.Print($"Study {name} {img.GetSize()} {img.SavePng("res://../"+name+".png")}");
    }
}

public partial class WorldArt
{
    internal void StudyLight()
    {
        var env = skyWorld.Environment!;
        env.AmbientLightColor = new("9bacf1");
        env.AmbientLightEnergy = .46f;
        env.FogDensity = .0026f;
        env.FogHeightDensity = .0014f;
        env.FogLightColor = new("a4bbdc");
        env.GlowIntensity = .28f;
        env.TonemapMode = Env.ToneMapper.Filmic;
        env.TonemapExposure = 1.04f;
        env.TonemapWhite = 4.0f;
        sun.RotationDegrees = new(-31,-67,0);
        sun.LightColor = new("ffd59f");
        sun.LightEnergy = 2.30f;
        env.AdjustmentEnabled = true;
        env.AdjustmentContrast = 1.16f;
        env.AdjustmentSaturation = 1.085f;
        sun.ShadowBlur = 1.2f;
        sun.DirectionalShadowMaxDistance = 90;
    }

    internal void StudySurface()
    {
        // Recede in three blue layers through the distant arch.
        var skyMat=(ShaderMaterial)skyWorld.Environment!.Sky!.SkyMaterial!;
        var skyCode=skyMat.Shader.Code;
        int ridgeAt=skyCode.IndexOf("if(realm==1 && d.y<.25)", StringComparison.Ordinal);
        int next=skyCode.IndexOf("if(town && d.y<.19)",StringComparison.Ordinal);
        skyMat.Shader = new Shader { Code =
            skyCode[..ridgeAt].Replace("vec3(.075,.24,.54)","vec3(.034,.166,.52)")
                .Replace("vec3(1.,.74,.49)","vec3(.85,.88,1.)")
                .Replace("vec3(-.31+morning*.87","vec3(-.74+morning*.87")
                .Replace("vec3(1.4,.9,.6)","vec3(1.5,1.38,1.26)") + """
            if(realm==1 && d.y<.35){
                vec2 a=normalize(d.xz);
                float peek=.08+.12*cloud(a*4.6)+.075*cloud(a*12.)+.019*cloud(a*44.);
                for(int i=0;i<3;i++){
                    float h=float(i);
                    vec2 b=a+vec2(.405,.231)*h;
                    float n=.58*cloud(b*7.)+.19*cloud(b*19.)+.09*cloud(b*47.)+.06*cloud(b*92.)+.023*cloud(b*220.);
                    float edge=peek-.087*h+(n-.45)*.22+(.012*cloud(b*158.));
                    if(d.y<edge){
                        float v=b.x-d.y*.65+.04*cloud(vec2(b.x*23.,d.y*41.));
                        float slope=cloud(vec2(v*56.,d.y*18.))*cloud(vec2(v*142.,d.y*82.));
                        vec3 rock=mix(vec3(.27,.43,.68),vec3(.036,.115,.26),h*.46);
                        rock+=vec3(.083,.083,.081)*smoothstep(.16,.56,slope);
                        float air=smoothstep(0.,.15,edge-d.y);
                        COLOR=mix(rock,vec3(.7,.81,.97),air*.68);
                    }
                }
            }
            """+skyCode[next..] };
        skyMat.SetShaderParameter("realm",1);

        // Use the yard's existing flagstone UVs and keep the physical floor unchanged.
        string code = realmGround.Shader.Code;
        realmGround.Shader = new Shader { Code = code
            .Replace("void fragment()", """
                float wash(vec2 uv){
                    vec2 i=floor(uv),f=fract(uv);
                    f=f*f*(3.-2.*f);
                    return mix(mix(random2(i),random2(i+vec2(1.,0.)),f.x),
                               mix(random2(i+vec2(0.,1.)),random2(i+1.),f.x),f.y);
                }
                void fragment()
                """)
            .Replace("vec3(.69,.65,.57)*(.91+.1*variation-.24*grout+.055*grain)", """
                mix(vec3(.42,.40,.43),vec3(.54,.53,.50),variation)
                *(.78+.18*wash(p*.48)+.17*wash(p*2.)+.12*wash(p*9.)-.33*grout+.09*grain)
                """)
            .Replace("abs(r-11.)<.16 || abs(r-11.45)<.061","abs(r-11.)<.022 || abs(r-11.16)<.011")
            .Replace("-.31*wet;", """
                -.31*wet;
                float damp = smoothstep(.62,.76,.64*wash(p*1.3)+.28*wash(p*4.7)+.16*wash(p*13.));
                ALBEDO *= 1.-.23*damp;
                ROUGHNESS = mix(ROUGHNESS,.21,damp);
                """)
        };
        realmGround.SetShaderParameter("realm",1);
        Lot(0,0);
        foreach(int s in new[]{-1,1})
        {
            // A cloth face over the existing support. Use the same plum crest as the gate.
            B(6*s,2.45f,2.097f,1.36f,2.60f,.021f,"182037");
            Crest(6*s,2.67f,2.154f,.424f,"dea75b");
            B(6*s,1.18f,2.128f,1.43f,.07f,.065f,"704137");
            B(6*s,3.72f,2.128f,1.43f,.07f,.065f,"704137");
            foreach(int sign in new[]{-1,1})
            {
                B(6*s+sign*.63f,2.45f,2.122f,.016f,2.56f,.018f,Brass);
                B(6*s,2.45f+sign*1.24f,2.122f,1.29f,.023f,.018f,Brass);
            }
            foreach(int end in new[]{-1,1})
            {
                B(6*s+end*.66f,3.72f,2.157f,.13f,.09f,.06f,Brass);
                B(6*s+end*.66f,1.18f,2.157f,.13f,.09f,.06f,Brass);
                L(new(6*s+end*.66f,1.19f,2.158f),new(6*s+end*.66f,.94f,2.158f),.033f,Brass);
            }
            B(6*s,1.34f,2.122f,1.29f,.026f,.022f,Brass);
        }
        var random=new Random(852);
        for(int i=0;i<115;i++)
        {
            float x=(random.NextSingle()-.5f)*24;
            float z=random.NextSingle()*9+3;
            if(Mathf.Abs(x)<2.3f && i%6!=0) continue;
            for(int k=0;k<(i%5)+1;k++)
            {
                var p=new Vector3(x+random.NextSingle()*.41f,.009f,z+random.NextSingle()*.36f);
                Piece(2,p,new(.043f,.012f,.067f),k%2==0?"ffb2c1":"ffded4",
                    new Basis(Vector3.Up,random.NextSingle()*Mathf.Tau));
            }
        }
        Flush();
    }

    // Substitute the two courtyard trees in this capture only. Keep collision as built.
    internal void StudyTrees()
    {
        foreach (var batch in _solid.GetChildren().OfType<MultiMeshInstance3D>())
        {
            var mm = batch.Multimesh;
            if (mm.Mesh is not SphereMesh && mm.Mesh is not CylinderMesh { RadialSegments: 7 }) continue;
            int kept = 0;
            for (int i=0; i<mm.InstanceCount; ++i)
            {
                var t = mm.GetInstanceTransform(i);
                var p = t.Origin;
                if (Mathf.Abs(Mathf.Abs(p.X)-16.3f) < 6.5f && Mathf.Abs(p.Z+15.2f)<6 && p.Y>.32f) continue;
                if (i!=kept)
                {
                    mm.SetInstanceTransform(kept,t);
                    mm.SetInstanceColor(kept,mm.GetInstanceColor(i));
                }
                kept++;
            }
            mm.VisibleInstanceCount = kept;
        }
        var grove = new StudyGrove();
        grove.Tree(new(-16.3f,0,-15.2f),1.56f,1);
        grove.Tree(new(16.3f,0,-15.2f),1.36f,-1);
        grove.Tree(new(-12.15f,0,14.25f),1.12f,1);
        grove.Bough();
        _solid.AddChild(grove.Finish());
    }
}

// A single illustrative mesh for this shot. Production trees should be instanced by cell.
internal sealed class StudyGrove
{
    readonly Random rng = new(821);
    readonly SurfaceTool surface = new();
    public StudyGrove() => surface.Begin(Mesh.PrimitiveType.Triangles);
    float R(float min,float max) => min+(max-min)*rng.NextSingle();
    Vector3 Scatter(float radius) => new(R(-radius,radius),R(-radius,radius)*.48f,R(-radius,radius));
    static Vector3 Ray(float angle) => new(Mathf.Cos(angle),0,Mathf.Sin(angle));
    void Vertex(Vector3 p, Vector3 n, Color tint)
    {
        surface.SetNormal(n);
        surface.SetColor(tint);
        surface.AddVertex(p);
    }

    void Wood(Vector3 a,Vector3 b,float ra,float rb)
    {
        var axis=(b-a).Normalized();
        var u=axis.Cross(Vector3.Back).Normalized();
        var v=axis.Cross(u);
        int count=ra>.12f?9:5;
        for (int j=0;j<count;j++)
        {
            Vector3 Normal(int i) => u*Mathf.Cos(i*Mathf.Tau/count)+v*Mathf.Sin(i*Mathf.Tau/count);
            var n=Normal(j);
            var m=Normal(j+1);
            var c=new Color("513037").SrgbToLinear()*R(.7f,1.17f);
            c.A=1;
            Vertex(a+n*ra,n,c); Vertex(b+n*rb,n,c); Vertex(a+m*ra,m,c);
            Vertex(b+n*rb,n,c); Vertex(b+m*rb,m,c); Vertex(a+m*ra,m,c);
        }
    }

    void Bloom(Vector3 center,float scale)
    {
        var warm=new Color("ffa0ba").SrgbToLinear();
        var light=new Color("fff0ed").SrgbToLinear();
        var dark=new Color("d86981").SrgbToLinear();
        for (int k=0;k<72;k++)
        {
            float a=k*2.4f, r=Mathf.Sqrt(rng.NextSingle());
            float h=R(-.59f,.57f)*(1-.48f*r)+.29f*(1-r);
            var p=center+scale*(Ray(a)*r+Vector3.Up*h);
            var tint=h>0?warm.Lerp(light,Mathf.Clamp(h*1.44f+R(-.16f,.38f),0,1))
                        :warm.Lerp(dark,Mathf.Clamp(-h*1.8f+R(-.33f,.3f),0,1));
            var normal=(Ray(a)*r+Vector3.Up*(h+.58f)+Scatter(.36f)).Normalized();
            var across=Ray(R(0,Mathf.Tau));
            var vertical=(Vector3.Up+Ray(R(0,Mathf.Tau))*R(.25f,1.35f)).Normalized();
            float size=scale*R(.091f,.251f)*(1.22f-.5f*r);
            Vector3 Petal(int i)
            {
                float t=i*Mathf.Tau/4;
                return p+size*(across*Mathf.Cos(t)+vertical*Mathf.Sin(t)*.8f);
            }
            for (int i=1;i<3;i++)
            {
                Vertex(Petal(0),normal,tint); Vertex(Petal(i),normal,tint); Vertex(Petal(i+1),normal,tint);
            }
        }
    }

    public void Tree(Vector3 root, float s,int sign)
    {
        Vector3 At(float x,float y,float z) => root+new Vector3(x*sign,y,z)*s;
        var knee=At(-.31f,1.15f,0);
        var fork=At(.17f,2.25f,.18f);
        var crown=At(.72f,3.33f,-.22f);
        Wood(root,knee,.45f*s,.29f*s);
        Wood(knee,fork,.34f*s,.26f*s);
        Wood(fork,crown,.28f*s,.15f*s);
        for(int i=0;i<11;i++)
        {
            float angle=i*2.4f+R(-.27f,.27f);
            var ray=Ray(angle);
            ray.X*=sign;
            var start=i<6?fork:crown;
            var joint=start+s*(ray*R(.7f,1.7f)+Vector3.Up*R(.44f,1.36f)+Scatter(.38f));
            var tip=joint+s*(ray*R(1.25f,2.28f)+Vector3.Up*R(.29f,1.46f));
            Wood(start,joint,.17f*s,.112f*s);
            Wood(joint,tip,.12f*s,.048f*s);
            for(int j=0;j<8;j++)
            {
                var basePt=joint.Lerp(tip,j/7f);
                var end=basePt+s*(Ray(angle+j*2.4f)*R(.48f,1.19f)+Vector3.Up*R(.45f,1.39f));
                Wood(basePt,end,.05f*s,.009f*s);
                Bloom(end,R(.54f,1.09f)*s);
            }
        }
    }

    public void Bough()
    {
        var a = new Vector3(-11,3.5f,6);
        var b = new Vector3(-7.1f,4.54f,5.9f);
        var c = new Vector3(-4.9f,5.03f,6.25f);
        Wood(a,b,.44f,.28f);
        Wood(b,c,.29f,.14f);
        Wood(c,new(-2.0f,6.22f,5.92f),.16f,.009f);
        for(int i=0; i<18; i++)
        {
            var p=b.Lerp(c,i/13f);
            var end=p+Scatter(.68f)+Vector3.Up*R(-.24f,.71f);
            Wood(p,end,.06f,.015f);
            Bloom(end,R(.26f,.59f));
        }
        for(int i=0;i<16;i++)
        {
            var end=c+new Vector3(.13f*i,R(-.08f,.66f),R(-.61f,.44f));
            Wood(c,end,.044f,.008f);
            Bloom(end,R(.23f,.49f));
        }
        foreach(int s in new[]{1,-1})
        {
            for(int i=0;i<20;i++)
            {
                var p=new Vector3(s*(13+i*.3f),.51f,-12.8f)+Scatter(.42f);
                var c0=new Color("365938").SrgbToLinear();
                for(int j=0;j<26;j++)
                {
                    var pt=p+Scatter(.78f);
                    var tint=c0.Lerp(new Color("84a64d").SrgbToLinear(),R(.02f,.84f));
                    Vertex(pt+Vector3.Up*.32f,Vector3.Up,tint);
                    Vertex(pt+Ray(j)*.29f,Vector3.Up,tint);
                    Vertex(pt+Ray(j+1.4f)*.31f,Vector3.Up,tint);
                }
                if(i%2==0) Bloom(p+Vector3.Up*.24f,.35f);
            }
        }
    }

    public MeshInstance3D Finish()
    {
        surface.SetMaterial(new StandardMaterial3D
        {
            VertexColorUseAsAlbedo=true,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled,
            Roughness=.98f,
            BacklightEnabled=true,
            Backlight=new Color("683d48")
        });
        surface.Index();
        var mesh=surface.Commit();
        GD.Print($"Grove triangles {mesh.SurfaceGetArrayIndexLen(0)/3}");
        surface.Dispose();
        return new MeshInstance3D { Mesh=mesh };
    }
}

