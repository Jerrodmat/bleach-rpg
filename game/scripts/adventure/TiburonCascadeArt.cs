using Godot;

namespace Adventure;

// Original water mass for Flood Shark. Same accepted target/line/burst
// as the actual existing casts. No damage or simulation authority.
internal static class TiburonCascadeArt
{
    static readonly Shader Current=new(){Code="""
        shader_type spatial;
        render_mode unshaded,cull_disabled,depth_prepass_alpha,shadows_disabled,fog_disabled;
        uniform float phase=0.;
        uniform vec3 impact_position=vec3(0.);
        uniform float cast_range=0.;
        uniform bool finale=false;
        varying float age;
        varying float channel;
        varying float envelope;
        varying float flow;
        void vertex(){
            channel=UV2.x;
            flow=UV2.y;
            age=clamp((phase-UV.x)/max(.025,UV.y-UV.x),0.,1.);
            if((finale&&channel<.5)||(channel>1.5&&channel<2.5)){
                // Entire closed crest grows from true target contact.
                // Convex scaling toward that point preserves the footprint.
                float extent=channel<.5?mix(.48,1.,smoothstep(0.,.27,age)):
                    mix(.30,1.,smoothstep(.03,.68,age));
                VERTEX=impact_position+(VERTEX-impact_position)*extent;
            }
            envelope=smoothstep(0.,.045,age)*(1.-smoothstep(channel<.5?.47:.29,1.,age));
        }
        void fragment(){
            float glint=pow(1.-abs(dot(normalize(NORMAL),normalize(VIEW))),2.);
            float curl=0.5+0.5*sin(flow*26.-phase*(11.+cast_range*.13));
            vec3 water=COLOR.rgb;
            if(channel<.5)water=mix(water,vec3(.62,.92,.98),glint*.19+curl*.08);
            ALBEDO=water;
            EMISSION=water*(channel<.5?.075:.16)*envelope;
            ALPHA=COLOR.a*envelope;
        }
        """};
    static readonly Color Deep=new("173f71"),Surf=new("287fba"),Cyan=new("44c7da"),
        Foam=new("e4faff"),Pale=new("95dfea");

    internal static void Draw(Node3D parent,Vector3 from,Vector3 to,Vector3 forward,int id,float range,bool peak)
    {
        if(id is not (11 or 12)||!GodotObject.IsInstanceValid(parent))return;
        bool finale=id==12;
        var hit=to-from;
        float length=hit.Length();
        // A close self/aim fallback is only a small source cue, never an
        // invented long beam. Actual attack casts always have a live target.
        if(!float.IsFinite(length)||range<=0||length>range+.02f)return;
        var axis=length>.001f?hit/length:forward.Normalized();
        if(axis.LengthSquared()<.001f)axis=Vector3.Forward;
        var right=axis.Cross(Vector3.Up).Normalized();
        if(right.LengthSquared()<.001f)right=Vector3.Right;
        var up=right.Cross(axis).Normalized();
        Vector3 P(float x,float y,float z)=>right*x+up*y+axis*z;
        using var st=new SurfaceTool();st.Begin(Mesh.PrimitiveType.Triangles);
        void V(Vector3 p,Color color,float start,float end,int channel,float flow)
        {
            st.SetColor(color.SrgbToLinear());st.SetUV(new(start,end));st.SetUV2(new(channel,flow));st.AddVertex(p);
        }
        void T(Vector3 a,Vector3 b,Vector3 c,Color col,float start,float end,int channel,float u=0,float v=0,float w=0)
        {V(a,col,start,end,channel,u);V(b,col,start,end,channel,v);V(c,col,start,end,channel,w);}
        void Q(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color col,float start,float end,int channel,float u=0,float v=0)
        {T(a,b,c,col,start,end,channel,u,u,v);T(a,c,d,col,start,end,channel,u,v,v);}
        Color C(Color color,float alpha)=>new(color.R,color.G,color.B,alpha);

        // Maintain the real 3D cast reach. A continuous soft compression
        // near the spherical edge avoids flattening whole crest sections
        // into degenerate identical z planes at maximum target distance.
        Vector3 Bound(float x,float y,float z,bool burst)
        {
            if(!burst)
            {
                float lateral=Mathf.Sqrt(x*x+y*y);
                if(lateral>.96f){x*=.96f/lateral;y*=.96f/lateral;}
            }
            float cap=Mathf.Sqrt(Mathf.Max(.0001f,range*range-x*x-y*y));
            float start=cap-.20f;
            if(z>start)
            {
                float excess=z-start;z=start+.19f*excess/(.19f+excess);
            }
            var p=P(x,y,z);
            // All main target-local surfaces remain inside the radius too.
            if(burst&&(p-hit).Length()>2.55f)p=hit+(p-hit).Normalized()*2.55f;
            return p;
        }

        void Tube(float reach,float width,int segments,int sides,int channel,bool transit)
        {
            // Solid taper. Repeated surface facets create rolling veins,
            // not a planar ribbon which disappears from another camera.
            var rings=new Vector3[segments+1,sides];
            for(int row=0;row<=segments;row++)
            for(int k=0;k<sides;k++)
            {
                float t=row/(float)segments,a=k*Mathf.Tau/sides;
                float r=width*(.13f+.87f*Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.Pi*t)),.48f));
                float z=.035f+Mathf.Max(.015f,reach-.09f)*t;
                float lift=transit?-.23f*Mathf.Sin(t*Mathf.Pi):
                    .12f*Mathf.Sin(t*Mathf.Tau)*Mathf.Sin(t*Mathf.Pi);
                rings[row,k]=Bound(r*Mathf.Cos(a),lift+r*.73f*Mathf.Sin(a),z,false);
            }
            for(int row=0;row<segments;row++)
            for(int k=0;k<sides;k++)
            {
                int next=(k+1)%sides;float u=row/(float)segments,v=(row+1f)/segments;
                Color shade=k<sides/2?Surf.Lerp(Cyan,.65f):Deep.Lerp(Surf,.44f);
                if(k==sides/4||k==(sides/4+1)%sides)shade=Pale;
                Q(rings[row,k],rings[row,next],rings[row+1,next],rings[row+1,k],
                    C(shade,transit?.39f:.88f),-.04f,transit?.43f:.68f,channel,u,v);
            }
            var first=Bound(0,0,.035f,false);
            var last=Bound(0,0,Mathf.Max(.05f,reach-.055f),false);
            for(int k=0;k<sides;k++)
            {
                T(first,rings[0,(k+1)%sides],rings[0,k],C(Deep,transit?.39f:.88f),-.04f,.55f,channel);
                T(last,rings[segments,k],rings[segments,(k+1)%sides],C(Foam,transit?.39f:.8f),-.04f,.55f,channel,1,1,1);
            }
        }

        if(finale)
        {
            // Closed curved cross-section of a curling waterfall/crest.
            // The inner lip turns back underneath its foam edge. Each
            // span is physically thick and closes at the tapered sides.
            Vector2[] profile=
            [
                new(-.68f,-.75f),new(-.56f,-1.12f),new(.06f,-1.22f),new(.76f,-.96f),
                new(1.36f,-.49f),new(1.63f,.05f),new(1.55f,.58f),new(1.24f,.84f),
                new(.86f,.67f),new(.98f,.36f),new(1.00f,.03f),new(.55f,-.23f),
                new(-.11f,-.23f),new(-.54f,-.13f)
            ];
            const int slices=16;
            float width=peak?2.27f:2.09f;
            float height=peak?1.05f:1f;
            var ring=new Vector3[slices+1,profile.Length];
            for(int row=0;row<=slices;row++)
            {
                float s=2f*row/slices-1;
                float taper=.17f+.83f*Mathf.Sqrt(Mathf.Max(0,1-s*s));
                float curl=.10f*Mathf.Sin(Mathf.Pi*s);
                for(int k=0;k<profile.Length;k++)
                {
                    var p=profile[k];
                    ring[row,k]=Bound(width*s,p.X*taper*height,length+p.Y*taper+curl,true);
                }
            }
            for(int row=0;row<slices;row++)
            for(int k=0;k<profile.Length;k++)
            {
                int next=(k+1)%profile.Length;
                Color shade=k is 5 or 6 or 7?Foam:k is 8 or 9?Pale:k is 3 or 4 or 10?Cyan:
                    k is 0 or 1 or 12 or 13?Deep:Surf;
                Q(ring[row,k],ring[row,next],ring[row+1,next],ring[row+1,k],C(shade,.90f),
                    -.045f,.77f,0,row/(float)slices,(row+1f)/slices);
            }
            // Ear-clipped cap triangulation respects the actual concavity.
            int[] caps=Geometry2D.TriangulatePolygon(profile);
            for(int i=0;i<caps.Length;i+=3)
            {
                T(ring[0,caps[i]],ring[0,caps[i+2]],ring[0,caps[i+1]],C(Deep,.86f),-.045f,.77f,0);
                T(ring[slices,caps[i]],ring[slices,caps[i+1]],ring[slices,caps[i+2]],C(Deep,.86f),-.045f,.77f,0,1,1,1);
            }
            // Thin low-opacity feeder conveys water moving toward the
            // target, without implying an extra hit along this path.
            Tube(Mathf.Max(.07f,length),.16f,10,8,1,true);
        }
        else
        {
            // The actual Line pierces through the primary up to its
            // authored range. This narrow visible stream has no fake end
            // impact, and never extends past the one-metre side boundary.
            Tube(length<.01f?.07f:range,peak?.77f:.68f,18,12,0,false);
        }

        // Immediate contact ripple is the same real target chest, even
        // while the closed crest expands. No delayed second attack.
        const int n=24;
        Vector3 Ripple(float r,int k)
        {
            float a=k*Mathf.Tau/n;
            return finale?Bound(Mathf.Cos(a)*r,-.66f,length+Mathf.Sin(a)*r,true):
                Bound(Mathf.Cos(a)*r,Mathf.Sin(a)*r,length,false);
        }
        for(int i=0;i<n;i++)
            Q(Ripple(finale?.70f:.44f,i),Ripple(finale?.85f:.58f,i),
                Ripple(finale?.85f:.58f,i+1),Ripple(finale?.70f:.44f,i+1),C(Foam,.95f),-.045f,.38f,3);
        for(int k=0;k<8;k++)
        {
            float a=k*Mathf.Tau/8;
            var b=Bound(.23f*Mathf.Cos(a),.23f*Mathf.Sin(a),length,finale);
            var c=Bound(.60f*Mathf.Cos(a+.06f),.60f*Mathf.Sin(a+.06f),length,finale);
            T(hit,b,c,C(Pale,.84f),-.045f,.34f,3);
        }

        // Closed small water droplets, not a secondary projectile. Every
        // one remains inside the true radius/line and cast reach.
        for(int k=0;k<(finale?16:8);k++)
        {
            float s=(k+.5f)/(finale?16f:8f),a=k*2.39996f;
            float r=finale?(.71f+s*.99f):(.36f+s*.33f);
            float x=Mathf.Cos(a)*r,y=finale?.35f+.85f*s:Mathf.Sin(a)*r;
            float z=length+(finale?Mathf.Sin(a)*r*.57f:0);
            float w=finale?.076f+s*.054f:.042f;
            Vector3 A=Bound(x-w,y-w,z,finale),B=Bound(x+w,y-w,z,finale),
                D=Bound(x,y+w*1.9f,z-w,finale),E=Bound(x,y-w,z+w,finale);
            T(A,B,D,C(Cyan,.88f),.07f,.87f,2);
            T(A,D,E,C(Pale,.90f),.07f,.87f,2);
            T(B,E,D,C(Surf,.83f),.07f,.87f,2);
            T(A,E,B,C(Cyan,.85f),.07f,.87f,2);
        }
        st.GenerateNormals();
        var mat=new ShaderMaterial{Shader=Current};
        mat.SetShaderParameter("phase",0f);
        mat.SetShaderParameter("impact_position",hit);
        mat.SetShaderParameter("cast_range",range);
        mat.SetShaderParameter("finale",finale);
        var node=new MeshInstance3D{Name="ArrancarSignature_FloodShark",
            Position=from+Vector3.Up*1.10f,Mesh=st.Commit(),MaterialOverride=mat,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,ExtraCullMargin=5};
        parent.AddChild(node);
        var tween=node.CreateTween();
        tween.TweenMethod(Callable.From<float>(p=>mat.SetShaderParameter("phase",p)),0f,1f,finale?.82f:.58f);
        tween.TweenCallback(Callable.From(node.QueueFree));
    }
}
