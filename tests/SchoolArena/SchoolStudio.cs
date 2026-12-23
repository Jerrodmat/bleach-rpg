// Test-only scene. See tests/SchoolArena/README.md.
using Godot;
using System.IO;
namespace Adventure;

public partial class SchoolStudio : Expedition
{
    public override void _Ready()=>StudioCheck();
    public override void _PhysicsProcess(double dt){}
    public override void _UnhandledInput(InputEvent e){}
}
internal sealed partial class ReleaseRegalia
{
    // Compare triangles in local space, ignoring tints, names, materials and poses.
    internal (int,int) Geometry()
    {
        int Shape(Node3D container)
        {
            var key=new HashCode();
            int count=0;
            foreach(var n in container.GetChildren())
            {
                if(n==field || n.IsQueuedForDeletion() || n is not MeshInstance3D part)continue;
                foreach(Vector3 v in part.Mesh.GetFaces())
                {
                    key.Add(v.Snapped(Vector3.One*.002f));count++;
                }
            }
            if(count==0)throw new Exception("Empty "+container.Name+" "+Visual.Equipped!.Name);
            return key.ToHashCode();
        }
        return (Shape(root),Shape(weapon));
    }
}

public partial class Expedition
{
    protected async void StudioCheck()
    {
        try
        {
            var folder=ProjectSettings.GlobalizePath("res://.godot/school-studio/");
            Directory.CreateDirectory(folder);
            bool render=DisplayServer.GetName()!="headless";
            bool hero=OS.GetCmdlineUserArgs().Contains("dragon");
            bool early=OS.GetCmdlineUserArgs().Contains("early");
            bool library=OS.GetCmdlineUserArgs().Contains("library");
            bool variants=OS.GetCmdlineUserArgs().Contains("variants");
            AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            hud.Hide();hud.Cooldowns=cooldown;
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            if(render){world=new WorldArt();AddChild(world);world.Build(2);}
            worldActors=new();AddChild(worldActors);
            async Task Draw(string? name=null)
            {
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(!render)return;
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                if(name==null)return;
                using var img=GetViewport().GetTexture().GetImage();
                if(hero)img.SavePng(folder+name+".png");
                else img.SaveWebp(folder+name+".webp",true,.91f);
            }
            int number=0;
            Dictionary<int,string> shapes=[],weapons=[];
            for(int race=1;race<=5;race++)
            {
                string file=folder+"preview.json";
                File.WriteAllText(file,$$"""
                  {"Route":{{race}},"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,"Remembered":{{(early?0:7)}}}
                  """);
                j=Journey.Load(file);
                wardrobe.Forms[race]=Look.Portrait(race,false).Style;
                release=new();
                Refit();
                body.Position=new(0,0,8);
                body.ResetPhysicsInterpolation();
                if(library){
                    if(race!=1)continue;
                    j.Study(22);
                    OpenSkills();
                    var book=(SkillBook)panel!;
                    book.Handle(Key.Tab);
                    for(int wait=0;wait<5;wait++)await Draw();
                    await Draw("picker");
                    break;
                }
                for(int n=0;n<j.Schools.Length;n++,number++)
                {
                    if(hero && number!=22)continue;
                    if(variants && number!=179 && number!=202)continue;
                    release=new();
                    if(!j.Study(n))throw new Exception("Equip failed");
                    camera.Fov=38;
                    void Frame(float angle,float dist)
                    {
                        camera.Position=body.Position+new Vector3(0,1.62f,-dist).Rotated(Vector3.Up,angle);
                        camera.LookAt(body.Position+Vector3.Up*1.33f);
                    }
                    Frame(.29f,6.4f);
                    if(hero)
                    {
                        release.Land(true,false,false,false);
                        for(int i=0;i<408;i++){
                            float a=i<144?.52f*Mathf.Sin(i*.053f):Mathf.SmoothStep(144,352,i)*Mathf.Tau+.50f;
                            Frame(a,6.66f-.69f*Mathf.Cos(i*.035f));
                            if(i==10)ActivateRelease();
                            time+=1/30f;
                            TickRelease(1/30f);
                            player.Pose(time,1/30f,false);
                            await Draw($"dragon{i:D3}");
                        }
                        continue;
                    }
                    player.WearRelease(CurrentVisual,early?0:9);
                    spirit.InRelease(true);
                    for(int i=0;i<36;i++){
                        player.AdvanceRelease(1/30f);
                        player.Pose(10+i/30f,1/30f,false);
                    }
                    var (shape,weapon)=player.RegaliaFx!.Geometry();
                    void Audit(Dictionary<int,string> seen,int code,string kind){
                        if(!seen.TryAdd(code,j.ActiveSchool!.Name))throw new Exception($"Duplicate {kind} {seen[code]} and {j.ActiveSchool.Name}");
                    }
                    Audit(shapes,shape,"body");Audit(weapons,weapon,"weapon");
                    await Draw();
                    if(render)await Draw((early?"early":"school")+$"{number:D3}");
                    player.ClearRelease();
                }
                GD.Print($"RACE {race} {shapes.Count} shapes {weapons.Count} weapons");
            }
            for(int f=0;f<4;f++)await Draw();
            GD.Print("STUDIO COMPLETE");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
        finally{audio.Free();}
    }
}
