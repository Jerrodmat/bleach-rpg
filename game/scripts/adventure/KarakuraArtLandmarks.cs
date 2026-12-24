using Godot;

namespace Adventure;

public partial class WorldArt
{
    private void ArcadeShop(int index)
    {
        string accent = index switch {0=>"c93a36",1=>"308574",2=>"3a65b1",3=>"268683",4=>"de6941",_=>"3f5e8c"};
        string sign = ArcadeFacadeArtEnabled ? index switch
            {0=>"ラーメン",1=>"カフェ",2=>"ホテル",3=>"パン",4=>"フラワー",_=>"レコード"}
            : (index%3) switch {0=>"ラーメン",1=>"カフェ",_=>"ホテル"};
        int floors = index switch {0=>3,1=>2,2=>6,3=>4,4=>2,_=>5};
        float h=floors*3.3f+1.5f;
        string wall=Tone("eed8bc","ebbb9a","dedcd7","b2d2d3");
        B(0,h/2,0,13.72f,h,13.56f,wall,true);
        bool upper=ArcadeUpperArtEnabled;
        // Keep the original load-bearing roof and penthouse render,
        // shadow and collider. New roof art is shallow attached pigment/trim.
        B(0,h-.19f,0,14.14f,.38f,14,Rail);
        B(-3,h+1,-3,3,2,4,wall,true);
        if(upper)QueueArcadeUpperRoof(index,h,wall,accent);
        for(int i=1;i<floors;i++)
        {
            float y=3.3f*i+3.1f;
            if(!upper)
            {
                B(0,y,0,13.8f,2.13f,11.45f,Rail);
                B(0,y,0,12.25f,2.13f,13.69f,Rail);
            }
            string[] palette=upper?new string[5]:Array.Empty<string>();
            for(int j=-2;j<=2;j++)
            {
                // Same authored RNG sequence for the identical five
                // original colors, regardless of the upper art setting.
                string glass=Tone("7197aa","8dc6db","a5ced8","ead4a5");
                if(upper)palette[j+2]=glass;
                else
                {
                    Glazing(0,y,j*2.25f,13.89f,1.9f,2.03f,glass);
                    Glazing(j*2.42f,y,0,2.22f,1.9f,13.78f,glass);
                }
            }
            if(upper)QueueArcadeUpperFloor(index,i,y,wall,accent,palette);
            else
            {
                B(0,y+.46f,0,13.99f,.08f,13.86f,Rail);
                B(0,y-1.26f,0,14.17f,.25f,14.03f,wall);
            }
        }
        B(0,1.5f,6.79f,13.14f,3,.12f,Ink);
        for(int j=-4;j<=4;j++)
        {
            Glazing(j*1.43f,1.44f,6.88f,1.31f,2.57f,.11f,j==0?Glass:"8bb7bc");
            if(Math.Abs(j)<2)continue;
            B(j*1.43f,.5f,6.96f,1.34f,.81f,.11f,accent);
            B(j*1.43f,1.63f,6.96f,.94f,.94f,.1f,Plaster);
            B(j*1.43f,1.68f,7.03f,.58f,.58f,.06f,j%2==0?accent:Gold);
        }
        for(int j=-7;j<=7;j++)
        {
            string canvas=j%2==0||index==0?accent:Plaster;
            B(j*.89f,3.19f,7.61f,.89f,.17f,1.87f,canvas,false,.27f);
            B(j*.89f,2.87f,8.46f,.89f,.32f,.11f,canvas);
        }
        B(0,4.23f,6.9f,13.76f,1.46f,.46f,accent);
        LitPanel(0,4.88f,7.14f,13.68f,.096f,.07f,Gold);
        B(0,1.82f,0,13.84f,3.64f,12.78f,Wood);
        for(int j=-3;j<=3;j++)
        {
            Glazing(0,1.73f,j*1.69f,13.98f,2.48f,1.57f,j%2==0?"7fa5a7":"e8bb80");
            Detail(0,2.42f,j*1.69f,14.12f,.096f,1.62f,Rail);
            Detail(0,.44f,j*1.69f,14.13f,.18f,1.65f,accent);
        }
        B(0,3.43f,0,14.81f,.32f,12.86f,accent);
        LitPanel(0,3.22f,0,14.33f,.11f,12.73f,"ffe5a9");
        B(0,4.19f,0,13.93f,1.21f,12.75f,accent);
        B(0,4.84f,0,14.12f,.13f,12.92f,Rail);
        ArcadeDisplays(index,accent);
        if(index is 0 or 3)
        {
            var saved=_district;
            float x=lotX,z=lotZ;
            var p=_district*new Vector3(x,0,z);
            Lot(p.X,p.Z);
            for(int i=0;i<sign.Length;i++) Letter(sign[i],lotX+i-(sign.Length-1)*.5f,4.22f,lotZ+7.01f);
            Bicycle(-2,7.53f,accent);
            Condenser(4.59f,.49f,7.37f);
            _district=saved;
            lotX=x; lotZ=z;
        }
        for(int i=0;i<sign.Length;i++) Letter(sign[i],lotX+i-(sign.Length-1)*.5f,4.22f,lotZ+7.17f);
        float side = (index<3?1:-1)*5.86f;
        B(side,7.5f,7.65f,1.34f,4.82f,1.83f,Rail);
        B(side,7.5f,7.71f,1.17f,4.58f,1.87f,accent);
        for(int i=0;i<sign.Length;i++)Letter(sign[i],lotX+side,7.5f+(sign.Length*.5f-.5f-i),lotZ+8.69f,true);
        for(int s=-1;s<=1;s+=2)
        {
            float x=4.84f*s;
            B(x,2.5f,8,.09f,.91f,.09f,Rail);
            L(new(x,1.78f,8),new(x,2.55f,8),.48f,"da4839");
            L(new(x,2.11f,8),new(x,2.24f,8),.51f,"ffe4b4");
            B(x,.34f,7.39f,1.5f,.68f,.8f,Wood,true);
            Crown(x,.77f,7.39f,1.53f,.87f,.83f,Pine);
        }
        ArcadeFacade(index,floors,accent);
    }

    private void Workshop(bool warehouse)
    {
        string wall=warehouse?"adbbc1":"cbbaa3", trim=warehouse?"3b6572":"9d5342";
        float h=warehouse?8:5.86f;
        B(0,h/2,-.5f,13,h,12,wall,true);
        B(0,h-.19f,-.5f,13.63f,.4f,12.58f,trim);
        B(0,h-1.66f,-.5f,13.11f,1.48f,12.11f,Rail);
        Glazing(0,h-1.66f,-.5f,13.18f,1.22f,12.18f,"5e859d");
        for(int j=-5;j<=5;j++)
        {
            Detail(j*1.17f,h/2,-.5f,.11f,h,12.27f,trim);
            Detail(0,h/2,-.5f+j*1.13f,13.25f,h,.13f,trim);
        }
        B(-1.32f,1.91f,5.72f,7.76f,3.82f,.3f,Tile);
        B(-1.32f,1.81f,5.91f,7.32f,3.62f,.16f,"a5a8a4");
        for(int i=0;i<14;i++)Detail(-1.32f,.18f+i*.25f,6,7.31f,.038f,.05f,"64788a");
        B(-1.32f,3.87f,6.5f,8.7f,.23f,2.14f,trim);
        LitPanel(-1.32f,3.69f,6.78f,4,.13f,.29f,"ffdb87");
        B(4.5f,1.25f,5.71f,1.58f,2.5f,.24f,trim);
        L(new(-3,h,-3),new(-3,h+3,-3),1.47f,Rail);
        L(new(-3,h+3,-3),new(-3,h+3.42f,-3),1.73f,Sash);
        Condenser(3.56f,h+.49f,2);
    }

    private void ShopHouse(int kind)
    {
        string accent=kind switch {0=>"297d79",1=>"b63a2e",_=>"454775"};
        string sign=kind switch {0=>"カフェ",1=>"ラーメン",_=>"ホテル"};
        B(0,3,0,11,6,10,Plaster,true);
        B(0,4.72f,0,11.12f,1.81f,10.12f,Wood);
        Glazing(0,4.72f,0,11.24f,1.52f,10.24f,"6c939c");
        B(0,1.42f,0,11.33f,2.84f,10.33f,Wood);
        for(int i=-4;i<=4;i++)
        {
            Glazing(i*1.14f,1.45f,0,1.08f,2.29f,10.47f,"c8b89f");
            Detail(i*1.14f,4.72f,0,.13f,1.84f,10.31f,Wood);
            Detail(0,4.72f,i*1.06f,11.31f,1.84f,.13f,Wood);
            B(i*1.14f,2.82f,5.87f,1.14f,.23f,1.63f,kind==0 && i%2==0?Plaster:accent,false,.25f);
        }
        B(0,3.43f,5.23f,11.62f,1,.47f,accent);
        for(int i=0;i<sign.Length;i++)Letter(sign[i],lotX+i-(sign.Length-1)*.5f,3.43f,lotZ+5.55f);
        B(0,6,0,12,.26f,11.27f,Tile);
        B(0,6.24f,0,11.37f,.27f,10.68f,Rail,true);
        Bicycle(3.49f,6.17f,accent);
        Glazing(0,1.53f,0,11.46f,1.32f,7.8f,Glass);
        LitPanel(0,2.52f,5.62f,7,.14f,.37f,"ffdb87");
    }

    partial void CandyShopSubmittedForQa(List<(Transform3D Pose,Color Tint)>[] groups);

    private void CandyShop()
    {
        Lot(-24,20,2);
        bool crafted=UraharaShopFrontArt.Enabled;
        B(0,5.88f,0,19,2.56f,14,"e1d5b8",true);
        B(0,2.3f,-6.86f,19,4.6f,.28f,"e9d8ad",true);
        B(0,4.07f,6.88f,19,1.06f,.24f,Wood,true);
        for(int s=-1;s<=1;s+=2)
        {
            B(s*9.33f,2.3f,0,.34f,4.6f,14,"dcc59d",true);
            B(s*5.85f,1.77f,6.88f,7.3f,3.54f,.28f,Wood,true);
            B(5.98f*s,1.74f,7.14f,6.88f,2.34f,.11f,"dfad76");
            if(!crafted)
            {
                for(int j=1;j<=8;j++)B((2.45f+.79f*j)*s,1.74f,7.22f,.081f,2.39f,.08f,Wood);
                B(5.98f*s,1.61f,7.23f,6.94f,.1f,.09f,Wood);
            }
            B(8.46f*s,1.66f,8,.26f,3.32f,.26f,Wood,true);
            B(9.45f*s,3.57f,0,.26f,7.14f,14.07f,Wood);
            B(3.29f*s,2.69f,7.73f,.09f,1.35f,.09f,Ink);
            L(new(3.29f*s,1.76f,7.73f),new(3.29f*s,2.62f,7.73f),.52f,"fe994d");
            B(s*6,.4f,7.86f,3,.8f,.91f,"976648",true);
            for(int j=0;j<6;j++)B(s*(4.92f+j*.43f),1,7.84f,.39f,.39f,.48f,Tone("ff964c","ffe3ac","9dd0bd"));
        }
        B(0,3.3f,7.66f,20,.25f,1.68f,Wood,true);
        if(!crafted) B(0,3.59f,7.63f,20.36f,.23f,2.15f,Tile,false,.27f);
        if(!crafted) for(int j=-2;j<=2;j++)
        {
            float drop=Math.Abs(j)==2?.97f:.49f;
            B(j*.87f,3.25f-drop/2,7.39f,.84f,drop,.11f,Pine);
            B(j*.87f,3.34f-drop,7.46f,.84f,.062f,.05f,Plaster);
        }
        B(0,5.63f,0,19.11f,2.15f,14.18f,Wood);
        if(!crafted) for(int j=-5;j<=5;j++)B(j*1.66f,5.63f,0,1.51f,1.89f,14.29f,"809799");
        B(0,5.1f,0,19.22f,.13f,14.45f,Wood);
        B(0,7.1f,0,20.61f,.32f,15.64f,Tile);
        B(0,7.4f,0,19.93f,.33f,14.8f,Rail,true);
        if(!crafted) for(int j=-19;j<=19;j++)
            B(j*.52f,3.7f,7.66f,.077f,.078f,2.12f,"516678",false,.27f);
        if(crafted) UraharaShopFrontArt.Mount(_solid,new Transform3D(_district,_district*new Vector3(lotX,0,lotZ)));
        B(0,4.54f,7.48f,5.92f,1.42f,.33f,Wood);
        B(0,4.54f,7.67f,5.61f,1.16f,.13f,Plaster);
        // 浦原商店 painted on the lintel with simple brush strokes.
        void Stroke(int glyph,float x,float y,float u,float v)
        {
            float left=glyph*1.28f-2.39f;
            L(new(left+x,5-y,7.78f),new(left+u,5-v,7.78f),.062f,Wood);
        }
        Stroke(0,0,.03f,.13f,.14f); Stroke(0,0,.34f,.13f,.43f); Stroke(0,0,.88f,.17f,.64f);
        Stroke(0,.21f,.17f,.95f,.17f); Stroke(0,.78f,0,.87f,.1f);
        Stroke(0,.27f,.33f,.27f,.93f); Stroke(0,.88f,.33f,.88f,.93f); Stroke(0,.58f,0,.58f,.94f);
        for(int i=0;i<3;i++)Stroke(0,.27f,.33f+i*.19f,.88f,.33f+i*.19f);
        Stroke(1,.08f,.05f,.95f,.05f); Stroke(1,.08f,.04f,.08f,.61f); Stroke(1,.08f,.61f,0,.9f);
        Stroke(1,.56f,.05f,.47f,.22f); Stroke(1,.3f,.22f,.3f,.56f); Stroke(1,.82f,.22f,.82f,.56f);
        for(int i=0;i<3;i++)Stroke(1,.3f,.22f+i*.17f,.82f,.22f+i*.17f);
        Stroke(1,.56f,.56f,.56f,.93f); Stroke(1,.56f,.93f,.43f,.9f); Stroke(1,.35f,.68f,.2f,.87f); Stroke(1,.73f,.68f,.92f,.87f);
        Stroke(2,.43f,0,.52f,.12f); Stroke(2,0,.12f,.95f,.12f); Stroke(2,.2f,.12f,.3f,.31f); Stroke(2,.74f,.12f,.65f,.31f);
        Stroke(2,.08f,.31f,.88f,.31f); Stroke(2,.08f,.31f,.08f,.94f); Stroke(2,.88f,.31f,.88f,.94f);
        Stroke(2,.37f,.32f,.19f,.53f); Stroke(2,.58f,.32f,.72f,.5f);
        Stroke(2,.32f,.6f,.65f,.6f); Stroke(2,.32f,.83f,.65f,.83f); Stroke(2,.32f,.6f,.32f,.83f); Stroke(2,.65f,.6f,.65f,.83f);
        Stroke(3,.45f,0,.54f,.14f); Stroke(3,.12f,.14f,.95f,.14f); Stroke(3,.12f,.14f,.12f,.59f); Stroke(3,.12f,.59f,0,.91f);
        Stroke(3,.54f,.24f,.54f,.58f); Stroke(3,.54f,.39f,.91f,.39f);
        Stroke(3,.29f,.58f,.84f,.58f); Stroke(3,.29f,.91f,.84f,.91f); Stroke(3,.29f,.58f,.29f,.91f); Stroke(3,.84f,.58f,.84f,.91f);
        CandyShopInterior();
        CandyShopSubmittedForQa(_instances);
    }

    private void CandyShopInterior()
    {
        // The street and shop share the same walkable ground. Local -Z
        // leads to the counter at world (-24, 0, 23.5).
        const string cedar="965537", oak="d59859", paper="fff4c8", matcha="3c7566";
        for(int i=-12;i<=12;i++)
            B(i*.736f,.011f,0,.73f,.019f,13.94f,i%2==0?"b67848":"bd8253");
        B(0,.031f,0,4.36f,.018f,10.4f,"81403a");
        B(0,4.54f,0,18.4f,.12f,13.79f,cedar);
        for(int j=-2;j<=2;j++)
            B(0,4.33f,j*3,18.65f,.34f,.3f,Wood);
        B(0,2,-6.67f,3.8f,4,.13f,Wood);
        for(int i=-5;i<=5;i++)
            B(.307f*i,2,-6.55f,.27f,3.36f,.12f,paper);
        for(int i=0;i<6;i++)
            B(0,.38f+i*.64f,-6.42f,3.43f,.06f,.1f,Wood);
        B(0,2,-6.4f,.13f,4,.09f,Wood);
        B(0,3.79f,-6.2f,3.7f,.24f,.32f,cedar);
        for(int i=-3;i<=3;i++)
            B(i*.48f,3.19f,-6.17f,.46f,1.03f,.08f,matcha);
        for(int s=-1;s<=1;s+=2)
        {
            B(s*2.05f,.05f,0,.09f,.014f,10.4f,oak);
            B(s*2.31f,1.81f,6.6f,.25f,3.62f,.38f,cedar);
            B(s*8.92f,2.22f,0,.26f,4.44f,13.5f,Wood);
            // Recessed display units on either side of the rear sliding door.
            B(s*5.14f,1.85f,-6.4f,5.3f,3.7f,.6f,Wood,true);
            for(int j=0;j<5;j++)
            {
                float y=.29f+j*.74f;
                B(s*5.14f,y,-5.95f,5.36f,.13f,1,cedar);
                B(s*5.14f,y,-5.4f,5.36f,.047f,.09f,oak);
                for(int i=0;i<9;i++)
                {
                    float x=s*(2.84f+i*.574f);
                    string color=Tone(Red,"e59c3d",matcha,"43819c","974264",paper);
                    float height=.31f+.29f*townRoll.NextSingle();
                    B(x,y+.06f+height/2,-5.89f,.46f,height,.43f,color);
                    B(x,y+.24f,-5.65f,.32f,.15f,.07f,paper);
                }
            }
            // Tea tins and stacked parcels, clear of the central walkway.
            B(s*6.68f,.51f,1.52f,3.15f,1.02f,6.95f,cedar,true);
            B(s*6.68f,1.02f,1.52f,3.32f,.15f,7.07f,oak);
            for(int j=0;j<9;j++)
            {
                float z=-1.44f+.74f*j;
                B(s*7.42f,1.45f,z,1.1f,.71f,.69f,Tone(matcha,Red,paper));
                B(s*7.42f,1.46f,z,1.17f,.76f,.099f,oak);
                float x=s*5.83f;
                L(new(x,1.09f,z),new(x,1.67f,z),.53f,Tone("ed9f65","80b9ae","c96652"));
                L(new(x,1.27f,z),new(x,1.45f,z),.55f,paper);
                L(new(x,1.67f,z),new(x,1.73f,z),.56f,Wood);
            }
            for(int j=-1;j<=1;j++)
            {
                float x=s*3.63f,z=j*3.7f;
                B(x,4.08f,z,.044f,.95f,.046f,Ink);
                L(new(x,3.09f,z),new(x,3.93f,z),.73f,"ffcd74");
                for(int k=0;k<4;k++)
                    L(new(x,3.08f+k*.28f,z),new(x,3.13f+k*.28f,z),.76f,Wood);
            }
            _solid.AddChild(new OmniLight3D {
                Position=_district*new Vector3(lotX+s*3.62f,3.2f,lotZ),
                LightColor=new Color("ffd19b"),LightEnergy=2.85f,OmniRange=8.4f,
                DistanceFadeEnabled=true,DistanceFadeBegin=24,DistanceFadeLength=15
            });
        }
        B(0,.57f,-3.5f,9,1.14f,1.2f,cedar,true);
        B(0,1.16f,-3.5f,9.14f,.12f,1.4f,oak);
        B(0,.52f,-2.86f,8.68f,.84f,.11f,matcha);
        for(int j=-5;j<=5;j++)B(j*.8f,.51f,-2.8f,.06f,.79f,.04f,Wood);
        B(2.93f,1.41f,-3.46f,1.08f,.38f,.81f,Ink);
        B(2.93f,1.75f,-3.17f,1.04f,.4f,.2f,Tile);
        B(2.93f,1.76f,-3.04f,.89f,.22f,.08f,"85cfc4");
        B(0,1.27f,-3.38f,.73f,.1f,.58f,Wood);
        L(new(0,1.32f,-3.38f),new(0,1.52f,-3.38f),.38f,Gold);
        L(new(0,1.52f,-3.38f),new(0,1.63f,-3.38f),.09f,Ink);
        for(int i=0;i<5;i++)
        {
            float x=-3.86f+i*.56f;
            L(new(x,1.22f,-3.43f),new(x,1.72f,-3.43f),.44f,Tone("efa956","a24351",Pine));
            L(new(x,1.72f,-3.43f),new(x,1.81f,-3.43f),.45f,Sash);
        }
    }

    private void BroadcastBuilding()
    {
        if(!TryBroadcastStreetfront())Apartments(5);
        for(int j=0;j<10;j++)
        {
            float y=15+j*3,r=4.5f-j*.4f;
            string paint=(j/2)%2==0?Red:Plaster;
            for(int s=-1;s<=1;s+=2)
            for(int t=-1;t<=1;t+=2)
            {
                var a=new Vector3(r*s,y,r*t);
                var b=new Vector3((r-.4f)*s,y+3,(r-.4f)*t);
                L(a,b,.29f,paint);
                L(a,new(-b.X,b.Y,b.Z),.14f,paint);
                L(a,new(b.X,b.Y,-b.Z),.14f,paint);
            }
        }
        B(0,35,0,8,2.4f,8,Red);
        B(0,35,0,8.2f,1.45f,8.2f,Rail);
        for(int j=0;j<8;j++)L(new(0,45+j*1.5f,0),new(0,46.5f+j*1.5f,0),.55f,j%2==0?Plaster:Red);
    }

    private void Clinic()
    {
        Lot(-20,105);
        B(0,6,0,19,12,20,"e8e9df",true);
        B(-14,4,-5,9,8,19,"ccd7d6",true);
        for(int j=0;j<3;j++)
        {
            float y=2+j*3.94f;
            B(0,y,0,19.1f,1.87f,16,Rail);
            B(0,y,0,16.4f,1.87f,20.1f,Rail);
            for(int i=-3;i<=3;i++)B(i*2.29f,y,0,2.1f,1.63f,20.2f,"8dbcc5");
            B(-14,y*.67f,-5,9.1f,1.15f,15,Glass);
            B(0,y+1.21f,0,19.5f,.27f,20.43f,"289399");
        }
        B(0,1.55f,10.21f,5.89f,3.1f,.32f,"41929e");
        B(0,1.55f,10.41f,.12f,3.1f,.13f,Sash);
        B(0,3.29f,11.13f,7.99f,.32f,2.91f,"268788");
        B(0,9,10.27f,4.7f,6,.26f,Sash);
        B(0,9,10.49f,3.07f,.91f,.22f,"24897e");
        B(0,9,10.49f,.91f,3.07f,.23f,"24897e");
        Tree(-14,7,true,1);
        Bench(-13,11);
    }

    private void School()
    {
        Lot(-159,-149.5f);
        B(0,6.5f,0,40,13,17,Plaster,true);
        for(int floor=0;floor<4;floor++)
        {
            float y=1.75f+floor*3.22f;
            if(!KarakuraSchoolArt.Enabled)
            {
                B(0,y,0,40.13f,1.94f,14.2f,Tile);
                B(0,y,0,39.13f,1.94f,17.12f,Tile);
            }
            for(int j=-11;j<=11;j++)
                Glazing(j*1.69f,y,0,1.55f,1.73f,17.24f,"7cb1be");
            if(!KarakuraSchoolArt.Enabled)
            {
                B(0,y+.37f,0,40.29f,.09f,17.32f,Sash);
                B(0,y-1.26f,0,40.37f,.28f,17.45f,"c6af95");
            }
        }
        if(KarakuraSchoolArt.Enabled)
            KarakuraSchoolArt.Mount(_solid,new Transform3D(_district,_district*new Vector3(lotX,0,lotZ)),WallFinish());
        else
        {
            B(0,12.79f,0,40.57f,.42f,17.6f,Rail);
            B(0,6.45f,8.76f,5.88f,12.9f,.26f,"ca8f72");
            B(0,1.4f,9.01f,4.82f,2.8f,.28f,Tile);
            for(int i=-2;i<=2;i++)B(i*.9f,1.49f,9.21f,.81f,2.41f,.11f,Glass);
            B(0,3.16f,9.52f,7,.35f,1.91f,Rail);
        }
        B(0,14,-4,6,2,4,Plaster,true);
        if(!KarakuraSchoolArt.Enabled)
        {
            L(new(0,10,8.9f),new(0,10,9.1f),3.43f,Ink);
            L(new(0,10,9.1f),new(0,10,9.17f),3.18f,"fff6dc");
            for(int i=0;i<12;i++)
            {
                var hand=new Vector3(Mathf.Sin(i*Mathf.Pi/6),Mathf.Cos(i*Mathf.Pi/6),0);
                var c=new Vector3(0,10,9.19f);
                L(c+1.26f*hand,c+1.47f*hand,.086f,Ink);
            }
            L(new(0,10,9.22f),new(.52f,10.59f,9.22f),.12f,Ink);
            L(new(0,10,9.22f),new(-1.02f,10.4f,9.22f),.08f,Ink);
        }
        for(int s=-1;s<=1;s+=2)
        {
            B(0,14.1f,s*8.28f,40,.1f,.1f,Pine);
            B(0,13.4f,s*8.28f,40,.06f,.06f,Pine);
            for(int j=-10;j<=10;j++)B(1.99f*j,13.56f,s*8.28f,.07f,1.12f,.07f,Pine);
            Tree(14*s,11,true,1);
        }
        // Rendered stair treads sit atop one smooth, walkable collision plane.
        const float run=19, rise=13, start=12.5f;
        var slope=new Basis(Vector3.Right,Mathf.Atan2(rise,run));
        _solid.AddChild(new CollisionShape3D {
            Shape=new BoxShape3D { Size=new(3.35f,.2f,Mathf.Sqrt(run*run+rise*rise)) },
            Transform=new(slope,new Vector3(lotX-21.8f,rise/2,lotZ+start-run/2)-slope.Y*.1f)
        });
        for(int j=0;j<64;j++)
            B(-21.8f,rise*(j+.5f)/64-.13f,start-run*(j+.5f)/64,3.36f,.26f,.3f,"a3aab1");
        B(-21.8f,12.83f,-7.41f,3.78f,.34f,1.85f,Tile,true);
        L(new(-23.44f,1,start),new(-23.44f,rise+1,start-run),.11f,Pine);
        for(int j=0;j<=8;j++)B(-23.44f,rise*j/8+.5f,start-run*j/8,.08f,1,.08f,Pine);
        B(0,.008f,-24.5f,44,.012f,26,"e0c294");
        for(int s=-1;s<=1;s+=2)
        {
            B(18*s,.022f,-24.5f,.14f,.01f,18,Plaster);
            B(0,.022f,-24.5f+9*s,36,.01f,.14f,Plaster);
        }
    }
}
