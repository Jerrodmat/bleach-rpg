using Godot;

namespace Adventure;

internal sealed record OuterRoadVoice(string Name,string Work,string Greeting,string Before,string After,
    string Rescue,string CompanionLine,string WalkStart,string WalkEnd);

public partial class Expedition
{
    static readonly OuterRoadVoice[] CourtRoadVoices=[
        new("Akari","Rukongai messenger","I carry the news on foot, not on a sword.",
            "The north road has gone quiet. I deliver letters to the houses that keep their lamps on.",
            "The gates have opened again. Today I carry two wedding invitations and not a single summons.",
            "The rescued recruit still asks his captain for the sleeve he left behind.",
            "Even a quiet road has stories.","Listen to the sandals on the stones.","Someone will be waiting at the next lamp."),
        new("Haruto","Archive courier","Mina walks these rounds with me. She knows every bent gate in Rukongai.",
            "The guard at the wall won't take new dispatches until the clapper is found.",
            "The north gate keeper asked us to bring the first ordinary mail since the fighting.",
            "We're carrying indigo thread for the recruit who returned.",
            "Mina: The road smells of cedar.","Mina says each house keeps a different lantern.","Haruto: At the next bend, the lamps change."),
        new("Ichiyo","Tea merchant","I can tell which houses are home by the sound of their kettles.",
            "I take the long road because the main gate's guards are restless.",
            "The shops can stay open again; there's no need to hide the last kettle.",
            "Suzu's spring has been busy since the recruit came home.",
            "A little warmth travels far.","Tea tastes better after a long walk.","The next road is always someone else's home.")
    ];
    static readonly OuterRoadVoice[] SandRoadVoices=[
        new("Tessera","Water carrier","You can walk beside me. I have enough water for two.",
            "The wind carries the Choir's voices across the sand. Keep away from the pale court.",
            "We can hear the wind itself again. There is room to speak between its notes.",
            "A scout returned from the Maw. The well reflects one moon now.",
            "Even the desert remembers rain.","Watch the shadows of the bones.","The sand holds a trail for everyone who returns."),
        new("Sable","Dune scout","Vero follows my footsteps. He is learning which shadows shelter you.",
            "We walk the same roads until the bone voices stop calling from the north.",
            "The Choir is quiet. I'm teaching Vero the long route around the ribs.",
            "We heard the missing scout's song. It is safe to draw water beside the well.",
            "Vero: Follow the pale shadow.","Vero is listening for the wind under the ribs.","Sable: A trail is a promise to return."),
        new("Loma","Mask trader","An old mask is worth more than its weight in sand.",
            "The Choir makes every shard ring. I only carry pieces that still let me sleep.",
            "The shards no longer hum against one another. Now I can hear their memories.",
            "The scout brought back a little moonlight. Some shards have warmed in my hands.",
            "Keep the faces that remember.","A hollow mask can be a memory, not a wound.","Some shards are too precious to trade.")
    ];
    readonly int[] roadDirections=[1,1,1],roadSteps=new int[3];
    readonly float[] roadPauses=new float[3],roadAlarms=new float[3];
    // Logical route positions remain valid even when the camera hides the rig.
    readonly Vector3[] roadWalkAt=new Vector3[3];
    readonly bool[] roadWalkEligible=new bool[3];
    Actor? roadCompanion;
    Label3D? roadAside;
    Control? roadTalkPanel;
    int roadTalk=-1,roadWalk=-1;
    float roadWalkDistance,roadWalkAway,roadAsideUntil;
    Vector3 roadPrevious;
    string roadWalkLine="";
    float companyPoseAge;

    OuterRoadVoice RoadVoice(int i)=>(j.Realm==1?CourtRoadVoices:SandRoadVoices)[i];
    static bool OuterRoad(Vector3 p)=>Mathf.Max(Mathf.Abs(p.X),Mathf.Abs(p.Z))>=240;
    string RoadCompanionName=>j.Realm==1?"Mina":"Vero";

    void ResetOuterRoadCompany()
    {
        roadCompanion=null;roadAside=null;roadTalkPanel=null;
        roadTalk=roadWalk=-1;roadWalkDistance=roadWalkAway=roadAsideUntil=companyPoseAge=0;
        roadWalkLine="";
        Array.Clear(roadPauses);Array.Clear(roadAlarms);Array.Clear(roadSteps);
        Array.Clear(roadWalkAt);Array.Clear(roadWalkEligible);
        Array.Fill(roadDirections,1);
    }

    void BuildOuterRoadCompany(bool court)
    {
        roadCompanion=new Actor(worldActors,court?0:5,RoadCompanionName,look:court?
            new Look(11,6,1,Pigment:1,Fabric:3,Accent:5,Female:true,Build:Look.Lean):
            new Look(6,8,0,Pigment:0,Fabric:2,Accent:8,Build:Look.Lean));
        roadCompanion.Rig.WeaponSocket.Hide();roadCompanion.Root.Hide();roadCompanion.Tag.Hide();
        roadCompanion.Tag.FontSize=30;roadCompanion.Tag.VisibilityRangeEnd=12;
        roadCompanion.Tag.Modulate=new Color("a2ebce");
        TravelerBundle(roadCompanion,court);
        roadAside=Actor.Label(worldActors,"",0,new Color("f7e7c6"));
        roadAside.FontSize=27;roadAside.VisibilityRangeBegin=0;roadAside.VisibilityRangeEnd=17;roadAside.NoDepthTest=false;roadAside.Hide();
    }

    void AdvanceRoadTalk(float dt)
    {
        if(roadTalk<0)return;
        if(panel==null||panel!=roadTalkPanel){roadTalk=-1;roadTalkPanel=null;return;}
        roadPauses[roadTalk]+=dt;
    }

    void RoadLeadPose(int i,Actor actor,Vector3 spot,int step,float gap,float alarm)
    {
        roadSteps[i]=step;roadAlarms[i]=alarm;
        if(step!=0)roadDirections[i]=step;
        actor.Tag.Visible=OuterRoad(spot)&&gap<9*9;
        if(actor.Tag.Visible)actor.Tag.Text=RoadVoice(i).Name+" · "+RoadVoice(i).Work;
    }

    void TickOuterRoadCompany(float dt)
    {
        if(roadCompanion==null||roadAside==null||spiritTravelers.Count!=3)return;
        var companion=roadCompanion;
        var lead=spiritTravelers[1];
        bool pair=lead.Root.Visible&&OuterRoad(lead.Pos);
        if(!pair)companion.Root.Hide();
        else
        {
            var route=SpiritRoutes[1];
            var axis=route.AlongX?Vector3.Right:Vector3.Back;
            var shoulder=(route.AlongX?Vector3.Back:Vector3.Right)*Math.Sign(route.Lane);
            var target=lead.Pos-axis*roadDirections[1]*1.7f+shoulder*.72f;
            bool placed=!companion.Root.Visible||companion.Pos.DistanceSquaredTo(target)>25;
            var old=companion.Pos;
            companion.Pos=placed?target:old.MoveToward(target,dt*3.15f);
            if(placed){companion.Root.Show();companion.Root.ResetPhysicsInterpolation();}
            float gap=body.Position.DistanceSquaredTo(companion.Pos);
            // Match the main traveler's camera-silhouette exclusion.
            var chest=companion.Pos+Vector3.Up*1.06f;
            var sight=Geometry3D.GetClosestPointToSegment(chest,camera.Position,body.Position+Vector3.Up*1.13f);
            if(chest.DistanceSquaredTo(sight)<.76f)companion.Root.Hide();
            if(companion.Root.Visible)
            {
                var facing=roadTalk==1||roadSteps[1]==0||gap<4?Flat(body.Position-companion.Pos):axis*roadDirections[1];
                if(facing.LengthSquared()>.01f)
                    companion.Root.Rotation=Vector3.Up*Mathf.LerpAngle(companion.Root.Rotation.Y,Facing(facing),
                        placed?1:1-MathF.Exp(-8*dt));
                companion.Tag.Visible=gap<81;
                companyPoseAge+=dt;
                if(placed||gap<16*16||companyPoseAge>=.09f)
                {
                    var motion=placed?Vector3.Zero:Flat(companion.Pos-old)/MathF.Max(dt,.001f);
                    companion.LocalMotion=motion.Rotated(Vector3.Up,-companion.Root.Rotation.Y);
                    companion.Pose(WorldTime+.6f,companyPoseAge,motion.LengthSquared()>.06f,roadAlarms[1]>.34f);
                    companyPoseAge=0;
                }
            }
        }
        // A voluntary walk-along is a scene, not a quest or currency source.
        // It progresses only while near the actually walking NPC.
        if(roadWalk>=0)
        {
            var point=roadWalkAt[roadWalk];
            var distance=point.DistanceTo(body.Position);
            float moved=point.DistanceTo(roadPrevious);
            roadPrevious=point;
            // Visibility is a camera optimization, not an NPC proximity test.
            // Preserve the actual range, combat, route and continuity rules.
            if(!roadWalkEligible[roadWalk]||!OuterRoad(point)||distance>8||MovementCombat||
                roadAlarms[roadWalk]>.34f||panel!=null||moved>3)
            {
                roadWalkAway+=dt;
                if(roadWalkAway>2){roadWalk=-1;roadWalkLine="";roadAsideUntil=0;}
            }
            else
            {
                roadWalkAway=0;
                float before=roadWalkDistance;
                if(roadSteps[roadWalk]!=0)roadWalkDistance+=moved;
                if(before<3&&roadWalkDistance>=3)
                {
                    roadWalkLine=RoadVoice(roadWalk).WalkStart;roadAsideUntil=WorldTime+5;
                }
                if(before<12&&roadWalkDistance>=12)
                {
                    roadWalkLine=RoadVoice(roadWalk).WalkEnd;roadAsideUntil=WorldTime+5;
                }
                if(roadWalkDistance>=14&&WorldTime>=roadAsideUntil)
                {
                    roadWalk=-1;roadWalkLine="";
                }
            }
        }
        if(panel!=null||MovementCombat){roadAside.Hide();return;}
        if(roadWalk>=0&&WorldTime<roadAsideUntil&&roadWalkLine.Length>0&&
            spiritTravelers[roadWalk].Root.Visible&&body.Position.DistanceSquaredTo(spiritTravelers[roadWalk].Pos)<100)
        {
            roadAside.Position=spiritTravelers[roadWalk].Pos+Vector3.Up*2.7f;
            roadAside.Text=roadWalkLine;roadAside.Show();return;
        }
        if(pair&&companion.Root.Visible&&roadSteps[1]==0&&roadAlarms[1]<.1f&&
            body.Position.DistanceSquaredTo(lead.Pos)<7*7)
        {
            roadAside.Position=(lead.Pos+companion.Pos)*.5f+Vector3.Up*2.7f;
            roadAside.Text=RoadVoice(1).CompanionLine;roadAside.Show();
        }
        else roadAside.Hide();
    }

    int NearSpiritTraveler()
    {
        if(duel||j.OpeningActive||!j.Awakened||practice!=null||inDojo||!CanReadHere)return -1;
        if(roadCompanion is {Root.Visible:true} && OuterRoad(roadCompanion.Pos)&&Near(roadCompanion.Pos))return 1;
        for(int i=0;i<spiritTravelers.Count;i++)
            if(spiritTravelers[i].Root.Visible&&OuterRoad(spiritTravelers[i].Pos)&&Near(spiritTravelers[i].Pos))return i;
        return -1;
    }

    string SpiritTravelerPrompt()=>NearSpiritTraveler() is >=0 and var i?"E Speak with "+RoadVoice(i).Name:"";

    string RoadGreeting()=>Form switch{
        1=>"A Soul Reaper, out this far? You're welcome on this road.",
        2=>"Your silver arrows leave a very clean trail.",
        3=>"You stopped to listen. I won't run.",
        4=>"Something precious brought you here, didn't it?",
        5=>"You have a name beneath that mask, too.",
        _=>"It's good to meet a traveler."};

    string TravelerNews(OuterRoadVoice voice)
    {
        string text=j.Cleared>j.Realm?voice.After:voice.Before;
        if(j.HasDeed(1))text+="\n\n"+voice.Rescue;
        if(j.ChronicleCount(j.Realm)>0)text+="\n\nThe restored echoes give travelers a place to rest on the distant roads.";
        return text;
    }

    void TalkSpiritTraveler()
    {
        int i=NearSpiritTraveler();
        if(i<0)return;
        var voice=RoadVoice(i);
        bool pair=i==1&&roadCompanion is {Root.Visible:true};
        var list=Menu(voice.Name+"   /   "+voice.Work+(pair?" & "+RoadCompanionName:""),
            "“"+RoadGreeting()+"”\n\n"+voice.Greeting+"\n\n"+TravelerNews(voice));
        roadTalk=i;roadTalkPanel=panel;
        Button(list,"Walk with "+(pair?"us":"me"),()=>{
            Close();
            if(NearSpiritTraveler()!=i)return;
            roadWalk=i;roadWalkDistance=roadWalkAway=0;
            roadPrevious=roadWalkAt[i];
            roadWalkLine="";roadAsideUntil=0;
            Notify("Walk beside "+voice.Name+" to listen. Leave whenever you like.");
        });
        Button(list,"Safe travels",Close);
    }
}
