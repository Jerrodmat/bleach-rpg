using Godot;

namespace Adventure;

public partial class Expedition
{
    Node3D? originEchoProp;

    void BuildOriginEcho()
    {
        if (IsInstanceValid(originEchoProp) && originEchoProp!.GetParent()==worldActors)
            originEchoProp.QueueFree();
        originEchoProp = null;
        if (j.Realm!=0 || j.PersonalEcho is not {} site) return;
        var root = new Node3D { Name="OriginEcho",Position=EchoSite };
        originEchoProp = root;
        worldActors.AddChild(root);
        var mark = j.EchoResult;
        var accent = mark==null ? new Color("f5c272") : SpiritTone.Lightened(.4f);
        var sign = Actor.Label(root,mark?.Sign ?? site.Title,2.42f,accent);
        sign.VisibilityRangeBegin = 0;
        sign.VisibilityRangeEnd = 21;
        var blue = Glow(new Color("4dbbc1"));
        var gold = Glow(new Color("e19c4d"));
        var ink = new StandardMaterial3D { AlbedoColor=new Color("252037") };
        var ivory = new StandardMaterial3D { AlbedoColor=new Color("ffe8cb") };
        void Place(Mesh shape,Vector3 p,Material material,float tilt=0) =>
            root.AddChild(new MeshInstance3D { Mesh=shape,Position=p,MaterialOverride=material,
                RotationDegrees=new(0,0,tilt),VisibilityRangeEnd=38 });
        void Box(Vector3 p,Vector3 size,Material material,float tilt=0) =>
            Place(new BoxMesh { Size=size },p,material,tilt);

        if (j.Route==3)
        {
            if (mark==null)
            {
                for (int i=0;i<5;i++)
                    Box(new((i%2==0?.13f:-.13f),.07f,.55f-.32f*i),new(.13f,.05f,.22f),gold);
            }
            else
            {
                int bowls = mark.Mark==EchoMark.Bowl ? 1 : 6;
                Box(new(0,.06f,0),new(1.8f,.05f,1.2f),ink);
                for (int i=0;i<bowls;i++)
                {
                    float x = bowls==1 ? 0 : (i%3-1)*.56f, z = bowls==1 ? 0 : i<3 ? -.27f : .27f;
                    Place(new CylinderMesh { TopRadius=.225f,BottomRadius=.14f,Height=.22f },new(x,.2f,z),blue);
                    Place(new SphereMesh { Radius=.19f,Height=.17f },new(x,.31f,z),ivory);
                }
            }
            return;
        }

        Box(new(0,.59f,0),new(.09f,1.18f,.09f),ink);
        if (j.Route==1)
        {
            for (int i=0;i<7;i++)
            {
                float x = i<4 ? i-1.5f : i-5;
                for (int foot=-1;foot<=1;foot+=2)
                    Box(new(x+foot*.105f,.028f,i<4?.35f:1.04f),new(.11f,.03f,i==6?.18f:.31f),i==6 ? gold : blue);
            }
            if (mark?.Mark==EchoMark.Ribbon)
            {
                Box(new(.34f,1.2f,0),new(.79f,.17f,.07f),gold,12);
                Box(new(.27f,.97f,0),new(.66f,.14f,.07f),blue,-28);
            }
            else
            {
                Box(new(0,1.23f,0),new(.8f,1,.05f),ivory);
                for (int i=0;i<7;i++)
                    Box(new(0,1.59f-i*.12f,.04f),new(.55f,.035f,.02f),
                        i==6 ? mark==null ? ivory : gold : ink);
            }
        }
        else if (j.Route==2)
        {
            if (mark?.Mark==EchoMark.Star)
                for (int i=0;i<3;i++) Box(new(0,1.44f,0),new(.07f,1,.07f),gold,60*i);
            else if (mark?.Mark==EchoMark.Compass)
            {
                Place(new TorusMesh { InnerRadius=.48f,OuterRadius=.53f },new(0,1.21f,0),blue);
                Box(new(0,1.25f,0),new(1.14f,.07f,.09f),gold);
                Box(new(-.55f,1.25f,0),new(.15f,.12f,.2f),ivory);
            }
            else
            {
                for (int i=0;i<4;i++)
                {
                    float x=i is 0 or 3 ? -.37f : .37f, y=i<2 ? 1.79f : 1.05f;
                    Box(new(x,y,0),new(.19f,.19f,.1f),i==3 ? ink : gold);
                    if (i!=j.EchoProgress) Box(new(x,y,.08f),new(.28f,.04f,.05f),blue);
                }
            }
        }
        else
        {
            Box(new(0,1.38f,0),new(1.5f,.76f,.1f),ink);
            for (int i=0;i<2;i++)
            {
                float x = i==0 ? -.34f : .34f;
                if (mark?.Mark==EchoMark.Seal)
                    Box(new(x,1.38f,.065f),new(.38f,.38f,.07f),i==0 ? gold : blue,45);
                else
                    Box(new(x,1.38f,.065f),new(.085f,.56f,.07f),
                        mark!=null || (j.EchoProgress & (1<<i))!=0 ? blue : gold,i==0 ? 32 : -32);
            }
            if (mark?.Mark==EchoMark.Quill)
                Box(new(.52f,1.82f,.11f),new(.13f,.88f,.1f),ivory,-33);
        }
    }
}
