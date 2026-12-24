using Godot;

namespace Adventure;

public partial class Expedition
{
    Label3D? storyMarker;
    Vector3? trackedMapGoal;
    string trackedMapName="";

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
    Foe? HuntMark(bool forPrecisionBounty=false)
    {
        Foe? best = null;
        float nearest = float.MaxValue;
        foreach (var foe in foes)
        {
            if (foe.WorldId is < 1 or > 6 || foe.Hp <= 0 || Friendly(foe) ||
                forPrecisionBounty&&j.PrecisionPatrolProved(foe.WorldId)) continue;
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
        RefreshNameResidentPin();
        trackedMapGoal=null;trackedMapName="";
        if (HasFieldActivity)
        {
            if(ContractWaveGuideTarget() is {} contractTarget)
            {
                // Exact live target already selected by ContractHud. The
                // explicit unrelated green destination is never rewritten.
                trackedMapGoal=contractTarget.A.Pos;
                trackedMapName=ContractWaveGuideName(contractTarget);
                MarkGoal(StoryTarget.Enemy,contractTarget.A.Pos,ContractWaveMarkerRange);
            }
            else if (IsInstanceValid(storyMarker)) storyMarker!.Hide();
            // Opening Z re-resolves objectives; retain the live circuit's
            // actual checkpoint instead of clearing its map destination.
            if(courseGate!=null)CourseHud();
            return; // The activity owns the objective panel until it finishes.
        }

        if(WindwardSurveyHudHere())return;
        if(quietInk!=null&&QuietImprintHud())return;

        var step = Guest && invader != null
            ? new StoryGuide("The east rift", $"Defeat {FoeName(invader)}   ·   {hostRiftTime} s", StoryTarget.Invader)
            : j.GuideStep(Guest);
        var main=step;
        // A selected destination replaces the story marker until arrival or cancellation.
        Vector3? waypoint = null;
        bool stairs=false;
        if (townPin is {} pin && step.Target != StoryTarget.Invader)
        {
            var approach=MapApproach(pin);
            waypoint=approach.Point;
            stairs=approach.Hint.Length>0;
            float rise = pin.Point.Y-body.Position.Y;
            string height = MathF.Abs(rise)>3 ? $"   {(rise>0?"↑":"↓")} {MathF.Abs(rise):0} m" : "";
            step = new("Map pin",pin.Name+height+(stairs?"\n"+approach.Hint:"")+
                "\nZ   ·   Clear pin to resume story");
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
            if (step.Target == StoryTarget.None && step.BindArt==0)
            {
                if (foes.Exists(f => f.Hp > 0 && Engaged(f)))
                {
                    if(Form!=5)step = new("Leave combat","Return to Nao for safety",StoryTarget.Mentor);
                }
                else if (Released) step = new("Mastery","Wait for release to end");
            }
        }

        if(waypoint==null && j.FollowForms)step=FormObjective(step);
        // Required, learned but unbound proof arts are a loadout action, not
        // a hunt waypoint. The existing skill editor remains the authority.
        if(waypoint==null && step.BindArt>0 && SkillEditLocked())
        {
            string bind=$"F1   ·   Bind {j.Skill(step.BindArt)}";
            bool threatened=!Released&&foes.Exists(f=>f!=practice&&f.Hp>0&&Engaged(f));
            step=step with {
                Instruction=Released?"Let your release end, then "+bind:
                    threatened?"Return to Nao, then "+bind:"Finish combat, then "+bind,
                Target=threatened?StoryTarget.Mentor:StoryTarget.None
            };
        }
        if(waypoint==null && step.Target!=StoryTarget.Invader)ShowPathHud(step.Heading==main.Heading);
        Vector3? destination = waypoint ?? (step.Target switch
        {
            StoryTarget.Mentor => mentorPos,
            StoryTarget.Courier => courierPos,
            StoryTarget.Relic => memoryPos,
            StoryTarget.Gate => gatePos,
            StoryTarget.Platform => PlatformSite,
            StoryTarget.Clue => CluePos,
            StoryTarget.Guardian => Guardian?.A.Pos,
            StoryTarget.Board => boardPos,
            StoryTarget.Invader => invader?.A.Pos ?? breachSite,
            StoryTarget.Enemy => HuntMark(step.Heading=="Precision patrol")?.A.Pos,
            _ => null
        });
        trackedMapGoal=destination;
        trackedMapName=step.Heading;
        hud.Track(step,destination is Vector3 goal ? BearingTo(goal) : "");
        // Supplement the actual tracked objective; never replace it.
        // Activities already return above; don't promote a commission while
        // navigating a pin, handling a rift, fighting or using a release.
        if(waypoint==null && step.Target!=StoryTarget.Invader && !MovementCombat && !Released && !j.StoryReady)
            hud.PendingReleaseQuest=j.PendingReleaseQuest;
        if (destination is Vector3 point)
        {
            float horizontal = Flat(body.Position-point).Length();
            if (!stairs && horizontal <= 3.6f && Mathf.Abs(body.Position.Y-point.Y) > 3)
                hud.Objective += body.Position.Y > point.Y ? "\nCtrl   ·   Descend" : "\nSpace   ·   Ascend";
            // Keep the intermediate marker visible until the approach really
            // changes stage; CheckTownPin still measures the final destination.
            if (!stairs && Near(point)) destination = null;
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

    void MarkGoal(StoryTarget type, Vector3 point,float range=85f)
    {
        if (!IsInstanceValid(storyMarker) || storyMarker!.GetParent() != worldActors)
        {
            storyMarker = Actor.Label(worldActors,"◆",0,new Color("ffda84"));
            storyMarker.NoDepthTest = true;
        }
        if(storyMarker!.VisibilityRangeEnd!=range)storyMarker.VisibilityRangeEnd=range;
        float height = type == StoryTarget.Guardian ? 8 :
            type is StoryTarget.Enemy or StoryTarget.Invader ? 4.3f :
            type == StoryTarget.Gate ? 5 : 3.2f;
        storyMarker!.Position = point + Vector3.Up * (height + .12f * Mathf.Sin(time*3));
        float distance = camera.Position.DistanceTo(storyMarker.Position);
        storyMarker.PixelSize = Mathf.Clamp(distance * .00082f, .004f, .055f);
        storyMarker.Show();
    }
}
