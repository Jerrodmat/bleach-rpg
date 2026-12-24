using Godot;
using System.IO;
using System.Text.Json;

namespace Adventure;

public partial class QuietImprintCheck:Expedition
{
    public override void _Ready()
    {
        string root=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/quiet-imprint-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://"))
            .StartsWith(root+Path.DirectorySeparatorChar,StringComparison.Ordinal))
        {GD.PrintErr("Isolated quiet-imprint-test profile required.");SetPhysicsProcess(false);GetTree().Quit(1);return;}
        base._Ready();Callable.From(()=>{_=CheckQuietImprint();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckQuietImprint()
    {
        var args=OS.GetCmdlineUserArgs();
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        async Task Wait(int n=3){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> done,int limit,string why)
        {
            for(int i=0;i<limit&&!done();i++)await Wait(1);
            Need(done(),why+" at "+body.Position+" HP "+life+" charge "+release.Charge);
        }
        static void Move(bool pressed)=>Input.ParseInputEvent(new InputEventKey{Keycode=Key.W,PhysicalKeycode=Key.W,Pressed=pressed});
        void Tap(Key key)
        {
            foreach(bool press in new[]{true,false})
            {
                using var e=new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=press};_UnhandledInput(e);
            }
        }
        Button[] Rows(string label)=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.Disabled&&b.Text.StartsWith(label,StringComparison.Ordinal)).ToArray();
        async Task Click(string label)
        {
            Need(Rows(label).Length==1,label);
            Rows(label)[0].EmitSignal(Godot.Button.SignalName.Pressed);await Wait();
        }
        async Task Walk(Vector3 p)
        {
            yaw=Facing(Flat(p-body.Position));Move(true);
            for(int i=0;i<530&&Flat(p-body.Position).Length()>.44f;i++)
            {
                yaw=Facing(Flat(p-body.Position));await Wait(1);
            }
            Move(false);await Wait(8);
            Need(!InFlight&&body.Position.DistanceTo(p)<.8f,"walk "+p+" at "+body.Position);
        }
        async Task Talk()
        {
            Need(Near(courierPos)&&Prompt()=="E Speak with Ren","Ren priority");
            Tap(Key.E);await Wait();Need(panel!=null,"courier panel");
        }
        bool off=!args.Contains("quiet-imprint"),high=args.Contains("--ink-grand"),
            old=args.Contains("--ink-old"),late=args.Contains("--ink-late"),
            direct=args.Contains("--ink-direct"),reload=args.Contains("--ink-reload"),
            bare=args.Contains("--ink-bare");
        bool chosen=!off&&!direct&&!bare,proof=chosen&&!old&&!late;
        bool At(QuietImprint.Leg leg)=>quietInk?.Stage==leg;
        try
        {
            string path=ProjectSettings.GlobalizePath("user://ink.json");
            File.WriteAllText(path,JsonSerializer.Serialize(new{
                Route=2,Training=3,Awakened=true,Level=6,OriginStep=3,Realm=1,Pages=3,Cleared=1,
                ChosePower=false,ChosePatrol=false,Errands=new[]{3,0,0},Examined=new[]{true,false,false},Progress=new[]{0,0,0},
                SelectedTechnique=bare?"Reishi Glide":"Cloud Pad",Coins=120,Uses=new[]{1,1,1,4},
                MovementXp=high?450:0,Movement=new MovementBuild(0,0,high?3:0,0),
                Hotbar=new[]{1,2,3,4,14,11,12,13,0,0}
            }));
            var state=Journey.Load(path);var look=Wardrobe.Starter(2);look.Name="Rill";
            var slot=characters.Create(state,look)??throw new InvalidOperationException("QA slot");
            async Task Reload()
            {
                var saved=characters.List(()=>Wardrobe.Starter(2)).Single(x=>x.Path==slot);
                EnterJourney(slot,saved.Journey,saved.Wardrobe);await Wait(15);
                Need(quietInk==null,"no persisted witness");
            }
            EnterJourney(slot,state,look);await Wait(15);
            Need(j.StoryChapter==3&&j.Cleared==1&&j.Realm==1&&j.Examined[0]&&j.NeedsClue&&
                j.Errands[1]==0&&!j.HasTalent(Talent.Seal)&&hud.SkillIds[4]==14,"history");
            Need(Mathf.Abs(j.Mobility.StepRange-(high?50:7.2f))<.01f,"travel range "+j.Mobility.StepRange);
            await Walk(courierPos);await Talk();await Click("Accept request");
            Need(j.Errands[1]==1&&memory.Visible&&j.QuietPad==!bare,"accepted");
            async Task Choose()
            {
                await Click("Quiet Imprint · Read");await Click("Trace the watch book");
                Need(At(QuietImprint.Leg.Start)&&trackedMapGoal==InkStart&&storyMarker!.Visible,"first gold mark");
            }
            await Talk();
            Need(Rows("Quiet Imprint · Read").Length==(!off&&!bare?1:0),"offer");
            if(chosen)await Choose();else await Click("Leave");
            if(reload)
            {
                await Reload();Need(j.Errands[1]==1&&memory.Visible,"recoverable");
                await Walk(courierPos);await Talk();await Choose();
            }
            await Walk(InkStart);
            if(chosen)Need(At(QuietImprint.Leg.Start),"unhidden negative");
            Tap(Key.R);await Wait();
            Need(reiatsu.Hidden>0,"paid suppression");
            if(chosen)Need(trackedMapGoal==InkPass,"follow the patrol line");
            await Walk(InkPass);
            Need(reiatsu.Hidden>0&&!Engaged(foes.Single(x=>x.WorldId==4)),"hidden by flanker");
            if(chosen)Need(trackedMapGoal==InkLaunch,"launch point");
            await Walk(InkLaunch);
            if(chosen)
            {
                Need(At(QuietImprint.Leg.Launch)&&InkNear(InkLaunch),"under pressure");
                yaw=Facing(Flat(old?body.Position-memoryPos:memoryPos-body.Position));
                float sp=energy;var from=body.Position;
                Tap(Key.Key5);
                Need(extraCooldowns[14]==9&&Mathf.Abs(sp-energy-16)<.01f&&ward>=1.7f,"paid Cloud Pad");
                Need(At(QuietImprint.Leg.Wet)==!old,"bearing");
                if(old)
                {
                    await Wait(24);Need(ward>0&&extraCooldowns[14]>0&&InkNear(InkLaunch),"previous ward");
                    yaw=Facing(Flat(memoryPos-body.Position));Tap(Key.Shift);
                    Need(dodge>0&&!At(QuietImprint.Leg.Wet),"ordinary paid step with old ward");
                    await Wait(18);
                }
                else if(late)
                {
                    await Wait(112);
                    Need(At(QuietImprint.Leg.Launch)&&!Near(memoryPos),"retry after expiry");
                }
                else
                {
                    Move(true);await Wait(12);Move(false);
                    float displacement=body.Position.DistanceTo(from);
                    Need(displacement is >.35f and <1.65f,"recovery-limited pad "+displacement);
                    await Walk(memoryPos);Need(At(QuietImprint.Leg.Read)&&ward>0,"read before expiry");
                    await Wait(110);Need(ward<=0&&At(QuietImprint.Leg.Read),"unhurried E");
                }
            }
            if(!proof)await Walk(memoryPos);
            Need(memory.Visible&&Near(memoryPos)&&Prompt()=="E Recover the temple seal","stock pickup");
            Tap(Key.E);await Wait();
            Need(j.Errands[1]==2&&!memory.Visible&&InkDelivered==proof&&!j.HasTalent(Talent.Seal)&&
                j.Coins==120&&j.Xp==0,"no grant on pickup");
            if(reload)
            {
                await Reload();Need(!InkDelivered&&j.Errands[1]==2&&!memory.Visible,"only parcel survives");
            }
            else
            {
                await Until(()=>reiatsu.Hidden<=0&&reiatsu.Recovery<=0,930,"suppression recovery");
                Tap(Key.R);await Wait();Need(reiatsu.Hidden>0,"return under R");
                await Walk(InkLaunch);await Walk(InkPass);await Walk(InkStart);
            }
            await Walk(courierPos);await Talk();
            Need(Rows("Show Ren the lifted writing").Length==(proof&&!reload?1:0),"delivery branch");
            Need(Rows("Return the temple seal").Length==1,"normal return still available");
            if(proof&&!reload)
            {
                await Click("Show Ren the lifted writing");await Click("Leave him the copy");
            }
            else await Click("Return the temple seal");
            bool Paid()=>j.Errands[1]==3&&j.Xp==50&&j.Coins==145&&j.HasTalent(Talent.Seal)&&
                j.ActiveTalent==Talent.None&&quietInk==null;
            Need(Paid(),"standard one-time reward");
            await Reload();Need(Paid(),"archive");
            await Walk(courierPos);await Talk();
            Need(Rows("Return the temple seal").Length==0&&Rows("Show Ren").Length==0&&
                Rows("View Temple seal").Length==1&&Paid(),"no replay");
            GD.Print(off?"INK OFF PASS":high?"INK GRAND PASS":old?"INK OLD PASS":late?"INK LATE PASS":
                direct?"INK DIRECT PASS":reload?"INK RELOAD PASS":bare?"INK BARE PASS":"INK LETTER PASS");
            GetTree().Quit();
        }
        catch(Exception e){Move(false);GD.PrintErr("INK FAIL "+e);GetTree().Quit(1);}
    }
}
