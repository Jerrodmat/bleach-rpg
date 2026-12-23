using Godot;

namespace Adventure;

public partial class WorldArt
{
    readonly bool leviathanFossil=LeviathanFossilArt.Enabled;
    ShaderMaterial? paleRainSky,paleRainPool;
    internal void PaintPaleRain(float intensity,float elapsed)
    {
        static void Set(ShaderMaterial? material,float value,float age)
        {
            if(!GodotObject.IsInstanceValid(material))return;
            material!.SetShaderParameter("rain_memory_strength",value);
            material.SetShaderParameter("rain_memory_clock",age);
        }
        Set(paleRainSky,intensity,elapsed);Set(paleRainPool,intensity,elapsed);
    }

    private void LeviathanRibs()
    {
        using var fossil=leviathanFossil?new LeviathanFossilArt.Builder(HmBone,HmIce,HmDusk):null;
        var vertices=new List<Vector3>();
        var normals=new List<Vector3>();
        var indices=new List<int>();
        // A buried spine runs down the center of a vaulted passage. Pairs
        // fan outward with different lengths and taper at the broken tips.
        for(int i=0; i<7; i++)
        {
            float z=-73-i*5;
            float radius=13.5f-i*.87f;
            for(int s=-1; s<=1; s+=2)
            {
                float rise=radius*(1.3f+.15f*Mathf.Cos(i+s));
                Vector3 Point(float t)
                {
                    float a=t*(1.486f+.037f*Mathf.Sin(i*1.2f+s));
                    return new(38+s*radius*(Mathf.Cos(a)+.19f*Mathf.Sin(a*2)),
                        rise*Mathf.Sin(a)-.45f,z-1.78f*t);
                }
                int segments=(i==0 && s<0 || i==4 && s>0) ? 3 : 7;
                float Width(float t) => 2.58f*(1-i*.055f)*Mathf.Pow(1-t,.61f);
                // Sweep a continuous taper along each rib. Its cross-section
                // narrows in the tangent direction without a separate end cap.
                const int sides=9;
                int first=vertices.Count;
                for(int ring=0; ring<=segments*3; ring++)
                {
                    float t=ring/21f;
                    var tangent=(Point(t+.01f)-Point(t-.01f)).Normalized();
                    var right=tangent.Cross(Vector3.Back).Normalized();
                    var back=right.Cross(tangent);
                    float r=Width(t)*.5f;
                    for(int k=0;k<sides;k++)
                    {
                        float angle=k*Mathf.Tau/sides;
                        var radial=right*Mathf.Cos(angle)+back*Mathf.Sin(angle);
                        vertices.Add(Point(t)+radial*r);
                        normals.Add((radial+tangent*(.04f+.14f*t*t)).Normalized());
                        if(ring==segments*3) continue;
                        int a=first+ring*sides+k, b=first+ring*sides+(k+1)%sides;
                        indices.Add(a); indices.Add(b); indices.Add(a+sides);
                        if(ring==20) continue;
                        indices.Add(b); indices.Add(b+sides); indices.Add(a+sides);
                    }
                }
                if(segments==3)
                {
                    int edge=vertices.Count-sides;
                    if(fossil==null)
                    {
                        // Original flat cap on the two broken ribs.
                        for(int k=1;k<sides-1;k++)
                        {
                            indices.Add(edge); indices.Add(edge+k); indices.Add(edge+k+1);
                        }
                    }
                    else
                    {
                        // Actual existing nine perimeter vertices and tangent;
                        // no change to the outer rib, normal or collider data.
                        float t=segments/7f;
                        fossil.Fracture(Point(t),(Point(t+.01f)-Point(t-.01f)).Normalized(),
                            vertices.GetRange(edge,sides).ToArray(),i==4?1:0);
                    }
                }
                for(int j=0; j<segments; j++)
                {
                    var a=Point(j/7f);
                    var b=Point((j+1)/7f);
                    float w=Width((j+.5f)/7);
                    var axis=b-a;
                    var rot=new Basis(new Quaternion(Vector3.Up,axis.Normalized()));
                    _solid.AddChild(new CollisionShape3D{
                        Transform=new(rot,(a+b)*.5f),
                        Shape=new CylinderShape3D{Height=axis.Length()+.11f,Radius=w*.46f}});
                }
                Crystal(Point(0),Point(0)+new Vector3(s*4,1.4f,1.4f),2.2f,HmIce);
            }
        }
        using var arrays=new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=vertices.ToArray();
        arrays[(int)Mesh.ArrayType.Normal]=normals.ToArray();
        arrays[(int)Mesh.ArrayType.Index]=indices.ToArray();
        var bones=new ArrayMesh();
        bones.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        _solid.AddChild(new MeshInstance3D{Name="Leviathan",Mesh=bones,
            MaterialOverride=new StandardMaterial3D{AlbedoColor=new Color(HmBone),Roughness=.91f}});
        if(fossil!=null)
        {
            fossil.Spine();fossil.Mount(_solid);
        }
        else for(int j=0; j<12; j++)
        {
            float z=-70-j*1.77f;
            Piece(2,new(38,-.48f,z),new(3.6f,1.48f,1.53f),HmIce,Basis.Identity);
            if(j%3!=0) Crystal(new(38,0,z),new(38,.83f,z-.4f),.47f,HmBone);
        }
    }

    private void PaleCourt()
    {
        const float altar=-170;
        bool sculpt=PaleCourtArt.Enabled;
        // Concentrate the suspended reliquary in the upper air. The song
        // interaction, central passage and running lanes all stay at grade.
        for(int s=-1; s<=1; s+=2)
        {
            if(sculpt)Collider(new(19*s,14.2f,-163),new(3.31f,28.4f,48));
            else
            {
                Box(19*s,14.2f,-163,3.31f,28.4f,48,HmIvory,true);
                Box(19*s,24.5f,-163,3.55f,2.5f,48,HmDusk);
                Box(19*s,18,-163,3.56f,.22f,48,HmIce);
            }
            for(int i=0;i<5;i++)
            {
                float z=-144-9.3f*i;
                if(sculpt)
                {
                    Collider(new(16*s,13,z),new(3,26,2.4f));
                    Collider(new(16*s,1.38f,z),new(4.24f,2.76f,3.7f));
                }
                else
                {
                    Box(16*s,13,z,3,26,2.4f,HmIvory,true);
                    Box(16*s,1.38f,z,4.24f,2.76f,3.7f,HmIce,true);
                    Box(16*s,22.59f,z,4.28f,4.59f,3.3f,HmIce);
                    Box(16*s,22.59f,z,4.5f,.54f,3.55f,HmVoid);
                    GlowBox(14.47f*s,11.5f,z,.14f,11.9f,.26f,HmLight);
                }
            }
            // Twin broken spires frame the pool.
            float h=s<0 ? 14.1f : 17.87f;
            if(sculpt)Collider(new(11.8f*s,h/2,altar),new(2.62f,h,3.14f));
            else
            {
                Box(11.8f*s,h/2,altar,2.62f,h,3.14f,HmDusk,true);
                Box(11.8f*s,h/2,altar+1.62f,1.47f,h,.22f,HmIce);
                GlowBox(11.8f*s,h/2,altar+1.75f,.19f,h,.14f,HmLight);
                Crystal(new(11.8f*s,h,altar),new(10.4f*s,h+4,altar),2.66f,HmIvory);
            }
            Line(new(11.8f*s,h-.78f,altar),new(0,12,altar),.068f,HmLight);
            Box(8*s,.036f,-135,.27f,.055f,49,HmDusk);
            GlowBox(7.66f*s,.036f,-135,.087f,.055f,49,HmLight);
            Box(15*s,26.3f,-162,5,2.23f,47,HmIvory,true);
        }
        if(sculpt)PaleCourtArt.Mount(_solid,HuecoBoneArt?HuecoBoneStone():new StandardMaterial3D{
            VertexColorUseAsAlbedo=true,Roughness=.89f},HmIvory,HmIce,HmBone,HmDusk,HmVoid,HmLight);
        else
        {
            Crystal(new(0,11.7f,altar),new(0,7.3f,altar),3.08f,HmLight);
            Crystal(new(0,11.7f,altar),new(0,13.5f,altar),3.08f,HmIce);
        }
        for(int i=0; i<48; i++)
        {
            float a=i*Mathf.Tau/48;
            var rot=new Basis(Vector3.Up,a);
            Vector3 Ring(float r,float h)=>new(r*Mathf.Sin(a),h,altar+r*Mathf.Cos(a));
            Piece(0,Ring(8.3f,.027f),new(1.13f,.042f,.55f),HmDusk,rot);
            Piece(7,Ring(7.97f,.04f),new(.99f,.039f,.082f),HmLight,rot);
            if(i%3==0) Piece(0,Ring(9.25f,.033f),new(.31f,.054f,1.58f),HmIce,rot);
        }
        // The false sky only appears from inside the palace. Looking back
        // through the arch still reveals the true moonlit desert.
        Box(0,28.5f,-162,38,1.1f,47,HmIvory,true);
        var canopy=new ShaderMaterial{Shader=new Shader{Code="""
            shader_type spatial;
            render_mode unshaded;
            uniform float rain_memory_strength=0.;
            uniform float rain_memory_clock=0.;
            void fragment(){
                vec2 p=(UV-.5)*vec2(1.,1.7);
                float beam=length(p-vec2(.18,.23));
                float haze=sin(p.y*21.+sin(p.x*18.+TIME*.08)*.8)+.37*sin(p.x*22.+p.y*33.);
                vec3 sky=mix(vec3(.057,.27,.65),vec3(.29,.71,.96),length(p));
                sky=mix(sky,vec3(.75,.86,.99),.42*smoothstep(.45,1.25,haze));
                vec3 original=sky+vec3(1.,.94,.77)*(.82*exp(-beam*7.)+1.25*(1.-smoothstep(.069,.076,beam)));
                if(rain_memory_strength>0.){
                    float wash=length(p-vec2(0.,.29));
                    float ring=abs(sin(wash*18.-rain_memory_clock*6.));
                    float glint=1.-smoothstep(.04,.32,ring);
                    vec3 silver=mix(original,vec3(.32,.56,.76),.35)+vec3(.36,.52,.62)*glint*.26;
                    original=mix(original,silver,rain_memory_strength);
                }
                ALBEDO=original;
            }
            """}};
        paleRainSky=canopy;
        _solid.AddChild(new MeshInstance3D{
            Mesh=new PlaneMesh{Size=new(26,46.9f)},MaterialOverride=canopy,
            Position=new(0,27.86f,-162),Rotation=new(Mathf.Pi,0,0)});
        var pool=new ShaderMaterial{Shader=new Shader{Code="""
            shader_type spatial;
            render_mode specular_disabled;
            uniform float rain_memory_strength=0.;
            uniform float rain_memory_clock=0.;
            varying vec2 local;
            void vertex(){local=VERTEX.xz;}
            void fragment(){
                float r=length(local);
                float wave=sin(r*11.-TIME*2.4+sin(local.x*2.+TIME*.7));
                float crest=smoothstep(.77,1.,wave);
                float glint=exp(-abs(local.x+.24*sin(local.y*6.+TIME))*.78);
                ALBEDO=vec3(.033,.13,.23);
                vec3 original=vec3(.17,.56,.84)*(.16+.31*glint+.13*crest+.62*crest*glint);
                if(rain_memory_strength>0.){
                    float circles=0.;
                    for(int i=0;i<4;i++){
                        float k=float(i);
                        vec2 center=vec2(cos(k*2.4),sin(k*2.4))*2.35;
                        float age=fract(rain_memory_clock*.95+k*.23);
                        float ripple=abs(length(local-center)-age*3.6);
                        circles+=exp(-ripple*15.)*(1.-age);
                    }
                    original+=vec3(.43,.72,.89)*min(1.,circles)*.54*rain_memory_strength;
                }
                EMISSION=original;
            }
            """}};
        paleRainPool=pool;
        _solid.AddChild(new MeshInstance3D{
            Mesh=new CylinderMesh{TopRadius=7.98f,BottomRadius=7.98f,RadialSegments=48,Height=.04f},
            MaterialOverride=pool,Position=new(0,.03f,altar)});
        _solid.AddChild(new OmniLight3D{
            Position=new(0,7.5f,altar),LightColor=new Color("83dcff"),LightEnergy=4.1f,
            OmniRange=21,DistanceFadeEnabled=true,DistanceFadeBegin=48,DistanceFadeLength=18});
    }
}
