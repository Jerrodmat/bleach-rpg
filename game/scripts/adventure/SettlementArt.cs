using Godot;

namespace Adventure;

public partial class Expedition
{
    // Local +Z faces the road. Keep the walkable lane open on both sides of
    // the counter and keep collision identical across different save states.
    static Node3D FurnishPost(Node3D stall,Settlement site)
    {
        int origin=site.Origin;
        var lamps=new Node3D();
        stall.AddChild(lamps);
        StandardMaterial3D Paint(string tone)=>new(){AlbedoColor=new Color(tone)};
        var dark=Paint("24283c");
        var ivory=Paint("fff0c9");
        var trim=Paint(site.Tint);
        var accent=Paint(origin switch {1=>"922b24",2=>"214b86",3=>"3d5c49",4=>"a93820",_=>"654681"});
        var light=Glow(new Color(site.Tint));
        void Part(Node3D parent,Mesh mesh,Vector3 pos,Material mat,float tilt=0)
            =>parent.AddChild(new MeshInstance3D{Mesh=mesh,MaterialOverride=mat,Position=pos,RotationDegrees=Vector3.Back*tilt});
        void Box(Vector3 pos,Vector3 size,Material mat,float tilt=0)
            =>Part(stall,new BoxMesh{Size=size},pos,mat,tilt);
        void Lantern(float x,float y)
        {
            Box(new(x,y+.35f,.12f),new(.04f,.47f,.04f),dark);
            Box(new(x,y+.24f,.12f),new(.37f,.06f,.37f),dark);
            Box(new(x,y-.24f,.12f),new(.34f,.06f,.34f),dark);
            var casing=new CylinderMesh{TopRadius=.16f,BottomRadius=.16f,Height=.43f,RadialSegments=8};
            Part(stall,casing,new(x,y,.12f),accent);
            Part(lamps,new CylinderMesh{TopRadius=.17f,BottomRadius=.17f,Height=.41f,RadialSegments=8},
                new(x,y,.12f),light);
        }
        var wall=new StaticBody3D{Position=new(0,1.45f,-1.42f)};
        stall.AddChild(wall);
        wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(4.25f,2.9f,1.48f)}});
        Box(new(0,1.4f,-2),new(4.25f,2.8f,.16f),dark);
        Box(new(0,.45f,-1.36f),new(4.24f,.9f,1.32f),accent);
        Box(new(0,.93f,-1.36f),new(4.4f,.1f,1.48f),ivory);
        Box(new(0,1.8f,-1.87f),new(3.6f,1.58f,.05f),accent);
        Box(new(0,2.94f,-.95f),new(4.86f,.18f,2.68f),dark);
        Box(new(0,2.81f,.25f),new(4.68f,.1f,.18f),trim);
        foreach(int side in new[]{-1,1})
        {
            Box(new(side*2,1.43f,-.68f),new(.19f,2.86f,.2f),dark);
            Lantern(side*1.65f,2.29f);
            // A restored shop lights its lanterns and sets out provisions.
            for(int k=0;k<3;k++)
                Part(lamps,new BoxMesh{Size=new(.33f,.28f,.42f)},new(side*(.73f+.39f*k),1.12f,-1),
                    k==1?trim:ivory);
        }

        switch(origin)
        {
            case 1: // Lacquered gate with raised eaves and paper prayers.
                for(int s=-1;s<=1;s+=2)
                {
                    Box(new(s*1.2f,3.21f,-.86f),new(2.52f,.33f,2.56f),accent,s*7);
                    Box(new(s*1.2f,3.43f,-.86f),new(2.72f,.16f,2.7f),dark,s*7);
                    for(int i=0;i<4;i++)Box(new(s*(.64f+i*.23f),2.59f,.2f),new(.14f,.42f,.04f),ivory,s*5);
                }
                break;
            case 2: // Suspended Reishi threads and a diamond frame.
                for(int i=-7;i<=7;i++)Box(new(i*.23f,1.8f,-1.72f),new(.028f,1.6f,.028f),trim);
                Box(new(0,3.19f,.16f),new(.79f,.79f,.14f),ivory,45);
                Box(new(0,3.19f,.25f),new(.54f,.54f,.1f),accent,45);
                Box(new(0,3.19f,.33f),new(.58f,.06f,.08f),trim);
                Box(new(0,3.19f,.33f),new(.06f,.58f,.08f),trim);
                break;
            case 3: // Sloping ribs above a den.
                for(int i=-2;i<=2;i++)
                    Part(stall,new CylinderMesh{TopRadius=.05f,BottomRadius=.37f,Height=1.25f,RadialSegments=6},
                        new(i*.88f,3.19f,-.2f),ivory,i*15);
                break;
            case 4: // Alternating canvas scallops and a brass tram bell.
                for(int i=-5;i<=5;i++)Box(new(i*.42f,2.76f,.35f),new(.416f,.35f,.18f),i%2==0?ivory:accent);
                Part(stall,new CylinderMesh{TopRadius=.18f,BottomRadius=.46f,Height=.55f},
                    new(0,3.29f,-.52f),trim);
                break;
            case 5: // Stone reservoirs and a raised aqueduct.
                for(int s=-1;s<=1;s+=2)
                {
                    Box(new(s*1.97f,2.3f,-1.5f),new(.56f,2.74f,1.1f),ivory);
                    Box(new(s*1.97f,3.53f,-1.5f),new(.58f,.16f,1.14f),accent);
                }
                Box(new(0,3.21f,-1.49f),new(3.44f,.22f,.87f),ivory);
                Part(lamps,new BoxMesh{Size=new(3.47f,.06f,.89f)},new(0,3.29f,-1.49f),light);
                break;
        }
        return lamps;
    }
}
