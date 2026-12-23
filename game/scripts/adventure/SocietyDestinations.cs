using Godot;

namespace Adventure;

public partial class WorldArt
{
    // The center of each site is also the field objective. Keep the level
    // approaches open from both side streets and from the south.
    private void IronBellDojo()
    {
        Lot(95,33);
        const string bronze="465557", patina="628074", iron="1c2a36", lacquer="99272b";
        const float rear=-17.8f;
        // A seal painted flush with the exercise floor. The ring has no
        // individual collision shapes, even where the surface changes color.
        B(0,.007f,0,27,.012f,27,"cda880");
        for(int i=-13;i<=13;i++)B(i,.015f,0,.018f,.003f,26.95f,"ae865e");
        bool sculpt=IronBellDojoArt.Enabled;
        if(!sculpt)
        {
            for(int i=0;i<64;i++)
            {
                float angle=i*Mathf.Tau/64;
                var spin=new Basis(Vector3.Up,angle);
                void InkMark(float r,float w,float d,string tone)
                {
                    var p=new Vector3(lotX,.027f,lotZ)+spin*new Vector3(0,0,r);
                    Piece(0,p,new(w,.008f,d),tone,spin);
                }
                InkMark(11.9f,1.173f,.27f,iron);
                InkMark(11.16f,1.1f,.28f,lacquer);
                InkMark(4.24f,.42f,.16f,lacquer);
                if(i%4==0) InkMark(10.43f,.24f,i%16==0?1.13f:.55f,iron);
            }
        }
        // An open belfry with a cast bronze bell, raised bosses and suspended
        // striker. The front lip projects into the courtyard, beyond the ring.
        B(0,.52f,rear,19,1.04f,7.6f,Shale,true);
        B(0,1.09f,rear,19.37f,.16f,7.83f,"aa8862");
        B(0,10.42f,rear,17.9f,1,5.17f,Beam,true);
        TileRoof(0,11.37f,rear,22.28f,10.61f,3.14f,true);
        B(0,14.68f,rear,11,.49f,1.58f,iron);
        if(sculpt)
        {
            Collider(new(lotX,5.47f,lotZ+rear),new(4.58f,5.64f,4.67f));
            IronBellDojoArt.Mount(_solid,new Transform3D(_district,_district*new Vector3(lotX,0,lotZ)));
        }
        else
        {
            L(new(0,8.73f,rear),new(0,10.18f,rear),1.08f,Brass);
            L(new(0,8.08f,rear),new(0,9.1f,rear),3.8f,bronze);
            L(new(0,3.09f,rear),new(0,8.28f,rear),5.23f,bronze);
            L(new(0,2.51f,rear),new(0,3.12f,rear),5.83f,iron);
            Collider(new(lotX,5.47f,lotZ+rear),new(4.58f,5.64f,4.67f));
            for(int j=0;j<5;j++)
            {
                float y=j switch {0=>2.52f,1=>3.32f,2=>5.95f,3=>6.29f,_=>8.19f};
                L(new(0,y,rear),new(0,y+.15f,rear),j==0?5.93f:5.35f,j==2?Brass:patina);
            }
            for(int j=0;j<7;j++)
            {
                float angle=(j+.5f)*Mathf.Tau/7;
                var n=new Vector3(Mathf.Cos(angle),0,-Mathf.Sin(angle));
                var t=new Vector3(-n.Z,0,n.X);
                for(int row=0;row<3;row++)
                for(int col=-1;col<=1;col++)
                {
                    var start=new Vector3(0,6.79f+row*.47f,rear)+n*2.3f+t*(col*.52f);
                    L(start,start+n*.21f,.29f,Brass);
                }
            }
            L(new(-4.28f,4.25f,-14.53f),new(4.28f,4.25f,-14.53f),.67f,Wood);
        }
        for(int s=-1;s<=1;s+=2)
        {
            L(new(s*3.23f,4.25f,-14.53f),new(s*3.93f,10.25f,-15.27f),.107f,"dfb474");
            if(!sculpt)L(new(s*3.84f,4.25f,-14.53f),new(s*4.05f,4.25f,-14.53f),.7f,Brass);
            for(int k=-1;k<=1;k+=2)
            {
                float x=7.1f*s,z=rear+k*2.53f;
                B(x,5.66f,z,.93f,11.32f,.93f,lacquer,true);
                B(x,1.92f,z,1.09f,1.8f,1.09f,iron);
                B(x,2.89f,z,1.11f,.18f,1.11f,Brass);
                B(x,10.6f,z,3.61f,.63f,1.62f,Vermilion);
                L(new(x,7.8f,z),new(x-2.64f*s,10.7f,z),.47f,Beam);
            }
            Standard(s*5.47f,10,-14.92f,6.43f,lacquer);
            // Side galleries frame two clear side entries.
            for(int k=-1;k<=1;k+=2)
            {
                float x=19*s,z=k*12;
                B(x,1.94f,z,5.31f,3.88f,13,Jet,true);
                B(x,2.37f,z,5.47f,1.68f,12.87f,Beam);
                TileRoof(x,4.51f,z,7.81f,15.4f,1.74f,false);
                for(int j=-3;j<=3;j++)
                {
                    B(x-2.82f*s,2.08f,z+j*1.77f,.34f,4.16f,.27f,Vermilion);
                    if(j%2==0) LitPanel(x-2.85f*s,2.57f,z+j*1.77f,.47f,.71f,.45f,"ff9a53");
                }
                // Lacquered practice posts with rope-wrapped striking pads.
                B(s*14.96f,1.31f,k*8,.49f,2.62f,.52f,Beam,true);
                L(new(s*14.96f,.83f,k*8),new(s*14.96f,2.16f,k*8),.78f,"cd995e");
                for(int j=0;j<5;j++)
                    B(s*14.96f,1+j*.25f,k*8,.81f,.054f,.81f,Wood);
                B(s*14.96f,1.69f,k*8,.29f,.28f,2.13f,Beam);
            }
            B(s*9,3.66f,17.4f,.41f,7.32f,.41f,Jet,true);
            B(s*8.15f,7.29f,17.4f,3,.16f,.22f,Brass);
            Standard(s*7.58f,7.21f,17.4f,4.48f,lacquer);
        }
    }

    partial void SpringSeedForQa(int index,float height,string tone);
    partial void SpringBlockForQa(Vector2I key,List<(Transform3D Pose,Color Tint)>[] groups);

    private void HealingSpring()
    {
        Lot(-95,33);
        const string leaf="41745c", bamboo="749454";
        Hall(0,-16.9f,23,9.6f,1,false);
        // Stepping stones surround a spring fed by hollow bamboo pipes. The
        // first stone is just outside the five-meter interaction radius.
        bool carved=SpringBasinArt.Enabled;
        List<(float Height,string Tone)>? seeds=carved?new(19):null;
        if(carved)Collider(new(lotX,.22f,lotZ-8.74f),new(16,.44f,5.98f));
        else B(0,.22f,-8.74f,16,.44f,5.98f,Shale,true);
        SpringWater();
        for(int j=-9;j<=9;j++)
        {
            float x=j*.9f,y=.49f+townRoll.NextSingle()*.26f;
            string tone=Tone(Shale,"71766e","638176");SpringSeedForQa(j+9,y,tone);seeds?.Add((y,tone));
            if(!carved)Piece(3,new(lotX+x,y*.5f,lotZ-5.82f),new(1.54f,y,1.35f),tone,
                new Basis(Vector3.Up,j*.39f));
            if(j%3==0) Crown(x,.63f,-5.87f,1.25f,.54f,.81f,"859c56");
        }
        for(int s=-1;s<=1;s+=2)
        {
            Standard(s*5.29f,5.59f,-10.42f,3.97f,leaf);
            B(s*5.29f,5.72f,-11.32f,.14f,.14f,2.1f,Beam);
            if(!carved)
            {
                B(s*7.84f,.42f,-8.78f,.54f,.84f,5.56f,Shale);
                L(new(s*3.28f,.44f,-10.68f),new(s*3.28f,2.11f,-10.68f),.26f,bamboo);
                L(new(s*3.28f,1.92f,-11.13f),new(s*3.28f,1.66f,-9.19f),.32f,bamboo);
                L(new(s*3.28f,1.64f,-9.23f),new(s*3.28f,1.62f,-9.11f),.19f,Jet);
                L(new(s*3.28f,.51f,-9.08f),new(s*3.28f,1.61f,-9.13f),.105f,"a5eae6");
            }
            StoneLamp(s*8.33f,-3.55f);
            StoneLamp(s*6.85f,10.92f);
            Sakura(s*11.75f,-6.87f,1.81f);
            Sakura(s*15.78f,8.47f,1.43f);
            Bench(s*9.57f,5.74f);
            if(s<0)
            {
                // The sleeve from Suzu's story, left hanging over the bench.
                B(-9.12f,.68f,5.77f,.64f,.12f,.91f,"30416d");
                B(-9.12f,.47f,6.21f,.64f,.47f,.09f,"30416d");
                B(-9.12f,.31f,6.27f,.64f,.064f,.047f,Chalk);
            }
            for(int k=0;k<15;k++)
            {
                float x=s*(16+townRoll.NextSingle()*5),z=-18+k*.77f;
                float h=5.7f+townRoll.NextSingle()*5.4f;
                L(new(x,0,z),new(x,h,z),.18f,bamboo);
                for(int j=1;j<h;j++) L(new(x,j,z),new(x,j+.07f,z),.22f,leaf);
                for(int j=0;j<3;j++)
                {
                    var branch=new Vector3(x+s*(j%2==0?1:-1)*1.04f,h-j*1.26f,z+.32f);
                    L(new(x,h-j*1.26f-.6f,z),branch,.081f,leaf);
                    BambooFan(branch,Tone("78af59",leaf,"b7bb63"));
                }
            }
            for(int j=0;j<8;j++)
            {
                float x=s*(5.88f+j*1.61f);
                Crown(x,.59f,14,2.34f,1.34f,1.89f,leaf);
                Crown(x,.89f,14.2f,1.31f,.67f,.97f,j%2==0?"b59bd9":"ffe5cd");
            }
        }
        if(carved)SpringBasinArt.Mount(_solid,new Transform3D(_district,_district*new Vector3(lotX,0,lotZ)),seeds!.ToArray());
        SpringGarden();
    }

    private ShaderMaterial? poolFinish;
    private ShaderMaterial? silkFinish;

    private void DyeWharf()
    {
        Lot(35,-221);
        bool weave=dyeWatchWeave;
        TimberHouse(-13,-16.83f,true,false);
        TimberHouse(13,-16.83f,false,false);
        TimberHouse(0,-16.83f,true,false);
        // One subdivided cloth batch for the whole open-air dye yard. Each
        // bolt's top is fixed to a rack, while the hem catches the breeze.
        silkFinish??=new ShaderMaterial{Shader=new Shader{Code="""
            shader_type spatial;
            render_mode world_vertex_coords, cull_disabled, specular_disabled;
            uniform bool rukongai_watch_weave = false;
            varying flat float bolt_height;
            void vertex(){
                bolt_height=length(MODEL_MATRIX[2].xyz);
                float hem=clamp(.5-(VERTEX.y-MODEL_MATRIX[3].y)/length(MODEL_MATRIX[2].xyz),0.,1.);
                float wave=sin(TIME*2.3+VERTEX.x*1.12-hem*5.);
                VERTEX.z+=hem*(.44+.4*wave+.11*sin(VERTEX.x*6.+TIME*1.6));
                VERTEX.y+=hem*hem*(.24+.21*wave);
                VERTEX.x+=hem*.21*sin(TIME*1.26+VERTEX.x*.58);
            }
            void fragment(){
                // Offset each row of printed waves by half a repeat. Use
                // a wider border at the weighted hem than along the selvedges.
                vec2 p=UV*vec2(3.,9.);
                vec2 arc=vec2(fract(p.x+floor(p.y)*.5)-.5,(fract(p.y)-1.)*.5);
                if(length(arc)>.5)arc=vec2(.5-abs(arc.x),arc.y+.5);
                float aa=max(.003,.55*length(fwidth(p)));
                float ripple=abs(length(arc)-.45)-.022;
                ripple=min(ripple,abs(length(arc)-.328)-.01);
                float pattern=(1.-smoothstep(-aa,aa,ripple))*(1.-smoothstep(.09,.36,aa));
                vec2 hem=(.5-abs(UV-.5))*vec2(1.,2.2);
                float edge=min(hem.x,hem.y);
                float piping=1.-smoothstep(.004,.012,abs(edge-.045));
                piping=max(piping,1.-smoothstep(.022,.032,edge));
                float fold=UV.x*14.+TIME*.95+UV.y*4.;
                float crease=.82+.19*cos(fold)+.081*cos(fold*2.1+UV.y*6.);
                vec3 thread=vec3(.98,.74,.4);
                vec3 cloth=mix(COLOR.rgb,thread,.19*pattern+.72*piping);
                if(rukongai_watch_weave){
                    // Game-original watch uniform: the existing story's
                    // three diamonds, actually repeated across each bolt.
                    // Metric motifs keep their size on different bolt lengths.
                    vec2 meters=vec2((UV.x-.5)*2.12,UV.y*bolt_height);
                    float dy=abs((fract(meters.y/.95+.5)-.5)*.95);
                    float dx=min(abs(meters.x),min(abs(meters.x-.45),abs(meters.x+.45)));
                    float diamond=dx+dy;
                    float edge_aa=max(.008,.5*length(fwidth(meters)));
                    float outer=1.-smoothstep(.183-edge_aa,.183+edge_aa,diamond);
                    float inner=1.-smoothstep(.106-edge_aa,.106+edge_aa,diamond);
                    float readable=(1.-smoothstep(.075,.17,edge_aa))*
                        smoothstep(.055,.13,min(UV.y,1.-UV.y));
                    vec3 base_dye=mix(COLOR.rgb,thread,.10*pattern+.72*piping);
                    cloth=mix(base_dye,vec3(.90,.65,.32),outer*(.64+.30*inner)*readable);
                }
                ALBEDO=cloth*crease;
                EMISSION=cloth*.085;
                BACKLIGHT=cloth*.44;
            }
            """}};
        silkFinish.SetShaderParameter("rukongai_watch_weave",weave);
        var cloth=new MultiMesh{
            TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,
            Mesh=new PlaneMesh{Size=Vector2.One,SubdivideWidth=5,SubdivideDepth=11,Material=silkFinish},
            InstanceCount=15
        };
        string[] colors=["235b90","c24343","26857a","e8a24e","5c4789","a13866","397385"];
        for(int i=0;i<15;i++)
        {
            float x=(i-7)*2.46f,h=4.17f+1.21f*Mathf.Cos(i*1.55f);
            var pose=new Basis(Vector3.Right,Mathf.Pi*.5f)*Basis.FromScale(new(2.12f,1,h));
            cloth.SetInstanceTransform(i,new Transform3D(pose,new Vector3(lotX+x,7.26f-h*.5f,lotZ-8.45f)));
            cloth.SetInstanceColor(i,new Color(colors[i%7]).SrgbToLinear());
            for(int s=-1;s<=1;s+=2)B(x+s*.83f,7.42f,-8.45f,.16f,.46f,.25f,Beam);
        }
        _solid.AddChild(new MultiMeshInstance3D{Multimesh=cloth,ExtraCullMargin=1.5f});
        if(weave)DyeWharfArt.Mount(_solid,new Transform3D(_district,_district*new Vector3(lotX,0,lotZ)));
        else{
            B(0,7.47f,-8.45f,40,.25f,.24f,Beam);
            B(0,7.72f,-8.45f,40.44f,.13f,.43f,"b87e46");
        }
        B(0,.033f,-7.49f,39,.062f,3.21f,"266775");
        for(int i=0;i<15;i++)
            B(i*2.51f-17.4f,.071f,-7.17f+townRoll.NextSingle(),1.79f,.015f,.064f,"80bcb1");
        for(int s=-1;s<=1;s+=2)
        {
            B(0,.13f,-7.49f+s*1.64f,39,.26f,.17f,Beam);
            for(int i=0;i<2;i++)
            {
                float x=s*(6.12f+i*12.45f);
                B(x,3.89f,-8.65f,.34f,7.78f,.38f,Beam,true);
                B(x,.71f,-8.65f,.63f,1.42f,.64f,Jet);
                if(!weave){
                    L(new(x,5.62f,-8.65f),new(x-s*1.72f,7.46f,-8.65f),.22f,Beam);
                    L(new(x,5.62f,-8.65f),new(x+s*1.72f,7.46f,-8.65f),.22f,Beam);
                }
            }
            // Vats and rolled bolts occupy the edges, leaving a cart lane.
            for(int i=0;i<4;i++)
            {
                float x=s*(7.46f+2.84f*i),z=-4.13f;
                if(!weave)L(new(x,0,z),new(x,1.42f,z),2.28f,"8f4c2a");
                Collider(new(lotX+x,.71f,lotZ+z),new(2.09f,1.42f,2.07f));
                if(!weave){
                    L(new(x,1.41f,z),new(x,1.43f,z),2.03f,colors[(i+2)%7]);
                    for(int n=0;n<3;n++)L(new(x,.22f+.46f*n,z),new(x,.33f+.46f*n,z),2.32f,Jet);
                }
                L(new(x,1.39f,z),new(x+s*.82f,2.68f,z-.28f),.12f,Beam);
            }
            TimberHouse(15.52f*s,12.7f,true,true);
            Sakura(s*19.46f,2.21f,1.17f);
            StoneLamp(s*6.9f,11.42f);
            B(s*11,.51f,5.26f,4.41f,1.02f,1.56f,Beam,true);
            for(int i=0;i<9;i++)
            {
                float x=s*11+(i%5-2)*.84f+(i>=5?.41f:0),y=i>=5?2.04f:1.39f;
                L(new(x,y,4.31f),new(x,y,6.19f),.76f,colors[(i+1)%7]);
                L(new(x,y,6.17f),new(x,y,6.24f),.32f,Rice);
            }
        }
    }

    private void SpringWater()
    {
        poolFinish??=new ShaderMaterial {Shader=new Shader {Code="""
            shader_type spatial;
            render_mode unshaded;
            void fragment(){
                vec2 p=(UV-.5)*vec2(15.5,5.42);
                float ring=length(vec2(abs(p.x)-3.28,p.y+.34));
                float flow=.5+.5*sin(6.*p.x+sin(8.*p.y+TIME*1.4));
                float ripple=smoothstep(.88,.99,sin(ring*14.-TIME*4.))*(1.-smoothstep(.1,2.,ring));
                vec3 color=mix(vec3(.022,.19,.19),vec3(.105,.47,.42),.24+flow*.12+.26*cos(p.y*1.2));
                for(int i=0;i<4;i++){
                    float a=TIME*.26+float(i)*1.63;
                    vec2 q=p-vec2(cos(a)*5.7,sin(a)*1.73);
                    vec2 d=normalize(vec2(-5.7*sin(a),1.73*cos(a)));
                    vec2 u=vec2(dot(q,d),dot(q,vec2(-d.y,d.x)));
                    float body=length(u*vec2(2.5,7.8));
                    float tail=length((u+vec2(.44,.04*sin(TIME*6.)))*vec2(7.,8.5));
                    vec3 scales=mix(vec3(.97,.22,.043),vec3(.96,.86,.64),step(.37,sin(u.x*15.+float(i))));
                    color=mix(color,scales,1.-smoothstep(.88,1.04,min(body,tail)));
                }
                ALBEDO=color+ripple*.39+smoothstep(.95,1.,flow)*.062;
            }
            """}};
        _solid.AddChild(new MeshInstance3D{
            Mesh=new PlaneMesh{Size=new(15.5f,5.42f),Material=poolFinish},
            Position=new(lotX,.48f,lotZ-8.74f),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        });
    }
}
