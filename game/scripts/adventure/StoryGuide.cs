using Godot;

namespace Adventure;

public partial class Expedition
{
    Label3D? storyMarker;

    bool HasFieldActivity => practice != null || courseGate != null || ContractActive ||
        RaidActive || WarActive || trackedPost != null;
    // An injured patrol may still be pursuing from 48 m away behind a block.
    // Only the immediate threat should suppress a conversation at a landmark.
    bool CanReadHere => !MovementCombat && !foes.Exists(f=>f.Hp>0 && Engaged(f) &&
        (f.Heavyweight || f.A.Pos.DistanceSquaredTo(body.Position)<=100 && ClearTownPath(body.Position,f.A.Pos)));
    bool CanReadInField => j.StoryReady && !HasFieldActivity && invader == null && CanReadHere;

    string StoryPrompt()
    {
        string nearby = Prompt();
        return nearby.Length == 0 && CanReadInField ? $"E Read chapter {j.StoryChapter + 1}" : nearby;
    }

    void StoryInteract()
    {
        if (CanReadInField && Prompt().Length == 0) OpenStory();
        else Interact();
    }

    // Navigation can point around corners. Attack targeting requires a clear shot
    // and also includes practice dummies and bosses, which don't count as hunt kills.
    Foe? HuntMark()
    {
        Foe? best = null;
        float nearest = float.MaxValue;
        foreach (var foe in foes)
        {
            if (foe.WorldId is < 1 or > 6 || foe.Hp <= 0 || Friendly(foe)) continue;
            if (foe == focus) return foe;
            float gap = foe.A.Pos.DistanceSquaredTo(body.Position);
            if (gap >= nearest) continue;
            best = foe;
            nearest = gap;
        }
        return best;
    }

    void UpdateStoryObjective()
    {
        if (HasFieldActivity)
        {
            if (IsInstanceValid(storyMarker)) storyMarker!.Hide();
            return; // The activity owns the objective panel until it finishes.
        }

        var step = Guest && invader != null
            ? new StoryGuide("The east rift", $"Defeat {FoeName(invader)}   ·   {hostRiftTime} s", StoryTarget.Invader)
            : j.GuideStep(Guest);
        var main=step;
        // A selected destination replaces the story marker until arrival or cancellation.
        Vector3? waypoint = null;
        if (townPin is {} pin && step.Target != StoryTarget.Invader)
        {
            waypoint = pin.Point;
            float rise = pin.Point.Y-body.Position.Y;
            string height = MathF.Abs(rise)>3 ? $"   {(rise>0?"↑":"↓")} {MathF.Abs(rise):0} m" : "";
            step = new("Map pin",pin.Name+height+"\nZ   ·   Clear pin to resume story");
        }
        else if (trackingLights && step.Target != StoryTarget.Invader && !eventState.Complete &&
            EventProgress.Seconds(WorldTime)>0)
        {
            for (int i=0;i<eventSites.Length;i++)
                if (eventState.Available(j.Realm,i) && (waypoint==null ||
                    body.Position.DistanceSquaredTo(eventSites[i]) < body.Position.DistanceSquaredTo(waypoint.Value)))
                    waypoint = eventSites[i];
            if (waypoint!=null) step = new(EventTitle,"Light the marked beacon",Done:eventState.Lit,Total:4);
        }
        if (waypoint==null && j.SharedTask == PartyTask.Master && step.Target != StoryTarget.Invader)
        {
            if (Form == 5 && j.ReleaseUnlocked && !Released)
                step = release.Charge == 100 ? new("Mask memories","V   ·   Activate release") :
                    new("Charge release","Land hits on live enemies",StoryTarget.Enemy,release.Charge,100);
            if (step.Target == StoryTarget.None)
            {
                if (foes.Exists(f => f.Hp > 0 && Engaged(f)))
                {
                    if(Form!=5)step = new("Leave combat","Return to Nao for safety",StoryTarget.Mentor);
                }
                else if (Released) step = new("Mastery","Wait for release to end");
            }
        }

        if(waypoint==null && j.FollowForms)step=FormObjective(step);
        if(waypoint==null && step.Target!=StoryTarget.Invader)ShowPathHud(step.Heading==main.Heading);
        Vector3? destination = waypoint ?? (step.Target switch
        {
            StoryTarget.Mentor => mentorPos,
            StoryTarget.Courier => courierPos,
            StoryTarget.Relic => memoryPos,
            StoryTarget.Gate => gatePos,
            StoryTarget.Clue => CluePos,
            StoryTarget.Guardian => Guardian?.A.Pos,
            StoryTarget.Board => boardPos,
            StoryTarget.Invader => invader?.A.Pos ?? breachSite,
            StoryTarget.Enemy => HuntMark()?.A.Pos,
            _ => null
        });
        hud.Track(step,destination is Vector3 goal ? BearingTo(goal) : "");
        if (destination is Vector3 point)
        {
            float horizontal = Flat(body.Position-point).Length();
            if (horizontal <= 3.6f && Mathf.Abs(body.Position.Y-point.Y) > 3)
                hud.Objective += body.Position.Y > point.Y ? "\nCtrl   ·   Descend" : "\nSpace   ·   Ascend";
            if (Near(point)) destination = null;
        }
        else if (step.Target == StoryTarget.Enemy) hud.Objective += "\nWaiting for the next patrol";
        else if (step.Target == StoryTarget.Guardian && Guest) hud.Objective += "\nLeader must finish the hunt";

        if (destination is Vector3 target) MarkGoal(step.Target, target);
        else if (IsInstanceValid(storyMarker)) storyMarker!.Hide();

        if (PartyJoined && step.Target==StoryTarget.Guardian && Guardian is {} boss)
            hud.Objective += !j.BossReady ? "\nGuardian · Assist only" :
                body.Position.DistanceTo(boss.A.Pos) <= SharedStoryProgress.Radius ?
                "\nGuardian credit · In range" : $"\nMove within {SharedStoryProgress.Radius} m for credit";
    }

    void MarkGoal(StoryTarget type, Vector3 point)
    {
        if (!IsInstanceValid(storyMarker) || storyMarker!.GetParent() != worldActors)
        {
            storyMarker = Actor.Label(worldActors,"◆",0,new Color("ffda84"));
            storyMarker.VisibilityRangeEnd = 85;
            storyMarker.NoDepthTest = true;
        }
        float height = type == StoryTarget.Guardian ? 8 :
            type is StoryTarget.Enemy or StoryTarget.Invader ? 4.3f :
            type == StoryTarget.Gate ? 5 : 3.2f;
        storyMarker!.Position = point + Vector3.Up * (height + .12f * Mathf.Sin(time*3));
        float distance = camera.Position.DistanceTo(storyMarker.Position);
        storyMarker.PixelSize = Mathf.Clamp(distance * .00082f, .004f, .055f);
        storyMarker.Show();
    }
}
