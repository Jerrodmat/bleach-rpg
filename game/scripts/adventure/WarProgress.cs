using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Adventure;

// The host counts time in each circle once per frame, even with multiple allies.
// A defender blocks only its own circle. Progress stays put during a retreat.
internal sealed class WarCapture
{
    public const int HoldSeconds = 3;
    public const float Radius = 2.6f;
    readonly float[] held = new float[2];
    readonly HashSet<long> participants = new();
    public int Contested { get; private set; }
    public bool Won => held[0] >= HoldSeconds && held[1] >= HoldSeconds;
    public int Percent(int ring) => held[ring]>=HoldSeconds ? 100 :
        Math.Min(99,(int)(100 * held[ring] / HoldSeconds + .0001f));
    public bool Blocked(int ring) => Percent(ring)<100 && (Contested & (1<<ring))!=0;
    public bool Helped(long id) => participants.Contains(id);

    public int Occupy(long id, int form, float life, float near, float far)
    {
        if (id <= 0 || form is <1 or >5 || !(life > 0) || Won) return 0;
        int mask = (near is >=0 and <=Radius ? 1 : 0) | (far is >=0 and <=Radius ? 2 : 0);
        if (mask != 0) participants.Add(id);
        return mask;
    }

    public void Advance(float dt, int occupied, int enemies)
    {
        if (!float.IsFinite(dt) || dt <= 0 || Won) return;
        Contested = enemies & 3;
        for (int i = 0; i < 2; i++)
            if ((occupied & ~Contested & (1<<i)) != 0)
                held[i] = Math.Min(HoldSeconds,held[i]+dt);
    }

    public void Mirror(int near, int far, int enemies)
    {
        held[0] = Math.Clamp(near,0,100)*HoldSeconds/100f;
        held[1] = Math.Clamp(far,0,100)*HoldSeconds/100f;
        Contested = enemies & 3;
    }
}

public sealed partial class Journey
{
    // A post is earned once per realm. Reclaiming changes who staffs it.
    [JsonInclude] private Banner[] WestPosts { get; set; } = new Banner[3];
    public Banner WestOwner => Awakened && WestPosts is {Length:3} &&
        WestPosts[Realm] is Banner.Home or Banner.Lantern ? WestPosts[Realm] : Banner.None;
    public bool WestHeld => WestOwner != Banner.None;
    public string WestBanner => WestOwner switch
    {
        Banner.Home => HomeFaction,
        Banner.Lantern => "Lantern Pact",
        _ => "Dusk patrol"
    };
    public string ClaimWest()
    {
        if (Allegiance == Banner.None) return "";
        bool first = !WestHeld;
        if (WestPosts is not {Length:3}) WestPosts = new Banner[3];
        WestPosts[Realm] = Allegiance;
        if (!first) return "West watch reinforced   ·   "+WestBanner;
        ChangeRenown(1);
        return Reward(30,20,$"West watch   ·   {WestBanner} {Reputation(Allegiance)}/6   ·   +20 coins");
    }
}
