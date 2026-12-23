using Godot;

namespace Adventure;

public partial class Expedition
{
    static readonly Destination[] StampSites=[
        new("West shrine",new(-164,8,41)),
        new("Lantern market",new(-36,0,-101)),
        new("Riverside ballpark",new(164,0,-20))
    ];
    static readonly string[] StampActions=["Make a wish","Answer the taiko","Throw the first pitch"];
    static readonly string[] StampMemories=[
        "A wish on the West shrine tablet reads, “Let my little brother see me in the crowd, just once.” Turn it over and there’s a red seven sewn into a scrap of jersey. A petal tugs east, toward Riverside ballpark.",
        "The taiko answers twice quickly, then holds a third note. A lantern seller grins. “That’s the cheer those two made up at Riverside!” On the lantern paper someone has drawn the long stairs of West shrine.",
        "The whole club signed the ball on home plate. One name is stitched into the seam in red. A voice calls from the left field bench. “One more pitch!” Follow the thread from the mound."
    ];
    static readonly Destination PitchBench=new("Left field bench",new(151,0,-53));
    readonly List<Label3D> stampSigns=[];

    void BuildStampRally()
    {
        stampSigns.Clear();
        ResetPitchRally();
        if(j.Realm!=0)return;
        foreach(var site in StampSites){
            var sign=Actor.Label(worldActors,site.Name,2.2f,new("ffe39d"));
            sign.Position+=site.Point;
            sign.VisibilityRangeEnd=25;
            sign.VisibilityRangeBegin=3;
            stampSigns.Add(sign);
        }
        RefreshStamps();
    }

    void RefreshStamps()
    {
        for(int i=0;i<stampSigns.Count;i++){
            bool done=j.VisitedTownSite(i);
            stampSigns[i].Text=(done?"◆   ":"◇   ")+StampSites[i].Name;
            stampSigns[i].Modulate=done?new("87f1d0"):new("ffe39d");
        }
    }

    int NearbyStamp()
    {
        if(j.AtPitchRally && !duel)
            for(int i=0;i<StampSites.Length;i++)if(Near(StampSites[i].Point) && RallyQuiet())return i;
        return -1;
    }

    bool RallyQuiet() => !ContractActive && !Participating && invader==null && TownActivityLock(reading:true).Length==0;
    bool NearPitchBench() => !duel && j.AtPitchRally && Near(PitchBench.Point) && RallyQuiet();

    void VisitStamp(int site)
    {
        bool replay=j.VisitedTownSite(site);
        var list=Menu(StampSites[site].Name+"   /   "+j.TownVisits+" of 3 stamps",StampMemories[site]);
        void Discover(Destination? pin)
        {
            Close();
            if(NearbyStamp()!=site)return;
            if(pin is {} target)SetTownPin(target.Name,target.Point);
            if(replay && pin!=null)return;
            string reward=j.VisitTownSite(site);
            PlayTownMoment(site);
            if(reward.Length>0){RefreshStamps();Progress(reward);}
        }
        Button(list,(replay?"Replay   ·   ":"")+StampActions[site],()=>Discover(null));
        void OfferPin(Destination target) =>
            Button(list,(replay?"Pin ":StampActions[site]+" + pin ")+target.Name,()=>Discover(target));
        foreach(int other in new[]{2,0,1})
            if(other!=site && !j.VisitedTownSite(other))OfferPin(StampSites[other]);
        if(site==2 || j.TownVisits+(replay?0:1)==3)OfferPin(PitchBench);
        Button(list,"Open map",OpenTownMap);
        Button(list,"Leave",Close);
    }

    void InspectPitchBench()
    {
        if(!NearPitchBench()){Close();return;}
        if(TryPitchFieldAnswer())return;
        string card="A glove rests in a jersey with a stitched seven. Inside is the pitcher’s scorecard. “Last game my big sister saw. I still save her seat.”\n\nA Lantern market ticket under the seat bears three marks. Two short, one long.";
        var list=Menu("One more pitch   /   Left field",j.SevenLit?
            "The boy has added a line to the scorecard. “I looked up this time. She was waving.” The seven still shines.":card);
        if(j.CanCallFromStands)
        {
            Button(list,"Call her from the stands",()=>ChoosePitchSeat());
            if(park!=null&&IsInstanceValid(park.Root))
                Button(list,"Try the cheer on the field",BeginPitchField);
        }
        if(j.SevenLit)Button(list,"Remember the wave",()=>{Close();if(NearPitchBench())PlayFamilyCheer();});
        OfferPassage(list);
        if(j.VisitedTownSite(2))Button(list,"Set the signed ball down",()=>{
            Close();
            if(NearPitchBench())ReturnSignedBall();
        });
        for(int i=0;i<3;i++){
            if(j.VisitedTownSite(i))continue;
            var target=StampSites[i];
            Button(list,"Pin "+target.Name,()=>{Close();if(NearPitchBench())SetTownPin(target.Name,target.Point);});
        }
        if(j.TownVisits==3)Button(list,"Review the three memories",()=>{
            if(!NearPitchBench()){Close();return;}
            var notes=Menu("The scorecard   /   Three memories",string.Join("\n\n",StampMemories));
            Button(notes,"Back to the bench",InspectPitchBench);
            Button(notes,"Leave",Close);
        });
        Button(list,"Leave",Close);
    }

    void ChoosePitchSeat(string hint="")
    {
        if(!NearPitchBench() || !j.CanCallFromStands){Close();return;}
        var list=Menu("Call her from the stands",hint.Length>0 ? hint :
            "From the field, read the marks on each seat. Which row of stitches matches the family cheer and points to the seven? Hold Q outside this menu to see the line from the mound.");
        foreach(var seat in Enum.GetValues<PitchSeat>())
            Button(list,seat+" seat   ·   "+OneMorePitch.Stripes(seat),()=>{
                if(!NearPitchBench() || !j.CanCallFromStands){Close();return;}
                if(!j.CallFromStands(seat)){ChoosePitchSeat(OneMorePitch.Hint(seat));return;}
                Close();
                PlayFamilyCheer();
                Progress("Two quick claps, one long. He looks up. She waves.");
            });
        Button(list,"Leave",Close);
    }

    void WaitInTown()
    {
        if(Online||j.Realm!=0)return;
        var list=Menu("Pass the time   /   "+TownPlan.Clock(TownClock),
            "Wait for another part of the day in Karakura. The streets, light and weather change. Combat, cooldowns and timed activities keep their own clocks.");
        foreach(var (hour,label) in new[]{(7f,"Morning commute"),(14f,"Afternoon"),(16.8f,"Passing shower"),(18f,"Sunset"),(20f,"Lanterns at night")}){
            Button(list,$"{TownPlan.Clock(hour*60-840)}   ·   {label}",()=>{
                Close();
                if(Online||j.Realm!=0)return;
                if(TownActivityLock() is {Length:>0} reason){Notify(reason);return;}
                world.LocalTimeOffset=Mathf.PosMod(hour*60-840-WorldTime,1440);
                Notify(label+"    ·    "+TownPlan.Clock(TownClock));
            });
        }
        Button(list,"Back to map",OpenTownMap);
    }
}
