using BleachRpg.GodotGame.Audio;
using Godot;

namespace Adventure;

public partial class Expedition
{
    // One local scene at a time. Binding every tween to a descendant of
    // the district also retires delayed claps if the player flies away.
    Node3D StartPitchMoment(Node3D owner, float duration)
    {
        if (IsInstanceValid(pitchMoment)) pitchMoment!.QueueFree();
        cheerEnds = replayThreadUntil = 0;
        var root = pitchMoment = new Node3D();
        owner.AddChild(root);
        var life = root.CreateTween();
        life.TweenInterval(duration);
        life.TweenCallback(Callable.From(root.QueueFree));
        return root;
    }

    static Node3D SignedBall(Node3D root)
    {
        var ball = PitchProp(root,new SphereMesh{Radius=.154f,Height=.308f,RadialSegments=14,Rings=8},
            Glow(new("ffe8bf")),Vector3.Zero);
        var seam = new StandardMaterial3D{AlbedoColor=new Color("b02d37")};
        foreach (int side in new[]{-1,1})
            PitchProp(ball,new TorusMesh{InnerRadius=.122f,OuterRadius=.143f,Rings=18,RingSegments=6},
                seam,Vector3.Up*(side*.075f)).RotationDegrees = new(0,0,26);
        return ball;
    }

    void PitchClap(Node3D root, Vector3 point, int beat)
    {
        bool last = beat==2;
        audio.Play(AnimeSfxKind.HitImpact,last?.55f:beat==1?.8f:.72f,-9);
        var ring = PitchProp(root,new TorusMesh{InnerRadius=.93f,OuterRadius=1},Glow(last?Stitch:Chalk),point);
        ring.Scale = Vector3.One*.13f;
        var t = ring.CreateTween();
        t.TweenProperty(ring,"scale",Vector3.One*(last?3.1f:1.7f),last?1.1f:.48f);
        t.TweenCallback(Callable.From(ring.QueueFree));
    }

    void PitchRhythm(Node3D root, Vector3 point, float pause, bool festival=false)
    {
        var rhythm = root.CreateTween();
        rhythm.TweenInterval(pause);
        for (int i=0;i<3;i++)
        {
            int beat = i;
            rhythm.TweenCallback(Callable.From(()=>{
                PitchClap(root,point,beat);
                if (!festival) return;
                var flash = PitchProp(root,new SphereMesh{Radius=.36f,Height=.91f},Glow(Chalk),point);
                var t = flash.CreateTween();
                t.TweenInterval(beat==2?.8f:.13f);
                t.TweenCallback(Callable.From(flash.QueueFree));
            }));
            rhythm.TweenInterval(i==0?.24f:.48f);
        }
    }

    void RollAcrossCrossing()
    {
        var root = StartPitchMoment(worldActors,4.1f);
        var ball = SignedBall(root);
        var motion = ball.CreateTween();
        float x = Mathf.Max(5,body.Position.X+1);
        motion.TweenMethod(Callable.From<float>(t=>{
            ball.Position = new(x+8*t,.16f+.16f*t,5.9f-.69f*t);
            ball.Rotation = Vector3.Forward*(t*44);
        }),0f,1f,1.9f);
        for (int i=0;i<3;i++)
        {
            int beat = i;
            motion.TweenCallback(Callable.From(()=>PitchClap(root,ball.Position,beat)));
            motion.TweenProperty(ball,"position",new Vector3(x+8,.49f,5.66f),.13f);
            motion.TweenProperty(ball,"position",new Vector3(x+8,.16f,5.21f),.16f);
        }
        motion.TweenProperty(ball,"scale",Vector3.One*.01f,.46f);
    }

    void PlayTownMoment(int site)
    {
        var center = StampSites[site].Point;
        var cell = WorldLayout.CellAt(center.X,center.Z);
        if (world.GetNodeOrNull<Node3D>($"Block_{cell.X}_{cell.Z}") is not {} district) return;
        var root = StartPitchMoment(district,6);
        if (site==1)
        {
            // Center lamp on the last string over the drum.
            yaw = Facing(Flat(new Vector3(-36,0,-105)-body.Position));
            pitch = -.11f;
            PitchRhythm(root,new(-36,3.98f,-105),.18f,true);
            return;
        }
        if (site==2)
        {
            yaw = Facing(Flat(Mound.Lerp(Mitt,.28f)-body.Position));
            pitch = .13f;
            threadAt = time+.91f;
            replayThreadUntil = time+18;
            audio.Play(AnimeSfxKind.ShunpoZip,1.36f,-8);
            var ball = SignedBall(root);
            var motion = ball.CreateTween();
            motion.TweenMethod(Callable.From<float>(t=>{
                ball.Position = (center+new Vector3(-.46f,1.58f,0)).Lerp(SuspendedBall,t)
                    +Vector3.Up*(4*t*(1-t));
                ball.Rotation = Vector3.Right*(t*16);
            }),0f,1f,.91f);
            motion.TweenInterval(3.3f);
            motion.TweenProperty(ball,"scale",Vector3.One*.01f,.64f);
            PitchRhythm(root,Mitt,1.18f);
            return;
        }
        audio.Play(AnimeSfxKind.KidoChime,.9f,-8);
        for (int i=0;i<12;i++)
        {
            int index = i;
            var petal = PitchProp(root,new BoxMesh{Size=new(.175f,.043f,.105f)},Glow(new("ff88ac")),center);
            var motion = petal.CreateTween();
            motion.TweenMethod(Callable.From<float>(t=>{
                float a=index*2.4f+t*4;
                petal.Position=center+new Vector3(Mathf.Sin(a)+t*8,1+Mathf.Sin(t*Mathf.Pi)*(2+index*.17f),Mathf.Cos(a)*1.5f);
                petal.Rotation=new(a,2*a,0);
            }),0f,1f,2.1f+.11f*i);
            motion.TweenCallback(Callable.From(petal.QueueFree));
        }
    }

    void ReturnSignedBall()
    {
        if (park==null) return;
        yaw = Facing(Flat(Mound-body.Position));
        pitch = .25f;
        threadAt = time+8;
        var root = StartPitchMoment(park.Root,8);
        var ball = SignedBall(root);
        var path = ball.CreateTween();
        var start = Mitt+new Vector3(0,.22f,.24f);
        path.TweenMethod(Callable.From<float>(t=>{
            ball.Position = start.Lerp(Mound+Vector3.Up*.154f,t) -
                Vector3.Up*(.66f*(1-t)*Mathf.Min(1,t*11));
            ball.Quaternion = new Quaternion(Vector3.Up.Cross(Mound-Mitt).Normalized(),t*140);
        }),0f,1f,3.8f);
        var chalk = Glow(Chalk);
        for (int step=1;step<=20;step++)
        {
            float t = step/21f;
            foreach (int s in new[]{-1,1})
            {
                var offset = new Vector3(.57f*s+(step%2==0?.12f:-.12f),0,0);
                var mark = PitchProp(root,new BoxMesh{Size=new(.16f,.018f,.41f)},chalk,
                    PitchBench.Point.Lerp(Mound,t) with {Y=.119f});
                mark.Position += offset;
                mark.Rotation = Vector3.Up*Facing(Mound-Mitt);
                mark.Scale = Vector3.One*(s>0?.57f:1);
                mark.Hide();
                var prints = mark.CreateTween();
                prints.TweenInterval(t*3.8f);
                prints.TweenCallback(Callable.From(mark.Show));
            }
        }
    }

    void PlayFamilyCheer()
    {
        if (park==null) return;
        var root = StartPitchMoment(park.Root,6);
        yaw = Facing(Flat(Mitt+Vector3.Right*1.3f-body.Position));
        pitch = .075f;
        cheerEnds = time+5.8f;
        PitchRhythm(root,Mitt,.22f);
        var reply = root.CreateTween();
        reply.TweenInterval(1.28f);
        reply.TweenCallback(Callable.From(()=>audio.Play(AnimeSfxKind.KidoChime,1.25f,-6)));
    }

    // Borrow the conversational pair for a few seconds. A fight or leaving
    // the park hands both rigs straight back to the street schedule.
    bool TickPitchFamily(float dt)
    {
        if (time>=cheerEnds || body.Position.DistanceSquaredTo(Mitt)>18*18 || !RallyQuiet())
        {
            if (gathering=="Pitch")
            {
                cheerEnds=0;
                foreach (var actor in friends) actor.Root.Hide();
                gathering="";
            }
            return false;
        }
        float age = 5.8f-(cheerEnds-time);
        for (int i=0;i<2;i++)
        {
            bool sister = i==0;
            var actor = friends[i];
            bool visible = !sister || age is >1.26f and <5.26f;
            bool place = gathering!="Pitch" || !actor.Root.Visible;
            actor.Root.Visible = visible;
            if (!visible) continue;
            actor.Pos = sister ? Mitt+new Vector3(0,.18f,.02f) : PitchBench.Point+new Vector3(2.9f,0,.91f);
            actor.Root.Rotation = Vector3.Up * Facing(sister ? new(2,0,1) : new(-2,0,-.7f));
            actor.LocalMotion = Vector3.Zero;
            actor.Pose(WorldTime,dt,false);
            actor.PitchWave(age,sister);
            if (place) actor.Root.ResetPhysicsInterpolation();
        }
        gathering = "Pitch";
        return true;
    }
}

internal sealed partial class Actor
{
    internal void PitchWave(float age, bool sister)
    {
        if (!sister) head.Rotation = Vector3.Right*Mathf.Lerp(-.46f,.31f,Mathf.SmoothStep(1.2f,1.86f,age));
        float raise = sister ? 1 : Mathf.SmoothStep(2.38f,2.91f,age);
        float sweep = .24f*Mathf.Sin(age*7);
        var arm = Rig.RightArmPivot;
        arm.Rotation = arm.Rotation.Lerp(new(1.51f,0,1.71f+sweep),raise);
        elbows[1].Rotation = elbows[1].Rotation.Lerp(new(1.21f,0,.13f+sweep),raise);
        DriveSkeleton(0);
    }
}
