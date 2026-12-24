using Godot;
namespace Adventure;

public partial class Expedition
{
    // One opt-in post-Lattice phrase per actual solo encounter. These are
    // ordinary authored attacks; only the final existing move can be chosen
    // by the player's three preceding witnessed geometric escapes.
    internal static readonly bool WardenFourGatesEnabled=
        OS.GetCmdlineUserArgs().Contains("--warden-four-gates");
    enum WardenGateStage
    {
        None,Lane,AfterLane,Cross,AfterCross,Fall,AfterFall,Final,Opened
    }
    sealed partial class Foe
    {
        public WardenGateStage FourGates;
        public bool FourGatesUsed;
        public Node3D? FourGatesMark;
        public MeshInstance3D[] FourGateGlyphs=[];
        public float FourGatesRest;
        public void ClearFourGates(bool reset=false)
        {
            if(GodotObject.IsInstanceValid(FourGatesMark)){FourGatesMark!.Hide();FourGatesMark.QueueFree();}
            FourGatesMark=null;
            FourGateGlyphs=[];FourGates=WardenGateStage.None;FourGatesRest=0;
            if(reset)FourGatesUsed=false;
        }
    }
    bool FourGatesOwner(Foe f)=>WardenFourGatesEnabled&&j.Realm==1&&f==Guardian&&
        !Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1&&!duel&&!inDojo&&!j.OpeningActive&&
        !ContractActive&&!RaidActive&&!WarActive&&!Participating&&f.Hp>0&&life>0&&
        f.SignatureUntil==0&&f.Hp<=SignatureProgress.Gate(f.Max)&&Engaged(f);
    bool FourGatesPlayerGround=>body.IsOnFloor()&&!InFlight&&!Flying&&!AirWalking&&!WallRunning&&body.Position.Y<.8f;
    bool FourGatesBossGround(Foe f)=>!f.A.InAir&&!f.A.Flying&&f.A.Pos.Y<.8f;
    bool FourGatesUnprotected()=>FourGatesPlayerGround&&!guard&&dodge<=0&&time>=evadeUntil&&
        !(counterTarget==Guardian&&perfectUntil>time);
    static int FourGateIndex(WardenGateStage phase)=>phase switch{
        WardenGateStage.Lane or WardenGateStage.AfterLane=>0,
        WardenGateStage.Cross or WardenGateStage.AfterCross=>1,
        WardenGateStage.Fall or WardenGateStage.AfterFall=>2,
        WardenGateStage.Final or WardenGateStage.Opened=>3,_=>-1};
    static bool FourGateCommitted(WardenGateStage phase)=>phase is
        WardenGateStage.Lane or WardenGateStage.Cross or WardenGateStage.Fall or WardenGateStage.Final;

    void PaintFourGates(Foe f)
    {
        // Gold/violet four-beat notation above the Warden's shoulder line;
        // never red/mint ground cues or a misleading secondary danger shape.
        if(f.FourGatesMark==null)
        {
            var root=new Node3D{Name="WardenFourGates",Position=new(0,2.72f,0)};
            f.A.Root.AddChild(root);f.FourGatesMark=root;
            f.FourGateGlyphs=new MeshInstance3D[4];
            for(int i=0;i<4;i++)
            {
                var mark=new MeshInstance3D{Name="Gate"+(i+1),
                    Mesh=new BoxMesh{Size=new(.14f,.14f,.085f)},
                    Position=new((i-1.5f)*.225f,0,0),RotationDegrees=new(0,0,45),
                    MaterialOverride=Glow(new Color("746896")),
                    CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
                root.AddChild(mark);f.FourGateGlyphs[i]=mark;
            }
        }
        int beat=FourGateIndex(f.FourGates);
        bool resolved=!FourGateCommitted(f.FourGates);
        for(int i=0;i<4;i++)
        {
            var node=f.FourGateGlyphs[i];
            bool spent=i<beat||i==beat&&resolved;
            var tint=new Color(spent?"e4cf9a":i==beat?"ffc66f":"746896");
            var mat=(StandardMaterial3D)node.MaterialOverride;
            mat.AlbedoColor=mat.Emission=tint;
            node.Scale=Vector3.One*(i==beat&&!resolved?1.4f:spent?.76f:1);
        }
    }

    // Interruption cancels only the optional lesson. The already committed
    // warning/attack, release priority, health and ordinary recovery stay.
    void CancelInvalidFourGates(Foe f)
    {
        if(f.FourGates==WardenGateStage.None)return;
        if(!FourGatesOwner(f)||!FourGatesPlayerGround||Released||
            !ClearTownPath(f.A.Pos,body.Position)||
            FourGateCommitted(f.FourGates)&&(f.Windup<=0||f.Warning==null)||
            f.FourGates!=WardenGateStage.Fall&&!FourGatesBossGround(f))
            f.ClearFourGates();
    }

    // The existing Mind retains release / sustained guard / airborne
    // priorities. A validated phase only requests its final ground answer.
    GuardianMove? FourGatesFinalAnswer(Foe f,float gap,bool dive)
    {
        if(f.FourGates!=WardenGateStage.AfterFall)return null;
        if(!FourGatesOwner(f)||!FourGatesPlayerGround||!FourGatesBossGround(f)||
            dive||Released||guard||f.Mind.Blocking>=.45f||gap>8.5f||gap<1.2f||
            !ClearTownPath(f.A.Pos,body.Position))
        {f.ClearFourGates();return null;}
        return gap<3.6f?GuardianMove.DrawCut:GuardianMove.Binding;
    }

    void FourGatesCommitted(Foe f,GuardianAttack attack,GuardianMove? requested,float gap)
    {
        if(!FourGatesOwner(f))return;
        var stage=f.FourGates;
        if(stage==WardenGateStage.None)
        {
            // The original cross answer needs a genuine late midrange
            // FlashCut; its third-turn Skyfall priority is preserved.
            if(f.FourGatesUsed||attack.Move!=GuardianMove.FlashCut||f.Mind.Turns%3!=1||
                gap<3.6f||gap>=6f||!FourGatesPlayerGround||!FourGatesBossGround(f)||
                Released||guard||!ClearTownPath(f.A.Pos,body.Position))return;
            f.FourGatesUsed=true;f.FourGates=WardenGateStage.Lane;
        }
        else if(stage==WardenGateStage.AfterLane&&attack.Move==GuardianMove.CrossCut)
            f.FourGates=WardenGateStage.Cross;
        else if(stage==WardenGateStage.AfterCross&&attack.Move==GuardianMove.Skyfall)
            f.FourGates=WardenGateStage.Fall;
        else if(stage==WardenGateStage.AfterFall&&requested.HasValue&&attack.Move==requested.Value)
            f.FourGates=WardenGateStage.Final;
        else {f.ClearFourGates();return;}
        PaintFourGates(f);
    }

    void FourGatesResolved(Foe f,bool inMark,bool visible,bool avoided,bool freshParry)
    {
        if(!FourGateCommitted(f.FourGates))return;
        // Count only actual accepted physics and committed warning geometry.
        // Safe cover, iframe, guard, jump and release still work normally,
        // but do not count as the four-gate movement lesson.
        var stage=f.FourGates;
        var attack=f.AttackPlan;
        var offset=body.Position-f.Mark;
        float across=Mathf.Abs(offset.Dot(f.StrikeAxis.Cross(Vector3.Up)));
        float along=Mathf.Abs(offset.Dot(f.StrikeAxis));
        bool clear=FourGatesOwner(f)&&FourGatesPlayerGround&&FourGatesBossGround(f)&&
            avoided&&visible&&ClearTownPath(f.Takeoff,body.Position);
        bool geometric=clear&&!inMark&&FourGatesUnprotected()&&Mathf.Abs(offset.Y)<=attack.Height;
        bool succeeds=stage switch
        {
            WardenGateStage.Lane=>geometric&&attack.Move==GuardianMove.FlashCut&&
                across>attack.Width&&along<=attack.Depth,
            WardenGateStage.Cross=>geometric&&attack.Move==GuardianMove.CrossCut&&
                across>attack.Width&&along>attack.Width&&Mathf.Max(across,along)<=attack.Depth,
            WardenGateStage.Fall=>geometric&&attack.Move==GuardianMove.Skyfall&&
                Flat(offset).Length()>attack.Width,
            WardenGateStage.Final=>geometric||clear&&freshParry&&attack.Move==GuardianMove.DrawCut&&inMark,
            _=>false
        };
        if(!succeeds){f.ClearFourGates();return;}
        f.FourGates=stage switch{
            WardenGateStage.Lane=>WardenGateStage.AfterLane,
            WardenGateStage.Cross=>WardenGateStage.AfterCross,
            WardenGateStage.Fall=>WardenGateStage.AfterFall,_=>WardenGateStage.Opened};
        if(f.FourGates==WardenGateStage.Opened)
        {
            // Keep the exact original recovery and +20% lease. Only hold the
            // actor stationary in its already existing post-opening .6 s,
            // never extend the total delay or create another damage owner.
            f.FourGatesRest=time+f.Delay;
            Notify("Four gates read · Use the existing opening");
        }
        PaintFourGates(f);
    }

    bool TickFourGatesRest(Foe f,float dt)
    {
        if(f.FourGates!=WardenGateStage.Opened)return false;
        if(f.Delay<=dt||time>=f.FourGatesRest)
        {f.ClearFourGates();return false;}
        f.Delay-=dt;
        BossMotion(f,Vector3.Zero);f.A.Dashing=false;
        f.A.Tag.Text=time<f.OpenUntil?"EXPOSED · FOUR GATES":"FOUR GATES · RECOVERING";
        f.A.Pose(time,dt,false);return true;
    }

    string FourGatesLivePrefix(Foe f)=>FourGateCommitted(f.FourGates)?
        $"Four gates {FourGateIndex(f.FourGates)+1}/4 · ":"";
}
