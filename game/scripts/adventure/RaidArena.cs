using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    const float SealRadius=1.65f;
    readonly Color raidGold=new("ffcd68");
    Node3D raidArena=null!,raidCrown=null!;
    readonly MeshInstance3D[] raidSeals=new MeshInstance3D[2];
    readonly Label3D[] sealText=new Label3D[2];
    ShaderMaterial wavePaint=null!;
    MeshInstance3D raidWave=null!;
    MeshInstance3D? raidEcho;
    int RaidBeat=>RaidProgress.EchoBeat(j.Realm,raidView.Round,raidView.Echo);

    Vector3 SealSite(int side)=>RaidSite+(raidView.Second?Vector3.Back:Vector3.Right)*(side==0?-3.5f:3.5f);

    string? RaidHint()
    {
        if(!RaidActive)return null;
        if(!InRaid(body.Position))return "Raid   /   South road   "+BearingTo(RaidSite);
        if(raidView.Phase==RaidPhase.Waiting)return RaidName+" stirs";
        string action=raidView.Phase switch{
            RaidPhase.Seals when raidView.Relay=>raidView.Lights==0?"Touch both seals in sequence":
                "Next seal   "+BearingTo(SealSite(raidView.Lights==1?1:0)),
            RaidPhase.Seals when raidView.Lights!=0=>
                body.Position.DistanceTo(SealSite(raidView.Lights==1?0:1))<=SealRadius?
                "Hold here until an ally reaches the other seal":
                "Take the free seal   "+BearingTo(SealSite(raidView.Lights==1?1:0)),
            RaidPhase.Seals=>"Split up   ·   Stand on both seals at once",
            RaidPhase.Retreat=>"Move out   ·   More than 5 m away",
            RaidPhase.Gather=>"Close in   ·   Within 2 m of the boss",
            RaidPhase.Echo=>SignatureProgress.Cue(j.Realm,RaidBeat,TollPattern.Returning),
            RaidPhase.Exposed when raid.Dread&&raidView.Round==RaidProgress.MaxRounds=>"Final opening   ·   Attack",
            RaidPhase.Exposed=>"Shield down   ·   Attack",
            _=>"Step into the gold circle"
        };
        if(raid.ReplyFirst)action="Beat 1/2 · Close in first · Reply follows";
        else if(raid.ReplyActive)action=raidView.Phase==RaidPhase.Retreat?
            "Beat 2/2 · Move out beyond 5m":"Beat 2/2 · Close in within 2.35m";
        if(raid.Dread&&raidView.Phase is RaidPhase.Retreat or RaidPhase.Gather or RaidPhase.Echo){
            bool threatened=DreadThreat(raidView.Phase,RaidBeat,body.Position);
            if(!threatened)action=HymnNextCue() is {} next?"Hold now · After echo "+BearingTo(next):"Safe";
            else if(OnlineHost&&PartyMembers.Count>1&&j.ActiveSignature==TrainingSignature.Shelter&&
                life>0&&energy>0&&ShelterCandidate(m=>DreadThreat(raidView.Phase,RaidBeat,m.Position))!=0)
                action+=" · Time RMB · Shelter";
            string wave=raidView.Phase==RaidPhase.Echo?$"Echo {raidView.Echo+1}/{(raidView.Second?2:1)}":"Wave";
            action=wave+"   ·   "+action;
        }
        if(hymnRefrain!=null)action=HymnRefrainHint(action);
        return $"{action}   /   {Mathf.Max(0,raidView.Until-WorldTime):0.0} s";
    }

    void BuildRaidArena()
    {
        raidArena=new Node3D();
        worldActors.AddChild(raidArena);
        var gold=Glow(raidGold);
        MeshInstance3D Circle(Vector3 at,float radius,float width){
            var hoop=new MeshInstance3D{
                Mesh=new TorusMesh{OuterRadius=radius,InnerRadius=radius-width},
                Position=at,MaterialOverride=gold
            };
            raidArena.AddChild(hoop);
            return hoop;
        }
        Circle(RaidSite+Vector3.Up*.07f,RaidRadius,.1f);
        raidCrown=new Node3D{Position=RaidSite+Vector3.Up*3.1f};
        raidArena.AddChild(raidCrown);
        for(int i=0;i<8;i++){
            var point=Vector3.Right.Rotated(Vector3.Up,i*Mathf.Pi/4)*1.67f;
            raidCrown.AddChild(new MeshInstance3D{Position=point,Mesh=new PrismMesh{Size=new(.18f,.52f,.18f)},MaterialOverride=gold});
        }
        for(int i=0;i<2;i++){
            var seal=raidSeals[i]=Circle(SealSite(i),SealRadius,.17f);
            seal.MaterialOverride=Glow(raidGold);
            sealText[i]=Actor.Label(seal,"",1.35f,raidGold);
            sealText[i].VisibilityRangeBegin=3;
        }
        wavePaint=new ShaderMaterial{Shader=warningShader};
        raidWave=new MeshInstance3D{Mesh=new PlaneMesh{Size=Vector2.One*2},
            Position=RaidSite+Vector3.Up*.09f,MaterialOverride=wavePaint,Visible=false,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        raidArena.AddChild(raidWave);
        raidEcho=raid.Dread?CreateSigil(raidArena):null;
        if(raidEcho!=null)raidEcho.Visible=false;
        BuildHymnRoutePreview();
        // Optional local encounter scenery, appended after every original
        // gold boundary, warning, seal and preview owner. No raid authority.
        if(raid.Dread&&j.Realm==2&&HollowHymnNaveArt.Enabled)
            HollowHymnNaveArt.Mount(raidArena,RaidSite);
    }

    // A reliable state snapshot may be a late observer's first view.
    // Only a known, consecutive prior commitment owns a Dread impact.
    static bool DreadImpactDue(RaidView previous,RaidView next)
    {
        if(previous.Second!=next.Second||previous.Round!=next.Round)return false;
        return previous.Phase switch
        {
            RaidPhase.Seals=>next.Phase==RaidPhase.Seals&&next.Until>previous.Until,
            RaidPhase.Retreat or RaidPhase.Gather=>next.Phase==RaidPhase.Echo&&next.Echo==0,
            RaidPhase.Echo=>next.Phase==RaidPhase.Echo&&previous.Second&&previous.Echo==0&&next.Echo==1 ||
                next.Phase==RaidPhase.Exposed&&previous.Echo==(previous.Second?1:0),
            _=>false
        };
    }

    void SetRaidView(RaidView view)
    {
        if(view==raidView)return;
        if(hymnRefrain!=null)CommitHymnRefrain(view);
        if(raid.Dread)
        {
            if(DreadImpactDue(raidView,view))
            {
                var previous=raidView;
                int beat=previous.Phase==RaidPhase.Echo?RaidProgress.EchoBeat(j.Realm,previous.Round,previous.Echo):0;
                // Dread damage is a full-height column. Paint just like
                // its existing warning, at this viewer's current elevation.
                DreadRaidImpactArt.Draw(raidArena,RaidSite+Vector3.Up*body.Position.Y,j.Realm,previous.Phase,beat);
                if(previous.Phase==RaidPhase.Seals)
                {
                    if(InRaid(body.Position))Notify("Seal pulse   ·   One player can link both now");
                }
                else
                {
                    audio.Play(AnimeSfxKind.HitImpact,.76f,-8);
                    raidBoss!.A.Swing=.33f;
                }
            }
            else if(InRaid(body.Position))audio.Play(AnimeSfxKind.KidoChime,view.Lights==0?.82f:1.18f,-10);
        }
        else if(raid.Responsive&&raidView.Second&&view.Second&&
            (raidView.Phase is RaidPhase.Retreat or RaidPhase.Gather)&&
            (raidView.Echo==0&&view.Echo==1&&(view.Phase is RaidPhase.Retreat or RaidPhase.Gather)||
             raidView.Echo==1&&view.Echo==0&&view.Phase==RaidPhase.Exposed))
        {
            BellEaterReplyArt.Draw(raidArena,raidBoss!.A.Pos,raidView.Phase,raidView.Echo==1);
            audio.Play(AnimeSfxKind.HitImpact,raidView.Echo==1?.67f:.89f,-8);
            raidBoss.A.Swing=.33f;
        }
        else if(view.Phase is RaidPhase.Exposed or RaidPhase.Echo){
            Pulse(raidBoss!.A.Pos,raidView.Phase==RaidPhase.Retreat?5:RaidRadius,ember);
            audio.Play(AnimeSfxKind.HitImpact,.76f,-8);
            raidBoss!.A.Swing=.33f;
        }
        else if(view.Phase==RaidPhase.Seals&&raidView.Phase==RaidPhase.Seals&&view.Until>raidView.Until){
            Pulse(RaidSite,RaidRadius,ember);
            if(InRaid(body.Position))Notify("Seal pulse   ·   One player can link both now");
        }
        else if(InRaid(body.Position))audio.Play(AnimeSfxKind.KidoChime,view.Lights==0?.82f:1.18f,-10);
        raidView=view;
        if(raidEcho!=null){
            raidEcho.Visible=view.Phase==RaidPhase.Echo;
            if(raidEcho.Visible)ShapeSigil((ShaderMaterial)raidEcho.MaterialOverride,RaidBeat,TollPattern.Returning);
        }
        raidCrown.Visible=view.Phase!=RaidPhase.Exposed;
        raidWave.Visible=view.Phase is RaidPhase.Retreat or RaidPhase.Gather;
        bool gather=view.Phase==RaidPhase.Gather;
        raidWave.Scale=Vector3.One*(gather?RaidRadius:5);
        wavePaint.SetShaderParameter("inner",gather?2.35f/RaidRadius:0);
        wavePaint.SetShaderParameter("echo_mark",raid.Responsive&&view.Echo==1);
        for(int i=0;i<2;i++){
            var seal=raidSeals[i];
            seal.Visible=view.Phase==RaidPhase.Seals;
            seal.Position=SealSite(i)+Vector3.Up*.1f;
            bool lit=(view.Lights&(1<<i))!=0;
            var color=lit?cyan:raidGold;
            var mat=(StandardMaterial3D)seal.MaterialOverride;
            mat.AlbedoColor=mat.Emission=color;
            sealText[i].Text=lit?(view.Relay?"Linked":"Hold"):"Seal "+(i+1);
            sealText[i].Modulate=color;
        }
    }

    void DrawRaid()
    {
        raidCrown.Position=raidBoss!.A.Pos+Vector3.Up*3.1f;
        var plane=raid.Dread?RaidSite+Vector3.Up*body.Position.Y:raidBoss.A.Pos;
        raidWave.Position=plane+Vector3.Up*.09f;
        if(raidEcho is {Visible:true}){
            raidEcho.Position=plane+Vector3.Up*.12f;
            ((ShaderMaterial)raidEcho.MaterialOverride).SetShaderParameter("progress",
                Mathf.Clamp(1-(raidView.Until-WorldTime)/RaidProgress.EchoTime(j.Realm),0,1));
        }
        raidCrown.Rotation=Vector3.Up*WorldTime;
        DrawHymnRoutePreview();
        if(hymnRefrain!=null)DrawHymnRefrain();
        if(raidWave.Visible)
            wavePaint.SetShaderParameter("progress",Mathf.Clamp(1-(raidView.Until-WorldTime)/
                (raid.Responsive&&raidView.Echo==1?RaidProgress.ReplyWarning:RaidProgress.Warning),0,1));
    }
}
