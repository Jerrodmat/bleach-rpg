using Godot;

namespace Adventure;

// A spiritual silhouette at one confirmed contact, not a summoned Actor.
// No pathfinding, collision, delayed strikes or target selection.
internal static class LosLobosPackArt
{
    internal readonly record struct Contact(int Key,Vector3 Feet,float Height,bool Primary);
    static readonly Color Ink=new("142639"), Shadow=new("254760"), Blue=new("429edc"),
        Ice=new("93dbff"), White=new("e9faff");
    static readonly Shader Pack=new(){Code="""
        shader_type spatial;
        render_mode unshaded,cull_disabled,depth_draw_never,shadows_disabled,fog_disabled;
        uniform float phase=0.;
        uniform float cast_range=0.;
        uniform int contact_count=0;
        uniform bool finale=false;
        uniform bool peak=false;
        varying float branch_id;
        varying float part;
        varying float fade;
        void vertex(){
            branch_id=UV2.x;
            part=UV2.y;
            float age=clamp((phase-UV.x)/max(.025,UV.y-UV.x),0.,1.);
            fade=smoothstep(0.,.045,age)*(1.-smoothstep(.34,1.,age));
            // Head and physical contact anchor stay fixed from the actual
            // transaction tick. Only spectral legs/tail flicker and trail.
            if(branch_id>=0. && (part==2.||part==3.)){
                VERTEX.y+=sin(phase*17.+branch_id*1.9+part*1.2)*.045*smoothstep(.04,.36,phase);
            }
        }
        void fragment(){
            float rim=pow(1.-abs(dot(normalize(NORMAL),normalize(VIEW))),2.);
            float ripple=.5+.5*sin(branch_id*1.7+part*1.4-phase*(13.+cast_range*.08));
            vec3 ink=mix(COLOR.rgb,vec3(.72,.90,1.),rim*(branch_id<0.?.04:.16));
            ALBEDO=ink;
            EMISSION=ink*(peak ? .27 : (finale ? .22 : .19))*fade*(.86+.14*ripple);
            // One compact actual wolf per victim; never a screen-filling
            // opaque body even on a maximum-count Line.
            ALPHA=COLOR.a*fade*(contact_count>3?.88:1.);
        }
        """};

    sealed class Geometry : IDisposable
    {
        readonly SurfaceTool mesh=new();
        public Geometry()=>mesh.Begin(Mesh.PrimitiveType.Triangles);
        public void Dispose()=>mesh.Dispose();
        void V(Vector3 p,Color c,float born,float end,int group,int part)
        {mesh.SetColor(c.SrgbToLinear());mesh.SetUV(new(born,end));mesh.SetUV2(new(group,part));mesh.AddVertex(p);}
        public void Tri(Vector3 a,Vector3 b,Vector3 c,Color tint,float born,float end,int group,int part)
        {V(a,tint,born,end,group,part);V(b,tint,born,end,group,part);V(c,tint,born,end,group,part);}
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,float born,float end,int group,int part)
        {Tri(a,b,c,tint,born,end,group,part);Tri(a,c,d,tint,born,end,group,part);}
        public ArrayMesh Finish(){mesh.GenerateNormals();return mesh.Commit();}
    }

    readonly record struct Section(Vector3 Center,float Width,float Depth);

    internal static void Draw(Node3D parent,Vector3 origin,Vector3 target,Vector3 fallback,
        float range,int id,bool peak,IReadOnlyList<Contact> contacts)
    {
        if(id is not (11 or 12) || range<=0)return;
        bool finale=id==12;
        var aim=target-origin;
        if(!float.IsFinite(aim.X+aim.Y+aim.Z))return;
        var cast=aim.LengthSquared()>.001f?aim.Normalized():fallback.Normalized();
        if(cast.LengthSquared()<.01f)cast=Vector3.Forward;
        var castSide=cast.Cross(Vector3.Up).Normalized();
        if(castSide.LengthSquared()<.01f)castSide=Vector3.Right;
        var castUp=castSide.Cross(cast).Normalized();
        // Sorting is cosmetic only. The authoritative caller already did
        // all range, Line/Fork, defense, cap and visibility decisions.
        var actual=contacts.OrderByDescending(c=>c.Primary).ThenBy(c=>c.Key).ToArray();
        using var art=new Geometry();

        // A quiet neutral launch/vacant lane survives even when there is
        // no positive hit. Line reaches the exact real 20m footprint, but
        // no fake wolf materializes on its unoccupied endpoints.
        float run=finale?range:Mathf.Min(range,aim.Length());
        for(int s=-1;s<=1;s+=2)
            for(int i=0;i<6;i++)
            {
                float a=i/6f,b=(i+1)/6f;
                Vector3 P(float t)=>cast*(run*t)+castSide*(s*Mathf.Min(.23f,run*.10f)*Mathf.Sin(t*Mathf.Pi));
                if(run<.02f)continue;
                var p=P(a);var q=P(b);
                art.Quad(p-castUp*.012f,p+castUp*.012f,q+castUp*.012f,q-castUp*.012f,
                    new Color(s==1?Ice:Blue,.57f),-.035f,.42f,-1,0);
            }

        for(int g=0;g<actual.Length;g++)
        {
            var c=actual[g];
            var hit=c.Feet-origin+Vector3.Up*(c.Height-1.10f);
            var source=finale||c.Primary?origin:target;
            var ray=c.Feet-source;
            var axis=ray.LengthSquared()>.0001f?ray.Normalized():cast;
            var side=axis.Cross(Vector3.Up).Normalized();
            if(side.LengthSquared()<.01f)side=castSide;
            var up=side.Cross(axis).Normalized();
            // A spectrally leaping full wolf: actual muzzle at the hit.
            // Fit only the impression's trailing length on close branches.
            float size=(peak?1.04f:1f)*(finale?1f:.86f);
            float length=Mathf.Min(size,Mathf.Max(.20f,ray.Length()*.54f));
            Vector3 W(Vector3 p)=>hit+side*(p.X*size)+up*(p.Y*size)+axis*(p.Z*length);
            void Loft(int sides,int part,Color shade,Color bright,params Section[] rows)
            {
                Vector3 P(int row,int n)
                {
                    Vector3 tangent=(rows[Math.Min(row+1,rows.Length-1)].Center-rows[Math.Max(0,row-1)].Center).Normalized();
                    var x=(Vector3.Right-tangent*Vector3.Right.Dot(tangent)).Normalized();
                    if(x.LengthSquared()<.001f)x=(Vector3.Up-tangent*Vector3.Up.Dot(tangent)).Normalized();
                    var z=tangent.Cross(x).Normalized();
                    float a=(n%sides)*Mathf.Tau/sides;
                    return W(rows[row].Center+x*(Mathf.Cos(a)*rows[row].Width)+z*(Mathf.Sin(a)*rows[row].Depth));
                }
                for(int row=0;row<rows.Length-1;row++)for(int n=0;n<sides;n++)
                {
                    var paint=n%3==0?bright:n%3==1?shade:shade.Lerp(bright,.35f);
                    art.Quad(P(row,n),P(row,n+1),P(row+1,n+1),P(row+1,n),paint,-.05f,.86f,g,part);
                }
                for(int n=1;n<sides-1;n++)
                {
                    int end=rows.Length-1;
                    art.Tri(P(0,0),P(0,n+1),P(0,n),bright,-.05f,.86f,g,part);
                    art.Tri(P(end,0),P(end,n),P(end,n+1),shade,-.05f,.86f,g,part);
                }
            }
            void Tetra(Vector3 a,Vector3 b,Vector3 d,Vector3 t,Color dark,Color bright,int part)
            {
                art.Tri(W(a),W(b),W(d),dark,-.05f,.86f,g,part);
                art.Tri(W(a),W(t),W(b),bright,-.05f,.86f,g,part);
                art.Tri(W(b),W(t),W(d),dark.Lerp(bright,.4f),-.05f,.86f,g,part);
                art.Tri(W(d),W(t),W(a),bright,-.05f,.86f,g,part);
            }
            // Long muzzle, defined brow, angular skull and tight nape. The
            // pale nose cap, not a delayed explosion, reaches exact hit.
            Loft(6,0,Shadow,Ice,
                new(new(0,0,-.005f),.037f,.033f),
                new(new(0,.012f,-.155f),.092f,.084f),
                new(new(0,.075f,-.322f),.164f,.148f),
                new(new(0,.035f,-.477f),.108f,.106f));
            // Weight of chest, tapered abdomen and haunch are recognizably
            // canine in chase camera, not the old detached triangular head.
            Loft(6,1,Ink,Blue,
                new(new(0,-.035f,-.38f),.125f,.137f),
                new(new(0,-.117f,-.64f),.248f,.225f),
                new(new(0,-.155f,-.99f),.173f,.170f),
                new(new(0,-.145f,-1.30f),.204f,.182f));
            for(int s=-1;s<=1;s+=2)
            {
                // Dark roots, separately pointed actual ears, pale eye
                // slivers on either side of the face, never an eye glyph.
                Tetra(new(s*.068f,.163f,-.29f),new(s*.152f,.172f,-.41f),new(s*.17f,.12f,-.31f),
                    new(s*.174f,.355f,-.36f),Ink,Ice,4);
                Tetra(new(s*.144f,.094f,-.237f),new(s*.151f,.069f,-.302f),new(s*.171f,.076f,-.272f),
                    new(s*.162f,.111f,-.279f),Blue,White,4);
                // Two genuine forepaws reaching forwards and two flowing
                // hind legs stretched back. Nothing becomes an actor or
                // adds collision; all feet are original spectral art.
                float f=s>0?.02f:-.05f;
                Loft(3,2,Shadow,Ice,
                    new(new(s*.176f,-.18f,-.61f),.087f,.095f),
                    new(new(s*.19f,-.39f,-.51f+f),.064f,.066f),
                    new(new(s*.20f,-.40f,-.365f+f),.039f,.037f));
                Loft(3,2,Ink,Ice,
                    new(new(s*.157f,-.20f,-1.19f),.086f,.083f),
                    new(new(s*.19f,-.36f,-1.35f+f),.057f,.061f),
                    new(new(s*.22f,-.29f,-1.46f+f),.025f,.026f));
            }
            // Broad dynamic spectral tail fading away behind the hind legs.
            Loft(4,3,Blue,Ice,
                new(new(0,-.10f,-1.24f),.083f,.081f),
                new(new(.055f,-.01f,-1.48f),.095f,.076f),
                new(new(.11f,.12f,-1.69f),.053f,.048f),
                new(new(.03f,.16f,-1.87f),.005f,.006f));
            // Six narrow immediate muzzle rays converge precisely on the
            // existing selected victim's pre-reaction contact position.
            for(int n=0;n<6;n++)
            {
                float a=n*Mathf.Tau/6;
                var r=side*Mathf.Cos(a)+up*Mathf.Sin(a);
                var w=side*Mathf.Sin(a)-up*Mathf.Cos(a);
                art.Tri(hit,hit+r*(.18f*size)-axis*.06f+w*.025f,
                    hit+r*(.12f*size)-axis*.13f-w*.023f,White,-.055f,.38f,g,5);
            }
        }
        // An overlapping or entirely rejected cast can safely show only
        // its old generic footprint. No invented contact geometry.
        if(run<.02f&&actual.Length==0)return;
        var mat=new ShaderMaterial{Shader=Pack};
        mat.SetShaderParameter("phase",0f);mat.SetShaderParameter("cast_range",range);
        mat.SetShaderParameter("contact_count",actual.Length);mat.SetShaderParameter("finale",finale);
        mat.SetShaderParameter("peak",peak);
        var cue=new MeshInstance3D{Name="LosLobosPack_"+id,Mesh=art.Finish(),
            Position=origin+Vector3.Up*1.1f,MaterialOverride=mat,ExtraCullMargin=2,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        parent.AddChild(cue);
        var tween=cue.CreateTween();
        tween.TweenMethod(Callable.From<float>(p=>mat.SetShaderParameter("phase",p)),0f,1f,finale?.82f:.58f);
        tween.TweenCallback(Callable.From(cue.QueueFree));
    }
}
