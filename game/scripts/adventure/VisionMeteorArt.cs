using Godot;

namespace Adventure;

/// <summary>Original Visionary meteor with a genuinely volumetric, fractured
/// stone shell, not a target-facing disc. One native cue/surface; the existing
/// actual contact was evaluated independently. No physics or damage authority.</summary>
internal static class VisionMeteorArt
{
    static readonly Shader Falling=new(){Code="""
        shader_type spatial;
        render_mode unshaded,cull_disabled,depth_prepass_alpha,shadows_disabled,fog_disabled;
        uniform float phase=0.;
        uniform vec3 impact_position=vec3(0.);
        uniform vec3 travel=vec3(0.);
        uniform vec3 core_center=vec3(0.);
        uniform float core_radius=1.;
        uniform float split_span=0.5;
        varying float envelope;
        varying float channel;
        void vertex(){
            float age=clamp((phase-UV.x)/max(.025,UV.y-UV.x),0.,1.);
            channel=UV2.x;
            if(channel<1.5){
                // Readable fallen mass on an already confirmed hit: the
                // instant contact glint exists even before its afterimage lands.
                VERTEX-=travel*(1.-smoothstep(.015,.14,phase));
            }
            if(channel<.5){
                // Every sector is a true closed rocky wedge. Its shared
                // seams begin as a single solid stone; then the cut faces
                // open in depth, and each whole wedge tumbles away.
                float part=UV2.y;
                vec2 radial=vec2(cos(part),sin(part));
                float split=smoothstep(.18,.58,phase);
                vec2 pivot=core_center.xz+radial*core_radius*.46;
                vec2 local=VERTEX.xz-pivot;
                float a=split*(.31+.25*sin(part*2.1));
                float cs=cos(a),sn=sin(a);
                VERTEX.xz=pivot+vec2(local.x*cs-local.y*sn,local.x*sn+local.y*cs)+radial*split*split_span;
                VERTEX.y+=split*core_radius*(-.56+.36*sin(part*1.9));
                envelope=smoothstep(0.,.04,age)*(1.-smoothstep(.48,1.,age));
            }else if(channel<1.5){
                envelope=smoothstep(0.,.05,age)*(1.-smoothstep(.24,1.,age));
            }else if(channel<2.5){
                // Small true 3D debris bursts from the original contact;
                // it is residue only, not new projectiles.
                VERTEX=impact_position+(VERTEX-impact_position)*mix(.24,1.,smoothstep(.04,.68,age));
                VERTEX.y+=.18*sin(age*.3*6.2831853);
                envelope=smoothstep(0.,.075,age)*(1.-smoothstep(.41,1.,age));
            }else{
                // Fixed instant floor/chest marks use the same actual target
                // throughout the cue; never follow an enemy or camera.
                envelope=smoothstep(0.,.04,age)*(1.-smoothstep(.30,1.,age));
            }
        }
        void fragment(){
            ALBEDO=COLOR.rgb;
            EMISSION=COLOR.rgb*(channel<.5?.055:.21)*envelope;
            ALPHA=COLOR.a*envelope;
        }
        """};

    static readonly Color Basalt=new("28252f"),Ash=new("77707b"),Iron=new("433944"),
        Cinder=new("d4754d"),Gold=new("e7a06c"),White=new("ffe5bd"),Violet=new("bb9ce6");
    static float Seed(int i)=>((i*73+41)%211)/210f;

    internal static void Draw(Node3D parent,Vector3 from,Vector3 to,Vector3 forward,Vector3 cameraForward,int id,bool peak)
    {
        if(!GodotObject.IsInstanceValid(parent)||id is not (11 or 12))return;
        bool finale=id==12;
        var aim=to-from;
        if(aim.LengthSquared()<.001f)aim=forward;
        var axis=aim.LengthSquared()>.0001f?aim.Normalized():Vector3.Forward;
        float length=Mathf.Clamp((to-from).Length(),.40f,20f);
        Vector3 hit=axis*length; // exact legacy visual locus
        float radius=finale?(peak?1.43f:1.25f):(peak?.68f:.59f);
        float fall=finale?3.1f:1.75f; // exact legacy arrival vector
        float splitSpan=finale?(peak?.69f:.62f):.32f;
        Vector3 center=hit+Vector3.Up*(finale?1.50f:.86f);
        Vector3 floor=hit-Vector3.Up*.98f;
        Vector3 view=cameraForward.LengthSquared()>.0001f?cameraForward.Normalized():Vector3.Back;
        using var surface=new SurfaceTool();surface.Begin(Mesh.PrimitiveType.Triangles);
        void V(Vector3 p,Color color,float born,float end,int channel,float sector)
        {surface.SetColor(color.SrgbToLinear());surface.SetUV(new(born,end));surface.SetUV2(new(channel,sector));surface.AddVertex(p);}
        void T(Vector3 a,Vector3 b,Vector3 c,Color color,float born,float end,int channel,float sector=0)
        {V(a,color,born,end,channel,sector);V(b,color,born,end,channel,sector);V(c,color,born,end,channel,sector);}
        void Q(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color,float born,float end,int channel,float sector=0)
        {T(a,b,c,color,born,end,channel,sector);T(a,c,d,color,born,end,channel,sector);}
        void Strip(Vector3 a,Vector3 b,float w0,float w1,Color color,float born,float end,int channel)
        {
            var side=view.Cross(b-a).Normalized();
            if(side.LengthSquared()<.001f)side=Vector3.Right;
            Q(a-side*w0,a+side*w0,b+side*w1,b-side*w1,color,born,end,channel);
        }

        // Three ragged latitude loops, two samples per sector and common
        // poles: adjoining sectors share exact vertices at rest.
        int sectors=finale?8:5,cols=sectors*2;
        Vector3[,] ring=new Vector3[3,cols];
        float[] latitude=[-.57f,0,.57f];
        for(int row=0;row<3;row++)
        for(int i=0;i<cols;i++)
        {
            float theta=i*Mathf.Tau/cols;
            float y=latitude[row];
            float width=radius*Mathf.Sqrt(1-y*y)*(.80f+.19f*Seed(i+37*row));
            float h=radius*(y+(.084f*(Seed(i+13+37*row)-.5f)));
            ring[row,i]=center+new Vector3(Mathf.Cos(theta)*width,h,Mathf.Sin(theta)*width);
        }
        var crown=center+new Vector3(radius*.04f,radius*.98f,-radius*.10f);
        var sole=center+new Vector3(-radius*.09f,-radius*.96f,radius*.06f);
        var light=new Vector3(-.43f,.86f,.28f).Normalized();
        Color Facet(Vector3 a,Vector3 b,Vector3 c,int i)
        {
            // Painted directional value gives the irregular boulder legible
            // volume in both Compatibility and Forward+, not glowing gem fill.
            var normal=((a+b+c)/3-center).Normalized();
            float lit=Mathf.Clamp(.46f+.44f*normal.Dot(light)+.19f*(Seed(i)-.5f),0,1);
            var color=Basalt.Lerp(Ash,lit);
            if(normal.Y<-.31f&&i%3==0)color=color.Lerp(Cinder,.34f);
            return color;
        }
        void Rock(Vector3 a,Vector3 b,Vector3 c,int i,float sector)=>T(a,b,c,Facet(a,b,c,i),-.045f,.74f,0,sector);
        for(int part=0;part<sectors;part++)
        {
            float theta=(part+.5f)*Mathf.Tau/sectors;
            for(int j=0;j<2;j++)
            {
                int a=part*2+j,b=(a+1)%cols,k=a*11;
                Rock(sole,ring[0,b],ring[0,a],k,theta);
                Rock(crown,ring[2,a],ring[2,b],k+1,theta);
                for(int row=0;row<2;row++)
                {
                    Rock(ring[row,a],ring[row,b],ring[row+1,b],k+2+row*2,theta);
                    Rock(ring[row,a],ring[row+1,b],ring[row+1,a],k+3+row*2,theta);
                }
            }
            // Actual solid cut faces, invisible inside the joined mass,
            // then revealed as each complete wedge separates in depth.
            for(int edge=0;edge<2;edge++)
            {
                int col=(part*2+edge*2)%cols;
                Vector3[] meridian=[sole,ring[0,col],ring[1,col],ring[2,col],crown];
                for(int row=0;row<4;row++)
                {
                    Color ink=row==1&&part%3==0?Iron.Lerp(Cinder,.36f):Iron.Lerp(Basalt,.46f+Seed(part+row)*.3f);
                    T(center,meridian[row],meridian[row+1],ink,-.045f,.74f,0,theta);
                }
            }
        }
        // Thin hot atmospheric trails behind the falling rock; not flames
        // that claim a second spell. End before fracture opens.
        int tails=finale?14:7;
        for(int i=0;i<tails;i++)
        {
            float a=i*2.399963f;
            var rim=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            var neck=center+rim*radius*(.67f+.23f*Seed(i+6))+Vector3.Up*(radius*.05f+radius*.37f*Seed(i+4));
            var tail=neck+Vector3.Up*(radius*(1.1f+1.5f*Seed(i+2)))+rim*radius*.23f;
            Strip(tail,neck,.006f,.034f*radius,new Color(Cinder,.70f),-.03f,.36f,1);
            Strip(tail.Lerp(neck,.47f),neck,.009f,.015f,new Color(White,.78f),-.02f,.27f,1);
        }

        // The compact instant mark anchors to the real target's chest.
        // Floor ring is an aftermath mark centred directly below it: the
        // existing authoritative Area.Burst footprint still owns the UI.
        float ripple=finale?(peak?2.15f:1.84f):.78f;
        for(int i=0;i<48;i++)
        {
            if(i%12==11)continue;
            float a=i*Mathf.Tau/48,b=(i+.84f)*Mathf.Tau/48;
            Vector3 Point(float ang,float r)=>floor+new Vector3(Mathf.Cos(ang)*r,0,Mathf.Sin(ang)*r);
            Q(Point(a,ripple-.036f),Point(a,ripple),Point(b,ripple),Point(b,ripple-.036f),
                new Color(Violet,.68f),-.05f,.68f,3);
        }
        int rays=finale?14:7;
        for(int i=0;i<rays;i++)
        {
            float a=i*2.399963f;
            var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            var side=radial.Cross(Vector3.Up);
            var foot=hit+radial*(radius*.20f);
            var end=hit+radial*radius*(.83f+Seed(i+7)*.55f)+Vector3.Up*(.15f+.34f*Seed(i+3));
            T(foot-side*.031f,foot+side*.031f,end,new Color(White,.86f),-.05f,.66f,3);
        }
        int crumbs=finale?12:6;
        for(int i=0;i<crumbs;i++)
        {
            float a=i*2.399963f;
            var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            var side=radial.Cross(Vector3.Up).Normalized();
            var c=hit+radial*ripple*(.52f+.39f*Seed(i+12))+Vector3.Up*(-.22f+.70f*Seed(i+8));
            float r=(.08f+.11f*Seed(i+6))*(finale?1.16f:.75f);
            var p=c+side*r;var q=c-side*r*.81f;
            var up=c+Vector3.Up*r*1.22f;var down=c+radial*r*.65f-Vector3.Up*r*.56f;
            float born=.10f+.055f*Seed(i);
            T(p,q,up,Ash,born,.91f,2);
            T(p,up,down,Iron,born,.91f,2);
            T(q,down,up,Gold.Lerp(Ash,.67f),born,.91f,2);
            T(p,down,q,Basalt,born,.91f,2);
        }

        var material=new ShaderMaterial{Shader=Falling};
        material.SetShaderParameter("phase",0f);
        material.SetShaderParameter("impact_position",hit);
        material.SetShaderParameter("travel",-Vector3.Up*fall);
        material.SetShaderParameter("core_center",center);
        material.SetShaderParameter("core_radius",radius);
        material.SetShaderParameter("split_span",splitSpan);
        var cue=new MeshInstance3D{Name="QuincySignature_MeteorSketch",Position=from+Vector3.Up*1.10f,
            Mesh=surface.Commit(),MaterialOverride=material,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            ExtraCullMargin=6.5f};
        parent.AddChild(cue);
        var tween=cue.CreateTween();
        tween.TweenMethod(Callable.From<float>(t=>material.SetShaderParameter("phase",t)),0f,1f,.82f);
        tween.TweenCallback(Callable.From(cue.QueueFree));
    }
}
