using Godot;

namespace Adventure;

public partial class Expedition
{
    void MarkGuardianTrail()
    {
        int step=j.RealmVisitStep(j.Realm);
        if (step>=RealmVisits.For(j.Realm).Length) { Close();return; }
        var stop=RealmVisits.For(j.Realm)[step];
        SetTownPin(stop.Name,stop.Point);
    }

    void OfferGuardianPin(VBoxContainer list)
    {
        if (j.NeedsClue) Button(list,"Mark the "+j.Clue,()=>SetTownPin(j.Clue,CluePos));
        else if(j.BossReady) Button(list,"Mark the north road",()=>SetTownPin("North road",new(0,0,-24)));
    }

    void OfferPatternGuide(VBoxContainer list,Action back)
    {
        Button(list,"Study guardian pattern",()=>OpenGuardianPattern(back));
        list.GetChild<Button>(-1).Name="GuardianPatternButton";
    }

    void ShowGuardianClue()
    {
        if(j.Realm==0)
        {
            string finale=ReturningToll ? "Step back between the rings." : "Stay inside the last ring.";
            var lesson=Menu("The cracked bell",
                "Four pieces are missing. Each Bell Thief carries one. Inside the rim, a passenger has scratched a route through the Tollkeeper’s three strikes.\n\n" +
                "Follow the footprints. Leave the center. Step back in. "+finale+
                (j.BusGuardianLead.Length>0?"\n\n"+j.BusGuardianLead:""));
            lesson.AddChild(new TollChart(ReturningToll));
            if(j.KarakuraTrailAvailable&&!j.BusRestored&&!j.BossReady)
                Button(lesson,"Follow the last bus   ·   Route 7",OpenTownGuide);
            if(j.KarakuraTrailAvailable&&j.BossReady)OfferGuardianPin(lesson);
            if(GuardianPatternKnown)OfferPatternGuide(lesson,ShowGuardianClue);
            Button(lesson,"Continue",Close);
            return;
        }

        string account=j.Realm==1
            ? "Someone scratched four names into the clapper. The last one matches an undelivered letter. Shino will come if the watchman’s sister lights the lamps."
            : "A single drop falls from the bone onto the dry sand. Answer the voices trapped inside with the sound of rain and the Choir will come to you.";
        if(!j.TrailAvailable)
            account=j.Realm==1 ? "The seal is cold. The fallen guards carry four more stolen names." :
                "The song has faded. Four voices are still calling from inside the Dune Stalkers.";
        else if(j.TrailComplete) account=j.TrailAnswer;
        else if(!j.BossReady)
            account+="\n\n"+(j.Realm==1 ? "Follow the butterfly and carry the letter north." :
                "Hold Q near the crystals to see and hear the notes. Repeat the growing melody.")+
                " You can switch to the hunt at any point.";
        var list=Menu(j.Title, account+"\n\n"+j.Objective);
        if(j.TrailAvailable && !j.BossReady)
            Button(list,"Follow   ·   "+j.TrailTitle+"   /   "+RealmVisits.For(j.Realm)[j.RealmVisitStep(j.Realm)].Name,MarkGuardianTrail);
        OfferGuardianPin(list);
        if(GuardianPatternKnown)OfferPatternGuide(list,ShowGuardianClue);
        Button(list,j.BossReady?"Return":"Hunt on the roads",Close);
    }
}

// A silent, replayable diagram. It stays readable while the solo world is paused.
internal sealed partial class TollChart : Control
{
    readonly bool returning;
    public TollChart() : this(true) { }
    internal TollChart(bool returning)
    {
        this.returning=returning;
        CustomMinimumSize=new(0,166);
        MouseFilter=MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        float slot=Size.X/3;
        float unit=Math.Min(5,(slot-12)/22);
        var paper=new Color("f4e4c5");
        var edge=new Color("ef8d70");
        var ink=new Color("101926");
        var mint=new Color("85efda");
        DrawRect(new Rect2(Vector2.Zero,Size),new Color("0b1420"));
        for(int beat=0;beat<3;beat++)
        {
            var c=new Vector2(slot*(beat+.5f),66);
            var band=SignatureProgress.Band(beat,returning?TollPattern.Returning:TollPattern.Classic);
            bool split=band.Disc>0;
            DrawCircle(c,unit*11,ink);
            DrawCircle(c,unit*band.Outer,new Color("913f3a"));
            if(band.Inner>0)DrawCircle(c,unit*band.Inner,ink);
            if(split)DrawCircle(c,unit*band.Disc,new Color("913f3a"));
            foreach(int radius in new[]{4,8,11})
                DrawArc(c,unit*radius,0,Mathf.Tau,64,radius==band.Inner||radius==band.Outer||split?edge:new Color("465263"),1.15f,true);
            DrawCircle(c,2.5f,paper);
            bool outward=beat==0 || split;
            float sign=outward?1:-1;
            var feet=c+Vector2.Down*unit*(outward?5.8f:2.3f);
            for(int foot=-1;foot<=1;foot+=2)
            {
                var p=feet+new Vector2(foot*3,foot*2);
                DrawLine(p,p+Vector2.Down*sign*3,mint,4,true);
                DrawCircle(p-Vector2.Down*sign*3,1.6f,mint);
            }
            string action=beat==0?"OUT":beat==1?"IN":split?"OUT":"STAY";
            DrawString(ThemeDB.FallbackFont,new Vector2(slot*beat,147),$"{beat+1}   {action}",HorizontalAlignment.Center,slot,15,paper);
        }
    }
}
