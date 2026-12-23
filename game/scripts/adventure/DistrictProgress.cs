namespace Adventure;

// Read the earned outcomes directly from this origin's save. Rebuilding a
// district or visiting a different host never grants another reward.
public sealed partial class Journey
{
    public string CrossingStory => (Realm,Route) switch
    {
        (0,1) => "A child has left a paper flower at the crossing. The name you heard in your blade is written on the stem.",
        (0,2) => "The sparrows have returned. Your silver thread now holds a row of tiny paper wishes.",
        (0,3) => "Six bowls wait by the tracks. This morning every one is empty, and the cubs are asleep in a heap.",
        (0,4) => "The driver opens the last train for one more passenger. Your bracelet tugs twice.",
        (0,5) => "A rubbing of your old name hangs beside the crossing. Someone has carefully filled in the missing stroke.",
        (1,1) => "A watchman draws a blade at sunrise and hears its name for the first time in years.",
        (1,2) => "The runners have copied your silver map. Even the youngest knows the way back from the wall.",
        (1,3) => "Small paw prints cross the archive floor. The guards leave the door ajar.",
        (1,4) => "Ren has strung two ticket stubs from the bell. They turn in the breeze like a pair of hands waving.",
        (1,5) => "A second signature appears on the bronze. This time the clerk saves a space for yours.",
        (2,1) => "One clear note carries the last voice out of the dunes. Your sword falls quiet.",
        (2,2) => "Travelers use the stars you traced to guide the water carts through the night.",
        (2,3) => "The pack calls from the ridge. Three small voices answer from the shade.",
        (2,4) => "A trail of brass tokens runs through the sand. At its end, someone has drawn two joined circles.",
        (2,5) => "Children carve their names on the cistern wall. The wind can no longer take them.",
        _ => ""
    };

    public string DistrictReport => RaidCleared ? CrossingStory :
        WestHeld ? $"The {WestBanner} watch now stocks the west road. Visit the banner after the fighting stops." :
        Cleared > Realm ? "The north road is open. On the south road, something still swallows the last note of the bell." :
        $"Defeat {BossName} to open the south road raid. You can help the settlements first.";
}
