using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    Vector3 EchoSite => j.Route switch
    {
        1 => new(-159,0,-137), 2 => new(-171,13,-150),
        3 => new(-36,0,-77-8*Math.Min(2,j.EchoProgress)), 5 => new(246,0,-7),
        _ => default
    };
    bool NearOriginEcho => j.Realm==0 && j.PersonalEcho!=null && Near(EchoSite);

    void AddEchoJournal(VBoxContainer list)
    {
        if (j.PersonalEcho is not {} site) return;
        Button(list,(j.EchoResult?.Sign ?? "Optional   /   "+site.Title)+"   ·   "+site.Place,() =>
        {
            var note = Menu(site.Title+"   /   "+site.Place,
                (j.EchoResult!=null ? j.EchoAccount : site.Invitation) +
                (j.Realm == 0 ? "" : "\n\nReturn to Karakura through the realm gate."));
            if (j.Realm==0) Button(note,"Pin "+site.Place,PinEcho);
            Button(note,"Leave",Close);
        });
    }

    void PinEcho()
    {
        if (j.Realm==0 && j.PersonalEcho is {} site) SetTownPin(site.Title,EchoSite);
        else Close();
    }

    void InspectOriginEcho(string hint="")
    {
        if (!NearOriginEcho || j.PersonalEcho is not {} site) { Close(); return; }
        if (!CanReadHere) { Close(); Notify("Leave combat before following this memory."); return; }
        if (j.EchoResult is {} mark)
        {
            var memory = Menu(mark.Sign,j.EchoAccount);
            Button(memory,"Leave",Close);
            return;
        }
        if (j.EchoReady)
        {
            string outcome = j.Route switch
            {
                1 => "“Present!” A seventh hand rises in the window.",
                2 => "All three lights pass through the survey. Iori catches a loose thread.",
                3 => "The trail ends at a paw print. Something small and hungry watches you from under a stall.",
                _ => "The second hand writes from right to left. It hesitates where your name should go."
            };
            var choices = Menu(site.Title,outcome+"\n\nChoose what stays here. Your decision is permanent.");
            void Offer(EchoChoice choice) => Button(choices,choice.Action+"   /   "+choice.Sign,() =>
            {
                if (!NearOriginEcho || !CanReadHere || !j.LeaveEcho(choice.Mark)) { Close(); return; }
                RefreshEcho();
                InspectOriginEcho();
            });
            Offer(site.First);
            Offer(site.Second);
            Button(choices,"Decide later",Close);
            return;
        }

        int step = j.EchoProgress;
        string clue = j.Route switch
        {
            1 => "Six shadows stand at attention. Two rows of wet footprints face the doors. Count the pairs, including the small one.\n\n      II      II      II      II\n      II      II      ıı",
            2 => "Three roof lights form a square with the lower left corner dark. Rotate the torn survey until its missing corner covers that gap.\n\nMissing corner   /   "+
                (step switch { 0=>"upper left",1=>"upper right",_=>"lower right" }),
            3 => step switch
            {
                0 => "Salt glitters on the stones. Under the noise of the stalls you hear a stomach growl.",
                1 => "Three grains of rice stick to a trail of tiny paw prints. Maw goes very quiet.",
                _ => "A plum stone still warm from a small mouth. Half a rice ball lies beside it."
            },
            _ => "Rub charcoal over the plate and compare the cuts. Turning it over reverses the image."+
                ((step&1)!=0 ? "\n\nFront   /   The pen digs in on the left and lifts on the right." : "")+
                ((step&2)!=0 ? "\n\nBack, corrected for the turn   /   The cut starts deep on the right." : "")
        };
        var list = Menu(site.Title,hint+clue);
        void Act(string title,EchoAction action) => Button(list,title,() =>
        {
            if (!NearOriginEcho || !CanReadHere || j.EchoProgress != step) { Close(); return; }
            if (!j.ExamineEcho(action)) { InspectOriginEcho("A small shoe squeaks behind the sixth shadow. Count again.\n\n"); return; }
            RefreshEcho();
            if (j.Route==3 && !j.EchoReady)
            {
                var trail = Menu("Maw picks up the scent",j.EchoProgress==1 ?
                    "“Rice! Eight steps north between the stalls.”" : "“Plum skin. Another eight steps north. We’re close.”");
                Button(trail,"Pin the next scent",PinEcho);
                Button(trail,"Follow the trail",Close);
                return;
            }
            InspectOriginEcho();
        });
        switch (j.Route)
        {
            case 1:
                Act("Call six names",EchoAction.Six);
                Act("Call seven names",EchoAction.Seven);
                break;
            case 2:
                Act("Rotate clockwise",EchoAction.Turn);
                Act("Rotate counterclockwise",EchoAction.TurnBack);
                break;
            case 3:
                Act(step==0?"Taste the salt":step==1?"Pick up the rice":"Lift the plum stone",
                    step==0?EchoAction.Salt:step==1?EchoAction.Rice:EchoAction.Plum);
                break;
            case 5:
                if ((step&1)==0) Act("Rub the front",EchoAction.Face);
                if ((step&2)==0) Act("Turn the plate and rub the back",EchoAction.Reverse);
                if (step==3)
                {
                    Button(list,"The same hand, reflected",() => InspectOriginEcho("The copy already accounts for the turn. Compare where each stroke begins.\n\n"));
                    Act("Two hands writing in opposite directions",EchoAction.TwoHands);
                }
                break;
        }
        Button(list,"Leave",Close);
    }

    void RefreshEcho()
    {
        SaveJourney();
        Pulse(EchoSite,.65f,SpiritTone);
        audio.Play(AnimeSfxKind.KidoChime,1.05f,-11);
        BuildOriginEcho();
    }
}
