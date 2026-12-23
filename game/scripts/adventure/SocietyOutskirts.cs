using Godot;

namespace Adventure;

public partial class WorldArt
{
    partial void EastFoothillLotForQa(Vector2I key,int sx,int sz,int roll,int band);

    private void Outskirts(Vector2I key,int x,int z)
    {
        int band=Math.Max(Math.Abs(key.X),Math.Abs(key.Y));
        for(int sx=-1;sx<=1;sx+=2)
        for(int sz=-1;sz<=1;sz+=2)
        {
            float px=x+sx*35,pz=z+sz*35;
            if(Math.Abs(px)>Limit+10 || Math.Abs(pz)>Limit+10)continue;
            if(ChronicleVista(1,key,sx,sz))continue;
            if(key==new Vector2I(0,-2) && sx>0 && sz>0) { DyeWharf(); continue; }
            // Turn a quarter of the stalls toward each north/south through road.
            int face=sx==sz?-sx:sz>0?2:0;
            Lot(px,pz,face);
            int roll=townRoll.Next(10);
            EastFoothillLotForQa(key,sx,sz,roll,band);
            if(roll<band-2)
            {
                if(roll%2==0)
                {
                    // Terraced plots behind the village.
                    for(int j=-2;j<=2;j++)
                    {
                        B(0,.03f,j*7,37,.058f,6.71f,j%2==0?"799254":"93a153");
                        B(0,.15f,j*7-3.18f,37,.29f,.33f,"9b804d");
                        for(int i=-4;i<=4;i++)B(i*4,.17f,j*7,.49f,.33f,5.9f,"b8b155");
                    }
                }
                for(int i=-2;i<=2;i++)
                {
                    Tree(i*8,-19,false,1.54f);
                    if(roll%2==1)Tree(i*8,townRoll.Next(-6,16),false,1.96f);
                }
                Tree(19,16,true,1.63f);
                continue;
            }
            if(roll==9 && band<=4)
            {
                Hall(0,-4,27,20,2,false);
                StoneLamp(-5,14);
                StoneLamp(5,14);
                Sakura(16,15,1.39f);
                Sakura(-16,15,1.51f);
                continue;
            }
            bool trading=band<=3;
            for(int row=-1;row<=1;row+=2)
            for(int i=-1;i<=1;i++)
            {
                float u=i*15.2f, v=row*12.4f+townRoll.NextSingle()*1.34f-.67f;
                if(townRoll.Next(9)<band/2)
                    Tree(u,v,townRoll.Next(5)==0,1.52f);
                else
                    TimberHouse(u,v,band<=4 && townRoll.Next(2)==0,trading && row==1);
            }
            if(trading)
            {
                StoneLamp(-7.7f,21);
                StoneLamp(7.7f,21);
            }
            // Between the shop walls and the crossing, keep a little space
            // for shade and the produce sellers. Each verge is 9 m off-axis.
            Lot(px,pz);
            if(trading || roll%2==0)
            {
                Tree(-sx*22,-sz*21,townRoll.Next(2)==0,1.22f);
                Tree(-sx*22,sz*19,false,1.07f);
                Tree(sx*21,-sz*22,true,1.33f);
                for(int i=-2;i<=2;i++)
                {
                    Crown(-sx*22,.51f,sz*(19+i),1.75f,1.3f,1.53f,Tone("638248","889d4a","597748"));
                    Crown(sx*(21+i),.57f,-sz*22,1.56f,1.27f,1.67f,Tone("738645","71854b","597748"));
                }
            }
            if(trading)
            {
                Lot(x+sx*12.18f,pz+sz*5,-sx);
                VillageStall();
                Lot(px+sx*4,z+sz*12.18f,sz>0?2:0);
                VillageStall();
            }
        }
        if(band<=3)
        {
            Lot(x,z);
            LanternString(-24);
            Lot(x,z,1);
            LanternString(24);
        }
    }

    private void LanternString(float z)
    {
        const float width=10.27f;
        for(int s=-1;s<=1;s+=2)
        {
            B(s*width,4.02f,z,.28f,8.04f,.28f,Beam,true);
            B(s*width,.56f,z,.44f,1.12f,.44f,Jet);
            B(s*width,7.84f,z,.47f,.43f,.47f,Brass);
            B(s*width,8.12f,z,.61f,.14f,.61f,Jet);
            B(s*width,1.14f,z,.39f,.12f,.39f,"d59046");
            Standard(s*width,7.35f,z+.26f,3.34f,s<0?"803546":"275b66");
        }
        Vector3 Cord(int n)=>new(width*n/8,6.26f+.021f*n*n,z);
        for(int i=-8;i<8;i++)
        {
            L(Cord(i),Cord(i+1),.049f,Soot);
            if(i%2==0)continue;
            var p=Cord(i);
            B(p.X,p.Y-.25f,z,.053f,.5f,.053f,Beam);
            Piece(9,new(lotX+p.X,p.Y-.86f,lotZ+z),new(.93f,1.17f,.93f),
                i%4 is 1 or -3?"ffd389":"ee5138",Basis.Identity);
            B(p.X,p.Y-.35f,z,.66f,.11f,.66f,Jet);
            B(p.X,p.Y-1.39f,z,.66f,.11f,.66f,Jet);
            B(p.X,p.Y-1.5f,z,.27f,.12f,.27f,Brass);
            B(p.X,p.Y-1.74f,z,.092f,.42f,.092f,Vermilion);
            B(p.X,p.Y-1.96f,z,.148f,.1f,.148f,Brass);
        }
    }

    private void VillageStall()
    {
        string silk=Tone("943539","327077","293954","b65a33");
        B(0,.5f,0,4.04f,1,1.51f,Beam,true);
        B(0,.98f,0,4.22f,.14f,1.68f,"d9a566");
        B(0,.86f,0,4.07f,.066f,1.59f,"40292b");
        B(0,.12f,0,4.13f,.22f,1.6f,"40292b");
        B(0,2.88f,1.14f,4.71f,.104f,.17f,"613a2a");
        for(int s=-1;s<=1;s+=2)
        {
            B(s*1.94f,1.64f,-.37f,.15f,3.28f,.15f,Wood);
            B(s*1.94f,1.59f,.59f,.15f,3.18f,.15f,Wood);
            B(s*1.94f,.5f,0,.19f,.84f,1.61f,"442832");
            B(s*1.6f,2.75f,.52f,.37f,.14f,.38f,Jet);
            Piece(9,new(lotX+s*1.6f,2.39f,lotZ+.52f),new(.55f,.78f,.55f),"ffab5c",Basis.Identity);
            B(s*1.6f,2.03f,.52f,.39f,.1f,.39f,Jet);
            B(s*1.6f,1.91f,.52f,.092f,.18f,.092f,Red);
            B(s*2.26f,3.18f,0,.087f,.172f,2.61f,"c08852",false,.21f);
        }
        B(0,3.13f,0,4.69f,.18f,2.52f,silk,false,.21f);
        for(int i=-3;i<=3;i++)
        {
            float bottom=2.42f+.036f*Mathf.Sin(i*2.3f);
            B(i*.63f,bottom+.235f,1.17f,.6f,.5f,.083f,silk);
            B(i*.63f,bottom+.069f,1.23f,.6f,.047f,.05f,Rice);
            if(i%2==0) Piece(0,new(lotX+i*.63f,bottom+.264f,lotZ+1.215f),
                new(.141f,.141f,.035f),Rice,new Basis(Vector3.Back,Mathf.Pi/4));
        }
        for(int j=-1;j<=1;j++)
        {
            float x=j*1.15f;
            B(x,1.18f,.06f,1.06f,.26f,1.01f,"ad784b");
            B(x,1.29f,.58f,1.09f,.11f,.079f,"e5ad68");
            string produce=Tone("ea7b30","a74c33","b1b644","ecc464");
            for(int i=-1;i<=1;i++)L(new(x+i*.31f,1.29f,.23f),new(x+i*.31f,1.53f,.23f),.3f,produce);
            L(new(x,1.29f,-.17f),new(x,1.65f,-.17f),.46f,produce);
        }
    }

    private void TimberHouse(float x,float z,bool upstairs,bool stall)
    {
        string timber=Tone("684539","5b3730","855233");
        string panel=Tone("d2ae7b","e5c89f","c8ad8a","b38562");
        float h=upstairs?6.53f:3.74f;
        B(x,h/2,z,11.68f,h,11.2f,panel,true);
        B(x,.49f,z,11.91f,.98f,11.36f,timber);
        for(int s=-1;s<=1;s+=2)
        {
            B(x+s*5.74f,h/2,z,.35f,h,11.57f,Soot);
            B(x,h/2,z+5.42f*s,12,h,.37f,timber);
            B(x+s*1.39f,h/2,z,.26f,h,11.69f,timber);
        }
        for(int j=0;j<(upstairs?2:1);j++)
        {
            float y=1.87f+j*2.91f;
            B(x,y,z,11.93f,1.37f,6.75f,timber);
            B(x,y-.77f,z,12.09f,.12f,11.59f,"75442d");
            for(int k=-2;k<=2;k++) LitPanel(x,y,z+k*1.29f,12.04f,1.19f,1.11f,"f3cf8e");
            B(x,y+.11f,z,12.17f,.11f,6.93f,timber);
            B(x,y+.89f,z,12.98f,.15f,7.26f,Shale);
            B(x,y,z,10.75f,1.56f,11.35f,Soot);
            for(int i=-3;i<=3;i++)
                LitPanel(x+i*1.5f,y,z,1.29f,1.27f,11.43f,"ffd996");
            B(x,y,z,10.76f,.098f,11.53f,timber);
            B(x,y+1.36f,z,12.93f,.29f,12.43f,Soot);
        }
        B(x,1.41f,z+5.78f,2.47f,2.82f,.16f,timber);
        B(x,1.38f,z+5.89f,.089f,2.69f,.12f,Soot);
        B(x,.49f,z+5.89f,2.49f,.18f,.12f,Soot);
        for(int s=-1;s<=1;s+=2)
        {
            B(x+s*1.21f,1.41f,z+5.91f,.13f,2.82f,.21f,Soot);
            B(x+s*.23f,1.32f,z+5.94f,.067f,.28f,.079f,Brass);
        }
        B(x,3.08f,z+6.3f,11.87f,.19f,2.16f,Shale,false,.23f);
        TileRoof(x,h,z,13.35f,13.3f,2,false);
        if(!stall)return;
        string dye=Tone("793540","396373","6f703a","378275");
        for(int j=-3;j<=3;j++)
            B(x+j*.58f,2.42f,z+6.69f,.55f,.93f,.09f,dye);
        B(x-3.56f,.51f,z+6.88f,3.25f,1.02f,1.37f,Beam,true);
        B(x-3.56f,1.03f,z+6.88f,3.42f,.14f,1.5f,"c78e55");
        for(int i=-2;i<=2;i++)
            B(x-3.56f+i*.54f,1.34f,z+6.88f,.47f,.49f,.68f,Tone(Rice,Vermilion,Brass,dye));
        B(x+4,1.58f,z+6.96f,.21f,3.16f,.21f,Beam);
        LitPanel(x+3.41f,2.32f,z+6.96f,.65f,.84f,.65f,"ff9e47");
        B(x+3.41f,2.74f,z+6.96f,.71f,.12f,.71f,Jet);
    }
}
