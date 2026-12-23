using Godot;
using Adventure;

// QA-stage only; not a production scene. Native material/mesh routing, not GPU output.
public partial class MangaRobeCheck : Node3D
{
    public override void _Ready()
    {
        try {
            Check(1,Look.Dusk,true); Check(1,Look.Dawn,true);
            Check(1,Look.Dusk with{Fabric=2},true); // branch itself excludes bright dye in shader
            Check(1,Look.Dusk with{Outfit=Look.Academy},false);
            Check(2,Look.Default(2) with{Outfit=7},false);
            Check(3,Look.Default(3),false);
            GD.Print("PASS actual male/female reaper robes opt into only panels 3,4; Academy/Quincy/Hollow excluded; same native mesh topology across flag toggle");
            GetTree().Quit();
        }catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
    void Check(int race,Look look,bool expected)
    {
        var actor=new Actor(this,race,"Manga QA",look:look);
        HashSet<int> panels=[];HashSet<ShaderMaterial> seen=[];
        foreach(var child in actor.Root.FindChildren("*","MeshInstance3D",true,false)) {
            if(child is not MeshInstance3D mesh || mesh.MaterialOverride is not ShaderMaterial mat ||
                mat.Shader?.ResourcePath is not ("res://shaders/portrait.gdshader" or "res://shaders/portrait_society.gdshader"))continue;
            if(!mat.GetShaderParameter("manga_fold_ink").AsBool())continue;
            int panel=mat.GetShaderParameter("panel").AsInt32();
            if(!expected || !mat.GetShaderParameter("reaper_uniform").AsBool() || panel is not (3 or 4))
                throw new Exception($"unexpected route {race} outfit {look.Outfit} panel {panel}");
            panels.Add(panel);
            // No material or geometry replacement, no skin/mesh/UV change.
            if(seen.Add(mat)){
                var topology=mesh.Mesh; var bounds=mesh.GetAabb();var bones=mesh.Skin;
                mat.SetShaderParameter("manga_fold_ink",false);
                if(mesh.Mesh!=topology || mesh.GetAabb()!=bounds || mesh.Skin!=bones)throw new Exception("geometry altered");
                mat.SetShaderParameter("manga_fold_ink",true);
            }
        }
        if(expected?!panels.SetEquals([3,4]):panels.Count!=0)throw new Exception($"route {race} outfit {look.Outfit} wrong panel count");
        actor.Root.Free();
    }
}
