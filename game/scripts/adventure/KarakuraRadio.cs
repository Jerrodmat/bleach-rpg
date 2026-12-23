using Godot;

namespace Adventure;

public partial class WorldArt
{
    // Captured by this WorldArt owner. Existing trip completion is the only
    // authority; no art state is saved, networked or used for movement.
    readonly bool hillRelayDishEnabled=HillRelayDishArt.Enabled;
    bool hillRelayRestored;
    MeshInstance3D? hillRelayFeed;

    internal void SetHillRelayRestored(bool restored)
    {
        if(hillRelayRestored==restored)return;
        hillRelayRestored=restored;
        if(IsInstanceValid(hillRelayFeed))HillRelayDishArt.SetSignal(hillRelayFeed!,restored);
    }

    private void HillTransmitter()
    {
        const string white="f7ead9", vermilion="cc3926";
        B(0,.008f,0,50,.013f,50,"879961");
        B(0,.019f,-5,29,.012f,38,"bbb4a4");
        B(0,.03f,20,7,.012f,12,"c0b6a2");
        for(int side=-1;side<=1;side+=2)
        {
            Tree(18*side,19,true,1.51f);
            Tree(11*side,17,false,1.32f);
            Tree(21*side,11,false,1.45f);
            for(int i=-3;i<=3;i++)
            {
                float z=i*5f;
                B(14*side,1.32f,z,.16f,2.64f,.16f,Rail,true);
                if(i<3)for(int k=0;k<4;k++)
                    Detail(14*side,.62f+k*.58f,z+2.5f,.049f,.028f,5,Rail);
            }
            for(int n=0;n<6;n++)
                B(5*side,.4f,18+n,.26f,.8f,.26f,n%2==0?vermilion:white,true);
        }
        // Four tapered lattice faces with alternating white and vermilion
        // bays. Wide footings frame the path below the relay equipment.
        Vector3 Corner(int i,int n)
        {
            float radius=7.3f*Mathf.Pow(.765f,n);
            return new(i%4<2?radius:-radius,n*5,-16.4f+(i%4 is 0 or 3?radius:-radius));
        }
        for(int n=0;n<8;n++)
        {
            string tone=n%2==0?vermilion:white;
            for(int i=0;i<4;i++)
            {
                var a=Corner(i,n);
                var b=Corner(i+1,n);
                var c=Corner(i,n+1);
                var d=Corner(i+1,n+1);
                L(a,c,.52f-n*.031f,tone);
                L(c,d,.23f,tone);
                L(a,d,.135f,tone);
                L(b,c,.135f,tone);
                if(n==0)B(a.X,.74f,a.Z,2.23f,1.48f,2.23f,"697680",true);
            }
        }
        for(int i=0;i<2;i++)
        {
            float y=14.76f+i*19.94f,w=8.68f-3.5f*i;
            B(0,y,-16.4f,w,.48f,w,Rail,true);
            B(0,y+.52f,-16.4f,w*.96f,.79f,w*.96f,vermilion);
            Glazing(0,y+.58f,-16.4f,w*.97f,.37f,w*.97f,"92bbd2");
            B(0,y+1.04f,-16.4f,w,.21f,w,white,true);
        }
        L(new(0,39,-16.4f),new(0,51,-16.4f),.48f,white);
        for(int i=0;i<3;i++)L(new(0,40+i*4,-16.4f),new(0,42+i*4,-16.4f),.52f,vermilion);
        LitPanel(0,51.1f,-16.4f,.52f,.52f,.52f,"ff4137");
        radioSweep=Mechanism("Relay array",new(0,18.7f,-16.4f));
        if(hillRelayDishEnabled)hillRelayFeed=HillRelayDishArt.Mount(radioSweep,hillRelayRestored);
        else{
            MovingPart(radioSweep,new(0,0,0),new(13,.24f,.32f),Rail);
            for(int i=-1;i<=1;i+=2)
            {
                MovingPart(radioSweep,new(i*6,0,0),new(1,2.55f,.49f),white);
                MovingPart(radioSweep,new(i*6,0,.27f),new(1,.26f,.1f),vermilion);
            }
        }
        B(-19,2.54f,-6,8,5.08f,18,"f2e1ca",true);
        B(-19,5.23f,-6,8.58f,.31f,18.6f,Rail,true);
        Glazing(-19,3.09f,-6,8.07f,1.55f,18.1f,"466886");
        for(int i=-2;i<=2;i++)B(-14.89f,3,-6+i*3,.25f,1.84f,.12f,Rail);
        B(-18,1.3f,3.15f,2.22f,2.6f,.2f,Rail);
        Bicycle(-21,3.78f,"bc3c36");
        Bicycle(-18,4.7f,"44657c");
        PlaceLight(-17,3,4);
        for(int n=0;n<3;n++)
        {
            float z=-15+n*6;
            B(19,1.3f,z,4.1f,2.6f,4.61f,"82968b",true);
            for(int k=-3;k<=3;k++)Detail(16.76f,1.14f,z+k*.59f,.45f,2.04f,.15f,Rail);
            L(new(19,2.5f,z),new(19,4.4f,z),.39f,Wood);
            for(int k=0;k<4;k++)L(new(19,2.91f+k*.4f,z),new(19,3.06f+k*.4f,z),.76f,white);
        }
    }
}
