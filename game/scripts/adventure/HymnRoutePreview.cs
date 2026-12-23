using Godot;

namespace Adventure;

public partial class Expedition
{
    Node3D? hymnNextRefuge;
    int hymnPreviewRound=-1,hymnPreviewChoice=-1;
    bool HymnPreviewMode=>!Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1&&raid.Dread&&j.Realm==2;
    bool HymnFirstEcho=>HymnPreviewMode&&raidView.Second&&raidView.Phase==RaidPhase.Echo&&
        raidView.Echo==0&&raidView.Round>0&&life>0&&InRaid(body.Position);

    void BuildHymnRoutePreview()
    {
        hymnNextRefuge=null;hymnPreviewRound=hymnPreviewChoice=-1;
        if(!HymnPreviewMode)return;
        var marker=new Node3D{Name="HymnNextRefuge",Visible=false};
        raidArena.AddChild(marker);
        var gold=Glow(new Color("ffe1a5"));
        // A small gold destination token, not a filled mint/current-safe
        // circle. The label explicitly says this is AFTER the current beat.
        marker.AddChild(new MeshInstance3D{
            Mesh=new TorusMesh{OuterRadius=.52f,InnerRadius=.46f,Rings=24,RingSegments=6},
            MaterialOverride=gold,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        marker.AddChild(new MeshInstance3D{
            Mesh=new PrismMesh{Size=new(.27f,.48f,.27f)},Position=Vector3.Up*.34f,
            RotationDegrees=new(0,45,180),MaterialOverride=gold,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        var label=Actor.Label(marker,"NEXT · AFTER ECHO",1.05f,new Color("ffe1a5"));
        label.FontSize=32;label.VisibilityRangeEnd=18;
        hymnNextRefuge=marker;
    }

    Vector3 HymnDestination(int index)
    {
        int nextBeat=RaidProgress.EchoBeat(j.Realm,raidView.Round,1);
        var point=SignatureProgress.Refuge(nextBeat,index);
        return RaidSite+new Vector3(point.X,body.Position.Y,point.Y);
    }

    bool HymnDestinationLegal(Vector3 dest)=>
        !DreadThreat(RaidPhase.Echo,RaidProgress.EchoBeat(j.Realm,raidView.Round,1),dest)&&
        ClearTownPath(body.Position,dest);

    // Only preview the deterministic next existing refuge, while physically
    // safe now. Keep the chosen adjacent refuge stable inside this beat so
    // tiny movement inside the current refuge does not flicker the cue.
    void DrawHymnRoutePreview()
    {
        if(!IsInstanceValid(hymnNextRefuge))return;
        var marker=hymnNextRefuge!;
        if(!HymnFirstEcho)
        {
            marker.Hide();
            hymnPreviewRound=hymnPreviewChoice=-1;
            return;
        }
        if(DreadThreat(RaidPhase.Echo,RaidBeat,body.Position)){marker.Hide();return;}
        if(hymnPreviewRound!=raidView.Round)
        {
            hymnPreviewRound=raidView.Round;
            hymnPreviewChoice=-1;
        }
        if(hymnPreviewChoice<0||!HymnDestinationLegal(HymnDestination(hymnPreviewChoice)))
        {
            hymnPreviewChoice=-1;
            float nearest=float.MaxValue;
            for(int i=0;i<3;i++)
            {
                var point=HymnDestination(i);
                float distance=Flat(point-body.Position).LengthSquared();
                if(distance>=nearest||!HymnDestinationLegal(point))continue;
                nearest=distance;hymnPreviewChoice=i;
            }
        }
        if(hymnPreviewChoice<0){marker.Hide();return;}
        marker.Position=HymnDestination(hymnPreviewChoice)+Vector3.Up*.145f;
        if(!marker.Visible)marker.Show();
    }

    Vector3? HymnNextCue()=>HymnFirstEcho&&
        !DreadThreat(RaidPhase.Echo,RaidBeat,body.Position)&&
        IsInstanceValid(hymnNextRefuge)&&hymnNextRefuge!.Visible?
        hymnNextRefuge.Position-Vector3.Up*.145f:null;
}
