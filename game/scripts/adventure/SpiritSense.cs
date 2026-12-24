using Godot;

namespace Adventure;

public partial class Expedition
{
    // Reikaku follows the camera. A hostile outside the 50 m circle stays on its rim.
    void Sense()
    {
        hud.WatchSightlineHint="";
        hud.PaleCourtGateHint="";
        hud.Sensing=!duel && !inDojo && panel==null && Input.IsKeyPressed(Key.Q);
        if(!hud.Sensing) return;
        hud.Signals.Clear();
        void Add(Vector3 pos,Color color,bool strong=false)
        {
            var local=Flat(pos-body.Position).Rotated(Vector3.Up,-yaw);
            hud.Signals.Add(new(new Vector2(local.X,local.Z),color,strong));
        }
        var contractGuide=ContractWaveGuideTarget();
        foreach(var foe in foes)
        {
            if(foe==practice||foe.Hp<=0) continue;
            if(foe==contractGuide)Add(foe.A.Pos,ContractWaveGuideGold,true);
            else Add(foe.A.Pos,Friendly(foe)?cyan:foe.Boss?new Color("edaaff"):new Color("ff886d"),foe.Boss);
        }
        if(j.OpeningActive){
            hud.NearestRoost="";
            if(!j.OpeningFight)Add(OpeningTarget,cyan,true);
            return;
        }
        Add(mentorPos,cyan);
        Add(gatePos,cyan,true);
        if(courseGate!=null) Add(courseGate.Position,new Color("ffda84"),true);
        if(j.NeedsClue) Add(CluePos,new Color("ffda84"),true);
        if(memory.Visible) Add(memoryPos,new Color("ffda84"),true);
        if(j.Errands[j.Realm]==2) Add(courierPos,new Color("ffda84"));
        if(j.Jobs[j.Realm]==3) Add(boardPos,new Color("ffda84"));
        if(j.Realm==0)SenseTown();
        else {SenseRealmVisits();SenseWatchSightline();}
        SenseChronicle();
        if(townPin is {} pin)Add(MapApproach(pin).Point,new Color("96ffac"),true);
        hud.NearestRoost="";
        int pinnedRoost=PinnedRoostIndex();
        float nearest=float.MaxValue;
        for(int i=2*j.Realm;i<2*j.Realm+2;i++){
            // The explicit green pin is already present above. Do not
            // paint a pink duplicate on top of the selected roost or tell
            // the player to visit a different, merely closer one.
            if(j.FoundRoost(i)||i==pinnedRoost)continue;
            var p=RoostSites[i];
            Add(p,RoostColor,true);
            float distance=Flat(p-body.Position).LengthSquared();
            if(distance>=nearest)continue;
            nearest=distance;
            hud.NearestRoost="Roost   "+BearingTo(p);
        }
        if(pinnedRoost>=0)hud.NearestRoost="Pinned roost  "+BearingTo(RoostSites[pinnedRoost]);
    }
}

public partial class AdventureHud
{
    public readonly record struct SignalPoint(Vector2 Offset,Color Tint,bool Strong);
    public readonly List<SignalPoint> Signals=[];
    public bool Sensing;
    public string NearestRoost="",WatchSightlineHint="",PaleCourtGateHint="";

    void DrawSense()
    {
        Origin(145,_height/2+12);
        _canvas.DrawCircle(Vector2.Zero,107,new Color("08121ee8"),true,-1,true);
        foreach(float radius in new[]{50f,100f})
            _canvas.DrawCircle(Vector2.Zero,radius,new Color(Spirit,.37f),false,1,true);
        Line(-100,0,100,0,new Color(Spirit,.23f));
        Line(0,-100,0,100,new Color(Spirit,.23f));
        Line(-69,-72,0,0,new Color(Spirit,.23f));
        Line(69,-72,0,0,new Color(Spirit,.23f));
        foreach(var point in Signals)
        {
            var p=(point.Offset*2).LimitLength(97);
            if(point.Strong) _canvas.DrawCircle(p,9,new Color(point.Tint,.62f),false,1.5f,true);
            Diamond(p.X,p.Y,point.Strong?6:4,point.Tint);
        }
        Shape(Paper,0,-8,5,5,0,3,-5,5);
        Text("REIKAKU    /    50 m",-101,-117,14,Paper,202,HorizontalAlignment.Center,true);
        Ribbon(-93,112,186,24,20);
        Text("Foe",-89,129,13,Red,33);
        Text("Boss",-49,129,13,new("edaaff"),36);
        Text("Clue",-3,129,13,Gold,34);
        Text("Safe",46,129,13,Spirit,42);
        if(WatchSightlineHint.Length>0){
            Ribbon(-105,138,210,24,20);
            Text(WatchSightlineHint,-102,155,13,new("ffe0a0"),204,HorizontalAlignment.Center,true);
        }
        else if(PaleCourtGateHint.Length>0){
            Ribbon(-105,138,210,24,20);
            Text(PaleCourtGateHint,-102,155,13,new("8fe8ff"),204,HorizontalAlignment.Center,true);
        }
        else if(NearestRoost.Length>0){
            Ribbon(-93,138,186,24,20);
            Text(NearestRoost,-90,155,14,NearestRoost.StartsWith("Pinned roost",System.StringComparison.Ordinal)?new Color("96ffac"):new Color("ff94cd"),180,HorizontalAlignment.Center,true);
        }
    }
}
