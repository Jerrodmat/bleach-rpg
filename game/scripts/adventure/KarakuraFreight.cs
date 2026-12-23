using Godot;

namespace Adventure;

public partial class WorldArt
{
    // Each moving part belongs to the block, never the global scene. A newly
    // streamed copy replaces its handle and resumes at the current clock phase.
    Node3D? craneHook, radioSweep;
    private void AnimateLandmarks(float t)
    {
        if (IsInstanceValid(craneHook))
            craneHook!.Rotation = new(.046f*MathF.Sin(.78f*t),0,.085f*MathF.Cos(.83f*t));
        if (IsInstanceValid(radioSweep))
            radioSweep!.Rotation = Vector3.Up*(t*.74f);
    }

    private Node3D Mechanism(string name,Vector3 origin)
    {
        var moving=new Node3D{Name=name,Position=new Vector3(lotX,0,lotZ)+origin};
        _solid.AddChild(moving);
        return moving;
    }

    private static void MovingPart(Node3D parent,Vector3 point,Vector3 size,string paint,float tilt=0)
    {
        parent.AddChild(new MeshInstance3D
        {
            Mesh=new BoxMesh{Size=size},
            MaterialOverride=new StandardMaterial3D { AlbedoColor=new Color(paint) },
            Position=point, Rotation=Vector3.Back*tilt, VisibilityRangeEnd=142
        });
    }

    private void FreightYard()
    {
        const string oxide="b73d2c", frame="663438", zinc="95a0a4";
        using var art=EastFreightYardArt.Enabled?new EastFreightYardArt.Builder():null;
        B(0,.008f,0,50,.014f,50,"78787a");
        for(int i=-4;i<=4;i++)
        {
            Detail(0,.018f,i*5,50,.008f,.061f,"4b525a");
            Detail(i*5,.018f,0,.061f,.008f,50,"4b525a");
            if(i>=-2) B(0,.025f,i*5,.16f,.008f,2.43f,"ddd4b8");
        }
        for(int s=-1;s<=1;s+=2)
        {
            B(16*s,.055f,0,.19f,.11f,49,Rail);
            B(13.8f*s,.027f,0,.17f,.01f,49,Gold);
            for(int row=-1;row<=1;row++)
                for(int level=0;level<2+(row==s?1:0);level++)
                {
                    float x=21*s,y=1.55f+level*3.1f,z=row*14;
                    string paint=Tone("913631","276474","a66b34","30517a");
                    B(x,y,z,4.5f,3.08f,13,paint,true);
                    if(art==null)
                        for(int r=-9;r<=9;r++)
                            Detail(x-2.28f*s,y,z+r*.64f,.12f,2.97f,.17f,paint);
                    B(x,y-1.47f,z,4.68f,.14f,13.12f,Rail);
                    B(x,y+1.47f,z,4.68f,.14f,13.12f,frame);
                    if(art==null)
                    {
                        for(int k=-1;k<=1;k+=2)
                            Detail(x+k*.99f,y,z+6.54f,.077f,2.81f,.084f,zinc);
                        Detail(x-2.38f*s,y+.45f,z+4.8f,.075f,.53f,.82f,Plaster);
                    }
                    else art.Container(new(x,y,z),s,row,level,paint);
                }

            // Running wheels, angled trestles and inspection ladders.
            B(s*16,.54f,-3,2,1.02f,13,Rail,true);
            for(int j=-1;j<=1;j+=2)
            {
                if(art==null)
                {
                    L(new(s*16,.8f,-3+5*j),new(s*16,13,-3+1.2f*j),1.16f,oxide);
                    L(new(s*16,2,-3+4.58f*j),new(s*16,10.5f,-3-2*j),.32f,frame);
                    L(new(s*16,1,-3+j*.33f),new(s*16,13,-3+j*.33f),.065f,Rail);
                }
                else art.Leg(s,j,oxide,frame,Rail);
                B(16*s,2,-3+j*4.65f,1.52f,2.6f,1.31f,Gold,true);
                if(art==null)
                    for(int n=0;n<4;n++)B(16*s,1.35f+n*.48f,-3+j*4.65f,1.56f,.18f,1.36f,Ink);
                else art.Carrier(s,j,Ink,zinc);
            }
            for(int n=0;n<34;n++)Detail(16*s,1.4f+n*.335f,-3,.09f,.072f,.81f,zinc);
            if(art==null)
            {
                B(0,13,-3+s*1.32f,37,.73f,.59f,oxide,true);
                B(0,15.5f,-3+s*1.32f,37,.42f,.61f,oxide);
                for(int k=-9;k<9;k++)
                    L(new(k*2,k%2==0?13:15.5f,-3+s*1.32f),
                      new(k*2+2,k%2==0?15.5f:13,-3+s*1.32f),.21f,oxide);
            }
            else
            {
                Collider(new(lotX,13,lotZ-3+s*1.32f),new(37,.73f,.59f));
                art.Truss(s,oxide,frame);
            }
            LitPanel(17*s,15.97f,-3,.28f,.4f,.28f,"ff2712");
            L(new(s*12,0,-21),new(s*12,24,-21),2.4f,"7d6c61");
            for(int n=0;n<3;n++)
                L(new(s*12,19+n*2,-21),new(s*12,20+n*2,-21),2.51f,"e2d4c4");
        }
        B(0,15.92f,-3,37,.24f,3.12f,Rail,true);
        B(-12,11.22f,-3,3.52f,3.11f,3.4f,oxide,true);
        Glazing(-12,11.41f,-3,3.6f,1.84f,3.46f,"597887");
        B(4,12.96f,-3,4.7f,1.08f,3.75f,Rail);
        craneHook=Mechanism("Chain hoist",new(4,12.6f,-3));
        for(int side=-1;side<=1;side+=2)
            MovingPart(craneHook,new(side*.4f,-2.6f,0),new(.07f,5.2f,.07f),Ink);
        MovingPart(craneHook,new(0,-5.3f,0),new(1.35f,.81f,.65f),Gold);
        MovingPart(craneHook,new(0,-6,0),new(.21f,.78f,.22f),Ink);
        MovingPart(craneHook,new(.24f,-6.36f,0),new(.67f,.18f,.24f),Ink,.13f);
        MovingPart(craneHook,new(.49f,-6.17f,0),new(.15f,.48f,.24f),Ink,-.33f);

        B(0,4.6f,-20,29,9.2f,8,"556273",true);
        B(0,9.3f,-20,30,.42f,9,Rail);
        for(int i=-1;i<=1;i++)
        {
            B(i*9,3,-15.9f,7.4f,6,.18f,Ink);
            for(int n=0;n<14;n++) Detail(i*9,1+n*.345f,-15.72f,6.96f,.29f,.2f,"67727b");
            LitPanel(i*9,6.62f,-15.73f,3.8f,.22f,.21f,"ff9946");
            Glazing(i*9,7.9f,-15.9f,7.32f,1.26f,.08f,"454d5b");
        }
        for(int i=-4;i<=4;i++) B(3.2f*i,8.05f,-15.83f,.14f,1.8f,.21f,Rail);
        PlaceLight(0,5,-14);
        art?.Mount(_solid,new Transform3D(_district,_district*new Vector3(lotX,0,lotZ)));
    }
}
