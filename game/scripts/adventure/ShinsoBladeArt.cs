using Godot;

namespace Adventure;

// ART29: one actual contiguous faceted steel silhouette rather than many
// independent camera-facing strips. Pure render envelope, no hit authority.
internal static class ShinsoBladeArt
{
    internal static bool Enabled=!OS.GetCmdlineUserArgs().Contains("classic-shinso-steel");
    internal static readonly bool AcceptedAxisEnabled=OS.GetCmdlineUserArgs().Contains("shinso-accepted-axis");
    static readonly ArrayMesh?[] Meshes=new ArrayMesh?[3];
    static readonly Shader Steel=new(){Code="""
        shader_type spatial;
        render_mode unshaded, cull_back, depth_draw_never, shadows_disabled, fog_disabled;
        uniform float phase=0.0;
        uniform vec4 stroke=vec4(0.0);
        uniform vec3 steel_start=vec3(0.0);
        uniform vec3 steel_axis=vec3(0.0,0.0,-1.0);
        uniform vec3 cast_start=vec3(0.0);
        uniform vec3 cast_axis=vec3(0.0,0.0,-1.0);
        varying float opacity;
        vec3 side_for(vec3 axis) {
            vec3 h=normalize(axis);
            vec3 side=cross(vec3(0.0,1.0,0.0),h);
            if(dot(side,side)<0.001)side=cross(vec3(0.0,0.0,1.0),h);
            return normalize(side);
        }
        void vertex(){
            bool grain=UV.y>0.5;
            vec3 axis=grain?cast_axis:steel_axis;
            vec3 side=side_for(axis);
            vec3 up=normalize(cross(normalize(axis),side));
            vec3 anchor=grain?cast_start:steel_start;
            vec3 p=VERTEX;
            if(grain){
                float a=UV.x*6.2831853;
                p.x+=cos(a)*stroke.w;
                p.y+=sin(a)*stroke.w*.74;
                opacity=stroke.z;
            }else{
                p.z*=stroke.x;
                opacity=stroke.y;
            }
            VERTEX=anchor+side*p.x+up*p.y+axis*p.z;
        }
        void fragment(){
            ALBEDO=COLOR.rgb;
            EMISSION=COLOR.rgb*.09;
            ALPHA=COLOR.a*opacity*(1.0-step(1.0,phase));
        }
        """};
    internal static Vector4 Sample(float seconds,bool peak)
    {
        // Exactly the existing real local Shinso pose's committed pulse.
        float arrive=peak?.047f:.070f,hold=peak?.071f:.089f,end=peak?.114f:.153f;
        float reach=Mathf.SmoothStep(.014f,arrive,seconds)*(1-Mathf.SmoothStep(hold,end,seconds));
        float opacity=Mathf.SmoothStep(.012f,.022f,seconds)*(1-Mathf.SmoothStep(end-.018f,end,seconds));
        // A short Bankai-only steel dust impression, not poison or a
        // second strike. Static old aim anchor, never follows the caster.
        float dust=peak?Mathf.SmoothStep(.062f,.102f,seconds)*(1-Mathf.SmoothStep(.128f,.255f,seconds)):0;
        float drift=peak?.35f*Mathf.SmoothStep(.07f,.255f,seconds):0;
        return new(reach,opacity,dust,drift);
    }

    static ArrayMesh Build(bool peak,bool finisher)
    {
        using var st=new SurfaceTool();st.Begin(Mesh.PrimitiveType.Triangles);
        float width=peak?.113f:.078f,depth=peak?.038f:.026f;
        Color[] sides=[new("8499af"),new("f3f0e6"),new("cdd9e4"),new("899bad"),new("85939f"),new("343e4d")];
        // A six-sided steel section, with planar facets and a genuine
        // thickness; z is longitudinal fraction. Render basis is proper,
        // not a negative-scale reflection. Clockwise front faces.
        Vector2[] shape=[new(-1,0),new(-.58f,1),new(.49f,1),new(1,0),new(.56f,-1),new(-.50f,-1)];
        float[] stations=[0,.45f,.84f,.96f],taper=[1,.98f,.90f,.62f];
        const float roll=.32f;
        var rows=new Vector3[stations.Length,shape.Length];
        for(int row=0;row<stations.Length;row++)
        for(int i=0;i<shape.Length;i++)
        {
            Vector2 q=new Vector2(shape[i].X*width,shape[i].Y*depth).Rotated(roll)*taper[row];
            rows[row,i]=new(q.X,q.Y,stations[row]);
        }
        void Tri(Vector3 a,Vector3 b,Vector3 c,Color color,float angle=0,bool grain=false)
        {
            foreach(var p in new[]{a,b,c})
            {
                st.SetColor(color.SrgbToLinear());st.SetUV(new(grain?angle:p.Z,grain?1:0));st.AddVertex(p);
            }
        }
        for(int row=0;row<stations.Length-1;row++)
        for(int i=0;i<shape.Length;i++)
        {
            int j=(i+1)%shape.Length;
            Tri(rows[row,i],rows[row,j],rows[row+1,j],sides[i]);
            Tri(rows[row,i],rows[row+1,j],rows[row+1,i],sides[i]);
        }
        for(int i=0;i<shape.Length;i++)
        {
            int j=(i+1)%shape.Length;
            Tri(Vector3.Zero,rows[0,j],rows[0,i],sides[i]);
            Tri(rows[stations.Length-1,i],rows[stations.Length-1,j],Vector3.Back,
                sides[i].Lightened(.16f));
        }
        int count=peak?(finisher?18:14):0;
        for(int i=0;i<count;i++)
        {
            float a=i*.381966f-Mathf.Floor(i*.381966f);
            float r=.055f+.035f*((i*19%11)/10f),ang=a*Mathf.Tau;
            float z=.29f+.68f*((i*11%count)/(float)Mathf.Max(1,count-1));
            Vector3 c=new(Mathf.Cos(ang)*r,Mathf.Sin(ang)*r,z);
            float s=.022f+.012f*(i%3);
            Vector3 p=c+new Vector3(-s,0,-.006f),q=c+new Vector3(s,0,-.002f),
                h=c+new Vector3(0,s*.83f,.009f),v=c+new Vector3(0,-s*.73f,0);
            Tri(p,h,q,sides[1],a,true);Tri(p,v,h,sides[2],a,true);
            Tri(q,h,v,sides[3],a,true);Tri(p,q,v,sides[1],a,true);
        }
        return st.Commit();
    }

    internal static void Draw(Node3D parent,Vector3 from,Vector3 to,Vector3 forward,
        bool peak,bool finisher,ReleaseRegalia? owner,Vector3? acceptedContact=null)
    {
        // Original SchoolSignatures horizontal direction, clamp, and chest
        // line exactly for gallery, unreleased, or non-live owner routes.
        Vector3 delta=to-from;Vector3 flat=new(delta.X,0,delta.Z);
        if(flat.LengthSquared()<.01f)flat=new(forward.X,0,forward.Z);
        if(flat.LengthSquared()<.01f)flat=Vector3.Forward;
        float reach=Mathf.Clamp(flat.Length(),1.4f,20f);
        // Old Drawing used normalized fallback if the input was coincident.
        Vector3 aim=flat.Normalized()*reach;
        Vector3 at=from+Vector3.Up*1.05f;
        Vector3 initial=Vector3.Up*.36f,end=initial+aim,last=initial;
        // Only the real damage resolver may supply this actual contact in
        // the same original world-actor coordinates. All old direct routes
        // still use the previous horizontal ray. Do not normalize or clamp
        // away the accepted target height; steel's length is a visual span.
        if(AcceptedAxisEnabled&&acceptedContact is {} actual&&actual.IsFinite()&&
           (actual-at-initial).LengthSquared()>.0001f)
        {end=actual-at;aim=end-initial;}
        float duration=peak?.69f:.49f;
        int index=peak?(finisher?2:1):0;
        var mat=new ShaderMaterial{Shader=Steel};
        mat.SetShaderParameter("cast_start",initial);mat.SetShaderParameter("cast_axis",aim);
        mat.SetShaderParameter("steel_start",initial);mat.SetShaderParameter("steel_axis",aim);
        mat.SetShaderParameter("phase",0f);mat.SetShaderParameter("stroke",Vector4.Zero);
        var fx=new MeshInstance3D{
            Name="ZanShinsoContinuousSteel",Position=at,MaterialOverride=mat,
            Mesh=Meshes[index]??=Build(peak,finisher),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,ExtraCullMargin=3,
            CustomAabb=new Aabb(initial.Min(end),initial.Max(end)-initial.Min(end)).Grow(2.25f)
        };
        parent.AddChild(fx);
        void Tick(float phase)
        {
            float seconds=phase*duration;
            if(seconds<=(peak?.114f:.153f)&&owner?.ShinsoBladeAnchor is {} anchor&&
                GodotObject.IsInstanceValid(anchor)&&!anchor.IsQueuedForDeletion())
            {
                // Read the live model's actual blade base, not a detached
                // world-space start guessed from the player's feet. Fixed
                // original endpoint, bounded fallback across teleports/fold.
                Vector3 p=parent.ToLocal(anchor.GlobalPosition)-at;
                if(p.DistanceTo(initial)<=1.95f&&p.DistanceTo(end)>.18f)
                {
                    last=p;mat.SetShaderParameter("steel_start",last);
                    mat.SetShaderParameter("steel_axis",end-last);
                }
            }
            mat.SetShaderParameter("phase",phase);
            mat.SetShaderParameter("stroke",Sample(seconds,peak));
        }
        Tick(0);
        var tween=fx.CreateTween();
        tween.TweenMethod(Callable.From<float>(Tick),0f,1f,duration);
        tween.TweenCallback(Callable.From(fx.QueueFree));
    }
}
