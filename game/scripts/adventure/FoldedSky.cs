using Godot;
using Planar=System.Numerics.Vector2;

namespace Adventure;

// Attached only while accepted. It belongs to worldActors, so a rebuild,
// character switch or realm transition also discards the field attempt.
internal sealed partial class FoldedSkyWatch : Node3D
{
    internal Func<float,bool> Sample=null!;
    internal FoldedSkyRun Run=null!;
    internal MeshInstance3D Ring=null!;
    internal Label3D Note=null!;
    internal float LastClock=float.NaN;
    internal ulong LastFrame;
    // An input event can arrive after the engine changes frame numbers but
    // before Expedition moves. Reuse the last resolved slide in that case.
    internal ulong ResolvedFrame(float clock)=>clock==LastClock?LastFrame:Engine.GetPhysicsFrames();
    public override void _PhysicsProcess(double dt)
    {
        if(!Sample((float)dt))QueueFree();
    }
}

public partial class Expedition
{
    bool FoldedSkyEnabled=OS.GetCmdlineUserArgs().Contains("folded-sky");
    FoldedSkyWatch? skyWatch;
    bool SkyField=>FoldedSkyEnabled&&!Online&&!OnlineBusy&&!Guest&&!PartyJoined&&PartyMembers.Count<=1&&
        !duel&&!inDojo&&dojo==null&&!HasFieldActivity&&!Participating&&invader==null&&clash==null&&
        !PitchCatchActive&&life>0&&j.CanFoldSky&&j.SkyPageBlank;
    bool SkyArmed=>IsInstanceValid(skyWatch)&&!skyWatch!.IsQueuedForDeletion()&&
        skyWatch.GetParent()==worldActors&&skyWatch.Run.Current(j,release);
    string SkyShot(int slot)=>$"{j.KeyForArt(slot)} · {j.Skill(slot)} "+(slot==1?"14 m or more":"within 6 m");

    void OfferFoldedSky(VBoxContainer list)
    {
        if(!j.VollstandigUnlocked||j.Cleared!=3||j.IsTestRun||j.IsDraftRehearsal)return;
        var ink=j.FoldedSky;
        if(ink==Schrift.None&&!j.SkyPageBlank)return;
        var page=panel;var owner=j;var bow=release;var letter=j.CurrentSchrift;
        var card=LedgerCard(list,"IORI   /   THE FOLDED SKY","eec37e",Motif.Star,"FoldedSkyCard");
        if(ink!=Schrift.None)
        {
            bool roofs=ink==Schrift.Horizon;
            DrawFoldedSky(card,roofs);
            LedgerText(card,roofs?
                "The roof road   ·   “We hung the paper stars high. Now I can see the way home from the last classroom.”":
                "The lantern ferry   ·   “We folded the stars into boats. The children on the other bank sent them back with names inside.”",
                17,"fff4df").Name="FoldedSkyEnding";
            return;
        }
        LedgerText(card,"“Father drew a way home. What about the children still waiting on the other bank? There’s one sheet left.”",17,"fff4df");
        LedgerText(card,"Horizon lights the rooftops. Tithe floats lanterns on the river. The first completed drawing stays here.",16,"c7dcec");
        if(!j.CanFoldSky)
        {
            LedgerText(card,"Learn and equip Horizon or Tithe below.",16,"efc67e");return;
        }
        int first=letter==Schrift.Horizon?1:2;
        bool bound=j.KeyForArt(1)!="Equip via F1"&&j.KeyForArt(2)!="Equip via F1";
        LedgerText(card,bound?SkyShot(first)+"   →   "+SkyShot(3-first)+"   →   "+SkyShot(first):
            "F1   ·   Bind Star Arrow and Arrow Rain first.",16,"86e3dc").Name="FoldedSkySequence";
        LedgerText(card,"Solo field   ·   Charge with live hits, then V three times. In one Vollständig, land the first shot on foot. "+
            "Move at least 6 m for the second, then at least 6 m back inside the 3 m ring for the last. "+
            "Menus and leaving solid ground break the line. Retry from the first shot. Travel and other activities end the assignment.",15,"c7dcec");
        bool armed=SkyArmed;
        bool Ready()=>SkyField&&!SchriftBusy()&&bound;
        Button(card,armed?"Put the paper away":!Ready()?"Prepare outside combat in a solo field":
            first==1?"Draw the roof road":"Fold the lantern ferry",()=>{
            if(panel!=page||j!=owner||bow!=release||letter!=j.CurrentSchrift||SkyArmed!=armed)return;
            if(armed){skyWatch!.QueueFree();skyWatch=null;Close();return;}
            if(!Ready())return;
            Close();
            BeginFoldedSky();
            Notify("Iori · V three times at full charge, then "+SkyShot(first));
        });
        var button=card.GetChild<Button>(-1);button.Name="FoldedSkyToggle";button.Disabled=!armed&&!Ready();
    }

    // A changing silhouette and route make both choices legible without color.
    static void DrawFoldedSky(VBoxContainer card,bool roofs)
    {
        var art=new Control{Name=roofs?"FoldedRoofRoad":"FoldedLanternFerry",
            CustomMinimumSize=new(0,104),MouseFilter=Control.MouseFilterEnum.Ignore};
        card.AddChild(art);
        art.Draw+=()=>{
            float w=art.Size.X;
            Color gold=new("ffd792"),mist=new("87d7df"),night=new("0c192c");
            art.DrawRect(new Rect2(Vector2.Zero,art.Size),night);
            for(int i=0;i<47;i++)
                art.DrawCircle(new(w*((i*37)%101)/101f,6+(i*17)%48),i%6==0?1.35f:.7f,new Color(mist,.55f));
            art.DrawCircle(new(w*.84f,27),15,gold);
            art.DrawCircle(new(w*.84f-5,23),14,night);
            if(roofs)
            {
                for(int i=0;i<12;i++)
                {
                    float x=i*w/12,y=65+(i*17)%24;
                    art.DrawRect(new Rect2(x,y,w/12,104-y),new Color("22405a"));
                    art.DrawLine(new(x,y),new(x+w/12,y),mist,1.4f,true);
                    for(int k=1;k<=3;k++)art.DrawRect(new Rect2(x+w*k/48,y+6,3,4),gold);
                }
            }
            else for(int i=0;i<38;i++)
                art.DrawLine(new(w*((i*23)%93)/100f,60+i%13*3),new(w*((i*23)%93+6)/100f,60+i%13*3),new Color(mist,.46f),1,true);
            Vector2 prior=default;
            for(int i=0;i<7;i++)
            {
                var p=new Vector2(w*(i+1)/8,roofs?47-22*Mathf.Sin(i*Mathf.Pi/6):72+9*Mathf.Sin(i*2));
                if(i>0)art.DrawLine(prior,p,new Color(gold,.5f),1,true);
                if(roofs)
                {
                    art.DrawLine(p+Vector2.Up*8,p+Vector2.Down*8,gold,2,true);
                    art.DrawLine(p+Vector2.Left*5,p+Vector2.Right*5,gold,2,true);
                }
                else
                {
                    art.DrawRect(new Rect2(p-new Vector2(4,9),new Vector2(8,10)),gold);
                    art.DrawColoredPolygon(new Vector2[]{p+new Vector2(-10,1),p+new Vector2(10,1),p+new Vector2(5,6),p+new Vector2(-5,6)},mist);
                }
                prior=p;
            }
        };
        art.Resized+=art.QueueRedraw;
    }

    static Planar SkyPlane(Vector3 p)=>new(p.X,p.Z);

    void BeginFoldedSky()
    {
        var watch=new FoldedSkyWatch{Run=new FoldedSkyRun(j,release),Name="FoldedSkyWatch"};
        skyWatch=watch;
        watch.Ring=new MeshInstance3D{Visible=false,Mesh=new TorusMesh{InnerRadius=2.94f,OuterRadius=3,Rings=40,RingSegments=6},
            MaterialOverride=Glow(new Color("72cfdb")),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        watch.AddChild(watch.Ring);
        watch.Note=Actor.Label(watch,"",.9f,new Color("ffe5a4"));
        watch.Note.Visible=false;
        watch.Sample=dt=>{
            if(watch!=skyWatch||!SkyField||!watch.Run.Current(j,release))return false;
            watch.LastClock=time;
            watch.LastFrame=Engine.GetPhysicsFrames();
            if(watch.Run.Marks>0&&!SampleSky(watch,dt))
            {
                watch.Run.Break();watch.Ring.Hide();watch.Note.Hide();
                if(panel==null)Notify("Line broken · Retry in Vollständig");
            }
            return true;
        };
        worldActors.AddChild(watch);
    }

    bool SkyGrounded=>body.IsOnFloor()&&FloorMotion.LengthSquared()<.0001f&&!Flying&&!WallRunning&&!AirWalking;
    bool SampleSky(FoldedSkyWatch watch,float dt)=>panel==null&&SkyGrounded&&watch.Run.Observe(
        SkyPlane(body.Position),SkyPlane(body.GetPositionDelta()),time,dt,watch.ResolvedFrame(time));

    // FormQuests receives the furthest hostile post-defense contact of the
    // paid core action. A long piercing hit counts exactly once.
    void FoldedSkyCredit(int slot,float distance,ref string reward)
    {
        if(!SkyArmed||!SkyField||slot is not (1 or 2)||!SkyGrounded||!release.Vollstandig)return;
        var watch=skyWatch!;var run=watch.Run;
        if(!SampleSky(watch,(float)GetPhysicsProcessDeltaTime()))
        {watch.Ring.Hide();watch.Note.Hide();return;}
        if(!run.Land(j,release,slot,distance,SkyPlane(body.Position),time,watch.ResolvedFrame(time)))return;
        if(run.Marks==1)
        {
            watch.Position=body.Position+Vector3.Up*.06f;
            watch.Ring.Show();watch.Note.Show();
        }
        if(!run.Complete)
        {
            watch.Note.Text=run.Marks==1?"Return here on shot 3":"Finish inside this ring";
            Notify($"Iori · {run.Marks}/3 · Move 6 m "+(run.Marks==2?"back · ":"· ")+SkyShot(run.NextArt));
            return;
        }
        if(!j.InkFoldedSky(run))return;
        watch.QueueFree();skyWatch=null;
        reward+=(reward.Length==0?"":" · ")+(run.Letter==Schrift.Horizon?"Roof road":"Lantern ferry")+" · M to see Iori’s drawing";
    }
}
