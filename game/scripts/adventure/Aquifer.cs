using Godot;

namespace Adventure;

public partial class Expedition
{
    const string AquiferName="The river in the glass";
    static readonly bool AquiferRequested=OS.GetCmdlineUserArgs().Contains("hueco-aquifer");
    static readonly Vector3 RiverStart=ChroniclePoint(SpiritChronicle.All[8],2)+Vector3.Right*6;
    static readonly Vector3 RiverEnd=RiverStart+Vector3.Right*AquiferTrace.Length;
    static readonly AquiferStage[] Springs=[AquiferStage.Orrery,AquiferStage.Quartz];
    static Vector3 SpringPoint(AquiferStage site)=>site==AquiferStage.Orrery?
        Center(DistrictLife.All[2].Station)+Vector3.Forward*13:RealmVisits.For(2)[0].Point+Vector3.Back*14;
    static string SpringName(AquiferStage site)=>site==AquiferStage.Orrery?"Broken Orrery":"Quartz Hollow";
    readonly AquiferTrace aquiferTrace=new();
    bool AquiferLocal=>AquiferRequested&&j.Realm==2&&ChronicleReady&&j.CanTravel(2)&&
        !j.IsTestRun&&!inDojo&&!PartyJoined&&!Guest&&PartyMembers.Count<=1;
    bool AquiferLive=>AquiferLocal&&j.AquiferAvailable;
    bool AquiferQuiet=>AquiferLive&&ChroniclePathLock().Length==0;

    // One additional location for the original boolean refuge calculation.
    // No path destination, movement, stat write, reward or independent regen tick.
    bool AquiferRefuge(Vector3 at)=>AquiferRequested&&j.Aquifer is (AquiferStage.Orrery or AquiferStage.Quartz)&&
        at.DistanceSquaredTo(SpringPoint(j.Aquifer))<=4.5f*4.5f&&AquiferQuiet;

    void OfferAquifer(VBoxContainer list,bool bowl)
    {
        if(!AquiferLocal||j.Aquifer==AquiferStage.Invalid)return;
        var owner=j;var page=panel;
        if(!j.AquiferAvailable)
        {
            bool deed=!j.HasDeed(0);
            Button(list,AquiferName+"   /   "+(deed?"Help Vela first":"Restore the southern refuge"),()=>{
                if(page!=panel||owner!=j||!AquiferLocal)return;
                if(deed)SetTownPin("Vela · Broken Orrery",Center(District.Station));
                else SetTownPin("The water beneath bone",ChroniclePoint(SpiritChronicle.All[8],j.ChronicleStage(8)));
            });
            return;
        }
        Button(list,AquiferName+"   /   "+(j.Aquifer switch{
            AquiferStage.Offered=>bowl?"Examine the bowl":"Find the bowl",
            AquiferStage.Tracing=>"Trace the river",AquiferStage.Released=>"Choose a spring",
            _=>SpringName(j.Aquifer)}),()=>{
            if(page!=panel||owner!=j||!AquiferLive||bowl&&NearChronicle()?.Id!=8)return;
            OpenAquifer(bowl);
        });
    }

    void OpenAquifer(bool bowl=false,AquiferStage here=AquiferStage.Invalid)
    {
        var owner=j;var stage=j.Aquifer;
        const string trace="Start at the gold lip east of the bowl. Hold Q and walk east between the banks. "+
            "Keep your feet on the sand. If the thread breaks, start again at the lip. Take your time.";
        const string choice="One stream can feed one spring. The choice is permanent. "+
            "Give Vela water for the night shift at the Broken Orrery, or spare the glasscutters the climb out of Quartz Hollow. "+
            "Either spring restores health and spirit on the ground in quiet solo play. Visit a dry basin and press E to decide.";
        string text=stage switch{
            AquiferStage.Offered=>"A hairline crack runs through the bowl. A drop wells up on the outside. "+
                "Vela's star has thrown a shadow under the road. There is water in it.\n\n"+(bowl?trace:"Examine the restored bowl at The water beneath bone with E."),
            AquiferStage.Tracing=>trace,
            AquiferStage.Released=>choice,
            AquiferStage.Orrery=>"Vela has set a cup on every step. For once the astronomers stay until the last star fades. The glasscutters still carry water up from the well.",
            _=>"Someone has washed the dust off the trees. The glasscutters work by their reflections. Vela still leaves before dawn to draw water."
        };
        var list=Menu(AquiferName,text);
        var page=panel;
        bool Current()=>owner==j&&page==panel&&AquiferLive&&j.Aquifer==stage;
        void Pin(string name,Vector3 point)=>Button(list,"Pin "+name,()=>{if(Current())SetTownPin(name,point);});
        if(stage==AquiferStage.Offered&&bowl)
            Button(list,"Open the channel",()=>{
                if(!Current())return;
                Close();
                if(!AquiferQuiet||NearChronicle()?.Id!=8||!j.AcceptAquifer()){Notify("Land at the bowl and leave combat first.");return;}
                aquiferTrace.Reset();
                yaw=Facing(Vector3.Right);
                Notify("Hold Q at the gold lip · Walk between the banks");SaveJourney();
            });
        else if(stage==AquiferStage.Offered)Pin("The water beneath bone",ChroniclePoint(SpiritChronicle.All[8],2));
        else if(stage==AquiferStage.Tracing)Pin("Gold lip · Hold Q here",RiverStart);
        else if(stage==AquiferStage.Released)
        {
            foreach(var site in Springs)
            {
                if(here!=site){Pin(SpringName(site)+" · Dry basin",SpringPoint(site));continue;}
                Button(list,"Permanently water "+SpringName(site),()=>{
                    if(!Current())return;
                    Close();
                    if(!AquiferQuiet||!Near(SpringPoint(site))||!j.WaterSpring(site)){Notify("Return to the basin on foot in safety.");return;}
                    Pulse(SpringPoint(site),4.5f,ChronicleMint,.9f);
                    Notify(SpringName(site)+" · Spring restored");SaveJourney();
                    OpenAquifer();
                });
            }
        }
        else Pin(SpringName(stage)+" · Spring",SpringPoint(stage));
        Button(list,"Return to field",Close);
    }

    AquiferStage NearSpring()
    {
        if(!AquiferLive)return AquiferStage.Invalid;
        foreach(var site in Springs)
            if((j.Aquifer==AquiferStage.Released||j.Aquifer==site)&&Near(SpringPoint(site)))return site;
        return AquiferStage.Invalid;
    }

    string AquiferPrompt()
    {
        if(!AquiferLive)return "";
        var site=NearSpring();
        if(site!=AquiferStage.Invalid)
            return !AquiferQuiet?"Land and leave combat to use the spring":
                j.Aquifer==site?"E Remember · +8 HP/s · 2× SP":"E Inspect dry basin · "+SpringName(site);
        if(j.Aquifer==AquiferStage.Released&&Near(RiverEnd))return "E Follow the underground river";
        if(j.Aquifer!=AquiferStage.Tracing)return "";
        var p=body.Position-RiverStart;
        if(p.X< -2||p.X>AquiferTrace.Length+2||Mathf.Abs(p.Z)>8)return "";
        if(aquiferTrace.Front>=0)return $"Hold Q · Follow the current   {100*aquiferTrace.Front/AquiferTrace.Length:0}%";
        return MathF.Abs(p.X)<=.6f&&MathF.Abs(p.Z-AquiferTrace.Bend(MathF.Max(0,p.X)))<=AquiferTrace.Bank?
            "Hold Q · Walk east between the banks":"Start at the gold lip · West end";
    }

    bool InteractAquifer()
    {
        if(!AquiferLive)return false;
        var site=NearSpring();
        if(site==AquiferStage.Invalid&&(j.Aquifer!=AquiferStage.Released||!Near(RiverEnd)))return false;
        if(AquiferQuiet)OpenAquifer(here:site);else Notify("Land in safety first.");
        return true;
    }

    void TickAquifer(float dt)
    {
        if(!AquiferRequested)return;
        if(!AquiferLive||j.Aquifer==AquiferStage.Offered)
        {
            if(aquiferArt!=null||aquiferTrace.Front>=0)ResetAquifer();
            return;
        }
        if(!IsInstanceValid(aquiferArt)||aquiferPainted!=j.Aquifer)PaintAquifer();
        if(j.Aquifer==AquiferStage.Tracing)
        {
            var p=body.Position-RiverStart;
            bool drawing=panel==null&&Input.IsKeyPressed(Key.Q)&&p.LengthSquared()<36*36&&
                !Traveling&&AquiferQuiet;
            bool flowing=aquiferTrace.Front>=0;
            if(aquiferTrace.Advance(p.X,p.Y,p.Z,dt,drawing)&&j.ReleaseAquifer(aquiferTrace))
            {
                Pulse(RiverEnd,2.4f,ChronicleMint,.8f);
                Notify("Water under glass · E at the east end, or open the outer atlas");SaveJourney();
            }
            else if(flowing&&aquiferTrace.Front<0)Notify("The water sank · Return to the gold lip");
        }
        PaintAquifer();
    }
}
