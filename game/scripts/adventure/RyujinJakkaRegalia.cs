using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // Ryūjin Jakka's visible fire belongs to the actual held katana during
    // Shikai. Peak takes the existing entirely separate charred Zanka path.
    static readonly Shader JakkaLivingFire=new(){Code="""
        shader_type spatial;
        render_mode unshaded,cull_disabled,depth_draw_never,shadows_disabled,fog_disabled;
        uniform float flutter=0.045;
        varying float rise;
        varying float grain;
        void vertex(){
            rise=UV.x;
            grain=UV.y;
            // Flame foot stays fixed on real steel or its local ember bed.
            // Only the distal tongues curl; no CPU emitters or moving hitbox.
            float sway=flutter*smoothstep(.03,.78,rise);
            VERTEX.x+=sway*sin(TIME*10.+grain*21.-rise*12.);
            VERTEX.z+=sway*cos(TIME*9.+grain*17.-rise*10.);
        }
        void fragment(){
            float f=.72+.28*sin(TIME*11.+grain*23.-rise*18.);
            vec3 fire=mix(COLOR.rgb,vec3(1.,.64,.18),f*.08);
            ALBEDO=fire;
            EMISSION=fire*(.27+.24*f);
            ALPHA=COLOR.a*(.73+.27*f)*(1.-smoothstep(.82,1.,rise)*.48);
        }
        """};
    sealed class JakkaMesh
    {
        readonly List<Vector3> v=[];
        readonly List<Color> tint=[];
        readonly List<Vector2> uv=[];
        readonly List<int> ix=[];
        void T(int a,int b,int c){ix.Add(a);ix.Add(b);ix.Add(c);}
        public void Loft(int rows,int sides,Func<int,int,Vector3> p,Func<int,int,Color> color,float seed=0)
        {
            int n=v.Count;
            for(int r=0;r<rows;r++)for(int i=0;i<sides;i++)
            {
                v.Add(p(r,i));tint.Add(color(r,i));uv.Add(new(r/(float)(rows-1),seed));
            }
            for(int r=0;r<rows-1;r++)for(int i=0;i<sides;i++)
            {
                int a=n+r*sides+i,b=n+r*sides+(i+1)%sides;
                T(a,b,a+sides);T(b,b+sides,a+sides);
            }
            int end=n+(rows-1)*sides;
            for(int i=1;i<sides-1;i++)
            {T(n,n+i+1,n+i);T(end,end+i,end+i+1);}
        }
        public void Ellipse((float Y,float Center,float X,float Z)[] rows,Color color)
        {
            Loft(rows.Length,10,(r,i)=>{
                float a=i*Mathf.Tau/10;var p=rows[r];
                return new(p.X*Mathf.Cos(a),p.Y,p.Center+p.Z*Mathf.Sin(a));
            },(r,i)=>i%4==0?color.Lightened(.20f):color);
        }
        public MeshInstance3D Mount(Node3D parent,string name,Material material)
        {
            using var a=new Godot.Collections.Array();
            a.Resize((int)Mesh.ArrayType.Max);
            a[(int)Mesh.ArrayType.Vertex]=v.ToArray();a[(int)Mesh.ArrayType.Index]=ix.ToArray();
            a[(int)Mesh.ArrayType.Color]=tint.ToArray();a[(int)Mesh.ArrayType.TexUV]=uv.ToArray();
            var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,a);
            // Exact same-frame resculpt ownership: discard only our previous
            // already queued named mesh before mounting its replacement.
            foreach(var old in parent.GetChildren())
                if(old.Name==name&&old.IsQueuedForDeletion())parent.RemoveChild(old);
            var node=new MeshInstance3D{Name=name,Mesh=mesh,MaterialOverride=material,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,VisibilityRangeEnd=48,
                ExtraCullMargin=.12f};
            parent.AddChild(node);return node;
        }
    }
    static float JakkaCurve(float y)
    {
        float t=Mathf.Clamp((y-.15f)/1.28f,0,1);
        return .106f*t*t;
    }
    static ShaderMaterial JakkaFireMat(float flutter)
    {
        var mat=new ShaderMaterial{Shader=JakkaLivingFire};
        mat.SetShaderParameter("flutter",flutter);
        return mat;
    }

    void RyujinJakkaShikai()
    {
        var steel=new JakkaMesh();
        var spine=new Color("46424a");
        var body=new Color("acb3b9");
        var edge=new Color("fff0d2");
        var hilt=new Color("372b36");
        var wrap=new Color("887580");
        var brass=new Color("847055");
        // A restrained curved katana with crisp polished edge. All geometry
        // follows the existing sword socket and sampled swing; no range data.
        float[] y=[.15f,.19f,.33f,.53f,.79f,1.06f,1.24f,1.37f,1.443f];
        float[] width=[.055f,.064f,.064f,.061f,.058f,.054f,.046f,.030f,.003f];
        float[] thick=[.017f,.019f,.019f,.018f,.017f,.016f,.014f,.009f,.002f];
        steel.Loft(y.Length,6,(r,i)=>{
            var center=JakkaCurve(y[r]);float w=width[r],x=thick[r];
            return i switch
            {
                0=>new(0,y[r],center-w),1=>new(x,y[r],center-w*.45f),
                2=>new(x,y[r],center+w*.47f),3=>new(0,y[r],center+w),
                4=>new(-x,y[r],center+w*.47f),_=>new(-x,y[r],center-w*.45f)
            };
        },(r,i)=>i is 0 or 5?spine:i==3?edge:body);
        steel.Ellipse([(-.39f,0,.037f,.041f),(-.30f,0,.045f,.048f),
            (-.08f,0,.046f,.048f),(.04f,0,.046f,.049f),(.11f,0,.044f,.045f)],hilt);
        // Traditional small round/oval guard, not a floating square rune.
        steel.Ellipse([(.09f,0,.048f,.056f),(.114f,0,.092f,.119f),
            (.15f,0,.092f,.119f),(.163f,0,.051f,.065f)],brass);
        steel.Ellipse([(-.42f,0,.032f,.037f),(-.40f,0,.048f,.050f),
            (-.367f,0,.043f,.046f)],brass);
        for(int i=0;i<5;i++)
        {
            float l=.063f-i*.083f;
            steel.Ellipse([(l-.028f,0,.045f,.047f),(l-.013f,0,.052f,.054f),
                (l+.002f,0,.045f,.047f)],wrap);
        }
        steel.Mount(weapon,"Canon_Ryujin_Katana",new StandardMaterial3D{
            ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled});

        var flame=new JakkaMesh();
        // Closed, slender tapering tongues curl radially upwards along the
        // blade. The hand/root are not engulfed by a false damaging aura.
        // Three full-height lobes and six smaller staggered flicks make the
        // actual flame volume significant from either chase camera side.
        for(int i=0;i<9;i++)
        {
            bool tall=i<3;
            float a=i*Mathf.Tau/9+(tall?0:.27f);
            float start=tall?.16f+.065f*i:.34f+.10f*(i-3);
            float finish=tall?1.70f-.035f*i:Mathf.Min(1.55f,start+.53f+.055f*(i%3));
            float bulge=tall?.22f:.17f;
            flame.Loft(7,6,(r,k)=>{
                float t=r/6f,phase=a+.70f*Mathf.Sin(t*Mathf.Pi);
                float bell=Mathf.Max(0,Mathf.Sin(t*Mathf.Pi));
                float y=Mathf.Lerp(start,finish,t);
                Vector3 radial=new(Mathf.Cos(phase),0,Mathf.Sin(phase));
                Vector3 side=new(-radial.Z,0,radial.X);
                float offset=.044f+bulge*Mathf.Pow(bell,.82f)+.025f*t;
                float cross=.006f+.084f*Mathf.Pow(bell,.78f);
                float b=k*Mathf.Tau/6;
                return new Vector3(0,y,JakkaCurve(y))+
                    radial*(offset+Mathf.Cos(b)*cross*.58f)+side*(Mathf.Sin(b)*cross);
            },(r,k)=>{
                float t=r/6f;
                Color c=k==3?new("fff2a9"):k is 2 or 4?new("ffbc50"):new("d93428");
                return new Color(c,Mathf.Lerp(.39f+.22f*(k is 2 or 3 or 4?1:0),.16f,t));
            },(i+.33f)/9f);
        }
        flame.Mount(weapon,"Canon_Ryujin_LivingFlame",JakkaFireMat(.045f));

        // Ground-local small ember skirt replaces the floating square seal.
        // This milder root silhouette is independent of the sword flame.
        var bed=new JakkaMesh();
        for(int i=0;i<6;i++)
        {
            float a=(i+.3f)*Mathf.Tau/6;
            Vector3 radial=new(Mathf.Cos(a),0,Mathf.Sin(a));
            Vector3 side=new(-radial.Z,0,radial.X);
            bed.Loft(5,6,(r,k)=>{
                float t=r/4f,b=k*Mathf.Tau/6;
                float cross=.004f+.039f*Mathf.Max(0,Mathf.Sin(t*Mathf.Pi));
                return radial*(.35f+.10f*t+.04f*(i%2)+Mathf.Cos(b)*cross)+
                    side*(.12f*t*t+Mathf.Sin(b)*cross)+Vector3.Up*(.055f+t*(.24f+.045f*(i%3)));
            },(r,k)=>new Color(k is 2 or 3?new Color("ffb452"):new Color("c83631"),.44f-.065f*r),
                (i+.25f)/6f);
        }
        var wake=bed.Mount(root,"Canon_Ryujin_EmberBed",JakkaFireMat(.026f));
        canonStageParts.Add((wake,actor.Root));
    }
}
