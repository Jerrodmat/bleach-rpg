using Godot;

namespace Adventure;

public partial class WorldArt
{
    // Three neighboring cells compose one continuous palace. Each wing has
    // an open side gate at x=±128. The east-west crossing passes behind the
    // facade at z=-128, giving players an unobstructed route through it.
    private void NochesBlock(int column)
    {
        if(column!=0)
        {
            NochesWing(column);
            return;
        }
        bool entrance=NochesEntranceArt.Enabled;
        NochesGate(0,-112,22,entrance);
        for(int s=-1;s<=1;s+=2)
        {
            NochesWall(s*37,-112,54,23);
            NochesTower(24*s,-111,8.3f,43,entrance);
            NochesTower(56*s,-109,6.9f,32,entrance);
            NochesTower(40*s,-167,12.6f,74);
            NochesTower(56*s,-148,6,44);
            NochesWall(s*37,-188,54,26);
            // Guard colonnade and fragments peeling away from the plaster.
            for(int i=0;i<5;i++)
            {
                float x=(33+4*i)*s;
                Box(x,7,-109,1.5f,14,2.3f,HmIce,true);
                Box(x,10.1f,-107.75f,.37f,5.3f,.24f,HmVoid);
                Box(x,13.8f,-108,2.5f,.67f,2.7f,HmIvory);
                Box(x,1.54f,-108,2.35f,3.08f,2.6f,HmIvory,true);
            }
            Box(41*s,14.72f,-108,19.2f,1.22f,2.8f,HmIvory,true);
            Box(41*s,15.51f,-108,19.38f,.36f,2.94f,HmDusk);
        }
        NochesGate(0,-188,24);
        PaleCourt();
        if(entrance)NochesEntranceArt.Build(_solid,HuecoBoneArt?HuecoBoneStone():new StandardMaterial3D{
            VertexColorUseAsAlbedo=true,Roughness=.89f},HmIvory,HmIce,HmDusk,HmVoid,HmLight);
    }

    private void NochesWing(int s)
    {
        NochesGate(128*s,-112,21);
        for(int wing=-1; wing<=1; wing+=2)
        {
            int x=128+wing*37;
            NochesWall(s*x,-112,54,23);
            NochesWall(s*x,-188,54,18);
            NochesTower((128+wing*22)*s,-111,7.4f,wing<0 ? 40 : 33);
            NochesTower((128+wing*49)*s,-176,9.8f,wing<0 ? 63 : 45);
            // Offset returns with openings at either end. High parapets
            // interlock around lower courtyards and shaded hallways.
            float outer=(128+wing*56)*s;
            Box(outer,9,-160,4,18,44,HmIvory,true);
            Box(outer,16,-160,4.26f,.89f,44.1f,HmVoid);
            Box((128+wing*41)*s,6,-141,29,12,3,HmIce,true);
            Box((128+wing*41)*s,11.77f,-141,29.4f,.62f,3.4f,HmIvory);
            Box((128+wing*19)*s,7,-157,3,14,37,HmIvory,true);
            Box((128+wing*19)*s,12.8f,-157,3.23f,.64f,37.6f,HmDusk);
            Box((128+wing*27)*s,5,-163,16,10,2,HmIvory,true);
            Box((128+wing*34)*s,3.5f,-174,18,7,2,HmIce,true);
            for(int j=0; j<4; j++)
            {
                float px=(128+wing*(25+j*7))*s;
                Box(px,4.6f,-146,1.4f,9.2f,1.4f,HmIvory,true);
                Box(px,7.9f,-146,1.58f,.53f,1.58f,HmDusk);
            }
            Box((128+wing*35.5f)*s,9.68f,-146,24,1.08f,3,HmIvory,true);
        }
        NochesTower(77*s,-108,10.5f,53);
        NochesTower(179*s,-110,9.3f,42);
    }

    partial void TerraceSubmittedForQa(List<(Transform3D Pose,Color Tint)>[] groups);

    private void NochesTerrace()
    {
        // On the far side of the court the stairways rise from the sand
        // to twin overlooks. Both are reachable without using an air step.
        const float pitchRun=18, rise=8;
        float angle=-Mathf.Atan2(rise,pitchRun);
        var slope=new Basis(Vector3.Right,angle);
        bool sculpt=NochesTerraceArt.Enabled;
        for(int s=-1;s<=1;s+=2)
        {
            float x=s*26;
            if(sculpt)Collider(new(s*33,4,-208),new(40,8,16));
            else
            {
                Box(s*33,4,-208,40,8,16,HmIvory,true);
                Box(s*33,6.7f,-208,40.2f,.52f,16.2f,HmVoid);
                Box(s*33,7.95f,-208,40.3f,.12f,16.26f,HmIce);
            }
            _solid.AddChild(new CollisionShape3D {
                Shape=new BoxShape3D{Size=new(9,.26f,Mathf.Sqrt(pitchRun*pitchRun+rise*rise))},
                Transform=new(slope,new Vector3(x,4,-225)-slope.Y*.13f)});
            if(!sculpt)for(int i=0;i<36;i++)
            {
                float h=rise*(i+.5f)/36;
                Box(x,h*.5f,-233.75f+.5f*i,9,h,.5f,i%6==0?HmIce:HmIvory);
            }
            for(int j=0;j<4;j++)
            {
                float px=(17+j*10)*s;
                float height=j*2+8;
                if(sculpt)Collider(new(px,8+height*.5f,-202),new(1.3f,height,2));
                else Box(px,8+height*.5f,-202,1.3f,height,2,HmIvory,true);
                GlowBox(px,7.5f+height,-202,1.36f,.44f,2.09f,HmLight);
            }
            NochesTower(54*s,-229,6,23);
        }
        if(sculpt)NochesTerraceArt.Mount(_solid,HuecoBoneArt?HuecoBoneStone():new StandardMaterial3D{
            VertexColorUseAsAlbedo=true,Roughness=.89f},HmIvory,HmIce,HmDusk,HmVoid);
        TerraceSubmittedForQa(_instances);
    }

    private void NochesWall(float x,float z,float width,float h)
    {
        Box(x,h*.5f,z,width,h,5,HmIvory,true);
        Box(x,h-.95f,z,width,1.15f,5.11f,HmDusk);
        Box(x,h-.27f,z,width,.64f,5.85f,HmIvory);
        Box(x,1.2f,z,width,2.4f,5.3f,HmIce);
        for(int i=-4;i<=4;i++)
        {
            float p=x+i*5.5f;
            float length=i%2==0 ? 5 : 3;
            Box(p,h-1.54f-length*.5f,z,.57f,length,5.1f,HmVoid);
            Box(p,h-1.54f-length,z,.18f,2,5.12f,HmDusk);
            Box(p+1,h*.47f,z,.081f,h*.74f,5.03f,"bdcde4");
        }
    }

    private void NochesGate(float x,float z,float h,bool entrance=false)
    {
        if(entrance)
        {
            // Exact previous solid lintel and the two jambs in the same
            // authored order. The sculpted facade owns no collision.
            Collider(new(x,h-1.62f,z),new(20,3.26f,5));
            for(int s=-1;s<=1;s+=2)Collider(new(x+s*10.96f,7.4f,z),new(1.8f,14.8f,7.3f));
            return;
        }
        Box(x,h-1.62f,z,20,3.26f,5,HmIvory,true);
        Box(x,h-.92f,z,20,1.15f,5.11f,HmDusk);
        Box(x,h-.27f,z,20,.64f,5.85f,HmIvory);
        for(int s=-1;s<=1;s+=2)
        {
            Box(x+s*10.96f,7.4f,z,1.8f,14.8f,7.3f,HmDusk,true);
            Box(x+s*11.69f,7.4f,z,1.63f,14.8f,7.55f,HmIvory);
            GlowBox(x+s*10.43f,7.4f,z,.19f,14.8f,7.37f,HmLight);
            for(int j=0;j<8;j++)
            {
                float a=j/8f, depth=6.5f*(1-Mathf.Sqrt(1-(1-a)*(1-a)));
                float p=x+s*(9.375f-1.25f*j);
                Box(p,h-3.2f-depth*.5f,z,1.25f,depth+.1f,5.06f,HmIvory);
                Box(p,h-3.25f-depth,z,1.25f,.67f,5.36f,HmVoid);
                GlowBox(p,h-3.7f-depth,z,1.25f,.21f,5.61f,HmLight);
            }
        }
        Piece(0,new(x,h-2.53f,z),new(3.54f,3.54f,6.3f),HmVoid,new Basis(Vector3.Back,Mathf.Pi/4));
        Piece(7,new(x,h-2.53f,z),new(1.49f,1.49f,6.38f),HmLight,new Basis(Vector3.Back,Mathf.Pi/4));
    }

    private void NochesTower(float x,float z,float radius,float h,bool entrance=false)
    {
        void Solid()=>_solid.AddChild(new CollisionShape3D{
            Shape=new CylinderShape3D{Radius=radius*.951f,Height=h+.55f},
            Position=new(x,(h+.55f)*.5f,z)});
        if(entrance){Solid();return;}
        // Broad faceted drum, dark recessed crown and an eccentric needle.
        void Drum(float y,float length,float r,string tone) =>
            Line(new(x,y,z),new(x,y+length,z),r*2,tone);
        // The two entrance drums are the clearest pale silhouettes. Lower
        // the value of the outer wings and distant court towers instead of
        // repeating identical luminous white cylinders to the horizon.
        string plaster=HuecoBoneArt && z<-145?"c4c1be":
            HuecoBoneArt && Math.Abs(x)>65?"d4d1cf":HmIvory;
        Drum(0,h*.81f,radius,plaster);
        Drum(h*.81f,h*.085f,radius*.91f,HmVoid);
        Drum(h*.895f,h*.105f,radius*1.025f,plaster);
        Drum(h*.04f,1.8f,radius*1.028f,HmIce);
        Drum(h*.79f,.63f,radius*1.053f,HmIce);
        Drum(h-.67f,.79f,radius*1.04f,HmDusk);
        Drum(h,.38f,radius*1.049f,plaster);
        Drum(h+.38f,.21f,radius*.8f,HmVoid);
        Solid();
        for(int i=0;i<10;i++)
        {
            float a=i*Mathf.Tau/10;
            var p=new Vector3(x+Mathf.Sin(a)*radius*.928f,0,z+Mathf.Cos(a)*radius*.928f);
            var spin=new Basis(Vector3.Up,a);
            Piece(0,p+Vector3.Up*h*.79f,new(.73f,h*.24f,1.14f),HmIce,spin);
            Piece(0,p+Vector3.Up*h*.65f,new(.24f,h*.16f,1.02f),HmVoid,spin);
        }
        float sign=Math.Sign(x);
        Box(x+radius*.58f*sign,h*1.031f,z,1.9f,h*.41f,2.62f,HmIvory);
        Box(x+radius*.58f*sign,h*1.184f,z,2,.94f,2.72f,HmVoid);
        Box(x+radius*.31f*sign,h*1.02f,z,.93f,h*.21f,1.82f,HmIce);
        Box(x,h*.58f,z+radius*.968f,radius*.45f,h*.43f,radius*.17f,HmVoid);
        GlowBox(x,h*.58f,z+radius*1.061f,.28f,h*.33f,.12f,HmLight);
    }
}
