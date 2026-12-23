using Godot;

namespace Adventure;

public partial class Expedition
{
    static void FitDriverCap(Actor driver)
    {
        var head = driver.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot");
        var navy = new StandardMaterial3D { AlbedoColor = new("172644") };
        var braid = Glow(new Color("88ead7"));
        void Disc(float top, float bottom, float height, float y, float z, Material material)
        {
            head.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = top, BottomRadius = bottom, Height = height, RadialSegments = 24 },
                Position = new(0,y,z), MaterialOverride = material, Scale = new Vector3(1,1,1.1f)
            });
        }
        Disc(.32f,.251f,.15f,.245f,0,navy);
        Disc(.261f,.256f,.024f,.183f,0,braid);
        Disc(.24f,.24f,.023f,.159f,-.118f,navy);
        head.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new(.052f,.052f,.03f) },
            Position = new(0,.245f,-.322f), MaterialOverride = braid, Rotation = Vector3.Back * .785f
        });
    }

    // Street furniture faces local +Z. The small stops remain resident so a
    // player arriving on the bus always lands beside the correct timetable.
    Node3D BuildBusProp(BusSite site, Vector3 point)
    {
        bool tea = site == BusSite.Tea;
        var stand = new StaticBody3D
        {
            Name = "Route7_" + site, Position = point,
            Rotation = Vector3.Up * (site is BusSite.School or BusSite.Clinic ? -Mathf.Pi / 2 : 0)
        };
        worldActors.AddChild(stand);
        var lights = new Node3D();
        stand.AddChild(lights);
        var shape = tea ? new Vector3(1.2f,1.96f,.76f) : new Vector3(.46f,2.6f,.2f);
        stand.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = shape }, Position = Vector3.Up * shape.Y / 2 });
        var navy = new StandardMaterial3D { AlbedoColor = new("233045") };
        var enamel = new StandardMaterial3D { AlbedoColor = new("fff1cd") };
        var paint = new StandardMaterial3D { AlbedoColor = new(tea ? "d13633" : "168575") };
        var glow = Glow(new Color("ffe3a2"));
        var cool = Glow(new Color("91d6f8"));
        var box = new BoxMesh { Size = Vector3.One };
        void Part(Mesh mesh, Vector3 size, Vector3 pos, Material mat, bool switched = false)
        {
            var part = new MeshInstance3D
            {
                Mesh = mesh, Position = pos, Scale = size, MaterialOverride = mat,
                VisibilityRangeEnd = 96, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            };
            (switched ? lights : stand).AddChild(part);
        }
        void Box(Vector3 size, Vector3 pos, Material mat, bool switched = false) =>
            Part(box, size, pos, mat, switched);
        void Text(string text, float y, float z, float scale, Color tint)
        {
            stand.AddChild(new Label3D
            {
                Text = text, FontSize = 44, PixelSize = scale, Position = new(0,y,z),
                Modulate = tint, OutlineSize = 0, VisibilityRangeEnd = 22
            });
        }

        if (tea)
        {
            Box(new(1.15f,.16f,.64f),new(0,.08f,0),navy);
            Box(new(1.2f,1.89f,.74f),new(0,1.02f,0),paint);
            Box(new(1.07f,.82f,.03f),new(0,1.4f,.38f),enamel);
            Box(new(1.03f,.72f,.02f),new(0,1.4f,.4f),navy);
            var can = new CylinderMesh { Height = .15f, TopRadius = .057f, BottomRadius = .057f, RadialSegments = 8 };
            for (int row = 0; row < 3; row++)
            {
                float y = 1.18f + row * .23f;
                Box(new(1.02f,.028f,.04f),new(0,y-.1f,.42f),row == 0 ? cool : glow);
                for (int i = 0; i < 6; i++)
                    Part(can,Vector3.One,new((i-2.5f)*.16f,y,.415f),
                        row == 0 && i == 2 ? cool : (i+row)%3 == 0 ? paint : enamel);
            }
            Box(new(.29f,.25f,.055f),new(.34f,.78f,.384f),navy);
            Box(new(.18f,.046f,.06f),new(.34f,.82f,.396f),cool);
            Box(new(.8f,.22f,.036f),new(0,.36f,.38f),navy);
            Box(new(.7f,.05f,.03f),new(0,.37f,.405f),cool,true);
            Text("H A N A",.58f,.4f,.0044f,new Color("fff1cd"));
        }
        else
        {
            Box(new(.45f,.17f,.45f),new(0,.085f,0),navy);
            Box(new(.105f,2.39f,.105f),new(0,1.24f,0),paint);
            Box(new(.57f,.98f,.14f),new(0,1.32f,0),navy);
            Box(new(.51f,.89f,.02f),new(0,1.32f,.076f),enamel);
            Box(new(.5f,.15f,.01f),new(0,1.67f,.089f),paint);
            Text(BusNames[(int)site].ToUpperInvariant(),1.67f,.096f,.0022f,new Color("fff1cd"));
            for (int i = 0; i < 7; i++)
                Box(new(i == 4 ? .23f : .39f,.022f,.014f),new(0,1.49f-i*.085f,.087f),i%3 == 0 ? paint : navy);
            var disc = new CylinderMesh { TopRadius = .42f, BottomRadius = .42f, Height = .14f, RadialSegments = 32 };
            var sign = new MeshInstance3D
            {
                Mesh = disc, Position = new(0,2.31f,0), Rotation = Vector3.Right * Mathf.Pi / 2,
                MaterialOverride = paint, VisibilityRangeEnd = 96
            };
            stand.AddChild(sign);
            Text("7",2.35f,.078f,.008f,new Color("fff1cd"));
            Text("B U S",2.11f,.078f,.0026f,new Color("fff1cd"));
            Box(new(.49f,.055f,.05f),new(0,1.79f,.09f),glow,true);
            Box(new(.1f,.1f,.1f),new(0,2.76f,0),glow,true);
        }
        var label = Actor.Label(stand, tea ? "Hana’s drinks" : "7   ·   " + BusNames[(int)site], tea ? 2.3f : 3, new Color("fff4c8"));
        label.VisibilityRangeEnd = 14;
        label.FontSize = 31;
        return lights;
    }

    Node3D BuildBusWisp()
    {
        var node = new Node3D { Visible = false };
        worldActors.AddChild(node);
        var gold = Glow(BusSignal);
        node.AddChild(new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = .13f, OuterRadius = .18f, Rings = 16, RingSegments = 6 },
            MaterialOverride = gold
        });
        node.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = .075f, Height = .15f, RadialSegments = 12, Rings = 6 },
            MaterialOverride = gold
        });
        return node;
    }
}
