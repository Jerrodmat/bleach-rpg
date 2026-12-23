using Godot;

namespace Adventure;

public partial class Expedition
{
    // Optional physical answer to the existing baseball memory. The same
    // three seat stripes are painted at z=-52.615 in DressPitchPark; these
    // footprints are on the field side, not on or behind the solid bench.
    static Vector3 PitchFieldPoint(PitchSeat seat)=>new(149.95f+(int)seat,0,-51.4f);
    Node3D? pitchField;
    bool PitchFieldActive=>IsInstanceValid(pitchField)&&pitchField!.IsInsideTree()&&!pitchField.IsQueuedForDeletion();
    PitchSeat? PitchFieldSeat()
    {
        if(!PitchFieldActive||!body.IsOnFloor())return null;
        foreach(var seat in Enum.GetValues<PitchSeat>())
            if(body.Position.DistanceSquaredTo(PitchFieldPoint(seat))<=.45f*.45f)return seat;
        return null;
    }
    string PitchBenchPrompt()=>PitchFieldActive?PitchFieldSeat() is {} seat?
        $"E Call from the {seat.ToString().ToLowerInvariant()} seat":"Step onto a stitch · E Back to the glove":
        "E Inspect the glove   ·   Hold Q for the sightline";
    void BeginPitchField()
    {
        Close();
        if(!NearPitchBench()||!j.CanCallFromStands||park==null||!IsInstanceValid(park.Root))return;
        EndPitchField();
        var root=pitchField=new Node3D{Name="PhysicalPitchSeats"};park.Root.AddChild(root);
        var line=Glow(Chalk);
        foreach(var seat in Enum.GetValues<PitchSeat>())
        {
            var mark=new Node3D{Name="PitchSeat"+seat,Position=PitchFieldPoint(seat)};root.AddChild(mark);
            PitchProp(mark,new TorusMesh{InnerRadius=.34f,OuterRadius=.40f,Rings=24,RingSegments=6},line,Vector3.Up*.12f);
            int longest=seat switch{PitchSeat.Left=>0,PitchSeat.Middle=>2,_=>1};
            for(int i=0;i<3;i++)
                PitchProp(mark,new BoxMesh{Size=new(.055f,.018f,i==longest?.26f:.115f)},line,
                    new((i-1)*.18f,.09f,.02f));
            var label=Actor.Label(mark,seat.ToString().ToUpperInvariant(),.54f,Chalk);
            label.FontSize=24;label.VisibilityRangeBegin=0;label.VisibilityRangeEnd=12;
        }
        Notify("Choose a stitch on the field · E Call · Q Sightline");
    }
    void EndPitchField()
    {
        if(IsInstanceValid(pitchField)){pitchField!.Hide();pitchField.QueueFree();}
        pitchField=null;
    }
    void TickPitchField(bool quiet)
    {
        if(pitchField==null)return;
        if(!PitchFieldActive||!quiet||!j.CanCallFromStands||!Near(PitchBench.Point))EndPitchField();
    }
    // Same exact authority as the existing accessible menu solver. Only a
    // physically selected footprint can answer; no passive arrival grants it.
    bool TryPitchFieldAnswer()
    {
        if(!PitchFieldActive)return false;
        if(!NearPitchBench()||!j.CanCallFromStands){EndPitchField();return false;}
        if(PitchFieldSeat() is not {} seat){EndPitchField();return false;}
        if(!j.CallFromStands(seat))
        {
            Notify(OneMorePitch.Hint(seat));
            return true;
        }
        EndPitchField();
        PlayFamilyCheer();
        Progress("Two quick claps, one long. He looks up. She waves.");
        return true;
    }
}
