using Godot;

namespace Adventure;

public partial class WorldArt
{
    private ShaderMaterial? spring;
    private ShaderMaterial? moonwellGlyph;
    private bool rescuedMoon;

    // Keep the quest state in the world even when the spring streams out.
    internal void MoonwellRescued(bool rescued)
    {
        if(rescuedMoon==rescued) return;
        rescuedMoon=rescued;
        spring?.SetShaderParameter("rescued",rescued);
        moonwellGlyph?.SetShaderParameter("rescued",rescued);
    }

    private void Moonwell(Vector3 center)
    {
        const string cloth="763d77",amber="ffad53";
        using var sculpture=MoonwellArt.Enabled?new MoonwellArt.Builder():null;
        Vector3 At(float x,float y,float z) => center+new Vector3(x,y,z);
        spring??=new ShaderMaterial{Shader=new Shader{Code="""
            shader_type spatial;
            render_mode specular_disabled;
            uniform bool rescued;
            varying vec2 local;
            void vertex(){ local=VERTEX.xz; }
            float moon(vec2 p){
                float edge=1.-smoothstep(1.61,1.71,length(p));
                float cut=smoothstep(1.34,1.43,length(p-vec2(.56,.58)));
                return edge*cut+.095*exp(-length(p)*.81);
            }
            void fragment(){
                float r=length(local);
                float wind=sin(local.x*4.+TIME*.6)+.56*sin(local.y*7.3-TIME*.82);
                float swell=sin(r*6.-TIME*2.5+.45*wind);
                float rim=smoothstep(5.1,8.6,r);
                float foam=smoothstep(.88,1.,swell);
                float reflection=exp(-.54*abs(local.x+wind*.68));
                ALBEDO=mix(vec3(.017,.29,.34),vec3(.55,.96,.88),rim);
                EMISSION=vec3(.16,.83,.84)*(.14+.18*foam+.57*reflection+.22*rim*foam);
                vec2 p=local+vec2(.14*wind,2.6+.12*swell);
                EMISSION+=vec3(1.21,1.48,1.66)*moon(p-vec2(3.42,0.));
                if(!rescued) EMISSION+=vec3(1.52,.47,.34)*moon(p+vec2(3.42,0.));
            }
            """}};
        spring.SetShaderParameter("rescued",rescuedMoon);
        _solid.AddChild(new MeshInstance3D{
            Mesh=new CylinderMesh{TopRadius=8.6f,BottomRadius=8.6f,Height=.055f,RadialSegments=64},
            MaterialOverride=spring,Position=At(0,.03f,0),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        for(int i=0; i<34; i++)
        {
            float a=i*Mathf.Tau/34;
            var p=At(Mathf.Cos(a)*8.81f,.012f,Mathf.Sin(a)*8.81f);
            string tint=i%2==0?"95ddde":HmIvory;
            var turn=new Basis(Vector3.Up,-a+Mathf.Pi/2);
            if(sculpture==null)Piece(2,p,new(1.46f,.31f,.83f),tint,turn);
            else sculpture.Rim(p-center,turn,i,tint);
        }

        // Two petrified trees cradle a suspended moonstone over the spring.
        // Drops climb back up their roots, away from the water.
        for(int s=-1;s<=1;s+=2)
        {
            var root=At(s*13,0,15);
            var fork=At(s*11.4f,9.7f,14);
            var arch=At(s*5,16,14);
            if(sculpture==null)
            {
                Crystal(root-Vector3.Up,fork+Vector3.Up,4.7f,HmIvory);
                Crystal(fork,arch+new Vector3(-s,1,0),2.8f,HmIce);
                Crystal(arch,At(-s*2,18.5f,14),1.56f,HmIvory);
                Crystal(arch,At(s*6.4f,22.3f,14),1.34f,HmIvory);
                Crystal(fork,At(s*19,18,12),2.2f,HmIvory);
                Crystal(At(s*15,13.5f,13),At(s*21,13,8),1.33f,HmIce);
            }
            else sculpture.Arch(root-center,fork-center,arch-center,s,HmIvory,HmIce);
            Collider(root+Vector3.Up*4.1f,new(3.35f,8.2f,3.4f));
            for(int i=0;i<13;i++)
            {
                float t=i/12f;
                var p=fork.Lerp(arch,t);
                float drop=1.5f+4.2f*t+1.2f*Mathf.Sin(i*3.4f+s);
                Line(p,p-Vector3.Up*drop,.063f,"96c5cf");
                var tip=p-Vector3.Up*drop;
                Piece(7,tip,new(.35f,.77f,.35f),i%4==0?"ffa4ce":"83ffe3",new Basis(Vector3.Back,.44f*s));
            }
            for(int i=0;i<5;i++)
            {
                var p=root+new Vector3(i*s-.73f,0,i-3);
                var tip=p+new Vector3(s,2+i%3*1.4f,-.52f);
                if(sculpture==null)Crystal(p,tip,1.42f,"84d7ec");
                else sculpture.Spike(p-center,tip-center,1.42f,"84d7ec",new(2,(s<0?0:5)+i));
            }
        }
        Line(At(0,18,14),At(0,13.2f,14),.074f,HmIce);
        if(sculpture==null)
        {
            Piece(7,At(0,11.7f,14),new(3.32f,3.32f,1.22f),"7bfff1",new Basis(Vector3.Back,Mathf.Pi*.25f));
            Piece(0,At(0,11.7f,13.19f),new(2.23f,2.23f,.64f),HmDusk,new Basis(Vector3.Back,Mathf.Pi*.25f));
            Piece(7,At(0,11.7f,12.82f),new(1.03f,1.03f,.14f),"fff7c2",new Basis(Vector3.Back,Mathf.Pi*.25f));
        }
        else
        {
            // Same earned deed as the original two-to-one water reflection.
            // Material state is owned by this world, even while unloaded.
            moonwellGlyph??=MoonwellArt.GlyphMaterial();
            moonwellGlyph.SetShaderParameter("rescued",rescuedMoon);
            sculpture.Moonstone(HmIvory,HmDusk);
            sculpture.Mount(_solid,center,HuecoBoneArt?HuecoBoneStone():null,moonwellGlyph);
        }
        HuecoLamp(At(0,7.1f,11),"61ffde",15);
        HuecoDrift(At(0,.2f,9),new(5.7f,.1f,2.6f),new(.06f,3.64f,.21f),"8bfff5");

        var fabric=new ShaderMaterial{Shader=new Shader{Code="""
            shader_type spatial;
            render_mode cull_disabled;
            void vertex(){
                float edge=sin(UV.x*3.141593);
                VERTEX.y+=edge*(1.6+.19*sin(6.*UV.y+TIME*1.8))-.44*sin(UV.y*3.141593);
            }
            void fragment(){
                float stripe=step(.47,fract(UV.y*7.));
                float hem=step(.955,abs(2.*UV.x-1.));
                ALBEDO=mix(mix(vec3(.36,.053,.076),vec3(.57,.16,.17),stripe),vec3(.94,.67,.27),hem);
                EMISSION=ALBEDO*.25;
            }
            """}};
        var awning=new PlaneMesh{Size=new(9,10),SubdivideWidth=16,SubdivideDepth=16};
        // A low open-sided caravan camp, with striped shelters, water urns
        // and lamps. The east approach remains clear between the shelters.
        for(int i=0;i<3;i++)
        {
            float x=i==2?17:-17, z=i==0?-10:i==1?2:-12;
            int facing=i==2?-1:1;
            _solid.AddChild(new MeshInstance3D{Mesh=awning,MaterialOverride=fabric,Position=At(x,3.52f,z),
                ExtraCullMargin=2});
            Box(center.X+x,.034f,center.Z+z,8,.054f,9.4f,cloth);
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=-1;j<=1;j++)
                {
                    var foot=At(x+4.5f*j,0,z+5*s);
                    float height=j==0?5.3f:3.67f;
                    Line(foot,foot+Vector3.Up*height,.18f,HmDusk);
                    Collider(foot+Vector3.Up*height*.5f,new(.18f,height,.18f));
                }
                var p=At(x+4.5f*facing,2.61f,z+4.6f*s);
                Line(p,p+Vector3.Up*.97f,.049f,HmDusk);
                Piece(7,p,new(.39f,.78f,.39f),amber,Basis.Identity);
                Box(center.X+x-facing*2,.25f,center.Z+z+2.4f*s,2.55f,.44f,3.7f,"d59964",true);
                Box(center.X+x-facing*2,.54f,center.Z+z+2.4f*s,2.59f,.17f,3.47f,"dccdc4");
                for(int j=0;j<3;j++)
                {
                    var jar=At(x+1.4f*facing,.57f,z+s*(2.42f+j*.95f));
                    Piece(2,jar,new(.94f,1.23f,.94f),j==1?"bc6d58":"70c8ce",Basis.Identity);
                    Line(jar+Vector3.Up*.46f,jar+Vector3.Up*.71f,.54f,Gold);
                    Line(jar+Vector3.Up*.71f,jar+Vector3.Up*.73f,.42f,HmVoid);
                }
            }
            HuecoLamp(At(x,2,z),"ffb873",8);
        }
    }
}
