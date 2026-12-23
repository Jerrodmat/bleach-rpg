using Godot;

namespace Adventure;

public partial class Expedition
{
    // The existing park lot is centered on (164, -36). All of these pieces
    // are visual children of its streamed block, never physics bodies.
    static readonly Vector3 Mound = new(164,.13f,-33);
    static readonly Vector3 Seven = new(158.86f,5.22f,-57.53f);
    static readonly Vector3 Mitt = new(151,.73f,-52.92f);
    static readonly Vector3 SuspendedBall = Mound + Vector3.Up*1.72f;
    static readonly Color Stitch = new("ff7865"), Chalk = new("ffe9bc");
    sealed record PitchPark(Node3D Root, Node3D Number, Node3D Unlit, Node3D Thread, Node3D Sight,
        Node3D Petal, Node3D DrySeat);
    PitchPark? park;
    Node3D? pitchMoment;
    float threadAt, replayThreadUntil, cheerEnds;
    bool crossingPitch;

    void ResetPitchRally()
    {
        EndPitchField();
        EndPitchCatch();
        park = null;
        pitchMoment = null;
        threadAt = replayThreadUntil = cheerEnds = 0;
        crossingPitch = false;
    }

    void TickPitchRally()
    {
        var p = body.Position;
        bool nearby = Flat(p-Mound).LengthSquared()<=105*105;
        bool lead = !crossingPitch && !j.SevenLit && panel==null &&
            p is {X:>1 and <16, Y:<3, Z:>-3 and <12};
        if (park!=null && (!IsInstanceValid(park.Root) || !park.Root.IsInsideTree())) park = null;
        if (!nearby)
        {
            EndPitchField();
            if (park?.Root.Visible==true) park.Root.Hide();
            if (!lead && !IsInstanceValid(pitchMoment)) return;
        }
        bool quiet = RallyQuiet();
        TickPitchField(quiet);
        if (!quiet && IsInstanceValid(pitchMoment))
        {
            pitchMoment!.QueueFree();
            pitchMoment = null;
            cheerEnds = 0;
        }
        if (quiet && lead)
        {
            crossingPitch = true;
            RollAcrossCrossing();
        }
        if (!nearby) return;
        if (park==null)
        {
            if (world.GetNodeOrNull<Node3D>("Block_1_0") is not {} block) return;
            park = DressPitchPark(block);
        }
        park.Root.Show();
        SetPitchNumber(park,j.SevenLit);
        park.Thread.Visible = quiet && j.VisitedTownSite(2) && (!j.SevenLit || time<replayThreadUntil) && time>=threadAt;
        park.Sight.Visible = quiet && panel==null && Input.IsKeyPressed(Key.Q);
        var sky = TownPlan.Sky(TownClock);
        park.DrySeat.Visible = sky.Rain>.55f;
        park.Petal.Visible = quiet && sky.Dusk>.65f;
        if (park.Petal.Visible)
        {
            float fall = Mathf.Max(0,1-Mathf.PosMod(TownClock,8)*.3f);
            park.Petal.Position = Mitt + new Vector3(.17f*Mathf.Sin(fall*9),.09f+fall*2,0);
        }
    }

    static void SetPitchNumber(PitchPark park,bool earned)
    {
        park.Number.Visible=earned;
        park.Unlit.Visible=!earned;
    }

    static MeshInstance3D PitchProp(Node3D root, Mesh mesh, Material finish, Vector3 at)
    {
        var part = new MeshInstance3D{Mesh=mesh, MaterialOverride=finish, Position=at,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        root.AddChild(part);
        return part;
    }

    static MeshInstance3D StitchLine(Node3D root, Vector3 a, Vector3 b, float width, Material finish)
    {
        var part = PitchProp(root,new BoxMesh{Size=new(width,width,a.DistanceTo(b))},finish,(a+b)/2);
        part.Quaternion = new Quaternion(Vector3.Forward,(b-a).Normalized());
        return part;
    }

    static PitchPark DressPitchPark(Node3D block)
    {
        var root = new Node3D{Name="OneMorePitch"};
        block.AddChild(root);
        Node3D thread = new(), sight = new(), number = new(){Name="EarnedSeven"}, unlit = new(){Name="UnlitSeven"};
        root.AddChild(thread);
        root.AddChild(sight);
        root.AddChild(number);
        root.AddChild(unlit);
        var amber = Glow(Chalk);
        var coral = Glow(Stitch);
        var mint = Glow(new("88ffde"));
        var leather = new StandardMaterial3D{AlbedoColor=new Color("854635")};
        var cotton = new StandardMaterial3D{AlbedoColor=new Color("f1ebce")};
        var dry = PitchProp(root,new BoxMesh{Size=new(.94f,.009f,.63f)},
            new StandardMaterial3D{AlbedoColor=new Color("e3a06f")},new(151,.632f,-53));
        var petal = PitchProp(root,new BoxMesh{Size=new(.125f,.022f,.065f)},Glow(new("ff9bbf")),Mitt);
        // A folded uniform, the palm of the glove and five curled fingers.
        if(RiversidePitchArt.Enabled)RiversidePitchArt.MountKeepsake(root,Mitt);
        else
        {
            PitchProp(root,new BoxMesh{Size=new(.72f,.046f,.51f)},cotton,Mitt-Vector3.Up*.06f);
            PitchProp(root,new BoxMesh{Size=new(.71f,.38f,.04f)},cotton,new(151,.98f,-52.91f));
        }
        void Digit(Node3D parent, Vector3 center, float height, Material paint)
        {
            var corner = center + new Vector3(.28f,.46f,0)*height;
            StitchLine(parent,corner-Vector3.Right*(height*.56f),corner,height*.11f,paint);
            StitchLine(parent,corner,center+new Vector3(-.14f,-.46f,0)*height,height*.11f,paint);
        }
        Digit(root,new(151,.99f,-52.875f),.31f,coral);
        if(RiversidePitchArt.Enabled)
        {
            RiversidePitchArt.MountSeven(unlit,Seven,cotton);
            RiversidePitchArt.MountSeven(number,Seven,amber);
        }
        else
        {
            Digit(unlit,Seven,1.97f,cotton);
            Digit(number,Seven,1.97f,amber);
            var palm = PitchProp(root,new SphereMesh{Radius=.16f,Height=.32f},leather,Mitt);
            palm.Scale = new(1,.5f,.84f);
        }
        for (int i=-2;i<=2;i++)
        {
            var finger = Mitt+new Vector3(.067f*i,.044f,.05f);
            if(!RiversidePitchArt.Enabled)
                StitchLine(root,finger,finger+new Vector3(.026f*i,.02f,.17f-.033f*Math.Abs(i)),.063f,leather);
            var tip = Mitt+new Vector3(.1f*i,.89f-.057f*i*i,.1f);
            StitchLine(sight,Mitt+new Vector3(.059f*i,.52f,.1f),tip,.047f,mint);
        }
        StitchLine(sight,Mitt+new Vector3(-.14f,.51f,.1f),Mitt+new Vector3(.14f,.51f,.1f),.14f,mint);
        StitchLine(sight,Mound,Mitt,.044f,mint);
        StitchLine(sight,Mitt,Seven,.044f,mint);
        var guide = Actor.Label(sight,"Middle seat   ·   Two quick, one long",2.64f,new("b7ffeb"));
        guide.Position += PitchBench.Point;
        guide.VisibilityRangeBegin = 0;
        // A running stitch continues to the glove even after the pitch fades.
        Vector3 Knot(float t) => SuspendedBall.Lerp(Mitt,t) +
            new Vector3(.27f*Mathf.Sin(t*15),-.72f*Mathf.Sin(t*Mathf.Pi),0);
        for (int i=0;i<26;i++)
            StitchLine(thread,Knot(i/26f),Knot((i+.78f)/26f),.061f,i%3==2?amber:coral);
        foreach (var seat in Enum.GetValues<PitchSeat>())
        {
            var start = new Vector3(149.95f+(int)seat,.55f,-52.615f);
            // The long stitch moves from the first to the third, then second position.
            int longest = seat switch {PitchSeat.Left=>0,PitchSeat.Middle=>2,_=>1};
            for (int k=0;k<3;k++)
            {
                var at = start+Vector3.Right*((k-1)*.18f);
                StitchLine(root,at,at+Vector3.Right*(k==longest?.155f:.069f),.042f,amber);
            }
        }
        return new(root,number,unlit,thread,sight,petal,dry);
    }
}
