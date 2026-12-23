using Godot;

namespace Adventure;

public partial class WorldArt
{
    private const string Chalk="fff8e7", Rice="eee2c4", Shale="293349", Jet="171d2d",
        Mortar="b9b8af", Vermilion="bf382b", Brass="efac47", Beam="6d3931", Soot="34222a";

    // Nine inner cells form the walled precincts. The same axes continue
    // through all four gates into Rukongai, including the flight courses.
    partial void EastFoothillBlockForQa(Vector2I key,List<(Transform3D Pose,Color Tint)>[] groups);

    private void SocietyBlock(Vector2I key)
    {
        int x=key.X*BlockSize, z=key.Y*BlockSize;
        townRoll=new Random(967+key.X*1229+key.Y*7919);
        if(Math.Max(Math.Abs(key.X),Math.Abs(key.Y))>1)
            Outskirts(key,x,z);
        else
        {
            if(key==Vector2I.Zero) CourtOfSouls();
            else
            {
                for(int sx=-1;sx<=1;sx+=2)
                for(int sz=-1;sz<=1;sz+=2)
                {
                    if(key==Vector2I.Up && sx<0 && sz>0) { ExecutionHill(); continue; }
                    if(key==Vector2I.Left && sx>0 && sz>0) { HealingSpring(); continue; }
                    if(key==Vector2I.Right && sx<0 && sz>0) { IronBellDojo(); continue; }
                    int slot=(key.X+1)*12+(key.Y+1)*4+(sx+1)+(sz+1)/2;
                    int orientation=sz==1?2:0;
                    Lot(x+sx*33,z+sz*33,orientation);
                    // Slots 16–19 are the central court. The numbered compounds
                    // occupy alternate sites on either side of it, once each.
                    if(slot%2==0 && slot<=28) Ward(slot/2+(slot<16?1:-1),sx*sz);
                    else OuterCourt(slot%3);
                }
                if(key.Y==-1) { Lot(x,z); Enclosure(key.X==0,0); }
                if(key.Y==1) { Lot(x,z,2); Enclosure(key.X==0,2); }
                if(key.X==-1) { Lot(x,z,1); Enclosure(key.Y==0,1); }
                if(key.X==1) { Lot(x,z,-1); Enclosure(key.Y==0,3); }
            }
        }
        FinishGardenBeds();
        FinishStandards();
        PlantVerge(key);
        EastFoothillBlockForQa(key,_instances);
        SpringBlockForQa(key,_instances);
        Lot(0,0);
    }

    partial void CourtRoofsSubmittedForQa(List<(Transform3D Pose,Color Tint)>[] groups);

    private void CourtOfSouls()
    {
        Lot(0,0);
        // The central processional arch frames the distant north gate. The
        // lower crosspiece clears the whole height of the movement circuit.
        for(int s=-1;s<=1;s+=2)
        {
            float post=11.35f*s;
            L(new(post,0,-31),new(post,16.22f,-31),1.68f,Vermilion);
            Collider(new(post,8,-31),new(1.68f,16,1.68f));
            L(new(post,0,-31),new(post,2.02f,-31),1.92f,Jet);
            L(new(post,2.02f,-31),new(post,2.19f,-31),1.94f,Brass);
            L(new(post,11.48f,-31),new(post,11.81f,-31),1.87f,Brass);
            L(new(post,14.91f,-31),new(post,15.51f,-31),2.14f,Jet);
            B(post,15.63f,-31,3.3f,.33f,2.57f,"6c3a2b");
            B(post,15.87f,-31,3.42f,.38f,2.63f,Brass);
            B(post,15.87f,-31,2.97f,.23f,2.66f,"996131");
            L(new(post,.04f,-31),new(post,.23f,-31),2.06f,Shale);
            L(new(post,1.88f,-31),new(post,2.04f,-31),1.98f,"463539");
            L(new(post,2.25f,-31),new(post,2.3f,-31),1.83f,"c8974e");
            L(new(post,11.43f,-31),new(post,11.5f,-31),1.94f,Soot);
            L(new(post,11.8f,-31),new(post,11.87f,-31),1.94f,Soot);
            L(new(s*16.3f,17,-31),new(s*16.3f,15.21f,-31),.09f,Jet);
            Piece(9,new(s*16.3f,14.33f,-31),new(1.48f,1.94f,1.48f),"edb46b",Basis.Identity);
            B(s*16.3f,15.2f,-31,.89f,.19f,.9f,Jet);
            B(s*16.3f,13.47f,-31,.89f,.19f,.9f,Jet);
            L(new(s*16.3f,13.32f,-31),new(s*16.3f,13.42f,-31),.61f,Brass);
            L(new(s*16.3f,15.31f,-31),new(s*16.3f,15.42f,-31),.61f,Brass);
            B(s*16.3f,13,-31,.17f,.94f,.16f,Vermilion);
            Standard(s*8.72f,12.1f,-30.27f,4.97f,s==1?"1e273f":"782e31");
            // Twin wings stop short of the actual courtyard entrances.
            for(int j=0;j<2;j++)
            {
                float mid=j==0?-21:-50;
                float length=j==0?10:26;
                B(13*s,2.38f,mid,1.1f,4.76f,length,Chalk,true);
                B(13*s,.52f,mid,1.24f,1.04f,length,Shale);
                B(13*s,4.47f,mid,1.28f,.19f,length,Beam);
                WallCap(s*13,4.85f,mid,length,true);
                for(int i=0;i<=length;i+=2)
                {
                    float location=mid+i-length*.5f;
                    B(s*13,4.5f,location,1.97f,.17f,.19f,Beam);
                    B(s*13,4.48f,location,2,.085f,.097f,"d89c58");
                    if(i!=0 && i!=length)continue;
                    B(s*13,2.79f,location,1.27f,3.41f,.21f,Beam);
                    B(s*13,4.23f,location,1.63f,.39f,.43f,Soot);
                    B(s*13,4.07f,location,1.44f,.105f,.48f,"c98649");
                    B(s*13,.55f,location,1.42f,1.1f,.42f,Shale);
                }
            }
            for(int i=0;i<4;i++) StoneLamp(11.15f*s,i==0?-18:-31-i*9);
            Sakura(s*16.3f,-15.2f,1.47f);
            // Retain the old eighteen crown rotations in the district seed.
            for(int i=0;i<18;i++) townRoll.NextSingle();
            if(s<0) AcademyCherry();
            for(int i=0;i<7;i++)
            {
                float u=s*(13.24f+i*.96f);
                Crown(u,.58f,-13.07f,2.16f,1.22f,1.87f,"528257");
                Crown(u,.86f,-12.52f,1.23f,.61f,.68f,i%3==0?"fde7d2":"d295bf");
            }
            Sakura(s*15.7f,-43.6f,1.14f);
            // A lower, wider crown on the west catches the raking light
            // without covering the center of the practice ring.
            Sakura(s*18.9f,17.53f,1.56f,height:s<0?.77f:1);
            StoneLamp(s*12,15);
            StoneLamp(s*13.4f,36);
        }
        B(0,12.32f,-31,27.52f,.73f,.85f,Vermilion,true);
        B(0,15.91f,-31,28.3f,1.1f,1.94f,Vermilion,true);
        GateCoping();
        // A braided rope and folded streamers silhouette against the sky.
        Vector3 Garland(float t)=>new(t,10.46f+.013f*t*t,-30.52f);
        for(int j=-11;j<11;j++)
        {
            L(Garland(j),Garland(j+1),.172f,"c48644");
            for(int strand=0;strand<4;strand++)
            {
                var a=Garland(j+strand*.25f);
                L(a+new Vector3(-.03f,.075f,.052f),a+new Vector3(.11f,-.069f,.068f),.109f,"edb770");
            }
            if(j%2!=0 || Math.Abs(j)>6)continue;
            var start=Garland(j);
            for(int i=0;i<3;i++)
            {
                var at=start+new Vector3(i%2==0?-.08f:.08f,-.19f-.29f*i,.03f);
                Piece(0,at,new(.23f,.47f,.043f),Chalk,new Basis(Vector3.Back,i%2==0?.44f:-.44f));
            }
        }
        for(int sx=-1;sx<=1;sx+=2)
        for(int sz=-1;sz<=1;sz+=2)
        {
            Lot(sx*39,sz*42,-sx);
            int tier=sz<0?(sx<0?3:5):2;
            Hall(0,-5,23,19,tier,true,true);
            WallRun(0,-17,41);
            if(sz<0)
            {
                // One small open forecourt per division, with stone lanterns
                // and unobstructed access from the east and west streets.
                Hall(23,-2,14,17,1,true,true);
                Hall(-23,-2,14,17,1,true,true);
                for(int s=-1;s<=1;s+=2) StoneLamp(s*7,9);
            }
            else
            {
                Hall(19,-1,12,16,1,false,true);
                Hall(-19,-1,12,16,1,false,true);
                Sakura(-12,12,1.16f);
                Sakura(12,12,1.26f);
            }
        }
        if(CourtTiledRoofArt.Enabled)FinishCourtRoofTiles();
        CourtRoofsSubmittedForQa(_instances);
    }

    private void OuterCourt(int style)
    {
        Hall(0,-10,25,14,style==0?1:2,false);
        WallRun(0,-20,40);
        for(int s=-1;s<=1;s+=2)
        {
            WallRun(s*15,19,12);
            StoneLamp(s*8,17);
            if(style==0)
            {
                // Raked gravel, stepping stones and dark basalt.
                B(s*11,.008f,7,16,.01f,16,"d8ccb1");
                for(int i=0;i<23;i++)B(s*11,.017f,i*.65f,15.97f,.008f,.069f,"c7b999");
                for(int i=0;i<5;i++)
                {
                    float x=s*(7+townRoll.NextSingle()*8), z=2+i*2.56f;
                    float h=.57f+townRoll.NextSingle()*1.69f;
                    Piece(3,new(lotX+x,h*.5f,lotZ+z),new(2.81f,h,2.65f),Shale,new Basis(Vector3.Up,i));
                    Collider(new(lotX+x,h*.5f,lotZ+z),new(1.4f,h,1.4f));
                }
                Sakura(s*16,12,1.13f);
            }
            else if(style==1)
            {
                // Training lanes flank the route to a wooden dojo.
                B(s*12,.01f,7,15,.013f,16,"dfbd89");
                for(int j=0;j<3;j++)
                {
                    float x=s*(7+5*j);
                    B(x,1,1,.33f,2,.33f,Beam,true);
                    L(new(x,1.92f,.84f),new(x,1.92f,1.16f),2.38f,Wood);
                    for(int i=0;i<5;i++)
                        L(new(x,1.92f,1.16f+i*.03f),new(x,1.92f,1.19f+i*.03f),2.14f-.44f*i,
                            i==4?Vermilion:i%2==0?Chalk:Jet);
                    B(x,.023f,12,3.55f,.01f,.15f,Chalk);
                }
            }
            else
            {
                for(int i=0;i<3;i++)
                {
                    float z=2.5f+i*5;
                    B(s*6,2.81f,z,.39f,5.62f,.39f,Vermilion,true);
                    B(s*6,.59f,z,.47f,1.18f,.47f,Jet);
                    LitPanel(s*5.18f,4.36f,z,.64f,.86f,.64f,"ff965d");
                    if(s==1)
                    {
                        B(0,5.14f,z,13.4f,.38f,.48f,Vermilion);
                        B(0,5.7f,z,14.6f,.29f,.87f,Shale);
                    }
                }
                Sakura(s*11,4,1.53f);
                Sakura(s*17,11,1.41f);
            }
        }
    }

    private void Ward(int division,int hand)
    {
        // Leave a border around each compound for streets and the outer wall.
        int tiers=division switch {1=>6,4 or 8 or 13=>4,_=>2};
        Hall(0,-6,25,19,tiers,true);
        WallRun(0,-20,42);
        WallRun(-14,16,13);
        WallRun(14,16,13);
        for(int s=-1;s<=1;s+=2)
        {
            float x=6.76f*s;
            B(x,3.4f,16,.45f,6.8f,.45f,Beam,true);
            B(x,1.09f,16,.54f,2.18f,.54f,Shale);
            B(x,6.01f,16,1.69f,.43f,1.35f,Vermilion);
            StoneLamp(x,11);
            if(s==hand) Sakura(15*s,9,1.19f);
            else
            {
                B(s*15,.34f,8,7,.68f,6,"83715f",true);
                B(s*15,2.14f,8,.61f,3.7f,.61f,Beam);
                B(s*15,2.81f,8,2.74f,.25f,.24f,Beam);
                L(new(s*15,2.24f,8),new(s*15,3.34f,8),.92f,"cc9451");
            }
        }
        B(0,6.44f,16,17,.42f,.73f,Beam,true);
        B(0,6.85f,16,18,.58f,2.49f,Shale);
        B(0,7.27f,16,17,.34f,1.2f,Jet);
        Standard(-5.06f,6.26f,16.46f,3.5f,(division%3) switch {0=>"82323a",1=>"2e5976",_=>"387256"});
        // The number is legible from the street, with no UI floating above it.
        _solid.AddChild(new Label3D {
            Text=division.ToString("00"), FontSize=72, PixelSize=.011f, OutlineSize=0,
            Modulate=new Color(Chalk), VisibilityRangeEnd=65, DoubleSided=false,
            Transform=new(_district,_district*new Vector3(lotX-5.06f,3.84f,lotZ+16.58f))
        });
    }

    private void WallRun(float x,float z,float w)
    {
        B(x,2.13f,z,w,4.26f,1.16f,Chalk,true);
        B(x,.46f,z,w,.92f,1.34f,Shale);
        B(x,4.13f,z,w,.16f,1.27f,Beam);
        WallCap(x,4.4f,z,w,false);
        for(int i=0;i<w;i+=5) B(x-w*.5f+i,2.13f,z,.21f,4.27f,1.29f,Mortar);
    }

    private void Crest(float x,float y,float z,float radius,string color)
    {
        // Five round plum petals around a separate central disc. Keep the
        // negative space between petals open even on the small pennants.
        for(int i=0;i<5;i++)
        {
            float angle=i*Mathf.Tau/5;
            float u=x+Mathf.Sin(angle)*radius*.64f;
            float v=y+Mathf.Cos(angle)*radius*.64f;
            L(new(u,v,z-.035f),new(u,v,z+.035f),radius*.69f,color);
        }
        L(new(x,y,z-.044f),new(x,y,z+.044f),radius*.43f,color);
    }

    private void StoneLamp(float x,float z)
    {
        B(x,.14f,z,1.01f,.28f,1.01f,Shale);
        B(x,.32f,z,.81f,.12f,.81f,Jet);
        B(x,1.14f,z,.5f,2.28f,.5f,"54312b",true);
        B(x,.42f,z,.54f,.11f,.54f,"ca9148");
        B(x,1.69f,z,.69f,.18f,.69f,Beam);
        B(x,1.85f,z,1.05f,.23f,1.05f,Jet);
        B(x,1.99f,z,.9f,.061f,.9f,"ae783d");
        LitPanel(x,2.34f,z,.77f,.84f,.77f,"ffce76");
        for(int s=-1;s<=1;s+=2)
        {
            B(x+s*.38f,2.34f,z-.38f,.088f,.86f,.088f,Soot);
            B(x+s*.38f,2.34f,z+.38f,.088f,.86f,.088f,Soot);
        }
        B(x,2.71f,z,.94f,.084f,.94f,"ae783d");
        B(x,2.81f,z,1.41f,.12f,1.41f,Shale);
        Piece(3,new(lotX+x,2.99f,lotZ+z),new(1.95f,.32f,1.95f),Jet,new Basis(Vector3.Up,Mathf.Pi/4));
        L(new(x,3.13f,z),new(x,3.21f,z),.32f,Soot);
        L(new(x,3.19f,z),new(x,3.38f,z),.18f,Brass);
    }

    private void Sakura(float x,float z,float scale,float height=1)
        => PlantTree(x,z,true,scale,ornamental:true,height:height);
}
