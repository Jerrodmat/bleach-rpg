using Godot;
using System.IO;
namespace Adventure;
public partial class HollowFinalSchoolsCheck : Node3D
{
    public override async void _Ready()
    {
        try
        {
            var actors=new Node3D{Name="EffectsOnly"};AddChild(actors);
            var view=new Camera3D{Position=new(5.7f,3.5f,5.3f),Fov=46};AddChild(view);view.LookAt(new(0,.9f,-1.9f));view.Current=true;
            AddChild(new MeshInstance3D{Mesh=new BoxMesh{Size=new(32,.08f,32)},Position=new(0,-.04f,0),
                MaterialOverride=new StandardMaterial3D{AlbedoColor=new("283236"),Roughness=1}});
            AddChild(new DirectionalLight3D{RotationDegrees=new(-45,-30,0),LightEnergy=1.2f});
            MeshInstance3D Pawn(Vector3 p,Color color)
            {
                var mesh=new MeshInstance3D{Mesh=new CapsuleMesh{Radius=.27f,Height=1.76f},Position=p,
                    MaterialOverride=new StandardMaterial3D{AlbedoColor=color,Roughness=.82f}};AddChild(mesh);return mesh;
            }
            var caster=Pawn(Vector3.Up*.88f,new("304c59"));
            var dummy=Pawn(Vector3.Up*.88f+Vector3.Forward*4,new("776e65"));
            bool render=DisplayServer.GetName()!="headless";
            string output=ProjectSettings.GlobalizePath("res://.godot/hollow-final-schools-check");Directory.CreateDirectory(output);
            async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
            string[] expected=["Lion Mask","Sun Worm","Dune Giant","Deep Brood","Reef Shield","Green Grip",
                "Tall Tusk","Night Sniffer","Hound Pack","Twin Husk"];
            var catalog=SchoolCatalog.Routes[3];
            if(catalog.Length!=26 || catalog.Count(x=>HollowInkEffects.Has(x.Name))!=26 ||
               catalog.Count(x=>HollowInkEffects.HasFinalSchools(x.Name))!=expected.Length ||
               catalog.Count(x=>HollowInkEffects.HasSecondary(x.Name))!=8 ||
               expected.Any(x=>!HollowInkEffects.HasFinalSchools(x) || HollowInkEffects.HasSecondary(x)))
                throw new InvalidOperationException("Hollow complete key registration");
            var profiles=new HashSet<int>();
            int casts=0;
            foreach(var key in expected)
            {
                var school=catalog.Single(s=>s.Name==key);
                foreach(int id in new[]{0,11,12})
                {
                    // Stage three and five test silhouette scaling without
                    // touching profile or gameplay. Stage zero is a geometry
                    // stress test, not an assertion that release unlocks there.
                    foreach(int stage in new[]{0,3,5})
                    {
                        bool release=id==0;
                        var technique=id==11?school.Starter:school.Finale;
                        float radius=release||school.Play.AreaFor(id)!=Area.Sweep?0f:technique.Range;
                        var to=release?Vector3.Zero:new Vector3(0,0,-Mathf.Min(4f,technique.Range*.85f));
                        dummy.Visible=!release;dummy.Position=to+Vector3.Up*.88f;
                        HollowInkEffects.Draw(actors,key,stage,Vector3.Zero,to,Vector3.Forward,
                            view.GlobalTransform.Basis.Z,radius,id,id==12,new("dc5365"));
                        if(actors.GetChildCount()!=1 || actors.GetChild(0) is not MeshInstance3D cue || cue.Mesh is null)
                            throw new InvalidOperationException($"One transient mesh expected: {key}/{id}/{stage}");
                        Vector3[] faces=cue.Mesh.GetFaces();
                        if(faces.Length<9 || faces.Length>(release?1500:900))
                            throw new InvalidOperationException($"Mesh budget {key}/{id}/{stage}: {faces.Length}");
                        var hash=new HashCode();hash.Add(faces.Length);
                        foreach(var p in faces)
                        {
                            if(!float.IsFinite(p.X+p.Y+p.Z) || p.Length()>32)
                                throw new InvalidOperationException($"Bad vertex {key}/{id}/{stage}");
                            hash.Add(p.Snapped(Vector3.One*.002f));
                        }
                        if(id!=0 && !profiles.Add(hash.ToHashCode()))
                            throw new InvalidOperationException($"Duplicate technique/stage geometry: {key}/{id}/{stage}");
                        if(cue.MaterialOverride is not ShaderMaterial mat)throw new InvalidOperationException("Missing tween shader");
                        await Frames(18);
                        if(mat.GetShaderParameter("phase").AsSingle()<=0)throw new InvalidOperationException("No tween phase");
                        if(render && stage==5)
                        {
                            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                            using var image=GetViewport().GetTexture().GetImage();
                            image.SavePng(Path.Combine(output,key.Replace(' ','_')+"_"+id+"_"+stage+".png"));
                        }
                        await Frames(75);
                        if(actors.GetChildCount()!=0)throw new InvalidOperationException($"Leaked mesh: {key}/{id}/{stage}");
                        casts++;
                    }
                }
                GD.Print("HOLLOW FINAL SCHOOLS PASS "+key);
            }
            HollowInkEffects.Draw(actors,"Unknown",0,Vector3.Zero,Vector3.Zero,Vector3.Zero,Vector3.Zero,0,12,false,Colors.White);
            HollowInkEffects.Draw(actors,"Lion Mask",0,Vector3.Zero,Vector3.Zero,Vector3.Zero,Vector3.Zero,0,2,false,Colors.White);
            if(actors.GetChildCount()!=0)throw new InvalidOperationException("Invalid cue");
            HollowInkEffects.Draw(actors,"Lion Mask",5,new(1,3,2),new(1,7,2),Vector3.Zero,Vector3.Up,0,11,false,Colors.White);
            if(actors.GetChildCount()!=1)throw new InvalidOperationException("Vertical aim invalid");
            await Frames(75);
            if(actors.GetChildCount()!=0)throw new InvalidOperationException("Vertical aim leaked");
            GD.Print($"HOLLOW FINAL SCHOOLS COMPLETE {casts} cues, {profiles.Count} distinct attack-stage geometries");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
