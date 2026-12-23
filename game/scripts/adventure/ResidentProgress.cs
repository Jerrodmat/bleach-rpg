using System;
using System.Text.Json.Serialization;

namespace Adventure;

// The same elapsed time gives every party member the same positions. Each
// lane has a short pause by the square and a longer stop at the far end.
internal static class ResidentWalk
{
    public readonly record struct Stop(float X, float Z, int Direction);

    public static Stop At(int road, float seconds)
    {
        float start = road switch { 0 => 8, 1 => 10, _ => 12 };
        float end = road switch { 0 => 19, 1 => 34, _ => 31 };
        float duration = (end-start)/1.5f;
        float cycle = 2*duration + 11;
        float phase = (seconds + road*8) % cycle;
        if (phase < 0) phase += cycle;
        float outward = Math.Clamp(phase-6,0,duration);
        float inward = Math.Clamp(phase-11-duration,0,duration);
        float offset = start + (outward-inward)*1.5f;
        int direction = outward>0 && outward<duration ? 1 : inward>0 ? -1 : 0;
        return road switch
        {
            0 => new(4.5f,offset,direction),
            1 => new(offset,4.5f,direction),
            _ => new(-offset,-4.5f,direction)
        };
    }
}

public sealed partial class Journey
{
    // Bit positions belong to the three roads in each realm, not to a model.
    [JsonInclude] private int Voices { get; set; }
    public bool HeardResident(int road) => road is >=0 and <3 && (Voices & (1 << (3*Realm+road))) != 0;
    public int LocalVoices => (HeardResident(0)?1:0) + (HeardResident(1)?1:0) + (HeardResident(2)?1:0);
    public string HearResident(int road)
    {
        if (Route==0 || road is <0 or >2 || HeardResident(road)) return "";
        Voices |= 1 << (3*Realm+road);
        return LocalVoices==3 ? Reward(15,8,RealmName+" voices   ·   +8 coins") : $"Local voices   ·   {LocalVoices}/3";
    }

    // Locals remember the missing bell differently. Avoid revealing the
    // resolution of the player's story before the last chapter.
    public string StreetMemory => (Realm,Route) switch
    {
        (0,1) => "A girl waits here after school. I counted her footprints once. The left shoe made two sets.",
        (0,2) => "Someone strung a silver line between the roofs. Every sparrow in town sleeps facing the same way.",
        (0,3) => "Six little bowls by the tracks. Every morning someone divides a single rice ball between them.",
        (0,4) => "A girl on the last train pulled the stop cord twice. You held your wrist when I said that.",
        (0,5) => "I saw a woman test a chisel on the crossing bell. I’d swear the bell bit her back.",
        (1,1) => "The school records came through here on a cart. Someone had left a child's coat folded on top.",
        (1,2) => "A surveyor brought us a map of the stars. He asked for one copy with the sky left blank.",
        (1,3) => "There were paw prints in the sealing wax. A guard tried to wipe them off and they came right back.",
        (1,4) => "A train ticket blew over the wall. The punch mark was still warm.",
        (1,5) => "A clerk asked how many signatures a single mask could leave. Nobody wanted to lend him ink.",
        (2,1) => "I heard a child counting voices out in the dunes. She stopped just long enough for me to answer.",
        (2,2) => "A thread ties the tip of that tower to a star. At dawn you can hear it hum.",
        (2,3) => "Little ones used to follow the long shadows. We leave bowls on the sand so they can find us again.",
        (2,4) => "Put your ear to the ground. The rails down there still sing when a carriage goes by.",
        (2,5) => "Walk under that arch alone. Count how many times your footsteps answer.",
        _ => "Nao is looking for someone who can still hear the crossing bell."
    };
}
