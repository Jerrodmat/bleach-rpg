using Godot;
using Env = Godot.Environment;

namespace Adventure;

/// <summary>Deterministic districts with shared geometry. Each street faces inward along its local +Z.</summary>
public partial class WorldArt : Node3D
{
    private readonly Random _rng = new(127);
    private readonly List<(Transform3D Pose, Color Tint)>[] _instances = [[], [], [], [], [], [], [], [], [], []];
    private ShaderMaterial realmGround=null!;
    // Experimental scene art, captured per world. No saved or network field;
    // a later transition never alters the previous world's style.
    internal static bool MoonlitDepthRequested=OS.GetCmdlineUserArgs().Contains("hueco-moonlit-depth");
    private bool moonlitDepth;
    // Optional Karakura scene palette, captured once per ordinary world.
    // Not saved, networked, or changed by weather/time.
    internal static bool PaintedTownRequested=OS.GetCmdlineUserArgs().Contains("karakura-painted-town");
    private bool paintedTown;
    // Opt-in material experiment; no weather, clock, save, renderer or network change.
    internal static bool RainAfterglowRequested=OS.GetCmdlineUserArgs().Contains("karakura-rain-afterglow");
    private bool rainAfterglow;
    // Optional antialias coverage for the original town paint masks only.
    // No camera, collision, weather, gameplay or geometry changes.
    internal static bool KarakuraRoadFilteringRequested=OS.GetCmdlineUserArgs().Contains("--karakura-road-filtering");
    private bool karakuraRoadFiltering;
    // Off until actual GPU captures demonstrate a win. Captured once per
    // ordinary world; no save, network, graphics-tier or gameplay change.
    internal static bool CoreSpatialBoxesRequested=OS.GetCmdlineUserArgs().Contains("--karakura-core-spatial-boxes");
    private bool coreSpatialBoxes;
    // Experimental immutable k0 geometry sharing. Only the ordinary town
    // wall material is eligible; never share meshes between world owners.
    internal static bool DistrictBoxCacheRequested=OS.GetCmdlineUserArgs().Contains("--karakura-district-box-cache");
    private bool districtBoxCache;
    private BoxMesh? districtWallBox;
    // Opt-in streamed primitive deduplication. MultiMesh, transforms, colors,
    // AABBs and the physics owner are still independent for every block.
    internal static bool DistrictPrimitiveCacheRequested=OS.GetCmdlineUserArgs().Contains("--district-primitive-cache");
    private bool districtPrimitiveCache, streamedPrimitiveScope;
    private readonly Dictionary<(int Kind,bool HasWater,bool HasTownGround),PrimitiveMesh> districtPrimitives=[];
    private PrimitiveMesh StreamedDistrictPrimitive(int kind)
    {
        if(!districtPrimitiveCache||!streamedPrimitiveScope)return MakeDistrictPrimitive(kind);
        // Same world/region, stable shader/material owners. The two nullable
        // branches that influence MakeDistrictPrimitive belong in the key.
        var key=(kind,water!=null,townGround!=null);
        if(!districtPrimitives.TryGetValue(key,out var mesh))
            districtPrimitives.Add(key,mesh=MakeDistrictPrimitive(kind));
        return mesh;
    }
    private bool dyeWatchWeave;
    private Basis _district = Basis.Identity;
    private StaticBody3D _solid = null!;
    private ShaderMaterial? _leaves;
    private const string Ink = "242338", Tile = "354761", Wood = "552f39", Red = "c93129", Gold = "fcb34a";
    private float Range(float a, float b) => a + (b-a)*_rng.NextSingle();
    private string Pick(params string[] colors) => colors[_rng.Next(colors.Length)];

    public void Build(int realm, bool duel = false)
    {
        region = realm;
        moonlitDepth=realm==2&&!duel&&HuecoBoneArt&&MoonlitDepthRequested;
        _solid = new StaticBody3D { Name = "Architecture" };
        AddChild(_solid);
        bool town = realm==0 && !duel;
        broadcastStreetfront=town&&BroadcastStreetfrontRequested;
        world01Block=town&&World01BlockRequested;
        paintedTown=town&&PaintedTownRequested;
        rainAfterglow=town&&RainAfterglowRequested;
        karakuraRoadFiltering=town&&KarakuraRoadFilteringRequested;
        coreSpatialBoxes=town&&CoreSpatialBoxesRequested;
        districtBoxCache=town&&DistrictBoxCacheRequested;
        districtWallBox=null;
        districtPrimitiveCache=!duel&&DistrictPrimitiveCacheRequested;
        streamedPrimitiveScope=false;
        districtPrimitives.Clear();
        districtStaticShapeCache=!duel&&DistrictStaticShapeCacheRequested;
        dyeWatchWeave=realm==1&&!duel&&DyeWharfArt.Enabled;
        Atmosphere(realm,town,!duel&&!OS.GetCmdlineUserArgs().Contains("sky-ink-off"));
        eastFoothillTerrain=realm==1&&!duel&&EastFoothillTerrainRequested;
        huecoSandseaTerrain=realm==2&&!duel&&HuecoSandseaTerrainRequested;
        huecoSandseaPropsV2=huecoSandseaTerrain&&HuecoBoneArt&&HuecoSandseaPropsV2Requested;
        sandseaV2Attempted=false;sandseaV2Meshes=null;sandseaV2Material=null;
        Ground(realm,town);
        if(!duel){
            PaintBlock(Vector2I.Zero);
            Flush();
            if(town)StartTown();
            else StartSpiritRealm();
        }
        for (int side = 0; side < 4; side++)
        {
            _district = new Basis(Vector3.Up, side * Mathf.Pi * .5f);
            if(duel){ Town(side); Garden(); }
            Collider(new(0,49,-Limit-1), new(2*Limit+4,106,1));
            Flush();
        }
        _district = Basis.Identity;
        if(!duel) Stream(new(0,0,8),Vector3.Zero);
    }

    // Art-only live comparison; no scene, lighting, clock or save state.
    internal void SetInkAtmosphere(float strength)
    {
        if(!float.IsFinite(strength))return;
        if(GetChildren().OfType<WorldEnvironment>().FirstOrDefault()?.Environment?.Sky?.SkyMaterial is ShaderMaterial sky)
            sky.SetShaderParameter("ink_atmosphere",Mathf.Clamp(strength,0,1));
    }

    private void Atmosphere(int realm,bool town,bool inkStyle)
    {
        bool dark = realm == 2;
        bool bone = dark && HuecoBoneArt;
        var sky = realm == 1 ? SocietySky() : new ShaderMaterial { Shader = new Shader { Code = """
            shader_type sky;
            uniform int realm;
            uniform bool town;
            uniform float ink_atmosphere : hint_range(0.0,1.0) = 1.0;
            uniform float evening;
            uniform float night;
            uniform float rain;
            uniform float morning;
            uniform sampler2D hueco_vista : source_color, filter_linear_mipmap, repeat_disable;
            uniform bool hueco_vista_enabled = false;
            uniform bool hueco_bone_art = false;
            float hash(vec2 p) {
                vec3 q = fract(p.xyx * vec3(.1031,.103,.0973));
                q += dot(q, q.yzx + 33.33);
                return fract((q.x+q.y)*q.z);
            }
            float cloud(vec2 p) {
                vec2 f = fract(p), k = floor(p);
                f = f*f*(3.-2.*f);
                return mix(mix(hash(k), hash(k+vec2(1,0)), f.x),
                    mix(hash(k+vec2(0,1)), hash(k+1.), f.x), f.y);
            }
            void sky() {
                vec3 d = EYEDIR;
                vec2 p = d.xz / max(.07,d.y+.1);
                float u = pow(max(0.,d.y),.55);
                if(realm == 2) {
                    COLOR = mix(vec3(.092,.15,.235),vec3(.003,.003,.012),smoothstep(0.,.66,u));
                    vec2 star = d.xz*390. + d.y*591.;
                    COLOR += smoothstep(.996,1.,hash(floor(star))) * step(length(fract(star)-.5),.16)*.48;
                    if(hueco_vista_enabled) {
                        // A distant painted horizon, not a fake terrain surface.
                        // Fold azimuth like Society's vista to avoid wrap seams.
                        // Reviewed source silhouette lies in its lower half:
                        // horizon v=.92, ~6-degree skyline around v=.55.
                        vec2 az=d.xz/max(.00001,length(d.xz));
                        float h=asin(clamp(d.y,-1.,1.));
                        float vista_u=.5+asin(clamp(az.x,-1.,1.))/PI;
                        float vista_v=.92-3.5*h;
                        vec4 distant=texture(hueco_vista,clamp(vec2(vista_u,vista_v),vec2(.001),vec2(.999)));
                        float coverage=smoothstep(-.055,-.01,h)*(1.-smoothstep(.135,.215,h));
                        COLOR=mix(COLOR,distant.rgb,distant.a*coverage*.65);
                    }
                    float r = length(d-normalize(vec3(.005,.32,-1.)));
                    COLOR += vec3(.48,.79,1.) * (.16*exp(-18.*abs(r-.085)) + .26*exp(-7.*r));
                    float drift=cloud(vec2(p.x*.8+TIME*.017,p.y*5.3));
                    COLOR+=vec3(.04,.088,.13)*smoothstep(.48,.89,drift)*(1.-smoothstep(.05,.27,d.y));
                    if(r < .085) {
                        COLOR = (1.6-.5*cloud(d.xy*37.))*vec3(.68,.89,1.);
                        if(length(d-normalize(vec3(.026,.35,-1.))) < .073) COLOR *= .053;
                    }
                    // Hueco ink: bottom horizon violet/blue depth and a thin
                    // lunar optical rim. Existing crescent disk, texture
                    // fallback and drift sample are unchanged; sky only.
                    if(ink_atmosphere > 0.0) {
                        float low_veil=smoothstep(-.035,.015,d.y)*(1.-smoothstep(.14,.29,d.y));
                        vec3 tinted=COLOR*vec3(.77,.72,1.20)+vec3(.025,.009,.049);
                        COLOR=mix(COLOR,tinted,.66*low_veil*ink_atmosphere);
                        float mist_edge=smoothstep(.50,.585,drift)*(1.-smoothstep(.66,.77,drift));
                        COLOR+=vec3(.043,.093,.158)*mist_edge*low_veil*ink_atmosphere;
                        float outer_moon=smoothstep(.085,.113,r);
                        float rim=exp(-65.*abs(r-.186));
                        float haze=exp(-19.*abs(r-.228));
                        COLOR+=vec3(.30,.66,.96)*(.19*rim+.095*haze)*outer_moon*ink_atmosphere;
                    }
                    if(hueco_bone_art) {
                        // Keep the authored crescent and one existing vista
                        // sample. Rebalance its icy cyan cast toward moon-ash,
                        // leaving a restrained violet horizon undertone.
                        float value=dot(COLOR,vec3(.2126,.7152,.0722));
                        COLOR=mix(COLOR,value*vec3(.99,.955,1.09),.73);
                        if(r<.085)COLOR=mix(COLOR,value*vec3(1.06,1.035,.94),.64);
                    }
                } else {
                    vec3 haze = vec3(.93,.96,.91);
                    vec3 high = vec3(.012,.106,.254);
                    if(town){
                        haze=mix(mix(vec3(.67,.86,1.),vec3(1.38,.49,.21),evening),vec3(.095,.14,.28),night);
                        high=mix(mix(vec3(.025,.22,.53),vec3(.18,.11,.34),evening),vec3(.005,.009,.045),night);
                        p.x+=TIME*.004;
                    }
                    COLOR = mix(haze, high, smoothstep(0.,.61,u));
                    float c = .51*cloud(p*1.6)+.24*cloud(p*4.3)+.16*cloud(p*9.1)+.06*cloud(p*20.)+.03*cloud(p*56.);
                    vec3 lit = vec3(.91,1.05,1.13);
                    if(town)lit=mix(mix(lit,vec3(1.56,.8,.5),evening),vec3(.068,.1,.21),night);
                    vec3 cloudshade = mix(vec3(.28,.45,.67),lit,smoothstep(.51,.67,c));
                    if(town){
                        vec3 shade=mix(mix(vec3(.34,.6,.82),vec3(.55,.27,.4),evening),vec3(.018,.026,.085),night);
                        cloudshade=mix(shade,lit,.14+.32*smoothstep(.53,.547,c)+.54*smoothstep(.61,.642,c));
                        vec2 cell=vec2(atan(d.x,d.z),d.y)*317.;
                        float star=step(.995,hash(floor(cell)))*(1.-smoothstep(.03,.3,length(fract(cell)-.5)));
                        COLOR+=night*star*smoothstep(.05,.32,d.y)*vec3(.74,.86,1.);
                    }
                    float openness = smoothstep(.04,.33,abs(d.x)+.14*cloud(p*3.));
                    COLOR = mix(COLOR, cloudshade, smoothstep(.49,.56,c)*smoothstep(.02,.16,d.y)*openness);
                    // Karakura ink: reuse the original moving cloud density
                    // for its painted contour and silver/warm upper rim.
                    // Sooty nights and rain suppress, not amplify, the accent.
                    if(town && ink_atmosphere > 0.0) {
                        float clear_air=(1.-.80*night)*(1.-.78*rain);
                        float cloud_zone=smoothstep(.025,.16,d.y)*openness;
                        float ink_edge=smoothstep(.49,.511,c)*(1.-smoothstep(.535,.555,c));
                        float rim_edge=smoothstep(.548,.567,c)*(1.-smoothstep(.60,.635,c));
                        vec3 edge_ink=mix(mix(vec3(.105,.223,.39),vec3(.24,.09,.29),evening),vec3(.024,.04,.10),night);
                        vec3 rim_color=mix(mix(vec3(.66,.87,1.06),vec3(1.42,.73,.31),evening),vec3(.24,.40,.68),night);
                        float strength=ink_atmosphere*clear_air*cloud_zone;
                        COLOR=mix(COLOR,edge_ink,.43*ink_edge*strength);
                        COLOR+=rim_color*.27*rim_edge*strength;
                    }
                    float sun = length(d-normalize(vec3(-.31+morning*.87,.33-evening*.22,-1.)));
                    COLOR += (1.-night)*vec3(1.,.73,.41)*(.28*exp(-5.*sun)+1.9*exp(-17.*sun)+step(sun,.043));
                    if(town){
                        float moon=length(d-normalize(vec3(-.24,.345,-1.)));
                        COLOR+=night*vec3(.68,.85,1.)*(.22*exp(-12.*moon)+1.6*(1.-smoothstep(.040,.042,moon)));
                        COLOR=mix(COLOR,vec3(.24,.32,.43)*(.68+c*.42)*(1.-.83*night),rain*.84);
                    }
                    if(town && ink_atmosphere > 0.0) {
                        // Broad atmospheric depth above the town skyline, not
                        // bright ground fog or a screen-space combat filter.
                        float horizon=smoothstep(.034,.085,d.y)*(1.-smoothstep(.13,.25,d.y));
                        vec3 air=mix(mix(vec3(.043,.072,.13),vec3(.17,.045,.027),evening),vec3(.018,.026,.065),night);
                        COLOR+=air*horizon*(1.-.82*rain)*ink_atmosphere;
                    }
                    float band = d.y+.14*sin(d.x*3.2)-.29;
                    if(!town && realm==0)COLOR += vec3(.04,.36,.44)*exp(-abs(band)*32.)*(.7+.25*sin(d.x*89.));
                    if(town && d.y<.19){
                        vec2 dir=normalize(d.xz);
                        float hills=.015+.113*cloud(dir*5.)+.019*cloud(dir*30.)+.005*cloud(dir*139.);
                        vec3 blue=mix(mix(vec3(.22,.41,.61),vec3(.39,.26,.38),evening),vec3(.014,.022,.065),night);
                        if(d.y<hills) COLOR=mix(haze,blue,.52);
                        if(d.y<.018+.059*cloud(dir*11.)+.009*cloud(dir*65.)) COLOR=mix(haze,blue,.79);
                        float towers=hash(floor(dir*232.));
                        if(d.y<.002+.031*towers){
                            COLOR=mix(blue,haze,.31+towers*.27);
                            COLOR+=night*vec3(.79,.39,.09)*step(.91,hash(floor(vec2(dir.x+d.z,d.y)*855.)));
                        }
                    }
                }
            }
            """ } };
        sky.SetShaderParameter("ink_atmosphere",inkStyle?1f:0f);
        if(realm!=1){
            sky.SetShaderParameter("realm", realm);
            sky.SetShaderParameter("town",town);
            sky.SetShaderParameter("hueco_bone_art",bone);
            if(dark && HuecoVista.Get().Texture is {} vista)
            {
                // ShaderMaterial owns a native copy of the parameter.
                // Release the temporary managed object Variant now, rather
                // than retaining an extra texture reference until GC.
                using var parameter=Variant.From(vista);
                sky.SetShaderParameter("hueco_vista",parameter);
                sky.SetShaderParameter("hueco_vista_enabled",true);
            }
        }
        AddChild(new WorldEnvironment { Environment = new Env
        {
            BackgroundMode = Env.BGMode.Sky, Sky = new Sky { SkyMaterial = sky },
            AmbientLightSource = Env.AmbientSource.Color,
            AmbientLightColor = new Color(bone ? "b0adbd" : dark ? "98a5ea" : "94bddc"),
            AmbientLightEnergy = bone ? .32f : dark ? .35f : .62f,
            FogEnabled = true, FogDensity = bone ? .0058f : dark ? .008f : .006f,
            FogHeight = 1.2f, FogHeightDensity = bone ? .047f : .094f,
            FogLightColor = new Color(bone ? "65616f" : dark ? "5476a1" : realm == 1 ? "ffd2b4" : "9dd8e4"),
            FogSkyAffect = 0f, GlowEnabled = true, GlowIntensity = .78f
        } });
        AddChild(new DirectionalLight3D
        {
            RotationDegrees = new(dark ? -36 : -34, -62, 0),
            LightColor = new Color(bone ? "fff1df" : dark ? "b7e5ff" : realm == 1 ? "ffd495" : "ffeed0"),
            LightEnergy = bone ? 1.15f : dark ? 1.26f : 2.23f, ShadowEnabled = true,
            DirectionalShadowMaxDistance = 67, ShadowBias = .045f
        });
        AddChild(new CpuParticles3D
        {
            Amount = 370, Lifetime = 13, Preprocess = 8, Position = new(0,10,0),
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new(31,6,31), Gravity = new(.06f,-.15f,.025f),
            Direction = new(1,-.35f,0), InitialVelocityMin = .55f, InitialVelocityMax = 1.7f,
            AngularVelocityMin = -170, AngularVelocityMax = 180,
            Mesh = new BoxMesh { Size = new(.105f,.024f,.061f), Material = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                AlbedoColor = new Color(bone ? "d9d5d3" : dark ? "acfaff" : "ffbed1")
            } }
        });
    }

    private void Ground(int realm,bool town)
    {
        if(town) RiverBanks();
        else if(eastFoothillTerrain) MountEastFoothillFloor();
        else if(huecoSandseaTerrain) MountHuecoSandseaFloor();
        else Collider(new(0,-1,0),new(2*Limit+8,2,2*Limit+8));
        var ground = realm == 1 ? new ShaderMaterial { Shader=GD.Load<Shader>("res://shaders/society_stone.gdshader") }
            : realm == 2 ? HuecoMoonGround()
            : new ShaderMaterial { Shader = new Shader { Code = """
            shader_type spatial;
            uniform int realm;
            uniform bool town;
            uniform float wet;
            uniform float dark;
            uniform bool karakura_painted_town = false;
            uniform bool karakura_rain_afterglow = false;
            uniform bool karakura_road_filtering = false;
            uniform float retained_film = 0.;
            uniform float retained_puddles = 0.;
            varying vec2 world;
            void vertex(){world = (MODEL_MATRIX*vec4(VERTEX,1.)).xz;}
            float random2(vec2 p){return fract(52.982*fract(dot(p,vec2(.06711,.00583))));}
            // Integrate the literal painted interval over a finite world-space
            // pixel footprint, instead of point sampling a hard comparison.
            float road_box(float x,float lo,float hi,float w){
                if(w<.0001) return x>=lo&&x<hi?1.:0.;
                return clamp((min(x+.5*w,hi)-max(x-.5*w,lo))/w,0.,1.);
            }
            float road_pulse_int(float x,float period,float fill){
                float k=floor(x/period);
                return k*fill+clamp(x-k*period,0.,fill);
            }
            float road_pulse(float x,float period,float fill,float w){
                if(w<.0001) return mod(x,period)<fill?1.:0.;
                return clamp((road_pulse_int(x+.5*w,period,fill)-road_pulse_int(x-.5*w,period,fill))/w,0.,1.);
            }
            // Across is a mirrored absolute road axis. Integrate both halves
            // across the centre seam without inventing or shifting stripes.
            float road_mirror_int(float x,float offset,float period,float fill){
                return sign(x)*(road_pulse_int(abs(x)+offset,period,fill)-road_pulse_int(offset,period,fill));
            }
            float road_mirror_pulse(float x,float offset,float period,float fill,float w){
                if(w<.0001) return mod(abs(x)+offset,period)<fill?1.:0.;
                return clamp((road_mirror_int(x+.5*w,offset,period,fill)-road_mirror_int(x-.5*w,offset,period,fill))/w,0.,1.);
            }
            float road_union(float a,float b){return a+b-a*b;}
            float road_sinc(float x){return abs(x)<.0001?1.:sin(x)/x;}
            void fragment(){
                vec2 p = world;
                float r = length(p);
                vec2 q = abs(p);
                float x = min(q.x,q.y), z = max(q.x,q.y);
                float grain = random2(floor(p*29.))-.5;
                vec3 col;
                bool painted_lane=false;
                float gloss_film=0., gloss_puddles=0.;
                float spacing=karakura_rain_afterglow ? fwidth(p.x)+fwidth(p.y) : 0.;
                vec2 road_footprint=karakura_road_filtering?fwidth(p):vec2(0.);
                if(town){
                    vec2 road = abs(mod(p+64.,128.)-64.);
                    float across=min(road.x,road.y), along=max(road.x,road.y);
                    float channel=abs(p.x-256.);
                    if(channel<26. && road.y>8. && abs(p.y)<1088.) discard;
                    if(channel<26.) { across=road.y; along=64.-channel; }
                    // Use the underlying unfurled axis derivatives rather
                    // than fwidth(abs/mod/min) across folded road seams.
                    bool across_x=channel>=26.&&road.x<=road.y;
                    float aw=across_x?road_footprint.x:road_footprint.y;
                    float lw=across_x?road_footprint.y:road_footprint.x;
                    painted_lane=karakura_painted_town&&across<8.;
                    bool protective_mark=false;
                    float mark_coverage=0.;
                    if(karakura_road_filtering&&across<8.)
                        grain*=1.-smoothstep(.017,.085,max(road_footprint.x,road_footprint.y));
                    float weather=0.;
                    if(painted_lane)
                        weather=(sin(.31*p.x+.17*p.y)+.55*sin(.63*p.x-.49*p.y))/1.55*
                            (1.-smoothstep(.08,.75,fwidth(p.x)+fwidth(p.y)));
                    vec2 grid=abs(fract(p*1.25)-.5);
                    float gap=smoothstep(.46,.5,max(grid.x,grid.y))*(1.-smoothstep(.01,.17,fwidth(p.x)+fwidth(p.y)));
                    col=vec3(.43,.41,.38)*(.95-.19*gap+.08*grain);
                    if(across<=5.){
                        float wheel=abs(abs(across-2.4)-.78);
                        col=painted_lane
                            ?vec3(.118,.135,.151)*(1.+.10*grain-.09*(1.-smoothstep(.09,.48,wheel)))
                            :vec3(.12,.14,.176)*(1.+.16*grain-.09*(1.-smoothstep(.09,.48,wheel)));
                        col*=painted_lane?.95+.05*random2(floor(p/4.))+.042*weather:.935+.065*random2(floor(p/4.));
                        // Exact original white/yellow marking masks. The
                        // experimental chalk pigment is worn, not erased.
                        if(karakura_road_filtering){
                            float zebra=road_box(along,5.8,8.9,lw)*road_box(across,-4.48,4.48,aw)*
                                road_mirror_pulse(across,.31,.85,.55,aw);
                            float edge=road_box(along,5.,128.,lw)*road_box(across,4.57,4.73,aw);
                            float stop=road_box(along,9.86,10.14,lw)*road_box(across,-4.66,4.66,aw);
                            float white=road_union(road_union(zebra,edge),stop);
                            float yellow=road_box(along,10.,128.,lw)*road_box(across,-.072,.072,aw)*
                                road_pulse(along,4.,2.5,lw);
                            vec3 white_paint=painted_lane?vec3(.60,.584,.54)*(.94+.07*grain+.052*weather):vec3(.81,.8,.74)*(.94+.12*grain);
                            vec3 yellow_paint=painted_lane?vec3(.77,.48,.12):vec3(.98,.58,.11);
                            col=mix(mix(col,yellow_paint,yellow),white_paint,white);
                            mark_coverage=road_union(white,yellow);
                        }else if((along>5.8 && along<8.9 && across<4.48 && mod(across+.31,.85)<.55)
                            || (along>=5. && abs(across-4.65)<.08)
                            || (abs(along-10.)<.14 && across<4.66)){
                            protective_mark=true;
                            col=painted_lane?vec3(.60,.584,.54)*(.94+.07*grain+.052*weather):vec3(.81,.8,.74)*(.94+.12*grain);
                        }else if(along>10. && across<.072 && mod(along,4.)<2.5){
                            protective_mark=true;
                            col=painted_lane?vec3(.77,.48,.12):vec3(.98,.58,.11);
                        }
                        vec2 drain=vec2(across-3.7,mod(along+1.,24.)-12.);
                        if(karakura_road_filtering){
                            float dist=length(drain);
                            float dw=dist<.001?max(aw,lw):(abs(drain.x)*aw+abs(drain.y)*lw)/dist;
                            float cover=road_box(dist,-.43,.43,dw);
                            float rib=road_pulse((drain.x+drain.y)*11.-.45,1.,.55,11.*(aw+lw));
                            float rim=1.-road_box(dist,-.31,.31,dw);
                            col=mix(col,vec3(.06,.075,.096)*(.7+.35*rib+rim*.8),cover);
                            mark_coverage=road_union(mark_coverage,cover);
                        }else if(length(drain)<.43){
                            protective_mark=true;
                            float rib=step(.45,fract((drain.x+drain.y)*11.));
                            col=vec3(.06,.075,.096)*(.7+.35*rib+step(.31,length(drain))*.8);
                        }
                    }else if(across<5.26)col=painted_lane?vec3(.60,.60,.58):vec3(.7,.71,.73);
                    else if(across<8.){
                        col=painted_lane?vec3(.45,.395,.34)*(1.-.27*gap+.06*grain+.035*weather):
                            vec3(.49,.42,.345)*(1.-.27*gap+.09*grain);
                        if(p.x < -64.)col*=vec3(.95,.88,.86);
                        if(p.y < -64.)col*=vec3(.89,.96,1.15);
                        if(karakura_road_filtering){
                            float tactile=road_union(road_box(across,6.23,6.57,aw),
                                road_box(along,6.15,6.55,lw)*road_box(across,-6.4,6.4,aw));
                            // True box average of the same source fine rib sine.
                            float rib=sin(120.*across)*road_sinc(60.*aw);
                            col=mix(col,(painted_lane?vec3(.78,.49,.12):vec3(.97,.6,.12))*(.91+.09*rib),tactile);
                            mark_coverage=road_union(mark_coverage,tactile);
                        }else if(abs(across-6.4)<.17 || (along>6.15 && along<6.55 && across<6.4)){
                            protective_mark=true;
                            col=(painted_lane?vec3(.78,.49,.12):vec3(.97,.6,.12))*(.91+.09*sin(120.*across));
                        }
                    }else if(channel<56.)col=vec3(.32,.49,.17)*(1.+.16*grain);
                    if(across<8.){
                        float lights=exp(-.31*abs(across-5.7)-.22*abs(mod(along+4.,16.)-8.));
                        if(karakura_rain_afterglow && retained_film>0.){
                            // Low-frequency, world-anchored drainage basins. At
                            // distance merge into the mean coverage, not moving
                            // noisy sparkle. Only the same original lane pixels.
                            float field=.47*sin(.78*p.x+.33*p.y)+.31*cos(.92*p.y-.41*p.x)
                                +.22*sin(1.77*p.x-1.39*p.y);
                            float gutter=smoothstep(2.8,4.6,across);
                            float basin=smoothstep(.32,.68,field+.16*gutter);
                            basin=mix(basin,.17, smoothstep(.25,1.75,spacing));
                            float absorption=across<=5. ? 1. : .44;
                            float pigment=karakura_road_filtering?mix(1.,.32,mark_coverage):(protective_mark ? .32 : 1.);
                            gloss_film=retained_film*absorption*pigment;
                            gloss_puddles=retained_puddles*basin*(across<=5. ? 1. : 0.)*pigment;
                            col*=1.-.24*gloss_film-.12*gloss_puddles;
                            // Dielectric roughness below catches only existing
                            // sky/light. No invented object reflection or new
                            // screen sample. Preserve original dry lamp wash.
                            EMISSION=dark*lights*.09*vec3(1.,.53,.22);
                        }else{
                            float patch=sin(3.7*p.x+.63*sin(5.4*p.y))+cos(p.y*4.2+p.x*.92)+.55*sin(p.x*8.6-p.y*11.);
                            float shimmer=wet*smoothstep(-1.4,.4,patch+grain);
                            col*=1.-.33*wet;
                            EMISSION=vec3(.056,.09,.146)*shimmer*(1.-.63*dark)+
                                dark*lights*(.09+shimmer*.27)*vec3(1.,.53,.22);
                        }
                    }
                }else if(realm==2){
                    float wind = p.x + sin(p.y*.62+sin(p.x*.4)) + p.y*.4;
                    float ripple = sin(wind*9.+cos(wind*3.))*(1.-smoothstep(.0,.18,fwidth(wind)));
                    float sweep=sin(.19*p.y+sin(p.x*.08)+cos(p.y*.07));
                    col=vec3(.8,.84,.94)*(.95+.04*ripple+.05*sin(wind*.61)+grain*.09+.069*sweep);
                    col+=vec3(.075,.14,.16)*smoothstep(.46,.94,sweep);
                    if(abs(p.x)<66. && p.y < -109. && p.y > -244.){
                        vec2 seam=abs(fract(p/4.)-.5);
                        col=vec3(.68,.72,.85)*(.89+.09*random2(floor(p/4.))-.27*smoothstep(.49,.5,max(seam.x,seam.y)));
                    }
                } else {
                    vec2 tile = p*vec2(.69,1.38);
                    tile.x += .5*mod(floor(tile.y),2.);
                    vec2 edge = abs(fract(tile)-.5);
                    vec2 seam = smoothstep(vec2(.49)-fwidth(tile)*.5,vec2(.49)+fwidth(tile)*.5,edge);
                    float mortar = max(seam.x,seam.y)*(1.-smoothstep(10.,46.,r));
                    col = vec3(.274,.317,.343);
                    col *= (.91+random2(floor(tile))*.13-.31*mortar+.067*grain);
                    if(abs(r-15.)<.48 || abs(r-13.9)<.092 || abs(r-4.)<.08 || abs(r-9.)<.21 || abs(r-9.44)<.038)
                        col*=vec3(.5,.54,.58);
                    if(abs(r-9.)<.117 && mod(atan(p.y,p.x)*15.279,1.)<.83) col=vec3(.64,.39,.16);
                    if(abs(z-9.)+x<.46) col = vec3(.11,.16,.19);
                    if(abs(z-9.)+x<.27) col = vec3(.84,.52,.18);
                    if(abs(r-15.)<.066) col = vec3(.91,.62,.28);
                    if(z>80.) x=min(abs(mod(p.x+64.,128.)-64.),abs(mod(p.y+64.,128.)-64.));
                    if(realm==0 && z>16. && x<5.){
                        col = vec3(.14,.16,.20)*(1.+.12*grain);
                        if((z<19.3 && x<4.45 && mod(x+.31,.84)<.62) || abs(x-4.64)<.077 || abs(z-20.)<.14)
                            col = vec3(.87,.85,.76);
                        else if(x<.08 && mod(z,4.)<2.5) col=vec3(.99,.61,.15);
                    }
                }
                float windshade=.5+.19*sin(p.x*.83+cos(p.y*.51))+.23*cos(p.y*.36+p.x*.26);
                ALBEDO = col*(painted_lane?.91+.12*windshade:.84+.24*windshade);
                ROUGHNESS = realm==2 ? .94 : .47+.45*windshade-.31*wet;
                if(gloss_film>0.){
                    // Dry, painted and other realm paths above remain exact.
                    ROUGHNESS=mix(mix(.47+.45*windshade,.34,gloss_film),.13,gloss_puddles);
                    SPECULAR=mix(.5,.57,gloss_puddles);
                }
            }
            """ } };
        if(realm==2)
        {
            ground.SetShaderParameter("hueco_moon_art",true);
            ground.SetShaderParameter("hueco_bone_art",HuecoBoneArt);
            ground.SetShaderParameter("hueco_moonlit_depth",moonlitDepth);
        }
        else if(realm!=1){
            ground.SetShaderParameter("realm",realm);
            ground.SetShaderParameter("town",town);
            ground.SetShaderParameter("karakura_painted_town",paintedTown);
            ground.SetShaderParameter("karakura_rain_afterglow",rainAfterglow);
            ground.SetShaderParameter("karakura_road_filtering",karakuraRoadFiltering);
            ground.SetShaderParameter("retained_film",0f);
            ground.SetShaderParameter("retained_puddles",0f);
        }
        realmGround=ground;
        if(town)townGround=ground;
        if(eastFoothillTerrain) MountEastFoothillSurface(ground);
        else if(huecoSandseaTerrain) MountHuecoSandseaSurface(ground);
        else AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new(2*Limit+260,2*Limit+260), Material = ground } });
    }

    // Only Hueco instantiates this shader. Keep town/Society source and
    // render inputs unchanged; the original desert math is the A/B control.
    private static ShaderMaterial HuecoMoonGround() => new() { Shader = new Shader { Code = """
        shader_type spatial;
        uniform bool hueco_moon_art = true;
        uniform bool hueco_bone_art = false;
        uniform bool hueco_moonlit_depth = false;
        varying vec2 world;
        varying vec3 world_ground_normal;
        void vertex(){
            world=(MODEL_MATRIX*vec4(VERTEX,1.)).xz;
            world_ground_normal=normalize(MODEL_NORMAL_MATRIX*NORMAL);
        }
        float random2(vec2 p){return fract(52.982*fract(dot(p,vec2(.06711,.00583))));}
        void fragment(){
            vec2 p=world;
            float grain=random2(floor(p*29.))-.5;
            float wind=p.x+sin(p.y*.62+sin(p.x*.4))+p.y*.4;
            float ripple=sin(wind*9.+cos(wind*3.))*(1.-smoothstep(.0,.18,fwidth(wind)));
            float sweep=sin(.19*p.y+sin(p.x*.08)+cos(p.y*.07));
            // The pre-change shader's exact desert palette.
            vec3 col=vec3(.8,.84,.94)*(.95+.04*ripple+.05*sin(wind*.61)+grain*.09+.069*sweep);
            col+=vec3(.075,.14,.16)*smoothstep(.46,.94,sweep);
            if(abs(p.x)<66. && p.y < -109. && p.y > -244.){
                // Unchanged existing pale court/terrace tile colors.
                vec2 seam=abs(fract(p/4.)-.5);
                col=vec3(.68,.72,.85)*(.89+.09*random2(floor(p/4.))-.27*smoothstep(.49,.5,max(seam.x,seam.y)));
            }else if(hueco_moon_art){
                vec3 n=normalize(world_ground_normal);
                // Same world-space direction as the crescent in Atmosphere.
                vec3 moon=normalize(vec3(.005,.32,-1.));
                float relief=dot(n,moon)-moon.y;
                float face=smoothstep(.018,.26,relief);
                float lee=smoothstep(.024,.27,-relief);
                vec3 sand=mix(vec3(.57,.63,.75),vec3(.84,.88,.97),face*.88);
                sand-=vec3(.078,.084,.094)*lee;
                float approach=smoothstep(17.,30.,-p.y)*(1.-smoothstep(97.,109.,-p.y));
                float lane=(1.-smoothstep(3.4,10.1,abs(p.x+.68*sin(p.y*.065))))*
                    approach*(1.-smoothstep(.025,.16,1.-max(n.y,0.)));
                sand=mix(sand,vec3(.82,.86,.95),lane*.40);
                float depth=smoothstep(52.,108.,-p.y)*(1.-lane)*(1.-face);
                sand=mix(sand,vec3(.49,.57,.73),depth*.16);
                col=sand*(.96+.025*ripple+.032*sin(wind*.61)+grain*.04+.037*sweep);
                col+=vec3(.028,.050,.070)*smoothstep(.57,.95,sweep);
            }
            bool court=abs(p.x)<66. && p.y < -109. && p.y > -244.;
            bool quiet_sand=hueco_moonlit_depth && hueco_moon_art && hueco_bone_art && !court;
            if(hueco_moon_art && hueco_bone_art){
                if(court){
                    // The existing court seams stay the same geometry.
                    float value=dot(col,vec3(.2126,.7152,.0722));
                    col=mix(col,value*vec3(1.035,1.008,.975),.79);
                }else{
                    vec3 n=normalize(world_ground_normal);
                    vec3 moon=normalize(vec3(.005,.32,-1.));
                    float relief=dot(n,moon)-moon.y;
                    float warm=smoothstep(.015,.25,relief);
                    float lee=smoothstep(.022,.31,-relief);
                    // Powdered bone, not blue ice. Broad leeward ink and
                    // ivory crests follow the actual existing dune normal.
                    vec3 sand=mix(vec3(.615,.595,.56),vec3(.85,.825,.78),warm);
                    sand=mix(sand,vec3(.37,.355,.39),lee*.52);
                    float broad=sin(.23*p.x+.16*p.y+1.3*sin(p.y*.093)+.7*cos(p.x*.075));
                    float field=sin(.079*p.x-.052*p.y+sin(p.y*.034));
                    // Medium transverse windrows and near asymmetric grains;
                    // world-space phases are continuous on flat/dune seams.
                    // Derivative attenuation eliminates distant alias stripes.
                    float axis=p.x*.92+p.y*.38+1.55*sin(p.y*.105)+.62*sin(p.x*.174);
                    float phase=axis*7.7+1.35*sin(p.y*.47+p.x*.19);
                    float width=max(.001,fwidth(phase));
                    float neargrain=1.-smoothstep(.42,2.55,width);
                    float dune_ripple=sin(phase)+.20*sin(phase*2.+.6);
                    float rib=sin(axis*1.95+.83*sin(p.y*.22));
                    float rib_fade=1.-smoothstep(.35,2.1,fwidth(axis*1.95));
                    // Preserve the broad landform and navigable lane; let the
                    // character silhouette outrank the repeating windrows.
                    // Same existing derivative estimates and world phases.
                    float bands=quiet_sand
                        ?.032*neargrain*dune_ripple+.029*rib_fade*rib+.055*broad+.037*field
                        :.10*neargrain*dune_ripple+.082*rib_fade*rib+.062*broad+.041*field;
                    float speckle=grain*.045*(1.-smoothstep(.06,.31,fwidth(p.x)+fwidth(p.y)));
                    if(quiet_sand)speckle*=.78;
                    col=sand*(.96+bands+speckle);
                    float approach=smoothstep(17.,30.,-p.y)*(1.-smoothstep(97.,109.,-p.y));
                    float lane=(1.-smoothstep(3.4,10.1,abs(p.x+.68*sin(p.y*.065))))*
                        approach*(1.-smoothstep(.025,.16,1.-max(n.y,0.)));
                    // Quiet navigational value, not a painted road or wall.
                    col=mix(col,vec3(.76,.74,.70)*(.97+(quiet_sand?.012:.035)*neargrain*dune_ripple),lane*.22);
                }
            }
            float windshade=.5+.19*sin(p.x*.83+cos(p.y*.51))+.23*cos(p.y*.36+p.x*.26);
            ALBEDO=col*(quiet_sand?.91+.12*windshade:.84+.24*windshade);
            ROUGHNESS=hueco_bone_art && hueco_moon_art ? .98 : .94;
        }
        """ } };

    private void Collider(Vector3 center, Vector3 size)
    {
        var collider = new CollisionShape3D
        {
            Shape = DistrictStaticBox(size), Transform = new(_district, _district*center)
        };
        _solid.AddChild(collider);
        DistrictStaticBoxForQa(_solid,collider);
    }
    partial void DistrictStaticBoxForQa(StaticBody3D owner,CollisionShape3D collider);

    private void Piece(int type, Vector3 p, Vector3 size, string color, Basis rotation)
    {
        var pose = new Transform3D(_district * rotation * Basis.FromScale(size), _district*p);
        _instances[type].Add((pose, new Color(color).SrgbToLinear()));
    }

    private void Box(float x,float y,float z,float w,float h,float d,string color,bool solid = false,float pitch = 0)
    {
        Piece(0,new(x,y,z),new(w,h,d),color,new Basis(Vector3.Right,pitch));
        if (solid) Collider(new(x,y,z),new(w,h,d));
    }

    private void Line(Vector3 a, Vector3 b, float width, string color)
    {
        var delta = b-a;
        Piece(1,(a+b)/2,new(width,delta.Length(),width),color,new Basis(new Quaternion(Vector3.Up,delta.Normalized())));
    }

    private void Bush(Vector3 p,Vector3 size,string color) => Piece(2,p,size,color,new Basis(Vector3.Up,Range(0,6)));

    private void Flush(bool coreArchitecture=false)
    {
        for(int k=0;k<_instances.Length;k++)
        {
            var source = _instances[k];
            if(source.Count==0) continue;
            PrimitiveMesh shape=districtBoxCache&&k==0&&townGround!=null
                ? (districtWallBox??=new BoxMesh{Material=WallFinish()})
                : StreamedDistrictPrimitive(k);
            bool coreBoxes=coreArchitecture&&k==0;
            if(coreBoxes&&coreSpatialBoxes)
            {
                // Geometry is already authored in world space. Keep every
                // box whole, including anything spanning the quadrant seam;
                // only its centre assigns ownership. One existing opaque mesh
                // and material are shared by all nonempty groups.
                var quadrants=new List<(Transform3D Pose,Color Tint)>[] {[],[],[],[]};
                foreach(var row in source)
                {
                    int q=(row.Pose.Origin.X>=0?1:0)+(row.Pose.Origin.Z>=0?2:0);
                    quadrants[q].Add(row);
                }
                for(int q=0;q<quadrants.Length;q++)
                    if(quadrants[q].Count!=0)SubmitDistrictBatch(shape,quadrants[q],coreBoxes,q);
            }
            else SubmitDistrictBatch(shape,source,coreBoxes);
            source.Clear();
        }
    }

    private PrimitiveMesh MakeDistrictPrimitive(int k)
    {
        PrimitiveMesh shape = k switch {
            1 => new CylinderMesh { Height=1, RadialSegments=7, Rings=0 },
            2 or 9 => new SphereMesh { Height=1, Radius=.5f, RadialSegments=10, Rings=5 },
            3 => new CylinderMesh { Height=1, RadialSegments=4, Rings=0, TopRadius=.21f },
            4 => new CylinderMesh { Height=1, RadialSegments=5, Rings=0, TopRadius=.5f, BottomRadius=.012f },
            5 => new CylinderMesh { Height=1, RadialSegments=3, Rings=0, TopRadius=0, BottomRadius=.5f },
            _ => new BoxMesh()
        };
        var material = new StandardMaterial3D { VertexColorUseAsAlbedo=true, Roughness=.89f };
        if(k==6)
        {
            material.ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded;
            material.EmissionEnabled=true;
            material.Emission=new Color("6dfff4");
            material.EmissionEnergyMultiplier=3.2f;
        }
        if(k==5)
        {
            _leaves ??= new ShaderMaterial { Shader = new Shader { Code = """
                shader_type spatial;
                render_mode world_vertex_coords, diffuse_lambert_wrap, specular_disabled;
                void vertex() {
                    vec3 root = MODEL_MATRIX[3].xyz;
                    float bend = max(0.,VERTEX.y-root.y+.15);
                    float breeze = sin(root.x*1.54+root.z*.82+TIME*2.)+.35*sin(3.5*TIME-root.z*2.4);
                    VERTEX.x += bend*breeze*.18;
                    VERTEX.z += bend*.065*sin(TIME+root.y);
                    NORMAL = normalize(NORMAL+vec3(0.,1.45,0.));
                }
                void fragment() {
                    ALBEDO = COLOR.rgb;
                    BACKLIGHT = COLOR.rgb * .32;
                }
                """ } };
            shape.Material=_leaves;
        }
        else if(region==1 && k is 0 or 1 or 3 or 7) shape.Material=SocietyFinish(k);
        else if(region==2 && HuecoBoneArt && k is 0 or 1 or 4)shape.Material=HuecoBoneStone();
        else if(k==2 && (water!=null||region==1)) shape.Material=TownFoliage();
        else if(k==9)shape.Material=PaperFinish();
        else if(k==7)shape.Material=LanternFinish();
        else if(k==8)shape.Material=WindowFinish();
        else if(k==0 && townGround!=null)shape.Material=WallFinish();
        else shape.Material = material;
        return shape;
    }

    // Unimplemented in the game assembly; the disposable native test
    // observes the actual setter submissions, not Dummy GPU readback.
    partial void SpatialBoxSubmittedForQa(MultiMeshInstance3D node,
        List<(Transform3D Pose,Color Tint)> source,bool coreBoxes);

    // QA-only original instance setter capture; erased in shipping.
    partial void SteelwaterSubmittedForQa(MultiMeshInstance3D node,List<(Transform3D Pose,Color Tint)> source);

    private MultiMeshInstance3D SubmitDistrictBatch(PrimitiveMesh shape,List<(Transform3D Pose,Color Tint)> source,
        bool coreBoxes,int quadrant=-1,Node3D? renderOwner=null)
    {
        var group=new MultiMesh
        {
            TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
            UseColors=true,Mesh=shape,InstanceCount=source.Count
        };
        for(int i=0;i<source.Count;i++)
        {
            group.SetInstanceTransform(i,source[i].Pose);
            group.SetInstanceColor(i,source[i].Tint);
        }
        var node=new MultiMeshInstance3D{Multimesh=group};
        if(quadrant>=0)
        {
            var meshBounds=shape.GetAabb();
            Aabb bounds=source[0].Pose*meshBounds;
            for(int i=1;i<source.Count;i++)bounds=bounds.Merge(source[i].Pose*meshBounds);
            node.CustomAabb=bounds.Grow(.02f);
            node.Name=$"KarakuraCoreOpaque{quadrant}";
        }
        (renderOwner??_solid).AddChild(node);
        SpatialBoxSubmittedForQa(node,source,coreBoxes);
        SteelwaterSubmittedForQa(node,source);
        return node;
    }

    // Split bronze astrolabe held aloft by the fragments of a ruined mountaintop.
    private void SkyRuins()
    {
        var center = new Vector3(0,18,-61);
        var tilt = new Basis(Vector3.Right,-.28f)*new Basis(Vector3.Up,.37f);
        for(int tier=0;tier<3;tier++)
        {
            float radius=11.5f-tier*1.87f;
            int count=72-tier*12;
            for(int i=0;i<count;i++)
            {
                float angle=Mathf.Tau*i/count;
                var spin=tilt*new Basis(Vector3.Back,angle);
                float thickness=tier==0 ? 1.45f : .42f;
                float length=Mathf.Tau*radius/count;
                float shift=0;
                if(tier==0 && (i is >= 7 and <= 12 or >=34 and <=40 or >=51 and <=53)) continue;
                if(tier==1 && (i%18)<6) continue;
                if(tier!=2 && i%11==2) shift=Range(.24f,1.1f);
                Vector3 At(float r,float depth) => center+spin*new Vector3(r+shift,0,depth);
                Piece(0,At(radius,0),new(thickness,length*.96f,.86f),tier==0?"1b3347":"b18351",spin);
                Piece(6,At(radius,.46f),new(.156f,length*.93f,.03f),"78f9ef",spin);
                if(tier==0)
                {
                    Piece(0,At(radius+.48f,.46f),new(.096f,length,.085f),"eec37c",spin);
                    if(i%6==0)
                    {
                        Piece(0,At(radius+.36f,.65f),new(2.8f,.56f,.47f),"a08359",spin);
                        Piece(6,At(radius+.36f,.91f),new(1.94f,.105f,.05f),"dcfff4",spin);
                    }
                }
            }
        }
        // Narrow fracture in the center lets the sky shine through the spire.
        for(int sign=-1;sign<=1;sign+=2)
        {
            var axis = new Basis(Vector3.Back,-.16f);
            var core = center+axis*new Vector3(sign*1.34f,0,0);
            Piece(4,core+axis*new Vector3(0,-3,0),new(3.3f,6,4),"122740",axis);
            Piece(4,core+axis*new Vector3(0,3,0),new(3.3f,6,4),"256071",axis*new Basis(Vector3.Right,Mathf.Pi));
            Piece(6,core+axis*new Vector3(0,0,1.66f),new(.19f,4.7f,.11f),"87f9ed",axis);
        }
        Piece(6,center,new(.155f,33,.13f),"77ffff",new Basis(Vector3.Back,-.16f));
        for(int n=0;n<63;n++)
        {
            float a=Range(0,Mathf.Tau), r=Range(10,18);
            Vector3 pos=center+tilt*new Vector3(r*Mathf.Cos(a),r*Mathf.Sin(a),Range(-3,3));
            float w=n%8==0? Range(1.3f,2.9f) : Range(.19f,.87f);
            Piece(4,pos,new(w,w*1.92f,w),Pick("203645","3a6165","2c4957"),new Basis(Vector3.Back,Range(-1,1)));
        }
        for(int s=-1;s<=1;s+=2)
        {
            for(int n=0;n<3;n++)
            {
                var highland=new Vector3(s*(20+n*18),23+s*5+n*3,-72-n*11);
                for(int j=-1;j<=1;j++)
                {
                    Vector3 ruin=highland+new Vector3(j*2.4f,0,1);
                    float rise=Range(2.4f,6.4f);
                    Box(ruin.X,ruin.Y+rise*.5f,ruin.Z,1.24f,rise,1.67f,"1e3648");
                    Box(ruin.X,ruin.Y+rise,ruin.Z,1.4f,.23f,1.8f,"d1a96c");
                }
                for(int j=0;j<16;j++)
                {
                    float height=Range(3,13);
                    Vector3 rim=highland+new Vector3(Range(-6,6),Range(-1,1),Range(-4,4));
                    Piece(4,rim-Vector3.Up*height*.5f,new(5,height,5),Pick("14273c","344962","27434b"),new Basis(Vector3.Back,Range(-.18f,.18f)));
                    Bush(rim,new(5,1.36f,5),"3c8a7a");
                    if(j%4==0) Piece(6,rim-Vector3.Up*8,new(.095f,16,.08f),"96f9ff",Basis.Identity);
                }
            }
        }
    }

    private void Garden()
    {
        // Build low sweeps of wildflowers along the perimeter, leaving every road open.
        for(int cluster=0;cluster<19;cluster++)
        {
            float theta=Range(.43f,1.14f);
            float r=Range(13,18);
            Vector3 origin=new(Mathf.Cos(theta)*r,0,-Mathf.Sin(theta)*r);
            Bush(origin,new(2.74f,.45f,2.42f),"25584c");
            for(int n=0;n<72;n++)
            {
                Vector3 basePos=origin+new Vector3(Range(-1.58f,1.58f),0,Range(-1.48f,1.48f));
                var rot=new Basis(Vector3.Up,Range(0,Mathf.Tau))*new Basis(Vector3.Back,Range(0,1.13f));
                float h=Range(.33f,1.02f);
                var tip=rot*Vector3.Up*h;
                Piece(5,basePos+tip*.5f,new(.18f,h,.14f),Pick("298577","3c9973","478150","69b990","b1ce73"),rot);
                if(n%6==0) Bush(basePos+tip,new(.2f,.13f,.23f),Pick("fff7be","86ecff","eeaeeb","a894ff"));
            }
        }
        // Petal drifts and tufts on the paving, without collision.
        for(int i=0;i<95;i++)
        {
            float r=Range(6,14),angle=Range(.13f,1.36f);
            var p=new Vector3(Mathf.Cos(angle)*r,.009f,-Mathf.Sin(angle)*r);
            Piece(0,p,new(.057f,.006f,Range(.09f,.21f)),Pick("fad3dd","ee97ad","ffdae4"),new Basis(Vector3.Up,i));
        }
    }

    private void Cherry(float x,float z,bool pink)
    {
        Line(new(x,0,z),new(x,3.5f,z),.54f,Wood);
        Collider(new(x,1.6f,z),new(.55f,3.2f,.55f));
        for(int i=0;i<8;i++)
        {
            var end = new Vector3(x+Mathf.Cos(i*2.4f)*2,Range(4,6.5f),z+Mathf.Sin(i*2.4f)*1.7f);
            Line(new(x,2.6f,z),end,.22f,Wood);
            Bush(end,new(3.8f,2.2f,3.7f),pink ? "9e517c":"317d67");
            for(int n=0;n<12;n++)
                Bush(end+new Vector3(Range(-1.65f,1.65f),Range(.18f,1.52f),Range(-1.45f,1.45f)),
                    new(1.76f,1.18f,1.74f),pink ? Pick("ffa9be","ffc6d6","fa91bb") : Pick("76b45d","9eca5b","539760"));
            for(int n=0;n<54;n++)
            {
                var rot=new Basis(Vector3.Up,Range(0,6.3f))*new Basis(Vector3.Back,Range(.4f,2.6f));
                var offset=rot*Vector3.Up;
                Piece(5,end+new Vector3(offset.X*2.34f,.63f+offset.Y*1.35f,offset.Z*2.34f),
                    new(.53f,.53f,.57f),pink?Pick("f78ca8","ffb9cc","d47295","ffdade"):Pick("5da354","92c965"),rot);
            }
        }
    }

    private void Town(int side)
    {
        for(int n=-5;n<=5;n++)
        {
            if(n==0)continue;
            float h = side==0 && Mathf.Abs(n)<3 ? Range(4,10) : Range(16,35), x=n*13, z=Range(-107,-92);
            Box(x,h/2,z,12,h,11,Pick("7496af","667c99","aec3cc"),true);
            Box(x,h,z,7,5,6,Tile);
            Line(new(x,h,z),new(x,h+8,z),.24f,Ink);
            for(int j=3;j<h-2;j+=3) Box(x,j,z+5.52f,10,1.2f,.13f,"304566");
        }
        for(int s=-1;s<=1;s+=2)
        {
            for(int n=0;n<5;n++)
            {
                float z = -24-12*n;
                if(n==0) Shop(13*s,z,_rng.Next(2,4));
                else
                {
                    var district = _district;
                    _district *= new Basis(Vector3.Up,-s*Mathf.Pi*.5f);
                    Shop(s*z,-13,_rng.Next(2,5));
                    _district = district;
                }
                for(int i=0;i<n;i++)
                    Shop((25+12*i)*s,z,_rng.Next(3,7),false);
                if (s==1) Shop(-z,z,4,false);
                if(n%2==0) Cherry(6.9f*s,z+3,false);
                float x=6.35f*s;
                Line(new(x,0,z),new(x,10,z),.19f,Tile);
                Line(new(x,6,z),new(x-s*1.4f,6.45f,z),.105f,Ink);
                Box(x-s*1.6f,6.42f,z,.94f,.15f,.42f,"faf6d6");
                Box(x,9.35f,z,2.1f,.15f,.15f,Ink);
                if(n==4) continue;
                for(int wire=-1;wire<=1;wire++)
                {
                    float u=x+wire*.86f;
                    Vector3 Wire(int t) => new(u,9.46f-.68f*Mathf.Sin(t*Mathf.Pi/8),z-t*1.5f);
                    for(int t=0;t<8;t++) Line(Wire(t),Wire(t+1),.035f,Ink);
                }
            }
            if(s<0) continue; // Adjacent district owns the other corner.
            // Diagonal corner garden with a long bench.
            Cherry(s*15,-15,true);
            Box(s*15,.32f,-15,3.5f,.64f,2.6f,Tile,true);
            for(int j=-2;j<=2;j++) Bush(new(s*15+j*.8f,.82f,-14.5f),new(1.4f,1,1.7f),"52945c");
            Box(s*16,.5f,-12.45f,3.5f,.17f,.75f,"af6748");
            Box(s*16,1,-12.8f,3.5f,.44f,.1f,"af6748");
            foreach(int leg in new[]{-1,1}) Box(s*16+leg,.24f,-12.45f,.15f,.48f,.62f,Ink);
        }
        if(side==0) SkyRuins();
        if(side==1)
        {
            // Red lattice broadcast tower above the station concourse.
            for(int s=-1;s<=1;s+=2)
            {
                Line(new(s*8,0,-83),new(s*1,40,-83),1,Red);
                for(int j=0;j<10;j++)
                    Line(new(s*(8-j*.7f),4*j,-83),new(-s*(7.3f-j*.7f),4*j+4,-83),.37f,j%3==0?"ffffff":Red);
            }
            Box(0,24,-83,10,3,8,Red);
            Box(0,24,-83,10.1f,1.3f,8.1f,Ink);
            for(int j=0;j<7;j++) Line(new(0,40+2*j,-83),new(0,42+2*j,-83),.76f,j%2==0?Red:"ffffff");
        }
    }

    private void Shop(float x,float z,int floors,bool detailed=true)
    {
        float h=3.2f*floors;
        string wall=Pick("e8c7a7","b6d4dc","ffe5bd","aabac7","e4c0b4");
        Box(x,h/2,z,11.45f,h,10.8f,wall,true);
        Box(x,h,z,11.9f,.32f,11.3f,Tile);
        Box(x-2,h+.85f,z,3,1.7f,4,"8d9da7");
        for(int f=0;f<floors;f++)
        {
            float y=f*3.2f+1.55f;
            Box(x,y,z+5.41f,9.8f,1.8f,.11f,Ink);
            Box(x,y,z,11.52f,1.75f,9.35f,Tile);
            if(!detailed) continue;
            for(int j=-2;j<=2;j++)
            {
                string glass=Pick("5c8aaa","457591","82b5c9","ffcc89");
                Box(x+j*1.94f,y,z+5.5f,1.75f,1.55f,.11f,glass);
                Box(x,y,z+j*1.87f,11.6f,1.5f,1.68f,glass);
            }
            Box(x,y-.98f,z,11.86f,.19f,11.76f,wall);
            Box(x,y+.47f,z,11.73f,.08f,11.31f,Ink);
        }
        if(!detailed) return;
        string accent=Pick("d63a42","138d91","eb742e","2362ac");
        Box(x,1.3f,z+5.62f,2.1f,2.6f,.12f,Ink);
        Box(x,1.37f,z+5.7f,1.85f,2.25f,.1f,"43667e");
        for(int j=-5;j<=5;j++)
            Box(x+j,2.8f,z+6.03f,1.002f,.28f,1.7f,j%2==0?accent:"fff5ce",false,.26f);
        Box(x,3.52f,z+5.7f,10.9f,1.11f,.46f,accent);
        string name = accent switch { "d63a42"=>"ラーメン", "138d91"=>"カフェ", "eb742e"=>"タコス", _=>"ホテル" };
        for(int i=0;i<name.Length;i++)
            Letter(name[i],x+i-(name.Length-1)*.5f,3.52f,z+5.98f);
        float edge=x-Math.Sign(x)*5.67f;
        Box(edge,4.92f,z+5.9f,1.16f,4,.75f,Ink);
        Box(edge,4.92f,z+5.97f,1,3.82f,.75f,accent);
        for(int i=0;i<name.Length;i++)
            Letter(name[i],edge,4.92f+((name.Length-1)*.5f-i)*.91f,z+6.4f,true);
    }

    // Katakana shop lettering in the same instanced geometry as the buildings.
    private void Letter(char glyph,float x,float y,float z,bool vertical=false)
    {
        void Stroke(float a,float b,float c,float d) =>
            Line(new(x+.32f*a,y+.32f*b,z),new(x+.32f*c,y+.32f*d,z),.089f,"fff6df");
        switch(glyph)
        {
            case 'ラ': Stroke(-.75f,1,.75f,1); Stroke(-1,.32f,.93f,.32f); Stroke(.93f,.32f,.5f,-.53f); Stroke(.5f,-.53f,-.5f,-1); break;
            case 'ー': if(vertical) Stroke(0,1,0,-1); else Stroke(-1,0,1,0); break;
            case 'メ': Stroke(.75f,1,.13f,-.23f); Stroke(.13f,-.23f,-.93f,-1); Stroke(-.69f,.5f,.92f,-.81f); break;
            case 'ン': Stroke(-1,.89f,-.25f,.39f); Stroke(-.88f,-.91f,.22f,-.55f); Stroke(.22f,-.55f,1,.58f); break;
            case 'カ': Stroke(-1,.4f,.9f,.4f); Stroke(.9f,.4f,.7f,-1); Stroke(.7f,-1,.32f,-.9f); Stroke(-.1f,1,-.28f,-.31f); Stroke(-.28f,-.31f,-.92f,-1); break;
            case 'フ': Stroke(-1,.8f,.9f,.8f); Stroke(.9f,.8f,.5f,-.2f); Stroke(.5f,-.2f,-.55f,-1); break;
            case 'パ':
                Stroke(-.45f,.62f,-.93f,-.79f); Stroke(.20f,.57f,.73f,-.78f);
                for(int n=0;n<8;n++){
                    float a=Mathf.Tau*n/8,b=Mathf.Tau*(n+1)/8;
                    Stroke(.72f+.25f*Mathf.Cos(a),.69f+.25f*Mathf.Sin(a),.72f+.25f*Mathf.Cos(b),.69f+.25f*Mathf.Sin(b));
                }
                break;
            case 'ワ': Stroke(-.92f,.8f,-.92f,.04f); Stroke(-.92f,.84f,.82f,.84f);
                Stroke(.82f,.84f,.54f,-.27f); Stroke(.54f,-.27f,-.52f,-.93f); break;
            case 'レ': Stroke(-.72f,.94f,-.72f,-.88f); Stroke(-.72f,-.88f,.29f,-.36f);
                Stroke(.29f,-.36f,.92f,.25f); break;
            case 'ド': Stroke(-.66f,.94f,-.66f,-.94f); Stroke(-.64f,.15f,.76f,-.39f);
                Stroke(.22f,.81f,.45f,.48f); Stroke(.67f,.93f,.9f,.61f); break;
            case 'ェ': Stroke(-.57f,.27f,.57f,.27f); Stroke(0,.27f,0,-.67f); Stroke(-.77f,-.67f,.77f,-.67f); break;
            case 'タ': Stroke(-.27f,1,-.96f,.07f); Stroke(-.43f,.75f,.92f,.75f); Stroke(.92f,.75f,.34f,-.34f); Stroke(.34f,-.34f,-.75f,-1); Stroke(-.35f,.22f,.31f,-.31f); break;
            case 'コ': Stroke(-1,.8f,.85f,.8f); Stroke(.85f,.8f,.85f,-.9f); Stroke(-1,-.73f,.86f,-.73f); break;
            case 'ス': Stroke(-.84f,.8f,.7f,.8f); Stroke(.7f,.8f,.1f,-.22f); Stroke(.1f,-.22f,-1,-1); Stroke(.1f,-.22f,1,-1); break;
            case 'ホ': Stroke(0,1,0,-1); Stroke(-1,.46f,1,.46f); Stroke(-.52f,0,-1,-.76f); Stroke(.52f,0,1,-.76f); break;
            case 'テ': Stroke(-.75f,1,.75f,1); Stroke(-1,.26f,1,.26f); Stroke(.1f,.26f,0,-.5f); Stroke(0,-.5f,-.55f,-1); break;
            case 'ル': Stroke(-.53f,.78f,-.57f,-.31f); Stroke(-.57f,-.31f,-1,-1); Stroke(.08f,.97f,.08f,-.96f); Stroke(.08f,-.96f,1,0); break;
        }
    }

    private void Citadel(int side)
    {
        const string plaster = "fff7e5";
        for(int i=-4;i<=4;i++)
        {
            int levels = i==0 ? (side==0 ? 7 : 5) : _rng.Next(2,6);
            if(i!=0 && Mathf.Abs(i)<4)Pagoda(23*i,-91,levels);
            Bush(new(i*24,0,-Limit-38),new(98,Range(40,115),73),"6472a0");
        }
        for(int s=-1;s<=1;s+=2)
        {
            // A covered compound wall follows the road then returns along the square.
            float x = 9*s;
            Box(x,2.4f,-48,1.1f,4.8f,56,plaster,true);
            Box(x,.51f,-48,1.38f,1.02f,56,Tile);
            Box(x,4.6f,-48,1.58f,.22f,56,Wood);
            Box(x,4.96f,-48,2.6f,.44f,56,Tile);
            Box(x,5.27f,-48,1.08f,.26f,56,Ink);
            for(int n=0;n<7;n++)
            {
                float z = -20.6f-n*8;
                Box(x,2.5f,z,1.72f,5,.54f,Wood);
                Box(x,5,z,2.89f,.62f,.64f,Ink);
                float post = x-1.45f*s;
                Box(post,1.2f,z,.25f,2.4f,.25f,Wood);
                Box(post,2.46f,z,.72f,1,.72f,Gold);
                Box(post,3,z,.96f,.15f,.96f,Ink);
                Box(post,1.95f,z,.84f,.15f,.84f,Ink);
                if(n%2==1) Cherry(10*s,z,true);
            }
            Box(s*14,2.4f,-20,10,4.8f,1,plaster,true);
            Box(s*14,.5f,-20,10,1,1.25f,Tile);
            Box(s*14,4.9f,-20,10,.45f,2.5f,Tile);
            for(int j=0;j<3;j++) Pagoda(s*22,-29-j*21,_rng.Next(2,5));
            // Vermilion gate with metal shoes and gold collars.
            float gx=s*6.95f;
            Line(new(gx,0,-24),new(gx,10,-24),.91f,Red);
            Collider(new(gx,5,-24),new(.92f,10,.92f));
            Line(new(gx,0,-24),new(gx,1.4f,-24),1.13f,Ink);
            Line(new(gx,9.25f,-24),new(gx,9.6f,-24),1.2f,Gold);
            Line(new(s*9,10.5f,-24),new(s*11.5f,10.99f,-24),.73f,Ink);
        }
        Cherry(15,-15,true);
        Pagoda(36,-36,4);
        Pagoda(55,-55,5);
        Box(0,8,-24,18,.57f,.61f,Red,true);
        Box(0,9.96f,-24,20,1,1,Red,true);
        Box(0,10.48f,-24,20,.39f,1.65f,Ink);
        Box(0,8.86f,-23.54f,1.68f,2.5f,.3f,Gold);
        Box(0,8.86f,-23.35f,1.4f,2.22f,.14f,Ink);
        Line(new(0,8.36f,-23.24f),new(0,9.36f,-23.24f),.28f,Gold);
    }

    private void Pagoda(float x,float z,int levels)
    {
        Box(x,1,z,15,2,15,Tile,true);
        for(int i=0;i<levels;i++)
        {
            float y=2+i*5.5f, w=13-i;
            Box(x,y+2,z,w,4,w,"fff2dc",true);
            Box(x,y+2.35f,z,w+.11f,1.48f,w+.11f,Wood);
            for(int j=-2;j<=2;j++)
            {
                Box(x+w*.18f*j,y+2.36f,z,.82f,1.29f,w+.17f,Gold);
                Box(x,y+2.36f,z+w*.18f*j,w+.17f,1.29f,.82f,Gold);
                Box(x+w*.18f*j,y+2,z,.18f,4,w+.35f,Red);
                Box(x,y+2,z+w*.18f*j,w+.35f,4,.18f,Red);
            }
            Box(x,y+3.87f,z,w+4,.45f,w+4,Red);
            Box(x,y+4.18f,z,w+5,.34f,w+5,Ink);
            float span = (w+5)*Mathf.Sqrt(2);
            Piece(3,new(x,y+5.65f,z),new(span,2.83f,span),Tile,new Basis(Vector3.Up,Mathf.Pi*.25f));
            for(int s=-1;s<=1;s+=2)
                for(int t=-1;t<=1;t+=2)
                {
                    Vector3 tip = new(x+s*(w*.5f+2.9f),y+4.81f,z+t*(w*.5f+2.9f));
                    Line(new(x+s*w*.27f,y+6.78f,z+t*w*.27f),tip,.34f,Ink);
                    Bush(tip,new(.47f,.59f,.47f),Gold);
                }
        }
        float top=2+levels*5.5f;
        Line(new(x,top,z),new(x,top+7,z),.31f,Gold);
        for(int i=0;i<6;i++) Bush(new(x,top+1+i*.7f,z),new(2-i*.21f,.5f,2-i*.21f),Gold);
    }

    private void Desert(int side)
    {
        for(int i=0;i<31;i++)
        {
            float x=Range(-125,125),z=Range(-Limit-54,-Limit-25);
            Bush(new(x,-6,z),new(Range(32,97),Range(22,56),43),"d8e8ff");
        }
        for(int n=-4;n<=4;n++)
        {
            float x=17*n,z=Range(-115,-86),h=Range(17,54);
            if(n==0 || side==0 && n>0 && n<=2) continue;
            Box(x,h*.5f,z,10,h,9,"bdc9e5",true);
            Box(x,h*.68f,z,10.3f,1,9.3f,Ink);
            Box(x,h*.86f,z+4.6f,1.1f,h*.25f,.36f,"192341");
        }
        for(int s=-1;s<=1;s+=2)
        {
            for(int n=0;n<5;n++)
            {
                float x=s*(10+n*2),z=-23-n*11;
                float h=Range(7,18);
                Box(x,h/2,z,3,h,3,"e7ecfb",true);
                Box(x,h*.77f,z,3.1f,.52f,3.1f,Ink);
                Box(x,h*.47f,z+1.51f,.24f,h*.73f,.061f,"3574a4");
                // Wind-carved ribs arch over the flanks of the road.
                Vector3 last = new(x,0,z);
                for(int i=1;i<=6;i++)
                {
                    float angle=i*.25f;
                    Vector3 next=new(x+s*(Mathf.Cos(angle)-1)*6,h*Mathf.Sin(angle),z);
                    Line(last,next,1.75f-i*.23f,"e9f1ff");
                    last=next;
                }
            }
        }
        for(int i=0;i<27;i++)
        {
            Vector3 basePoint=new(Range(17,69),0,Range(-68,-16));
            Vector3 fork=basePoint+new Vector3(.56f,Range(1,3),-.22f);
            Line(basePoint,fork,.32f,Ink);
            foreach(int sign in new[]{-1,1})
            {
                Vector3 arm = fork+new Vector3(sign*Range(1,2),Range(.55f,1.37f),Range(-1,1));
                Line(fork,arm,.22f,Ink);
                Line(arm,arm+new Vector3(.12f,1.87f,.38f),.12f,Ink);
                Line(arm,arm+new Vector3(sign*1.4f,.32f,-.4f),.09f,Ink);
            }
            for(int j=0;j<7;j++) Bush(basePoint+new Vector3(Range(-2,2),0,Range(-2,2)),new(1.3f,Range(.3f,1.6f),1),"bbceeb");
        }
    }
}
