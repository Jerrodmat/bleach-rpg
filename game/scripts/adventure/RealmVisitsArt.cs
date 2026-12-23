using Godot;

namespace Adventure;

public partial class Expedition
{
    VisitMarker BuildVisitMarker(RealmVisit visit)
    {
        var root=new Node3D { Position=visit.Point };
        worldActors.AddChild(root);
        var pedestal=new StaticBody3D();
        pedestal.AddChild(new CollisionShape3D {
            Shape=new CylinderShape3D { Radius=.7f,Height=1.92f },
            Position=Vector3.Up*.96f
        });
        root.AddChild(pedestal);
        var restored=new Node3D();
        var signal=new Node3D();
        root.AddChild(restored);
        root.AddChild(signal);
        Node3D? butterfly=null;
        MeshInstance3D[] notes=[];
        RainMemoryArt? rainMemory=null;
        WatchReturnArt? watchReturn=null;
        var gold=Glow(VisitColour);
        var dark=new StandardMaterial3D { AlbedoColor=new Color("292338") };
        var bronze=new StandardMaterial3D { AlbedoColor=new Color("bd874a"), Metallic=.35f };
        var paper=new StandardMaterial3D { AlbedoColor=new Color("fff1ce") };
        var lacquer=new StandardMaterial3D { AlbedoColor=new Color("8d2d1e") };
        MeshInstance3D Shape(Node3D owner,Mesh shape,Material finish,Vector3 point)
        {
            var mesh=new MeshInstance3D { Mesh=shape,MaterialOverride=finish,Position=point };
            owner.AddChild(mesh);
            return mesh;
        }
        void Block(Node3D owner, Vector3 size, Material finish, Vector3 point) =>
            Shape(owner,new BoxMesh{ Size=size },finish,point);
        void Disc(Node3D owner,float y,float height,float radius,Material finish) =>
            Shape(owner,new CylinderMesh{Height=height,BottomRadius=radius,TopRadius=radius,RadialSegments=8},
                finish,Vector3.Up*y);
        Shape(signal,new TorusMesh { InnerRadius=.18f,OuterRadius=.221f,Rings=20,RingSegments=6 },
            gold,Vector3.Zero);
        Disc(root,.09f,.18f,.81f,dark);
        Disc(root,.23f,.1f,.7f,paper);
        if (j.Realm==1)
        {
            // Vermilion post box with receding bracket, pierced sides and a tiled cap.
            Block(root,new(.31f,.69f,.31f),lacquer,new(0,.59f,0));
            Block(root,new(.43f,.105f,.43f),bronze,new(0,.35f,0));
            Block(root,new(.89f,.14f,.77f),dark,new(0,.92f,0));
            Block(root,new(.68f,.67f,.59f),paper,new(0,1.29f,0));
            Block(restored,new(.69f,.64f,.605f),gold,new(0,1.29f,0));
            if(WatchReturnArt.Enabled&&visit==RealmVisits.For(1)[2])
            {
                watchReturn=new WatchReturnArt{Name="EarnedWatchLamps"};
                restored.AddChild(watchReturn);
            }
            Block(root,new(.49f,.062f,.627f),dark,new(0,1.38f,0));
            foreach (int side in new[]{-1,1})
            {
                Block(root,new(.083f,.69f,.661f),lacquer,new(side*.32f,1.29f,0));
                Block(root,new(.733f,.062f,.662f),lacquer,new(0,1.29f+side*.265f,0));
            }
            Block(root,new(1.12f,.081f,.95f),dark,new(0,1.64f,0));
            Shape(root,new PrismMesh{Size=new(.94f,.28f,1.1f)},dark,new(0,1.791f,0)).Rotation=Vector3.Up*Mathf.Pi*.5f;
            Block(root,new(1.17f,.093f,.095f),bronze,new(0,1.93f,0));
            butterfly=new Node3D();
            root.AddChild(butterfly);
            foreach (int side in new[]{-1,1})
            {
                var wing=new Node3D();
                butterfly.AddChild(wing);
                var contour=new SphereMesh{Radius=.098f,Height=.029f,RadialSegments=10,Rings=4};
                Shape(wing,contour,dark,new(.094f*side,0,0)).Scale=new(1,1,1.42f);
                Shape(wing,contour,gold,new(.127f*side,.015f,-.046f)).Scale=Vector3.One*.31f;
                Shape(wing,contour,dark,new(.059f*side,0,.13f)).Scale=Vector3.One*.66f;
            }
        }
        else
        {
            // Longest crystal on the left plays the lowest note. The cuts
            // fill with light in song order under Q, and stay lit on success.
            var quartz=new StandardMaterial3D{AlbedoColor=new Color("7b90b2"),Metallic=.46f};
            notes=new MeshInstance3D[3];
            for (int i=0;i<3;i++)
            {
                float h=1.84f-i*.445f;
                float x=(i-1)*.428f;
                var shaft=new Node3D { Position=new(x,.28f,0), Rotation=Vector3.Back*(-.126f*(i-1)) };
                root.AddChild(shaft);
                Disc(shaft,h*.5f,h,.184f,quartz);
                Disc(shaft,h-.14f,.11f,.192f,dark);
                notes[i]=Shape(shaft,new CylinderMesh{Height=.071f,TopRadius=.195f,BottomRadius=.195f,RadialSegments=8},
                    gold,Vector3.Up*(h-.14f));
                Shape(shaft,new CylinderMesh{Height=.32f,TopRadius=0,BottomRadius=.184f,RadialSegments=8},
                    paper,Vector3.Up*(h+.16f));
            }
            Shape(restored,new TorusMesh{InnerRadius=.735f,OuterRadius=.801f},gold,Vector3.Up*.204f);
            if (visit==RealmVisits.For(2)[2])
            {
                var pool=new StandardMaterial3D { AlbedoColor=new Color("377496"), Metallic=.5f,
                    Roughness=.12f,EmissionEnabled=true,Emission=new Color("173a56") };
                Disc(restored,.015f,.025f,1.18f,pool);
                if(RainMemoryArt.Enabled)
                {
                    rainMemory=new RainMemoryArt{Name="EarnedRainMemory"};
                    restored.AddChild(rainMemory);
                }
                else
                {
                    var rain=new CpuParticles3D
                    {
                        Amount=110,Lifetime=.95f,Preprocess=.9f,Position=Vector3.Up*4.8f,
                        EmissionShape=CpuParticles3D.EmissionShapeEnum.Box,
                        EmissionBoxExtents=new(2.2f,.1f,2.2f),Gravity=new(0,-6,0),Direction=Vector3.Down,
                        Spread=3,InitialVelocityMin=2.1f,InitialVelocityMax=2.4f,
                        Mesh=new BoxMesh { Size=new(.012f,.165f,.012f),Material=gold }
                    };
                    restored.AddChild(rain);
                }
            }
        }
        var title=Actor.Label(root,visit.Name,2.52f,VisitColour);
        title.VisibilityRangeEnd=18;
        title.FontSize=32;
        return new(root,restored,signal,butterfly,title,notes,rainMemory,watchReturn);
    }
}
