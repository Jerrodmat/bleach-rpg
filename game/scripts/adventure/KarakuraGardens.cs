using Godot;

namespace Adventure;

public partial class WorldArt
{
    Node3D? teaTray;
    bool teaGardenReunited;

    internal void TeaGardenMemory(bool reunited)
    {
        teaGardenReunited=reunited;
        if (IsInstanceValid(teaTray) && teaTray!.Visible!=reunited) teaTray.Visible=reunited;
    }

    private void IrisGarden()
    {
        B(0,.008f,0,50,.012f,50,"92b264");
        B(0,.019f,4,12,.009f,42,"d7c498");
        B(0,.027f,0,49,.008f,4,"d8c9a1");
        B(0,.033f,0,16,.009f,15,"dfd3a8");
        for(int j=-3;j<=3;j++)
            Detail(0,.041f,2*j,15.75f,.009f,.032f,"b4a886");
        // Breeze, carp and dappled reflections share a single pond surface.
        _solid.AddChild(new MeshInstance3D{
            Position=new(lotX-14,.06f,lotZ),
            Mesh=new PlaneMesh{Size=new(11,22)},
            MaterialOverride=new ShaderMaterial{Shader=new Shader{Code="""
                shader_type spatial;
                varying vec2 at;
                void vertex(){at=VERTEX.xz;}
                void fragment(){
                    vec2 p=at;
                    float t=TIME;
                    float wave=sin(7.*p.y+sin(p.x*2.+t)+t)+sin(p.y*13.-sin(p.x+t*.8)-t);
                    vec3 tone=mix(vec3(.047,.24,.21),vec3(.08,.41,.39),.55+.13*wave);
                    for(int i=0;i<6;i++){
                        float k=float(i),a=t*(.18+k*.019)+k*2.14;
                        vec2 d=vec2(2.8*cos(a),4.*sin(a)+4.7*cos(k*3.14));
                        vec2 axis=normalize(vec2(-2.8*sin(a),4.*cos(a)));
                        vec2 v=vec2(dot(p-d,axis),dot(p-d,vec2(axis.y,-axis.x)));
                        v.y+=.04*sin(7.*v.x-t*4.);
                        if(length(v*vec2(2.4,7.8))<1.||length((v+vec2(.39,0.))*vec2(8.,11.))<1.)
                            tone=abs(sin(9.*v.x+k))<.52?vec3(.91,.64,.33):vec3(.86,.15,.046);
                    }
                    ALBEDO=tone+smoothstep(1.8,2.,wave)*.22;
                    ROUGHNESS=.21;
                }
                """}}
        });
        for(int s=-1;s<=1;s+=2)
        {
            for(int n=-4;n<=4;n++)
            {
                if(n==0)continue;
                float x=-14+5.47f*s,z=2.43f*n;
                Crown(x,.13f,z,1.69f,.67f,3.08f,"687963");
                for(int flower=0;flower<5;flower++)
                {
                    float u=x+townRoll.NextSingle()*.64f,v=z+townRoll.NextSingle()*2-1;
                    float h=.49f+.43f*townRoll.NextSingle();
                    Detail(u,h*.5f,v,.046f,h,.045f,Pine);
                    Crown(u,h,v,.35f,.22f,.33f,Tone("916ac7","cec3fa","666dec","fff2d2"));
                }
            }
            Tree(-21,14*s,true,1.34f);
            Tree(10,12*s,true,1.46f);
            Tree(18,13*s,false,1.62f);
            Tree(20,5*s,true,1.24f);
            Tree(-10,15*s,true,1.22f);
            for(int i=-2;i<=2;i++) if(i!=0) Tree(i*9,22*s,i%2==0,1.24f);
        }
        // Open up the main approach. The pond crossing has a smooth physical
        // grade below the individual planks and a continuous vermilion rail.
        for(int i=-8;i<=8;i++)
        {
            float x=-14+i*.77f,y=1.39f-.0227f*i*i;
            if(!IrisGardenArt.Enabled)B(x,y,0,.8f,.19f,3.2f,"a85032");
            for(int s=-1;s<=1;s+=2)
            {
                float z=s*1.5f;
                if (i%2==0)
                {
                    if(IrisGardenArt.Enabled)
                        Collider(new(lotX+x,y+.48f,lotZ+z),new(.14f,1.2f,.14f));
                    else
                    {
                        B(x,y+.48f,z,.14f,1.2f,.14f,Red,true);
                        B(x,y+1.12f,z,.18f,.12f,.19f,Gold);
                    }
                }
                if(i==8)continue;
                float ny=1.39f-.0227f*(i+1)*(i+1);
                if(!IrisGardenArt.Enabled)L(new(x,y+.96f,z),new(x+.77f,ny+.96f,z),.13f,Red);
                if(s<0)continue;
                float angle=Mathf.Atan2(ny-y,.77f);
                var rot=new Basis(Vector3.Back,angle);
                _solid.AddChild(new CollisionShape3D{
                    Shape=new BoxShape3D{Size=new(.77f/Mathf.Cos(angle)+.02f,.18f,3.12f)},
                    Transform=new(rot,new Vector3(lotX+x+.385f,(y+ny)/2,lotZ))
                });
            }
        }
        if(IrisGardenArt.Enabled)IrisGardenArt.MountBridge(_solid,new Transform3D(_district,_district*new Vector3(lotX,0,lotZ)));
        // Shoji panels, polished veranda and hanging paper shades.
        B(0,.34f,-15,15,.68f,8,Wood,true);
        B(0,2.34f,-16,13,3.45f,5.7f,Plaster,true);
        B(0,4.18f,-15,16,.35f,9.26f,Wood,true);
        if(!IrisGardenArt.Enabled)
            for(int j=0;j<7;j++) B(0,4.49f+j*.27f,-15,16.6f-j*.87f,.29f,9.74f-j*.83f,Tile);
        for(int i=-3;i<=3;i++)
        {
            float x=1.96f*i;
            Glazing(x,2.38f,-13.06f,1.88f,2.84f,.14f,"ffce8d");
            if(!IrisGardenArt.Enabled)
            {
                for(int n=-3;n<=3;n++)Detail(x+n*.29f,2.38f,-12.96f,.035f,2.91f,.055f,Wood);
                for(int n=-2;n<=2;n++)Detail(x,2.38f+n*.46f,-12.94f,1.91f,.04f,.052f,Wood);
            }
            if(i%2!=0) continue;
            B(x,2.4f,-11.52f,.26f,3.64f,.26f,Wood,true);
            PaperLamp(x,3.23f,-11.12f,true);
        }
        if(IrisGardenArt.Enabled)IrisGardenArt.MountPavilion(_solid,new Transform3D(_district,_district*new Vector3(lotX,0,lotZ)));
        PlaceLight(0,3.3f,-10.74f);
        // Mio's two empty cups remain by the door after the rescue.
        teaTray=Mechanism("Homecoming",new(1.88f,.681f,-11.62f));
        teaTray.Visible=teaGardenReunited;
        if(IrisGardenArt.Enabled)IrisGardenArt.MountMemory(teaTray);
        MovingPart(teaTray,new(0,.044f,0),new(1.34f,.088f,.77f),"9b2f23");
        var cup=new CylinderMesh{BottomRadius=.115f,TopRadius=.148f,Height=.255f,RadialSegments=14};
        var lip=new TorusMesh{InnerRadius=.124f,OuterRadius=.15f,Rings=14,RingSegments=6};
        var porcelain=new StandardMaterial3D{AlbedoColor=new Color("fef5d7")};
        foreach(int side in new[]{-1,1})
        {
            teaTray.AddChild(new MeshInstance3D{Mesh=cup,MaterialOverride=porcelain,Position=new(side*.34f,.219f,0)});
            teaTray.AddChild(new MeshInstance3D{Mesh=lip,MaterialOverride=porcelain,Position=new(side*.34f,.349f,0)});
        }
        Bench(13,6);
        Bench(13,-3);
        L(new(16,0,1),new(16,3.48f,1),.14f,Wood);
        for(int i=0;i<6;i++)L(new(16,2.54f+i*.12f,1),new(16,2.67f+i*.12f,1),5.38f-i*.86f,i==1?Plaster:Red);
    }
}
