using Godot;

namespace Adventure;

// One original transition surface, reused by the two persistent blade
// streams. All geometry generated at release, no per-petal nodes/physics.
internal static class OrchidBankaiArt
{
    internal const int RankCount=16,FragmentsPerRank=5;
    internal const float Duration=.90f;
    static readonly Color Rose=new("f288bc"),White=new("fff0f7"),Shade=new("8f3f78");
    static readonly Shader RankToPetal=new(){Code="""
        shader_type spatial;
        render_mode unshaded,cull_disabled,depth_draw_never,shadows_disabled,fog_disabled;
        uniform float phase=0.;
        varying float fade;
        void vertex(){
            float rank=UV2.x;
            float row=mod(rank,8.);
            float side=rank < 8.0 ? -1.0 : 1.0;
            float delay=row*.012;
            float rise=smoothstep(.025+delay,.280+delay,phase);
            if(UV.x<.5){
                // Entire rank starts under the ground and actually rises,
                // then disintegrates in place before any sideways motion.
                VERTEX.y-=2.75*(1.-rise);
                fade=smoothstep(.025+delay,.085+delay,phase)*
                    (1.-smoothstep(.315+delay,.495+delay,phase));
            }else{
                // Destination geometry is the EXACT persistent stream.
                // Petals emerge along their parent rank, then scatter to
                // those positions (not an unrelated concurrent orbit).
                vec3 source=vec3(side*1.48,.27+UV2.y*.43,(row-3.5)*.46);
                source.y-=2.75*(1.-rise);
                float scatter=smoothstep(.315+delay,.745+delay*.35,phase);
                VERTEX=mix(source,VERTEX,scatter);
                VERTEX.y+=.12*sin(scatter*3.14159265);
                fade=smoothstep(.32+delay,.46+delay,phase)*
                    (1.-smoothstep(.78,1.,phase));
            }
        }
        void fragment(){
            vec3 ink=pow(COLOR.rgb,vec3(2.2));
            ALBEDO=ink;
            EMISSION=ink*.12*fade;
            ALPHA=COLOR.a*fade;
        }
        """};

    sealed class Geometry
    {
        readonly List<Vector3> points=[];
        readonly List<Color> colors=[];
        readonly List<Vector2> uv=[],groups=[];
        void V(Vector3 p,Color c,int kind,int rank,int fragment)
        {
            points.Add(p);colors.Add(c);
            uv.Add(new(kind,0));groups.Add(new(rank,fragment));
        }
        public void Tri(Vector3 a,Vector3 b,Vector3 c,Color pigment,int kind,int rank,int fragment=0)
        {
            V(a,pigment,kind,rank,fragment);V(b,pigment,kind,rank,fragment);V(c,pigment,kind,rank,fragment);
        }
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color pigment,int kind,int rank)
        {Tri(a,b,c,pigment,kind,rank);Tri(a,c,d,pigment,kind,rank);}
        public ArrayMesh Bake()
        {
            using var arr=new Godot.Collections.Array();
            arr.Resize((int)Mesh.ArrayType.Max);
            arr[(int)Mesh.ArrayType.Vertex]=points.ToArray();
            arr[(int)Mesh.ArrayType.Color]=colors.ToArray();
            arr[(int)Mesh.ArrayType.TexUV]=uv.ToArray();
            arr[(int)Mesh.ArrayType.TexUV2]=groups.ToArray();
            var mesh=new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arr);
            return mesh;
        }
    }

    static float Hash(int i)=>((i*73+41)%211)/210f;
    static float Side(int rank)=>rank<8?-1:1;
    static int Row(int rank)=>rank%8;
    internal static Vector3 StreamCenter(int rank,int fragment)
    {
        float a=.34f+2.42f*(Row(rank)+.145f*fragment)/8f;
        float width=1.22f+.055f*fragment;
        float depth=1.12f+.053f*fragment;
        float h=.86f+.24f*Mathf.Sin(a*2f)+.086f*fragment;
        return new(Side(rank)*width*Mathf.Sin(a),h,-depth*Mathf.Cos(a));
    }

    static void Rank(Geometry g,int rank)
    {
        // Same two rows of slender blade silhouettes as the earlier cue,
        // now with a true dimensional cross-section and small guard.
        Vector3 root=new(Side(rank)*1.48f,.055f,(Row(rank)-3.5f)*.46f);
        float height=2.47f+Hash(rank)*.18f;
        var heel=root+Vector3.Up*.13f;
        var shoulder=root+Vector3.Up*(height-.42f);
        var tip=root+Vector3.Up*height;
        for(int k=0;k<2;k++)
        {
            var side=k==0?Vector3.Right:Vector3.Back;
            float width=k==0?.092f:.044f;
            var pigment=k==0?White:Rose;
            g.Quad(heel-side*width,heel+side*width,shoulder+side*width*.67f,
                shoulder-side*width*.67f,new Color(pigment,.86f),0,rank);
            g.Tri(shoulder-side*width*.67f,shoulder+side*width*.67f,tip,
                new Color(White,.91f),0,rank);
        }
        // One small guard mass, never a screen-wide bar.
        g.Quad(root+new Vector3(-.14f,.075f,0),root+new Vector3(.14f,.075f,0),
            root+new Vector3(.12f,.13f,0),root+new Vector3(-.12f,.13f,0),
            new Color(Rose,.78f),0,rank);
    }

    static void Petal(Geometry g,int rank,int fragment)
    {
        // Two faceted metallic triangles from the existing Zan Ink petal
        // motif. Arrange in staggered stream bands rather than a uniform
        // spherical cloud. The transition and persistent meshes share
        // these exact authored vertices and colors.
        int i=rank*FragmentsPerRank+fragment;
        var c=StreamCenter(rank,fragment);
        float a=.34f+2.42f*(Row(rank)+.145f*fragment)/8f;
        var tangent=new Vector3(Side(rank)*Mathf.Cos(a),.16f*Mathf.Cos(a*2),Mathf.Sin(a)).Normalized();
        var cross=tangent.Cross(new Vector3(.35f,1,.21f)).Normalized();
        float size=.052f+Hash(i+7)*.051f;
        var tip=c+tangent*size*1.45f;var tail=c-tangent*size;
        var left=c-cross*size*.62f;var right=c+cross*size*.62f;
        g.Tri(tip,left,tail,new Color(Rose,.93f),1,rank,fragment);
        g.Tri(tip,right,tail,new Color(i%5==0?White:Shade,.91f),1,rank,fragment);
    }

    internal static ArrayMesh TransitionMesh()
    {
        var g=new Geometry();
        for(int rank=0;rank<RankCount;rank++)Rank(g,rank);
        for(int rank=0;rank<RankCount;rank++)
            for(int p=0;p<FragmentsPerRank;p++)Petal(g,rank,p);
        return g.Bake();
    }
    internal static ArrayMesh StreamMesh(int lane)
    {
        var g=new Geometry();
        for(int r=lane*8;r<lane*8+8;r++)
            for(int p=0;p<FragmentsPerRank;p++)Petal(g,r,p);
        return g.Bake();
    }

    internal static void Draw(Node3D parent,Vector3 feet,Vector3 direction)
    {
        if(!GodotObject.IsInstanceValid(parent))return;
        direction.Y=0;
        if(direction.LengthSquared()<.01f)direction=Vector3.Forward;
        float yaw=Mathf.Atan2(-direction.X,-direction.Z);
        var material=new ShaderMaterial{Shader=RankToPetal};
        material.SetShaderParameter("phase",0f);
        var fx=new MeshInstance3D{
            Name="OrchidRankToPetals",Mesh=TransitionMesh(),MaterialOverride=material,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,ExtraCullMargin=3.1f
        };
        parent.AddChild(fx,true);
        fx.GlobalTransform=new Transform3D(Basis.FromEuler(new(0,yaw,0)),feet);
        var tween=fx.CreateTween();
        tween.TweenMethod(Callable.From<float>(t=>material.SetShaderParameter("phase",t)),0f,1f,Duration);
        tween.TweenCallback(Callable.From(fx.QueueFree));
    }
}

internal sealed partial class ReleaseRegalia
{
    readonly List<(MeshInstance3D Part,StandardMaterial3D Paint,int Side)> orchidStreams=[];

    void OrchidBankaiStreams()
    {
        for(int lane=0;lane<2;lane++)
        {
            var mat=new StandardMaterial3D{
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                CullMode=BaseMaterial3D.CullModeEnum.Disabled,
                VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,
                Transparency=BaseMaterial3D.TransparencyEnum.Alpha,
                AlbedoColor=new Color(1,1,1,0)
            };
            var piece=new MeshInstance3D{
                Name=lane==0?"Canon_Kageyoshi_LeftStream":"Canon_Kageyoshi_RightStream",
                Mesh=OrchidBankaiArt.StreamMesh(lane),MaterialOverride=mat,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
                VisibilityRangeEnd=48,Visible=false
            };
            root.AddChild(piece);
            orchidStreams.Add((piece,mat,lane==0?-1:1));
            CaptureOrchidTraceFacets(piece,true);
        }
    }

    void MoveOrchidStreams(float open)
    {
        if(orchidStreams.Count==0)return;
        // Match old transient duration (0.90s). Transient fragments reach
        // their destination near .70s, then fade while persistent static
        // geometry begins at the SAME destination; rotation starts after.
        float alpha=ending?1-Mathf.SmoothStep(.03f,.35f,elapsed):
            Mathf.SmoothStep(.68f,.90f,clock);
        float t=Mathf.Max(0,clock-.90f);
        float motion=Mathf.SmoothStep(0,.25f,t);
        foreach(var (part,paint,side) in orchidStreams)
        {
            if(!GodotObject.IsInstanceValid(part))continue;
            part.Visible=alpha>.002f;
            paint.AlbedoColor=new(1,1,1,alpha);
            part.Scale=Vector3.One*(ending?Mathf.Max(.001f,open):1f);
            part.Rotation=new(.022f*Mathf.Sin(t*2f)*motion,side*t*.38f*motion,
                side*.035f*Mathf.Sin(t*2.4f)*motion);
        }
    }
}
