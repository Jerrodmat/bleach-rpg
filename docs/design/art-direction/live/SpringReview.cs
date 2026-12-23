using Godot;

namespace Adventure;
public partial class SpringReview:Expedition
{
    public override void _Ready()
    {
        if (ProjectSettings.GetSetting("application/config/name").AsString() != "Spring Visual Review")
        {
            GD.PushError("Run this test in a separate copy named Spring Visual Review.");
            GetTree().Quit(1);
            return;
        }
        Review();
    }
}

public partial class Expedition
{
    protected async void Review()
    {
        int result = 0;
        SetProcessUnhandledInput(false);
        try
        {
            j=Journey.Begin(1);
            hud.Visible=false;
            AddChild(audio); AddChild(body); AddChild(camera); AddChild(hud); AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            wardrobe=Wardrobe.Starter(1);
            wardrobe.Forms[1]=wardrobe.Forms[1] with{Hair=0};
            characterPath=characters.Create(j,wardrobe) ?? throw new Exception("Could not create review profile");
            Build();
            // These wall-clock samples are a local check on the opening frame.
            var timings=new List<double>();
            for(int k=0;k<182;k++){
                ulong before=Time.GetTicksUsec();
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                if(k>=62) timings.Add((Time.GetTicksUsec()-before)*.001);
            }
            timings.Sort();
            GD.Print($"120 frames, ms median {timings[60]:F2}, p95 {timings[114]:F2} average {timings.Average():F2}, {GetViewport().GetVisibleRect().Size}");
            await Shot("start",6);
            hud.Hide();
            beacon.Hide();
            openingCast[0].Tag.Hide();
            await Shot("yard");
            SetPhysicsProcess(false);
            async Task View(string name,Vector3 eye,Vector3 look)
            {
                camera.Position=eye;
                camera.LookAt(look);
                camera.ResetPhysicsInterpolation();
                await Shot(name);
            }
            await View("portrait",new(-.62f,1.48f,6.7f),new(0,1.43f,8));
            await View("back",new(1,2,-12),new(0,1.49f,6));
            await View("roof",new(21,14,-9),new(0,3,-25));
            await View("eave",new(-13,1.8f,-10),new(-27,5,-22));
            await View("gate",new(6,2,-16),new(1,6,-31));
            void Travel(Vector3 goal) {
                for(int k=0;k<20;k++)world.Stream(goal,Vector3.Zero);
            }
            Travel(new(0,0,-207));
            await View("village",new(-1,4.2f,-203),new(0,3,-220));
            await View("lantern",new(8,2.2f,-223),new(-7,3,-232));
            Travel(new(-95,0,35));
            await View("garden",new(-97,3,46),new(-95,2,25));
            await View("spring",new(-101,1.6f,41),new(-93,2,30));
            Travel(new(95,0,34));
            await View("dojo",new(90,2,43),new(95,4,17));
            Travel(Vector3.Zero);
            await View("high",new(14,36,24),new(0,0,0));
            hud.Show();
            SetPhysicsProcess(true);
            if(!j.AcceptOpening()) throw new Exception("Opening unavailable");
            ShowOpeningStep();
            body.Position=new Vector3(.81f,0,.8f);
            body.ResetPhysicsInterpolation();
            await Shot("spar",28);
            Attack(1);
            await Shot("slash",6);
            hud.Hide();
            await Shot("swing",3);
            SetPhysicsProcess(false);
            // Exercise a persistent party rig through three world rebuilds.
            var partner=new Actor(this,1,"Tester",look:CurrentLook);
            partner.Pos=new(-2,0,7);
            companions[99]=new PartyMember{Model=partner};
            int shadowCount=-1;
            void VerifyField(bool inSociety)
            {
                int correct=0,casts=0;
                foreach(var node in partner.Root.FindChildren("*","MeshInstance3D",true,false))
                {
                    if(node is not MeshInstance3D m || m.MaterialOverride is not ShaderMaterial sm)continue;
                    if(m.CastShadow!=GeometryInstance3D.ShadowCastingSetting.Off)casts++;
                    var path=sm.Shader?.ResourcePath;
                    if(path!="res://shaders/portrait_society.gdshader"&&path!="res://shaders/portrait.gdshader")continue;
                    if(path.EndsWith("_society.gdshader")!=inSociety)throw new Exception($"Party material {path} in realm {j.Realm}");
                    correct++;
                }
                GD.Print($"Realm {j.Realm} | {correct} correct party meshes | {casts} casters");
                if(correct==0)throw new Exception("No party mesh");
                if(shadowCount<0)shadowCount=casts;
                else if(inSociety?casts!=shadowCount:casts<=shadowCount)throw new Exception("Party detail casting");
            }
            VerifyField(true);
            foreach(var route in new[]{2,3,1})
            {
                j=Journey.Begin(route);
                wardrobe=Wardrobe.Starter(route);
                characterPath=null;
                Build();
                VerifyField(route==1);
                if(route==1){companions.Clear();partner.Root.QueueFree();}
                SetPhysicsProcess(true);
                await Shot("route"+route,32);
                SetPhysicsProcess(false);
            }
        }
        catch(Exception e){ GD.PushError(e.ToString()); result=1; }
        SetPhysicsProcess(false);
        // Let the dummy audio driver release any sounds playing on the last frame.
        foreach (var voice in FindChildren("*", "AudioStreamPlayer", true, false).OfType<AudioStreamPlayer>())
            voice.Stop();
        foreach (var voice in FindChildren("*", "AudioStreamPlayer3D", true, false).OfType<AudioStreamPlayer3D>())
            voice.Stop();
        for (int i=0; i<30; i++) await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        GetTree().Quit(result);
    }
    async Task Shot(string name,int frames=6)
    {
        for(int i=0;i<frames;i++) await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        using var img=GetViewport().GetTexture().GetImage();
        if (img.SavePng("res://../"+name+".png")!=Error.Ok) throw new Exception("Could not save "+name);
        GD.Print($"Shot {name} | draws {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} | triangles {Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame)}");
    }
}
