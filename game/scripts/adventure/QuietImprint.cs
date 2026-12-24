using Godot;
using System.Linq;
using Leg=Adventure.QuietImprint.Leg;

namespace Adventure;

public partial class Expedition
{
    readonly bool quietImprintEnabled=OS.GetCmdlineUserArgs().Contains("quiet-imprint");
    static readonly Vector3 InkStart=new(4,0,5),InkPass=new(16,0,5),InkLaunch=new(31.5f,0,5);
    QuietImprint? quietInk;
    ReleaseState? inkOwner;

    bool QuietSolo=>j.QuietCourier&&Form==2&&life>0&&!duel&&!inDojo&&!Online&&!OnlineBusy&&
        !Guest&&!PartyJoined&&PartyMembers.Count<=1&&!Participating&&!HasFieldActivity&&invader==null;
    bool InkGround=>!InFlight&&!AirWalking&&!Flying&&!WallRunning&&body.Position.Y<1;
    bool InkNear(Vector3 point)=>body.Position.DistanceTo(point)<1.65f;
    bool InkDelivered=>inkOwner==release&&quietInk?.Stage==Leg.Read&&j.Errands[1]==2;

    void OfferQuietImprint(VBoxContainer list,int step)
    {
        if(!QuietSolo)return;
        var page=panel;var owner=release;
        bool Here()=>owner==release&&QuietSolo&&Near(courierPos)&&j.Errands[1]==step;
        if(step==0)
            LedgerText(list,"Quincy · After accepting, speak to Ren again with Cloud Pad equipped to read the seal’s reverse.",16,"d8e4ee");
        if(step==1)
        {
            if(quietInk!=null&&inkOwner==release)
            {
                Button(list,"End Quiet Imprint · Keep the errand",()=>{
                    if(panel!=page||!Here())return;
                    quietInk=null;Close();
                });
                return;
            }
            if(!j.QuietPad||System.Array.IndexOf(hud.SkillIds,14)<0)
            {LedgerText(list,"Quiet Imprint · F1 to equip Cloud Pad, then speak to Ren again.",16,"d8e4ee");return;}
            Button(list,"Quiet Imprint · Read the reverse",()=>{
                if(panel!=page||!Here()||!memory.Visible||!j.QuietPad)return;
                var brief=Menu("Quiet Imprint   /   Ren",
                    "“I pressed the seal too soon. The last page of the watch book came away on the back. If you pick it up dry, all we’ll get is wax.”\n\n"+
                    "At the first gold mark, suppress with R. Walk east through both marks on the south edge of the road. Face the seal, use Cloud Pad and keep walking until the ward lifts the writing.\n\n"+
                    "Optional for this visit. E can always recover the seal normally. One delivery, same reward.");
                var sheet=panel;
                Button(brief,"Trace the watch book",()=>{
                    if(panel!=sheet||!Here()||!j.QuietPad||!memory.Visible)return;
                    if(trackingLights){Close();Notify("Stop tracking Waylights in H first.");return;}
                    if(townPin!=null){Close();Notify("Clear the map pin in Z first.");return;}
                    inkOwner=owner;quietInk=new();Close();
                });
                Button(brief,"Leave",Close);
            });
        }
        if(step==2&&InkDelivered)
        {
            Button(list,"Show Ren the lifted writing",()=>{
                if(panel!=page||!Here()||!InkDelivered)return;
                var receipt=Menu("Quiet Imprint   /   The last line",
                    "Ren turns the seal once. His thumb stops on a tiny, backward line.\n\n"+
                    "“‘Ren. Off duty at dusk.’ That’s my mother’s hand. She kept a place for me at the table.”\n\n"+
                    "He lays a scrap of rice paper over the wet letters and smooths it flat. “I’ll take this home tonight.”");
                var sheet=panel;
                Button(receipt,"Leave him the copy · Return the temple seal",()=>{
                    if(panel!=sheet||!Here()||!InkDelivered)return;
                    ReturnRelic();
                });
                Button(receipt,"Leave",Close);
            });
        }
    }

    // Both paid Shift and self-step techniques call BeginStep. Only a ready
    // Cloud Pad can start this cooldown, ward and recovery together.
    void ReadQuietPad()
    {
        if(inkOwner!=release||!QuietSolo||townPin!=null||trackingLights||panel!=null||focus!=null||!InkGround||!InkNear(InkLaunch)||
            !j.QuietPad||!memory.Visible||System.Array.IndexOf(hud.SkillIds,14)<0)return;
        var art=j.TechniqueFor(14,false);
        var path=memoryPos-stepOrigin;
        bool toward=WorldMotion(footwork.Heading,stepYaw).Dot(Flat(path).Normalized())>.8f;
        quietInk!.Cast(time,path.Length(),art.Ward,toward&&extraCooldowns[14]==art.Cooldown&&
            recovery==.28f&&ward>=art.Ward&&dodge==Footwork.Duration);
    }

    bool QuietImprintHud()
    {
        if(quietInk is not {} ink)return false;
        if(inkOwner!=release||!QuietSolo||(!InkDelivered&&(!memory.Visible||j.Errands[1]!=1)))
        {quietInk=null;return false;}
        if(townPin!=null||trackingLights)
        {
            ink.Cross(false,false,false,false);
            ink.Carry(time,0,false,false,false);
            return false;
        }
        int key=System.Array.IndexOf(hud.SkillIds,14);
        bool ready=key>=0&&j.QuietPad&&extraCooldowns[14]<=0;
        if(panel==null)
        {
            var checkpoint=ink.Stage switch {Leg.Start=>InkStart,Leg.Patrol=>InkPass,_=>InkLaunch};
            bool ground=InkGround;
            ink.Cross(reiatsu.Hidden>0,ground&&Mathf.Abs(body.Position.Z-5)<2,
                ground&&InkNear(checkpoint),ready);
            ink.Carry(time,body.Position.DistanceTo(memoryPos),ground&&ward>0,dodge>0,Near(memoryPos));
        }
        var point=InkDelivered?courierPos:ink.Stage switch{
            Leg.Start=>InkStart,Leg.Patrol=>InkPass,Leg.Ink or Leg.Launch=>InkLaunch,_=>memoryPos};
        string tip=InkDelivered?"E at Ren · Show him the lifted writing":ink.Stage switch{
            Leg.Start when reiatsu.Hidden>0=>"Walk to the first mark while suppressed",
            Leg.Start=>reiatsu.Recovery>0?"Return to the first mark · Wait for R":"Walk to the mark, then R to suppress",
            Leg.Patrol or Leg.Ink=>$"Stay on foot · Follow the south edge east\nSuppressed {reiatsu.Hidden:0.0}s · Stay near the line of marks",
            Leg.Launch when !j.QuietPad||key<0=>"F1 · Equip Cloud Pad",
            Leg.Launch when !InkNear(InkLaunch)=>"Return to the last mark · Retry Cloud Pad",
            Leg.Launch when focus!=null=>"Tab to unlock · Face the seal",
            Leg.Launch when energy<16=>"Recover 16 SP for Cloud Pad",
            Leg.Launch when !ready=>$"Wait for Cloud Pad · {extraCooldowns[14]:0.0}s",
            Leg.Launch=>$"Face the seal · [{Journey.KeyLabel(key)}] Cloud Pad\nKeep walking to the seal under the ward",
            Leg.Wet=>$"Keep walking to the seal · {Mathf.Max(0,ink.Until-time):0.0}s",
            _=>"Writing lifted · E to recover the temple seal"};
        trackedMapGoal=point;trackedMapName="Quiet Imprint";
        hud.Track(new StoryGuide(trackedMapName,tip),BearingTo(point));
        MarkGoal(StoryTarget.Relic,point);
        return true;
    }
}
