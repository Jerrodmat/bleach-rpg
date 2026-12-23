using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    const string NameTrailTitle="A Name Between Worlds";
    static readonly Vector3 HaruSite=new(90,0,21);
    Actor? nameGuest;
    Node3D? namePapers;
    MeshInstance3D? oldNamePage;
    int nameResidentTalk=-1;
    Control? nameResidentPanel;
    readonly float[] nameResidentPauses=new float[3];

    bool NameTrailLive=>!duel&&!Online&&!OnlineBusy&&!PartyJoined&&j.NameTrailAvailable;
    bool NameTrailQuiet=>NameTrailLive&&!HasFieldActivity&&invader==null&&CanReadHere;
    string HaruName=>j.NameTrailChoice==NameTrailDecision.LinkNames&&
        (int)j.NameTrail>=(int)NameTrailStage.Recorded?"Haru · Koharu":"Haru";
    bool HaruPresent=>NameTrailLive&&j.Realm==2&&(int)j.NameTrail>=(int)NameTrailStage.HeardEcho;

    void BuildNameGuest()
    {
        nameGuest=null;namePapers=null;oldNamePage=null;
        nameResidentTalk=-1;nameResidentPanel=null;Array.Clear(nameResidentPauses);
        if(j.Realm!=2||!NameTrailLive)return;
        nameGuest=new Actor(worldActors,5,HaruName,look:new Look(9,7,1,Pigment:0,Fabric:2,Accent:9,
            Female:true,Build:Look.Lean)){Pos=HaruSite};
        nameGuest.Rig.WeaponSocket.Hide();
        nameGuest.Root.Rotation=Vector3.Up*Mathf.Pi;
        nameGuest.Tag.Modulate=new Color("a8ead8");nameGuest.Tag.VisibilityRangeEnd=18;
        namePapers=new Node3D{Position=new(.16f,.24f,.24f),Rotation=new(.08f,0,-.24f)};
        nameGuest.Rig.UpperBodyPivot.AddChild(namePapers);
        MeshInstance3D Page(Vector3 at,Color color,float roll)
        {
            var page=new MeshInstance3D{Mesh=new BoxMesh{Size=new(.19f,.012f,.27f)},Position=at,
                Rotation=new(0,0,roll),MaterialOverride=new StandardMaterial3D{AlbedoColor=color,Roughness=.9f}};
            namePapers.AddChild(page);return page;
        }
        Page(new(0,.01f,0),new Color("f4ecda"),.16f);
        oldNamePage=Page(new(-.072f,.025f,.014f),new Color("d4ad7f"),-.2f);
        nameGuest.Root.Hide();
    }

    void TickNameGuest(float dt)
    {
        if(nameGuest==null)return;
        bool near=HaruPresent&&body.Position.DistanceSquaredTo(HaruSite)<45*45;
        bool first=!nameGuest.Root.Visible&&near;
        nameGuest.Root.Visible=near;
        if(!near)return;
        if(first)nameGuest.Root.ResetPhysicsInterpolation();
        nameGuest.Tag.Text=HaruName+" · traveler";
        if(namePapers!=null)namePapers.Visible=(int)j.NameTrail>=(int)NameTrailStage.Chosen;
        if(oldNamePage!=null)oldNamePage.Visible=j.NameTrailChoice==NameTrailDecision.LinkNames;
        var delta=Flat(body.Position-HaruSite);
        if(delta.LengthSquared() is >.2f and <100)
            nameGuest.Root.Rotation=Vector3.Up*Mathf.LerpAngle(nameGuest.Root.Rotation.Y,Facing(delta),
                1-Mathf.Exp(-8*dt));
        nameGuest.Pose(WorldTime+.7f,dt,false);
    }

    // Existing residents continue on their real walks. Only the one whose
    // optional story is open stops; elapsed route time resumes continuously.
    float NameResidentTime(int road,float dt)
    {
        if(nameResidentTalk==road)
        {
            if(panel!=null&&panel==nameResidentPanel)nameResidentPauses[road]+=dt;
            else{nameResidentTalk=-1;nameResidentPanel=null;}
        }
        return WorldTime-nameResidentPauses[road];
    }
    bool NameResidentPaused(int road)=>nameResidentTalk==road&&panel!=null&&panel==nameResidentPanel;
    void PauseNameResident(int road){nameResidentTalk=road;nameResidentPanel=panel;}

    bool NameResidentExpected(int road)
    {
        if(!NameTrailLive)return false;
        if(j.NameTrail==NameTrailStage.Complete)return (j.Realm,road) is (0,0) or (1,1) or (2,1);
        return (j.NameTrail,j.Realm,road) switch {
            (NameTrailStage.Offered,0,0) or (NameTrailStage.Letter,1,1) or (NameTrailStage.Archive,2,1)
            or (NameTrailStage.Chosen,1,1) or (NameTrailStage.Recorded,0,0)=>true,_=>false};
    }
    void OfferNameResident(VBoxContainer list,int road)
    {
        if(!NameResidentExpected(road)||!NameTrailQuiet)return;
        PauseNameResident(road);
        Button(list,(j.NameTrail==NameTrailStage.Complete?"Remember   ·   ":"Optional story   ·   ")+NameTrailTitle,
            ()=>OpenNameResident(road));
    }

    void NameResidentResult(int road,string line)
    {
        SaveJourney();
        var list=Menu(NameTrailTitle,line+"\n\n"+j.NameTrailObjective);
        PauseNameResident(road);
        if(j.NameTrail!=NameTrailStage.Complete)Button(list,"Track the next scene",PinNameTrail);
        Button(list,"Return to the field",Close);
    }

    void OpenNameResident(int road)
    {
        bool Here()=>NameTrailQuiet&&NearbyResident()==road&&NameResidentExpected(road);
        if(!Here()){Close();return;}
        VBoxContainer Scene(string title,string line)
        {
            var menu=Menu(NameTrailTitle+"   /   "+title,line);
            PauseNameResident(road);return menu;
        }
        void Act(VBoxContainer list,string label,Func<bool> advance,string reply)=>
            Button(list,label,()=>{if(!Here()||!advance()){Close();return;}NameResidentResult(road,reply);});
        VBoxContainer page;
        switch(j.NameTrail)
        {
            case NameTrailStage.Offered:
                page=Scene("Hana","“A girl used to sit here after school. Koharu. She always ordered two cups, even when she came alone. She died before she could return this little receipt. I don't know whether she found her way. Could you ask the soul archive? I would like to know that someone remembers her.”");
                Act(page,"Carry Hana's letter",j.BeginNameTrail,
                    "Hana folds the receipt into a clean letter. “Tell her the tea is still warm. Don't tell her she owes me anything.”");
                break;
            case NameTrailStage.Letter:
                page=Scene("Suzu","“Koharu crossed over, but her entry ends at the edge of Hueco Mundo. There is a second name in the margin, Haru. Nobody here knows if it was written by the same soul. Oren deals with mask fragments in the desert. Ask him what one name can remember.”");
                Act(page,"Take the unfinished archive page",j.ReadNameArchive,
                    "Suzu tears out a blank return slip, leaving the original entry intact. “Bring me what the soul wants recorded, not what an old book assumes.”");
                break;
            case NameTrailStage.Archive:
                page=Scene("Oren","“Haru trades me shards for water. An old Hunter carries the last fear her mask shed; it repeats the strike that took the memory. Meet the strike properly. Guard at the last instant or step through its warning. Listen to the echo before answering with your blade.”\n\nNo killing blow is required. Find a live hostile Hunter on the open road.");
                Act(page,"Promise to listen before striking",j.AcceptNameEcho,
                    "Oren slips a blank mask strip beside the receipt. “It will hold a name only when the echo is quiet enough for you to hear it.”");
                break;
            case NameTrailStage.Chosen:
                page=Scene("Suzu",j.NameTrailChoice==NameTrailDecision.LinkNames?
                    "“Then I will leave Koharu in the register and write Haru beside her. Not as a replacement. Two names for one traveler.”":
                    "“Then Haru deserves her own page. I'll seal the old entry rather than erase it. She can ask for it when she's ready.”");
                Act(page,"Record Haru's decision",j.ReturnNameArchive,j.NameTrailEnding+" A butterfly carries a copy toward the crossing.");
                break;
            case NameTrailStage.Recorded:
                page=Scene("Hana",j.NameTrailChoice==NameTrailDecision.LinkNames?
                    "Hana reads both names aloud. “Koharu. Haru. Both? She found another name out there? Then she really did keep going.” She sets two cups on the counter.":
                    "Hana unfolds the letter. “Haru. That's who she is now? I wish I could hear her say it.” She smiles and pours a fresh cup instead of the one she has kept waiting.");
                Button(page,"Deliver the letter and share the tea",()=>{
                    if(!Here()){Close();return;}
                    string reward=j.FinishNameTrail();
                    if(reward.Length==0){Close();return;}
                    audio.Play(AnimeSfxKind.KidoChime,1.12f,-10);
                    Progress(reward);
                    NameResidentResult(road,"“Tell Haru she can stop here whenever she wants. There will always be something warm for her.”\n\n"+j.NameTrailEnding+"\n\n"+reward);
                });
                break;
            default:
                page=Scene(walkers[road].Person.Name,j.Realm switch{
                    0=>"“I put her letter by the cups. Some mornings I think I hear someone laughing in the window.”\n\n"+j.NameTrailEnding,
                    1=>"“The archive will honor the name she chose.”\n\n"+j.NameTrailEnding,
                    _=>"“Haru stopped trading pieces of her mask as if they were debts. She says she has a friend who remembers her.”\n\n"+j.NameTrailEnding});
                break;
        }
        Button(page,"Return to the field",Close);
    }

    void HearNameTrailDefense(Foe source,string timing)
    {
        if(!NameTrailLive||j.NameTrail!=NameTrailStage.AwaitEcho||j.Realm!=2||inDojo||
            HasFieldActivity||invader!=null||Friendly(source)||source.Hp<=0||source==practice||
            source.Boss||source.FieldGuard||source.ContractKind>=0||source.IsRaid)return;
        if(!j.HearNameEcho(source.WorldId,timing))return;
        SaveJourney();
        Notify("You heard the echo: Haru. Find her north of Moonwell.");
    }

    string NameGuestPrompt()=>HaruPresent&&Near(HaruSite)?
        NameTrailQuiet?"E Speak with "+HaruName:"Leave combat to speak with Haru":"";

    void OpenNameGuest()
    {
        bool Here()=>HaruPresent&&Near(HaruSite)&&NameTrailQuiet;
        if(!Here())return;
        string text=j.NameTrail==NameTrailStage.HeardEcho?
            "A girl sits beneath the white arch, holding two slips of paper.\n\n“I'm Haru now. I used to be Koharu. Sometimes I remember the tea and the window, but not the way I got there. Hana waited for me? Tell her I didn't forget her. I want Haru to be my name either way. You can link it with Koharu in the archive, or leave that old page sealed. Both belong to me. Which story will you carry?”":
            j.NameTrailChoice==NameTrailDecision.LinkNames?
            "“Haru and Koharu. I don't have to be one or the other. Thank you for leaving room for both.”":
            "“Haru. It's strange how much quieter the wind sounds when nobody is trying to tell you who you used to be.”";
        var page=Menu(NameTrailTitle+"   /   "+HaruName,text);
        if(j.NameTrail==NameTrailStage.HeardEcho)
        {
            void Choose(string label,NameTrailDecision decision)=>Button(page,label,()=>{
                if(!Here()||!j.ChooseNameTrail(decision)){Close();return;}
                SaveJourney();Pulse(HaruSite,1.8f,new Color("a8ead8"),.6f);
                audio.Play(AnimeSfxKind.KidoChime,1.2f,-10);
                var reply=Menu(NameTrailTitle,(decision==NameTrailDecision.LinkNames?
                    "Haru places the two slips side by side. “Let them know both names are mine.”":
                    "Haru folds the old slip away. “Let them write Haru. I'll keep the other one for myself.”")+
                    "\n\nShe hands you the return slip. Take it to Suzu, then return the letter to Hana.");
                Button(reply,"Track the next scene",PinNameTrail);Button(reply,"Return to the field",Close);
            });
            Choose("Link both names · preserve her past and present",NameTrailDecision.LinkNames);
            Choose("Record Haru only · keep the old page sealed",NameTrailDecision.ChosenName);
        }
        Button(page,"Return to the field",Close);
    }

    // This pin is tied to the existing named resident's current road and
    // story scene, not to a stale render transform. TickResidents supplies
    // the same scheduled+alarm position used by the real visible walker.
    void RefreshNameResidentPin()
    {
        if(townPin is not {} pin||pin.NameRoad<0)return;
        if(!NameTrailLive||j.NameTrail==NameTrailStage.Complete||
            pin.NameRealm!=j.Realm||pin.NameStage!=j.NameTrail||
            pin.NameRoad>=walkers.Count||!NameResidentExpected(pin.NameRoad))
        {townPin=null;return;}
        townPin=pin with{Point=walkers[pin.NameRoad].Spot};
    }

    void PinNameTrail()
    {
        if(!NameTrailLive||j.NameTrail==NameTrailStage.Complete){Close();return;}
        if(j.Realm!=j.NameTrailRealm)
        {
            SetTownPin("Realm gate · "+Journey.RealmLabel(j.NameTrailRealm),gatePos);
            if(!j.CanTravel(j.NameTrailRealm))Notify("That crossing is sealed. Defeat the current guardian first.");
            return;
        }
        if(j.NameTrail==NameTrailStage.HeardEcho){SetTownPin("Haru · Moonwell",HaruSite);return;}
        if(j.NameTrail==NameTrailStage.AwaitEcho)
        {
            var f=foes.Where(x=>(x.WorldId is 1 or 4)&&x.Hp>0&&!Friendly(x))
                .OrderBy(x=>x.A.Pos.DistanceSquaredTo(body.Position)).FirstOrDefault();
            if(f!=null)SetTownPin("Live Hunter · listen through a perfect defense",f.A.Pos);
            else {Close();Notify("Wait for a live hostile Hunter to return.");}
            return;
        }
        int road=j.Realm==0?0:1;
        if(walkers.Count>road&&NameResidentExpected(road))
            SetTownPin(new Destination(j.Realm==0?"Hana · South road":j.Realm==1?"Suzu · East road":"Oren · East road",
                walkers[road].Spot,road,j.Realm,j.NameTrail));
        else Close();
    }

    void OpenNameTrail()
    {
        var list=Menu(NameTrailTitle,!NameTrailLive?"This optional story opens after the first guardian and uses your solo journey.":
            j.NameTrail==NameTrailStage.Complete?j.NameTrailEnding+"\n\nBoth worlds have received the letter. Speak to Haru, Hana, Suzu or Oren again whenever you wish.":
            j.NameTrailObjective+"\n\nFollow the letter across the realms. This is an optional story, not a gate on the main journey."+
            ((int)j.NameTrail>=(int)NameTrailStage.Recorded?"\n\n"+j.NameTrailEnding:""));
        if(NameTrailLive&&j.NameTrail!=NameTrailStage.Complete)Button(list,"Track the next scene",PinNameTrail);
        Button(list,"Back to district",OpenDistrict);Button(list,"Return to the field",Close);
    }
}
