using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class CoreArtDiscoveryCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/core-art-discovery-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated core-art-discovery-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckCoreArtDiscovery();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckCoreArtDiscovery()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});await Frames();
        }
        T Find<T>(string name) where T:Node=>panel!.FindChild(name,true,false) as T??throw new InvalidOperationException("Missing actual "+name);
        async Task Layout(int width,int height,int id,string key)
        {
            panel!.Size=new(width,height);await Frames(6);
            var sheet=Find<Control>("SkillHotbarSheet");var title=Find<Label>("SelectedSkillTitle");
            var hint=Find<Label>("SelectedSkillHint");var message=Find<Label>("SelectedSkillMessage");
            string text=message.Text;
            float scale=Mathf.Min(width/1160f,height/710f);
            Need(title.Text==j.Skill(id)&&hint.Text.StartsWith("NEW CORE ART")&&text.StartsWith("NEW CORE ART")&&
                (key=="Unbound"?text.Contains("Unbound"):text.Contains("Equipped on "+key)),"Actual new core skill, key and use guidance");
            Need(Mathf.IsEqualApprox(sheet.Scale.X,scale)&&sheet.Position.X>=0&&sheet.Position.Y>=0&&
                sheet.Position.X+sheet.Size.X*scale<=width+.5f&&sheet.Position.Y+sheet.Size.Y*scale<=height+.5f,
                "Native 720p/narrow skill sheet fit");
            Need(message.GetThemeFont("font").GetStringSize(text,fontSize:message.GetThemeFontSize("font_size")).X<=message.Size.X&&
                message.GetThemeFontSize("font_size")*scale>=11&&hint.Position.Y+hint.Size.Y<Find<Button>("SkillContextAction").Position.Y,
                "Actual new core review caption fits without overlap");
            GD.Print($"CORE DISCOVERY layout {width}x{height} route={j.Route} art={id} key={key} scale={scale:F3}");
        }
        void HideAll()
        {
            foreach(var f in foes){f.Recover();ClearWarning(f);f.Hp=0;f.A.Root.Hide();}
        }
        async Task GroundAt()
        {
            Close();ResetFlow();ResetReiatsu();time+=5;guard=false;ward=recovery=dodge=dash=0;
            var p=new Vector3(0,0,-10);world.Stream(p,Vector3.Zero);
            body.Position=p+Vector3.Up*.22f;body.ResetPhysicsInterpolation();
            for(int i=0;i<12;i++){await Frames(1);body.Velocity=Vector3.Down*4;body.MoveAndSlide();}
            body.Velocity=Vector3.Zero;life=MaxLife;energy=100;Array.Clear(cooldown);
            HideAll();Need(body.IsOnFloor()&&!InFlight&&!Flying,"Actual grounded early character");
            UpdateHud();
        }
        Foe Living(int id,int hp=1)
        {
            var p=body.Position;var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}
                .First(v=>ClearTownPath(p,p+v*2.2f));
            var f=foes.Single(x=>x.WorldId==id);f.Recover();ClearWarning(f);f.Max=f.Hp=hp;
            f.A.Pos=p+axis*2.2f;f.A.Root.Show();f.A.Tag.Show();f.Delay=100;f.CastUntil=0;
            yaw=Facing(axis);Need(!Friendly(f)&&Engaged(f),"Actual hostile ordinary patrol in range");return f;
        }
        async Task<string> Enter(int route,int level,bool full=false)
        {
            string file=ProjectSettings.GlobalizePath("user://core-art-source-"+route+"-"+level+".json");
            string fields=full?",\"Cleared\":2,\"RoostFlags\":63,\"Hotbar\":[1,2,3,5,6,7,8,9,10,11]":"";
            File.WriteAllText(file,$"{{\"Route\":{route},\"Awakened\":true,\"Level\":{level},\"Xp\":{60+(level-1)*20-1},\"Training\":3,\"OriginStep\":3,\"Pages\":1,\"Realm\":0{fields}}}");
            var next=Journey.Load(file);Need(next.Route==route&&next.Level==level&&next.Awakened,"Actual valid near-threshold save");
            var look=Wardrobe.Starter(route);look.Name="Core "+route+" L"+level;
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated core character");
            EnterJourney(slot,next,look);await Frames();await GroundAt();
            Need(newCoreArts.Next(j)==0&&hud.NewCoreArtLabel=="","No false new core on existing loaded threshold character");
            return slot;
        }
        async Task Earn(int id)
        {
            Need(!j.LearnedSkill(id),"Actual core art not previously learned");
            var f=Living(1);await Press(Key.Tab);Need(focus==f,"Actual Tab locks onto ordinary foe");
            Need(int.TryParse(j.KeyForArt(1),out int key)&&key>0,"Actual core1 bound");
            await Press((Key)((int)Key.Key0+key));UpdateHud();
            Need(f.Hp<=0&&j.LearnedSkill(id)&&newCoreArts.Next(j)==id&&hud.NewCoreArtLabel.Length>0&&panel==null,
                "Actual accepted live hunt award unlocks core without modal or fake count");
            // The normal F1 hotbar is still accessible while the recent cast
            // is recovering. Merely opening a busy default view doesn't
            // consume the later contextual core review.
            Need(SkillEditLocked(),"Actual fresh cast still in recovery");
            await Press(Key.F1);Need(panel is SkillBook&&newCoreArts.Next(j)==id,"Actual busy F1 leaves new core pending");
            await Press(Key.F1);Need(panel==null,"Actual F1 closes busy view");
            float dt=4;
            time+=dt;recovery=Mathf.Max(0,recovery-dt);dodge=Mathf.Max(0,dodge-dt);
            for(int i=0;i<cooldown.Length;i++)cooldown[i]=Mathf.Max(0,cooldown[i]-dt);
            Need(!SkillEditLocked(),"Actual cast recovery elapsed before review");UpdateHud();
        }
        async Task Review(int id,string key,string slot,bool bind=false)
        {
            int remaining=newTechniques.Count;var before=j.EquippedSkills();byte[] archive=File.ReadAllBytes(slot);
            Need(hud.NewCoreArtLabel=="New core · "+key,"Actual persisted-in-session badge shows exact existing bind or Unbound");
            await Press(Key.F1);UpdateHud();
            Need(panel is SkillBook&&newCoreArts.Next(j)==0&&hud.NewCoreArtLabel==""&&newTechniques.Count==remaining,
                "Actual F1 focuses exactly one core before optional race previews, leaves their order/count unaffected");
            await Layout(1280,720,id,key);await Layout(820,620,id,key);
            Need(before.SequenceEqual(j.EquippedSkills())&&archive.SequenceEqual(File.ReadAllBytes(slot)),"Actual review never saves or changes existing loadout");
            if(bind)
            {
                await Press(Key.Key5);Need(j.KeyForArt(id)=="5"&&!before.SequenceEqual(j.EquippedSkills())&&
                    !archive.SequenceEqual(File.ReadAllBytes(slot)),"Actual explicit 5 binding, no automatic replacement");
            }
            await Press(Key.F1);Need(panel==null,"Actual F1 closes reviewed core");
            RefreshSkills();UpdateHud();Need(hud.NewCoreArtLabel=="","No repeated reviewed announcement");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            for(int route=1;route<=5;route++)
            {
                string slot=await Enter(route,3);await Earn(3);Need(j.Level==4,"Actual level4 first defensive art");
                await Review(3,"3",slot);
                var f=Living(2,10000);energy=100;int uses=j.ArtUses(3);life=MaxLife-15;
                await Press(Key.Key3);
                Need(Mathf.IsEqualApprox(ward,Journey.CoreWardDuration(Form))&&Mathf.IsEqualApprox(cooldown[2],12)&&
                    Mathf.IsEqualApprox(energy,70)&&j.ArtUses(3)==uses+1&&f.Hp>0,
                    "Actual newly learned defensive core key casts and credits live mastery, route "+route);
                GD.Print($"CORE DISCOVERY route={route} learned={j.Skill(3)} actual ward={ward}s SP={energy} cooldown={cooldown[2]}s");
                var saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
                Need(saved.Level==4&&saved.LearnedSkill(3)&&saved.KeyForArt(3)=="3","Actual original unlock/archive");
                // Reloading the saved advanced journey is a quiet baseline.
                if(route==1)
                {
                    EnterJourney(slot,saved,wardrobe);await Frames();await GroundAt();
                    Need(hud.NewCoreArtLabel==""&&newCoreArts.Next(j)==0,"Actual loaded previously learned core not advertised");
                }
            }
            string full=await Enter(5,5,true);var occupied=j.EquippedSkills();Need(!occupied.Contains(0),"Actual existing full bar");
            await Earn(4);Need(j.Level==6&&!j.EquippedSkills().Contains(4)&&occupied.SequenceEqual(j.EquippedSkills()),"Actual level6 full bar preserves existing slots, new core unbound");
            await Review(4,"Unbound",full,true);
            var enemy=Living(2,10000);await Press(Key.Tab);Need(focus==enemy,"Actual Tab focuses target for learned Cero");
            energy=100;int hp=enemy.Hp,casts=j.ArtUses(4);
            await Press(Key.Key5);
            Need(enemy.Hp<hp&&j.ArtUses(4)==casts+1&&Mathf.IsEqualApprox(cooldown[3],16)&&Mathf.IsEqualApprox(energy,60),
                "Actual learned Cero key5 explicit reassignment deals real damage and spends correct SP/cooldown");
            var final=ExistingCharacters().Single(s=>s.Path==full).Journey;
            Need(final.Level==6&&final.KeyForArt(4)=="5"&&final.LearnedSkill(4),"Actual learned and explicitly bound core archive");
            GD.Print($"CORE DISCOVERY PASS all 5 live level4 wards, level6 full-bar unbound, explicit key5 Cero {hp}->{enemy.Hp}, two native layouts, quiet reload, optional preview unchanged");
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"Actual isolated audio owner retired");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}
