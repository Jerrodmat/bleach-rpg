using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    WritDutyProgress? writDuty;
    Node3D? writRoom;
    Label3D? writDoorText,writWardText;
    MeshInstance3D? writDoorMark;
    readonly MeshInstance3D?[] writSeals=new MeshInstance3D?[WritDutyProgress.MaxIntegrity];

    Vector3 WritGateSite=>ContractSite(contractTier,contractStep)+Vector3.Back*8;
    Vector3 WritWardSite=>ContractSite(contractTier,contractStep)+Vector3.Left*5+Vector3.Back*2;
    bool WritGateNear=>writDuty is {Entered:false}&&!Online&&!OnlineBusy&&
        ContractActive&&body.Position.DistanceTo(WritGateSite)<WritDutyProgress.EntryRadius&&
        ClearTownPath(body.Position,WritGateSite);
    string WritDutyPrompt()=>WritGateNear?$"E Enter {WritDutyProgress.Title(contractStep)}":"";

    bool TryWritDutyGate()
    {
        if(!WritGateNear||writDuty==null||!writDuty.Enter(body.Position.DistanceTo(WritGateSite)))return false;
        contractClean=true; // travel to the threshold is not a guardian combat attempt
        SpawnContractPack(contractTier,contractStep);
        RefreshWritArt();
        Pulse(WritGateSite,2.1f,cyan,.48f);
        audio.Play(AnimeSfxKind.KidoChime,1.15f,-8);
        Notify(contractStep==1?"Protect the warrant · Lure seals away or interrupt with a finisher":
            "Banner court · Break the banner before the echo");
        return true;
    }

    bool WritWardInWarning(Foe foe)=>writDuty is {Defending:true}&&foe.ContractKind==6&&
        foe.Windup>0&&foe.Hp>0&&ContractThreat(foe,WritWardSite)&&
        ClearTownPath(foe.A.Pos,WritWardSite)&&WritWardSite.DistanceSquaredTo(mentorPos)>16&&!InsideRaid(WritWardSite);

    // StrikeContract calls this only for the actual captured hit predicate.
    // It does not redirect attacks, add player damage or create a new cast.
    void DamageWritWard()
    {
        if(writDuty==null||!writDuty.Hit())return;
        RefreshWritArt();
        Pulse(WritWardSite+Vector3.Up*.85f,1.7f,ember,.40f);
        audio.Play(AnimeSfxKind.HitImpact,.72f,-7);
        Notify(writDuty.Failed?"Warrant shattered · Retry this checkpoint":
            $"Warrant struck · {writDuty.Integrity}/{WritDutyProgress.MaxIntegrity} seals remain");
    }

    string WritDutyStatus()
    {
        if(writDuty==null)return "";
        if(!writDuty.Entered)return $"E Enter {WritDutyProgress.Title(contractStep)} · {BearingTo(WritGateSite)}";
        return contractStep==1?$"Warrant {writDuty.Integrity}/{WritDutyProgress.MaxIntegrity} seals · Keep attacks away":
            WritDutyProgress.Title(contractStep);
    }

    void ClearWritRoom()
    {
        if(GodotObject.IsInstanceValid(writRoom)){writRoom!.Hide();writRoom.QueueFree();}
        writRoom=null;writDoorText=writWardText=null;writDoorMark=null;Array.Clear(writSeals);
    }

    // Lightweight spectral thresholds decorate the actual road intersections
    // already used by this contract. They are entry markers, not fake walls
    // or colliders; enemies only arrive after the explicit room entry.
    void BuildWritRoom()
    {
        if(writDuty==null)return;
        writRoom=new Node3D{Name=$"WritDuty_Room{contractStep+1}"};
        worldActors.AddChild(writRoom);
        var gate=new Node3D{Name="WritThreshold",Position=WritGateSite};
        writRoom.AddChild(gate);
        var ink=new StandardMaterial3D{AlbedoColor=new Color("342d48"),Roughness=.74f};
        var red=new StandardMaterial3D{AlbedoColor=new Color("a34544"),Roughness=.56f};
        var gold=Glow(new Color("f7ca86"));
        MeshInstance3D Part(Node3D parent,Mesh mesh,Vector3 p,Material paint)
        {
            var part=new MeshInstance3D{Mesh=mesh,Position=p,MaterialOverride=paint,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            parent.AddChild(part);return part;
        }
        if(WritCourtyardArt.Enabled)WritCourtyardArt.Gate(gate,contractStep);
        else
        {
            foreach(int sign in new[]{-1,1})
            {
                float x=sign*4.25f;
                Part(gate,new BoxMesh{Size=new(.72f,3.7f,.68f)},new(x,1.85f,0),red);
                Part(gate,new BoxMesh{Size=new(1.05f,.27f,.94f)},new(x,.14f,0),ink);
                Part(gate,new CylinderMesh{TopRadius=.25f,BottomRadius=.31f,Height=.77f,RadialSegments=6},
                    new(x,2.85f,.52f),gold);
                Part(gate,new BoxMesh{Size=new(.66f,1.42f,.06f)},new(x-sign*.62f,2.59f,.08f),ink);
            }
            Part(gate,new BoxMesh{Size=new(9.45f,.32f,.82f)},new(0,3.83f,0),ink);
            Part(gate,new BoxMesh{Size=new(8.9f,.115f,.18f)},new(0,3.62f,.45f),gold);
        }
        writDoorMark=Part(gate,new TorusMesh{InnerRadius=1.22f,OuterRadius=1.28f,Rings=24,RingSegments=8},
            new(0,.12f,0),gold);
        writDoorText=Actor.Label(gate,"",4.5f,new Color("f7dbac"));
        writDoorText.VisibilityRangeEnd=54;

        if(contractStep==1)
        {
            var ward=new Node3D{Name="ArchiveWrit",Position=WritWardSite};
            writRoom.AddChild(ward);
            Part(ward,new CylinderMesh{TopRadius=.66f,BottomRadius=.86f,Height=.22f,RadialSegments=8},
                Vector3.Up*.11f,ink);
            Part(ward,new CylinderMesh{TopRadius=.27f,BottomRadius=.42f,Height=.88f,RadialSegments=8},
                Vector3.Up*.55f,red);
            var paper=Part(ward,new BoxMesh{Size=new(.92f,1.03f,.09f)},Vector3.Up*1.35f,gold);
            paper.RotationDegrees=Vector3.Back*5;
            for(int i=0;i<writSeals.Length;i++)
            {
                var stamp=WritCourtyardArt.Enabled?WritCourtyardArt.Seal(ward,i,new((i-1)*.28f,1.31f,.07f)):
                    Part(ward,new BoxMesh{Size=new(.19f,.58f,.12f)},new((i-1)*.28f,1.31f,.07f),red);
                stamp.RotationDegrees=Vector3.Back*(i-1)*9f;
                writSeals[i]=stamp;
            }
            Part(ward,new TorusMesh{InnerRadius=1.02f,OuterRadius=1.08f,Rings=28,RingSegments=8},
                Vector3.Up*.085f,gold);
            writWardText=Actor.Label(ward,"",2.38f,new Color("ffdca5"));
            writWardText.VisibilityRangeEnd=48;
        }
        RefreshWritArt();
    }

    void RefreshWritArt()
    {
        if(writDuty==null)return;
        if(writDoorMark!=null)writDoorMark.Visible=!writDuty.Entered;
        if(writDoorText!=null)writDoorText.Text=writDuty.Entered?
            $"◆ {WritDutyProgress.Title(contractStep)}":$"E · {WritDutyProgress.Title(contractStep)}";
        if(writWardText!=null)writWardText.Text=writDuty.Failed?"WARRANT SHATTERED":
            $"WARRANT · {writDuty.Integrity}/{WritDutyProgress.MaxIntegrity}";
        for(int i=0;i<writSeals.Length;i++)
            if(writSeals[i]!=null)writSeals[i]!.Visible=i<writDuty.Integrity;
    }
}
