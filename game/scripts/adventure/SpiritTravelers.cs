using Godot;

namespace Adventure;

public partial class Expedition
{
    // Each traveler represents one repeating route. FootTraffic only changes
    // copies beyond 64 m, well outside our 44 m drawing distance.
    static readonly FootTraffic[] SpiritRoutes =
    [
        new(false,-7.55f,-43,-13,1.42f,6,19),
        new(false, 7.21f,-108,-16,2.15f,4,38),
        new(true,  7.66f,14,110,1.56f,7,1)
    ];

    static readonly Look[] CourtTravelers =
    [
        new(1,7,3,Pigment:1,Fabric:0,Accent:2,Female:true,Build:Look.Lean),
        new(7,4,1,Pigment:0,Fabric:1,Accent:10,Skin:3),
        new(2,7,0,Pigment:0,Fabric:10,Accent:5,Female:true,Skin:2)
    ];
    static readonly Look[] SandTravelers =
    [
        new(12,9,1,Pigment:11,Fabric:2,Accent:0,Skin:3,Build:Look.Broad),
        new(8,8,2,Pigment:0,Fabric:11,Accent:8,Female:true),
        new(5,5,0,Pigment:1,Fabric:2,Accent:6,Build:Look.Lean)
    ];
    readonly List<Actor> spiritTravelers=new(3);
    readonly float[] travelerPoseAge=new float[3];

    void BuildTravelers()
    {
        spiritTravelers.Clear();
        Array.Clear(travelerPoseAge);
        ResetOuterRoadCompany();
        if(duel || j.Realm is not (1 or 2))return;
        bool court=j.Realm==1;
        var styles=court?CourtTravelers:SandTravelers;
        for(int i=0;i<styles.Length;i++)
        {
            var actor=new Actor(worldActors,court?(i==2?0:1):5,"",look:styles[i]);
            actor.Tag.Hide();
            actor.Root.Hide();
            actor.Rig.WeaponSocket.Hide();
            if(i==1) TravelerBundle(actor,court);
            spiritTravelers.Add(actor);
            actor.Tag.VisibilityRangeEnd=12;
            actor.Tag.FontSize=30;
            actor.Tag.Modulate=new Color("a2ebce");
        }
        BuildOuterRoadCompany(court);
    }

    static void TravelerBundle(Actor actor,bool court)
    {
        // The runner carries a bound dispatch tube, the desert scout a flask.
        var pack=new Node3D{Position=new(0,.26f,.235f),Rotation=new(0,0,court?1.15f:-.42f)};
        actor.Rig.UpperBodyPivot.AddChild(pack);
        float r=court?.096f:.128f, h=court?.69f:.46f;
        var trim=new StandardMaterial3D{AlbedoColor=new Color(court?"d4a354":"475176")};
        var shell=new StandardMaterial3D{AlbedoColor=new Color(court?"9e3631":"d7e2e6")};
        void Band(float y,float radius,float height,Material paint)
        {
            pack.AddChild(new MeshInstance3D{
                Position=Vector3.Up*y,MaterialOverride=paint,
                Mesh=new CylinderMesh {TopRadius=radius,BottomRadius=radius,Height=height,RadialSegments=10}
            });
        }
        Band(0,r,h,shell);
        Band(.44f*h,r+.008f,.066f,trim);
        Band(-.44f*h,r+.008f,.066f,trim);
        if(!court)Band(.58f*h,.055f,.081f,trim);
    }

    void TickTravelers(float dt)
    {
        var p=body.Position;
        float now=WorldTime;
        AdvanceRoadTalk(dt);
        for(int i=0;i<spiritTravelers.Count;i++)
        {
            var actor=spiritTravelers[i];
            roadWalkEligible[i]=false;
            var walk=SpiritRoutes[i];
            var (x,z,step)=walk.At(now-roadPauses[i],p.X,p.Z);
            if(roadTalk==i)step=0;
            // Bend the eastern route away from the north gate's offering lamp.
            if(j.Realm==1 && i==1 && x<10 && x>0)
                x-=4.6f*(1-Mathf.SmoothStep(2,9,Mathf.Abs(z+184)));
            Vector3 spot=new(x,0,z);
            float gap=spot.DistanceSquaredTo(p);
            if(gap>44*44 || Math.Abs(x)>WorldLayout.Limit-1 || Math.Abs(z)>WorldLayout.Limit-1 ||
                (RaidActive && InRaid(spot)) || (practice!=null && spot.LengthSquared()<24*24))
            {
                if(actor.Root.Visible)actor.Root.Hide();
                continue;
            }
            Vector3 axis=walk.AlongX?Vector3.Right:Vector3.Back;
            Vector3 shoulder=(walk.AlongX?Vector3.Back:Vector3.Right)*Math.Sign(walk.Lane);
            var facing=axis*step;
            bool inside=j.Realm==1 ? Math.Max(Math.Abs(x),Math.Abs(z))<192 :
                Math.Abs(x)<192 && z is >-193 and <-110;
            if(step==0)
            {
                // Stop to browse the stalls, watch the opposite gate, or scan
                // the dunes. A nearby player briefly catches their attention.
                facing=inside?-shoulder:shoulder;
                if(j.Realm==2 && !inside)facing=facing.Rotated(Vector3.Up,.76f*MathF.Sin(now*.91f+i));
                if(gap is >.25f and <14 || roadTalk==i)facing=Flat(p-spot);
            }
            float alarm=0;
            foreach(var foe in foes)
            {
                if(foe==practice || foe.Hp<=0)continue;
                var delta=foe.A.Pos-spot;
                float near=Mathf.Clamp(((foe.Heavyweight?13:8)-delta.Length())/4,0,1);
                if(near<=alarm)continue;
                alarm=near;
                facing=Flat(delta);
            }
            spot+=shoulder*(alarm*.8f);
            roadWalkAt[i]=spot;roadWalkEligible[i]=true;
            RoadLeadPose(i,actor,spot,step,gap,alarm);
            // Leave the player silhouette readable when the camera backs into a passerby.
            var chest=spot+Vector3.Up*1.06f;
            var sight=Geometry3D.GetClosestPointToSegment(chest,camera.Position,p+Vector3.Up*1.13f);
            if(chest.DistanceSquaredTo(sight)<.76f)
            {
                if(actor.Root.Visible)actor.Root.Hide();
                continue;
            }
            bool placed=!actor.Root.Visible || actor.Pos.DistanceSquaredTo(spot)>9;
            actor.Pos=spot;
            actor.Root.Rotation=Vector3.Up*Mathf.LerpAngle(actor.Root.Rotation.Y,Facing(facing),
                placed?1:1-MathF.Exp(-dt*8));
            if(placed)
            {
                actor.Root.Show();
                actor.Root.ResetPhysicsInterpolation();
            }
            travelerPoseAge[i]+=dt;
            if(!placed && gap>16*16 && travelerPoseAge[i]<.09f) continue;
            actor.LocalMotion=(axis*step*walk.Speed).Rotated(Vector3.Up,-actor.Root.Rotation.Y);
            actor.Pose(now+i*1.75f,travelerPoseAge[i],step!=0,alarm>.34f);
            travelerPoseAge[i]=0;
        }
        TickOuterRoadCompany(dt);
    }
}
