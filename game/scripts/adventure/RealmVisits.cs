using BleachRpg.GodotGame.Audio;
using Godot;

namespace Adventure;

internal sealed record RealmVisit(string Name, Vector3 Point, string Prompt, string Scene,
    string Action, string After);

internal static class RealmVisits
{
    internal static RealmVisit[] For(int realm) => realm switch { 1 => Watch, 2 => Song, _ => [] };

    static readonly RealmVisit[] Watch =
    [
        new("Division courtyard",new(21,0,-32),"Inspect the dispatch box",
            "A black butterfly beats its wings against the rice paper. Beneath the lid lies an undelivered letter bearing the seal of a Rukongai watch post.\n\n“My sister still leaves a lamp at the north gate. Please tell her my watch is over.”",
            "Open the letter and release the butterfly",
            "The butterfly circles a faint return stamp. Another impression lies along the Sōkyoku approach."),
        new("Sōkyoku approach",new(-35,0,-88),"Recover the seal",
            "A chipped seal sits in a tray of vermilion ink. A brass plate lists the names of guards who never came back. One impression matches the butterfly’s wings.\n\nRen once told you why couriers stamp a parcel twice. The second mark promises it a way home.",
            "Make the return impression",
            "The red seal dries. A fine ribbon of light runs north along the wall, toward the lamp at the gate."),
        new("North gate",new(6,0,-184),"Deliver the letter",
            "Someone has been trimming the wick for so long that the little knife is worn to a sliver. The butterfly lands on the handle. From beyond the gate, a woman asks whether her brother’s watch is over.",
            "Leave the sealed letter beside the lamp",
            "“Then he can rest.” She takes the letter. Three lamps keep the road bright for anyone still coming home.")
    ];
    static readonly RealmVisit[] Song =
    [
        new("Quartz Hollow",new(-38,0,-41),"Listen to the quartz",
            "The wind catches in three hollow crystals. A voice beneath them asks if you remember rain. A single drop strikes the longest crystal and leaves a deep note in the sand.",
            "Repeat the first note",
            "The quartz answers with a low hum. The same sound travels northeast through the ribs of a giant."),
        new("Leviathan Ribs",new(38,0,-94),"Read the wind",
            "Wind picks up the deep note from the hollow. A second drop touches the shortest rib. Its high whistle carries over the dunes.",
            "Repeat the two notes",
            "Low, then high. A sliver of the sky above the Pale Court shivers like water."),
        new("Las Noches · Pale Court",new(0,0,-170),"Finish the rain song",
            "Beneath the false sky a third crystal hangs between two broken spires. Its voice falls midway between the deep note of the quartz and the high call of the ribs.",
            "Play the three notes in order",
            "Rain falls for a heartbeat. In a shallow pool beneath the bone the last pale face finally sees itself whole.")
    ];
}
