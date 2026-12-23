using BleachRpg.GodotGame.Audio;
using Godot;

namespace Adventure;

public partial class Expedition
{
    static readonly Vector3[] BusPoints = [new(24,0,-7), new(-121,0,-94), new(-74,0,-7), new(7,0,106)];
    static readonly string[] BusNames = ["Crossing", "School", "West road vending", "Clinic"];
    static readonly Color BusSignal = new("ffc479");
    static readonly Look[] Commuters =
    [
        new(2,6,0,Fabric:2,Accent:10,Female:true,Build:Look.Lean),
        new(7,6,1,Pigment:1,Fabric:10,Accent:5,Skin:3,Build:Look.Broad),
        new(8,6,2,Pigment:0,Fabric:7,Accent:2,Female:true),
        new(6,6,0,Pigment:1,Fabric:1,Accent:3,Build:Look.Lean)
    ];

    readonly List<Actor> commuters = new();
    readonly float[] commutePoseAge = new float[Commuters.Length];
    readonly List<Node3D> busLights = new();
    Actor? busDriver;
    Node3D? busWisp;
    float drinkReady;

    void BuildTownLife()
    {
        BuildTraffic();
        BuildStreetPair();
        BuildStalls();
        commuters.Clear();
        Array.Clear(commutePoseAge);
        busLights.Clear();
        busDriver = null;
        busWisp = null;
        if (duel || j.Realm != 0) return;
        for (int i = 0; i < BusPoints.Length; i++)
            busLights.Add(BuildBusProp((BusSite)i, BusPoints[i]));
        foreach (var outfit in Commuters)
        {
            var actor = new Actor(worldActors, 0, "", look:outfit);
            actor.Rig.WeaponSocket.Hide();
            actor.Root.Hide();
            actor.Tag.Hide();
            commuters.Add(actor);
        }
        busWisp = BuildBusWisp();
        if (!j.BusRestored)
        {
            busDriver = new Actor(worldActors, 0, "Isao   /   Route 7", look:
                new Look(7,6,0,Pigment:1,Fabric:7,Skin:3,Accent:5,Build:Look.Broad));
            busDriver.Rig.WeaponSocket.Hide();
            FitDriverCap(busDriver);
            busDriver.Root.Hide();
            busDriver.Tag.Modulate = new Color("acf9ea");
            busDriver.Tag.VisibilityRangeEnd = 12;
        }
        UpdateTimetables();
    }

    void UpdateTimetables()
    {
        for (int i = 0; i < busLights.Count; i++)
            busLights[i].Visible = i == (int)BusSite.Tea ? j.NextBusSite == BusSite.Tea : j.BusRestored;
        busDriver?.Root.Hide();
        busWisp?.Hide();
    }

    void TickTownLife(float dt)
    {
        if (duel || j.Realm != 0) return;
        TickTraffic(dt);
        TickStreetPair(dt);
        var p = body.Position;
        float hour = TownPlan.Hour(TownClock);
        TickStalls(dt,hour);
        for (int i = 0; i < commuters.Count; i++)
        {
            var person = commuters[i];
            bool shopping = i < MarketWalks.Length && hour is >= 19 and < 23;
            var schedule = shopping ? MarketWalks[i] : FootTraffic.Schedules[i];
            var (x,z,direction) = shopping ? schedule.At(WorldTime,-36,-84) : schedule.At(WorldTime,p.X,p.Z);
            var spot = new Vector3(x,0,z);
            float gap = p.DistanceSquaredTo(spot);
            if (gap > 45 * 45 || !FootTraffic.Clear(x,z) || (!shopping && !StreetShift.Working(i,hour)))
            {
                if (person.Root.Visible) person.Root.Hide();
                continue;
            }
            var axis = schedule.AlongX ? Vector3.Right : Vector3.Back;
            var curb = (schedule.AlongX ? Vector3.Back : Vector3.Right) * MathF.Sign(schedule.Lane);
            var facing = direction == 0 ? -curb : direction * axis;
            if (shopping && direction==0) facing=Vector3.Right*MathF.Sign(x+36);
            if (gap is > .2f and < 6 && direction == 0) facing = Flat(p - spot);
            bool startled = false;
            foreach (var foe in foes)
            {
                if (foe.Hp <= 0 || foe == practice || foe.A.Pos.DistanceSquaredTo(spot) > 25) continue;
                startled = true;
                break;
            }
            if (startled) spot -= curb * .45f;
            bool place = !person.Root.Visible || person.Pos.DistanceSquaredTo(spot) > 9;
            person.Pos = spot;
            person.Root.Rotation = Vector3.Up * (place ? Facing(facing) :
                Mathf.LerpAngle(person.Root.Rotation.Y, Facing(facing), 1 - MathF.Exp(-dt*10)));
            if (place)
            {
                person.Root.Show();
                person.Root.ResetPhysicsInterpolation();
            }
            person.LocalMotion = Vector3.Forward * schedule.Speed;
            commutePoseAge[i] += dt;
            if (!place && gap > 16*16 && commutePoseAge[i] < .08f) continue;
            person.Pose(WorldTime + i, commutePoseAge[i], direction != 0, startled);
            commutePoseAge[i] = 0;
        }

        if (busWisp == null || busDriver == null || j.BusRestored) return;
        var site = j.NextBusSite;
        var point = BusPoints[(int)site];
        bool sense = panel == null && practice == null && Input.IsKeyPressed(Key.Q) &&
            p.DistanceSquaredTo(point) < 40 * 40;
        busWisp.Visible = sense;
        bool found = sense && site is BusSite.School or BusSite.Clinic;
        if (sense)
        {
            busWisp.Position = point + Vector3.Up * (3.4f + .15f * MathF.Sin(WorldTime*2));
            busWisp.Rotation = new(0, WorldTime*1.6f, .8f);
        }
        bool showing = busDriver.Root.Visible;
        busDriver.Root.Visible = found;
        if (!found) return;
        busDriver.Pos = point + new Vector3(0, .12f + .045f * MathF.Sin(WorldTime*3), -1.15f);
        busDriver.Root.Rotation = Vector3.Up * Facing(p - busDriver.Pos);
        busDriver.Pose(WorldTime, dt, false);
        if (!showing) busDriver.Root.ResetPhysicsInterpolation();
    }

    void SenseTown()
    {
        if (duel || j.Realm != 0 || practice != null || j.BusRestored || j.Route == 0) return;
        var offset = Flat(BusPoints[(int)j.NextBusSite] - body.Position).Rotated(Vector3.Up,-yaw);
        hud.Signals.Add(new(new Vector2(offset.X,offset.Z), BusSignal, true));
    }

    BusSite? NearbyBusSite()
    {
        if (duel || j.Realm != 0 || practice != null) return null;
        for (int i = 0; i < BusPoints.Length; i++)
            if (Near(BusPoints[i])) return (BusSite)i;
        return null;
    }

    string TownLifePrompt()
    {
        if (NearbyStall() is int vendor) return vendor==0 ? "E Ramen stand" : "E Melon seller";
        if (NearbyBusSite() is not {} site)
            return NearStreetPair() ? "E Join the conversation" : NearbyCommuter() < 0 ? "" : "E Ask for directions";
        if (j.NextBusSite == site && site is BusSite.School or BusSite.Clinic)
            return Input.IsKeyPressed(Key.Q) ? "E Speak with Isao" : "Hold Q   ·   E Read the timetable";
        return site == BusSite.Tea ? "E Vending machine" :
            j.BusRestored ? "E Ride Route 7" : "E Read the timetable";
    }

    int NearbyCommuter()
    {
        if (duel || j.Realm != 0 || practice != null) return -1;
        for (int i = 0; i < commuters.Count; i++)
            if (commuters[i].Root.Visible && commuters[i].Pos.DistanceSquaredTo(body.Position) < 5) return i;
        return -1;
    }

    void AskCommuter(int who)
    {
        if (who < 0) return;
        var (name,before,after) = who switch
        {
            0 => ("Print shop clerk", "I printed a new schedule last week. Every copy came out blank except for one name. Isao.",
                "People have been coming in for pocket schedules all morning."),
            1 => ("Delivery runner", "I put a case of barley tea in Hana’s red machine on the west road. Every can’s accounted for but one.",
                "Hana ordered twice as much tea today. Can’t keep up with the morning crowd."),
            2 => ("Night nurse", "My friend says she hears the bus doors open when her shift ends. We lost that route months ago.",
                "Did you see her? First in line at the clinic with her fare already counted out."),
            _ => ("Track team captain", "Run past the school stop before sunrise and you’ll hear a man counting his passengers.",
                "I used to run all the way to practice. Now I have to find another excuse for being late.")
        };
        var list = Menu(name, "“" + (j.BusRestored ? after : before) + "”\n\n" + BusLead());
        Button(list, "Local guide", OpenTownGuide);
        Button(list, "Leave", Close);
    }

    string BusLead() => j.NextBusSite switch
    {
        BusSite.Crossing => "The crossing stop is east of Nao. A paper ticket flutters against the glass.",
        BusSite.School => "Hold Q and press E at the school stop, northwest of the crossing. Isao only appears in spirit sense.",
        BusSite.Tea => "Hana keeps his usual drink in a red vending machine west of Sidecar Market.",
        BusSite.Clinic => "Bring the cold tea to the clinic stop south of the crossing. Hold Q and press E to offer it to Isao.",
        _ => "The first bus is running again. In solo play, use E at any stop to ride for free."
    };

    void OpenTownGuide()
    {
        if (duel || j.Realm != 0) return;
        string note = BusLead();
        if(j.BusGuardianLead.Length>0)note+="\n\n"+j.BusGuardianLead;
        if (!j.BusRestored)
            note += "\n\nHold Q to follow the amber ring.   " + BearingTo(BusPoints[(int)j.NextBusSite]);
        note += "\n\n" + string.Join("\n",BusPoints.Select((p,i) => $"{BusNames[i]}     {BearingTo(p)}"));
        var list = Menu("The last bus   /   Route 7", note);
        if (!j.BusRestored)
        {
            int next = (int)j.NextBusSite;
            Button(list, "Mark " + BusNames[next], () => SetTownPin(BusNames[next], BusPoints[next]));
        }
        Button(list, "Street stories", OpenStreetStories);
        Button(list, "Back to town", Close);
    }

    void InteractTownLife()
    {
        if (NearbyStall() is int vendor) { TalkStall(vendor); return; }
        if (NearbyBusSite() is not {} site)
        {
            if (NearStreetPair()) TalkStreetPair();
            else AskCommuter(NearbyCommuter());
            return;
        }
        if (site == BusSite.Tea) { OpenVendingMachine(); return; }
        if (j.BusRestored) { OpenTimetable(site); return; }
        bool sensed = Input.IsKeyPressed(Key.Q);
        bool clue = j.Route > 0 && j.NextBusSite == site && (site == BusSite.Crossing || sensed);
        string line = !clue ? (j.Route == 0 ? "Select a journey to follow the missing driver." : BusLead()) :
            site switch
            {
                BusSite.Crossing => "A damp ticket sticks to the board. Someone has written on the back.\n\n“Please tell Isao his relief is here. He’s still waiting by the school. I can hear him calling out the stops.”",
                BusSite.School => "“Last stop, clinic. Watch your step. Sorry, force of habit. Is Hana still selling tea on the west road? I used to cool a can against my cheek after the last run.”",
                _ => "“I thought the night would never end. My daughter was on shift here. I always waited so she wouldn’t have to walk home alone.”\n\nA nurse steps out under the awning. Isao reaches for the tea."
            };
        var list = Menu("Route 7   /   " + BusNames[(int)site], line);
        if (clue)
            Button(list, site == BusSite.Crossing ? "Take the ticket" :
                site == BusSite.School ? "Ask about his usual drink" : "Share the tea and see him off",
                () => CompleteBusClue(site, sensed));
        Button(list, "Local guide", OpenTownGuide);
        Button(list, "Leave", Close);
    }

    void CompleteBusClue(BusSite site, bool sensed)
    {
        Close();
        if (NearbyBusSite() != site) return;
        string result = j.FindBusClue(site, sensed);
        if (result.Length == 0) return;
        UpdateTimetables();
        Pulse(BusPoints[(int)site], 1.35f, BusSignal);
        audio.Play(AnimeSfxKind.KidoChime);
        Progress(result);
        string reply = j.BusRestored ?
            "Isao gives the nurse a little wave. She pauses, smiles at the empty stop and takes the first bus home. The timetable lights flicker on across town." :
            site == BusSite.School ? "“Hana labels the cold one with a blue stripe. If I miss you here, I’ll be outside the clinic.”" :
            site == BusSite.Tea ? "A can rattles into the tray. Condensation runs across a small note. “For Isao, as always.   — Hana”" :
            "A tiny amber light slips out from under the ticket and drifts northwest.";
        var list = Menu("The last bus   /   Route 7", reply + "\n\n" + BusLead()+
            (j.BusRestored&&j.BusGuardianLead.Length>0?"\n\n"+j.BusGuardianLead:""));
        if(j.BusRestored&&j.KarakuraTrailAvailable)OfferGuardianPin(list);
        Button(list, "Local guide", OpenTownGuide);
        Button(list, "Continue", Close);
    }

    string TownActivityLock(bool reading=false)
    {
        if (RaidActive || WarActive || j.LocalRift || practice != null || courseGate != null ||
            (eventState.Lit > 0 && !eventState.Complete && EventProgress.Seconds(WorldTime) > 0))
            return "Finish the current activity first.";
        if (dodge > 0 || pending != null ||
            (reading ? !CanReadHere : MovementCombat || foes.Exists(f => f.Hp > 0 && Engaged(f))))
            return "Leave combat first.";
        return "";
    }

    void OpenVendingMachine()
    {
        string note = j.NextBusSite == BusSite.Tea ? "A can marked with a blue stripe has Isao’s name on it." :
            "Hana left change in the tray for the next traveler. Help yourself between fights.";
        var list = Menu("West road   /   Hana’s vending machine",note);
        if (j.NextBusSite == BusSite.Tea)
            Button(list,"Cold barley tea   ·   For Isao",() => CompleteBusClue(BusSite.Tea, false));
        if (drinkReady > time)
            Button(list,$"Restocking   ·   {Mathf.CeilToInt(drinkReady - time)} s",Close);
        else
        {
            Button(list,"Yuzu soda   ·   +25 HP", () => TakeDrink(true));
            Button(list,"Iced coffee   ·   +35 SP", () => TakeDrink(false));
        }
        Button(list,"Leave",Close);
    }

    void TakeDrink(bool soda, int? stall=null)
    {
        Close();
        if (drinkReady > time || (stall!=null ? NearbyStall()!=stall : NearbyBusSite()!=BusSite.Tea)) return;
        if (TownActivityLock() is { Length: > 0 } reason) { Notify(reason); return; }
        if (soda ? life >= MaxLife : energy >= 100) { Notify(soda ? "HP full" : "Spirit full"); return; }
        if (soda) life = Mathf.Min(MaxLife, life + 25);
        else energy = Mathf.Min(100, energy + 35);
        drinkReady = time + 45;
        Pulse(body.Position, .8f, cyan);
        audio.Play(AnimeSfxKind.KidoChime, 1.4f, -10);
        Notify(stall!=null ? (soda ? "Shoyu ramen   ·   HP restored" : "Chilled melon   ·   Spirit restored") :
            soda ? "Yuzu soda   ·   HP restored" : "Iced coffee   ·   Spirit restored");
    }

    string RideLock() => Online || OnlineBusy || PartyJoined ? "Bus travel is available in solo play." : TownActivityLock();

    void OpenTimetable(BusSite origin)
    {
        string reason = RideLock();
        var list = Menu("Route 7   /   " + BusNames[(int)origin],
            reason.Length == 0 ? "Your Route 7 pass covers the fare. Choose a stop." : reason);
        if (reason.Length == 0)
        {
            foreach (var site in new[] { BusSite.Crossing, BusSite.School, BusSite.Clinic })
            {
                if (site == origin) continue;
                Button(list, "Ride to " + BusNames[(int)site], () => RideBus(origin,site));
            }
        }
        Button(list, "Leave", Close);
    }

    void RideBus(BusSite origin, BusSite site)
    {
        Close();
        if (!j.BusRestored || NearbyBusSite() != origin || origin == BusSite.Tea || site == BusSite.Tea) return;
        if (RideLock() is { Length: > 0 } reason) { Notify(reason); return; }
        Vector3 landing = BusPoints[(int)site] + (site == BusSite.Crossing ? Vector3.Right : Vector3.Back) * 1.8f;
        world.Stream(landing,Vector3.Zero);
        ResetFlow();
        PlacePartyPlayer(landing);
        audio.Play(AnimeSfxKind.KidoChime);
        Notify("Route 7   ·   " + BusNames[(int)site]);
    }
}
