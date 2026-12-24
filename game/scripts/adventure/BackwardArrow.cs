using Godot;

namespace Adventure;

public partial class Expedition
{
    const string ArrowTitle="The Backward Arrow";
    static readonly Vector3 ArrowPrint=new(BackwardArrowTrial.X,0,BackwardArrowTrial.StartZ);
    static readonly Vector3 ArrowStreet=new(BackwardArrowTrial.X,0,BackwardArrowTrial.FinishZ);
    BackwardArrowTrial? arrowTrial;
    Node3D? arrowPaint;
    Label3D arrowLegend=null!;
    MeshInstance3D arrowRoute=null!,arrowSign=null!;
    bool ArrowSolo=>BackwardArrowTrial.Enabled&&!duel&&!Online&&!OnlineBusy&&!Guest&&!PartyJoined&&
        !inDojo&&dojo==null&&life>0&&!j.IsTestRun;
    bool ArrowLocal=>ArrowSolo&&j.BackwardArrowAvailable;
    bool ArrowQuiet=>ArrowLocal&&!HasFieldActivity&&!Participating&&invader==null&&clash==null&&
        !PitchCatchActive&&TownActivityLock(reading:true).Length==0;
    bool ArrowGround=>body.IsOnFloor()&&!Flying&&!AirWalking&&!WallRunning&&!Traveling;
    bool AtArrow=>ArrowLocal&&j.BackwardArrow!=BackwardArrowStage.Offered&&
        BackwardArrowTrial.AtPrint(RidePoint(body.Position));
    bool ArrowInteraction=>AtArrow||arrowTrial!=null&&ArrowLocal;
    bool ArrowDone=>j.BackwardArrow is BackwardArrowStage.Street or BackwardArrowStage.Shadow;
    bool ArrowShadow=>j.BackwardArrow is BackwardArrowStage.Shadow or BackwardArrowStage.ShadowProof;
    bool ArrowHidden=>ArrowDone&&ArrowShadow&&!Input.IsKeyPressed(Key.Q);
    string ArrowEnding=>ArrowShadow?
        "The brass button fits. Mei fastens her coat and raises a hand. For the first time, the shadow waves back.\n\n"+
        "“You can go home now. I’ve got the late watch.” Rui still gives directions by hand.":
        "The first commuter to follow the new line stops to press a thumb to the paint.\n\n"+
        "“That was Mum’s signature. I thought I was the only one who knew.” Rui puts away his brush. Mei takes the lost souls across herself.";
    string ArrowLead=>j.BackwardArrow switch {
        BackwardArrowStage.Offered=>j.HeardResident(1)?"Ask Rui about the wet paint on the east road.":
            "Speak to Rui on the east road. Listen to his story about the station signs.",
        BackwardArrowStage.Commissioned=>"East road · Turn south beneath the railway. Stand on the print at the first pillar and press E. Either trace can be retried until one succeeds.",
        BackwardArrowStage.StreetProof=>"Your chalk held. Tell Rui on the east road whose thumbprint appeared beside yours.",
        BackwardArrowStage.ShadowProof=>"A woman in a station coat followed the last carriage. Tell Mei on the west road who held the gate.",
        _=>ArrowEnding+"\n\nReturn to the south pillar for "+(ArrowShadow?"the route to the realm gate. Hold Q to reveal the ink.":"directions along Route 7.")};

    void AddArrowStory(VBoxContainer list)
    {
        if(!ArrowSolo)return;
        if(j.Realm!=0&&j.BackwardArrow!=BackwardArrowStage.Offered&&!ArrowDone)
        {
            Button(list,ArrowTitle+"   ·   Return to Karakura",()=>{
                if(ArrowSolo&&j.Realm!=0)SetTownPin("Realm gate · Karakura",gatePos);
            });
            return;
        }
        if(!ArrowLocal)return;
        string next=j.BackwardArrowRoad switch{1=>"Rui",2=>"Mei",_=>ArrowDone?"Remember":"South pillar"};
        Button(list,ArrowTitle+"   ·   "+next,()=>{
            if(!ArrowLocal){Close();return;}
            var page=LedgerShell("BackwardArrowJournal",ArrowTitle,"Karakura   /   Optional solo story",out _);
            LedgerText(page,ArrowLead,19,"f6e5ca");
            LedgerText(page,"Leave combat and other field activities first. Hold Q for the green signal.",16,"b9c9dc");
            Button(page,ArrowDone?"Pin the painted pillar":"Track the next scene",PinArrow);
            Button(page,"Back to Journey",JourneyOverview);
        });
    }

    void PinArrow()
    {
        if(!ArrowLocal){Close();return;}
        int road=j.BackwardArrowRoad;
        if(road<0){SetTownPin("South pillar · Beneath the tracks",ArrowPrint);return;}
        if(road>=walkers.Count){Close();return;}
        SetTownPin(new Destination(road==1?"Rui · East road":"Mei · West road",walkers[road].Spot,ArrowRoad:road));
    }

    // Arrival depends on the real E interaction. A sleeping render transform,
    // a closer prompt, or a fight must not consume the player's moving pin.
    bool WaitForArrowResident()
    {
        if(townPin is not {} pin||pin.ArrowRoad<0)return false;
        int road=pin.ArrowRoad;
        if(!ArrowLocal||road!=j.BackwardArrowRoad||road>=walkers.Count){townPin=null;return false;}
        townPin=pin with{Point=walkers[road].Spot};
        return NearbyResident()!=road||!ArrowQuiet||Prompt()!=ResidentPrompt();
    }

    void OfferArrowResident(VBoxContainer list,int road)
    {
        bool Here()=>road is 1 or 2&&ArrowQuiet&&NearbyResident()==road&&j.HeardResident(1)&&
            (j.BackwardArrowRoad==road||ArrowDone);
        if(!Here())return;
        PauseNameResident(road);
        var owner=panel;
        var stage=j.BackwardArrow;
        Button(list,(ArrowDone?"Remember   ·   ":"Local story   ·   ")+ArrowTitle,()=>{
            if(panel!=owner||!Here()||stage!=j.BackwardArrow)return;
            string line=stage switch {
                BackwardArrowStage.Offered=>"“Mum always left space for a thumbprint beside the arrow. She said a stranger ought to know a person had been there.”\n\n"+
                    "Rui turns his hand over. “I buried her brush on Sunday. This morning the paint was wet. Mei, the crossing keeper, saw a shadow come through before the train. Can you read the print under the railway?”",
                BackwardArrowStage.StreetProof=>"“Two prints? Mine used to fit inside hers.” Rui takes off his glove. “Show me where to put the third.”",
                BackwardArrowStage.ShadowProof=>"“She wore a station coat? She gave it to me when she retired. One button missing, and she promised to come back to sew it on.”",
                _=>ArrowShadow?(road==1?"“I point with my whole arm now. Just like she did.”":"“I hold the gates a little longer. Some of them walk slowly.”"):
                    (road==1?"“There are thirty prints now. I might have to move the arrow.”":"“When they come across I make sure someone knows their names.”")};
            var page=Menu(walkers[road].Person.Name+"   /   "+ArrowTitle,line);
            PauseNameResident(road);
            var scene=panel;
            if(!ArrowDone)
            {
                bool start=stage==BackwardArrowStage.Offered;
                Button(page,start?"Read the print for Rui":road==1?"Make room for Rui’s print":"Give Mei the brass button",()=>{
                    if(panel!=scene||stage!=j.BackwardArrow||!Here()||
                        !(start?j.BeginBackwardArrow(road):j.FinishBackwardArrow(road)))return;
                    SaveJourney();
                    var result=Menu(ArrowTitle,ArrowLead);
                    PauseNameResident(road);
                    Button(result,start?"Track the south pillar":"Visit the finished sign",PinArrow);
                    Button(result,"Return to the field",Close);
                });
            }
            else Button(page,"Pin the painted pillar",PinArrow);
            Button(page,"Leave",Close);
        });
    }

    string ArrowPrompt()
    {
        if(!ArrowInteraction)return "";
        if(!ArrowQuiet||!ArrowGround)return "E Land and finish combat or activities first";
        if(arrowTrial is {Shadow:true} run)return run.Held>0?"Q Hold through the last car · E Cancel":"Q Hold here · "+ArrowTrainHint()+" · E Cancel";
        if(arrowTrial!=null)return "E Cancel · Walk the chalk  "+BearingTo(ArrowStreet);
        if(ArrowHidden)return "Q Hold to reveal the mark, then press E";
        return ArrowDone?ArrowShadow?"E Read the gate keeper’s mark":"E Read the Route 7 arrow":"E Inspect the wet print";
    }
    string ArrowTrainHint()
    {
        // Same 768 m service spacing and 23 m/s as KarakuraRail.TickTown.
        float z=world.RailTrainPosition.Z;
        float front=ArrowPrint.Z-BackwardArrowTrial.HalfTrain;
        if(z>=front&&z<=ArrowPrint.Z+BackwardArrowTrial.HalfTrain)return "Train overhead";
        return $"Train in {Mathf.CeilToInt(Mathf.PosMod(front-z,768f)/23f)}s";
    }
    void InspectArrow()
    {
        if(arrowTrial!=null){arrowTrial=null;Notify("Trace cancelled · Retry at the print");return;}
        if(!AtArrow||!ArrowQuiet||!ArrowGround||ArrowHidden){Notify(ArrowPrompt());return;}
        if(j.BackwardArrow!=BackwardArrowStage.Commissioned)
        {
            string guide=ArrowShadow?
                j.CanTravel(1)?"A line of thumbprints points toward the realm gate.":"The prints lead to the realm gate. Defeat the Tollkeeper to open it.":
                j.BusRestored?"The first bus home stops outside the clinic.":BusLead();
            var note=Menu(ArrowTitle,ArrowDone?ArrowEnding+"\n\n"+guide:ArrowLead);
            if(!ArrowDone)Button(note,"Track the next scene",PinArrow);
            else
            {
                var goal=ArrowShadow?new Destination("Realm gate",gatePos):
                    j.BusRestored?new Destination("Route 7 · Clinic",BusPoints[(int)BusSite.Clinic]):
                    new Destination("Route 7 · "+BusNames[(int)j.NextBusSite],BusPoints[(int)j.NextBusSite]);
                var owner=panel;
                Button(note,"Pin "+goal.Name,()=>{
                    if(panel==owner&&AtArrow&&ArrowQuiet&&ArrowGround&&ArrowDone)SetTownPin(goal);
                });
            }
            Button(note,"Leave",Close);return;
        }
        var list=LedgerShell("BackwardArrowDecision",ArrowTitle,
            "A woman in a station coat holds a brush against the concrete. “Every time I point the dead toward the gate, the living follow. I only have enough paint for one line.”",out var scene);
        LedgerText(list,"The first trace you finish is permanent. Press E or open a menu to cancel an attempt.",17,"f4ce91");
        void Choice(bool shadow,string title,string copy,string action)
        {
            var card=LedgerCard(list,title,shadow?"92e6eb":"ffd08f",shadow?Motif.Wing:Motif.Star,shadow?"ArrowShadowCard":"ArrowStreetCard");
            LedgerText(card,copy,17,"d8e4ee");
            Button(card,action,()=>{
                if(panel!=scene||!AtArrow||!ArrowQuiet||!ArrowGround||j.BackwardArrow!=BackwardArrowStage.Commissioned)return;
                Close();
                if(!shadow&&!BackwardArrowTrial.Clear(world.RailTrainPosition.Z))
                {Notify("Wait for the last car, then press E again.");return;}
                arrowTrial=new(shadow,RidePoint(body.Position));
                Notify(shadow?"Stay still · Hold Q through the last car":"Walk the chalk to the road · No Shift");
            });
        }
        Choice(false,"Leave a street sign","Walk north along the chalk between trains. Rui can mark the next Route 7 stop. Mei will guide the dead by hand.","Trace the street in chalk");
        Choice(true,"Keep a spirit crossing","Stay on the print. Hold Q for the final second of the passing train, until its tail clears. Mei can mark the realm gate. Rui will direct commuters by hand.","Wait with the shadow");
        LedgerText(list,ArrowTrainHint()+"   ·   Time resumes in the field.",16,"b9c9dc");
        Button(list,"Leave the print untouched",Close);
    }

    void TickArrow(float dt)
    {
        if(arrowPaint==null)return;
        if(!ArrowLocal||j.BackwardArrow==BackwardArrowStage.Offered)
        {arrowTrial=null;arrowPaint.Visible=false;return;}
        var p=body.Position;
        if(arrowTrial is {} run)
        {
            var train=world.RailTrainPosition;
            run.Sample(RidePoint(p),train.Z,dt,Engine.GetPhysicsFrames(),
                train.X==ArrowPrint.X&&panel==null&&ArrowQuiet&&ArrowGround,Input.IsKeyPressed(Key.Q));
            if(run.Failed)
            {
                arrowTrial=null;
                Notify("The line broke · Return to the print and press E");
            }
            else if(run.Complete)
            {
                arrowTrial=null;
                if(j.TraceBackwardArrow(run))
                {
                    SaveJourney();
                    var page=Menu(ArrowTitle,run.Shadow?
                        "A woman steps out of the last carriage’s shadow. She slips a brass button into your palm. “For Mei. I hope she still has a needle.”":
                        "A thumbprint blooms at the tip of the arrow. You press yours into the wet chalk beside it. A woman laughs. “Leave a little room for my son.”");
                    LedgerText(page,ArrowLead,16,"f4ce91");
                    Button(page,"Track the next scene",PinArrow);
                    Button(page,"Leave",Close);
                }
            }
        }
        arrowPaint.Visible=ArrowPrint.DistanceSquaredTo(p)<48*48;
        if(!arrowPaint.Visible)return;
        bool shadow=ArrowShadow||arrowTrial is {Shadow:true};
        arrowRoute.Visible=arrowTrial is {Shadow:false}||ArrowDone&&!shadow;
        arrowSign.Visible=!ArrowHidden;
        string label=ArrowDone?shadow?"Q   /   The crossing":"Route 7":
            arrowTrial is {Shadow:false}?"Chalk   ·   Walk north":
            arrowTrial is {Shadow:true}?ArrowTrainHint():"The Backward Arrow";
        if(arrowLegend.Text!=label)arrowLegend.Text=label;
    }
}
