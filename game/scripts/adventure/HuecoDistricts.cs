using Godot;

namespace Adventure;

public partial class WorldArt
{
    // The three clearings face north. None of the sights requires flight,
    // and every object is owned by the same streamed body as its terrain.
    private bool HuecoDistrict(int x,int z)
    {
        switch(x,z)
        {
            case (-90,38): MawBasin(new(x,0,z)); return true;
            case (90,38): Moonwell(new(x,0,z)); return true;
            case (-38,166): BrokenOrrery(new(x,0,z)); return true;
            default: return false;
        }
    }

    private void HuecoLamp(Vector3 p,string color,float range)
    {
        _solid.AddChild(new OmniLight3D{
            Position=p,LightColor=new Color(color),LightEnergy=4.1f,OmniRange=range,
            DistanceFadeEnabled=true,DistanceFadeBegin=53,DistanceFadeLength=24});
    }

    private void HuecoDrift(Vector3 p,Vector3 volume,Vector3 velocity,string color)
    {
        var material=new StandardMaterial3D{
            ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor=new Color(color),EmissionEnabled=true,Emission=new Color(color)};
        float length=velocity.Length();
        var grain=new BoxMesh{Material=material,Size=length>5 ? new(.34f,.038f,.041f) : new(.075f,.112f,.07f)};
        _solid.AddChild(new CpuParticles3D{
            Position=p,Amount=104,Lifetime=3.6f,Preprocess=3.6f,
            EmissionShape=CpuParticles3D.EmissionShapeEnum.Box,EmissionBoxExtents=volume,
            Gravity=Vector3.Zero,Direction=velocity.Normalized(),Spread=12,
            InitialVelocityMin=length*.72f,InitialVelocityMax=length,
            ScaleAmountMin=.31f,ScaleAmountMax=1.14f,Mesh=grain,VisibilityRangeEnd=90,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }

    // The marks circling the carcass alternate between banking, gliding
    // and wing beats. All 17 silhouettes share one GPU-animated mesh.
    private void BoneKites(Vector3 origin)
    {
        var vertices=new List<Vector3>();
        var colors=new List<Color>();
        for(int i=0;i<17;i++)
        for(int s=-1;s<=1;s+=2)
        {
            void Face(Vector3 a,Vector3 b,Vector3 c)
            {
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                for(int j=0;j<3;j++) colors.Add(new Color(i/16f,0,0));
            }
            var tip=new Vector3(-.47f,0,1.34f*s);
            var front=new Vector3(.42f,0,0);
            var elbow=new Vector3(.15f,.14f,.61f*s);
            var tail=new Vector3(-.58f,.02f,.15f*s);
            Face(front,elbow,Vector3.Zero); Face(Vector3.Zero,elbow,tip); Face(front,tail,Vector3.Zero);
        }
        using var arrays=new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=vertices.ToArray();
        arrays[(int)Mesh.ArrayType.Color]=colors.ToArray();
        var birds=new ArrayMesh();
        birds.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        var glide=new ShaderMaterial{Shader=new Shader{Code="""
            shader_type spatial;
            render_mode unshaded, cull_disabled;
            void vertex(){
                float id=COLOR.r*16.;
                float phase=TIME*(.31+.058*sin(id*2.7))+id*2.4;
                float arc=12.+4.*sin(id*4.7);
                float beat=sin(11.8*TIME+id)*smoothstep(-.1,.7,sin(2.3*TIME+id));
                VERTEX.y+=abs(VERTEX.z)*(.12+.38*beat)+VERTEX.z*.22;
                vec2 outward=vec2(cos(phase),sin(phase));
                VERTEX.xz=(arc+VERTEX.z)*outward+VERTEX.x*vec2(-outward.y,outward.x);
                VERTEX.y+=3.8*sin(phase*2.+id)+id*.39;
            }
            void fragment(){ ALBEDO=vec3(.045,.027,.077); }
            """}};
        _solid.AddChild(new MeshInstance3D{
            Mesh=birds,MaterialOverride=glide,Position=origin,
            CustomAabb=new Aabb(new(-19,-6,-19),new(38,19,38)),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }

    private void MawBasin(Vector3 center)
    {
        const string bone="e7d5c5", rust="b68176";
        Vector3 At(float x,float y,float z) => center+new Vector3(x,y,z);
        void Form(Vector3 p,Vector3 dimensions,string color,float roll=0) =>
            Piece(2,p,dimensions,color,new Basis(Vector3.Back,roll));

        // One enormous collapsed mask. The slit and broken cheek plates
        // carry the same fault line as the embers under the jaw.
        using var sculpture=MawMaskArt.Enabled?new MawMaskArt.Builder():null;
        if(sculpture==null)
        {
            Form(At(0,13,19),new(27,23,11),bone);
            Form(At(0,10.25f,17.2f),new(19,15,8.7f),HmVoid);
            Form(At(0,2.3f,16.6f),new(17,6,4.4f),HmVoid);
            Form(At(0,.14f,14.83f),new(18,2.4f,3.24f),rust);
        }
        else sculpture.Face(bone,rust,HmVoid);
        // Keep the chase camera in front of the lower teeth at the edge of combat.
        Collider(At(0,1.57f,15),new(15,3.14f,3.92f));
        Collider(At(0,12,19),new(18,19,7));
        for(int s=-1;s<=1;s+=2)
        {
            var cheek=At(s*11,8,17);
            if(sculpture==null)Form(cheek,new(7,20,8),bone,s*.24f);
            Collider(cheek,new(5,16,5));
            if(sculpture==null)
            {
                Form(At(s*5,16,14.3f),new(13,6,5.4f),HmVoid,s*.37f);
                Form(At(s*6,18.9f,14.25f),new(14.6f,2.84f,5.3f),bone,s*.39f);
            }
            else sculpture.Cheek(s,bone,rust,HmVoid);
            Piece(7,At(s*5.3f,15.97f,11.47f),new(6.6f,.34f,.14f),"ff3c23",new Basis(Vector3.Back,s*.37f));
            int tooth=0;
            void Tooth(Vector3 root,Vector3 tip,float width,string tone)
            {
                if(sculpture==null)Crystal(root,tip,width,tone);
                else sculpture.Spike(root-center,tip-center,width,tone,new Vector2(3,(s<0?0:10)+tooth));
                tooth++;
            }
            Tooth(At(s*3,21.2f,14.6f),At(s*1.6f,10,10.64f),4.4f,bone);
            Tooth(At(s*9,12.5f,14.3f),At(s*5.7f,3,12),3.9f,bone);
            for(int j=0;j<4;j++)
            {
                float x=(1.02f+j*1.91f)*s;
                Tooth(At(x,12.1f,13.3f),At(x*.92f,9.2f-j*.81f,12.5f),2.19f,bone);
                Tooth(At(x,.5f,14.6f),At(x*.94f,2.8f+j*.48f,13.85f),2.11f,rust);
            }
            // The surviving horn curls farther than the shattered one.
            Vector3 Horn(float t) => At(s*(9+12*Mathf.Sin(t*2.34f)),18+18*t*t,19-7*t);
            int end=s<0 ? 10 : 7;
            if(sculpture==null)
            {
                for(int j=0;j<end;j++)
                {
                    var a=Horn(j*.1f);
                    var b=Horn((j+1)*.1f);
                    var d=(b-a).Normalized();
                    float width=5.95f-.46f*j;
                    Line(a-d*.36f,b+d*.39f,width,j%3==0?rust:bone);
                    Line(a-d*.05f,a+d*.29f,width+.2f,HmDusk);
                }
                if(s<0) Crystal(Horn(1),At(-11,40,10),1.86f,bone);
                else Crystal(Horn(.7f),At(20,29,14),2.48f,rust);
            }
            else
            {
                // Same continuous centerline, exact old asymmetric tip
                // roots and endpoints; render-only, no new collision.
                sculpture.Horn(s,end,t=>Horn(t)-center,bone,rust,HmDusk);
                if(s<0) sculpture.Spike(Horn(1)-center,new(-11,40,10),1.86f,bone,new(5,s));
                else sculpture.Spike(Horn(.7f)-center,new(20,29,14),2.48f,rust,new(5,s));
            }
            for(int j=0;j<6;j++)
            {
                float x=s*(18.7f+2.3f*Mathf.Cos(j*1.2f));
                float z=12.4f-j*6.55f;
                if(Mathf.Abs(z)<4) continue;
                float h=4.2f+2.46f*Mathf.Cos(j*1.4f);
                var basePoint=At(x,-.6f,z);
                Form(basePoint,new(5.46f,3.9f,7),rust);
                Crystal(basePoint,At(x-s*2.5f,h,z+1.3f),3.8f,bone);
                Collider(basePoint+Vector3.Up*h*.42f,new(2.6f,h,2.8f));
            }
        }
        for(int i=0;i<8;i++)
        {
            float x=-12+i*3.31f;
            Piece(7,At(x,.023f,12+Mathf.Sin(i)),new(4,.032f,.19f),"ff5425",
                new Basis(Vector3.Up,.44f*Mathf.Sin(i*3.4f)));
        }
        sculpture?.Mount(_solid,center,HuecoBoneArt?HuecoBoneStone():null);
        HuecoDrift(At(14,1.7f,9),new(6,1.5f,8),new(-9,.43f,.26f),"ff6542");
        HuecoLamp(At(0,6.5f,11),"ff3d25",16);
        BoneKites(At(0,23,6));
    }
}
