using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    bool AtPlatform => j.CanVisitPlatform && j.Realm == 0 && Near(PlatformSite);
    string PlatformPrompt => !CanReadHere ? "E Clear the nearby threat first" : j.Platform switch
    {
        PlatformStage.Safe => "E Read the paper lamp",
        PlatformStage.Joke => "E Inspect Neri’s chalk marks",
        PlatformStage.Found => "E Answer the bracelet",
        _ => "E Inspect the rail panel"
    };

    void AddPlatformJournal(VBoxContainer list)
    {
        if (!j.CanVisitPlatform || j.StoryChapter < 2) return;
        string title = j.PlatformAnswered ? "Neri’s crossing" : j.PlatformStory ? "Neri’s lead" : "Optional   /   Neri’s lead";
        Button(list,title+"    ·    "+Journey.RailSign,PlatformJournal);
    }

    void PlatformJournal()
    {
        var list = Menu("East road   /   "+Journey.RailSign,
            "Walk east past the job board. Look for the blue 01 panel on the north sidewalk just before the railway.\n\n" +
            (j.HasStub && j.Platform == PlatformStage.Blank ? Journey.AyaStub : j.PlatformClue) +
            (j.Realm != 0 ? "\n\nTake the realm gate back to Karakura Town." : ""));
        if (j.Realm == 0)
            Button(list,"Pin the rail panel",() => SetTownPin("Rail panel   /   01",PlatformSite));
        if (j.PlatformLeadReady && j.SecondAnswer(0))
            Button(list,"Replay the announcement",() => PlatformSignal(PlatformJournal));
        if (j.Platform != PlatformStage.Blank)
            Button(list,"Inspect the wet footprints",() => PlatformDiagram(PlatformJournal));
        Button(list,"Return to the field",Close);
    }

    void ReturnRelic()
    {
        Close();
        bool earned=j.Errands[j.Realm]==2;
        var quest=LocalMemory;
        string result=j.Collect(false);
        if(earned&&j.Errands[j.Realm]==3)
            result+=" · "+quest.Reward.Name+(j.HasTalent(quest.Perk)?" learned · F1 Passives":" · Awaken to use");
        Progress(result);
        if (j.Realm == 0 && j.HasStub && j.Platform == PlatformStage.Blank) PlatformJournal();
    }

    void OpenPlatform()
    {
        if (!AtPlatform) { Close(); return; }
        if (!CanReadHere) { Close(); Notify("Leave combat before using the rail panel."); return; }
        if (j.PlatformAnswered) { PlatformMemory(); return; }
        if (j.Platform == PlatformStage.Found) { PlatformReplies(); return; }
        if (!j.PlatformLeadReady)
        {
            var list = Menu("A blank service panel","A ticket slot and a silent receiver. Someone has scratched away the number.\n\n"+j.PlatformClue);
            Button(list,"Leave",Close);
            return;
        }
        PlatformPuzzle();
    }

    void PlatformSignal(Action back)
    {
        CancelPlatformFieldPulse();
        var list = Menu("Through the keepsake",Journey.Announcement+"\n\nThe number is missing. Your wrist jumps twice beneath the chime.");
        // The replay belongs to this exact menu, not the paused field.
        // Closing/replacing it or rebuilding the world cannot emit note two.
        var owner=panel!;
        PlayPlatformNote();
        var pair=owner.CreateTween();
        pair.TweenInterval(PlatformPulseProgress.SecondStart);
        pair.TweenCallback(Callable.From(()=>{
            if(IsInstanceValid(owner)&&!owner.IsQueuedForDeletion()&&panel==owner)PlayPlatformNote();
        }));
        Button(list,"Back",back);
        Button(list,"Leave",Close);
    }

    void PlatformPuzzle(string feedback = "")
    {
        if (!AtPlatform) { Close(); return; }
        bool signal = j.SecondAnswer(0);
        var list = Menu(signal ? "The service receiver" : "Aya’s ticket stub",
            feedback + (signal ? "Which signal hid under the chime?" :
            Journey.RailSign+"\n\nThe conductor’s stamp shows through the thin paper. If you hold the stub the right way, the two holes should frame the zero."));
        void Try(string label, PlatformInput input) => Button(list,label,() =>
        {
            if (!AtPlatform) { Close(); return; }
            if (!j.UncoverPlatform(input))
            {
                if (j.Platform != PlatformStage.Blank || !j.PlatformLeadReady) { OpenPlatform(); return; }
                if (signal) audio.Play(AnimeSfxKind.KidoChime,.74f,-9);
                PlatformPuzzle(signal ? "“Local train, platform one.” Just the ordinary service. Listen again.\n\n" :
                    "The holes frame the one. The conductor stamped the passenger side! Turn the stamp toward you.\n\n");
                return;
            }
            SaveJourney();
            RefreshPlatformArt();
            audio.Play(AnimeSfxKind.KidoChime,.8f);
            PlatformReplies();
        });
        if (signal)
        {
            Try("—  ·      Long, short",PlatformInput.LongShort);
            Try("·  ·      Short, short",PlatformInput.ShortShort);
            Try("·  —      Short, long",PlatformInput.ShortLong);
            Button(list,"Replay the announcement",() => PlatformSignal(OpenPlatform));
        }
        else
        {
            Try("Hold the stamp toward the sign",PlatformInput.StampOut);
            Try("Turn the stamp toward me",PlatformInput.StampIn);
        }
        Button(list,"Leave",Close);
    }

    void PlatformDiagram(Action back)
    {
        var list = Menu("Wet footprints   /   00",
            "Three pairs of shoes, all Neri’s size.\n\n     1   MIDDLE      →      2   CENTER      →      3   MIDDLE\n\n" +
            (Online ? "Follow them across the pavement. Listen for her steps." :
             j.Cleared > 0 ? "You recognize the rhythm of the Tollkeeper’s bell." :
             "The soles are dry where the bell missed her. Walk her steps under the sign to feel the rhythm."));
        Button(list,"Back",back);
        Button(list,"Walk the pavement",Close);
    }

    void PlatformReplies()
    {
        var list = Menu("Platform zero   /   00",
            "A second number shines on the pavement. Three pairs of wet footprints cross it.\n\nOne pull. Two. Three.   “Come get me.”");
        Button(list,"Two pulls. I’m safe.",() => ConfirmPulls(PlatformStage.Safe));
        Button(list,"Four pulls. Remember this?",() => ConfirmPulls(PlatformStage.Joke));
        Button(list,"Inspect the wet footprints",() => PlatformDiagram(OpenPlatform));
        Button(list,"Leave without answering",Close);
    }

    void ConfirmPulls(PlatformStage reply)
    {
        bool safe = reply == PlatformStage.Safe;
        var list = Menu(safe ? "Two pulls   /   I’m safe" : "Four pulls   /   Remember this?",
            (safe ? "Neri will leave a paper lamp at the crossing. Read it for a passenger’s account and a pin to the clinic stop." :
                "Neri will chalk a fourth mark on the rail sign. Read it for a childhood memory and a pin to the school stairs.") +
            "\n\nYour answer is permanent. Both places stay open.");
        Button(list,safe ? "Send two pulls" : "Send four pulls",() =>
        {
            if (!AtPlatform || !j.AnswerPlatform(reply)) { Close(); return; }
            SaveJourney();
            RefreshPlatformArt();
            reportIn = 0;
            PlatformMemory();
        });
        Button(list,"Choose again",OpenPlatform);
        Button(list,"Leave without answering",Close);
    }

    void PlatformMemory()
    {
        bool safe = j.Platform == PlatformStage.Safe;
        bool home = j.StoryChapter == Journey.StoryLength;
        var list = Menu(safe ? "A paper lamp" : "Chalk on the sign",
            safe ? (home ? "Two names on the lamp. Neri and "+wardrobe.Name+".\n\n" : "A light comes on beside the tracks.\n\n") +
                "Passenger   /   “A girl hung that lamp out of the window. I followed it to the clinic stop. My little boy was still there in his slippers.”" :
                (home ? "A fifth stroke now leans against the fourth.\n\n" : "A laugh breaks through the announcement. A fourth stroke appears in chalk.\n\n") +
                "Neri   /   “Remember hiding under the school stairs? Three pulls to call for help. Four when the emergency was that you’d dropped your ice cream.”");
        Button(list,safe ? "Pin the clinic stop" : "Pin the school stairs",() =>
        {
            if (j.Realm != 0) { Close(); return; }
            if (safe) SetTownPin("Clinic bus stop",BusPoints[3]);
            else SetTownPin("School roof stairs",new(-181,0,-135));
        });
        if (j.StoryReady) Button(list,j.StoryLabel,OpenStory);
        Button(list,"Inspect the wet footprints",() => PlatformDiagram(OpenPlatform));
        Button(list,"Leave",Close);
    }
}
