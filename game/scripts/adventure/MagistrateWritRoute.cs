using Godot;
namespace Adventure;

public partial class Expedition
{
    // An optional solo lesson on the existing Seal Magistrate. Every mark
    // is the original attack's actual paid cast-origin commitment. Nothing
    // here chooses a new target, creates an attack or modifies its damage.
    internal static readonly bool MagistrateWritRouteEnabled=
        OS.GetCmdlineUserArgs().Contains("--magistrate-writ-route");
    enum MagistrateWritStage
    {
        None,PaidFirst,First,AfterFirst,PaidSecond,Second,AfterSecond,PaidThird,Third,Rest
    }
    sealed partial class Foe
    {
        public MagistrateWritStage WritRoute;
        public bool WritRouteUsed;
        public Vector3 WritFirst,WritSecond,WritPaidOrigin,WritPrevious;
        public float WritPaidAt,WritDistance,WritRestUntil;
        public Node3D? WritMemory;
        public Label3D? WritMemoryText;
        public void ClearMagistrateWrit(bool reset=false)
        {
            if(GodotObject.IsInstanceValid(WritMemory)){WritMemory!.Hide();WritMemory.QueueFree();}
            WritMemory=null;WritMemoryText=null;WritRoute=MagistrateWritStage.None;
            WritFirst=WritSecond=WritPaidOrigin=WritPrevious=Vector3.Zero;
            WritPaidAt=WritDistance=WritRestUntil=0;
            if(reset)WritRouteUsed=false;
        }
    }
    static bool WritCommitted(MagistrateWritStage stage)=>stage is
        MagistrateWritStage.First or MagistrateWritStage.Second or MagistrateWritStage.Third;
    static bool WritPaid(MagistrateWritStage stage)=>stage is
        MagistrateWritStage.PaidFirst or MagistrateWritStage.PaidSecond or MagistrateWritStage.PaidThird;
    static int WritBeat(MagistrateWritStage stage)=>stage switch{
        MagistrateWritStage.PaidFirst or MagistrateWritStage.First or MagistrateWritStage.AfterFirst=>1,
        MagistrateWritStage.PaidSecond or MagistrateWritStage.Second or MagistrateWritStage.AfterSecond=>2,
        MagistrateWritStage.PaidThird or MagistrateWritStage.Third or MagistrateWritStage.Rest=>3,_=>0};
    bool MagistrateWritOwner(Foe f)=>MagistrateWritRouteEnabled&&ContractActive&&f.ContractKind==6&&
        f.Hp>0&&life>0&&!Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1&&!Guest&&
        !duel&&!inDojo&&!j.OpeningActive&&!Participating&&!RaidActive&&!WarActive&&
        !contractEscort&&scoutEscort==null&&writDuty==null&&!contractRetry&&
        foes.Count(other=>other.ContractKind>=0&&other.Hp>0)==1&&
        Engaged(f)&&f.Home.DistanceTo(body.Position)<=ContractRange;
    bool MagistrateWritGround=>body.IsOnFloor()&&!InFlight&&!Flying&&!AirWalking&&!WallRunning;
    bool MagistrateWritClear(Foe f)=>MagistrateWritOwner(f)&&MagistrateWritGround&&
        !Released&&ClearTownPath(f.A.Pos,body.Position);

    // Called only by the ordinary paid core input's confirmed primary hit,
    // after actual HP loss. No elective beam/clash, technique, collateral,
    // rejected target, guard or free input can manufacture a cast origin.
    void MagistrateWritPaid(Foe f,Vector3 origin)
    {
        if(!MagistrateWritClear(f)||f.Windup>0||f.WritRoute==MagistrateWritStage.Rest)return;
        var stage=f.WritRoute;
        if(stage==MagistrateWritStage.None)
        {
            if(f.WritRouteUsed)return;
            f.WritRoute=MagistrateWritStage.PaidFirst;
        }
        else if(stage==MagistrateWritStage.AfterFirst)
        {
            float distance=Flat(origin-f.WritFirst).Length();
            if(distance is <3.65f or >5.8f){f.ClearMagistrateWrit();return;}
            f.WritRoute=MagistrateWritStage.PaidSecond;
        }
        else if(stage==MagistrateWritStage.AfterSecond)
        {
            if(Flat(origin-f.WritFirst).Length()>.65f||Flat(origin-f.WritSecond).Length()<=3.05f)
            {f.ClearMagistrateWrit();return;}
            f.WritRoute=MagistrateWritStage.PaidThird;
        }
        else {f.ClearMagistrateWrit();return;}
        f.WritPaidOrigin=origin;f.WritPaidAt=time;
    }

    void MagistrateWritCommitted(Foe f)
    {
        if(f.WritRoute==MagistrateWritStage.None)return;
        if(!WritPaid(f.WritRoute)||!MagistrateWritClear(f)||time-f.WritPaidAt>3f||
            Flat(f.ContractCenter-f.WritPaidOrigin).Length()>.025f||
            Mathf.Abs(f.ContractCenter.Y-f.WritPaidOrigin.Y)>.25f||
            !ContractThreat(f,body.Position))
        {f.ClearMagistrateWrit();return;}
        if(f.WritRoute==MagistrateWritStage.PaidFirst)
        {
            f.WritRoute=MagistrateWritStage.First;f.WritRouteUsed=true;f.WritFirst=f.ContractCenter;
        }
        else if(f.WritRoute==MagistrateWritStage.PaidSecond)
        {
            f.WritRoute=MagistrateWritStage.Second;f.WritSecond=f.ContractCenter;
        }
        else
        {
            f.WritRoute=MagistrateWritStage.Third;
            // The first spent imprint is now the actual third warning:
            // remove the old guidance rather than painting a false safe ring.
            if(GodotObject.IsInstanceValid(f.WritMemory)){f.WritMemory!.Hide();f.WritMemory.QueueFree();}
            f.WritMemory=null;f.WritMemoryText=null;
        }
        f.WritPrevious=body.Position;f.WritDistance=0;
    }

    void TickMagistrateWrit(Foe f)
    {
        if(f.WritRoute==MagistrateWritStage.None||f.WritRoute==MagistrateWritStage.Rest)return;
        if(!MagistrateWritClear(f)||WritPaid(f.WritRoute)&&time-f.WritPaidAt>3f||
            WritCommitted(f.WritRoute)&&(f.Windup<=0||f.Warning==null))
        {f.ClearMagistrateWrit();return;}
        if(!WritCommitted(f.WritRoute))return;
        var step=body.Position-f.WritPrevious;
        if(step.Length()>1.05f)
        {f.ClearMagistrateWrit();return;}
        f.WritPrevious=body.Position;f.WritDistance+=Flat(step).Length();
    }

    void MagistrateWritResolved(Foe f,Vector3 origin,bool struck,float before)
    {
        if(!WritCommitted(f.WritRoute))return;
        var stage=f.WritRoute;
        // The original warning/impact is already resolved. Cover, guard,
        // flight, iframes, a discontinuous jump, or being initially outside
        // cannot stand in for real continuous grounded displacement.
        float gap=Flat(body.Position-f.ContractCenter).Length();
        bool moved=MagistrateWritClear(f)&&!struck&&!ContractThreat(f,body.Position)&&
            life>=before&&f.WritDistance>=3f&&ClearTownPath(origin,body.Position)&&
            !guard&&dodge<=0&&time>=evadeUntil&&!(counterTarget==f&&perfectUntil>time);
        bool proof=moved&&(stage switch{
            MagistrateWritStage.First=>gap is >=3.25f and <=5.8f,
            MagistrateWritStage.Second=>Flat(body.Position-f.WritFirst).Length()<=.65f,
            MagistrateWritStage.Third=>gap>3.05f,_=>false});
        if(!proof){f.ClearMagistrateWrit();return;}
        if(stage==MagistrateWritStage.First)
        {
            f.WritRoute=MagistrateWritStage.AfterFirst;
            // This marker represents an actually resolved spent mark, not
            // new terrain or a new combat actor. Top-level child follows
            // foe lifetime but not its moving transform.
            var root=new Node3D{Name="SpentMagistrateWrit",TopLevel=true};
            f.A.Root.AddChild(root);
            root.GlobalPosition=f.WritFirst+Vector3.Up*.08f;f.WritMemory=root;
            root.AddChild(new MeshInstance3D{Mesh=new TorusMesh{InnerRadius=.48f,OuterRadius=.55f,Rings=32,RingSegments=8},
                MaterialOverride=Glow(new Color("d3b6f4")),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
            for(int i=0;i<4;i++)
            {
                var axis=Vector3.Forward.Rotated(Vector3.Up,i*Mathf.Pi*.5f);
                root.AddChild(new MeshInstance3D{Position=axis*.38f+Vector3.Up*.025f,
                    RotationDegrees=new(0,45+i*90,0),Mesh=new BoxMesh{Size=new(.09f,.06f,.09f)},
                    MaterialOverride=Glow(new Color("f0d7ae")),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
            }
            f.WritMemoryText=Actor.Label(root,"SPENT WRIT · RETURN",.52f,new Color("e6cdfd"));
            f.WritMemoryText.VisibilityRangeBegin=0;f.WritMemoryText.VisibilityRangeEnd=22;
            Notify("First writ read · Cast from a different position");
            return;
        }
        if(stage==MagistrateWritStage.Second)
        {
            f.WritRoute=MagistrateWritStage.AfterSecond;
            if(GodotObject.IsInstanceValid(f.WritMemoryText))f.WritMemoryText!.Text="SPENT WRIT · CAST HERE";
            Notify("Second writ read · Cast here, then leave the last seal");
            return;
        }
        f.WritRoute=MagistrateWritStage.Rest;f.WritRestUntil=time+f.Delay;
        Notify("Three writs read · Attack during the original recovery");
    }

    bool TickMagistrateWritRest(Foe f,float dt)
    {
        if(f.WritRoute!=MagistrateWritStage.Rest)return false;
        if(!MagistrateWritOwner(f)||f.Delay<=dt||time>=f.WritRestUntil)
        {f.ClearMagistrateWrit();return false;}
        // No new vulnerability or delay; use precisely the original
        // recovery on the fully proven route. Actual attacks remain valid.
        f.Delay-=dt;f.A.LocalMotion=Vector3.Zero;
        f.A.Tag.Text=$"WRITS READ · OPEN {f.WritRestUntil-time:0.0}s";
        f.A.Pose(time,dt,false);return true;
    }

    string? MagistrateWritHint()
    {
        var f=foes.Find(f=>f.ContractKind==6&&f.Hp>0&&f.WritRoute!=MagistrateWritStage.None&&
            MagistrateWritOwner(f)&&ClearTownPath(f.A.Pos,body.Position));
        if(f==null)return null;
        var stage=f.WritRoute;
        if(WritCommitted(stage)&&f.Windup>0)
        {
            string instruction=stage==MagistrateWritStage.Second?"Return to spent writ":
                ContractThreat(f,body.Position)?"Leave the seal":"Hold clear";
            return $"Seal Magistrate · Writ {WritBeat(stage)}/3 · {instruction} · {f.Windup:0.0}s";
        }
        return stage switch{
            MagistrateWritStage.AfterFirst=>"Seal Magistrate · Cast 3.65–5.8 m from spent writ",
            MagistrateWritStage.AfterSecond=>"Seal Magistrate · Cast at spent writ",
            MagistrateWritStage.Rest when f.WritRestUntil>time=>$"Seal Magistrate · Writs read · Attack now · {f.WritRestUntil-time:0.0}s",
            _=>null};
    }
}
