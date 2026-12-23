using Godot;

namespace Adventure;

public partial class WorldArt
{
    // One 50 m lot each. The adjoining sidewalk and through roads remain
    // open, and scenery, lights and physics all leave with the district.
    private bool SignaturePlace(Vector2I key, int sx, int sz)
    {
        switch (key.X, key.Y, sx, sz)
        {
            case (3, 0, -1, -1):
                Lot(348,-36);
                FreightYard();
                break;
            case (-1, 1, 1, -1):
                Lot(-92,92);
                IrisGarden();
                break;
            case (1, -1, -1, -1):
                Lot(92,-164);
                HillTransmitter();
                break;
            case (-1, 0, -1, 1):
                Lot(-164,36,2);
                HillsideShrine();
                break;
            case (0, -1, -1, 1):
                Lot(-36,-92);
                LanternMarket();
                break;
            case (1, 0, 1, -1):
                Lot(164,-36);
                BallPark();
                break;
            default: return false;
        }
        Lot(0,0);
        return true;
    }

    private void PlaceLight(float x, float y, float z)
    {
        _solid.AddChild(new OmniLight3D {
            Position = _district*new Vector3(lotX+x,y,lotZ+z),
            LightColor = new Color("ffad59"), LightEnergy = 2.15f, OmniRange = 9,
            DistanceFadeEnabled = true, DistanceFadeBegin = 30, DistanceFadeLength = 14
        });
    }

    // Transform a local pitched box into a matching world-space collider.
    private void PlaceSlope(Vector3 center, Vector3 size, float angle)
    {
        _solid.AddChild(new CollisionShape3D {
            Shape = new BoxShape3D {Size = size},
            Transform = new(_district*new Basis(Vector3.Right,angle),
                _district*(new Vector3(lotX,0,lotZ)+center))
        });
    }

    private void HillsideShrine()
    {
        const string rock="777577", marble="c6bcae", moss="687c4a";
        B(0,.009f,0,50,.014f,50,moss);
        B(0,.022f,23,12,.01f,4,"c5bda8");
        B(0,4,-11.5f,42,8,25,rock,true);
        B(0,7.91f,-11.5f,42.3f,.19f,25,"d6c8a7");
        B(0,8.016f,-4,9,.02f,10,marble);

        // Forty stone treads over a single slope. The upper edge meets the
        // courtyard at world z=35, exactly 8 m above the road.
        float pitch = Mathf.Atan2(8,20);
        var slope = new Basis(Vector3.Right,pitch);
        PlaceSlope(new Vector3(0,4,11)-slope.Y*.16f,new(8,.32f,Mathf.Sqrt(464)),pitch);
        for(int i=0; i<40; i++)
            B(0,.2f*i-.01f,20.75f-i*.5f,8,.22f,.51f,i%4==0?"b3aaa3":marble);
        for(int s=-1; s<=1; s+=2)
        {
            for(int i=0; i<5; i++)
            {
                float z=19-i*4, y=.84f+i*1.6f;
                B(12.5f*s,y/2,z,17,y,4,rock,true);
                B(12.5f*s,y-.05f,z,17,.12f,4.03f,moss);
                for(int j=0; j<5; j++)
                    Crown(s*(5.8f+j*3.2f),y+.17f,z,3.9f,1+townRoll.NextSingle(),3.5f,Tone("578047","8aab49","457149"));
                StoneLantern(s*4.55f,y,z);
            }
            for(int i=0; i<5; i++)
            {
                float x=22.6f*s, z=20-10*i;
                L(new(x,0,z),new(x,11,z),.85f,Wood);
                Collider(new(lotX+x,5.5f,lotZ+z),new(.85f,11,.85f));
                for(int j=0; j<4; j++)
                    Crown(x,8+j*2,z,5.4f-j,5,6-j,j%2==0?"244c46":"37644d");
            }
            for(int i=0; i<8; i++)
            {
                B(s*21, .5f+i,-11.5f,.21f,.94f,24.98f,i%3==0?"797579":"8e8d88");
                B(s*12.5f,.5f+i,1,17,.94f,.12f,"888788");
            }
            B(13*s,8.61f,.68f,15,.27f,.34f,Red);
            B(13*s,9.12f,.68f,15,.16f,.34f,Wood);
            for(int i=0; i<=10; i++) B((5.5f+i*1.5f)*s,8.56f,.68f,.13f,1.12f,.19f,Red);
            StoneLantern(s*5.5f,8,-5.9f);
            // A broad flowering tree over each side of the courtyard.
            float tx=15*s;
            B(tx,10.65f,-13,.96f,5.3f,.96f,Wood,true);
            for(int j=0; j<8; j++)
            {
                float a=j*2.4f, x=tx+Mathf.Cos(a)*3.4f, z=-13+Mathf.Sin(a)*3.4f;
                float h=13.7f+townRoll.NextSingle()*2;
                L(new(tx,11.4f,-13),new(x,h,z),.38f,Wood);
                Crown(x,h,z,5.4f,3.8f,5.2f,"ba687e");
                Crown(x,h+1,z,5.45f,3.5f,5.3f,Tone("f1a5ac","ffc5c6","ffd5d9"));
            }
        }
        ShrineGate(0,23,1.15f);
        ShrineGate(8,.35f,.81f);
        PrayerHall();
    }

    private void StoneLantern(float x,float y,float z)
    {
        B(x,y+.16f,z,1,.32f,1,"535663");
        B(x,y+.76f,z,.45f,1.2f,.45f,"868485");
        B(x,y+1.3f,z,1,.19f,1,"656674");
        GlowBox(lotX+x,y+1.68f,lotZ+z,.68f,.68f,.68f,"ffd789");
        B(x,y+2.06f,z,1.28f,.18f,1.28f,Tile);
        B(x,y+2.23f,z,.88f,.19f,.88f,Rail);
        L(new(x,y+2.28f,z),new(x,y+2.49f,z),.28f,Gold);
        Collider(new(lotX+x,y+1.1f,lotZ+z),new(.79f,2.2f,.79f));
    }

    // QA-only comparison of the exact source batch around each torii.
    partial void ShrineGateSubmittedForQa(float y, float z, float k, List<(Transform3D Pose,Color Tint)>[] groups);

    private void ShrineGate(float y,float z,float k)
    {
        if(WestShrineToriiArt.Enabled)
        {
            // Identical old post and crossbeam shape positions, sizes and
            // submission order. Only rendering changes; preserve plaques.
            for(int s=-1;s<=1;s+=2)
                Collider(new(lotX+3.5f*s*k,y+3.2f*k,lotZ+z),new(.76f*k,6.4f*k,.76f*k));
            Collider(new(lotX,y+6.41f*k,lotZ+z),new(6.25f*k,.48f*k,.85f*k));
            Collider(new(lotX,y+5.2f*k,lotZ+z),new(9.4f*k,.34f*k,.45f*k));
            B(0,y+5.79f*k,z,1.1f*k,1.39f*k,.76f*k,Gold);
            B(0,y+5.79f*k,z,.9f*k,1.22f*k,.8f*k,Ink);
            WestShrineToriiArt.Mount(_solid,new Transform3D(_district*Basis.FromScale(Vector3.One*k),
                _district*new Vector3(lotX,y,lotZ+z)),y>0);
            ShrineGateSubmittedForQa(y,z,k,_instances);
            return;
        }
        for(int s=-1; s<=1; s+=2)
        {
            float x=3.5f*s*k;
            L(new(x,y,z),new(x,y+6.4f*k,z),.76f*k,Red);
            L(new(x,y,z),new(x,y+1.24f*k,z),.84f*k,Ink);
            L(new(x,y+1.16f*k,z),new(x,y+1.29f*k,z),.87f*k,Gold);
            Collider(new(lotX+x,y+3.2f*k,lotZ+z),new(.76f*k,6.4f*k,.76f*k));
            for(int i=0; i<5; i++)
            {
                float a=(3.3f+i*.52f)*k*s, h=y+(6.41f+.023f*i*i)*k;
                B(a,h,z,.56f*k,.48f*k,.85f*k,Red);
                B(a,h+.32f*k,z,.56f*k,.23f*k,1.07f*k,Ink);
            }
        }
        B(0,y+6.41f*k,z,6.25f*k,.48f*k,.85f*k,Red,true);
        B(0,y+6.73f*k,z,6.25f*k,.23f*k,1.07f*k,Ink);
        B(0,y+5.2f*k,z,9.4f*k,.34f*k,.45f*k,Red,true);
        B(0,y+5.79f*k,z,1.1f*k,1.39f*k,.76f*k,Gold);
        B(0,y+5.79f*k,z,.9f*k,1.22f*k,.8f*k,Ink);
        for(int i=-3; i<=3; i++)
        {
            float h=y+(4.52f+i*i*.039f)*k;
            if(i<3) L(new(i*k,h,z),new((i+1)*k,y+(4.52f+(i+1)*(i+1)*.039f)*k,z),.12f*k,"dfb56d");
            if(i%2==0) continue;
            B(i*k,h-.22f*k,z,.22f*k,.46f*k,.04f,Plaster);
            B((i-.12f)*k,h-.56f*k,z,.22f*k,.29f*k,.04f,Plaster);
        }
        ShrineGateSubmittedForQa(y,z,k,_instances);
    }

    private void PrayerHall()
    {
        B(0,8.49f,-14,15.5f,.98f,11,"804a34",true);
        B(0,11.67f,-14.4f,13.4f,5.38f,9.2f,Wood,true);
        bool sculpt=WestShrineHallArt.Enabled;
        if(!sculpt)
        {
            B(0,11.64f,-14.4f,13.54f,4.58f,9.34f,Plaster);
            B(0,11.1f,-9.63f,12.64f,3.99f,.24f,"8c3932");
            for(int i=-20; i<=20; i++)
                B(i*.302f,11.14f,-9.46f,.1f,3.69f,.13f,Wood);
            for(int i=-3; i<=3; i++)
            {
                B(i*2.1f,11.47f,-9.24f,.34f,5.17f,.36f,Red);
                B(i*2.1f,12.86f,-9.02f,1.97f,1.09f,.14f,"50355e");
                L(new(i*2.1f,12.87f,-8.93f),new(i*2.1f,12.87f,-8.86f),.48f,Gold);
            }
        }
        for(int s=-1; s<=1; s+=2)
        {
            float angle=s*Mathf.Atan2(3,7);
            if(!sculpt)B(0,15.5f,-14+s*3.5f,17,.55f,Mathf.Sqrt(58),Tile,false,angle);
            PlaceSlope(new(0,15.5f,-14+s*3.5f),new(17,.55f,Mathf.Sqrt(58)),angle);
            if(!sculpt)
            {
                for(int i=-17; i<=17; i++)
                    L(new(i*.48f,17.28f,-14),new(i*.48f,14.28f,-14+s*7),.16f,"495470");
                B(0,13.81f,-14+s*7,17.28f,.36f,.42f,Red);
                B(0,14.17f,-14+s*7,17.66f,.4f,.44f,Ink);
            }
            B(s*6.56f,11.31f,-8.44f,.47f,5.02f,.47f,Red,true);
        }
        if(!sculpt)B(0,17.47f,-14,17.64f,.55f,.68f,Ink);
        else WestShrineHallArt.Mount(_solid,new Transform3D(_district,_district*new Vector3(lotX,0,lotZ)));
        // Bell rope above the offering grate, approached from the courtyard.
        L(new(0,12.85f,-7.6f),new(0,13.85f,-7.6f),.91f,"bb8248");
        L(new(0,9.53f,-7.6f),new(0,12.93f,-7.6f),.18f,"edd7b1");
        for(int i=0; i<12; i++)
            L(new(0,9.68f+i*.26f,-7.6f),new(0,9.8f+i*.26f,-7.6f),.21f,Red);
        B(0,8.54f,-7,3.12f,1.08f,1.47f,"934933",true);
        B(0,9.1f,-7,3.22f,.1f,1.59f,Ink);
        for(int i=-7; i<=7; i++) B(i*.2f,9.18f,-7,.12f,.08f,1.56f,"cf965c");
        PlaceLight(0,11,-6.3f);
    }
}
