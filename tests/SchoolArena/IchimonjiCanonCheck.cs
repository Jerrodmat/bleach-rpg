using Godot;
namespace Adventure;

public partial class IchimonjiCanonCheck : Node3D
{
    public override async void _Ready()
    {
        try
        {
            int n=await Exercise();
            GD.Print($"ICHIMONJI CANON COMPLETE {n} native stage/cleanup checks");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }

    async Task Frames(int n=2)
    {for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
    static void Need(bool good,string message){if(!good)throw new Exception(message);}
    static bool Finite(Vector3 p)=>float.IsFinite(p.X)&&float.IsFinite(p.Y)&&float.IsFinite(p.Z);
    static MeshInstance3D[] Meshes(Node n)=>n.FindChildren("*","MeshInstance3D",true,false)
        .OfType<MeshInstance3D>().Where(m=>m.Mesh!=null).ToArray();
    static int Bones(Actor actor)=>actor.Rig.VisualRoot.GetNode<Skeleton3D>("DeformRig").GetBoneCount();
    static void SameMount(Node3D a,Node3D b)
    {
        var x=a.GlobalTransform;var y=b.GlobalTransform;
        Need(Finite(x.Origin)&&x.Origin.DistanceTo(y.Origin)<.002f&&
            x.Basis.X.DistanceTo(y.Basis.X)<.002f&&x.Basis.Y.DistanceTo(y.Basis.Y)<.002f&&
            x.Basis.Z.DistanceTo(y.Basis.Z)<.002f,"Mount lag "+a.Name);
    }

    static (int Shape,float Ratio,int Tris) Geometry(MeshInstance3D brush,bool bankai)
    {
        Need(brush.Mesh!=null&&brush.Mesh.GetSurfaceCount()==1,"Brush not a single indexed surface");
        using var d=brush.Mesh!.SurfaceGetArrays(0);
        var v=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var ix=d[(int)Mesh.ArrayType.Index].AsInt32Array();
        var c=d[(int)Mesh.ArrayType.Color].AsColorArray();
        // 3 base lofts have 252 vertices and 492 triangles. Head differs
        // by stage in actual section count, ridge count and shape.
        Need(v.Length==(bankai?670:582)&&v.All(Finite)&&
            ix.Length==(bankai?988:896)*3&&ix.All(i=>i>=0&&i<v.Length)&&
            c.Length==v.Length&&c.All(x=>float.IsFinite(x.R+x.G+x.B+x.A)),
            "Lost bounded brush section/ferrule/ridge geometry");
        for(int i=0;i<ix.Length;i+=3)
        {
            var a=v[ix[i]];var b=v[ix[i+1]];var e=v[ix[i+2]];
            Need((b-a).Cross(e-a).LengthSquared()>1e-15f,"Degenerate brush facet at "+(i/3));
        }
        var box=brush.GetAabb();
        Need(box.Position.Y>.09f&&box.End.Y>1.67f&&box.End.Y<1.79f&&
            box.Size.X<.39f&&box.Size.Z<.43f,"Brush bounds no longer bounded");
        Vector3[] shaft=v.Where(p=>Mathf.Abs(p.Y-.47f)<.0001f).ToArray();
        Vector3[] ferrule=v.Where(p=>Mathf.Abs(p.Y-.811f)<.0001f).ToArray();
        float Width(IEnumerable<Vector3> pts)=>pts.Max(p=>p.X)-pts.Min(p=>p.X);
        Need(shaft.Length==14&&ferrule.Length==16&&Width(shaft)>.09f&&Width(shaft)<.11f&&
            Width(ferrule)>Width(shaft)*1.6f,"Missing actual round handle/ferrule shoulder");
        // Real tuft silhouette, measured only at broad bristle head rows;
        // a color-only swap would fail stage ratio and shape hash.
        var head=v.Where(p=>p.Y>1.1f&&p.Y<1.43f).ToArray();
        float xWidth=Width(head);
        float zWidth=head.Max(p=>p.Z)-head.Min(p=>p.Z);
        float ratio=xWidth/zWidth;
        Need(head.Length>100&&zWidth>.29f&&(bankai?ratio>.80f&&ratio<1.22f:ratio<.46f),
            $"Brush stage silhouette incorrect: X/Z ratio {ratio:F3}");
        var nib=Enumerable.Range(0,v.Length).Where(i=>v[i].Y>1.02f).ToArray();
        Need(nib.Length>100&&nib.All(i=>bankai?c[i].R>.72f&&c[i].G>.64f:
            Mathf.Max(c[i].R,Mathf.Max(c[i].G,c[i].B))<.31f),"Ink-colored bristle surface missing");
        Need(brush.MaterialOverride is StandardMaterial3D{
            VertexColorUseAsAlbedo:true,ShadingMode:BaseMaterial3D.ShadingModeEnum.Unshaded,
            EmissionEnabled:false},"Brush material has fake emitted color instead of bristle mass");
        var h=new HashCode();
        foreach(var p in v)h.Add(p.Snapped(Vector3.One*.0001f));
        foreach(int index in ix)h.Add(index);
        return (h.ToHashCode(),ratio,ix.Length/3);
    }

    async Task<int> Exercise()
    {
        int index=Array.FindIndex(SchoolCatalog.Routes[1],s=>s.Name=="Black Script");
        Need(index>=0,"Black Script not catalogued");
        var school=SchoolCatalog.Routes[1][index];
        int passes=0;
        foreach(bool female in new[]{false,true})
        {
            var look=Look.Default(1) with {Hair=8,Female=female,Build=Look.Broad};
            var actor=new Actor(this,1,"Ichimonji QA",look:look);
            try
            {
                actor.AttachPressure();
                var pre=actor.Root.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
                actor.BeginStrike(3);
                for(int f=1;f<=40;f++)actor.Pose(f/60f,1/60f,false);
                actor.CancelStrike();await Frames();
                var extra=actor.Root.GetChildren().Where(n=>!pre.Contains(n.GetInstanceId())).ToArray();
                Need(extra.Length==1&&extra[0] is MeshInstance3D{TopLevel:true,Mesh:ImmediateMesh},"Unexpected normal attack cache");
                var trail=(MeshInstance3D)extra[0];
                Need(trail.Mesh!.GetSurfaceCount()==0&&pre.All(id=>actor.Root.GetChildren().Any(n=>n.GetInstanceId()==id)),
                    "Warm-up cache not empty or original actor child lost");
                var baseline=actor.Root.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
                int bones=Bones(actor);byte[] packed=look.Pack();
                var skins=Meshes(actor.Root).Where(m=>m.Skin!=null).ToDictionary(m=>m,m=>m.Skin);
                var socket=actor.Rig.WeaponSocket;
                var originals=Meshes(socket).Where(m=>!actor.BowString(m)).ToDictionary(m=>m,m=>m.Layers);
                Need(originals.Count>0,"No original socket mesh");
                int? shikaiShape=null;
                foreach(bool bankai in new[]{false,true,false})
                {
                    actor.WearRelease(new ReleaseVisual(1,school.Motif,school.Pattern,0,Index:index,Bankai:bankai),1);
                    actor.AdvanceRelease(.016f);
                    var manifest=actor.Root.GetNode<Node3D>("Manifestation");
                    var weapon=socket.GetNode<Node3D>("SpiritEdge");
                    var brush=weapon.GetNode<MeshInstance3D>(bankai?"Canon_Shirafude_WhiteBrush":"Canon_Ichimonji_BlackBrush");
                    var mark=manifest.GetNode<MeshInstance3D>("Canon_Ichimonji_QuietInk");
                    var grip=weapon.GetChildren().OfType<MeshInstance3D>().Single(m=>m!=brush);
                    Need(weapon.GetChildCount()==2&&weapon.Visible&&manifest.GetChildCount()==2&&
                        !weapon.HasNode(bankai?"Canon_Ichimonji_BlackBrush":"Canon_Shirafude_WhiteBrush"),
                        "Old sword/brush phase leaked or missing stage props");
                    Need(grip.GetAabb().Position.Y<-.44f&&grip.GetAabb().End.Y<.17f&&
                        mark.GetAabb().End.Y<.15f&&mark.Mesh!.GetFaces().Length<=192,
                        "Grip or quiet ink became large fantasy props");
                    Need(weapon.FindChildren("*","CollisionObject3D",true,false).Count==0&&
                        manifest.FindChildren("*","CollisionShape3D",true,false).Count==0,
                        "Brush visual has a collider");
                    var shape=Geometry(brush,bankai);
                    if(!bankai)
                    {
                        if(shikaiShape.HasValue)Need(shikaiShape.Value==shape.Shape,"Black release shape changed after fold");
                        else shikaiShape=shape.Shape;
                    }
                    else Need(shikaiShape.HasValue&&shikaiShape.Value!=shape.Shape,"Shin'uchi is just a recolored black brush");
                    var start=brush.GlobalPosition;
                    float moved=0;
                    for(int phase=0;phase<3;phase++)
                    {
                        if(phase==0){actor.Root.Position=new(.37f,0,-.29f);actor.LocalMotion=new(3,0,2);}
                        if(phase==1){actor.Root.Rotation=Vector3.Up*.72f;actor.LocalMotion=Vector3.Zero;actor.BeginStrike(3);}
                        if(phase==2){actor.InAir=true;actor.Root.Position+=Vector3.Up*.75f;actor.BeginStrike(2,aerial:true);}
                        for(int f=0;f<12;f++)
                        {
                            actor.Pose(1+phase*.2f+f/60f,1/60f,phase==0);
                            actor.AdvanceRelease(1/60f);
                            SameMount(brush,weapon);SameMount(grip,weapon);SameMount(weapon,socket);SameMount(mark,actor.Root);
                            moved=Mathf.Max(moved,brush.GlobalPosition.DistanceTo(start));
                            Need(Bones(actor)==bones&&originals.Keys.All(m=>m.Layers==0),"Brush altered rig or original weapon appeared");
                        }
                    }
                    Need(moved>.5f,"Real socket motion not exercised");
                    actor.CancelStrike();actor.InAir=false;actor.LocalMotion=Vector3.Zero;
                    actor.RegaliaFx!.Fold();actor.AdvanceRelease(.42f);
                    Need(mark.Scale.X<.15f,"Local ink failed to fold");
                    actor.AdvanceRelease(.60f);await Frames();
                    Need(actor.RegaliaFx==null&&!actor.Root.HasNode("Manifestation")&&!socket.HasNode("SpiritEdge")&&
                        !GodotObject.IsInstanceValid(manifest)&&!GodotObject.IsInstanceValid(weapon)&&
                        !GodotObject.IsInstanceValid(brush)&&!GodotObject.IsInstanceValid(grip)&&!GodotObject.IsInstanceValid(mark),
                        "Brush geometry leaked");
                    Need(baseline.SetEquals(actor.Root.GetChildren().Select(n=>n.GetInstanceId()))&&
                        GodotObject.IsInstanceValid(trail)&&trail.Mesh!.GetSurfaceCount()==0,"Actor identity/cache altered");
                    Need(originals.All(p=>GodotObject.IsInstanceValid(p.Key)&&p.Key.Layers==p.Value)&&
                        skins.All(p=>GodotObject.IsInstanceValid(p.Key)&&p.Key.Skin==p.Value)&&
                        Bones(actor)==bones&&look.Pack().SequenceEqual(packed),"Original skin/weapon/save mutated");
                    GD.Print($"ICHIMONJI CANON PASS bankai={bankai} female={female} triangles={shape.Tris} head_ratio={shape.Ratio:F3} motion={moved:F3}");
                    passes++;
                }
            }
            finally{actor.Root.QueueFree();await Frames();}
        }
        Need(passes==6,"Wrong stage count");
        return passes;
    }
}
