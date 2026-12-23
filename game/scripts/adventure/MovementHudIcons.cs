using Godot;
using System;
using System.Collections.Generic;

namespace Adventure;

// Read-only snapshot of the live Adventure controller. The UI never changes input,
// progression, cooldowns or quest state. Strings are chosen at state transitions;
// equality prevents new redraws when nothing changed.
internal readonly record struct MovementHudState(bool Show, bool AllowFlight,
    bool Flying, bool Walking, bool Airborne, bool Hover, bool ClimbHeld,
    bool DescendHeld, bool RiseAllowed, bool Busy, bool CanCatch,
    string StepName, string StepStatus, string FlightStatus);

internal static class MovementHudAssets
{
    static readonly Dictionary<string,Texture2D?> Icons=new();
    internal static Texture2D? Icon(string name)
    {
        if(!Icons.TryGetValue(name,out var texture))
        {
            string path=$"res://ui/icons/movement/{name}.svg";
            Icons[name]=texture=ResourceLoader.Exists(path)?GD.Load<Texture2D>(path):null;
        }
        return IsValid(texture)?texture:null;
    }
    static bool IsValid(Texture2D? texture)=>GodotObject.IsInstanceValid(texture);
    internal static bool Draw(CanvasItem target,string icon,Rect2 rect,Color modulate)
    {
        if(Icon(icon) is not {} texture)return false;
        target.DrawTextureRect(texture,rect,false,modulate);
        return true;
    }
}

public partial class AdventureHud
{
    internal MovementHudState MovementCue;
    internal FlightHudFuel FlightFuel;
    internal AirWalkHudTime AirWalkTime;

    private void MovementIcon(string icon, Rect2 bounds, Color tint)
    {
        // The label and key are always rendered, including if imported texture
        // data is unavailable. The glyph is supplementary, not a dependency.
        MovementHudAssets.Draw(_canvas,icon,bounds,tint);
    }

    private void MovementCard(float x,float y,string icon,string action,string key,
        string status,bool active=false,bool enabled=true,bool cooldown=false)
    {
        const int w=138,h=38;
        Origin(x,y);
        Box(0,0,w,h,new Color(Ink,.86f));
        _canvas.DrawRect(new Rect2(0,0,w,h),new Color(active?Spirit:Paper,active?.80f:.26f),false,1);
        Box(0,0,2,h,active?Spirit:enabled?Gold:Muted.Darkened(.3f));
        MovementIcon(icon,new Rect2(5,6,26,26),!enabled?new Color(Colors.White,.50f):Colors.White);
        Text(action,35,15,13,enabled?Paper:Muted,101,heading:true);
        Text(key,35,30,12,Gold,45,heading:true);
        Text(status,79,30,12,active?Spirit:enabled?Muted:Red,55,HorizontalAlignment.Right);
        if(cooldown&&StepCharge<1)Meter(1,h-2,w-2,2,StepCharge,1,enabled?Spirit:Red);
    }

    // Two compact cards across, adjacent to the existing left movement gauge.
    // No viewport-width overlays or mouse targets; hides during cinematics,
    // opening drills, sensing, duels and special clashes.
    private void DrawMovementCards()
    {
        var s=MovementCue;
        if(!s.Show||Sensing||OpeningScene||Directing)return;
        const float x=24, pitch=143;
        float y=_height-221;
        bool stepReady=s.StepStatus=="Ready";
        if(s.Flying||s.Walking)
        {
            MovementCard(x,y-43,"ascend","Rise","Space",s.Busy?"Wait":s.RiseAllowed?(s.ClimbHeld?"Rising":"Hold"):"Limit",
                s.ClimbHeld&&!s.Busy,s.RiseAllowed&&!s.Busy);
            MovementCard(x+pitch,y-43,"descend","Descend","Ctrl",s.Busy?"Wait":s.DescendHeld?"Down":"Hold",
                s.DescendHeld&&!s.Busy,!s.Busy);
        }
        else if(s.Airborne&&s.CanCatch)
            MovementCard(x,y-43,"hover","Catch air","Space","Press",false,true);
        MovementCard(x,y,s.Airborne?"air-dash":"flash-step",s.StepName,"Shift",s.StepStatus,false,stepReady,true);
        if(s.AllowFlight)
            MovementCard(x+pitch,y,s.Flying?"land":"flight",s.Flying?"Drop flight":"Take flight","F",
                s.FlightStatus,s.Flying,s.Flying||s.FlightStatus=="Ready");
    }

    private string MovementStatusGlyph()
    {
        return !MovementCue.Show?"":AirWalkTime.Active?"foothold-timer":MovementCue.Hover?"hover":
            MovementCue.DescendHeld&&(MovementCue.Flying||MovementCue.Walking)?"descend":
            MovementCue.ClimbHeld&&(MovementCue.Flying||MovementCue.Walking)?"ascend":
            MovementCue.Flying?"flight":MovementCue.Walking?"hover":"";
    }

    // BearingTo() is already based on the actual tracked destination and player
    // yaw. We only render its existing arrow; no guessed target or route.
    private void DrawTrackedBearing(float originX,float originY,float x,float baseline,float width,int size)
    {
        if(string.IsNullOrEmpty(Bearing))return;
        int index=-1;
        const string compass="↑↗→↘↓↙←↖";
        for(int i=0;i<Bearing.Length;i++)
            if(compass.IndexOf(Bearing[i])>=0){index=i;break;}
        if(index<0||MovementHudAssets.Icon("waypoint") is not {} icon)
        {
            Text(Bearing,x,baseline,size,Spirit,width,heading:true);
            return;
        }
        int direction=compass.IndexOf(Bearing[index]);
        float angle=direction*Mathf.Pi/4;
        _canvas.DrawSetTransform(new Vector2(Mathf.Round(originX+x+11),Mathf.Round(originY+baseline-6)),angle,Vector2.One);
        _canvas.DrawTextureRect(icon,new Rect2(-11,-11,22,22),false);
        Origin(originX,originY);
        Text(Bearing[(index+1)..].Trim(),x+27,baseline,size,Spirit,width-27,heading:true);
    }
}
