// Test-only scene. Copy this file and fullbring_signature_check.tscn to game/scripts/adventure/
// and game/scenes/main/ in a disposable repository checkout; never touches character saves.
using Godot;
using System.IO;
namespace Adventure;
public partial class FullbringSignatureCheck : Node3D
{
    public override async void _Ready()
    {
        try
        {
            var actors=new Node3D{Name="EffectsOnly"};AddChild(actors);
            var view=new Camera3D{Position=new(5.7f,3.5f,5.3f),Fov=46};AddChild(view);view.LookAt(new(0,.9f,-1.9f));
            AddChild(new MeshInstance3D{Mesh=new BoxMesh{Size=new(32,.08f,32)},Position=new(0,-.04f,0),
                MaterialOverride=new StandardMaterial3D{AlbedoColor=new("283236"),Roughness=1}});
            AddChild(new DirectionalLight3D{RotationDegrees=new(-45,-30,0),LightEnergy=1.2f});
            MeshInstance3D Pawn(float x,float z,Color tone)
            {
                var p=new MeshInstance3D{Mesh=new CapsuleMesh{Radius=.27f,Height=1.76f},Position=new(x,.88f,z),
                    MaterialOverride=new StandardMaterial3D{AlbedoColor=tone,Roughness=.82f}};AddChild(p);return p;
            }
            var caster=Pawn(0,0,new("304c59"));var dummy=Pawn(0,-4,new("776e65"));
            bool render=DisplayServer.GetName()!="headless";
            string output=ProjectSettings.GlobalizePath("res://.godot/fullbring-signature-check");Directory.CreateDirectory(output);
            async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
            int casts=0;Dictionary<int,string> profiles=[];
            var keys=FullbringSignatureEffects.Keys;
            if(keys.Length!=27 || keys.Distinct().Count()!=27 ||
                !keys.ToHashSet().SetEquals(SchoolCatalog.Routes[4].Select(s=>s.Name)) ||
                FullbringSignatureEffects.Has("no-such-school"))
                throw new InvalidOperationException("Route 4 signature coverage mismatch");
            foreach(string key in keys)
            {
                if(!FullbringSignatureEffects.Has(key))throw new InvalidOperationException("Unregistered "+key);
                var school=SchoolCatalog.Routes[4].Single(s=>s.Name==key);
                var signature=new HashCode();
                foreach(int id in new[]{0,11,12})
                {
                    bool release=id==0;
                    var technique=id==11?school.Starter:school.Finale;
                    float radius=release||school.Play.AreaFor(id)!=Area.Sweep?0f:technique.Range;
                    var to=release?Vector3.Zero:new Vector3(0,0,-Mathf.Min(4f,technique.Range*.85f));
                    caster.Show();dummy.Visible=!release;dummy.Position=to+Vector3.Up*.88f;
                    FullbringSignatureEffects.Draw(actors,key,Vector3.Zero,to,Vector3.Forward,view.GlobalTransform.Basis.Z,radius,id,id==12);
                    if(actors.GetChildCount()!=1 || actors.GetChild(0) is not MeshInstance3D cue || cue.Mesh is null)
                        throw new InvalidOperationException($"Expected one transient mesh: {key}/{id}");
                    Vector3[] faces=cue.Mesh.GetFaces();
                    if(faces.Length<9 || faces.Length>12000)throw new InvalidOperationException($"Mesh budget {key}/{id}: {faces.Length}");
                    signature.Add(faces.Length);
                    foreach(var v in faces)
                    {
                        if(!float.IsFinite(v.X+v.Y+v.Z) || v.Length()>32)throw new InvalidOperationException($"Invalid vertex {key}/{id}: {v}");
                        signature.Add(v.Snapped(Vector3.One*.002f));
                    }
                    if(cue.MaterialOverride is not ShaderMaterial material)throw new InvalidOperationException("Expected timed shader");
                    await Frames(18);
                    if(material.GetShaderParameter("phase").AsSingle()<=0)throw new InvalidOperationException("No tween phase "+key);
                    if(render)
                    {
                        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                        using var image=GetViewport().GetTexture().GetImage(); image.SavePng(Path.Combine(output,key.Replace(' ','_')+"_"+id+".png"));
                    }
                    await Frames(55);
                    if(actors.GetChildCount()!=0)throw new InvalidOperationException("Effect leaked after its lifetime "+key+"/"+id);
                    casts++;
                }
                if(!profiles.TryAdd(signature.ToHashCode(),key))throw new InvalidOperationException("Duplicate profile: "+key);
                GD.Print("FULLBRING SIGNATURE PASS "+key);
            }
            FullbringSignatureEffects.Draw(actors,"Unknown",Vector3.Zero,Vector3.Zero,Vector3.Zero,Vector3.Zero,0,12,false);
            FullbringSignatureEffects.Draw(actors,"Giant Cuff",Vector3.Zero,Vector3.Zero,Vector3.Zero,Vector3.Zero,0,2,false);
            if(actors.GetChildCount()!=0)throw new InvalidOperationException("Invalid cue created a visual");
            FullbringSignatureEffects.Draw(actors,"Arcade Pad",new(1,3,2),new(1,7,2),Vector3.Zero,Vector3.Up,0,11,false);
            if(actors.GetChildCount()!=1)throw new InvalidOperationException("Vertical aim invalid");
            await Frames(62);
            if(actors.GetChildCount()!=0)throw new InvalidOperationException("Vertical cue leaked");
            GD.Print($"FULLBRING SIGNATURE COMPLETE {casts} cues / {profiles.Count} distinct profiles; invalid and aerial checks passed"); GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
