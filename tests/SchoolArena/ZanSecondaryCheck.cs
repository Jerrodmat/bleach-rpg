using Godot;
namespace Adventure;

// Test-only fixture: native geometry, timing and lifecycle, not a rendered visual grade.
public partial class ZanSecondaryCheck : Node3D
{
    public override async void _Ready()
    {
        try
        {
            var stage=new Node3D();AddChild(stage);
            string[] keys=["Hornet Moon","Wild Cleaver","Shadow Play","Backwards Sun","Gold Miasma","Scarlet Bath","Iron Regent","Twin Rivers","War Drum","Blast Cuffs","Gilt Strings","Black Script","Fate Shuttle","Thunder Veil","Twin Harvest","Bent Scales","Ash Drift","Mute Bell","Ember Mace","Plum Spark","Violet Plume","Sacred Mirror","Spiral Pool","Scorched Moon","Black Zenith","Storm Cat","Bare Steel","Golden Baths","Spirit Orchard","Red Salve","Iron Globe","Sawtooth","Three Peaks","Clay Fault","Crow Flock","Black Darter","Triple Shadow","Static Palm","Cicada Shell","Sixfold Seal","Split Visor","Twin Bones","Passing Needle","Cinder Bird","Storm Verse","Rain Clinic","Furnace Hook","Triple Gale","Prism Haze","Storm Catcher","Mutiny","Folded Path","Dark Parasol","Hanging Bloom","Caged Fists","Grasshopper","Four Gates","Paper Hawk","Bear Print","Hunger Blade"];
            async Task Frames(int count){for(int i=0;i<count;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
            int casts=0,maxFaces=0;var profiles=new Dictionary<int,string>();
            var catalog=SchoolCatalog.Routes[1];
            if(catalog.Length!=69||keys.Length!=60||keys.Distinct().Count()!=60)
                throw new InvalidOperationException("Soul Reaper roster count mismatch");
            foreach(var school in catalog)
            {
                bool primary=SchoolSignatures.Has(school.Name),secondary=ZanSecondarySignatures.Has(school.Name);
                if(primary==secondary||secondary!=keys.Contains(school.Name))
                    throw new InvalidOperationException("Missing or duplicate presentation owner "+school.Name);
            }
            GD.Print("ZAN ROSTER COVERAGE 69/69 exactly one presentation owner");
            foreach(var key in keys)
            {
                if(!ZanSecondarySignatures.Has(key))throw new Exception("No profile "+key);
                var school=SchoolCatalog.Routes[1].Single(s=>s.Name==key);
                var fingerprint=new HashCode();
                foreach(int id in new[]{0,11,12})
                foreach(bool peak in new[]{false,true})
                {
                    var technique=id==11?school.Starter:school.Finale;
                    float radius=id!=0&&school.Play.AreaFor(id)==Area.Sweep?technique.Range:0;
                    Vector3 from=Vector3.Zero,to=id==0?from:new Vector3(1,1,-Mathf.Min(5f,technique.Range*.75f));
                    ZanSecondarySignatures.Draw(stage,key,from,to,Vector3.Forward,Vector3.Back,radius,id,peak);
                    int children=stage.GetChildCount();
                    if(children<1||children>4)throw new Exception($"Mesh count {children}: {key}/{id}/{peak}");
                    fingerprint.Add(children);
                    foreach(var child in stage.GetChildren())
                    {
                        if(child is not MeshInstance3D mesh||mesh.Mesh is null||mesh.MaterialOverride is not ShaderMaterial material)
                            throw new Exception("Missing authored mesh/material");
                        var faces=mesh.Mesh.GetFaces();maxFaces=Math.Max(maxFaces,faces.Length);
                        if(faces.Length<3||faces.Length>4800)throw new Exception($"Mesh budget {faces.Length}: {key}/{id}/{peak}");
                        fingerprint.Add(faces.Length);
                        foreach(var f in faces){if(!float.IsFinite(f.X+f.Y+f.Z)||f.Length()>60)throw new Exception("Invalid vertex "+key);fingerprint.Add(f.Snapped(Vector3.One*.002f));}
                    }
                    await Frames(12);
                    if(stage.GetChildCount()==0)throw new Exception("Effect ended before readability window "+key);
                    await Frames(88);
                    if(stage.GetChildCount()!=0)throw new Exception("Leaked effects "+key);
                    casts++;
                }
                if(!profiles.TryAdd(fingerprint.ToHashCode(),key))throw new Exception("Duplicate profile geometry: "+key);
                GD.Print("ZAN SECONDARY PASS "+key);
            }
            ZanSecondarySignatures.Draw(stage,"not-a-school",Vector3.Zero,Vector3.Zero,Vector3.Zero,Vector3.Zero,0,11,false);
            if(stage.GetChildCount()!=0)throw new Exception("Unknown school emission");
            GD.Print($"ZAN SECONDARY COMPLETE {casts} cues / {profiles.Count} distinct profiles, max vertices {maxFaces}");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
