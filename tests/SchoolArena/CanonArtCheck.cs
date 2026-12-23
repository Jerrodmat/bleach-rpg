using Godot;
namespace Adventure;

// Native-only check. No scene rendering or clipping claims, no save writes.
public partial class CanonArtCheck : Node3D
{
    public override async void _Ready()
    {
        try
        {
            int robes=await CheckRobes();
            int releases=await CheckWinter();
            GD.Print($"CANON ART COMPLETE {robes} robe invariants / {releases} winter native releases");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }

    async Task Frames(int n=2)
    {
        for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
    }
    static void Require(bool condition,string msg)
    {
        if(!condition)throw new Exception(msg);
    }
    static MeshInstance3D[] Meshes(Node node)=>node.FindChildren("*","MeshInstance3D",true,false)
        .OfType<MeshInstance3D>().Where(m=>m.Mesh!=null).ToArray();
    static int Panel(MeshInstance3D mesh)
    {
        if(mesh.MaterialOverride is not ShaderMaterial m ||
            m.Shader?.ResourcePath is not ("res://shaders/portrait.gdshader" or "res://shaders/portrait_society.gdshader"))return 0;
        return m.GetShaderParameter("panel").AsInt32();
    }
    static bool Uniform(MeshInstance3D mesh)
        =>((ShaderMaterial)mesh.MaterialOverride).GetShaderParameter("reaper_uniform").AsBool();
    static bool Finite(Vector3 v)=>float.IsFinite(v.X)&&float.IsFinite(v.Y)&&float.IsFinite(v.Z);
    static int Bones(Actor actor)=>actor.Rig.VisualRoot.GetNode<Skeleton3D>("DeformRig").GetBoneCount();

    // Compare real source mesh arrays, not skinned CustomAabb or a node name.
    // Same exact cut across hair selections includes matching skin weights.
    static int[] RobeFingerprints(Actor actor,bool expectedUniform)
    {
        var panels=Meshes(actor.Root).Where(m=>Panel(m) is 3 or 4).ToArray();
        Require(panels.Length==8,$"Expected 4 original + 4 skinned cloth panels, got {panels.Length}");
        Require(panels.Count(x=>x.Skin!=null)==4,"Cloth lost deformation binding");
        Require(panels.All(m=>Uniform(m)==expectedUniform),"Robe silhouette flag mismatched outfit");
        var result=new List<int>();
        int boneCount=Bones(actor);
        foreach(var m in panels)
        {
            using var d=m.Mesh!.SurfaceGetArrays(0);
            var verts=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var indices=d[(int)Mesh.ArrayType.Index].AsInt32Array();
            Require(verts.Length>0&&indices.Length>0&&verts.All(Finite),"Empty/non-finite cloth geometry");
            Require(indices.All(i=>i>=0&&i<verts.Length),"Cloth index out of bounds");
            var h=new HashCode();
            h.Add(Panel(m));h.Add(verts.Length);h.Add(indices.Length);h.Add(m.Skin!=null);
            foreach(var v in verts)h.Add(v.Snapped(Vector3.One*.0001f));
            foreach(var index in indices)h.Add(index);
            if(m.Skin!=null)
            {
                var ids=d[(int)Mesh.ArrayType.Bones].AsInt32Array();
                var weights=d[(int)Mesh.ArrayType.Weights].AsFloat32Array();
                Require(ids.Length==verts.Length*4&&weights.Length==ids.Length,"Cloth skin arrays mismatched");
                for(int i=0;i<ids.Length;i+=4)
                {
                    float total=0;
                    for(int j=i;j<i+4;j++)
                    {
                        Require(ids[j]>=0&&ids[j]<boneCount&&float.IsFinite(weights[j])&&weights[j]>=0,"Invalid cloth weight");
                        total+=weights[j];h.Add(ids[j]);h.Add(Mathf.Round(weights[j]*100000f));
                    }
                    Require(Mathf.Abs(total-1)<.002f,"Non-normalized cloth weights");
                }
            }
            result.Add(h.ToHashCode());
        }
        result.Sort();
        return result.ToArray();
    }

    async Task<int> CheckRobes()
    {
        int comparisons=0;
        foreach(bool female in new[]{false,true})
        foreach(int build in new[]{Look.Athletic,Look.Lean,Look.Broad})
        {
            int[]? expected=null;int expectedBones=0;
            foreach(int hair in new[]{12,8,2}) // prior hero, real default, another style
            {
                Look look=Look.Default(1) with {Hair=hair,Female=female,Build=build,Outfit=7};
                byte[] packed=look.Pack();
                var actor=new Actor(this,1,"Robe QA",look:look);
                try
                {
                    int[] actual=RobeFingerprints(actor,true);
                    int bones=Bones(actor);
                    Require(bones>20,"Missing articulated skeleton");
                    if(expected==null){expected=actual;expectedBones=bones;}
                    else
                    {
                        Require(actual.SequenceEqual(expected),"Same outfit has different geometry/skin by hair");
                        Require(bones==expectedBones,"Hair changed the skeleton bone count");
                        comparisons++;
                    }
                    Require(look.Pack().SequenceEqual(packed),"Appearance save bytes changed");
                    actor.LocalMotion=new(3,0,2);actor.Pose(.25f,1/60f,true);
                    actor.BeginStrike(3);actor.Pose(.40f,1/60f,false);actor.CancelStrike();
                    GD.Print($"ROBE CANON PASS hair={hair} female={female} build={build} bones={bones}");
                }
                finally{actor.Root.QueueFree();await Frames();}
            }
        }
        foreach(var sample in new[]{(1,4),(1,5),(1,Look.Academy),(2,7)})
        {
            var actor=new Actor(this,sample.Item1,"Outfit controls",look:Look.Default(sample.Item1) with {Hair=12,Outfit=sample.Item2});
            try
            {
                // Non-Dusk robes aren't tied to shihakusho cut.
                RobeFingerprints(actor,false);
                GD.Print($"ROBE CONTROL PASS route={sample.Item1} outfit={sample.Item2}");
                comparisons++;
            }
            finally{actor.Root.QueueFree();await Frames();}
        }
        return comparisons; // 12 cross-hair + 4 non-Dusk controls
    }

    static void Geometry(MeshInstance3D part,bool white=true)
    {
        Require(part.Mesh!=null,"Missing regalia geometry "+part.Name);
        using var d=part.Mesh!.SurfaceGetArrays(0);
        var verts=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var indices=d[(int)Mesh.ArrayType.Index].AsInt32Array();
        var colors=d[(int)Mesh.ArrayType.Color].AsColorArray();
        Require(verts.Length>=8&&verts.Length<=1800&&indices.Length>0&&indices.Length%3==0&&verts.All(Finite),"Invalid regalia geometry "+part.Name);
        Require(indices.All(i=>i>=0&&i<verts.Length),"Regalia index out of bounds "+part.Name);
        Require(colors.Length==verts.Length,"Regalia colors lost "+part.Name);
        if(white)
            foreach(var c in colors)
                Require(float.IsFinite(c.R+c.G+c.B)&&Mathf.Max(c.R,Mathf.Max(c.G,c.B))-Mathf.Min(c.R,Mathf.Min(c.G,c.B))<.32f,"Unexpected gold/saturated regalia "+part.Name);
    }

    static void JointMatches(Node3D piece,Node3D anchor)
    {
        var a=piece.GlobalTransform;var b=anchor.GlobalTransform;
        Require(Finite(a.Origin)&&a.Origin.DistanceTo(b.Origin)<.002f&&
            a.Basis.X.DistanceTo(b.Basis.X)<.002f&&a.Basis.Y.DistanceTo(b.Basis.Y)<.002f&&a.Basis.Z.DistanceTo(b.Basis.Z)<.002f,
            "Joint mount lag/scale mismatch "+piece.Name);
    }

    async Task<int> CheckWinter()
    {
        int index=Array.FindIndex(SchoolCatalog.Routes[1],s=>s.Name=="Winter Veil");
        Require(index>=0,"Winter Veil not catalogued");
        var school=SchoolCatalog.Routes[1][index];
        int passes=0;
        foreach(bool female in new[]{false,true})
        foreach(int build in new[]{Look.Athletic,Look.Broad})
        {
            var look=Look.Default(1) with {Hair=8,Female=female,Build=build};
            var actor=new Actor(this,1,"Winter QA",look:look);
            try
            {
                actor.AttachPressure();
                // First real attack creates Actor's own persistent ImmediateMesh
                // trace cache. Prime and prove that cache before baselining release
                // allocations; it is not part of any disposable manifestation.
                var beforeWarm=actor.Root.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
                actor.BeginStrike(3);
                for(int frame=1;frame<=40;frame++)
                    actor.Pose(frame/60f,1/60f,false);
                actor.CancelStrike();
                await Frames();
                var cached=actor.Root.GetChildren().Where(n=>!beforeWarm.Contains(n.GetInstanceId())).ToArray();
                Require(cached.Length==1 &&
                    cached[0] is MeshInstance3D {TopLevel:true,Mesh:ImmediateMesh},
                    "Unexpected normal strike allocations: "+string.Join(", ",cached.Select(n=>$"{n.Name}/{n.GetClass()}")));
                var trail=(MeshInstance3D)cached[0];
                Require(trail.Mesh!.GetSurfaceCount()==0,"Warmed normal strike trail did not clear");
                Require(beforeWarm.All(id=>actor.Root.GetChildren().Any(n=>n.GetInstanceId()==id)),
                    "Existing actor child lost during normal strike warm-up");
                GD.Print("WINTER BASELINE CACHE "+trail.Name+" (ImmediateMesh)");
                var socket=actor.Rig.WeaponSocket;
                var original=Meshes(socket).Where(m=>!actor.BowString(m)).ToDictionary(m=>m,m=>m.Layers);
                Require(original.Count>0,"No original socket mesh");
                int bones=Bones(actor);
                var originalChildren=actor.Root.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
                var originalSkin=Meshes(actor.Root).Where(m=>m.Skin!=null)
                    .ToDictionary(m=>m,m=>m.Skin);
                byte[] packed=look.Pack();
                // Repeat Shikai -> Bankai -> Shikai to catch lifecycle leaks.
                foreach(bool bankai in new[]{false,true,false})
                {
                    actor.WearRelease(new ReleaseVisual(1,school.Motif,school.Pattern,0,Index:index,Bankai:bankai),1);
                    actor.AdvanceRelease(.016f);
                    var manifest=actor.Root.GetNode<Node3D>("Manifestation");
                    var weapon=socket.GetNode<Node3D>("SpiritEdge");
                    var ribbon=weapon.GetNode<MeshInstance3D>("Canon_Sode_PommelSilk");
                    var trace=manifest.GetNode<MeshInstance3D>("Canon_Sode_FrostTrace");
                    Require(weapon.GetChildCount()==2&&weapon.Visible,"Winter sword/ribbon missing");
                    Require(manifest.GetChildCount()==(bankai?6:2),"Unexpected Winter root stage geometry");
                    var blade=weapon.GetChildren().OfType<MeshInstance3D>().Single(m=>m!=ribbon);
                    Geometry(blade);Geometry(ribbon);Geometry(trace);
                    var box=blade.GetAabb();var silk=ribbon.GetAabb();
                    Require(box.End.Y>1.30f&&box.Position.Y<-.24f,"White sword geometry too short");
                    Require(silk.Position.Y<-.89f&&silk.End.Y<-.20f,"Pommel ribbon silhouette too short");
                    string[] bankaiNames=["Canon_Hakka_FrostCrest","Canon_Hakka_WhiteMantle","Canon_Hakka_SleeveLeft","Canon_Hakka_SleeveRight"];
                    Require(bankaiNames.All(n=>manifest.HasNode(n)==bankai),"Hakka parts leaked into Shikai or missing");
                    var joints=new Dictionary<string,Node3D>{{"Canon_Sode_FrostTrace",actor.Root}};
                    if(bankai)
                    {
                        joints.Add(bankaiNames[0],actor.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot"));
                        joints.Add(bankaiNames[1],actor.Rig.UpperBodyPivot);
                        joints.Add(bankaiNames[2],actor.Rig.LeftArmPivot);
                        joints.Add(bankaiNames[3],actor.Rig.RightArmPivot);
                        foreach(string name in bankaiNames)Geometry(manifest.GetNode<MeshInstance3D>(name));
                    }
                    foreach(var pair in original)Require(pair.Key.Layers==0,"Old blade not masked");
                    for(int phase=0;phase<3;phase++)
                    {
                        if(phase==0){actor.LocalMotion=new(3,0,2);actor.Root.Position=new(.37f,0,-.29f);}
                        if(phase==1){actor.BeginStrike(3);actor.Root.Rotation=Vector3.Up*.45f;}
                        if(phase==2){actor.InAir=true;actor.BeginStrike(2,aerial:true);actor.Root.Position+=Vector3.Up*.72f;}
                        for(int i=0;i<6;i++)
                        {
                            actor.Pose(1+phase*.2f+i/60f,1/60f,phase==0);
                            actor.AdvanceRelease(1/60f);
                            foreach(var pair in joints)JointMatches(manifest.GetNode<Node3D>(pair.Key),pair.Value);
                            Require(ribbon.GetParent()==weapon&&weapon.GetParent()==socket,"Socket ownership changed");
                        }
                        Require(Bones(actor)==bones,"Regalia mutated skeleton");
                    }
                    actor.CancelStrike();actor.InAir=false;actor.LocalMotion=Vector3.Zero;
                    actor.RegaliaFx!.Fold();actor.AdvanceRelease(1);
                    await Frames();
                    Require(actor.RegaliaFx==null&&!actor.Root.HasNode("Manifestation")&&!socket.HasNode("SpiritEdge"),"Winter geometry leaked");
                    var after=actor.Root.GetChildren().ToArray();
                    Require(originalChildren.SetEquals(after.Select(n=>n.GetInstanceId())),
                        "Actor root identities changed after release cleanup: extra "+
                        string.Join(", ",after.Where(n=>!originalChildren.Contains(n.GetInstanceId())).Select(n=>$"{n.Name}/{n.GetClass()}")));
                    Require(GodotObject.IsInstanceValid(trail)&&trail.GetParent()==actor.Root&&
                        trail.Mesh is ImmediateMesh&&trail.Mesh.GetSurfaceCount()==0,
                        "Existing cached trail lost or not empty after release cleanup");
                    Require(!GodotObject.IsInstanceValid(manifest)&&!GodotObject.IsInstanceValid(weapon)&&
                        !GodotObject.IsInstanceValid(ribbon)&&!GodotObject.IsInstanceValid(trace),
                        "Disposed release object retained after frame cleanup");
                    foreach(var pair in original)Require(pair.Key.Layers==pair.Value,"Original weapon layers not restored");
                    foreach(var pair in originalSkin)Require(GodotObject.IsInstanceValid(pair.Key)&&pair.Key.Skin==pair.Value,"Original skin mutated");
                    Require(look.Pack().SequenceEqual(packed),"Appearance bytes changed");
                    GD.Print($"WINTER CANON PASS bankai={bankai} female={female} build={build}");
                    passes++;
                }
            }
            finally{actor.Root.QueueFree();await Frames();}
        }
        return passes;
    }
}
