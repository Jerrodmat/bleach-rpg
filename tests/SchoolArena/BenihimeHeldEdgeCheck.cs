using Godot;
using System.IO;

namespace Adventure;

public partial class BenihimeHeldEdgeCheck : Node3D
{
    static void Need(bool ok,string reason){if(!ok)throw new InvalidOperationException(reason);}
    async Task Frame()=>await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
    static bool Finite(Vector3 v)=>float.IsFinite(v.X)&&float.IsFinite(v.Y)&&float.IsFinite(v.Z);
    static MeshInstance3D[] Meshes(Node n)=>n.FindChildren("*","MeshInstance3D",true,false)
        .OfType<MeshInstance3D>().Where(m=>m.Mesh!=null).ToArray();
    static bool Live(Node node)
    {
        for(Node? n=node;n!=null;n=n.GetParent())
            if(n.IsQueuedForDeletion())return false;
        return true;
    }

    static Vector3[] ReadWeapon(MeshInstance3D mesh)
    {
        Need(mesh.Name=="Canon_Benihime_HeldEdge"&&mesh.Mesh!.GetSurfaceCount()==1&&
            mesh.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,EmissionEnabled:false}&&
            mesh.VisibilityRangeEnd==48,"actual one named nonemissive weapon");
        using var d=mesh.Mesh.SurfaceGetArrays(0);
        var v=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var ix=d[(int)Mesh.ArrayType.Index].AsInt32Array();
        var c=d[(int)Mesh.ArrayType.Color].AsColorArray();
        Need(v.Length==408&&ix.Length==2196&&c.Length==v.Length&&v.All(Finite)&&
            ix.All(i=>i>=0&&i<v.Length),"bounded indexed solid geometry missing");
        var edges=new Dictionary<(int,int),int>();
        void E(int a,int b)
        {
            var k=(Math.Min(a,b),Math.Max(a,b));edges[k]=edges.GetValueOrDefault(k)+1;
        }
        for(int i=0;i<ix.Length;i+=3)
        {
            int a=ix[i],b=ix[i+1],e=ix[i+2];
            Need((v[b]-v[a]).Cross(v[e]-v[a]).LengthSquared()>1e-15f,"degenerate weapon facet "+i/3);
            E(a,b);E(b,e);E(e,a);
        }
        Need(edges.Values.All(n=>n==2),"blade, hilt or tassel is not a closed dimensional surface");
        var blade=v.Take(48).ToArray();
        for(int r=1;r<=4;r++)
        {
            var row=blade.Skip(r*8).Take(8).ToArray();
            Need(Mathf.Abs(row.Min(p=>p.Z)+.070f)<.001f&&Mathf.Abs(row.Max(p=>p.Z)-.106f)<.001f&&
                row.Max(p=>p.X)-row.Min(p=>p.X)>.040f,"straight bevel geometry missing");
        }
        var tip=blade.Skip(40).Take(8).ToArray();
        Need(tip.Max(p=>p.Y)-tip.Min(p=>p.Y)>.115f&&
            tip.Any(p=>p.DistanceTo(new Vector3(0,1.443f,.106f))<.001f),
            "the broad asymmetric clipped tip is missing / mismatched existing trace endpoint");
        Need(c.Take(48).Any(col=>col.R<.32f&&col.G<.32f)&&c.Take(48).Any(col=>col.R>.85f&&col.G>.8f),
            "black forged face or pale edge lost");
        var hilt=v.Skip(72).Take(48).ToArray();
        Need(hilt.Min(p=>p.Y)<-.31f&&hilt.Min(p=>p.Z)<-.13f&&
            hilt.Any(p=>p.Y>0&&Mathf.Abs(p.Z)<.05f),"physical bent grip does not cross the palm");
        var tassel=v.Skip(v.Length-144).ToArray();
        var pigment=c.Skip(c.Length-144).ToArray();
        Need(tassel.Min(p=>p.Y)<-.50f&&tassel.Max(p=>p.Y)>-.34f&&
            tassel.Min(p=>p.Z)<-.22f&&tassel.Max(p=>p.X)-tassel.Min(p=>p.X)>.06f&&
            pigment.All(col=>col.R>col.G+.20f&&col.R>col.B+.18f),
            "crimson short pommel knot / split ends missing");
        var bounds=mesh.GetAabb();
        Need(bounds.Size.X>.10f&&bounds.Size.X<.12f&&bounds.Size.Z<.37f&&bounds.End.Y<1.45f&&bounds.Position.Y>-.54f,
            "held edge has a floating ring, exaggerated sword or missing tassel");
        Need(mesh.FindChildren("*","CollisionObject3D",true,false).Count==0,"cosmetic weapon became a hitbox");
        return mesh.Mesh.GetFaces();
    }

    public override async void _Ready()
    {
        try
        {
            string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/benihime-edge-test"));
            Need(DisplayServer.GetName()=="headless"&&Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),"Use isolated Benihime test");
            bool oldBuild=OS.GetCmdlineUserArgs().Contains("--benihime-old");
            int index=Array.FindIndex(SchoolCatalog.Routes[1],s=>s.Name=="Red Loom");
            Need(index>=0,"actual Red Loom equipped key");
            var school=SchoolCatalog.Routes[1][index];
            int stages=0,swings=0;
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
            {
                var look=Look.Default(1) with {Female=female,Build=build,Hair=8};
                byte[] packed=look.Pack();
                var actor=new Actor(this,1,"Benihime held edge QA",look:look);
                try
                {
                    actor.AttachPressure();
                    var socket=actor.Rig.WeaponSocket;
                    var originalIds=socket.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
                    var originalLayers=Meshes(socket).ToDictionary(m=>m,m=>m.Layers);
                    Need(originalLayers.Count>0,"original sealed weapon fixture");
                    var skeleton=actor.Rig.VisualRoot.GetNode<Skeleton3D>("DeformRig");
                    int bones=skeleton.GetBoneCount();
                    // Warm the actual cached basic strike trail before auditing.
                    actor.BeginStrike(3);
                    for(int f=1;f<=40;f++)actor.Pose(f/60f,1/60f,false);
                    actor.CancelStrike();await Frame();
                    var actorIds=actor.Root.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
                    var originalWeaponFaces=new List<Vector3[]>();
                    var retired=new List<MeshInstance3D>();
                    Node3D Weapon()=>socket.GetChildren().OfType<Node3D>()
                        .Single(n=>!originalIds.Contains(n.GetInstanceId())&&!n.IsQueuedForDeletion());
                    MeshInstance3D Held(Node3D w)=>w.GetChildren().OfType<MeshInstance3D>()
                        .Single(m=>!m.IsQueuedForDeletion());
                    foreach(bool bankai in new[]{false,true,false})
                    {
                        actor.CancelStrike();actor.InAir=false;actor.LocalMotion=Vector3.Zero;
                        actor.WearRelease(new ReleaseVisual(1,school.Motif,school.Pattern,0,Index:index,Bankai:bankai),0);
                        var weapon=Weapon();
                        var blade=Held(weapon);
                        Need(actor.RegaliaFx!.Stage==(bankai?Manifestation.Bankai:Manifestation.Shikai),
                            "actual stage identity changed");
                        actor.AdvanceRelease(.016f);
                        Need(weapon.Visible==bankai,"existing sealed-to-released timing changed");
                        actor.AdvanceRelease(.984f);
                        await Frame();await Frame();
                        Need(weapon.Visible&&weapon.Scale.DistanceTo(Vector3.One)<.002f&&
                            originalLayers.Keys.All(m=>m.Layers==0),"existing fully revealed held replacement");
                        bool avatar=Meshes(actor.Root).Any(m=>m.Name=="Canon_Benihime_Avatar"&&Live(m));
                        Need(avatar==bankai,"actual Kannonbiraki avatar stage changed");
                        if(oldBuild)
                        {
                            Need(blade.Name!="Canon_Benihime_HeldEdge","baseline should be unpatched");
                            if(!bankai)
                            {
                                float max=blade.Mesh!.GetFaces().Where(p=>p.Y>.30f&&p.Y<1.15f)
                                    .Max(p=>Mathf.Abs(p.Z));
                                Need(max>.28f,"actual old large loop baseline");
                                GD.Print($"BENIHIME OLD baseline middle-blade lateral half-width={max:F3}");
                            }
                        }
                        else
                        {
                            var faces=ReadWeapon(blade);
                            Need(originalWeaponFaces.Count==0||originalWeaponFaces[0].SequenceEqual(faces),
                                "same physical blade changed arbitrarily across Bankai/Shikai rewear");
                            originalWeaponFaces.Add(faces);
                            Need(blade.GetParent()==weapon&&weapon.GetParent()==socket,"blade detached from actual weapon joint");
                            float maxMotion=0;
                            Vector3 first=blade.ToGlobal(new(0,1.443f,.106f));
                            foreach(bool aerial in new[]{false,true})
                            {
                                actor.InAir=aerial;actor.BeginStrike(aerial?2:3,aerial:aerial);
                                for(int f=1;f<=40;f++)
                                {
                                    actor.LocalMotion=aerial?new(2,1,1):Vector3.Zero;
                                    actor.Root.Position=new(.021f*f,aerial?.75f:0,-.01f*f);
                                    actor.Root.Rotation=Vector3.Up*(f*.023f);
                                    actor.Pose(f/60f,1/60f,false);actor.AdvanceRelease(1/60f);
                                    Vector3 tip=blade.ToGlobal(new(0,1.443f,.106f));
                                    Need(Finite(tip)&&tip.DistanceTo(socket.ToGlobal(new(0,1.443f,.106f)))<.002f&&
                                        blade.GlobalPosition.DistanceTo(socket.GlobalPosition)<.002f,
                                        "actual animated socket / held edge lost alignment");
                                    maxMotion=Mathf.Max(maxMotion,tip.DistanceTo(first));
                                }
                                actor.CancelStrike();swings++;
                            }
                            Need(maxMotion>.2f,"actual pose failed to move blade");
                            // Same-frame real resculpt uses the same named
                            // owner; old geometry must disappear, not duplicate.
                            actor.RegaliaFx!.Change(.95f);
                            var rebuilt=Held(weapon);
                            Need(rebuilt!=blade&&rebuilt.Name=="Canon_Benihime_HeldEdge"&&
                                ReadWeapon(rebuilt).SequenceEqual(faces)&&blade.IsQueuedForDeletion(),
                                "resculpt duplicated/staled weapon");
                            retired.Add(blade);blade=rebuilt;
                            await Frame();await Frame();
                            Need(!GodotObject.IsInstanceValid(retired.Last()),"old resculpted held edge leaked");
                        }
                        retired.Add(blade);stages++;
                        actor.CancelStrike();actor.InAir=false;actor.LocalMotion=Vector3.Zero;
                        // Leave release on: next stage uses the actual live
                        // rewear path (rather than a fabricated detached prop).
                    }
                    actor.RegaliaFx!.Fold();actor.AdvanceRelease(1);await Frame();await Frame();
                    Need(actor.RegaliaFx==null&&retired.All(n=>!GodotObject.IsInstanceValid(n))&&
                        socket.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet().SetEquals(originalIds)&&
                        originalLayers.All(p=>GodotObject.IsInstanceValid(p.Key)&&p.Key.Layers==p.Value),
                        "retired or folded held geometry / original weapon layer leak");
                    Need(actor.Root.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet().SetEquals(actorIds)&&
                        skeleton.GetBoneCount()==bones&&look.Pack().SequenceEqual(packed),
                        "held weapon changed actor rig/save identity");
                }
                finally{actor.Root.QueueFree();await Frame();await Frame();}
            }
            Need(stages==18&&(oldBuild||swings==36),"all real stage/rig cases complete");
            GD.Print($"BENIHIME HELD EDGE COMPLETE stages={stages} ground/air swings={swings} baseline={oldBuild}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
