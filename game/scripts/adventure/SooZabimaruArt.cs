using Godot;

namespace Adventure;

// True Sōō's paired jaw pressure, not legacy Hihiō's long bone serpent.
// The sweep is the existing game's 4 m all-around art, not a claim that
// canon Zaga Teppō is a literal radial attack. No hit authority here.
internal static class SooZabimaruArt
{
    static readonly Shader Paint=new(){Code="""
        shader_type spatial;
        render_mode unshaded,cull_disabled,depth_prepass_alpha,shadows_disabled,fog_disabled;
        uniform float phase=0.;
        uniform vec3 jaw_up=vec3(0.,1.,0.);
        uniform float jaw_open=0.;
        varying float envelope;
        varying float channel;
        varying float grain;
        void vertex(){
            channel=UV2.x;
            grain=UV2.y;
            float age=clamp((phase-UV.x)/max(.02,UV.y-UV.x),0.,1.);
            if(channel>.5&&channel<2.5){
                float side=channel<1.5?1.:-1.;
                float aperture=jaw_open*(1.-smoothstep(.035,.36,phase));
                VERTEX+=jaw_up*side*aperture;
            }
            envelope=smoothstep(0.,.045,age)*(1.-smoothstep(channel<.5?.21:.43,1.,age));
        }
        void fragment(){
            float edge=pow(1.-abs(dot(normalize(NORMAL),normalize(VIEW))),2.);
            float heat=.65+.35*sin(phase*13.-grain*19.);
            vec3 ink=COLOR.rgb;
            if(channel>2.5)ink=mix(ink,vec3(1.,.60,.20),edge*.18+heat*.12);
            ALBEDO=ink;
            EMISSION=ink*(channel<.5?.12:channel>2.5?.28:.14)*envelope;
            ALPHA=COLOR.a*envelope;
        }
        """};
    static readonly Color Bone=new("ead6a9"),Pale=new("fff0ce"),Shade=new("795842"),
        Red=new("c13a30"),Gold=new("ffae54"),Hot=new("fff2b2"),Ink=new("372829");

    sealed class MeshPaint : IDisposable
    {
        readonly SurfaceTool t=new();
        public MeshPaint()=>t.Begin(Mesh.PrimitiveType.Triangles);
        public void Dispose()=>t.Dispose();
        void V(Vector3 p,Color c,float birth,float end,int channel,float grain)
        {
            t.SetColor(c.SrgbToLinear());t.SetUV(new(birth,end));t.SetUV2(new(channel,grain));t.AddVertex(p);
        }
        public void Tri(Vector3 a,Vector3 b,Vector3 c,Color paint,float birth,float end,int channel,float grain=0)
        {V(a,paint,birth,end,channel,grain);V(b,paint,birth,end,channel,grain);V(c,paint,birth,end,channel,grain);}
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color paint,float birth,float end,int channel,float grain=0)
        {Tri(a,b,c,paint,birth,end,channel,grain);Tri(a,c,d,paint,birth,end,channel,grain);}
        public void Loft(Vector3[] centers,Vector3 right,Vector3 up,float[] widths,float[] heights,
            Color paint,Color dark,float birth,float end,int channel,int sides=8)
        {
            Vector3 P(int r,int i)
            {
                float a=Mathf.Tau*i/sides;
                return centers[r]+right*(Mathf.Cos(a)*widths[r])+up*(Mathf.Sin(a)*heights[r]);
            }
            for(int r=0;r<centers.Length-1;r++)
            for(int i=0;i<sides;i++)
            {
                Color facet=i%4==0?paint.Lightened(.14f):i%sides>=sides/2?dark:paint;
                Quad(P(r,i),P(r,i+1),P(r+1,i+1),P(r+1,i),facet,birth,end,channel,(float)r/(centers.Length-1));
            }
            for(int i=1;i<sides-1;i++)
            {
                Tri(P(0,0),P(0,i+1),P(0,i),dark,birth,end,channel);
                int r=centers.Length-1;
                Tri(P(r,0),P(r,i),P(r,i+1),paint,birth,end,channel,1);
            }
        }
        public ArrayMesh Bake(){t.GenerateNormals();return t.Commit();}
    }

    internal static void Draw(Node3D parent,Vector3 from,Vector3 to,Vector3 fallback,float radius,bool finale)
    {
        if(!GodotObject.IsInstanceValid(parent))return;
        if(finale && radius<=0)radius=SchoolCatalog.Routes[1].First(s=>s.Name=="Spine Whip").Finale.Range;
        Vector3 axis=to-from;
        if(finale)axis.Y=0;
        if(axis.LengthSquared()<.0001f)axis=new(fallback.X,0,fallback.Z);
        if(axis.LengthSquared()<.0001f)axis=Vector3.Forward;
        axis=axis.Normalized();
        Vector3 right=axis.Cross(Vector3.Up).Normalized();
        if(right.LengthSquared()<.01f)right=Vector3.Right;
        Vector3 up=right.Cross(axis).Normalized();
        Vector3 P(float x,float y,float z)=>right*x+up*y+axis*z;
        float size=finale?1.05f:.40f;
        // Ground sweep closes around the wielder. Fang is strictly centered
        // on the one admitted aimed target; no fictitious chain of victims.
        Vector3 contact=finale?axis*(radius*.34f):to-from;
        using var art=new MeshPaint();
        if(finale)
        {
            // Full and immediate true boundary, independent of the primary's aim.
            const int n=64;
            Vector3 R(int i,float r)=>P(Mathf.Cos(i*Mathf.Tau/n)*r,-1.0f,Mathf.Sin(i*Mathf.Tau/n)*r);
            for(int i=0;i<n;i++)
                art.Quad(R(i,radius-.055f),R(i,radius),R(i+1,radius),R(i+1,radius-.055f),
                    new Color(Gold,.80f),0,.52f,0);
            // Low flowing ember band; its draped volume is always inside
            // the declared sweep. Sparse radial tongues don't occlude the foe.
            const int sparks=16;
            for(int i=0;i<sparks;i++)
            {
                float a=(i+.3f)*Mathf.Tau/sparks;
                Vector3 radial=P(Mathf.Cos(a),0,Mathf.Sin(a)),tangent=P(-Mathf.Sin(a),0,Mathf.Cos(a));
                float r=radius*(.57f+.13f*(i%3));
                Vector3 b=radial*r-Vector3.Up*.92f;
                Vector3 m=b+tangent*.29f+Vector3.Up*(.40f+.10f*(i%4));
                Vector3 end=b+tangent*.54f-radial*.22f+Vector3.Up*(.83f+.09f*(i%3));
                // A pair of noncoplanar flanks with a real middle ridge.
                art.Tri(b-tangent*.10f,b+radial*.08f,m+radial*.065f,Red,.055f,.79f,3,i*.1f);
                art.Tri(b+radial*.08f,b+tangent*.10f,m+radial*.065f,Gold,.055f,.79f,3,i*.1f);
                art.Tri(b-tangent*.10f,m+radial*.065f,end,Gold,.08f,.79f,3,i*.1f);
                art.Tri(m+radial*.065f,b+tangent*.10f,end,Hot,.08f,.79f,3,i*.1f);
            }
        }
        else
        {
            // Restrained contact axis: two fine ink ribs meet at actual
            // aim. This is not a beam with area damage.
            float length=contact.Length();
            if(length>.2f)foreach(int side in new[]{-1,1})
            {
                Vector3 a=axis*.18f+right*(side*.045f),b=contact-axis*.12f;
                art.Quad(a-up*.014f,a+up*.014f,b+up*.008f,b-up*.008f,
                    new Color(Red,.65f),0,.43f,3);
            }
        }

        // Two separate solid jawbones. Closed octagonal shells, visible
        // recessed mouth gap with two opposing tooth rows; a red-hot core
        // pulses in the gap. Upper/lower halves move on the GPU and close
        // toward the same contact, never forming the earlier giant serpent.
        foreach(int side in new[]{1,-1})
        {
            int channel=side==1?1:2;
            Vector3 J(float x,float y,float z)=>contact+P(x*size,side*y*size,z*size);
            var c=new[]{J(0,.20f,-.70f),J(0,.26f,-.42f),J(0,.31f,-.10f),
                J(0,.34f,.29f),J(0,.30f,.60f),J(0,.24f,.78f)};
            art.Loft(c,right,up,
                new[]{.08f*size,.25f*size,.34f*size,.32f*size,.19f*size,.035f*size},
                new[]{.035f*size,.12f*size,.135f*size,.105f*size,.075f*size,.025f*size},
                Bone,Shade,.008f,.84f,channel);
            // Four opposed paired fangs with pale edges and a clear gap.
            foreach(int lr in new[]{-1,1})for(int k=0;k<4;k++)
            {
                float z=-.10f+k*.18f,x=lr*(.265f-.027f*k);
                Vector3 a=J(x-.036f,.245f,z-.039f),b=J(x+.036f,.245f,z-.039f);
                Vector3 d=J(x-.030f,.245f,z+.039f),e=J(x+.030f,.245f,z+.039f);
                Vector3 tip=J(x*.88f,.085f,z+.052f);
                art.Quad(a,d,e,b,Shade,.015f,.84f,channel);
                art.Tri(a,b,tip,Bone,.015f,.84f,channel);
                art.Tri(b,e,tip,Pale,.015f,.84f,channel);
                art.Tri(e,d,tip,Pale,.015f,.84f,channel);
                art.Tri(d,a,tip,Shade,.015f,.84f,channel);
            }
            // Dark angular brow/ink accents and crimson connecting seams.
            foreach(int lr in new[]{-1,1})
            {
                art.Tri(J(lr*.20f,.335f,-.35f),J(lr*.33f,.31f,-.11f),J(lr*.28f,.36f,.12f),Ink,.012f,.80f,channel);
                art.Tri(J(lr*.09f,.425f,-.15f),J(lr*.23f,.39f,.10f),J(lr*.17f,.39f,.30f),Red,.025f,.80f,channel);
            }
        }
        // Closed hot pressure fin through the mouth. Appears on the same
        // immediate cast and opens outward after the jaw converges.
        Vector3[] core=[contact+P(0,0,-.35f*size),contact,contact+P(0,0,.75f*size)];
        art.Loft(core,right,up,[.015f*size,.14f*size,.025f*size],
            [.012f*size,.055f*size,.015f*size],Hot,Red,.06f,.86f,3,6);
        var mat=new ShaderMaterial{Shader=Paint};
        mat.SetShaderParameter("phase",0f);
        mat.SetShaderParameter("jaw_up",up);
        mat.SetShaderParameter("jaw_open",size*.30f);
        var fx=new MeshInstance3D{Name=finale?"SooZagaSweepFx":"SooFangFx",Mesh=art.Bake(),MaterialOverride=mat,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,ExtraCullMargin=2.0f,VisibilityRangeEnd=48};
        parent.AddChild(fx,true);fx.GlobalPosition=from+Vector3.Up*1.05f;
        var tween=fx.CreateTween();
        // Existing longest Bankai cast accent is .74 s. Same cleanup.
        tween.TweenMethod(Callable.From<float>(t=>mat.SetShaderParameter("phase",t)),0f,1f,.74f);
        tween.TweenCallback(Callable.From(fx.QueueFree));
    }
}
