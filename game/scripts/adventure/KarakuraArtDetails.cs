using Godot;

namespace Adventure;

public partial class WorldArt
{
    // Trim shares the town's normal box material, but can disappear as a single
    // batch once the player is beyond the block. Never put collision here.
    private readonly List<(Transform3D Pose, Color Tint)> streetDetails = new(2304);
    private readonly Dictionary<string,Color> trimPalette = [];

    private void Detail(float x,float y,float z,float w,float h,float d,string tone,float pitch=0)
    {
        var basis=pitch==0?_district:_district*new Basis(Vector3.Right,pitch);
        DetailPart(new(x,y,z),new(w,h,d),basis,tone);
    }

    private void DetailPart(Vector3 center,Vector3 size,Basis basis,string tone)
    {
        if(!trimPalette.TryGetValue(tone,out var tint))
            trimPalette[tone]=tint=new Color(tone).SrgbToLinear();
        var pose=new Transform3D(basis*Basis.FromScale(size),_district*(new Vector3(lotX,0,lotZ)+center));
        streetDetails.Add((pose,tint));
    }

    private void DetailRod(Vector3 a,Vector3 b,float w,string tone)
    {
        var line=b-a;
        var axis=_district*new Basis(new Quaternion(Vector3.Up,line.Normalized()));
        DetailPart((a+b)*.5f,new(w,line.Length(),w),axis,tone);
    }

    private void FinishKarakuraDetail(bool core)
    {
        if(streetDetails.Count==0)return;
        Flush(coreArchitecture:core);
        _instances[0].AddRange(streetDetails);
        streetDetails.Clear();
        int first=_solid.GetChildCount();
        Flush();
        for(int i=first;i<_solid.GetChildCount();i++)
            if(_solid.GetChild(i) is MultiMeshInstance3D trim)
            {
                trim.VisibilityRangeEnd=136;
                trim.VisibilityRangeEndMargin=10;
                trim.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            }
    }

    private void Bicycle(float x,float z,string tone)
    {
        Vector3 At(float dx,float y)=>new(x+dx,y,z);
        void Bar(float u,float v,float a,float b,string paint,float w=.043f)
            => DetailRod(At(u,v),At(a,b),w,paint);
        for(int s=-1;s<=1;s+=2)
        {
            var hub=At(s*.59f,.35f);
            Vector3 Rim(int i)=>hub+new Vector3(Mathf.Cos(i*Mathf.Pi/6),Mathf.Sin(i*Mathf.Pi/6),0)*.33f;
            for(int i=0;i<12;i++)
            {
                DetailRod(Rim(i),Rim(i+1),.046f,Ink);
                if(i%2==0) DetailRod(hub,Rim(i),.015f,"8c9ca4");
            }
            Detail(x+s*.59f,.35f,z,.08f,.08f,.14f,Rail);
        }
        Bar(-.59f,.35f,-.18f,.81f,tone);
        Bar(-.59f,.35f,-.01f,.35f,Rail);
        Bar(-.23f,.94f,-.01f,.35f,tone);
        Bar(-.01f,.35f,.42f,.72f,tone);
        Bar(-.09f,.55f,.42f,.75f,tone);
        Bar(.59f,.35f,.35f,1.1f,Rail);
        Detail(x-.23f,.94f,z,.28f,.068f,.22f,Wood);
        Detail(x+.34f,1.1f,z,.06f,.054f,.51f,Ink);
        Detail(x+.64f,.83f,z,.31f,.06f,.31f,Rail);
        for(int i=-1;i<=1;i++)
            Detail(x+.64f+i*.15f,.96f,z,.033f,.26f,.29f,"566875");
        Detail(x+.64f,1.08f,z,.36f,.039f,.33f,Rail);
        DetailRod(At(0,.41f),new Vector3(x-.02f,.015f,z+.25f),.034f,Rail);
    }

    private void Condenser(float x,float y,float z)
    {
        Detail(x,y,z,1.15f,.81f,.54f,"d8d5c8");
        Detail(x-.17f,y,z+.28f,.64f,.64f,.05f,"435363");
        for(int i=-3;i<=3;i++) Detail(x-.17f,y+i*.085f,z+.31f,.66f,.028f,.042f,Sash);
        Detail(x+.37f,y+.17f,z+.28f,.24f,.11f,.04f,"7591a0");
        Detail(x+.58f,y-.08f,z,.06f,.55f,.1f,Rail);
        for(int i=-1;i<=1;i+=2)Detail(x+i*.44f,y-.435f,z,.13f,.08f,.66f,Rail);
    }

    private void Clothesline(float x,float y,float z)
    {
        Detail(x,y,z,3.75f,.055f,.055f,Rail);
        for(int i=-1;i<=1;i+=2) Detail(x+i*1.75f,y-.36f,z,.055f,.74f,.055f,Rail);
        for(int i=-1;i<=1;i++)
        {
            float u=x+i*.97f;
            string tone=Tone("fff5db","e39683","9bbaee","a3caca","f6dbb9");
            Detail(u,y-.43f,z,.58f,.79f,.08f,tone);
            Detail(u,y-.22f,z,i==1?.53f:.89f,.29f,.08f,tone);
            Detail(u,y-.72f,z+.045f,.58f,.043f,.026f,Sash);
            Detail(u,y,z,.09f,.18f,.1f,"a18562");
        }
    }

    private void HomeFront(bool traditional,string roof)
    {
        LitPanel(-1.05f,1.92f,3.99f,.29f,.35f,.25f,"ffe1a3");
        Detail(-1.05f,2.13f,4,.39f,.09f,.34f,Rail);
        Detail(-.54f,1.05f,4.21f,.063f,.57f,.09f,Gold);
        for(int i=-1;i<=1;i+=2)
        {
            Detail(i*5.42f,3,3.86f,.18f,6,.17f,Rail);
            Detail(i*1.44f,.6f,6.29f,.39f,1.2f,.39f,traditional?Wood:"a6a6a4");
            for(int j=0;j<4;j++)
                Detail(i*3.89f,.18f+j*.24f,6.43f,4.75f,.035f,.05f,traditional?"ad765a":"909599");
        }
        if(traditional)
        {
            for(int j=-5;j<=5;j++)
            {
                Detail(j,3,4.23f,.11f,6,.14f,Wood);
                Detail(j,3,-6.19f,.12f,6,.13f,Wood);
            }
            Detail(0,3.08f,4.18f,11.55f,.25f,1.3f,roof,.22f);
            Detail(0,1.17f,4.18f,10.76f,.14f,.13f,Wood);
            for(int j=-2;j<=2;j++)Detail(j*.36f,2.12f,4.49f,.34f,.76f,.088f,"30556a");
        }
        else
        {
            int side=townRoll.Next(2)==0?-1:1;
            float x=2.88f*side;
            B(x,3.07f,4.57f,4.34f,.21f,1.43f,roof);
            B(x,4.04f,5.23f,4.31f,.11f,.12f,Rail);
            for(int i=-6;i<=6;i++) Detail(x+i*.35f,3.58f,5.23f,.055f,.91f,.063f,Rail);
            if(townRoll.Next(3)!=0) Clothesline(x,5.17f,4.92f);
            Condenser(-x,.5f,4.52f);
            if(townRoll.Next(5)==0) Bicycle(x,5.04f,roof);
        }
    }

    private ConvexPolygonShape3D? pitchedHome,hipHome;
    private static ConvexPolygonShape3D HomeShape(bool gable)
    {
        Vector3[] corners=new Vector3[gable?6:8];
        for(int i=0;i<corners.Length;i++)
        {
            float r=i<4?1:.42f;
            corners[i]=gable && i>=4?new((i==4?1:-1)*6,2.36f,0):
                new((i%2==0?1:-1)*5.97f*r,i<4?0:1.78f,((i/2)%2==0?1:-1)*5.59f*r);
        }
        return new ConvexPolygonShape3D{Points=corners};
    }

    private void HomeRoof(string roof,bool gable)
    {
        B(0,6,-1,12,.26f,11.2f,Rail);
        if(gable)
        {
            for(int side=-1;side<=1;side+=2)
            {
                float slope=side*.38f;
                B(0,7.12f,-1+side*2.8f,12.04f,.21f,6.08f,roof,false,slope);
                B(0,6.01f,-1+side*5.62f,12.24f,.27f,.19f,Rail);
                for(int i=-9;i<=9;i++)
                    Detail(i*.63f,7.24f,-1+side*2.8f,.067f,.067f,6.05f,Tile,slope);
                DetailRod(new(side*5.66f,6,-6.32f),new(side*5.66f,8.17f,-1),.13f,Wood);
                DetailRod(new(side*5.66f,6,4.32f),new(side*5.66f,8.17f,-1),.13f,Wood);
            }
            // Tiers form the white infill beneath the verge without a new mesh.
            for(int i=0;i<10;i++)B(0,6.12f+i*.21f,-1,11.23f,.216f,10.5f-i*1.04f,Plaster);
            B(0,8.32f,-1,12.34f,.26f,.31f,Rail);
            B(0,6.94f,-1,11.42f,1.75f,.18f,Wood);
        }
        else
        {
            Piece(3,new(lotX,6.84f,lotZ-1),new(16.88f,1.72f,15.8f),roof,new Basis(Vector3.Up,Mathf.Pi/4));
            B(0,7.72f,-1,5.25f,.16f,4.8f,roof);
            for(int sx=-1;sx<=1;sx+=2)
            for(int sz=-1;sz<=1;sz+=2)
                DetailRod(new(5.93f*sx,6.05f,-1+5.57f*sz),new(2.54f*sx,7.76f,-1+2.38f*sz),.15f,Tile);
        }
        var shape=gable?(pitchedHome??=HomeShape(true)):(hipHome??=HomeShape(false));
        _solid.AddChild(new CollisionShape3D { Shape=shape,
            Transform=new(_district,_district*new Vector3(lotX,6,lotZ-1)) });
    }
}
