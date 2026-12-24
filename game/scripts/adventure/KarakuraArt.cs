using Godot;

namespace Adventure;

public partial class WorldArt
{
    // Local +Z faces the street. Geometry is baked into world coordinates before
    // batching, including collision, so a block never needs its neighbours loaded.
    private float lotX, lotZ;
    private Random townRoll = new(0);
    private const string Plaster="f6e8cd", Rail="334355", Pine="376b55", Sash="dfe7df", Glass="5792ae";

    private void Lot(float x, float z, int quarterTurns = 0)
    {
        _district = new Basis(Vector3.Up, quarterTurns * Mathf.Pi * .5f);
        var origin = _district.Transposed() * new Vector3(x,0,z);
        lotX = origin.X;
        lotZ = origin.Z;
    }

    private void B(float x,float y,float z,float w,float h,float d,string tone,bool solid=false,float pitch=0)
        => Box(lotX+x,y,lotZ+z,w,h,d,tone,solid,pitch);
    private void L(Vector3 a,Vector3 b,float width,string tone)
    {
        Vector3 center = new(lotX,0,lotZ);
        Line(center+a,center+b,width,tone);
    }
    private void Crown(float x,float y,float z,float w,float h,float d,string tone)
    {
        var turn=new Basis(Vector3.Up,townRoll.NextSingle()*6);
        if(region==1) GardenSpray(new(lotX+x,y,lotZ+z),new(w,h,d),tone,turn);
        else Piece(2,new(lotX+x,y,lotZ+z),new(w,h,d),tone,turn);
    }
    private string Tone(params string[] choices) => choices[townRoll.Next(choices.Length)];
    private void Glazing(float x,float y,float z,float w,float h,float d,string tone)
        => GlassBox(lotX+x,y,lotZ+z,w,h,d,tone);
    private void LitPanel(float x,float y,float z,float w,float h,float d,string tone)
        => GlowBox(lotX+x,y,lotZ+z,w,h,d,tone);

    private void KarakuraBlock(Vector2I key)
    {
        if(key.X == WorldLayout.RiverColumn) return;
        int cx = key.X*BlockSize, cz = key.Y*BlockSize;
        bool core = key == Vector2I.Zero;
        TownQuarter quarter = TownPlan.Quarter(key.X,key.Y);
        int seed = 7919 + key.X*11939 + key.Y*431;
        for(int sx=-1;sx<=1;sx+=2)
        for(int sz=-1;sz<=1;sz+=2)
        {
            // Keep lot decisions stable when a different quadrant gets a landmark.
            int blockSeed=seed+sx*571+sz*193;
            townRoll = new Random(blockSeed);
            if(ChronicleVista(0,key,sx,sz))continue;
            if(key == new Vector2I(-1,-1) && sx<0 && sz<0) { School(); continue; }
            if(SignaturePlace(key,sx,sz)) continue;
            bool clinic = key == new Vector2I(0,1) && sx<0 && sz<0;
            bool tracks = key.X == WorldLayout.RailColumn && sx>0;
            bool grove = !core && !clinic && !tracks && townRoll.Next(quarter switch {
                TownQuarter.Riverside=>4, TownQuarter.Residential=>7, TownQuarter.Campus=>6, _=>18})==0;
            if(grove) { NeighborhoodPark(cx+sx*36,cz+sz*36); continue; }
            if(clinic) Clinic();
            bool deepCourts=!core && !tracks && !clinic &&
                (quarter==TownQuarter.Heights || quarter==TownQuarter.Industrial);
            bool gardenRow=!core && !tracks && !clinic && quarter==TownQuarter.Riverside;
            bool narrow=quarter==TownQuarter.OldTown && !tracks;
            // Alternate the long and short sides of the blocks. Rear lots
            // open onto the smaller service lanes along each block seam.
            for(int ix=0;ix<(tracks||deepCourts||gardenRow?2:3);ix++)
            for(int iz=0;iz<3;iz++)
            {
                if(clinic && iz<=1 && ix<=1) continue;
                if(core && sx<0 && sz>0 && ix<=1 && iz==0)
                {
                    if(ix==0) CandyShop();
                    continue;
                }
                townRoll=new Random(blockSeed+ix*719+iz*73);
                float setback = core ? 20 : 17.8f;
                float x = cx + sx*(deepCourts ? 22+26*ix : gardenRow?19+29*ix :
                    tracks ? ix==0?setback:35 : ix==0?setback:ix==1?36:53);
                float z = cz + sz*(iz==0?setback:iz==1?36:53);
                if(!core && !clinic)
                {
                    // Slight offsets leave a continuous pedestrian lane along block seams.
                    z += narrow ? -sz*1.4f : townRoll.NextSingle()*1.35f;
                    if(!tracks) x += sx*(townRoll.NextSingle()-.3f);
                }
                if(Math.Abs(x)>Limit+12 || Math.Abs(z)>Limit+12) continue;
                bool arcade = core && sz<0 && ix==0;
                int facing = arcade ? -sx : iz==0 ? sz>0?2:0 :
                    deepCourts || gardenRow ? (ix==0?sx:-sx) :
                    ix==0 ? -sx : ix==2 ? sx : sz>0?0:2;
                Lot(x,z,facing);
                if(arcade) ArcadeShop(iz + (sx<0?0:3));
                else if(core && sz>0 && ix==0 && iz>=1) GardenCourt();
                else if(core && sz<0 && sx<0 && ix==1 && iz==0) BroadcastBuilding();
                else BuildTownLot(quarter,ix==0 || iz==0,core);
                if(gardenRow && ix==0)
                {
                    Lot(cx+sx*33, z);
                    B(0,.008f,0,7,.012f,17,"91b965");
                    Tree(0,0,iz==0,1.22f);
                }
            }
            if(core)
            {
                Lot(13*sx,13*sz);
                Tree(0,0,sx==sz,1.18f);
                if(sz<0) Signal(sx);
            }
        }
        Lot(cx,cz);
        PowerLine(core);
        Lot(0,0);
        FinishKarakuraDetail(core);
        FinishArcadeFacades();
        FinishArcadeUpper();
        FinishTownTrees();
    }

    private void BuildTownLot(TownQuarter quarter,bool street,bool core)
    {
        int roll=townRoll.Next(100);
        switch(quarter)
        {
            case TownQuarter.Industrial:
                if(roll<84) Workshop(roll%2==0);
                else Apartments(3);
                break;
            case TownQuarter.Market when street:
                if(roll<65) ShopHouse(roll%3);
                else Apartments(townRoll.Next(4,8));
                break;
            case TownQuarter.Heights:
                if(!street && roll<20) GardenCourt();
                else Apartments(townRoll.Next(5,11));
                break;
            case TownQuarter.OldTown:
                if(street && roll<31) ShopHouse(2);
                else House(true);
                break;
            case TownQuarter.Campus when street && roll<42:
                Apartments(townRoll.Next(3,5));
                break;
            default:
                if(roll<8) GardenCourt();
                else if(roll<(core && street?69:quarter==TownQuarter.Riverside?13:24))
                    Apartments(core?townRoll.Next(3,7):townRoll.Next(3,5));
                else House();
                break;
        }
    }

    private void Apartments(int floors)
    {
        string wall=Tone("e5d7bf","e7b794","a4bac5","c6c0be","ddb6a7","b8d6d3");
        string trim=Tone("5d7a90","5e5b6f","50746d","925d52");
        float h=floors*3;
        B(0,h/2,0,13,h,12,wall,true);
        B(0,h-.13f,0,13.45f,.26f,12.45f,Rail);
        B(0,.26f,0,13.13f,.52f,12.12f,trim);
        B(0,1.25f,6.04f,3.3f,2.5f,.15f,Rail);
        B(0,1.35f,6.14f,2.86f,2,.08f,Glass);
        B(0,1.25f,6.22f,.1f,2.5f,.11f,Sash);
        B(0,2.59f,6.56f,4,.2f,1.38f,trim);
        for(int f=0;f<floors;f++)
        {
            float y=1.6f+f*3;
            B(0,y,0,13.08f,1.36f,8.7f,Rail);
            Glazing(0,y+.13f,0,13.12f,.89f,8.47f,Glass);
            B(0,y,-6.02f,11,1.34f,.09f,trim);
            Glazing(0,y,-6.1f,10.8f,1.16f,.08f,"6c92a9");
            Detail(0,y-.77f,-6.2f,11.3f,.14f,.39f,wall);
            for(int i=-2;i<=2;i++)
            {
                Detail(i*2.06f,y,-6.17f,.13f,1.27f,.08f,Sash);
                Detail(0,y,i*1.95f,13.22f,1.34f,.12f,wall);
            }
            if(f==0)continue;
            B(0,y,6,11.9f,2.22f,.12f,Rail);
            for(int j=-1;j<=1;j++)
                Glazing(j*3.94f,y,6.09f,3.57f,1.96f,.1f,Tone("79b2c7","8eb2c0","50819e","f5dfb5"));
            B(0,y-1.18f,6.57f,12.7f,.26f,1.54f,trim);
            B(0,y-.74f,7.26f,12.62f,.7f,.14f,wall);
            B(0,y-.28f,7.26f,12.64f,.1f,.15f,Rail);
            for(int j=-1;j<=1;j++)
                Detail(j*3.94f,y,6.18f,.083f,1.95f,.1f,Sash);
            if(townRoll.Next(3)==0) Clothesline(townRoll.Next(-1,2)*3.9f,y+.71f,6.83f);
        }
        for(int s=-1;s<=1;s+=2)
        {
            B(s*2,h*.5f,6.54f,.21f,h,1.46f,wall);
            B(s*6.23f,h*.5f,6.54f,.22f,h,1.46f,wall);
            B(s*6.54f,h*.5f,-2,.17f,h,1.23f,wall);
            B(s*6.6f,h*.5f,5.36f,.22f,h,.23f,trim);
            Detail(s*6.57f,h*.5f,-5.37f,.14f,h,.14f,"667989");
            Glazing(s*4.15f,1.58f,6.05f,3.4f,1.44f,.11f,"73939d");
            Detail(s*4.15f,1.58f,6.18f,.12f,1.61f,.16f,trim);
            Detail(s*4.15f,.72f,6.29f,3.63f,.19f,.63f,trim);
        }
        B(-3,h+1.2f,-3,4,2.4f,3,wall,true);
        B(-3,h+2.45f,-3,4.38f,.18f,3.34f,trim);
        B(-3,h+1,-1.48f,1.26f,2,.1f,Rail);
        LitPanel(0,2.42f,6.66f,2.56f,.1f,.33f,"ffe7ad");
        Condenser(-3.57f,.51f,6.48f);
        if(townRoll.Next(4)==0) Bicycle(3.67f,6.85f,Tone(Red,Gold,Tile));
        if(townRoll.Next(2)==0)
        {
            L(new(3,h,2),new(3,h+1.25f,2),1.34f,trim);
            L(new(3,h+1.22f,2),new(3,h+3.65f,2),2.28f,Sash);
            L(new(3,h+3.65f,2),new(3,h+3.8f,2),2.32f,trim);
        }
    }

    private void House(bool traditional=false)
    {
        var world01=traditional?null:BeginWorld01Lot(World01Source.House);
        string wall=traditional?Tone("d8c5a5","f0e2c9","cd9f78"):Tone("f8dfb2","f3e2d4","dbc7ae","c6d8dc","e8c7b7");
        string roof=traditional?Tone("404856","544144","505963"):Tone("466886","8a5352","415777","507871","6b6a76");
        B(0,3,-1,10.8f,6,9.8f,wall,true);
        B(0,.27f,-1,11,.54f,10,"979398");
        B(0,3.05f,-1,11.6f,.19f,10.7f,roof);
        for(int i=0;i<2;i++)
        {
            float y=1.53f+i*3;
            B(0,y,-1,10.9f,1.52f,5.5f,Tile);
            Glazing(0,y+.08f,-1,10.96f,1.21f,5.24f,Glass);
            B(0,y,-5.94f,6.7f,1.2f,.14f,Tile);
            Glazing(0,y,-6.04f,6.48f,.99f,.08f,"6694a4");
            for(int j=-1;j<=1;j++)
            {
                Detail(0,y,-1+j*1.77f,11.08f,1.54f,.15f,wall);
                Detail(j*1.7f,y,-6.12f,.11f,1.16f,.09f,Sash);
            }
            Detail(0,y+.92f,-1,11.79f,.14f,5.95f,roof);
            for(int s=-1;s<=1;s+=2)
            {
                float x=2.92f*s;
                B(x,y,3.91f,3.43f,1.85f,.14f,Tile);
                Glazing(x,y,4.01f,3.2f,1.65f,.1f,Tone("9ebdce","6e8fa4","eed6a9"));
                B(x,y,4.1f,.083f,1.77f,.12f,Sash);
                B(x,y+.89f,4.21f,3.7f,.13f,.72f,roof);
            }
        }
        B(0,1.17f,4,1.71f,2.34f,.2f,Wood);
        B(.55f,1.42f,4.12f,.35f,1.6f,.12f,"efc684");
        B(0,2.58f,4.39f,2.21f,.14f,1.22f,roof);
        HomeRoof(roof,traditional || townRoll.Next(2)==0);
        HomeFront(traditional,roof);
        for(int s=-1;s<=1;s+=2)
        {
            B(s*3.8f,.53f,6.29f,5,1.06f,.25f,traditional?Wood:"bdbcb3",true);
            B(s*3.8f,1.1f,6.29f,5.1f,.09f,.35f,Rail);
            Crown(s*4,1.25f,5.8f,4,1.4f,1.3f,Pine);
        }
        B(1.6f,1.13f,6.43f,.62f,.4f,.28f,Red);
        Detail(1.6f,1.22f,6.59f,.5f,.05f,.05f,Ink);
        L(new(-3,7,0),new(-3,9.55f,0),.068f,Rail);
        B(-3,9.35f,0,1.4f,.065f,.08f,Rail);
        B(-3,9.03f,0,.92f,.065f,.08f,Rail);
        CollectWorld01Capture(world01,preserveShrubs:true);MountWorld01Capture(world01);
    }

    private void Tree(float x,float z,bool pink,float scale)
    {
        if(region==1)
        {
            PlantTree(x,z,pink,scale);
            return;
        }
        float y=2.53f*scale;
        Collider(new(lotX+x,y/2,lotZ+z),new(.45f*scale,y,.45f*scale));
        if(region==0&&TownTreeArtEnabled)
        {
            // Consume the exact old six repetitions in their original order:
            // branch top, first crown's spin, Tone(3), second crown's spin.
            // No new RNG calls; surrounding homes, streets and props stay put.
            float tilt=0,spin=0;int shade=0;
            for(int j=0;j<6;j++)
            {
                float top=townRoll.NextSingle(),first=townRoll.NextSingle();
                int color=townRoll.Next(3);
                townRoll.NextSingle();
                if(j==0){tilt=top;spin=first;shade=color;}
            }
            QueueTownTree(x,z,pink,scale,spin,tilt,shade);
            return;
        }
        L(new(x,0,z),new(x,y+.7f,z),.45f*scale,Wood);
        for(int j=0;j<6;j++)
        {
            float a=j*2.4f;
            float u=x+Mathf.Cos(a)*1.48f*scale,v=z+Mathf.Sin(a)*1.48f*scale;
            float top=y+scale*(1.26f+townRoll.NextSingle()*1.6f);
            L(new(x,y-.35f,z),new(u,top,v),.19f*scale,Wood);
            Crown(u,top,v,3.7f*scale,2.32f*scale,3.64f*scale,pink?"cb7492":"2b7156");
            Crown(u,top+.62f*scale,v,3.38f*scale,2.25f*scale,3.2f*scale,
                pink?Tone("ffb2c2","ffcede","ffd4dd"):Tone("72af56","93bc5b","62a95c"));
        }
    }

    private void GardenCourt()
    {
        var world01=BeginWorld01Lot(World01Source.Garden);
        B(0,.006f,0,14,.01f,14,"95b763");
        B(0,.016f,0,2.4f,.01f,14,"e7d3a9");
        CollectWorld01Capture(world01);
        Tree(-4,-2,townRoll.Next(4)==0,1.06f);
        Tree(4,2,false,.89f);
        ResumeWorld01Capture(world01);
        Bench(-4,4);
        CollectWorld01Capture(world01);MountWorld01Capture(world01);
    }

    private void Bench(float x,float z)
    {
        for(int s=-1;s<=1;s+=2)
            B(x+s*1.1f,.27f,z,.2f,.54f,.71f,Rail);
        B(x,.55f,z,3.14f,.15f,.75f,"b57850",true);
        B(x,1,z-.35f,3.14f,.54f,.12f,"ab6346");
    }

    private void NeighborhoodPark(float x,float z)
    {
        Lot(x,z);
        B(0,.006f,0,50,.01f,50,"91b266");
        B(0,.014f,0,50,.01f,4,"d6c295");
        B(0,.02f,0,4,.01f,50,"d6c295");
        for(int i=-2;i<=2;i++)
        for(int s=-1;s<=1;s+=2)
        {
            Tree(s*20,i*9,i%2==0,1.36f);
            if(i!=0) Tree(i*7,s*18,true,1.06f);
            if(i<0) Bench(s*8,i*4);
        }
        // Sand lot with a pair of goals.
        B(0,.032f,0,31,.012f,15,"e4cca1");
        for(int s=-1;s<=1;s+=2)
        {
            B(13*s,1.2f,-3,.15f,2.4f,.15f,Sash);
            B(13*s,1.2f,3,.15f,2.4f,.15f,Sash);
            B(13*s,2.4f,0,.15f,.15f,6.15f,Sash);
            B(13*s,.05f,0,.09f,.01f,12,Plaster);
            B(0,.05f,6*s,26,.01f,.09f,Plaster);
        }
    }

    private void PowerLine(bool center)
    {
        // Exact end positions join the next block, even when loaded in reverse.
        float X(int z) => ((int)lotX==0 && lotZ+z==48) ? -12.5f : -9.5f;
        for(int z=-48;z<64;z+=32)
        {
            float x=X(z);
            L(new(x,0,z),new(x,9.6f,z),.24f,"74727a");
            Collider(new(lotX+x,4.8f,lotZ+z),new(.24f,9.6f,.24f));
            B(x,9,z,2.3f,.12f,.13f,Rail);
            B(x,7.72f,z,1.7f,.12f,.13f,Rail);
            L(new(x+.31f,6.2f,z),new(x+.31f,7.33f,z),.52f,Rail);
            L(new(x,5.6f,z),new(x+1.7f,6.15f,z),.085f,Rail);
            B(x+1.8f,6.14f,z,1.15f,.16f,.47f,"ffefce");
            for(int n=0;n<6;n++)B(x,.5f+n*.23f,z,.27f,.23f,.25f,n%2==0?Gold:Ink);
            for(int i=-1;i<=1;i++)
            {
                float y=i==0?7.88f:9.19f;
                B(x+i*.96f,y-.05f,z,.12f,.24f,.12f,Sash);
                Vector3 Wire(float t)=>new(Mathf.Lerp(x,X(z+32),t)+i*.96f,y-3.6f*t*(1-t),z+32*t);
                int pieces=center?8:4;
                for(int j=0;j<pieces;j++)
                    L(Wire((float)j/pieces),Wire((j+1f)/pieces),.037f,Ink);
            }
        }
    }

    private void Signal(int side)
    {
        float x=-side*2.46f;
        L(new(x,0,0),new(x,5.8f,0),.18f,Rail);
        Collider(new(lotX+x,2.9f,lotZ),new(.18f,5.8f,.18f));
        B(x-side*1.6f,5.58f,0,3.3f,.12f,.13f,Rail);
        B(x-side*3.1f,5.4f,.1f,2.38f,.83f,.28f,Ink);
        for(int j=-1;j<=1;j++)
        {
            float u=x-side*3.1f+j*.74f;
            B(u,5.7f,.36f,.6f,.11f,.48f,Rail);
            L(new(u,5.34f,.19f),new(u,5.34f,.32f),.51f,j==-1?"52ffb5":j==0?"94754e":"a74646");
        }
    }
}
