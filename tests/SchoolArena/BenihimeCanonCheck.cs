using Godot;
namespace Adventure;

public partial class BenihimeCanonCheck : Node3D
{
    public override async void _Ready()
    {
        try
        {
            int checks=await Exercise();
            GD.Print($"BENIHIME CANON COMPLETE {checks} native stage/cleanup checks");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }

    async Task Frames(int n=2)
    {for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
    static void Need(bool condition,string message)
    {if(!condition)throw new Exception(message);}
    static bool Finite(Vector3 p)=>float.IsFinite(p.X)&&float.IsFinite(p.Y)&&float.IsFinite(p.Z);
    static MeshInstance3D[] Meshes(Node n)=>n.FindChildren("*","MeshInstance3D",true,false)
        .OfType<MeshInstance3D>().Where(m=>m.Mesh!=null).ToArray();
    static int Bones(Actor actor)=>actor.Rig.VisualRoot.GetNode<Skeleton3D>("DeformRig").GetBoneCount();

    static int Geometry(MeshInstance3D part)
    {
        Need(part.Mesh!=null&&part.Mesh.GetSurfaceCount()==1,"Missing/extra surface "+part.Name);
        using var data=part.Mesh!.SurfaceGetArrays(0);
        var v=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var ix=data[(int)Mesh.ArrayType.Index].AsInt32Array();
        var colors=data[(int)Mesh.ArrayType.Color].AsColorArray();
        Need(v.Length>=8&&v.Length<=1800&&v.All(Finite),"Bad vertices "+part.Name);
        Need(ix.Length%3==0&&ix.Length>=24&&ix.All(i=>i>=0&&i<v.Length),"Bad triangles "+part.Name);
        Need(colors.Length==v.Length&&colors.All(c=>float.IsFinite(c.R+c.G+c.B+c.A)),"Bad color "+part.Name);
        Need(part.MaterialOverride is StandardMaterial3D {VertexColorUseAsAlbedo:true},"Missing ink geometry material");
        return ix.Length/3;
    }

    async Task<int> Exercise()
    {
        int iSchool=Array.FindIndex(SchoolCatalog.Routes[1],s=>s.Name=="Red Loom");
        Need(iSchool>=0,"Red Loom not catalogued");
        var school=SchoolCatalog.Routes[1][iSchool];
        int passes=0;
        foreach(bool female in new[]{false,true})
        {
            var look=Look.Default(1) with {Hair=8,Female=female,Build=Look.Broad};
            var actor=new Actor(this,1,"Benihime QA",look:look);
            try
            {
                actor.AttachPressure();
                // Warm the ordinary actor's cached strike ribbon before
                // identity baselining, as proven by the v15 fixture.
                var before=actor.Root.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
                actor.BeginStrike(3);
                for(int f=1;f<=40;f++)actor.Pose(f/60f,1/60f,false);
                actor.CancelStrike();await Frames();
                var extra=actor.Root.GetChildren().Where(n=>!before.Contains(n.GetInstanceId())).ToArray();
                Need(extra.Length==1&&extra[0] is MeshInstance3D{TopLevel:true,Mesh:ImmediateMesh},"Unexpected warm allocations");
                var trail=(MeshInstance3D)extra[0];
                Need(trail.Mesh!.GetSurfaceCount()==0,"Warm trail not empty");
                Need(before.All(id=>actor.Root.GetChildren().Any(n=>n.GetInstanceId()==id)),"Warm lost old actor child");
                var baseline=actor.Root.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
                int bones=Bones(actor);
                byte[] packed=look.Pack();
                var skins=Meshes(actor.Root).Where(m=>m.Skin!=null).ToDictionary(m=>m,m=>m.Skin);
                var socket=actor.Rig.WeaponSocket;
                var originals=Meshes(socket).Where(m=>!actor.BowString(m)).ToDictionary(m=>m,m=>m.Layers);
                Need(originals.Count>0,"No original blade");
                int? shikaiHash=null;
                foreach(bool bankai in new[]{false,true,false})
                {
                    actor.WearRelease(new ReleaseVisual(1,school.Motif,school.Pattern,0,Index:iSchool,Bankai:bankai),0);
                    actor.AdvanceRelease(.016f);
                    var manifest=actor.Root.GetNode<Node3D>("Manifestation");
                    var weapon=socket.GetNode<Node3D>("SpiritEdge");
                    MeshInstance3D? avatar=manifest.GetNodeOrNull<MeshInstance3D>("Canon_Benihime_Avatar");
                    Need((avatar!=null)==bankai,"Avatar leaked into Shikai or missing Bankai");
                    if(!bankai)
                    {
                        // Exact same Shikai mesh geometry before and after Bankai.
                        actor.AdvanceRelease(1f);
                        Need(weapon.Visible&&manifest.GetChildCount()>1,"Missing preexisting Shikai art");
                        var hash=new HashCode();
                        foreach(var part in Meshes(manifest).Concat(Meshes(weapon)))
                        {
                            // Pressure may have a non-ArrayMesh pipeline; hash
                            // actual released geometry only, not shader state.
                            if(part.Mesh is not ArrayMesh mesh)continue;
                            foreach(var v in mesh.GetFaces())hash.Add(v.Snapped(Vector3.One*.0001f));
                        }
                        int value=hash.ToHashCode();
                        if(shikaiHash.HasValue)Need(value==shikaiHash.Value,"Shikai geometry changed after Bankai");
                        else shikaiHash=value;
                    }
                    else
                    {
                        var body=avatar!;
                        Need(body.GetParent()==manifest&&manifest.GetChildCount()==2,"Wrong avatar ownership/root count");
                        Need(body.Scale.Length()<.2f,"Avatar should initially be gathered");
                        actor.AdvanceRelease(.984f);float clock=1f;
                        Need(weapon.Visible&&body.Scale.IsEqualApprox(Vector3.One),"Avatar failed to unfold");
                        Need(originals.Keys.All(m=>m.Layers==0),"Old blade not masked");
                        var left=body.GetNode<Node3D>("Benihime_LeftSleeve");
                        var right=body.GetNode<Node3D>("Benihime_RightSleeve");
                        var lPalm=left.GetNode<Node3D>("PalmPivot");
                        var rPalm=right.GetNode<Node3D>("PalmPivot");
                        var all=Meshes(body).Prepend(body).ToArray();
                        Need(all.Length==5,"Expected body/two sleeves/two hands");
                        Need(body.FindChildren("*","CollisionObject3D",true,false).Count==0&&
                            body.FindChildren("*","CollisionShape3D",true,false).Count==0,
                            "Benihime is accidentally a combat body");
                        int tris=all.Sum(Geometry);
                        Need(tris>=1000&&tris<=5000,"Benihime triangle budget "+tris);
                        var bounds=body.GetAabb();
                        Need(bounds.End.Y>=3.0f&&bounds.Position.Y<.31f&&bounds.Size.X>.8f,
                            "Missing giant body/robe silhouette");
                        foreach(var palm in new[]{lPalm,rPalm})
                        {
                            var hand=palm.GetNode<MeshInstance3D>("StitchedHand");
                            Need(hand.GetAabb().Size.Y>.36f&&hand.GetAabb().Size.X>.26f,"Hand lost fingers/thumb");
                            using var d=hand.Mesh!.SurfaceGetArrays(0);
                            var colors=d[(int)Mesh.ArrayType.Color].AsColorArray();
                            Need(colors.Any(c=>c.R>.7f&&c.G>.6f)&&colors.Any(c=>c.R<.6f&&c.G<.35f),
                                "Hand lost pale fingers/dark stitching");
                        }
                        float maxJointChange=0,maxSleeveChange=0;
                        var initialJoint=actor.Rig.RightArmPivot.Rotation;
                        var initialSleeve=right.Rotation;
                        for(int phase=0;phase<3;phase++)
                        {
                            actor.Root.Position=new(.6f+phase*.41f,phase==2?.73f:0,-.4f+phase*.2f);
                            actor.Root.Rotation=Vector3.Up*(.45f+phase*.62f);
                            if(phase==0){actor.LocalMotion=new(3,0,2);}
                            if(phase==1){actor.LocalMotion=Vector3.Zero;actor.BeginStrike(3);}
                            if(phase==2){actor.InAir=true;actor.BeginStrike(2,aerial:true);}
                            for(int f=0;f<16;f++)
                            {
                                const float dt=1/60f;
                                actor.Pose(clock,dt,phase==0);actor.AdvanceRelease(dt);clock+=dt;
                                Need(Finite(body.GlobalPosition)&&
                                    body.GlobalPosition.DistanceTo(actor.Root.ToGlobal(body.Position))<.002f&&
                                    body.Position.X>1.2f&&body.Position.Z>.35f,
                                    "Avatar left actor side/flight anchor");
                                void Attached(Node3D sleeve,Node3D palm,Node3D joint,int s)
                                {
                                    float pitch=Mathf.Clamp(joint.Rotation.X,-1,1);
                                    float roll=Mathf.Clamp(joint.Rotation.Z,-1,1);
                                    float wave=Mathf.Sin(clock*2.2f+s*.38f);
                                    var expected=new Vector3(-.13f+.20f*pitch+.06f*wave,
                                        s*.05f,s*(.13f+.06f*wave)+.10f*roll);
                                    Need(sleeve.Rotation.DistanceTo(expected)<.002f,"Shoulder cue lag "+s);
                                    Need(palm.GlobalPosition.DistanceTo(sleeve.ToGlobal(palm.Position))<.002f&&
                                        palm.Rotation.X>=-.15f&&palm.Rotation.X<=.36f,
                                        "Detached/unbounded articulated hand "+s);
                                }
                                Attached(left,lPalm,actor.Rig.LeftArmPivot,-1);
                                Attached(right,rPalm,actor.Rig.RightArmPivot,1);
                                maxJointChange=Mathf.Max(maxJointChange,actor.Rig.RightArmPivot.Rotation.DistanceTo(initialJoint));
                                maxSleeveChange=Mathf.Max(maxSleeveChange,right.Rotation.DistanceTo(initialSleeve));
                                Need(Bones(actor)==bones&&body.Scale.X<=1.02f,"Skeleton mutated or avatar exceeded scale cap");
                            }
                        }
                        Need(maxJointChange>.12f&&maxSleeveChange>.06f,"Real joint motion did not produce articulated avatar motion");
                        // Capture descendants to prove entire new subtree dies.
                        actor.CancelStrike();actor.InAir=false;actor.LocalMotion=Vector3.Zero;
                        actor.RegaliaFx!.Fold();actor.AdvanceRelease(.40f);
                        Need(body.Scale.X<.30f,"Avatar failed to fold");
                        actor.AdvanceRelease(.60f);await Frames();
                        Need(!GodotObject.IsInstanceValid(body)&&all.All(n=>!GodotObject.IsInstanceValid(n))&&
                            !GodotObject.IsInstanceValid(left)&&!GodotObject.IsInstanceValid(right)&&
                            !GodotObject.IsInstanceValid(lPalm)&&!GodotObject.IsInstanceValid(rPalm),
                            "Benihime subtree leaked");
                        GD.Print($"BENIHIME MOTION PASS female={female} triangles={tris} shoulder={maxJointChange:F3} sleeve={maxSleeveChange:F3}");
                    }
                    if(!bankai){actor.RegaliaFx!.Fold();actor.AdvanceRelease(1);await Frames();}
                    Need(actor.RegaliaFx==null&&!actor.Root.HasNode("Manifestation")&&!socket.HasNode("SpiritEdge")&&
                        !GodotObject.IsInstanceValid(manifest)&&!GodotObject.IsInstanceValid(weapon),"Release leaked");
                    Need(baseline.SetEquals(actor.Root.GetChildren().Select(n=>n.GetInstanceId()))&&
                        GodotObject.IsInstanceValid(trail)&&trail.Mesh!.GetSurfaceCount()==0,
                        "Root identity/normal strike cache cleanup");
                    Need(originals.All(p=>GodotObject.IsInstanceValid(p.Key)&&p.Key.Layers==p.Value),"Blade layer restore");
                    Need(skins.All(p=>GodotObject.IsInstanceValid(p.Key)&&p.Key.Skin==p.Value),"Skin mutation");
                    Need(Bones(actor)==bones&&look.Pack().SequenceEqual(packed),"Skeleton/save changed");
                    GD.Print($"BENIHIME STAGE PASS bankai={bankai} female={female}");
                    passes++;
                }
            }
            finally{actor.Root.QueueFree();await Frames();}
        }
        Need(passes==6,"Wrong stage count");
        return passes;
    }
}
