using Godot;

namespace Adventure;

public partial class WorldArt
{
    private void BrokenOrrery(Vector3 center)
    {
        const string metal="bf9157",gold="ffd065";
        Vector3 At(float x,float y,float z) => center+new Vector3(x,y,z);
        Vector3 axis=At(0,16,1);
        using var sculpture=BrokenOrreryArt.Enabled?new BrokenOrreryArt.Builder():null;

        // Three precessing brass circles. The large gaps are missing
        // segments, so the inner eclipse is visible from all approaches.
        var orbit=new Shader{Code="""
            shader_type spatial;
            render_mode cull_disabled, unshaded;
            uniform float inclination;
            uniform float speed;
            uniform float phase;
            uniform vec3 alloy : source_color;
            varying vec2 brass;
            void vertex(){
                float t=phase+TIME*speed;
                float a=inclination+.31*sin(t*.8);
                brass=VERTEX.xz;
                VERTEX.yz=mat2(vec2(cos(a),sin(a)),vec2(-sin(a),cos(a)))*VERTEX.yz;
                VERTEX.xz=mat2(vec2(cos(t),sin(t)),vec2(-sin(t),cos(t)))*VERTEX.xz;
            }
            void fragment(){
                float sweep=atan(brass.y,brass.x)+TIME*speed*1.31;
                if(sin(3.*sweep+.4*sin(sweep))>.94) discard;
                float tick=step(.92,fract(57.29578*sweep*.20));
                float glow=pow(.5+.5*cos(sweep*5.),5.);
                ALBEDO=alloy*(.65+glow*.34)+tick*.39;
                EMISSION=alloy*(.24+glow*.8)+tick*.67;
            }
            """};
        for(int i=0;i<3;i++)
        {
            float r=12-i*2.52f;
            var metalwork=new ShaderMaterial{Shader=orbit};
            metalwork.SetShaderParameter("inclination",.52f+i*.53f);
            metalwork.SetShaderParameter("speed",i==1?-.24f:.127f+i*.068f);
            metalwork.SetShaderParameter("phase",i*.87f);
            metalwork.SetShaderParameter("alloy",new Color(i==1?"79d6ff":"fcb453"));
            _solid.AddChild(new MeshInstance3D{
                Position=axis,MaterialOverride=metalwork,
                Mesh=new TorusMesh{InnerRadius=r-.21f,OuterRadius=r+.21f,Rings=112,RingSegments=8},
                CustomAabb=new Aabb(new Vector3(-13,-13,-13),new Vector3(26,26,26)),
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
        var eclipse=new ShaderMaterial{Shader=new Shader{Code="""
            shader_type spatial;
            render_mode unshaded;
            void fragment(){
                float rim=1.-clamp(dot(NORMAL,VIEW),0.,1.);
                float flare=.78+.22*sin(TIME*1.7+NORMAL.y*14.+sin(7.*NORMAL.x));
                ALBEDO=vec3(.005,.004,.018)+vec3(.1,.21,.49)*pow(rim,1.7);
                EMISSION=vec3(1.,.67,.21)*pow(rim,4.4)*flare*5.;
            }
            """}};
        _solid.AddChild(new MeshInstance3D{
            Position=axis,Mesh=new SphereMesh{Radius=4.2f,Height=8.4f,RadialSegments=48,Rings=24},
            MaterialOverride=eclipse});
        HuecoDrift(At(0,13,.9f),new(.96f,.18f,.96f),new(0,-4.6f,0),gold);
        HuecoLamp(At(0,5,1),"ffc070",14);

        // Elongated sight lines and engraved divisions in the sand point
        // from a fractured meridian to the vertical column of falling dust.
        for(int i=0;i<72;i++)
        {
            float a=i*Mathf.Tau/72;
            Vector3 P(float r,float y)=>At(r*Mathf.Sin(a),y,r*Mathf.Cos(a));
            var orientation=new Basis(Vector3.Up,a);
            Piece(0,P(9,.021f),new(.81f,.037f,.66f),HmDusk,orientation);
            Piece(7,P(8.67f,.057f),new(.69f,.02f,.098f),gold,orientation);
            Piece(0,P(7.96f,.032f),new(.13f,.039f,i%6==0?1.36f:.63f),metal,orientation);
            if(i%6!=0) continue;
            Piece(0,P(5.81f,.023f),new(.75f,.026f,.75f),HmVoid,
                new Basis(Vector3.Up,a+Mathf.Pi*.25f));
            Piece(7,P(5.81f,.049f),new(.38f,.018f,.38f),gold,
                new Basis(Vector3.Up,a+Mathf.Pi*.25f));
        }
        for(int s=-1;s<=1;s+=2)
        {
            // The rear half of the observatory is intact. Broken stones
            // suspended above the front posts describe the missing arc.
            for(int i=0;i<7;i++)
            {
                float a=(i+.5f)*Mathf.Pi/8;
                var foot=At(Mathf.Sin(a)*s*20,0,Mathf.Cos(a)*20);
                if(Mathf.Abs(foot.Z-center.Z)<5) continue;
                float h=26-i*3.5f;
                if(sculpture!=null)
                {
                    // Keep the old solid shaft and plinth in exactly the
                    // original order, while sculpting their visible faces.
                    Collider(foot+Vector3.Up*(h/2),new(3.16f,h,3.16f));
                    Collider(foot+Vector3.Up*.63f,new(4.4f,1.26f,4.4f));
                    sculpture.Column(foot-center,h,s,i,HmIvory,HmIce,HmDusk,HmVoid,metal);
                }
                else
                {
                    Box(foot.X,h/2,foot.Z,3.16f,h,3.16f,HmIvory,true);
                    Box(foot.X,h-.68f,foot.Z,3.36f,.54f,3.36f,HmVoid);
                    Box(foot.X,.63f,foot.Z,4.4f,1.26f,4.4f,HmIce,true);
                    Box(foot.X,h*.47f,foot.Z,.66f,h*.63f,3.22f,HmDusk);
                }
                GlowBox(foot.X,h*.44f,foot.Z,.16f,h*.49f,3.28f,gold);
                if(i==0)
                {
                    if(sculpture==null)
                    {
                        Crystal(foot+Vector3.Up*h,foot+new Vector3(1.3f*s,h+7,0),2.97f,HmIvory);
                        Box(foot.X,h+1,foot.Z,3.61f,.28f,3.61f,metal);
                    }
                    else sculpture.Crown(foot-center,h,s,HmIvory,metal);
                }
                if(i>2)
                {
                    for(int k=0;k<3;k++)
                    {
                        float y=h+2.58f+3.68f*k;
                        var p=foot+new Vector3(s*k*.55f,y,.61f*k);
                        var size=new Vector3(2.93f-k*.51f,1.83f,2.55f);
                        var turn=new Basis(Vector3.Back,s*.26f*(k+1));
                        string tone=k==1?metal:HmIvory;
                        if(sculpture==null)Piece(0,p,size,tone,turn);
                        else sculpture.Fragment(p-center,size,turn,s,i,k,tone,HmDusk);
                    }
                }
            }
        }
        if(sculpture==null)Box(center.X,23.57f,center.Z+19.63f,8,1.74f,2.54f,HmIvory);
        else
        {
            sculpture.Crosspiece(HmIvory,HmDusk,metal);
            sculpture.Mount(_solid,center,HuecoBoneArt?HuecoBoneStone():null);
        }
        GlowBox(center.X,23.58f,center.Z+19.63f,8,.17f,2.74f,gold);
    }
}
