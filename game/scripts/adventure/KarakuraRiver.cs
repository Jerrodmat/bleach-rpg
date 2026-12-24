using Godot;

namespace Adventure;

public partial class WorldArt
{
    // The river bed and approaches remain solid even during teleports.
    // The bank slopes down 3.4 m over 8 m. The last 42 cm are fordable.
    const float RiverX=WorldLayout.RiverColumn*BlockSize;
    const float RiverSurfaceHalfWidth=19f,RiverSurfaceHeight=-2.98f;
    // Same continuous strip rendered by the 38m x 128m Current planes.
    // The nearest point gives one existing spatial emitter the correct
    // shore-relative direction/distance with no query or new world node.
    internal static Vector3 RiverSurfaceNearest(Vector3 at)
    {
        const float end=WorldLayout.Limit+WorldLayout.BlockSize*.5f;
        return new(Mathf.Clamp(at.X,RiverX-RiverSurfaceHalfWidth,RiverX+RiverSurfaceHalfWidth),
            RiverSurfaceHeight,Mathf.Clamp(at.Z,-end,end));
    }
    ShaderMaterial? water;
    readonly bool riverPromenadeEnabled=RiverPromenadeArt.Enabled;
    void RiverBanks()
    {
        float edge=Limit+4;
        void Slab(float left,float right,float height) =>
            Collider(new((left+right)/2,height-1,0),new(right-left,2,2*edge));
        Slab(-edge,RiverX-26,0);
        Slab(RiverX+26,edge,0);
        Slab(RiverX-18,RiverX+18,-3.4f);
        foreach(int sign in new[]{-1,1}){
            Basis basis=new(Vector3.Back,sign*Mathf.Atan(3.4f/8));
            Vector3 top=new(RiverX+sign*22,-1.7f,0);
            _solid.AddChild(new CollisionShape3D{
                Shape=new BoxShape3D{Size=new(new Vector2(8,3.4f).Length(),.6f,edge*2)},
                Transform=new(basis,top-basis.Y*.3f)
            });
        }
        water=new ShaderMaterial{Shader=new Shader{Code="""
            shader_type spatial;
            render_mode specular_disabled;
            uniform float night;
            uniform float evening;
            varying vec2 p;
            void vertex(){p=(MODEL_MATRIX*vec4(VERTEX,1.)).xz;}
            void fragment(){
                float z=p.y-TIME*1.3;
                float bank=abs(p.x-256.);
                float wave=sin(z*5.2+sin(p.x*1.9+z*.7))+sin(z*9.+sin(.6*p.x-TIME))*0.46;
                float ripples=smoothstep(1.22,1.42,wave)*(1.-smoothstep(.09,.55,fwidth(z)));
                vec3 turquoise=mix(vec3(.03,.26,.36),vec3(.12,.5,.52),smoothstep(10.,18.,bank));
                float reflection=exp(-abs(p.x-252.+1.2*wave)*.34);
                ALBEDO=mix(turquoise,vec3(.4,.26,.37),evening*.6)+wave*.023+vec3(.4,.49,.55)*ripples;
                EMISSION=(1.-.86*night)*(vec3(.02,.09,.14)+vec3(.29,.46,.41)*smoothstep(18.45,18.91,bank+wave*.12));
                EMISSION+=reflection*(.48*ripples+.14*max(0.,wave))*(vec3(1.,.46,.22)*evening+vec3(.32,.5,.97)*night);
            }
            """}};
    }

    void RiverBlock(Vector2I key)
    {
        float z=key.Y*BlockSize;
        Box(RiverX,-3.6f,z,36,.4f,128,"668384");
        _solid.AddChild(new MeshInstance3D{
            Name="Current",Position=new(RiverX,RiverSurfaceHeight,z),
            Mesh=new PlaneMesh{Size=new(RiverSurfaceHalfWidth*2,128),Material=water},
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        });
        // Slab meets the sidewalk exactly. The towpath passes under it.
        Box(RiverX,-.31f,z,52,.62f,16,"787d84",true);
        string paint=key.Y%2==0?"b04136":"477883";
        bool sculpt=key.Y==0&&RiverBridgeArt.Enabled;
        bool promenade=riverPromenadeEnabled&&Math.Abs(key.Y)<=1;
        foreach(int sign in new[]{-1,1}){
            float x=RiverX+sign*22;
            if(!promenade)
            {
                Piece(0,new Vector3(x,-1.7f,z)-new Basis(Vector3.Back,sign*Mathf.Atan(3.4f/8)).Y*.1f,
                    new(8.7f,.2f,128),"a49f8f",new Basis(Vector3.Back,sign*Mathf.Atan(3.4f/8)));
                for(int i=0;i<8;i++)
                    Box(RiverX+sign*(18.5f+i),-3.4f+(i+.5f)*.425f,z,.086f,.08f,128,"d0cdb9");
                Box(RiverX+sign*30,.013f,z,4,.025f,128,"c2b89e");
            }
            Box(RiverX+sign*28,.03f,z,.14f,.065f,128,"e1d8bb");
            if(sculpt)Collider(new(RiverX+sign*12,-2,z),new(1.6f,3.3f,14));
            else Box(RiverX+sign*12,-2,z,1.6f,3.3f,14,"606473",true);
            float railZ=z+sign*7.85f;
            Collider(new(RiverX,.55f,railZ),new(52,1.1f,.16f));
            if(!sculpt)
            {
                for(int i=0;i<3;i++)Box(RiverX,.28f+i*.425f,railZ,52,.09f,.13f,paint);
                for(int i=-26;i<=26;i+=2)Box(RiverX+i,.58f,railZ,.1f,1.16f,.12f,paint);
                Box(RiverX,-.32f,railZ,52,.63f,.53f,paint);
            }
            for(int i=-1;i<=1;i++){
                float post=RiverX+i*24;
                if(!sculpt)Box(post,2.2f,railZ,.14f,4.4f,.14f,Ink);
                GlowBox(post,4.39f,railZ,.54f,.76f,.54f,"fff5bb");
                if(!sculpt)Box(post,4.84f,railZ,.72f,.14f,.72f,Ink);
            }
            for(int i=-4;i<=4;i++){
                if(i==0)continue;
                float tz=z+i*14;
                float tx=RiverX+sign*(35+Mathf.Abs((key.Y*3+i*13)%6));
                Box(tx,1.8f,tz,.55f,3.6f,.55f,Wood,true);
                bool spring=(i+key.Y)%3==0;
                for(int j=-2;j<=2;j++){
                    var crown=new Vector3(tx+j,5.5f-Mathf.Abs(j)*.6f,tz+Mathf.Sin(i*j)*1.5f);
                    Line(new(tx,2,tz),crown,.21f,Wood);
                    Piece(2,crown,new(5,4.1f,5.5f),spring?j<0?"e694ae":"ffc8d0":j<0?"59916a":"93b957",Basis.Identity);
                }
                // Low timber benches along the cycling path.
                if(i%2==0){
                    Box(tx-sign*2,.54f,tz,.75f,.13f,3,"9b5238");
                    Box(tx-sign*1.67f,.95f,tz,.13f,.5f,3,"9b5238");
                    for(int leg=-1;leg<=1;leg+=2) Box(tx-sign*2,.25f,tz+leg,.62f,.5f,.14f,Ink);
                }
            }
        }
        if(sculpt)RiverBridgeArt.Mount(_solid,new Vector3(RiverX,0,z));
        if(promenade)RiverPromenadeArt.Mount(_solid,new Vector3(RiverX,0,z));
    }
}
