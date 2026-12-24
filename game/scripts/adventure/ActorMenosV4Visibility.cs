using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    // Capture only direct additions at exact owner creation boundaries. Do
    // not scan by mesh names/indices or ever conceal all bones' children.
    readonly Dictionary<Node3D,Node> menosV4Owners=new();
    readonly Dictionary<Node3D,bool> menosV4Visibility=new();
    bool menosV4CaptureValid=true;
    internal bool MenosV4Concealed=>menosV4Visibility.Count!=0;

    HashSet<Node>? MenosV4Before(Node owner)=>
        !beast&&race==3?owner.GetChildren().ToHashSet():null;

    void MenosV4RememberNew(Node owner,HashSet<Node>? before)
    {
        if(before==null)return;
        foreach(var child in owner.GetChildren())
            if(!before.Contains(child) && child is Node3D part)
                menosV4Owners.TryAdd(part,owner);
    }

    void MenosV4RememberNewNape(Node owner,HashSet<Node>? before)
    {
        if(before==null)return;
        var additions=owner.GetChildren().Where(n=>!before.Contains(n)).ToArray();
        // BindSurface(locks...) creates exactly one actual skin output.
        // The original Nape already has Layers=0 and CastShadow=Off; never
        // change those properties or its source visibility.
        if(additions.Length!=1 || additions[0] is not MeshInstance3D skin ||
            skin.Skin!=binding || skin.GetParent()!=owner || skin.Skeleton.ToString()!="..")
        {
            menosV4CaptureValid=false;
            return;
        }
        menosV4Owners.TryAdd(skin,owner);
    }

    internal bool TryConcealMenosV4()
    {
        if(beast||race!=3||!menosV4CaptureValid||menosV4Owners.Count==0)return false;
        if(menosV4Visibility.Count!=0)return true; // Do not resnapshot hidden owners.
        foreach(var (part,parent) in menosV4Owners)
            if(!GodotObject.IsInstanceValid(part)||!GodotObject.IsInstanceValid(parent)||
               part.IsQueuedForDeletion()||part.GetParent()!=parent)return false;
        foreach(var (part,_) in menosV4Owners)
            menosV4Visibility.Add(part,part.Visible);
        foreach(var (part,_) in menosV4Owners)part.Visible=false;
        return true;
    }

    internal void RestoreMenosV4Concealment()
    {
        foreach(var (part,visible) in menosV4Visibility)
            if(GodotObject.IsInstanceValid(part)&&!part.IsQueuedForDeletion()&&
               menosV4Owners.TryGetValue(part,out var parent)&&
               GodotObject.IsInstanceValid(parent)&&part.GetParent()==parent)
                part.Visible=visible;
        menosV4Visibility.Clear();
    }
}
