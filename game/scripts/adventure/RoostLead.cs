using Godot;

namespace Adventure;

public partial class Expedition
{
    // First route deliberately limited to Karakura's existing continuous north
    // and east roads. The rail crossing is at z=0, between the rail supports.
    // No navigation promise for the other realms' untested terrain.
    sealed class RoostLead(int home,Vector3[] points)
    {
        internal int Home {get;}=home;
        internal int Target=>1-Home;
        internal Vector3[] Points {get;}=points;
        internal int Next=1;
        internal Vector3 Cursor=points[0];
        internal bool Arrived=>Next>=Points.Length;
        internal bool Waiting;
    }
    RoostLead? roostLead;
    bool returningRoostSpirit;
    Label3D? roostLeadTag;
    const float RoostLeadSpeed=6.2f,RoostLeadLeash=7f,RoostLeadLost=20f;
    static Vector3[] KarakuraRoostRoad(int home)
    {
        Vector3[] road=[RoostSites[0],new(1,0,0),new(198,0,0),RoostSites[1]];
        if(home==1)Array.Reverse(road);
        return road;
    }
    int RoostLeadHome()
    {
        if(j.Realm!=0||!j.Awakened||j.Companion!=1||roostLead!=null||j.OpeningActive||
            duel||Online||OnlineBusy||inDojo)return -1;
        for(int i=0;i<2;i++)
            if(j.FoundRoost(i)&&!j.FoundRoost(1-i)&&Near(RoostSites[i]))return i;
        return -1;
    }
    bool RoostLeadQuiet=>!duel&&!Online&&!OnlineBusy&&!inDojo&&life>0&&!Participating&&
        !HasFieldActivity&&invader==null&&!Flying&&body.IsOnFloor()&&
        TownActivityLock().Length==0;
    string RoostLeadPrompt()=>RoostLeadHome()>=0&&RoostLeadQuiet?"E Follow your Paper Swallow":"";
    bool StartRoostLead()
    {
        int home=RoostLeadHome();
        if(home<0||!RoostLeadQuiet)return false;
        roostLead=new(home,KarakuraRoostRoad(home));
        returningRoostSpirit=false;
        Notify("Follow your Paper Swallow · Backspace to stop");
        return true;
    }
    void StopRoostLead(string reason="")
    {
        if(roostLead==null)return;
        roostLead=null;returningRoostSpirit=follower?.Id==1;
        if(IsInstanceValid(roostLeadTag)){roostLeadTag!.Hide();roostLeadTag.QueueFree();}
        roostLeadTag=null;
        if(reason.Length>0)Notify(reason);
    }
    void ResetRoostLead()
    {
        roostLead=null;roostLeadTag=null;returningRoostSpirit=false;
    }
    // This is a scenic relationship action, not a new travel or quest system.
    // The bird keeps its own continuous position, never transports the player,
    // advances only on a checked existing road, and waits for the player.
    bool TickRoostLead(float dt)
    {
        if(roostLead is {} run)
        {
            if(j.Realm!=0||j.Companion!=1||j.FoundRoost(run.Target)||follower?.Id!=1)
                StopRoostLead();
            else if(!RoostLeadQuiet)
                StopRoostLead("Paper Swallow returns · Finish the danger first");
            else if(Flat(run.Cursor-body.Position).Length()>RoostLeadLost)
                StopRoostLead("Paper Swallow lost the trail · Returned to you");
            else
            {
                var root=follower!.Root;
                if(!run.Arrived)
                {
                    Vector3 next=run.Cursor.MoveToward(run.Points[run.Next],RoostLeadSpeed*dt);
                    run.Waiting=Flat(next-body.Position).Length()>RoostLeadLeash;
                    if(!run.Waiting)
                    {
                        // Each real step is checked against streamed world
                        // collision at both chest and foot heights.
                        if(!ClearPhysicalMovementSegment(run.Cursor,next))
                            StopRoostLead("Paper Swallow found a blocked road · Returned to you");
                        else {run.Cursor=next;if(next==run.Points[run.Next])run.Next++;}
                    }
                }
                if(roostLead!=null)
                {
                    var destination=run.Cursor+Vector3.Up*(1.83f+.1f*Mathf.Sin(WorldTime*2));
                    root.Position=root.Position.MoveToward(destination,8f*dt);
                    root.Visible=reiatsu.Hidden<=0;
                    var heading=Flat(run.Arrived||run.Waiting?body.Position-root.Position:run.Points[run.Next]-root.Position);
                    if(heading.LengthSquared()>.01f)root.Rotation=Vector3.Up*Mathf.LerpAngle(root.Rotation.Y,Facing(heading),1-Mathf.Exp(-dt*8));
                    follower.Animate(WorldTime);
                    if(!IsInstanceValid(roostLeadTag))
                    {
                        roostLeadTag=Actor.Label(root,"",.65f,RoostColor);
                        roostLeadTag.Name="RoostLeadTag";roostLeadTag.FontSize=28;
                        roostLeadTag.VisibilityRangeBegin=0;roostLeadTag.VisibilityRangeEnd=15;
                    }
                    roostLeadTag!.Text=run.Arrived?"◆  ROOST":run.Waiting?"◆  WAITING":"◆  FOLLOW";
                    return true;
                }
            }
        }
        if(!returningRoostSpirit)return false;
        if(follower?.Id!=1||j.Companion!=1){returningRoostSpirit=false;return false;}
        var bird=follower.Root;
        var shoulder=body.Position+new Vector3(-1.12f,1.83f+.1f*Mathf.Sin(WorldTime*2),.72f).Rotated(Vector3.Up,player.Root.Rotation.Y);
        bird.Visible=reiatsu.Hidden<=0&&bird.Position.DistanceSquaredTo(body.Position)<3600;
        bird.Position=bird.Position.MoveToward(shoulder,14f*dt);
        bird.Rotation=Vector3.Up*Mathf.LerpAngle(bird.Rotation.Y,player.Root.Rotation.Y,1-Mathf.Exp(-dt*8));
        follower.Animate(WorldTime);
        if(bird.Position.DistanceSquaredTo(shoulder)<.025f)returningRoostSpirit=false;
        return true;
    }
    void RoostLeadFieldHud()
    {
        if(roostLead is not {} run||hud.FieldNotice.Length>0)return;
        hud.FieldNotice=run.Arrived?"Paper Swallow · Learn at the roost with E":
            run.Waiting?"Swallow waiting · Backspace stop":"Follow the swallow · Backspace stop";
    }
}
