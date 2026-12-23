using Godot;

namespace Adventure;

public partial class WorldArt
{
    readonly bool marketYagura=LanternMarketYaguraArt.Enabled;
    private void LanternMarket()
    {
        B(0,.009f,0,50,.014f,50,"94ac64");
        B(0,.023f,0,24,.012f,50,"d9c49e");
        B(0,.033f,-11,50,.008f,14,"d9c49e");
        for(int s=-1; s<=1; s+=2)
        {
            for(int i=0; i<4; i++)
            {
                float z=18-7*i;
                Tree(s*20,z,i%2==0,1.28f);
                Bench(s*15,z);
                Lot(-36+s*6.8f,-92+z,-s);
                FestivalStall(i+(s==1 ? 0 : 2));
                Lot(-36,-92);
            }
            Tree(20*s,-20,true,1.34f);
            Tree(11*s,-20,false,1.15f);
            B(10*s,.56f,7.5f,.24f,1.12f,29,"995735",true);
            B(10*s,1.12f,7.5f,.34f,.09f,29,Wood);
            for(int i=0; i<6; i++)
            {
                float z=22-i*7;
                B(9.35f*s,3,z,.21f,6,.21f,Wood,true);
                B(9.35f*s,5.74f,z,.28f,.23f,.28f,Gold);
            }
        }

        // Bowed lantern strings cross the entire avenue, with enough
        // headroom under the center to frame the drum at the far end.
        for(int i=0; i<6; i++)
        {
            float z=22-i*7;
            Vector3 Wire(int j) => new(j*1.335f,4.65f+j*j*.021f,z);
            for(int j=-7; j<7; j++)
            {
                var p=Wire(j);
                L(p,Wire(j+1),.039f,Ink);
                if(j==-7) continue;
                L(p-Vector3.Up*.36f,p,.034f,Ink);
                PaperLamp(p.X,p.Y-.67f,z,(i+j)%3==0);
            }
        }
        PlaceLight(0,3.6f,14);
        PlaceLight(0,3.6f,0);
        B(0,.7f,-14,8,1.4f,8,Wood,true);
        if(!marketYagura)for(int i=-6; i<=6; i++)
        {
            string tone=i%2==0?"c63436":Plaster;
            B(i*.61f,.7f,-14,.61f,1.24f,8.15f,tone);
            B(0,.7f,-14+i*.61f,8.15f,1.24f,.61f,tone);
        }
        B(0,1.34f,-14,8.34f,.13f,8.34f,"d38b4e");
        B(0,5.82f,-14,9.3f,.35f,9.3f,Red,true);
        if(!marketYagura){
            B(0,6.19f,-14,9.47f,.44f,9.47f,Tile);
            for(int i=0; i<7; i++) B(0,6.48f+i*.24f,-14,8.6f-i*.88f,.27f,8.6f-i*.88f,Tile);
        }
        for(int s=-1; s<=1; s+=2)
        for(int j=-1; j<=1; j+=2)
        {
            B(3.6f*s,3.65f,-14+3.6f*j,.29f,4.5f,.29f,Red,true);
            PaperLamp(3.06f*s,5,-14+3.6f*j,true);
        }
        // Walk up from the rear to the taiko stand.
        float pitch=-Mathf.Atan2(1.4f,3);
        PlaceSlope(new Vector3(0,.7f,-19.5f)-new Basis(Vector3.Right,pitch).Y*.1f,
            new(3,.2f,Mathf.Sqrt(10.96f)),pitch);
        for(int i=0; i<7; i++) B(0,.2f*i,-20.79f+i*3f/7,3,.2f,.44f,"ad613b");
        B(0,1.83f,-14,2.15f,.86f,1.6f,Wood);
        if(!marketYagura)L(new(0,3,-14.94f),new(0,3,-13.06f),2.32f,"a33923");
        Collider(new(lotX,2.8f,lotZ-14),new(2.14f,2.8f,2.12f));
        if(!marketYagura)for(int s=-1; s<=1; s+=2)
        {
            L(new(0,3,-14+s*.92f),new(0,3,-14+s*1.03f),2.44f,Ink);
            L(new(0,3,-14+s*1.03f),new(0,3,-14+s*1.08f),2.18f,"ffdeab");
            for(int j=0; j<16; j++)
            {
                float a=j*Mathf.Pi/8;
                B(Mathf.Cos(a)*.97f,3+Mathf.Sin(a)*.97f,-14+s*1.1f,.11f,.11f,.06f,Wood);
            }
        }
        if(marketYagura)LanternMarketYaguraArt.Mount(_solid,
            new Transform3D(_district,_district*new Vector3(lotX,0,lotZ)));
        PlaceLight(0,4.3f,-11.4f);
    }

    private void PaperLamp(float x,float y,float z,bool cream)
    {
        string paper=cream?"ffdda1":"ff5034";
        Piece(9,new(lotX+x,y,lotZ+z),new(.59f,.83f,.59f),paper,Basis.Identity);
        for(int s=-1; s<=1; s+=2) B(x,y+.41f*s,z,.32f,.08f,.32f,Ink);
        B(x,y-.54f,z,.055f,.19f,.055f,Gold);
    }

    private void FestivalStall(int index)
    {
        int type=index%4;
        string shade=type switch {0=>"bd2d39",1=>"167f84",2=>"304880",_=>"d86b32"};
        string sign=type switch {0=>"ラーメン",1=>"カフェ",2=>"タコス",_=>"メロン"};
        B(0,1.48f,-1.54f,5.15f,2.96f,.21f,Wood,true);
        B(0,1.74f,-1.41f,4.76f,1.78f,.1f,shade);
        B(0,.54f,1.12f,5.32f,1.08f,1.09f,shade,true);
        B(0,1.09f,1.12f,5.4f,.13f,1.22f,"bc763e");
        for(int s=-1; s<=1; s+=2)
        {
            B(2.48f*s,1.55f,1.46f,.19f,3.1f,.19f,Wood);
            B(0,3.45f,s*.99f,5.83f,.14f,2.24f,shade,false,s*.37f);
            PaperLamp(2.26f*s,2.37f,1.94f,true);
        }
        Collider(new(lotX,3.13f,lotZ),new(5.72f,.29f,4));
        B(0,2.81f,2,5.76f,.76f,.11f,shade);
        B(0,2.44f,2.02f,5.76f,.052f,.12f,Gold);
        for(int i=0; i<sign.Length; i++)
        {
            float u=i-(sign.Length-1)*.5f;
            Letter(sign[i]=='ロ'?'コ':sign[i],lotX+u,2.84f,lotZ+2.08f);
            if(sign[i]=='ロ') B(u-.29f,2.84f,2.08f,.082f,.6f,.081f,"fff6df");
        }
        for(int i=-2; i<=2; i++)
        {
            float x=.83f*i;
            if(type==0)
            {
                L(new(x,1.16f,1.1f),new(x,1.43f,1.1f),.61f,Plaster);
                L(new(x,1.43f,1.1f),new(x,1.45f,1.1f),.53f,"c78536");
                B(x+.14f,1.54f,1,.17f,.24f,.04f,Pine);
            }
            else if(type==1)
            {
                L(new(x,1.16f,1.06f),new(x,1.52f,1.06f),.31f,Plaster);
                L(new(x,1.52f,1.06f),new(x,1.54f,1.06f),.27f,Wood);
            }
            else if(type==2)
            {
                B(x,1.23f,1.08f,.7f,.14f,.52f,Plaster);
                for(int j=-1; j<=1; j++)
                    B(x+j*.18f,1.37f,1.08f,.14f,.15f,.4f,Gold);
            }
            else
            {
                L(new(x,1.16f,1.12f),new(x,1.45f,1.12f),.52f,"90b64d");
                L(new(x,1.45f,1.12f),new(x,1.51f,1.12f),.48f,"dfec99");
            }
        }
    }
}
