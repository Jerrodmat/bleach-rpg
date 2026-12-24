using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    // The index is persistent, shared by the save bit, Q marker and skill ID (5 + index).
    static readonly Vector3[] RoostSites=[
        new(1,0,-68),new(198,0,5),new(88,0,2),new(2,0,-212),new(-92,0,1),new(3,0,128)];
    static readonly Color RoostColor=new("ff94cd");
    readonly (TrailSpirit Bird,Label3D Tag)[] roosts=new (TrailSpirit,Label3D)[2];
    TrailSpirit? follower;

    static string CompanionName(int id)=>id switch {
        1=>"Paper Swallow",2=>"Gilded Butterfly",3=>"Moon Manta",_=>"None"
    };

    string RoostHint(int index)
    {
        if(index is <0 or >=6)return "";
        string road=index switch {0 or 3=>"North",1 or 2=>"East",4=>"West",_=>"South"};
        return $"{Journey.RealmLabel(index/2)} · {road} road"+
            (j.Realm==index/2?"  "+BearingTo(RoostSites[index]):"");
    }

    // The player explicitly chooses a locked skill in F1. Local sites use
    // their authored coordinates; an accessible other realm uses the actual
    // current realm gate, never a coordinate from a different world.
    bool TrackRoost(int index)
    {
        if(duel)return false;
        var action=j.RoostRoute(index);
        if(action==RoostRouteAction.Here)
        {SetTownPin("Roost · "+j.TechniqueName(5+index),RoostSites[index]);return true;}
        if(action==RoostRouteAction.RealmGate)
        {SetTownPin("Realm gate · "+Journey.RealmLabel(index/2),gatePos);return true;}
        return false;
    }

    int PinnedRoostIndex()
    {
        if(townPin is not {} pin || j.OpeningActive)return -1;
        for(int index=2*j.Realm;index<2*j.Realm+2;index++)
            if(!j.FoundRoost(index)&&pin.Point==RoostSites[index])return index;
        return -1;
    }

    void BuildRoosts()
    {
        ResetRoostLead();
        ResetReedDrum();
        follower=null; // Previous world and its local companion retire together.
        for(int slot=0;slot<2;slot++){
            int index=2*j.Realm+slot;
            var site=new Node3D{Position=RoostSites[index]};
            worldActors.AddChild(site);
            void Layer(Mesh mesh,float h,Material surface)=>site.AddChild(new MeshInstance3D{
                Mesh=mesh,Position=Vector3.Up*h,MaterialOverride=surface});
            var slate=new StandardMaterial3D{AlbedoColor=new("343057")};
            var light=Glow(RoostColor.Darkened(.08f));
            Layer(new CylinderMesh{Height=.28f,TopRadius=.57f,BottomRadius=.8f,RadialSegments=8},.14f,slate);
            Layer(new CylinderMesh{Height=.56f,TopRadius=.26f,BottomRadius=.39f,RadialSegments=8},.56f,slate);
            Layer(new CylinderMesh{Height=.16f,TopRadius=.62f,BottomRadius=.32f,RadialSegments=8},.92f,slate);
            Layer(new TorusMesh{InnerRadius=.25f,OuterRadius=.36f,Rings=8},.79f,Glow(new("ffc766")));
            Layer(new TorusMesh{InnerRadius=.53f,OuterRadius=.64f,Rings=24},1,light);
            Layer(new TorusMesh{InnerRadius=1.12f,OuterRadius=1.18f,Rings=32},.13f,light);
            var spirit=new TrailSpirit(site,j.Realm);
            spirit.Root.Position=Vector3.Up*1.7f;
            spirit.Root.Scale=Vector3.One*1.42f;
            var tag=Actor.Label(site,"",2.5f,RoostColor);
            roosts[slot]=(spirit,tag);
            SetRoostState(index);
        }
    }

    void SetRoostState(int index)
    {
        var (spirit,tag)=roosts[index%2];
        bool found=j.FoundRoost(index);
        spirit.Root.Visible=!found;
        tag.Text=found?"Roost · "+j.TechniqueName(5+index):"◆  "+CompanionName(j.Realm+1)+" roost";
        tag.Modulate=found?Colors.Gold:RoostColor;
    }

    int NearbyRoost()
    {
        if(duel||practice!=null||j.Route==0)return -1;
        for(int index=2*j.Realm;index<2*j.Realm+2;index++)
            if(!j.FoundRoost(index)&&Near(RoostSites[index]))return index;
        return -1;
    }

    string RoostPrompt()
    {
        if(ReedHere)return ReedPrompt();
        if(NearbyRoost() is >=0 and var index)return "E Learn "+j.TechniqueName(5+index);
        if(RoostLeadPrompt() is {Length:>0} lead)return lead;
        return CompanionBondRoost()>=0?"E Companion bond · "+CompanionName(j.Companion):"";
    }

    bool InteractRoost()
    {
        int index=NearbyRoost();
        bool studying=ReedHere;
        if(studying&&HandleReedDrum(index))return true;
        if(index<0)return StartRoostLead()||TryOpenCompanionBond();
        bool first=!j.HasCompanion(j.Realm+1);
        if(!j.DiscoverRoost(index))return false;
        // Normally the existing proximity check clears the pin first. If E
        // was pressed at the outer edge of its range, discovery completes
        // that same explicit destination, not any other player pin.
        if(townPin is {} pin&&pin.Point==RoostSites[index])townPin=null;
        if(roostLead?.Target==index)StopRoostLead();
        SetRoostState(index);
        Pulse(RoostSites[index],2.6f,RoostColor);
        audio.Play(AnimeSfxKind.KidoChime);
        RefreshSkills();
        Notify($"Learned {j.TechniqueName(5+index)}  [{j.KeyForArt(5+index)}]"+
            (first?"  ·  "+CompanionName(j.Companion)+" joined you":""));
        SaveJourney();
        if(studying&&index==ReedDrumStudy.Roost)ReedDrumLearned();
        return true;
    }

    void TickRoosts(float dt)
    {
        TickReedDrum(dt);
        for(int slot=0;slot<2;slot++){
            var spirit=roosts[slot].Bird;
            if(!spirit.Root.Visible||body.Position.DistanceSquaredTo(RoostSites[2*j.Realm+slot])>3600)continue;
            float turn=WorldTime*.8f;
            spirit.Root.Rotation=new(.12f,turn,.22f*Mathf.Sin(turn));
            spirit.Root.Position=Vector3.Up*(1.75f+.1f*Mathf.Sin(WorldTime*2));
            spirit.Animate(WorldTime);
        }
        // The ordinary follower owns creation/selection. During the explicit
        // local lead or its return, retain the same model and continuous pose.
        if((follower?.Id??0)!=j.Companion)
            Follow(ref follower,j.Companion,worldActors,body.Position,player.Root.Rotation.Y,reiatsu.Hidden>0,dt);
        if(!TickRoostLead(dt))
            Follow(ref follower,j.Companion,worldActors,body.Position,player.Root.Rotation.Y,reiatsu.Hidden>0,dt);
    }

    void Follow(ref TrailSpirit? pet,int id,Node3D parent,Vector3 owner,float angle,bool hidden,float dt)
    {
        bool changed=(pet?.Id??0)!=id;
        if(changed){
            pet?.Root.QueueFree();
            pet=id==0?null:new TrailSpirit(parent,id-1);
        }
        if(pet==null)return;
        var root=pet.Root;
        root.Visible=!hidden&&body.Position.DistanceSquaredTo(owner)<3600;
        if(!root.Visible)return;
        var target=owner+new Vector3(-1.12f,1.83f+.1f*Mathf.Sin(WorldTime*2),.72f).Rotated(Vector3.Up,angle);
        float weight=changed||root.Position.DistanceSquaredTo(target)>25?1:1-Mathf.Exp(-8*dt);
        root.Position=root.Position.Lerp(target,weight);
        root.Rotation=Vector3.Up*Mathf.LerpAngle(root.Rotation.Y,angle,weight);
        pet.Animate(WorldTime);
    }
}
