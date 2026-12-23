// Test-only fixture in isolated game assembly; never reads or writes saves.
using Godot;
using System.IO;
namespace Adventure;

public partial class AQSecondaryCheck : Node3D
{
    public override async void _Ready()
    {
        try
        {
            var actors=new Node3D{Name="AQSecondaryEffectsOnly"};AddChild(actors);
            var camera=new Camera3D{Position=new(5.7f,3.5f,5.3f),Fov=47};
            AddChild(camera);camera.LookAt(new(0,.9f,-1.9f));
            AddChild(new MeshInstance3D{Mesh=new BoxMesh{Size=new(32,.08f,32)},Position=new(0,-.04f,0),
                MaterialOverride=new StandardMaterial3D{AlbedoColor=new("283236"),Roughness=1}});
            AddChild(new DirectionalLight3D{RotationDegrees=new(-45,-30,0),LightEnergy=1.2f});
            var caster=new MeshInstance3D{Mesh=new CapsuleMesh{Radius=.28f,Height=1.76f},Position=Vector3.Up*.88f,
                MaterialOverride=new StandardMaterial3D{AlbedoColor=new("304c59")}};
            AddChild(caster);
            var dummy=new MeshInstance3D{Mesh=new CapsuleMesh{Radius=.28f,Height=1.76f},
                MaterialOverride=new StandardMaterial3D{AlbedoColor=new("776e65")}};
            AddChild(dummy);
            bool render=DisplayServer.GetName()!="headless";
            string output=ProjectSettings.GlobalizePath("res://.godot/aq-secondary-check");
            if(render)Directory.CreateDirectory(output);
            async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
            var profiles=new Dictionary<int,string>();
            async Task Verify(int form,string key,int id,Vector3 from,Vector3 to,float radius,Vector3 forward)
            {
                AQSecondarySignatures.Draw(actors,form,key,from,to,forward,camera.GlobalTransform.Basis.Z,radius,id,id==12);
                if(actors.GetChildCount()!=1||actors.GetChild(0) is not MeshInstance3D cue||cue.Mesh==null)
                    throw new InvalidOperationException($"Expected exactly one mesh: {key}/{id}");
                var faces=cue.Mesh.GetFaces();
                if(faces.Length<9||faces.Length>3000)
                    throw new InvalidOperationException($"Vertex budget: {key}/{id} = {faces.Length}");
                foreach(var v in faces)
                    if(!float.IsFinite(v.X)||!float.IsFinite(v.Y)||!float.IsFinite(v.Z)||v.Length()>26)
                        throw new InvalidOperationException($"Invalid vertex: {key}/{id} {v}");
                var profile=new HashCode();
                profile.Add(faces.Length);
                foreach(var v in faces)profile.Add(v.Snapped(Vector3.One*.002f));
                if(!profiles.TryAdd(profile.ToHashCode(),$"{key}/{id}"))
                    throw new InvalidOperationException($"Duplicate geometry: {key}/{id} matches {profiles[profile.ToHashCode()]}");
                if(cue.MaterialOverride is not ShaderMaterial material)
                    throw new InvalidOperationException("No timed shader");
                await Frames(9);
                if(material.GetShaderParameter("phase").AsSingle()<=0)
                    throw new InvalidOperationException("No phase animation");
                if(render)
                {
                    await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    using var image=GetViewport().GetTexture().GetImage();
                    image.SavePng(Path.Combine(output,key.Replace(' ','_')+"_"+id+".png"));
                }
                await Frames(62);
                if(actors.GetChildCount()!=0)
                    throw new InvalidOperationException("Transient leaked "+key+"/"+id);
            }
            int casts=0;
            foreach(int form in new[]{5,2})
            {
                var keys=form==5?AQSecondarySignatures.ArrancarKeys:AQSecondarySignatures.QuincyKeys;
                int expected=form==5?34:29;
                if(keys.Length!=expected||keys.Distinct().Count()!=expected)
                    throw new InvalidOperationException("Invalid expanded key count");
                int all=form==5?47:40;
                var catalog=SchoolCatalog.Routes[form];
                if(catalog.Length!=all)throw new InvalidOperationException("Catalog count changed");
                foreach(var school in catalog)
                {
                    bool early=form==5?Expedition.HasArrancarSignature(school.Name):QuincySignatureEffects.Has(school.Name);
                    bool expanded=AQSecondarySignatures.Has(form,school.Name);
                    if(early==expanded || expanded!=keys.Contains(school.Name))
                        throw new InvalidOperationException($"Missing or duplicate presentation owner {form}/{school.Name}");
                }
                GD.Print($"AQ ROSTER COVERAGE {form}: {all}/{all} exactly one presentation owner");
                foreach(string key in keys)
                {
                    var school=SchoolCatalog.Routes[form].Single(s=>s.Name==key);
                    if(!AQSecondarySignatures.Has(form,key)||AQSecondarySignatures.Has(form==5?2:5,key))
                        throw new InvalidOperationException("Wrong route "+key);
                    foreach(int id in new[]{0,11,12})
                    {
                        var art=id==11?school.Starter:school.Finale;
                        float radius=id!=0&&school.Play.AreaFor(id)==Area.Sweep?art.Range:0;
                        var to=id==0?Vector3.Zero:new Vector3(0,0,-Mathf.Min(4,art.Range*.85f));
                        dummy.Position=to+Vector3.Up*.88f;dummy.Visible=id!=0;
                        await Verify(form,key,id,Vector3.Zero,to,radius,Vector3.Forward);
                        casts++;
                    }
                    GD.Print("AQ SECONDARY PASS "+key);
                }
            }
            int ordinary=profiles.Count;
            profiles.Clear();
            // Real vertical aim and degenerate no-target cast must remain finite
            // and clean. Profiles are checked against each other in this pass.
            await Verify(2,"Bent Arrow",12,new(1,3,2),new(1,7,2),0,Vector3.Forward);
            await Verify(5,"Eight Ribbons",11,Vector3.Zero,Vector3.Zero,0,Vector3.Zero);
            await Verify(5,"Rain Shark",12,new(1,7,2),new(1,3,2),0,Vector3.Forward);
            await Verify(2,"Nerve Tree",11,Vector3.Zero,Vector3.Zero,0,Vector3.Zero);
            await Verify(5,"River Coil",12,new(1,3,2),new(1,8,2),0,Vector3.Forward);
            await Verify(2,"Absent Star",11,Vector3.Zero,Vector3.Zero,0,Vector3.Zero);
            await Verify(2,"Sky Runner",12,new(1,6,2),new(1,10,2),0,Vector3.Forward);
            await Verify(5,"Pulse Hunter",11,Vector3.Zero,Vector3.Zero,0,Vector3.Zero);
            await Verify(5,"Cricket Wings",12,new(1,3,2),new(1,8,2),0,Vector3.Forward);
            await Verify(2,"Clockwork Eye",11,Vector3.Zero,Vector3.Zero,0,Vector3.Zero);
            AQSecondarySignatures.Draw(actors,5,"Stolen Face",Vector3.Zero,Vector3.Zero,Vector3.Zero,Vector3.Back,0,11,false);
            AQSecondarySignatures.Draw(actors,2,"Beast Tusks",Vector3.Zero,Vector3.Zero,Vector3.Zero,Vector3.Back,0,12,false);
            AQSecondarySignatures.Draw(actors,5,"Heavy Arms",Vector3.Zero,Vector3.Zero,Vector3.Zero,Vector3.Back,0,11,false);
            AQSecondarySignatures.Draw(actors,2,"Steel Skin",Vector3.Zero,Vector3.Zero,Vector3.Zero,Vector3.Back,0,12,false);
            AQSecondarySignatures.Draw(actors,5,"Puppet Frame",Vector3.Zero,Vector3.Zero,Vector3.Zero,Vector3.Back,0,11,false);
            AQSecondarySignatures.Draw(actors,2,"Tusk Wall",Vector3.Zero,Vector3.Zero,Vector3.Zero,Vector3.Back,0,12,false);
            AQSecondarySignatures.Draw(actors,5,"Nerve Tree",Vector3.Zero,Vector3.Zero,Vector3.Zero,Vector3.Back,0,11,false);
            AQSecondarySignatures.Draw(actors,2,"Exile Box",Vector3.Zero,Vector3.Zero,Vector3.Zero,Vector3.Back,0,12,false);
            AQSecondarySignatures.Draw(actors,5,"Dread Briar",Vector3.Zero,Vector3.Zero,Vector3.Zero,Vector3.Back,0,11,false);
            AQSecondarySignatures.Draw(actors,5,"Unknown",Vector3.Zero,Vector3.Zero,Vector3.Zero,Vector3.Back,0,12,false);
            AQSecondarySignatures.Draw(actors,2,"Closed Cell",Vector3.Zero,Vector3.Zero,Vector3.Zero,Vector3.Back,0,4,false);
            if(actors.GetChildCount()!=0)throw new InvalidOperationException("Invalid key/cast emitted geometry");
            GD.Print($"AQ SECONDARY COMPLETE {casts} cues / {ordinary} geometry profiles; aerial, no-target and invalid casts clean");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
