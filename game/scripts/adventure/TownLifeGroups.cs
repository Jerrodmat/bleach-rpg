using Godot;

namespace Adventure;

public partial class Expedition
{
    // Two additional rigs suffice for all conversations. Locations are only
    // swapped beyond the range where the player could see both gatherings.
    readonly List<Actor> friends = new();
    string gathering = "";

    void BuildStreetPair()
    {
        friends.Clear();
        gathering = "";
        if (duel || j.Realm != 0) return;
        foreach (var outfit in new[]
        {
            new Look(2,6,0,Pigment:1,Fabric:1,Accent:2,Female:true),
            new Look(6,6,1,Pigment:0,Fabric:2,Accent:7,Build:Look.Lean)
        })
        {
            var actor = new Actor(worldActors,0,"",look:outfit);
            actor.Rig.WeaponSocket.Hide();
            actor.Tag.Hide();
            actor.Root.Hide();
            friends.Add(actor);
        }
    }

    void TickStreetPair(float dt)
    {
        if (friends.Count != 2) return;
        world.TeaGardenMemory(j.HasDeed(2));
        if (TickPitchCatch(dt) || TickPitchFamily(dt)) return;
        var cell = WorldLayout.CellAt(body.Position.X,body.Position.Z);
        var district = TownPlan.Quarter(cell.X,cell.Z);
        float hour = TownPlan.Hour(TownClock);
        (string place, Vector3 center, Vector3 span) = (cell.X,cell.Z) switch
        {
            (0,0) => ("Arcade", new Vector3(9,0,-16), Vector3.Back),
            (-1,-1) => ("School", new Vector3(-152,0,-134), Vector3.Right),
            (-1,0) => ("Shrine", new Vector3(-164,0,12), Vector3.Right*2),
            (-1,1) => ("Tea", new Vector3(-79,0,95), Vector3.Right),
            (1,-1) => ("Relay", new Vector3(103,0,-161), Vector3.Right*.83f),
            (0,-1) => ("Market", new Vector3(-36,0,-71), Vector3.Right*2),
            (1,0) => ("Field", new Vector3(149.5f,0,-24), Vector3.Right*1.5f),
            (2,_) => ("Bridge", new Vector3(264,0,cell.CenterZ+6.5f), Vector3.Right),
            (0,1) => ("Clinic", new Vector3(-16,0,121), Vector3.Right),
            _ => (district.ToString(), new Vector3(cell.CenterX+16,0,cell.CenterZ+6.95f), Vector3.Right)
        };
        bool open = place switch
        {
            "Clinic" => hour is >= 13 or < 8,
            "Tea" => hour is >= 8 and < 19,
            "Relay" => hour is >= 13 and < 22,
            _ => StreetShift.Meeting(district,hour)
        };
        // These pairs walk together, then turn to talk at each end. The
        // station walk stays beyond the open space around the receiver.
        var walk = place switch
        {
            "Tea" => new FootTraffic(false,-79,91,96,1.08f,8,0),
            "Relay" => new FootTraffic(false,103,-172,-157,1.26f,5,3),
            "Arcade" => new FootTraffic(false,9,-38,-16,1.38f,8,23),
            _ => default
        };
        int moving=0;
        if(walk.Speed>0)
        {
            var route=walk.At(WorldTime,center.X,center.Z);
            center.Z=route.Z;
            span=Vector3.Right*.81f;
            moving=route.Direction;
        }
        if (!open || center.DistanceSquaredTo(body.Position) > 34*34 ||
            MathF.Abs(center.X) > WorldLayout.Limit-2 || MathF.Abs(center.Z) > WorldLayout.Limit-2)
        {
            if (gathering != "") foreach (var actor in friends) actor.Root.Hide();
            gathering = "";
            return;
        }
        bool alert = false;
        foreach (var foe in foes)
            if (foe.Hp>0 && foe.A.Pos.DistanceSquaredTo(center)<36) { alert=true; break; }
        for (int i=0;i<2;i++)
        {
            var actor = friends[i];
            int sign = 2*i-1;
            bool placeNow = place != gathering || actor.Pos.DistanceSquaredTo(center)>25;
            actor.Pos = center + sign*span;
            var facing = moving!=0 ? Vector3.Back*moving :
                body.Position.DistanceSquaredTo(actor.Pos)<8 ? body.Position-actor.Pos : -sign*span;
            actor.Root.Rotation = Vector3.Up*Mathf.LerpAngle(actor.Root.Rotation.Y,Facing(facing),placeNow?1:dt*7);
            if (placeNow)
            {
                actor.Root.Show();
                actor.Root.ResetPhysicsInterpolation();
            }
            actor.LocalMotion=Vector3.Forward*walk.Speed;
            actor.Pose(WorldTime + 2.8f*i,dt,moving!=0,alert);
        }
        gathering = place;
    }

    bool NearStreetPair() => !duel && j.Realm==0 && practice==null && gathering.Length>0 && gathering!="Pitch" &&
        (body.Position.DistanceSquaredTo(friends[0].Pos)<7 || body.Position.DistanceSquaredTo(friends[1].Pos)<7);

    void TalkStreetPair()
    {
        float hour = TownPlan.Hour(TownClock);
        var (title,first,second) = gathering switch
        {
            "Arcade" when !j.SevenLit && RallyQuiet() => ("Outside the café",
                "That Riverside pitcher still saves the left field seat for his sister. She died last spring.",
                "I saw a ball roll uphill to the park. Twice it bounced, then once more, slow."),
            "Arcade" or "Central" => ("Outside the café",
                hour < 12 ? "The shutters came up all by themselves this morning." : "Two melon breads. One’s for whoever keeps sweeping the steps.",
                "They’re always gone by closing time. Even the crumbs."),
            "School" or "Campus" => ("Track club",
                hour < 9 ? "First one to the roof gets to ring the practice bell." : "We did six laps. The timekeeper counted seven.",
                "We left a lane empty for her. Same as last year."),
            "Shrine" when j.SevenLit => ("Pilgrims",
                "The boy came by to thank us for hanging his sister’s wish.",
                "He left a petal in the shape of a seven."),
            "Shrine" or "OldTown" => ("Pilgrims",
                "Climb slowly. Every step here has a name.",
                "I can hear my grandmother’s sandals somewhere ahead of us."),
            "Tea" when j.HasDeed(2) => ("The empty cups",
                "Mio left that red tray out on the veranda last night.",
                "There are two sets of footprints in the dew. One big, one small."),
            "Tea" => ("The morning blend",
                hour<12?"We put a seventh cup down for the gardener.":"There was steam coming off that empty cup again.",
                "He planted those irises before either of us was born. Let him have his tea."),
            "Relay" when j.HasDeed(2) => ("Radio club",
                "The emergency band went quiet. Should I try tuning it again?",
                "Leave it there. That boy finally got through."),
            "Relay" => ("Radio club",
                hour<18?"Wait until the array points east. The static drops right out.":"Do you hear that voice between the weather reports?",
                "It’s reading out the names on the containers across the river."),
            "Market" when j.VisitedTownSite(1) => ("Lantern sellers",
                "Two quick claps and a long one. That used to be just two kids at Riverside ballpark.",
                j.SevenLit ? "Tonight the whole street’s doing it." : "See the West shrine stairs drawn on that lantern? She used to race him up them."),
            "Market" => ("Lantern sellers",
                hour < 17 ? "The last stall still needs a light. Hand me that red one." : "Count the lanterns again. We only hung twelve.",
                "That little one’s floating. See how the wind misses it?"),
            "Field" when j.SevenLit => ("Ball club",
                "He still saves that seat. Now he waves first.",
                "Try switching the board off. Even after dark that seven stays lit."),
            "Field" when j.VisitedTownSite(2) => ("Ball club",
                "Who caught your pitch? None of us had a glove on.",
                "Try the left field bench, by the scoreboard. We heard the cheer from there."),
            "Field" when hour is >=12 and <17 => ("Ball club",
                "Two quick claps, then one long one. Again, from the top!",
                "We promised the pitcher we’d practice his sister’s cheer every afternoon."),
            "Field" => ("Ball club",
                "We lost a ball over the fence last spring. It landed back on the mound today.",
                "It’s the one with all our signatures. Still smells like new leather."),
            "Bridge" or "Riverside" => ("Anglers",
                "There’s a school of silver fish under the bridge. You can only see them in the reflection.",
                "I cast a line once. My reflection took the bait."),
            "Clinic" => ("Changing shifts",
                j.BusRestored ? "The first bus waited for her again." : "She stands outside every morning, even in the rain.",
                "Her father drove that route for twenty years."),
            "Industrial" => ("Night crew", "We chained the yard gate twice.", "Then why did I hear a forklift in there?"),
            "Heights" => ("Radio club", "From up here we can pick up a broadcast from below the river.",
                "Just three notes. Then the station clock, ticking backwards."),
            _ => ("Neighbors","Someone brings in my washing whenever it rains.","My brother used to do that for half this street.")
        };
        var list=Menu(title + "   /   " + TownPlan.Clock(TownClock), $"“{first}”\n\n“{second}”");
        if (gathering=="Arcade" && !j.SevenLit && RallyQuiet())
        {
            var target = j.VisitedTownSite(2) ? PitchBench : StampSites[2];
            Button(list,"Pin "+target.Name,()=>{
                Close();
                if (gathering=="Arcade" && NearStreetPair() && RallyQuiet()) SetTownPin(target.Name,target.Point);
            });
        }
        OfferPitchCatch(list);
        Button(list,"Ask for directions",OpenTownMap);
        Button(list,"Leave",Close);
    }
}
