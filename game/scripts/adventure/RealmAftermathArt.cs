using Godot;

namespace Adventure;

public partial class Expedition
{
    readonly List<Node3D> aftermathProps=[];
    readonly List<(int Row,Node3D Root,Label3D Hint)> ribWinds=[];
    int shadowRow=-1;
    Actor? trailGuide;

    static Vector3 ShadowPoint(int row,int side)
    {
        var (x,z)=RibShadows.Spot(row,side);
        return new(x,0,z);
    }

    void ResetRealmAftermath()
    {
        aftermathProps.Clear();
        ribWinds.Clear();
        shadowRow=-1;
        trailGuide=null;
    }

    // Match the existing trail markers' visibility and world lifetime. All
    // additions are cosmetic. No new body, patrol, shared state or encounter.
    void BuildRealmAftermath()
    {
        foreach (var old in aftermathProps) old.QueueFree();
        ResetRealmAftermath();
        Node3D At(Vector3 place)
        {
            var root = new Node3D{Position=place,Visible=false};
            worldActors.AddChild(root);
            aftermathProps.Add(root);
            return root;
        }
        var light=Glow(VisitColour);
        var bone=new StandardMaterial3D{AlbedoColor=new Color("eee6ce")};
        void Guide(Node3D root,int origin,string name,Look outfit)
        {
            trailGuide=new Actor(root,origin,name,look:outfit);
            trailGuide.Pos=new(-2.5f,0,0);
            trailGuide.Rig.WeaponSocket.Hide();
            trailGuide.Tag.VisibilityRangeEnd=14;
        }
        static void Shape(Node3D root,Mesh mesh,Material finish,Vector3 offset,float roll=0)
        {
            root.AddChild(new MeshInstance3D{Mesh=mesh,MaterialOverride=finish,Position=offset,
                Rotation=Vector3.Back*roll,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
        if (j.Realm==1)
        {
            if (j.Dispatch==DispatchCase.Unread) return;
            var rack=At(DyeRack.Point);
            Actor.Label(rack,"Watch cloth   ·   Dye Wharf",2.4f,VisitColour).VisibilityRangeEnd=21;
            for (int i=-1;i<=1;i++)
                Shape(rack,new BoxMesh{Size=new(.3f,.3f,.06f)},light,new(.62f*i,1.45f,.35f),Mathf.Pi/4);
            if (j.Dispatch is not (DispatchCase.Posted or DispatchCase.Confidential)) return;
            bool posted=j.Dispatch==DispatchCase.Posted;
            var gate=At(RealmVisits.For(1)[2].Point);
            Guide(gate,1,posted?"Relief captain":"Watch courier",
                posted?new Look(1,4,0,Build:Look.Broad):new Look(8,7,1,Fabric:4,Female:true));
            Shape(gate,new BoxMesh{Size=new(.09f,4,.09f)},bone,new(1.51f,2,0));
            var silk=new StandardMaterial3D{AlbedoColor=new Color(posted?"ac4234":"3d4c96")};
            Shape(gate,new BoxMesh{Size=new(1,2.23f,.05f)},silk,new(2,2.76f,0));
            for (int i=-1;i<=1;i++)
                Shape(gate,new BoxMesh{Size=new(.36f,.36f,.082f)},posted?light:bone,new(2,2.76f+i*.64f,0),Mathf.Pi/4);
            return;
        }
        if (j.Scouts==ScoutPack.Tracked)
        {
            for (int row=0;row<RibShadows.Count;row++)
            foreach (int side in new[]{-1,1})
            {
                bool safe=side==RibShadows.SafeSide(row);
                var root=At(ShadowPoint(row,side));
                var sand=safe?light:Glow(new("edb478"));
                Shape(root,new CylinderMesh{TopRadius=1.6f,BottomRadius=1.6f,Height=.024f},
                    new StandardMaterial3D{AlbedoColor=new Color("454160")},Vector3.Up*.023f);
                Shape(root,new TorusMesh{InnerRadius=1.52f,OuterRadius=1.6f},sand,Vector3.Up*.058f);
                root.AddChild(new CpuParticles3D{
                    Amount=48,Lifetime=1.25f,Preprocess=1.25f,Position=Vector3.Up*(safe?2.6f:.11f),
                    EmissionShape=CpuParticles3D.EmissionShapeEnum.Box,EmissionBoxExtents=new(.88f,.03f,.88f),
                    Direction=safe?Vector3.Down:Vector3.Up,Gravity=Vector3.Zero,Spread=7,
                    InitialVelocityMin=1.9f,InitialVelocityMax=2.15f,
                    Mesh=new BoxMesh{Size=new(.039f,.17f,.039f),Material=sand}
                });
                var hint=Actor.Label(root,safe?"Falling sand   ·   Shelter":"Rising sand   ·   Hunter",2.83f,VisitColour);
                hint.VisibilityRangeBegin=0;
                ribWinds.Add((row,root,hint));
            }
        }
        if (j.Scouts==ScoutPack.Sheltered)
            Guide(At(LastShadow),5,"Stranded scout",new Look(12,8,2,Pigment:2,Fabric:2,Accent:0,Mark:4));
        if (j.Scouts is not (ScoutPack.Decoy or ScoutPack.Defended)) return;
        bool decoy=j.Scouts==ScoutPack.Decoy;
        var home=At(MoonTrail.Point);
        Guide(home,5,"Pack scout",new Look(12,8,2,Pigment:2,Fabric:2,Accent:0,Mark:4));
        Actor.Label(home,decoy?"Moonwell   ·   Echo cairns":"Moonwell   ·   Fang path",2.05f,VisitColour);
        void Mark(Node3D root,Vector3 offset)
        {
            if (decoy)
            {
                for (int i=0;i<3;i++)
                {
                    float r=.41f-i*.084f;
                    Shape(root,new CylinderMesh{TopRadius=r*.89f,BottomRadius=r,Height=.27f,RadialSegments=6},
                        i==2?light:bone,offset+Vector3.Up*(.14f+i*.27f));
                }
            }
            else foreach (int s in new[]{-1,1})
                Shape(root,new CylinderMesh{TopRadius=.02f,BottomRadius=.2f,Height=1.08f,RadialSegments=6},
                    bone,offset+new Vector3(s*.31f,.5f,0),-s*.25f);
        }
        for (int i=0;i<5;i++)
            foreach (int side in new[]{-1,1}) Mark(home,new(side*2,0,-i*2.38f));
        Mark(At(LastShadow),Vector3.Zero);
        Mark(At(RealmVisits.For(2)[1].Point),Vector3.Right*1.7f);
    }

    void TickRealmAftermath(float dt)
    {
        if (ribWinds.Count==0)
        {
            foreach (var root in aftermathProps)
                root.Visible=body.Position.DistanceSquaredTo(root.Position)<68*68;
            if (trailGuide!=null && trailGuide.Root.IsVisibleInTree())
            {
                trailGuide.Root.Rotation=Vector3.Up*Facing(body.Position-trailGuide.Root.GlobalPosition);
                trailGuide.Pose(WorldTime,dt,false);
            }
            return;
        }
        bool walking=shadowRow>=0 && panel==null && CanExploreAftermath();
        foreach (var wind in ribWinds)
        {
            wind.Root.Visible=walking && wind.Row==shadowRow && body.Position.DistanceSquaredTo(wind.Root.Position)<42*42;
            wind.Hint.Visible=Input.IsKeyPressed(Key.Q);
        }
        if (!walking) return;
        var p=body.Position;
        int step=RibShadows.Step(shadowRow,p.X,p.Y,p.Z);
        if (step==0) return;
        if (step<0)
        {
            shadowRow=-1;
            Notify("The hunter heard you. Return to the ribs crystal to retry.");
            return;
        }
        Pulse(p,1,VisitColour);
        if (++shadowRow<RibShadows.Count)
        {
            Notify($"Scouts sheltered   ·   {shadowRow} / 3");
            return;
        }
        if (!j.GuidePack(ScoutPack.Sheltered)) return;
        BuildRealmAftermath();
        Notify("E   ·   The last shadow. Decide how to face the hunter.");
        SaveJourney();
    }
}
