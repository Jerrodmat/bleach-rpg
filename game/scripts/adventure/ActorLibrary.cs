using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // The library contains joint-local meshes. Actors share geometry but keep
    // independent dyes, cloth motion, facial details and combat attachments.
    const string LibraryPath="res://models/atelier.glb";
    static readonly Lazy<Dictionary<string, Mesh>> Library=new(LoadSculpts);

    static Mesh? Sculpt(string name)
    {
        if(Library.Value.TryGetValue(name,out var mesh))return mesh;
        GD.PushWarning($"Missing atelier mesh {name}. Using the original shape.");
        return null;
    }

    static Dictionary<string, Mesh> LoadSculpts()
    {
        var meshes=new Dictionary<string, Mesh>();
        Node? root=null;
        // A source checkout can be launched directly before editor import.
        if(ResourceLoader.Exists(LibraryPath))
            root=GD.Load<PackedScene>(LibraryPath)?.Instantiate();
        if(root==null && Godot.FileAccess.FileExists(LibraryPath)){
            using var doc=new GltfDocument();
            using var state=new GltfState();
            if(doc.AppendFromFile(LibraryPath,state)==Error.Ok)
                root=doc.GenerateScene(state);
        }
        if(root==null)return meshes;
        try{
            foreach(var node in root.FindChildren("*","MeshInstance3D",true,false)){
                if(node is MeshInstance3D part && part.Mesh!=null)
                    meshes.Add(part.Name.ToString(),part.Mesh);
            }
        }finally{root.Free();}
        return meshes;
    }
}
