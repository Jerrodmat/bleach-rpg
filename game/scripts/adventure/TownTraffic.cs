using Godot;

namespace Adventure;

public partial class Expedition
{
    sealed record Vehicle(TownService Service, int Slot, Node3D Root, Label3D? Destination,
        MultiMeshInstance3D Lamps, MultiMeshInstance3D Tyres, MultiMeshInstance3D Body);
    readonly List<Vehicle> traffic = new();

    void BuildTraffic()
    {
        traffic.Clear();
        if (duel || j.Realm != 0) return;
        // Four road slots keep odd (kei) and even (bus) corridors separate
        // while allowing both adjoining streets to be visible from a roof.
        for (int slot = 0; slot < 4; slot++)
            for (int side = 0; side < 2; side++)
                traffic.Add(StreetVehicle(slot,side == 0));
    }

    void TickTraffic(float dt)
    {
        var p = body.Position;
        float hour = TownPlan.Hour(TownClock);
        foreach (var car in traffic)
        {
            var service = car.Service;
            int row = car.Slot + 4 * Mathf.RoundToInt((p.Z / WorldLayout.BlockSize - car.Slot) / 4);
            service.Prepare(WorldTime, p.X, row);
            service.YieldTo(p.X,p.Y,p.Z);
            foreach (var member in companions.Values)
                service.YieldTo(member.Position.X, member.Position.Y, member.Position.Z);
            // Hold vehicles outside a fight. Never block a sweep, dodge or gate.
            if (row == 0 && (practice != null || WarActive || RaidActive || j.LocalRift))
                service.YieldTo(-30 * service.Direction, 0, service.Lane);
            foreach (var foe in foes)
            {
                if (foe.Hp <= 0 || foe.A.Pos.DistanceSquaredTo(p) > 25 * 25 || !Engaged(foe)) continue;
                var at = foe.A.Pos;
                service.YieldTo(at.X, at.Y, at.Z, 6);
            }
            service.Move(WorldTime,dt,p.X,p.Z,hour);
            if (!service.Visible)
            {
                if (car.Root.Visible) car.Root.Hide();
                continue;
            }
            car.Root.Position = new(service.X,0,service.Lane);
            if (!car.Root.Visible || service.Wrapped)
            {
                car.Root.Show();
                car.Root.ResetPhysicsInterpolation();
            }
            if (car.Destination != null)
            {
                string sign = j.BusRestored ? "7    KARAKURA" : "2    EAST BANK";
                if (car.Destination.Text != sign) car.Destination.Text = sign;
            }
            float dz = MathF.Abs(p.Z - service.Lane);
            float dx = MathF.Abs(p.X - service.X);
            // Characters can dash through the visual. Fade it when the player
            // or the camera is inside, including if a fight moves into traffic.
            bool InBody(Vector3 point) => MathF.Abs(point.X-service.X) < service.Bumper + .55f &&
                MathF.Abs(point.Z-service.Lane) < 1.5f && point.Y < (service.Bus ? 3.3f : 2.1f);
            bool hide = InBody(p) || InBody(camera.Position) || (dx < 12 && dz < 10 && MovementCombat);
            float transparency = hide ? .89f : Mathf.SmoothStep(116,148,MathF.Max(dx,dz));
            if (car.Body.Transparency != transparency)
                car.Body.Transparency = car.Lamps.Transparency = car.Tyres.Transparency = transparency;
            if (car.Destination != null) car.Destination.Visible = !hide;
        }
    }

    Vehicle StreetVehicle(int slot, bool east)
    {
        var service = new TownService(east);
        bool bus = east && slot % 2 == 0;
        var root = new Node3D { Name = (bus ? "LocalBus" : "Kei") + slot + (east ? "E" : "W"),
            Visible = false, Rotation = east ? Vector3.Zero : Vector3.Up * Mathf.Pi };
        worldActors.AddChild(root);
        const string ink="172334", glass="355370", sky="81b4c5", cream="faeed7", teal="087e79", amber="ffab34";
        string paint = slot switch { 0=>"e9a84f", 1=>east?"cc4737":"c7dcdf", 2=>"94bbaf", _=>east?"537ca7":"ece4d3" };
        float half = bus ? 3.95f : 1.86f;
        float w = bus ? 1.04f : .798f;
        float radius = bus ? .43f : .286f;
        List<(Transform3D,Color)> parts = [], lamps = [], wheels = [];
        void Panel(float x,float y,float z,float l,float h,float b,string color,bool lit=false,float tilt=0)
        {
            var basis = new Basis(Vector3.Back,tilt) * Basis.FromScale(new(l,h,b));
            (lit ? lamps : parts).Add((new(basis,new(x,y,z)),new Color(color)));
        }
        Label3D? destination = null;
        if (bus)
        {
            Panel(0,1.47f,0,7.82f,2.37f,2.04f,cream);
            Panel(0,2.68f,0,7.66f,.15f,1.93f,"d5ddd3");
            Panel(-.88f,2.83f,0,3.45f,.21f,1.63f,"9eabb5");
            Panel(0,.48f,0,7.88f,.35f,2.08f,teal);
            Panel(0,1,0,7.88f,.18f,2.07f,teal);
            Panel(0,1.14f,0,7.88f,.08f,2.07f,amber);
            Panel(3.917f,1.91f,0,.08f,1.43f,1.96f,ink);
            Panel(3.966f,1.81f,0,.028f,1.08f,1.89f,glass);
            Panel(3.985f,2.15f,0,.014f,.15f,1.83f,sky);
            Panel(-3.924f,1.88f,0,.04f,1.03f,1.79f,glass);
            for (int sign=-1; sign<=1; sign+=2)
            {
                for (int i=0; i<7; i++)
                {
                    float x=-3.21f+i*1.063f;
                    bool door=sign<0 && i is 2 or 6;
                    Panel(x,door ? 1.38f : 1.9f,sign*1.03f,1.04f,door?2.11f:1.05f,.036f,ink);
                    Panel(x,1.91f,sign*1.053f,.943f,.93f,.025f,glass);
                    Panel(x,2.23f,sign*1.07f,.927f,.14f,.013f,sky);
                    if (!door) continue;
                    Panel(x,.91f,sign*1.05f,.95f,.72f,.02f,teal);
                    Panel(x,1.38f,sign*1.08f,.054f,2.07f,.02f,ink);
                }
            }
            destination = new Label3D { PixelSize=.0036f, FontSize=41, OutlineSize=0,
                Position=new(3.977f,2.493f,0), Rotation=Vector3.Up*(Mathf.Pi/2),
                Modulate=new Color("ffbd53"), VisibilityRangeEnd=47 };
            root.AddChild(destination);
        }
        else
        {
            Panel(0,.665f,0,3.61f,.74f,1.58f,paint);
            Panel(.23f,.867f,0,3.21f,.22f,1.594f,paint);
            Panel(-.297f,1.297f,0,2.85f,.664f,1.495f,ink);
            Panel(-.407f,1.64f,0,2.63f,.117f,1.52f,paint);
            Panel(1.113f,1.292f,0,.067f,.704f,1.449f,glass,false,.36f);
            Panel(1.04f,1.479f,0,.074f,.127f,1.444f,sky,false,.36f);
            Panel(-1.733f,1.29f,0,.04f,.48f,1.36f,glass);
            Panel(1.809f,.68f,0,.04f,.195f,.79f,ink);
            for (int sign=-1; sign<=1; sign+=2)
            {
                for (int k=0; k<2; k++)
                {
                    float x=-.97f+1.31f*k;
                    Panel(x,1.31f,sign*.755f,1.17f,.505f,.025f,glass);
                    Panel(x,1.47f,sign*.774f,1.17f,.1f,.017f,sky);
                    Panel(x-.42f,.935f,sign*.807f,.195f,.037f,.029f,ink);
                }
                Panel(.86f,1.15f,sign*.847f,.135f,.12f,.22f,paint);
            }
        }
        for (int sign=-1;sign<=1;sign+=2)
        {
            Panel(half-.026f,bus?.81f:.734f,sign*w*.73f,.076f,bus?.18f:.148f,.33f,"fff0be",true);
            Panel(-half+.024f,bus?.83f:.792f,sign*w*.79f,.077f,bus?.32f:.205f,.163f,"f22c22",true);
            Panel(sign*half,.385f,0,.068f,.16f,2*w,ink);
            Panel(sign*(half+.042f),.478f,0,.03f,.161f,.34f,bus?"f8f4df":amber);
            for (int end=-1;end<=1;end+=2)
            {
                float x=end*(bus?2.45f:1.165f);
                void Wheel(float r,float z,float b,string color) =>
                    wheels.Add((new(new Basis(Vector3.Right,Mathf.Pi*.5f) * Basis.FromScale(new(r,b,r)),
                        new(x,radius,sign*z)),new Color(color)));
                Wheel(2*radius,w-.073f,.21f,"171b25");
                Wheel(1.24f*radius,w+.044f,.029f,"a7b5c0");
                Wheel(.64f*radius,w+.065f,.025f,"384258");
            }
        }
        MultiMeshInstance3D Batch(List<(Transform3D Pose,Color Tint)> group, PrimitiveMesh mesh, bool unlit=false)
        {
            mesh.Material = new StandardMaterial3D { VertexColorUseAsAlbedo=true,
                ShadingMode=unlit ? BaseMaterial3D.ShadingModeEnum.Unshaded : BaseMaterial3D.ShadingModeEnum.PerPixel };
            var multi = new MultiMesh { TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
                Mesh=mesh, UseColors=true, InstanceCount=group.Count };
            for (int i=0;i<group.Count;i++)
            {
                multi.SetInstanceTransform(i,group[i].Pose);
                multi.SetInstanceColor(i,group[i].Tint);
            }
            var node = new MultiMeshInstance3D { Multimesh=multi };
            root.AddChild(node);
            return node;
        }
        return new Vehicle(service,slot,root,destination,Batch(lamps,new BoxMesh(),true),
            Batch(wheels,new CylinderMesh { Height=1, TopRadius=.5f, BottomRadius=.5f, RadialSegments=14, Rings=0 }),
            Batch(parts,new BoxMesh()));
    }
}
