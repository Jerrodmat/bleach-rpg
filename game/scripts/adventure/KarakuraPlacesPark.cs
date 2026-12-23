using Godot;

namespace Adventure;

public partial class WorldArt
{
    private void BallPark()
    {
        const string chalk="fff7eb", dirt="ce9b67", steel="376568";
        B(0,.01f,0,50,.016f,50,"7caa58");
        for(int i=-5; i<=5; i++) B(i*4,.023f,-4,4,.01f,35,i%2==0?"78a458":"91b85b");
        B(0,.035f,18.5f,50,.014f,10,"cab48e");
        // The infield and bases face directly down the north-south centerline.
        void Diamond(float x,float z,float w,float y,string color) =>
            Piece(0,new(lotX+x,y,lotZ+z),new(w,.01f,w),color,new Basis(Vector3.Up,Mathf.Pi/4));
        Diamond(0,3,22,.05f,dirt);
        Diamond(0,3,14,.062f,"82ad53");
        Diamond(0,-10,.89f,.083f,chalk);
        B(0,.083f,16,.82f,.02f,.6f,chalk);
        L(new(0,.067f,3),new(0,.077f,3),4.7f,dirt);
        B(0,.088f,3,.84f,.016f,.15f,chalk);
        B(0,1.35f,-22,46,2.7f,.28f,steel,true);
        B(0,2.67f,-22,46,.12f,.39f,Gold);
        for(int s=-1; s<=1; s+=2)
        {
            Diamond(13*s,3,.89f,.083f,chalk);
            L(new(0,.074f,16),new(22*s,.074f,-6),.12f,chalk);
            for(int j=0; j<2; j++)
                B((.65f+j*1.08f)*s,.076f,16,.09f,.01f,2.7f,chalk);
            for(int j=-1; j<=1; j+=2)
                B(1.19f*s,.076f,16+1.35f*j,1.17f,.01f,.09f,chalk);
            L(new(22*s,0,-6),new(22*s,10,-6),.21f,Gold);
            Tree(20*s,19,true,1.22f);
            Tree(20*s,-18,false,1.1f);
            Bench(13*s,-17);
            B(22.5f*s,1,-3.5f,.26f,2,37,steel,true);
            // Covered benches and tall paired arrays above the outfield.
            B(20*s,.4f,6,1.41f,.8f,8,Wood,true);
            B(20*s,3.5f,6,4.56f,.34f,9.5f,"305270",true);
            for(int j=-1; j<=1; j+=2)
                B(21*s,1.7f,6+4*j,.22f,3.4f,.22f,steel,true);
            L(new(16*s,0,-21),new(16*s,16,-21),.36f,Rail);
            Collider(new(lotX+16*s,8,lotZ-21),new(.36f,16,.36f));
            B(16*s,15,-21,5.88f,2.42f,.46f,Rail);
            for(int i=-3; i<=3; i++)
            for(int j=-1; j<=1; j++)
                GlowBox(lotX+16*s+i*.8f,15+j*.75f,lotZ-20.72f,.63f,.57f,.12f,"fff5da");
        }
        B(0,5,-22,12,4.8f,.51f,"1d453d",true);
        if(!RiversidePitchArt.Enabled)B(0,7.47f,-22,12.6f,.22f,.77f,Tile);
        for(int i=-4; i<=4; i++)
        {
            if(!RiversidePitchArt.Enabled)B(i*1.12f,5.3f,-21.68f,.039f,3.48f,.06f,Sash);
            if(i==4) continue;
            for(int j=0; j<2; j++)
            {
                string oldTone=Tone(Gold,Sash,steel); // preserve the original seeded sequence
                if(!RiversidePitchArt.Enabled)B(i*1.12f+.56f,4.5f+j*1.2f,-21.65f,.28f,.47f,.05f,oldTone);
            }
        }
        if(!RiversidePitchArt.Enabled)
            for(int j=0; j<4; j++) B(0,3.9f+j*1.2f,-21.69f,11.7f,.045f,.055f,Sash);
        else RiversidePitchArt.MountBoard(_solid,new Transform3D(_district,_district*new Vector3(lotX,0,lotZ)));
    }
}
