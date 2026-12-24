using Godot;

namespace Adventure;

public partial class Expedition
{
    sealed record Neighbor(string Name, string Work, int Form, Look Look, string Line);
    static readonly Neighbor[] Neighborhood =
    [
        new("Hana","Tea seller",0,new(10,6,1,Pigment:1,Fabric:3,Accent:5,Female:true),
            "I keep the shop open until the last bus. The driver likes his tea cold. Says he lost the taste for hot things the night the bell stopped."),
        new("Rui","Sign painter",4,new(1,0,0,Pigment:4,Skin:3,Fabric:10,Accent:2),
            "Every arrow I painted on the station signs turned around overnight. I’ve been out here giving directions since six."),
        new("Mei","Crossing keeper",0,new(11,6,2,Pigment:0,Fabric:7,Accent:4,Female:true),
            "When the gates come down I hold my breath. Sometimes a shadow crosses the tracks before the train gets here."),
        new("Jun","Watch captain",1,new(7,4,3,Pigment:11,Skin:4,Fabric:1,Accent:3,Build:Look.Broad),
            "I can tell who made a sword by the sound of its scabbard. Yesterday I heard my first blade go by on its own."),
        new("Suzu","Archive runner",1,new(2,7,2,Pigment:1,Fabric:0,Accent:9,Female:true),
            "Ren stamps each parcel twice. Once to let it out of the archive, once to promise it a way back."),
        new("Toma","Bell founder",0,new(0,5,1,Pigment:2,Skin:2,Fabric:2,Accent:10),
            "My apprentice tried casting a bell in sand from the other side. It rang before we poured in the bronze."),
        new("Luz","Water carrier",5,new(9,8,0,Pigment:5,Skin:4,Fabric:2,Accent:7,Female:true),
            "I carry a little water in case a traveler remembers being thirsty. Yesterday someone asked if they could just listen to it."),
        new("Oren","Mask trader",5,new(6,9,2,Pigment:11,Fabric:2,Accent:8),
            "I used to weigh masks by the ounce. Now I ask what each one dreams about. Most of them dream about rain."),
        new("Cira","Trail scout",5,new(12,1,3,Pigment:2,Skin:3,Fabric:11,Accent:1,Female:true),
            "Every time the dunes shift I redraw the road. This morning the road drew a line back to my tent.")
    ];

    sealed class Walker(Neighbor person, Actor actor)
    {
        public Neighbor Person=person;
        public Actor Model=actor;
        // Always retain the real walker position for field guidance, even
        // when this actor's render transform is intentionally asleep.
        public Vector3 Spot=actor.Pos;
        public float PoseAge;
    }
    readonly List<Walker> walkers=new();

    void BuildResidents()
    {
        walkers.Clear();
        BuildArrowInk();
        for(int road=0;road<3;road++){
            var person=Neighborhood[j.Realm*3+road];
            var actor=new Actor(worldActors,person.Form,person.Name,look:person.Look);
            var p=ResidentWalk.At(road,WorldTime);
            actor.Pos=new(p.X,0,p.Z);
            actor.Rig.WeaponSocket.Hide();
            actor.Tag.VisibilityRangeEnd=12;
            actor.Tag.FontSize=33;
            actor.Tag.Modulate=new Color("a2ebce");
            actor.Root.ResetPhysicsInterpolation();
            walkers.Add(new(person,actor));
            if(road==0)RefreshBorrowedSecondBadge();
        }
        BuildReturnRoutesRuiBoard();
    }

    void TickResidents(float dt)
    {
        for(int road=0;road<walkers.Count;road++){
            var walker=walkers[road];
            var a=walker.Model;
            var p=ResidentWalk.At(road,NameResidentTime(road,dt));
            if(NameResidentPaused(road))p=p with{Direction=0};
            var axis=road==0?Vector3.Back:road==1?Vector3.Right:Vector3.Left;
            var shoulder=road==0?Vector3.Right:road==1?Vector3.Back:Vector3.Forward;
            Vector3 spot=new(p.X,0,p.Z);
            // Step aside for nearby fights, staying inside the 6 m clear lane.
            float alarm=0;
            foreach(var f in foes){
                if(f.Hp<=0||f==practice)continue;
                float range=f==invader?13:f.Boss?10:5;
                alarm=Mathf.Max(alarm,Mathf.Clamp((range-Flat(spot-f.A.Pos).Length())/3,0,1));
            }
            spot+=shoulder*alarm*.87f;
            walker.Spot=spot;
            float gap=spot.DistanceSquaredTo(body.Position);
            bool visible=gap<42*42;
            if(a.Root.Visible!=visible)a.Root.Visible=visible;
            if(!visible)continue;
            var direction=p.Direction==0?-shoulder:axis*p.Direction;
            if(p.Direction==0&&gap<16&&gap>.1f)direction=Flat(body.Position-spot);
            if(a.Pos.DistanceSquaredTo(spot)>4){
                a.Pos=spot;
                a.Root.ResetPhysicsInterpolation();
            }else a.Pos=spot;
            a.Root.Rotation=Vector3.Up*Mathf.LerpAngle(a.Root.Rotation.Y,Facing(direction),1-Mathf.Exp(-dt*10));
            a.Tag.Visible=practice==null;
            walker.PoseAge+=dt;
            if(gap>16*16&&walker.PoseAge<.08f)continue;
            a.LocalMotion=Vector3.Forward*1.5f;
            a.Pose(WorldTime+road,walker.PoseAge,p.Direction!=0,alarm>.6f);
            walker.PoseAge=0;
        }
        TickArrow(dt);
    }

    int NearbyResident()
    {
        if(duel||practice!=null)return -1;
        for(int i=0;i<walkers.Count;i++)
            if(walkers[i].Model.Pos.DistanceSquaredTo(body.Position)<9)return i;
        return -1;
    }
    string ResidentPrompt()
    {
        int road=NearbyResident();
        return road<0?"":"E Speak with "+walkers[road].Person.Name;
    }

    string RoadNews()
    {
        if(invader!=null)return $"Keep clear of the east road. {FoeName(invader)} came through a split in the air.";
        if(WarActive)return "There’s fighting on the west road. Hold both circles to drive the patrol out.";
        if(RaidActive)return "The gold circle is on the south road. When the seals turn, run north and south.";
        if(Guardian!=null)return $"The north road is empty. {j.BossName} is here.";
        if(j.RaidCleared)return j.CrossingStory;
        if(j.WestHeld)return j.DistrictReport;
        if(j.Cleared>j.Realm)return "People are walking the north road again. Someone even swept the steps at the gate.";
        if(j.NeedsClue)return $"Look for the {j.Clue} on the west road. The sound carries all the way here.";
        if(j.Errands[j.Realm]==1)return $"I saw a {Relic} on the east road. Is {Courier} still looking for it?";
        if(j.Jobs[j.Realm]==3)return "Your bounty is ready. The board is just east of Nao.";
        return j.Awakened?$"Listen for the pieces of the bell. Each {j.EnemyName} carries one.":"Nao keeps a practice ground by the crossing. Follow the sound of sparring.";
    }

    void OpenStreetStories()
    {
        string[] routes=["South","East","West"];
        var notes=walkers.Select((w,i)=>{
            string status=j.HeardResident(i)?"Heard":"Listen";
            return $"{routes[i]} road    /    {w.Person.Name}, {w.Person.Work}    ·    {status}";
        });
        var list=Menu($"Street stories   /   {j.RealmName}",
            "Press E to speak to a passerby and listen to their story. Hear all three for 15 XP and 8 coins.\n\n"+
            string.Join("\n\n",notes)+"\n\n"+RoadNews());
        if(j.Realm==0)Button(list,"The last bus   ·   Local guide",OpenTownGuide);
        Button(list,"Back to journal",Journal);
        Button(list,"Return to the field",Close);
    }

    void TalkResident()
    {
        int road=NearbyResident();
        if(road<0)return;
        var person=walkers[road].Person;
        string greeting=Form switch{
            1=>"A Soul Reaper. Will you hear a name for me?",
            2=>"Your bow makes the air hum. Another Quincy passed here at dawn.",
            3=>"A Hollow who stopped to listen. I’ll take my chances.",
            4=>"That chain moved on its own. You’re a Fullbringer, aren’t you?",
            5=>"You wear a piece of your old face. I know an Arrancar who does the same.",
            _=>"You can see me? Come closer."
        };
        string title=person.Name+"   /   "+person.Work;
        var list=Menu(title,$"“{greeting}”\n\n{RoadNews()}");
        OfferNameResident(list,road);
        OfferReturnRoutesResident(list,road);
        OfferArrowResident(list,road);
        OfferBorrowedSecond(list,road);
        Button(list,j.HeardResident(road)?"Hear the story again":"Listen to "+person.Name,()=>{
            string result=j.HearResident(road);
            if(result.Length>0)Progress(result);
            string status=j.Route==0?"Choose a journey to collect local stories.":
                j.LocalVoices==3?"All three voices heard   ·   "+j.RealmName:
                $"Local voices   {j.LocalVoices}/3   ·   Hear all three for 15 XP and 8 coins.\nFind the walkers on the south, east and west roads.";
            var reply=Menu(title,$"“{person.Line}”\n\n{status}");
            OfferArrowResident(reply,road);
            Button(reply,"Ask about the missing bell",()=>{
                var memory=Menu(title,"“"+j.StreetMemory+"”");
                Button(memory,"Leave",Close);
            });
            Button(reply,"Leave",Close);
        });
        Button(list,"Leave",Close);
    }
}
