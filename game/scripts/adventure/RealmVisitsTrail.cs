using BleachRpg.GodotGame.Audio;
using Godot;

namespace Adventure;

public partial class Expedition
{
    sealed record VisitMarker(Node3D Root, Node3D Restored, Node3D Signal, Node3D? Butterfly,
        Label3D Title, MeshInstance3D[] Notes, RainMemoryArt? Rain, WatchReturnArt? WatchReturn)
    {
        public int DisplayedNote=-1;
    }
    readonly List<VisitMarker> visitMarkers = [];
    int lastSongPulse = int.MinValue;
    static readonly string[] VisitNotes = ["Low", "Middle", "High"];
    static readonly float[] VisitPitches = [.75f, 1, 1.5f];
    Color VisitColour => j.Realm == 1 ? new Color("ffbc61") : new Color("8fe8ff");

    void BuildRealmVisits()
    {
        visitMarkers.Clear();
        BuildWatchSightline();
        ResetRealmAftermath();
        lastSongPulse=int.MinValue;
        if (duel || j.Realm is not (1 or 2)) return;
        foreach (var visit in RealmVisits.For(j.Realm)) visitMarkers.Add(BuildVisitMarker(visit));
        RefreshVisits();
    }

    void RefreshVisits()
    {
        int step = j.RealmVisitStep(j.Realm);
        for (int i=0;i<visitMarkers.Count;i++)
        {
            var marker = visitMarkers[i];
            marker.Restored.Visible = i<step;
            marker.DisplayedNote=-1;
            marker.Title.Text = (i<step ? "◆   " : "◇   ") + RealmVisits.For(j.Realm)[i].Name;
            marker.Title.Modulate = i<=step ? VisitColour : new Color("dae0e7");
            if (marker.Butterfly != null) marker.Butterfly.Visible = i==step || (step==3 && i==2);
            marker.Signal.Hide();
        }
        if (j.HasRealmAftermath) BuildRealmAftermath();
    }

    void TickRealmVisits(float dt)
    {
        TickWatchSightline(dt);
        if (j.HasRealmAftermath) TickRealmAftermath(dt);
        int step = j.RealmVisitStep(j.Realm);
        if(j.Realm==2&&visitMarkers.Count==3&&visitMarkers[2].Rain is {} memory)
            memory.TickField(dt,panel==null,step==3&&!duel&&practice==null,
                body.Position.DistanceSquaredTo(visitMarkers[2].Root.Position)<=14*14);
        if(j.Realm==1&&visitMarkers.Count==3&&visitMarkers[2].WatchReturn is {} lamps)
            lamps.TickField(dt,panel==null,step==3&&!duel&&practice==null,
                body.Position.DistanceSquaredTo(visitMarkers[2].Root.Position)<=34*34);
        float t = WorldTime;
        bool sensing = panel==null && practice==null && Input.IsKeyPressed(Key.Q);
        for (int i=0;i<visitMarkers.Count;i++)
        {
            var marker=visitMarkers[i];
            float distance = body.Position.DistanceSquaredTo(marker.Root.Position);
            bool near = distance < 105*105;
            if (marker.Root.Visible!=near) marker.Root.Visible=near;
            if (!near) continue;
            marker.Signal.Visible = step==i && sensing;
            if (marker.Signal.Visible)
            {
                marker.Signal.Position = Vector3.Up*(2.9f+.17f*MathF.Sin(t*3));
                marker.Signal.Rotation = new(.85f,t*1.5f,0);
            }
            if (marker.Butterfly is { Visible:true } fly)
            {
                fly.Position = new(.56f*MathF.Cos(t*1.7f),1.97f+.22f*MathF.Sin(t*2),.56f*MathF.Sin(t*1.7f));
                fly.Rotation = new(.35f,-t*1.7f,0);
                for (int side=0;side<2;side++)
                    fly.GetChild<Node3D>(side).Rotation = Vector3.Back * ((side*2-1)*MathF.Sin(t*26)*.98f);
            }
            if (marker.Notes.Length==0) continue;
            int pulse = Mathf.FloorToInt(t*1.5f);
            int beat = Mathf.PosMod(pulse,5);
            bool playing=i==step && sensing && beat<=i && distance<144;
            // The player's silhouette can cover the short crystals at arm's length.
            int note=playing ? DuneMelody.Note(beat) : -1;
            if (marker.DisplayedNote!=note)
            {
                marker.DisplayedNote=note;
                marker.Title.Text=playing ? "♫   "+VisitNotes[note] :
                    (i<step ? "◆   " : "◇   ") + RealmVisits.For(j.Realm)[i].Name;
            }
            if (pulse!=lastSongPulse && playing)
            {
                lastSongPulse=pulse;
                audio.Play(AnimeSfxKind.KidoChime, VisitPitches[note], -12);
            }
            for (int n=0;n<marker.Notes.Length;n++)
                marker.Notes[n].Visible = i<step || (step==i && sensing && beat<=i && DuneMelody.Note(beat)==n);
        }
    }

    void SenseRealmVisits()
    {
        if (duel || practice!=null) return;
        var trail=RealmVisits.For(j.Realm);
        int next=j.RealmVisitStep(j.Realm);
        if (next>=trail.Length) return;
        var goal=trail[next].Point;
        var gate=PaleCourtGateApproach(goal);
        var diff=Flat((gate?.Point??goal)-body.Position).Rotated(Vector3.Up,-yaw);
        hud.Signals.Add(new(new Vector2(diff.X,diff.Z),VisitColour,true));
        if(gate is {} approach&&(townPin==null||townPin.Value.Point==goal))
            hud.PaleCourtGateHint=approach.Hint;
    }

    int NearVisit()
    {
        if (duel || practice!=null) return -1;
        var trail=RealmVisits.For(j.Realm);
        for (int i=0;i<trail.Length;i++) if (Near(trail[i].Point)) return i;
        return -1;
    }

    string RealmVisitPrompt()
    {
        if (ExtraTrailSite()) return j.Realm==1 ? "E Compare the dye marks" : "E Speak to the scouts";
        int i = NearVisit();
        if (i>=0 && j.HasRealmAftermath && CanExploreAftermath()) return "E "+AftermathTitle+"   /   Recall memory";
        return i<0 ? "" : i < j.RealmVisitStep(j.Realm) ? "E Recall the memory" :
            "E " + RealmVisits.For(j.Realm)[i].Prompt;
    }

    void InteractRealmVisit()
    {
        if (ExtraTrailSite()) { ExploreAftermath(j.Realm,3); return; }
        int site=NearVisit();
        if (site<0) return;
        int realm=j.Realm;
        int step=j.RealmVisitStep(realm);
        var trail=RealmVisits.For(realm);
        var visit=trail[site];
        string quest = realm==1 ? "The unwritten return" : "Rain under bone";
        string text = site<step ? visit.After : site==step ? visit.Scene :
            realm==1 ? "The lamp waits for a letter bearing two seals." : "Sand has filled the hollow. You hear a call from another cluster of crystals.";
        if (site!=step && step<3) text+="\n\nNext   ·   "+trail[step].Name;
        var list=Menu(quest+"   /   "+visit.Name,text);
        if (site==step)
        {
            if (realm==1) Button(list,visit.Action,()=> FinishVisit(realm,site));
            else Button(list,visit.Action,()=> PlayDuneSong(site,0,false));
        }
        else if (step<3) Button(list,"Mark "+trail[step].Name,()=>SetTownPin(trail[step].Name,trail[step].Point));
        if (step==3 && CanExploreAftermath()) OfferAftermath(list,realm,site);
        if(realm==1)OfferWatchSightline(list,site);
        OfferPassage(list);
        Button(list,"Leave",Close);
    }

    void PlayDuneSong(int site, int count, bool retry)
    {
        if (j.Realm!=2 || NearVisit()!=site || j.RealmVisitStep(2)!=site) { Close(); return; }
        if (count>site) { FinishVisit(2,site); return; }
        string notes=string.Join("  ·  ",Enumerable.Range(0,count).Select(n=>VisitNotes[DuneMelody.Note(n)]));
        var list=Menu("Rain under bone", RealmVisits.For(2)[site].Scene + "\n\n" +
            (retry ? "The sound breaks. Start again." : count>0 ? notes : "Play from the first drop.") +
            "   ·   " + count + " / " + (site+1));
        for (int i=0;i<3;i++)
        {
            int note=i;
            Button(list,VisitNotes[i],()=>{
                bool correct = DuneMelody.Note(count)==note;
                audio.Play(AnimeSfxKind.KidoChime,VisitPitches[note],-9);
                PlayDuneSong(site,correct?count+1:0,!correct);
            });
        }
        Button(list,"Leave   ·   Hold Q outside to watch the crystals",Close);
    }

    void FinishVisit(int realm,int site)
    {
        Close();
        if (realm!=j.Realm || NearVisit()!=site) return;
        string result = j.AdvanceVisit(realm,site);
        if (result.Length==0) return;
        RefreshVisits();
        if(realm==2&&site==2&&visitMarkers.Count==3)visitMarkers[2].Rain?.Arm(world);
        if(realm==1&&site==2&&visitMarkers.Count==3)visitMarkers[2].WatchReturn?.Arm();
        var trail = RealmVisits.For(realm);
        Pulse(trail[site].Point,1.5f,VisitColour,.58f);
        audio.Play(AnimeSfxKind.KidoChime,1.1f+site*.25f,-9);
        if (townPin is {} pin && pin.Point==trail[site].Point) townPin=null;
        Progress(result);
        string answer = !j.TrailComplete || site!=2 ? "" : j.NeedsClue
            ? $"\n\nThe {j.Clue} on the west road is answering. Examine it to call {j.BossName}."
            : "\n\n"+j.TrailAnswer;
        var list=Menu(trail[site].Name,trail[site].After+answer+"\n\n"+result);
        if (site<2) Button(list,"Follow the signal   ·   "+trail[site+1].Name,MarkGuardianTrail);
        else if (j.TrailComplete) OfferGuardianPin(list);
        if (site==2 && CanExploreAftermath()) OfferAftermath(list,realm,site);
        Button(list,"Return",Close);
    }
}
