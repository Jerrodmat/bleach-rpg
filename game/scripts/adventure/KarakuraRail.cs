using Godot;

namespace Adventure;

public partial class WorldArt
{
    const float TrackX=48;
    // Presentation-only experiment, captured once with this world.
    readonly bool platformClueKit=PlatformClueArt.Enabled;
    internal bool PlatformClueKit=>platformClueKit;
    AnimatableBody3D train=null!;
    TownAmbience ambience=null!;
    DirectionalLight3D sun=null!;
    WorldEnvironment skyWorld=null!;
    CpuParticles3D petals=null!;
    ShaderMaterial? townLeaves;
    int skySecond=-1;

    ShaderMaterial TownFoliage() => townLeaves ??= new ShaderMaterial{Shader=new Shader{Code="""
        shader_type spatial;
        render_mode world_vertex_coords, specular_disabled;
        varying vec3 leaf;
        float noise(vec3 p){
            vec3 v=fract(p*.1031);
            v+=dot(v,v.zyx+31.32);
            return fract((v.x+v.y)*v.z);
        }
        void vertex(){
            leaf=VERTEX;
            float h=max(0.,VERTEX.y-MODEL_MATRIX[3].y+1.);
            VERTEX.x+=.034*h*sin(TIME*1.75+VERTEX.z*.79+VERTEX.x*.4);
        }
        void fragment(){
            vec3 q=leaf*vec3(4.1,6.,4.1);
            float clump=noise(floor(q*.39));
            float tint=noise(floor(q+clump));
            float edge=1.-abs(dot(VIEW,NORMAL));
            float detail=1.-smoothstep(.05,.44,length(fwidth(leaf)));
            ALBEDO=COLOR.rgb*(.91+detail*(.34*clump+.28*tint-.34));
            ALBEDO+=vec3(.28,.24,.12)*smoothstep(.78,.98,tint)*detail*(.35+.65*clump);
            BACKLIGHT=COLOR.rgb*.33;
            EMISSION=COLOR.rgb*(.059+.13*edge);
        }
        """}};

    void RailBlock(Vector2I key)
    {
        float z=key.Y*BlockSize;
        Box(TrackX,6.55f,z,6.6f,.85f,128,"858993",true);
        Box(TrackX,7,z,5.4f,.18f,128,"404357");
        for(int i=-4;i<4;i++){
            float p=z+i*16+8;
            if(Mathf.Abs(p-z)<10)continue;
            Box(TrackX,3,p,2.35f,6,1.65f,"9c9994",true);
            Box(TrackX,5.74f,p,5.85f,.85f,1.89f,"a8a59f");
            Box(TrackX,.65f,p,2.63f,1.3f,1.94f,"585f6b");
            Box(TrackX,1.64f,p,2.4f,.36f,1.68f,"e6b34e");
        }
        for(int s=-1;s<=1;s+=2){
            Box(TrackX+s*3.12f,6.53f,z,.42f,1.35f,128,"435c65");
            Box(TrackX+s*3.12f,7.22f,z,.44f,.16f,128,"97bdb1");
            Box(TrackX+s*3.12f,5.82f,z,.44f,.16f,128,"374750");
            Box(TrackX+s*.81f,7.14f,z,.14f,.16f,128,"9496a0");
            for(int j=-2;j<2;j++){
                float p=z+j*32+16, x=TrackX+s*2.81f;
                Line(new(x,7,p),new(x,13.7f,p),.16f,Tile);
                Line(new(x,11.78f,p),new(TrackX+s*1.42f,13.42f,p),.095f,Tile);
                if(s<0)Box(TrackX,13.4f,p,6,.28f,.2f,Tile);
            }
            Box(TrackX+s*.52f,12.3f,z,.037f,.037f,128,Ink);
        }
        if(key==Vector2I.Zero){
            for(int s=-1;s<=1;s+=2){
                if(platformClueKit)PlatformClueArt.MountSign(_solid,s,
                    new Transform3D(new Basis(Vector3.Up,s*Mathf.Pi*.5f),new(TrackX+s*3.34f,6.42f,0)));
                else{
                    Box(TrackX+s*3.34f,6.42f,0,.16f,1.46f,9,"224779");
                    Box(TrackX+s*3.45f,5.84f,0,.1f,.13f,9,"36d2bc");
                }
                var name=new Label3D{Text="K A R A K U R A    /    01",Position=new(TrackX+s*3.45f,6.57f,0),
                    Rotation=new(0,s*Mathf.Pi*.5f,0),PixelSize=.011f,FontSize=58,OutlineSize=0,
                    Modulate=new Color("fffbe5"),VisibilityRangeEnd=94};
                _solid.AddChild(name);
            }
        }
    }

    // Compiled away in the shipping project; native fixture can inspect the actual original batch input.
    partial void ExpressArtSubmittedForQa(List<(Transform3D Pose,Color Tint)>[] groups);

    void StartTown()
    {
        sun=GetChildren().OfType<DirectionalLight3D>().First();
        skyWorld=GetChildren().OfType<WorldEnvironment>().First();
        petals=GetChildren().OfType<CpuParticles3D>().First();
        // Reuse the town batching helpers for one moving mesh instead of a node per window.
        var root=_solid;
        train=new AnimatableBody3D{Name="LocalExpress",SyncToPhysics=false,Position=new(TrackX,7.14f,-138)};
        _solid=train;
        Collider(new(0,1.93f,0),new(3.21f,3.19f,55.8f));
        bool sculpt=LocalExpressArt.Enabled;
        for(int i=0;i<4;i++){
            float p=14*(i-1.5f);
            if(!sculpt){
                Box(0,1.96f,p,3.18f,2.86f,13.68f,"d5dfe3");
                Box(0,3.42f,p,3.05f,.19f,13.72f,"9eacb4");
                Box(0,3.64f,p,2,.35f,5.6f,"798991");
                Box(0,.47f,p,2.9f,.52f,13.86f,"222635");
                Box(0,1.04f,p,3.23f,.34f,13.72f,"088b87");
                Box(0,1.29f,p,3.23f,.08f,13.72f,"ffb021");
            }
            for(int s=-1;s<=1;s+=2){
                if(!sculpt){
                    Box(0,.3f,p+4*s,2.55f,.52f,2.8f,"292534");
                    Box(0,2.38f,p+6.87f*s,2.95f,1.59f,.09f,"20354d");
                    Box(0,2.95f,p+6.93f*s,1.45f,.13f,.09f,"ffb04f");
                }
                for(int k=-4;k<=4;k++){
                    bool door=k%3==0;
                    Box(s*1.596f,door?1.92f:2.24f,p+k*1.47f,.06f,door?2.51f:1.2f,1.32f,door?"778b96":"233b54");
                    GlassBox(s*1.638f,2.35f,p+k*1.47f,.035f,.89f,1.16f,k%2==0?"43647b":"37566d");
                    Box(s*1.658f,2.67f,p+k*1.47f,.02f,.14f,1.14f,"aacdd2");
                    if(door)Box(s*1.66f,1.92f,p+k*1.47f,.03f,2.49f,.04f,Ink);
                }
                GlowBox(s*1.1f,1.48f,p+6.94f,.45f,.21f,.08f,"ffefc0");
            }
        }
        ExpressArtSubmittedForQa(_instances);
        Flush();
        if(sculpt)LocalExpressArt.Mount(train);
        _solid=root;
        AddChild(train);
        ambience=new TownAmbience();
        AddChild(ambience);
        SetupTownLight();
        TickTown(0,new(0,0,8),false);
    }

    // Actual existing train roof, not a new platform or positional proxy.
    // The native floor ray must identify the train's own collision RID, and
    // the CharacterBody must also report floor support and platform velocity.
    internal bool RailFloor(CharacterBody3D rider)
    {
        if(region!=0||!GodotObject.IsInstanceValid(train)||!rider.IsOnFloor())return false;
        using var ray=PhysicsRayQueryParameters3D.Create(rider.Position+Vector3.Up*.08f,
            rider.Position-Vector3.Up*.17f,1,[rider.GetRid()]);
        using var hit=rider.GetWorld3D().DirectSpaceState.IntersectRay(ray);
        return hit.Count>0&&hit["rid"].AsRid()==train.GetRid();
    }
    internal Vector3 RailTrainPosition=>GodotObject.IsInstanceValid(train)?train.Position:Vector3.Zero;

    internal float LocalTimeOffset;
    internal void TickTown(float seconds, Vector3 listener,bool unlocked)
    {
        AnimateLandmarks(seconds);
        SlideDoors(listener,unlocked);
        // Recycle the nearest train only when the next service is closer.
        float travel=(seconds-6)*23;
        float z=travel-768*Mathf.Round((travel-listener.Z)/768);
        bool wrap=Mathf.Abs(train.Position.Z-z)>3;
        // Teleports must not give the moving platform a full track's worth of velocity.
        train.SyncToPhysics=!wrap;
        train.Position=new(TrackX,7.14f,z);
        if(wrap)train.ResetPhysicsInterpolation();
        train.Visible=Mathf.Abs(listener.X-TrackX)<280;
        ambience.Tick(seconds,listener,train.Position,seconds+LocalTimeOffset);
        petals.Position=FlatCenter(listener);
        TownLight(seconds+LocalTimeOffset,listener);
    }

    static Vector3 FlatCenter(Vector3 pos)=>new(pos.X,Mathf.Max(10,pos.Y+6),pos.Z);
}
