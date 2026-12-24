using Godot;

namespace Adventure;

public partial class Expedition
{
    const string ReedTitle="A Drum Without a Skin";
    readonly bool reedDrumEnabled=OS.GetCmdlineUserArgs().Contains("reed-drum");
    ReedDrumStudy? reedDrum;
    Node3D? reedDisplay;
    MeshInstance3D reedReach=null!;
    readonly List<Label3D> reedLabels=[];
    static Vector3 ReedCenter=>RoostSites[ReedDrumStudy.Roost];
    static Vector3 ReedApproach=>ReedCenter+Vector3.Back*8;
    System.Numerics.Vector3 ReedOffset=>RidePoint(body.Position-ReedCenter);
    bool ReedSolo=>reedDrumEnabled&&j.Realm==1&&j.Route>0&&j.Awakened&&j.Cleared>=1&&
        !j.OpeningActive&&!j.IsTestRun&&!inDojo&&dojo==null&&!duel&&!Online&&!OnlineBusy&&!PartyJoined&&!Guest;
    bool ReedEligible=>ReedSolo&&j.CanStudyTempleDrum;
    bool ReedQuiet=>life>0&&!HasFieldActivity&&!WatchRunActive&&!Participating&&clash==null&&invader==null&&
        body.IsOnFloor()&&!Flying&&!AirWalking&&!WallRunning&&!Traveling&&TownActivityLock().Length==0;
    // Cover the entire stock E sphere, including its top. An airborne Q+E
    // during the lesson must never fall through to ordinary discovery.
    bool ReedHere=>reedDrum!=null&&ReedEligible&&
        (Near(ReedCenter)||ReedOffset is {X:>=-7 and <=7,Y:>=-1 and <=1,Z:>=-5 and <=13});
    Technique ReedWave=>j.TechniqueFor(ReedDrumStudy.Skill);

    void ReedDistrictLead(VBoxContainer list)
    {
        if(!ReedSolo||j.LearnedSkill(ReedDrumStudy.Skill))return;
        var court=outposts.FirstOrDefault(p=>p.Site.Origin==1);
        if(court==null)return;
        var owner=panel;
        Button(list,reedDrum!=null?"Temple Drum · Return to the reeds":
            j.Settled(1)?"Temple Drum · Find Chiyo":"Temple Drum · Repair Reed Court",()=>{
            if(panel!=owner||!ReedSolo||j.LearnedSkill(ReedDrumStudy.Skill))return;
            if(reedDrum!=null)SetTownPin("Two amber reeds · North roost",ReedApproach);
            else SetTownPin("Reed Court · Chiyo",court.Keeper.Pos);
        });
    }

    void OfferReedDrum(VBoxContainer list,Outpost post)
    {
        if(!ReedEligible)return;
        var owner=panel;
        bool Present()=>ReedEligible&&ReedQuiet&&NearbyPost()==post&&post.Site.Origin==1;
        Button(list,reedDrum==null?"Study Temple Drum with Chiyo":"Review Temple Drum with Chiyo",()=>{
            if(panel!=owner)return;
            if(!Present()){Close();Notify("Land at Reed Court and finish any other activity.");return;}
            var page=LedgerShell("ReedDrumLesson",ReedTitle,
                "Chiyo turns a lantern in her palms. “A drum with no skin. What do you strike? The space between people. Stand by one friend and you’ll miss another.”",out var scene);
            LedgerText(page,ReedWave.Name+"   /   "+ReedWave.Guide,18,"ffdc99");
            LedgerText(page,"Beyond the north gate, hold Q at the amber reeds. Move until both amber reeds light and the white one stays dark. Press E with Q held.",17,"fff0dd");
            LedgerText(page,"Walk into the roost. Bring all three inside the circle and press Q + E again. The preview costs no SP. Only the roost teaches the skill.",17,"d9ede6");
            LedgerText(page,"Optional solo practice. Changing realms or reloading ends it. Use E without Q at the reeds to leave and learn normally.",15,"b9c9dc");
            Button(page,"Mark the two amber reeds",()=>{
                if(panel!=scene||!Present())return;
                ResetReedDrum();reedDrum=new();
                BuildReedDisplay();
                SetTownPin("Two amber reeds · North roost",ReedApproach);
            });
            Button(page,"Leave",Close);
        });
    }

    void ResetReedDrum()
    {
        if(IsInstanceValid(reedDisplay)){reedDisplay!.Hide();reedDisplay.QueueFree();}
        reedLabels.Clear();reedDisplay=null;reedDrum=null;
    }

    int ReedFootprint()
    {
        int clear=0;
        for(int i=0;i<ReedDrumStudy.Reeds.Length;i++)
        {
            var v=ReedDrumStudy.Reeds[i];
            if(ClearTownPath(body.Position,ReedCenter+new Vector3(v.X,v.Y,v.Z)))clear|=1<<i;
        }
        return ReedDrumStudy.Footprint(ReedOffset,ReedWave,clear);
    }
    string ReedPrompt()
    {
        if(!ReedHere)return "";
        if(!ReedQuiet)return "E Land and finish other activities";
        if(!Input.IsKeyPressed(Key.Q))return "Q Show Temple Drum reach  ·  E Options";
        return reedDrum!.Pair?"E Include all three at the roost":"E Include only the two amber reeds";
    }

    bool HandleReedDrum(int index)
    {
        if(!ReedHere)return false;
        if(!ReedQuiet){Notify(ReedPrompt());return true;}
        if(!Input.IsKeyPressed(Key.Q))
        {
            var list=Menu(ReedTitle,"Hold Q and use E to mark only the amber pair, then all three at the roost. Stay on foot between readings. Opening a menu clears the first reading.");
            var owner=panel;
            Button(list,"Return to practice",Close);
            Button(list,"Stop the lesson · Keep ordinary roost access",()=>{
                if(panel!=owner||!ReedHere)return;
                if(townPin?.Point==ReedApproach)townPin=null;
                ResetReedDrum();Close();Notify("Lesson ended · Learn normally with E at the roost");
            });
            return true;
        }
        bool prior=reedDrum!.Pair;
        if(reedDrum.Measure(ReedOffset,Engine.GetPhysicsFrames(),Input.IsKeyPressed(Key.Q),ReedQuiet,ReedFootprint(),index==ReedDrumStudy.Roost))
            return false; // Hand this exact E back to the original roost.
        Notify(reedDrum.Pair?!prior?"Two answer · Walk to the roost and include all three":"Move closer to the white reed at the roost":
            "Step south · Both amber reeds in, white reed out");
        return true;
    }

    void ReedDrumLearned()
    {
        ResetReedDrum();
        if(townPin?.Point==ReedApproach)townPin=null;
        int slot=Array.IndexOf(hud.SkillIds,ReedDrumStudy.Skill);
        var page=Menu(ReedTitle,"The paper strips snap together. Across the courtyard, a fourth stirs in Chiyo’s hand.\n\n"+
            ReedWave.Name+"   /   "+ReedWave.Guide+"\n\n"+
            (slot<0?"Your bar is full. Choose a slot in F1.":"Press "+Journey.KeyLabel(slot)+" near a hostile target.")+
            " The wave starts at your feet. The spirit return requires a live target.");
        Button(page,"Return to the field",Close);
    }

    void BuildReedDisplay()
    {
        var root=new Node3D{Name="ReedDrumPreview",Position=ReedCenter,Visible=false};
        worldActors.AddChild(root);reedDisplay=root;
        var cane=new StandardMaterial3D{AlbedoColor=new("604435")};
        for(int i=0;i<ReedDrumStudy.Reeds.Length;i++)
        {
            var v=ReedDrumStudy.Reeds[i];
            var stand=new Node3D{Position=new(v.X,v.Y,v.Z)};
            root.AddChild(stand);
            var dye=new Color(i==2?"e9f7ff":"ffbc54");
            stand.AddChild(new MeshInstance3D{Position=Vector3.Up*.87f,MaterialOverride=cane,
                Mesh=new CylinderMesh{TopRadius=.018f,BottomRadius=.041f,Height=1.74f,RadialSegments=7}});
            stand.AddChild(new MeshInstance3D{Position=new(.14f,1.33f,0),Rotation=new(0,.25f,.17f),
                Mesh=new BoxMesh{Size=new(.24f,.73f,.024f)},MaterialOverride=Glow(dye)});
            var tag=Actor.Label(stand,i==2?"White":"Amber",1.99f,dye);
            tag.VisibilityRangeBegin=0;tag.PixelSize=.0044f;reedLabels.Add(tag);
        }
        float range=ReedWave.Range;
        reedReach=new MeshInstance3D{Name="TempleDrumReach",Visible=false,
            Mesh=new TorusMesh{OuterRadius=range,InnerRadius=range-.085f,Rings=64,RingSegments=6},
            MaterialOverride=Glow(new Color("82f4d9")),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        root.AddChild(reedReach);
    }

    void TickReedDrum(float dt)
    {
        if(reedDrum==null)return;
        if(!ReedEligible){ResetReedDrum();return;}
        var p=ReedOffset;
        bool pair=reedDrum.Pair;
        reedDrum.Observe(p,Engine.GetPhysicsFrames(),dt,ReedHere&&panel==null&&ReedQuiet);
        if(pair&&!reedDrum.Pair)Notify("The circle broke · Begin again at the amber pair");
        reedDisplay!.Visible=body.Position.DistanceSquaredTo(ReedCenter)<38*38;
        if(!reedDisplay.Visible)return;
        bool sensing=ReedHere&&ReedQuiet&&panel==null&&Input.IsKeyPressed(Key.Q);
        reedReach.Visible=sensing;
        if(sensing)reedReach.Position=body.Position-ReedCenter+Vector3.Up*.065f;
        int hits=sensing?ReedFootprint():0;
        for(int i=0;i<reedLabels.Count;i++)
        {
            string label=(i==2?"White":"Amber")+(!sensing?"":(hits&(1<<i))!=0?"  ·  IN":"  ·  OUT");
            if(reedLabels[i].Text!=label)reedLabels[i].Text=label;
        }
    }
}
