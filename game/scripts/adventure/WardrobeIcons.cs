using Godot;
namespace Adventure;

// Draw at the control's native scale, with the same dyes as the equipped mesh.
internal static class WardrobeIcons
{
    static readonly Color Ink=new("0c1221"), Paper=new("fff1d7"), Gold=new("efb865"), Steel=new("9bafc6");

    public static void Paint(Control tile, Look look, int form, int index, bool garment)
    {
        Vector2 center=tile.Size/2;
        float unit=(tile.Size.Y-6)/48;
        Color dye=look.TrimColor.Lerp(Paper,.23f), glow=look.AuraColor.Lerp(Colors.White,.28f);
        Vector2 P(float x,float y)=>center+unit*new Vector2(x,y);
        void Fill(Color c, params float[] xy){
            var points=new Vector2[xy.Length/2];
            for(int i=0;i<points.Length;i++)points[i]=P(xy[i*2],xy[i*2+1]);
            tile.DrawColoredPolygon(points,c);
            for(int i=0;i<points.Length;i++)tile.DrawLine(points[i],points[(i+1)%points.Length],c,.7f,true);
        }
        void Line(Color c,float w,float x,float y,float u,float v)=>tile.DrawLine(P(x,y),P(u,v),c,w*unit,true);
        void Ring(Color c,float x,float y,float r,float w)=>tile.DrawCircle(P(x,y),unit*r,c,false,unit*w,true);
        void Gem(float x,float y,float w,float h,Color c){
            Fill(c,x,y-h,x+w,y,x,y+h,x-w,y);
            Fill(Paper,x,y-h,x,y,x-w,y);
            Fill(c.Darkened(.38f),x+w,y,x,y+h,x,y);
        }
        if(garment){
            Color baseTone=index switch{4 or 5=>Paper,_=>look.ClothColor.Lerp(Steel,.36f)};
            bool robe=index is 1 or 4 or 5 or 7 or Look.Academy;
            float hem=index switch{6=>9,0 or 3 or 9=>14,_=>21};
            foreach(int s in new[]{-1,1}){
                float cuff=(robe?14:6);
                Fill(s<0?baseTone:baseTone.Darkened(.27f),0,-12,s*6,-17,s*17,-12,s*22,cuff-2,s*13,cuff,s*10,0,s*13,hem,0,hem-3);
                Line(Steel,1,s*6,-17,s*17,-12);
                Line(Steel,1,s*17,-12,s*22,cuff-2);
                Line(Steel,1,s*10,0,s*13,hem);
                Line(Steel,1,s*13,hem,0,hem-3);
                Line(Ink,1,s*11,-6,s*10,0);
                Line(dye,2,s*14,cuff-2,s*21,cuff-4);
                if(index is 3 or 9){
                    Fill(s<0?Paper:Steel,s*8,-12,s*22,-16,s*18,-6,s*11,-5);
                    for(int j=0;j<(index==9?3:1);j++)Line(Paper,2,s*10,j*5-5,s*2,j*5);
                }else if(robe){
                    Line(index is 4 or 5?Ink:dye,3,s*6,-16,0,-3);
                    if(index==1)Fill(dye,s*11,4,s*20,22,s*13,17);
                    if(index==4)Line(new Color("54b8ae"),4,s*6,-16,s*2,0);
                    if(index==5)Line(Steel,4,s*6,-16,s*4,14);
                    Line(Ink,1,s*6,6,s*9,hem-2);
                }else{
                    Line(dye,2,s*4,-15,s*4,hem-3);
                    if(index==2)Line(Gold,4,s*9,-14,s*17,-11);
                    if(index==8){
                        Line(Gold,3,s*10,-14,s*17,-11);
                        for(int k=0;k<3;k++)Gem(s*8,k*5-9,1,1.5f,Gold);
                    }
                }
            }
            Fill(Ink,-6,-17,6,-17,0,-4);
            if(index==6)Fill(dye,-10,-18,9,-17,7,-10,-8,-8);
            if(index==7)Line(Paper,2,0,-4,-6,3);
            Line(index==7?Paper:dye,3,-11,4,11,4);
            Gem(0,4,3,3,Gold);
            return;
        }
        switch(form){
            case 0:
                if(look.Outfit==Look.School && index==3){
                    Ring(Steel,0,0,15,2);
                    Line(Steel,2,-10,-10,10,10);
                    break;
                }
                if(index==0){
                    for(int j=0;j<8;j++){
                        Vector2 p=Vector2.Up.Rotated(j*Mathf.Pi/4)*18;
                        Line(Gold,3,p.X*.4f,p.Y*.4f,p.X,p.Y);
                    }
                    Ring(Paper,0,0,10,2);
                    Gem(0,0,6,8,glow);
                }else if(index==2){
                    tile.DrawArc(center,16*unit,Mathf.Pi,Mathf.Tau,32,Steel,3*unit,true);
                    foreach(int s in new[]{-1,1}){
                        Line(Ink,10,s*15,-3,s*15,13);
                        Ring(glow,s*15,5,5,2);
                    }
                }else{
                    foreach(int s in new[]{-1,1})
                        for(int k=1;k<=6;k++)Ring(Gold,s*k*3,1-k*k*.45f,2,1.4f);
                    if(index==3)Ring(Gold,0,8,11,2);
                    Gem(0,8,5,9,glow);
                }
                break;
            case 1:
                Fill(Steel,-9,6,12,-15,21,-19,16,-10,-6,10);
                Line(Paper,2,-6,10,18,-14);
                Line(dye,5,-18,19,-7,8);
                for(int i=0;i<3;i++)Line(Ink,1.5f,-18+i*3,16-i*3,-15+i*3,19-i*3);
                Line(Gold,3,-16,0,1,17);
                if(index==1)Ring(Gold,-7,8,7,2);
                if(index==2)Fill(dye,-16,0,-19,-9,-9,4);
                if(index==3){
                    for(int i=0;i<5;i++){
                        Vector2 p=Vector2.Up.Rotated(i*Mathf.Tau/5)*6;
                        Ring(Gold,-7+p.X,8+p.Y,4,1.4f);
                    }
                }
                Gem(-7,8,2,3,glow);
                break;
            case 2:
                Line(Steel,1,9,-21,9,21);
                foreach(int s in new[]{-1,1}){
                    Fill(Paper,-11,0,-12,s*9,-5,s*16,10,s*22,0,s*14,-6,s*6,-6,0);
                    Line(glow,2,-10,0,-6,s*12);
                    if(index==1)Gem(-6,s*12,5,6,Gold);
                    if(index==2)for(int j=0;j<3;j++)Fill(glow,-9,s*(4+j*3),-20,s*(12+j*3),-8,s*(9+j*3));
                    if(index==3)Fill(glow,-8,s*3,-2,s*8,17,s*13,0,s*12);
                }
                Line(glow,2,-17,0,16,0);
                Gem(-10,0,4,6,glow);
                Fill(glow,-21,0,-14,-4,-14,4);
                break;
            case 3:
                foreach(int s in new[]{-1,1}){
                    var bone=s<0?Paper:Steel;
                    Fill(bone,0,-12,s*14,-9,s*13,5,s*4,17,0,20);
                    Fill(bone,s*6,-7,s*(index==2?22:15),-21,s*13,-4);
                    if(index==1)Gem(s*5,-13,3,8,Gold);
                    if(index==3)Fill(bone,s*9,2,s*22,-10,s*15,6,s*7,11);
                    Fill(Ink,s*2,4,s*12,-3,s*10,4,s*4,7);
                    Line(glow,1.6f,s*5,4,s*10,1);
                    Line(Ink,1.5f,s*3,10,s*3,18);
                    if(index==2)Gem(s*9,12,2,7,Paper);
                }
                Gem(0,-6,3,5,dye);
                break;
            case 4:
                foreach(int s in new[]{-1,1})
                    for(int k=0;k<4;k++)Ring(k%2==0?Gold:Paper,s*(3+4*k),-10-3*k,2.8f,1.4f);
                Ring(Gold,0,5,13,2.4f);
                if(index==0){
                    Fill(glow,9,-8,4,8,-9,18,-4,2);
                    Fill(Paper,9,-8,0,5,-4,2);
                    Ring(Ink,0,5,2,1.6f);
                }else if(index==1){
                    Fill(glow,-6,-3,6,-3,0,5);
                    Fill(glow,-6,13,6,13,0,5);
                    foreach(int s in new[]{-1,1})Line(Paper,1.5f,-7,5+s*8,7,5+s*8);
                }else if(index==2){
                    for(int k=0;k<8;k++){
                        var p=Vector2.FromAngle(k*Mathf.Pi/4)*16;
                        Line(glow,2.3f,0,5,p.X,5+p.Y);
                    }
                    Gem(0,5,5,6,Paper);
                }else{
                    Ring(glow,0,2,4,2);
                    Fill(dye,-7,4,7,4,7,12,-7,12);
                    Gem(0,8,2,3,glow);
                }
                break;
            case 5:
                for(int s=1;s>=(index==3?-1:1);s-=2){
                    Fill(Steel,s*6,-7,s*17,-6,s*13,6,s*2,14,s*6,3);
                    Fill(Paper,s*6,-7,s*16,-6,s*8,2,s*2,14);
                    if(index is 1 or 3)
                        Fill(Paper,s*7,-6,s*14,-12,s*(index==1?17:23),-22,s*18,-7,s*12,1);
                    else if(index==0){
                        Fill(Paper,15,0,12,12,5,21,9,4);
                        Fill(Steel,10,4,6,16,1,20,5,8);
                    }else for(int k=0;k<3;k++)
                        Fill(Paper,14-k*3,k*4-4,22-2*k,k*4,10-3*k,2+4*k);
                    Gem(s*10,0,3,5,glow);
                }
                break;
        }
    }
}
