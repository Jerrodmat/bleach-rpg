using Godot;
namespace Adventure;
public partial class Expedition
{
    MawChoiceRun? mawChoiceRun;
    Node3D? mawRemembrance;
    MeshInstance3D? mawRing,mawCrossA,mawCrossB;
    Label3D? mawMemoryLabel;
    static readonly Vector3 MawMemoryPoint=new(90,0,27);
    bool MawChoiceLocal=>MawChoiceBook.Enabled&&j.MawChoiceAvailable&&!duel&&!Online&&!OnlineBusy&&!PartyJoined&&!Guest&&
        !inDojo&&practice==null&&!HasFieldActivity&&!Participating&&invader==null&&life>0;
    bool MawChoiceGround=>body.IsOnFloor()&&!Flying&&!AirWalking;
    bool MawChoiceConversation=>MawChoiceLocal&&MawChoiceGround&&NearFieldSite()==2&&TownActivityLock().Length==0;
    System.Numerics.Vector3 MawChoicePoint(Vector3 worldPoint)
    {
        var p=worldPoint-Center(District.Danger);return new(p.X,p.Y,p.Z);
    }
    void BuildMawChoice()
    {
        mawChoiceRun=null;mawRemembrance=null;mawRing=mawCrossA=mawCrossB=null;mawMemoryLabel=null;
        if(!MawChoiceBook.Enabled||j.Realm!=2||duel)return;
        mawRemembrance=new Node3D{Name="MoonwellChoiceRemembrance",Position=MawMemoryPoint,Visible=false};
        worldActors.AddChild(mawRemembrance);
        MeshInstance3D Part(Mesh mesh,Material material,Vector3 p)
        {
            var m=new MeshInstance3D{Mesh=mesh,MaterialOverride=material,Position=p,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            mawRemembrance.AddChild(m);return m;
        }
        var bone=new StandardMaterial3D{AlbedoColor=new("dcdad2"),Roughness=.86f};
        Part(new CylinderMesh{TopRadius=.47f,BottomRadius=.62f,Height=.24f,RadialSegments=7},bone,new(0,.12f,0));
        Part(new CylinderMesh{TopRadius=.26f,BottomRadius=.36f,Height=.70f,RadialSegments=7},bone,new(0,.55f,0));
        var mint=Glow(new Color("8efde0"));var gold=Glow(new Color("ffc99e"));
        mawRing=Part(new TorusMesh{InnerRadius=.34f,OuterRadius=.43f,Rings=24,RingSegments=8},mint,new(0,.98f,0));
        mawRing.Rotation=Vector3.Right*Mathf.Pi*.5f;
        mawCrossA=Part(new BoxMesh{Size=new(.12f,.86f,.12f)},gold,new(0,.98f,0));mawCrossA.Rotation=Vector3.Back*.78f;
        mawCrossB=Part(new BoxMesh{Size=new(.12f,.86f,.12f)},gold,new(0,.98f,0));mawCrossB.Rotation=Vector3.Back*-.78f;
        mawMemoryLabel=Actor.Label(mawRemembrance,"",1.68f,new Color("caffed"));
        mawMemoryLabel.VisibilityRangeEnd=42;mawMemoryLabel.VisibilityRangeBegin=1;
        RefreshMawRemembrance();
    }
    void RefreshMawRemembrance()
    {
        if(!IsInstanceValid(mawRemembrance))return;
        var choice=j.MawRemembrance;
        bool shown=MawChoiceBook.Valid(choice);
        mawRemembrance!.Visible=shown&&body.Position.DistanceSquaredTo(MawMemoryPoint)<90*90;
        mawRing!.Visible=shown&&choice==MawChoice.Shelter;
        mawCrossA!.Visible=mawCrossB!.Visible=shown&&choice==MawChoice.Clear;
        mawMemoryLabel!.Text=shown?"◆ "+MawChoiceBook.Name(choice):"";
    }
    void MawChoiceMovement(Vector3 before,float dt)
    {
        if(!MawChoiceLocal||mawChoiceRun==null)
        {
            if(mawChoiceRun is {Phase:not (MawChoicePhase.Return or MawChoicePhase.Failed)})mawChoiceRun.Fail("Activity interrupted. Return to Nima.");
            return;
        }
        var run=mawChoiceRun;var last=run.Last==DistrictLife.FirstGuard?hunter:flanker;var first=last==hunter?flanker:hunter;
        var old=run.Phase;
        run.Step(MawChoicePoint(before),MawChoicePoint(body.Position),dt,MawChoiceGround,
            hunter.Hp==hunter.Max&&flanker.Hp==flanker.Max,first.Hp<=0,last.Hp>0,
            last.MawMove!=MawPattern.None&&last.Windup>0);
        MawChoiceChanged(old);
    }
    void MawChoiceDeath(Foe f)
    {
        if(!MawChoiceLocal||mawChoiceRun==null||!InDanger(body.Position)||!f.FieldGuard||(f!=hunter&&f!=flanker))return;
        var old=mawChoiceRun.Phase;mawChoiceRun.Death(f.WorldId,Calm);MawChoiceChanged(old);
    }
    void MawChoiceWarning(Foe f,MawPattern move)
    {
        if(!MawChoiceLocal||mawChoiceRun==null)return;
        var old=mawChoiceRun.Phase;mawChoiceRun.Warning(f.WorldId,move,MawChoicePoint(body.Position),MawChoiceGround,MawThreat(f,body.Position));
        MawChoiceChanged(old);
    }
    void MawChoiceImpact(Foe f,MawPattern move,bool hit)
    {
        if(!MawChoiceLocal||mawChoiceRun==null)return;
        var old=mawChoiceRun.Phase;mawChoiceRun.Impact(f.WorldId,move,MawChoicePoint(body.Position),MawChoiceGround,hit);
        MawChoiceChanged(old);
    }
    void MawChoiceChanged(MawChoicePhase old)
    {
        if(mawChoiceRun is not {} run||old==run.Phase)return;
        if(run.Phase==MawChoicePhase.Return){
            townPin=new("Moonwell · Return to Nima",Center(District.Haven));
            Notify("Your choice is proven · Return to Nima at Moonwell");
        }
        else if(run.Phase==MawChoicePhase.Failed)Notify(run.Failure);
        else if(run.Phase==MawChoicePhase.Safe)
            Notify(run.Choice==MawChoice.Shelter?"Safe center proven · Leave the basin with the Hunter alive":"Safe sector proven · Defeat the last guard");
    }
    void MawChoiceHud()
    {
        if(!MawChoiceLocal||mawChoiceRun is not {} run||body.Position.DistanceTo(Center(District.Danger))>24)return;
        string next=run.Phase switch{
            MawChoicePhase.Waiting=>"Enter with both guards healthy",
            MawChoicePhase.First=>run.Choice==MawChoice.Shelter?"Defeat Jackal first":"Defeat Hunter first",
            MawChoicePhase.AwaitWarning=>"Stand inside the coming red shape",
            MawChoicePhase.Warning=>run.Choice==MawChoice.Shelter?"Move into the center":"Move between the cuts",
            MawChoicePhase.Safe=>run.Choice==MawChoice.Shelter?"Leave basin · Hunter alive":"Defeat the last guard",
            MawChoicePhase.Return=>"Return to Nima",
            _=>"Retry at Nima"};
        hud.FieldNotice=(InDanger(body.Position)&&!Calm?"Thirst −2 HP/s · ":"")+next;
    }
    void TrackMawChoice()
    {
        if(!MawChoiceLocal)return;
        if(mawChoiceRun is {Phase:not (MawChoicePhase.Return or MawChoicePhase.Failed)})SetTownPin("Maw Basin · Two fears",Center(District.Danger));
        else SetTownPin("Moonwell · Nima",Center(District.Haven));
    }
    void OfferMawChoice(VBoxContainer list,int realm,int step)
    {
        if(realm!=2||step!=2||!MawChoiceLocal)return;
        Button(list,"Optional epilogue · A scout's two fears",OpenMawChoice);
        list.GetChild<Button>(-1).Name="MawChoiceOffer";
    }
    void OpenMawChoice()
    {
        if(!MawChoiceConversation){Close();return;}
        var receipt=j.MawRemembrance;var run=mawChoiceRun;
        var list=LedgerShell("MawChoice","Nima   /   A scout's two fears",
            MawChoiceBook.Valid(receipt)?(receipt==MawChoice.Shelter?
                "The scout draws a circle around a tiny crescent. “We can find a shelter without silencing every voice in the dunes.”":
                "The scout crosses two pale lines. “For a while there is a safe road through those bones. We remember who made it.”"):
            run?.Phase==MawChoicePhase.Return?"The scout is listening. Record your proven choice; the old rescue and rewards remain as they were.":
            "“The two guards still return to those sands. Will you show my scout a way to live among them, or clear a road?” Choose an approach. Both must begin with both guards healthy and an actual warning. No additional reward or change to the old rescue. You can retry if the order or timing goes wrong.",out _);
        if(MawChoiceBook.Valid(receipt)){Button(list,"Leave",Close);return;}
        if(run?.Phase==MawChoicePhase.Return)
        {
            Button(list,"Remember this choice",()=>{
                if(!MawChoiceConversation||mawChoiceRun!=run||!j.RecordMawChoice(run)){Close();return;}
                SaveJourney();RefreshMawRemembrance();mawChoiceRun=null;OpenMawChoice();
            });
            list.GetChild<Button>(-1).Name="MawChoiceRemember";
        }
        else
        {
            if(run?.Phase==MawChoicePhase.Failed)LedgerText(list,run.Failure,16,"f4c574");
            void Offer(MawChoice choice,string caption,string text)
            {
                var card=LedgerCard(list,caption,choice==MawChoice.Shelter?"89dfd4":"f4c574",Motif.Bone,"MawChoice"+choice+"Card");
                LedgerText(card,text,16,"d8e4ee");
                Button(card,(run==null?"Choose ":"Retry / choose ")+MawChoiceBook.Name(choice),()=>{
                    if(!MawChoiceConversation||j.MawRemembrance!=MawChoice.None||mawChoiceRun?.Phase==MawChoicePhase.Return){Close();return;}
                    mawChoiceRun=new(choice);TrackMawChoice();
                });
                card.GetChild<Button>(-1).Name="MawChoice"+choice;
            }
            Offer(MawChoice.Shelter,"SHELTER THE LIVING",
                "Defeat the Bone Jackal first. Wait in the ring beyond 3.2m from the center. When Rising Maw is committed, step into the real safe center on the ground. Leave the basin with the Hunter alive.");
            Offer(MawChoice.Clear,"CLEAR THE ROAD",
                "Defeat the Maw Hunter first. Stand on a diagonal of the cross. When Bone Cross commits, step between the cuts on the ground, then defeat the last Jackal.");
        }
        Button(list,"Leave",Close);
    }
}
