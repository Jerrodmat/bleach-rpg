using System.Text.Json.Serialization;

namespace Adventure;

internal enum EchoAction { Six, Seven, Turn, TurnBack, Salt, Rice, Plum, Face, Reverse, TwoHands }
internal enum EchoMark { None, Register, Ribbon, Star, Compass, Bowl, Pack, Quill, Seal }
internal sealed record EchoChoice(EchoMark Mark,string Action,string Sign,string Memory,string After);
internal sealed record OriginEcho(string Title,string Place,string Invitation,EchoChoice First,EchoChoice Second)
{
    internal static readonly OriginEcho Cadet = new("The seventh pair","School clock",
        "Bellflower hears a child counting under the school clock. Find the wet shoes by the front doors.",
        new(EchoMark.Register,"Enter her on the class roll","Seat 7   /   Present",
            "Six voices call the next name together. A small voice answers for herself.",
            "Miki has signed up for the relay. She put you down as the anchor."),
        new(EchoMark.Ribbon,"Tie a relay ribbon to her place","Seat 7   /   Relay captain",
            "The ribbon tightens. Someone is practicing baton passes in the empty yard.",
            "Miki saved you a ribbon. Yours says ‘Second fastest.’"));
    internal static readonly OriginEcho Survey = new("A crooked north","School roof",
        "Take the west stairs at Karakura High. Iori’s survey shows three pinholes where the roof lights should be.",
        new(EchoMark.Star,"Leave a star for her father","The Archer",
            "Iori ties the loose thread to the brightest point. It holds even when the clouds come in.",
            "A note from Iori hangs below the star. ‘I let go. It stayed.’"),
        new(EchoMark.Compass,"Turn the thread into a way home","Homeward needle",
            "The needle swings toward the school stairs. A lost soul follows it down.",
            "Someone has polished the needle and added a tiny set of directions for a child."));
    internal static readonly OriginEcho Supper = new("The last rice ball","Lantern market",
        "Maw smells the cub’s supper between the stalls. Follow the crumbs north from the first lanterns.",
        new(EchoMark.Bowl,"Leave a whole bowl for the hidden cub","One full bowl",
            "A little snout appears. It pushes half the rice back to you.",
            "The cub has washed the bowl and filled it with plums for your journey."),
        new(EchoMark.Pack,"Split the rice among six bowls","Six places",
            "Five cubs come out to eat. They guard the sixth share until the smallest one arrives.",
            "Six clean bowls wait on the mat. A seventh has your tooth marks on the rim."));
    internal static readonly OriginEcho Rubbing = new("The other hand","River bridge",
        "Vela found a brass plate on the north rail. Copy both sides. One hand may have tried to speak over the other.",
        new(EchoMark.Quill,"Let the second hand write first","A second pen",
            "You let go of the pen. In a small careful hand someone writes, ‘My turn?’",
            "Morn has signed the bridge book twice. The second entry is a drawing of you."),
        new(EchoMark.Seal,"Give each hand its own seal","Twin seals",
            "Two seals press into the wax. Neither leaves a mark on the other.",
            "Morn left a letter under the new seal. ‘I’d like to borrow your coat.’"));
}

public sealed partial class Journey
{
    [JsonInclude] private int EchoStep { get; set; }
    [JsonInclude] private EchoMark EchoAnswer { get; set; }

    internal OriginEcho? PersonalEcho => OpeningActive ? null : Route switch
    {
        1 => OriginEcho.Cadet, 2 => OriginEcho.Survey, 3 => OriginEcho.Supper, 5 => OriginEcho.Rubbing, _ => null
    };
    internal EchoChoice? EchoResult => PersonalEcho is not {} site ? null :
        site.First.Mark == EchoAnswer ? site.First : site.Second.Mark == EchoAnswer ? site.Second : null;
    internal int EchoGoal => Route switch { 1 => 1, 2 or 3 => 3, 5 => 4, _ => 0 };
    internal int EchoProgress => EchoStep >= 0 && EchoStep <= EchoGoal ? EchoStep : 0;
    internal bool EchoReady => PersonalEcho != null && EchoProgress == EchoGoal;
    internal string EchoAccount => EchoResult is not {} answer ? "" :
        StoryChapter == StoryLength ? answer.After : answer.Memory;

    // Each action belongs to one origin. Rubbings use two independent bits so
    // the player can turn the plate over first, then compare the two copies.
    internal bool ExamineEcho(EchoAction action)
    {
        if (Realm != 0 || PersonalEcho == null || EchoResult != null || EchoReady) return false;
        int previous = EchoProgress;
        int next = (Route,action) switch
        {
            (1,EchoAction.Seven) => 1,
            (2,EchoAction.Turn) => previous+1,
            (2,EchoAction.TurnBack) => (previous+3)%4,
            (3,EchoAction.Salt) when previous == 0 => 1,
            (3,EchoAction.Rice) when previous == 1 => 2,
            (3,EchoAction.Plum) when previous == 2 => 3,
            (5,EchoAction.Face) => previous | 1,
            (5,EchoAction.Reverse) => previous | 2,
            (5,EchoAction.TwoHands) when previous == 3 => 4,
            _ => previous
        };
        if (next == previous) return false;
        EchoStep = next;
        return true;
    }

    internal bool LeaveEcho(EchoMark mark)
    {
        if (Realm != 0 || !EchoReady || EchoResult != null || PersonalEcho is not {} site ||
            (mark != site.First.Mark && mark != site.Second.Mark)) return false;
        EchoAnswer = mark;
        return true;
    }
}
