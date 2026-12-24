using Godot;

namespace Adventure;

public partial class WorldArt
{
    ShaderMaterial? lantern,window,wall,townGround;
    ShaderMaterial? lampPaper;
    ShaderMaterial PaperFinish()=>lampPaper??=new ShaderMaterial{Shader=new Shader{Code="""
        shader_type spatial;
        uniform float dark;
        void fragment(){
            float grooves=1.-.22*smoothstep(.73,.93,fract(UV.y*15.));
            float center=pow(clamp(dot(NORMAL,VIEW),0.,1.),.7);
            ALBEDO=COLOR.rgb*grooves;
            EMISSION=COLOR.rgb*grooves*(.18+dark*(.37+center*.84));
        }
        """}};
    CpuParticles3D rainDrops=null!;
    int authoredRainAmount;

    // Only the own atmospheric rain instance. No traversal wake, warning,
    // combat VFX, petal field, weather clock, shelter ray or gameplay change.
    // Godot clears old particles when resizing; allow that refresh only at
    // an explicit tier selection or creation of a new world owner.
    internal void ApplyRainParticleQuality(GameGraphicsQuality.Tier tier)
    {
        if(region!=0||!GodotObject.IsInstanceValid(rainDrops)||authoredRainAmount<=0)return;
        int amount=tier switch
        {
            GameGraphicsQuality.Tier.Balanced=>Math.Min(authoredRainAmount,1250),
            GameGraphicsQuality.Tier.Low=>Math.Min(authoredRainAmount,760),
            _=>authoredRainAmount
        };
        if(rainDrops.Amount==amount)return;
        bool emitting=rainDrops.Emitting,visible=rainDrops.Visible;
        rainDrops.Amount=amount;
        // Native resize may clear existing particles. Never restart or force
        // an emission cycle: the original weather/roof state owns that gate.
        if(rainDrops.Emitting!=emitting)rainDrops.Emitting=emitting;
        if(rainDrops.Visible!=visible)rainDrops.Visible=visible;
    }
    int lastShelterTick=-1;
    bool covered;
    readonly List<OmniLight3D> lampPool=[];
    readonly List<Vector3> lampSites=[];

    void GlowBox(float x,float y,float z,float w,float h,float d,string color)=>
        Piece(7,new(x,y,z),new(w,h,d),color,Basis.Identity);

    void GlassBox(float x,float y,float z,float w,float h,float d,string color)=>
        Piece(8,new(x,y,z),new(w,h,d),color,Basis.Identity);

    ShaderMaterial LanternFinish() => lantern ??= new ShaderMaterial{Shader=new Shader{Code="""
        shader_type spatial;
        render_mode specular_disabled;
        uniform float dark;
        void fragment(){
            ALBEDO=COLOR.rgb;
            EMISSION=(COLOR.rgb+.018)*(.1+dark*1.34);
        }
        """}};

    // A different warm interior behind each bay. The hash is anchored to the
    // instance origin so the choice is stable after unloading, even on corners.
    ShaderMaterial WindowFinish()
    {
        if(window!=null)return window;
        window=new ShaderMaterial{Shader=new Shader{Code="""
        shader_type spatial;
        render_mode specular_disabled;
        uniform float dark;
        uniform bool karakura_painted_town = false;
        varying vec3 point;
        varying flat float room;
        void vertex(){
            point=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
            vec3 seed=fract(MODEL_MATRIX[3].xyz*vec3(.749,.163,.537));
            room=fract(dot(seed,seed.zxy+3.47));
        }
        void fragment(){
            float rake=point.x+point.z+point.y*.48;
            float glare=1.-smoothstep(.04,.15,abs(fract(.28*rake)-.48));
            float horizon=smoothstep(-.12,.46,-VIEW.y);
            float warm=smoothstep(room*.94+.07,room*.94+.23,dark)*step(room,.72);
            float blind=mix(.61,1.,step(.29,fract(rake*.69)));
            vec3 light=mix(vec3(1.,.38,.14),vec3(1.,.83,.48),room);
            // Retain each authored pane color and unchanged warm night rooms.
            // Reduce uniform icy glare in the optional street palette.
            vec3 glass=karakura_painted_town
                ?mix(COLOR.rgb,vec3(.18,.34,.43),.34)*(.72+.24*horizon+.12*glare)
                :mix(COLOR.rgb,vec3(.15,.44,.63),.53)*(.68+.29*horizon+.17*glare);
            ALBEDO=glass*(1.-.43*dark);
            EMISSION=mix(vec3(.026,.06,.09)*(1.-dark),light*blind*(.64+.61*room),warm);
        }
        """}};
        window.SetShaderParameter("karakura_painted_town",paintedTown);
        return window;
    }

    ShaderMaterial WallFinish()
    {
        if(wall!=null)return wall;
        wall=new ShaderMaterial{Shader=new Shader{Code="""
        shader_type spatial;
        render_mode world_vertex_coords, specular_disabled;
        uniform bool karakura_painted_town = false;
        varying vec3 point;
        varying vec3 norm;
        void vertex(){ point=VERTEX; norm=NORMAL; }
        void fragment(){
            float height=smoothstep(.05,2.8,point.y);
            float face=1.-abs(norm.y);
            vec2 plane=vec2(dot(point.xz,vec2(1.)),point.y);
            float fleck=fract(52.982*fract(dot(floor(plane*28.),vec2(.06711,.00583))));
            // Muted painted architecture: preserve facade and window contrast
            // instead of scattering bright, noisy speckles over every wall.
            float grad=(.81+.19*height)*(.91+.09*norm.x);
            vec3 tone=mix(vec3(dot(COLOR.rgb,vec3(.2126,.7152,.0722))),COLOR.rgb,.86);
            if(karakura_painted_town) {
                grad=(.77+.23*height)*(.90+.10*norm.x);
                tone=mix(vec3(dot(COLOR.rgb,vec3(.2126,.7152,.0722))),COLOR.rgb,.82)*vec3(1.035,1.02,.975);
            }
            ALBEDO=tone*mix(.97,grad,face)+(.005*fleck-.0025)*face;
            if(karakura_painted_town) {
                // Only broad, slowly varying painted plaster, fade against
                // distance derivatives rather than inventing noisy texture.
                float weather=(.021*sin(point.x*.33+point.z*.24+point.y*.19)+.012*cos(point.y*.91+point.z*.41))*
                    (1.-smoothstep(.35,1.7,length(fwidth(point))));
                ALBEDO*=1.+weather*face;
            }
            ROUGHNESS=.97;
        }
        """}};
        wall.SetShaderParameter("karakura_painted_town",paintedTown);
        return wall;
    }

    void SetupTownLight()
    {
        var env=skyWorld.Environment!;
        env.SsaoEnabled=true;
        env.SsaoRadius=1.1f;
        env.SsaoIntensity=2.2f;
        env.SsaoLightAffect=.17f;
        env.FogHeightDensity=.007f;
        env.GlowBloom=.055f;
        env.GlowIntensity=.59f;
        rainDrops=new CpuParticles3D{
            Name="Sun shower",Amount=1900,Lifetime=1.07f,Preprocess=.2f,Emitting=false,
            EmissionShape=CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents=new(13,1,13),Direction=new(.1f,-1,.026f),Spread=1,
            InitialVelocityMin=15,InitialVelocityMax=20,Gravity=new(.1f,-3,0),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            Mesh=new BoxMesh{Size=new(.012f,.46f,.012f),Material=new StandardMaterial3D{
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency=BaseMaterial3D.TransparencyEnum.Alpha,AlbedoColor=new Color("b1d8f587")
            }}
        };
        AddChild(rainDrops);
        authoredRainAmount=rainDrops.Amount;
        // A bounded number of nearby pools of light, independent of block count.
        for(int i=0;i<10;i++){
            var lamp=new OmniLight3D{OmniRange=10,OmniAttenuation=1.5f,LightColor=new("ffcb8a"),
                Visible=false,ShadowEnabled=false,LightSpecular=.3f};
            AddChild(lamp);lampPool.Add(lamp);
        }
    }

    void NearbyLights(Vector3 at,float night)
    {
        if(night<.01f){foreach(var lamp in lampPool)lamp.Visible=false;return;}
        lampSites.Clear();
        var cell=WorldLayout.CellAt(at.X,at.Z);
        for(int a=-1;a<=1;a++)
        for(int b=-1;b<=1;b++){
            float x=cell.CenterX+a*128,z=cell.CenterZ+b*128;
            if(x==RiverX){
                for(int j=-1;j<=1;j++)
                for(int s=-1;s<=1;s+=2)lampSites.Add(new(x+24*j,4.2f,z+s*7.85f));
            }else{
                for(int n=-48;n<64;n+=32)lampSites.Add(new(x-7.7f,5.85f,z+n));
            }
        }
        foreach(var lamp in SpecialLamps)lampSites.Add(lamp);
        lampSites.Sort((a,b)=>a.DistanceSquaredTo(at).CompareTo(b.DistanceSquaredTo(at)));
        for(int i=0;i<lampPool.Count;i++){
            var light=lampPool[i];
            float range=at.DistanceTo(lampSites[i]);
            light.Visible=range<49;
            if(!light.Visible)continue;
            light.Position=lampSites[i];
            light.ResetPhysicsInterpolation();
            light.LightEnergy=night*(1-Mathf.SmoothStep(23,49,range))*4.1f;
        }
    }

    static readonly Vector3[] SpecialLamps=[
        new(-10,3,-20),new(10,3,-20),new(-10,3,-36),new(10,3,-36),new(-24,2,11),
        new(-35,3,-80),new(-37,3,-92),new(-36,3,-104),new(-164,4,17),new(-164,11,41),
        new(8,3,106),new(-121,3,-94),new(23,3,-7)
    ];

    void TownLight(float seconds,Vector3 at)
    {
        var phase=TownPlan.Sky(seconds);
        int tick=Mathf.FloorToInt(seconds*5);
        if(lastShelterTick!=tick){
            lastShelterTick=tick;
            if(phase.Rain>.01f){
                using var ray=PhysicsRayQueryParameters3D.Create(at+Vector3.Up*2,at+Vector3.Up*16);
                using var hits=GetWorld3D().DirectSpaceState.IntersectRay(ray);
                covered=hits.Count>0;
            }
            NearbyLights(at,phase.Lights);
        }
        rainDrops.Position=at+new Vector3(-1.4f,14,0);
        rainDrops.Emitting=phase.Rain>.1f&&!covered;
        rainDrops.Visible=!covered;
        petals.Emitting=phase.Rain<.3f&&phase.Night<.9f;
        if(skySecond==(int)seconds)return;
        skySecond=(int)seconds;

        var (dusk,night,rain,lights)=phase;
        var env=skyWorld.Environment!;
        var sky=(ShaderMaterial)env.Sky!.SkyMaterial!;
        sky.SetShaderParameter("evening",dusk);
        sky.SetShaderParameter("night",night);
        sky.SetShaderParameter("rain",rain);
        sky.SetShaderParameter("morning",Mathf.SmoothStep(4,6,TownPlan.Hour(seconds))*(1-Mathf.SmoothStep(8,13,TownPlan.Hour(seconds))));
        lantern?.SetShaderParameter("dark",lights);
        lampPaper?.SetShaderParameter("dark",lights);
        window?.SetShaderParameter("dark",lights);
        arcadeUpperWindows?.SetShaderParameter("dark",lights);
        townGround!.SetShaderParameter("dark",lights);
        townGround.SetShaderParameter("wet",rain);
        if(rainAfterglow){
            var surface=TownPlan.SurfaceWetness(seconds);
            townGround.SetShaderParameter("retained_film",surface.Film);
            townGround.SetShaderParameter("retained_puddles",surface.Puddles);
        }
        water!.SetShaderParameter("night",night);
        water.SetShaderParameter("evening",dusk);
        sun.RotationDegrees=new(-52+dusk*35-night*6,-48-dusk*28,0);
        sun.LightColor=new Color("fff2d9").Lerp(new("ff9e68"),dusk).Lerp(new("93b5ff"),night);
        sun.LightEnergy=(1.64f-dusk*.45f)*(1-.76f*night)*(1-.65f*rain);
        env.FogDensity=.0042f+rain*.006f+night*.0014f;
        env.FogLightColor=new Color("abcce3").Lerp(new("e4aa98"),dusk).Lerp(new("8298af"),rain).Lerp(new("354370"),night);
        env.AmbientLightColor=new Color("96b7dd").Lerp(new("9f8dcb"),dusk).Lerp(new("637ebb"),night);
        env.AmbientLightEnergy=.48f-.13f*night;
    }
}
