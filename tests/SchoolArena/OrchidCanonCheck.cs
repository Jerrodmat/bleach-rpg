using Godot;
namespace Adventure;

public partial class OrchidCanonCheck : Node3D
{
    public override async void _Ready()
    {
        try
        {
            int n=await Check();
            GD.Print($"ORCHID CANON COMPLETE {n} native stage/transition checks");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }

    async Task Frames(int n=2)
    {for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
    async Task Wait(float s)=>await ToSignal(GetTree().CreateTimer(s),SceneTreeTimer.SignalName.Timeout);
    static void Need(bool ok,string msg){if(!ok)throw new Exception(msg);}
    static bool Finite(Vector3 v)=>float.IsFinite(v.X)&&float.IsFinite(v.Y)&&float.IsFinite(v.Z);
    static MeshInstance3D[] Meshes(Node n)=>n.FindChildren("*","MeshInstance3D",true,false)
        .OfType<MeshInstance3D>().Where(m=>m.Mesh!=null).ToArray();
    static int Bones(Actor a)=>a.Rig.VisualRoot.GetNode<Skeleton3D>("DeformRig").GetBoneCount();

    static float Alpha(MeshInstance3D part)=>((StandardMaterial3D)part.MaterialOverride).AlbedoColor.A;
    static (Vector3[] V,Vector2[] Kind,Vector2[] Group,Color[] C) Data(MeshInstance3D mesh)
    {
        Need(mesh.Mesh!=null&&mesh.Mesh.GetSurfaceCount()==1,"Missing single authored mesh");
        using var a=mesh.Mesh!.SurfaceGetArrays(0);
        var v=a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var k=a[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        var group=a[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        var c=a[(int)Mesh.ArrayType.Color].AsColorArray();
        Need(v.Length%3==0&&v.Length==k.Length&&v.Length==group.Length&&v.Length==c.Length&&v.All(Finite),
            "Bad Orchid stage mesh data");
        for(int i=0;i<v.Length;i+=3)
            Need((v[i+1]-v[i]).Cross(v[i+2]-v[i]).LengthSquared()>1e-15f,"Degenerate Orchid art facet");
        return(v,k,group,c);
    }

    static void TransitionGeometry(MeshInstance3D transient,MeshInstance3D left,MeshInstance3D right)
    {
        var world=Data(transient);
        const int blades=16,frags=5;
        Need(world.V.Length==16*24+16*5*6,"Duplicate/missing transition triangles");
        for(int rank=0;rank<blades;rank++)
        {
            var sword=Enumerable.Range(0,world.V.Length).Where(i=>world.Kind[i].X<.5f&&
                Mathf.Abs(world.Group[i].X-rank)<.001f).ToArray();
            Need(sword.Length==24,"Rank missing true geometry "+rank);
            float x=(rank<8?-1:1)*1.48f,z=(rank%8-3.5f)*.46f;
            Need(sword.All(i=>Mathf.Abs(world.V[i].X-x)<.15f&&Mathf.Abs(world.V[i].Z-z)<.06f)&&
                sword.Max(i=>world.V[i].Y)>2.45f&&sword.Min(i=>world.V[i].Y)<.2f&&
                sword.Max(i=>world.V[i].Y)<2.75f,"Rank geometry size/column incorrect");
            for(int p=0;p<frags;p++)
            {
                var petals=Enumerable.Range(0,world.V.Length).Where(i=>world.Kind[i].X>.5f&&
                    Mathf.Abs(world.Group[i].X-rank)<.001f&&Mathf.Abs(world.Group[i].Y-p)<.001f).ToArray();
                Need(petals.Length==6&&petals.All(i=>world.V[i].DistanceTo(OrchidBankaiArt.StreamCenter(rank,p))<.17f),
                    "Each rank lost its own fragment destination "+rank+"/"+p);
            }
        }
        for(int lane=0;lane<2;lane++)
        {
            var stream=Data(lane==0?left:right);
            var ids=Enumerable.Range(0,world.V.Length).Where(i=>world.Kind[i].X>.5f&&
                world.Group[i].X>=lane*8&&world.Group[i].X<(lane+1)*8).ToArray();
            Need(ids.Length==240&&stream.V.Length==ids.Length,"Persistent stream count drifted");
            for(int j=0;j<ids.Length;j++)
            {
                int k=ids[j];
                Need(stream.V[j].DistanceTo(world.V[k])<.0001f&&
                    stream.Group[j].DistanceTo(world.Group[k])<.0001f&&stream.C[j].IsEqualApprox(world.C[k]),
                    "Persistent geometry is not same transient fragment destination");
            }
        }
    }

    async Task<int> Check()
    {
        int index=Array.FindIndex(SchoolCatalog.Routes[1],s=>s.Name=="Orchid Rain");
        Need(index>=0,"Orchid Rain not catalogued");
        var school=SchoolCatalog.Routes[1][index];
        var world=new Node3D();AddChild(world);
        int passes=0;
        foreach(bool female in new[]{false,true})
        {
            var look=Look.Default(1) with {Hair=8,Female=female,Build=Look.Broad};
            var actor=new Actor(this,1,"Orchid QA",look:look);
            try
            {
                actor.AttachPressure();
                var pre=actor.Root.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
                actor.BeginStrike(3);
                for(int f=1;f<=40;f++)actor.Pose(f/60f,1/60f,false);
                actor.CancelStrike();await Frames();
                var extra=actor.Root.GetChildren().Where(n=>!pre.Contains(n.GetInstanceId())).ToArray();
                Need(extra.Length==1&&extra[0] is MeshInstance3D{TopLevel:true,Mesh:ImmediateMesh},"Unexpected actor cache");
                var trail=(MeshInstance3D)extra[0];
                Need(trail.Mesh!.GetSurfaceCount()==0&&pre.All(id=>actor.Root.GetChildren().Any(n=>n.GetInstanceId()==id)),
                    "Original actor nodes or strike cache unexpected");
                var baseline=actor.Root.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
                int bones=Bones(actor);byte[] packed=look.Pack();
                var skins=Meshes(actor.Root).Where(m=>m.Skin!=null).ToDictionary(m=>m,m=>m.Skin);
                var socket=actor.Rig.WeaponSocket;
                var originals=Meshes(socket).Where(m=>!actor.BowString(m)).ToDictionary(m=>m,m=>m.Layers);
                Need(originals.Count>0,"No original weapon");
                foreach(bool bankai in new[]{false,true,false})
                {
                    actor.Root.Position=Vector3.Zero;actor.Root.Rotation=Vector3.Zero;
                    actor.WearRelease(new ReleaseVisual(1,school.Motif,school.Pattern,0,Index:index,Bankai:bankai),0);
                    var manifest=actor.Root.GetNode<Node3D>("Manifestation");
                    var weapon=socket.GetNode<Node3D>("SpiritEdge");
                    var left=manifest.GetNodeOrNull<MeshInstance3D>("Canon_Kageyoshi_LeftStream");
                    var right=manifest.GetNodeOrNull<MeshInstance3D>("Canon_Kageyoshi_RightStream");
                    Need(manifest.GetChildCount()==3&&weapon.GetChildCount()==1&&
                        (left!=null)==bankai&&(right!=null)==bankai,
                        "Duplicate/missing root formation or wrong stage");
                    Need(world.GetChildCount()==0,"Old world cast already leaked");
                    // Actual school activation entry point (not direct
                    // custom shader constructor), same as gameplay.
                    SchoolSignatures.Draw(world,school.Name,actor.Pos,actor.Pos,Vector3.Forward,Vector3.Back,0,true,bankai);
                    var activation=world.GetChildren().OfType<MeshInstance3D>().ToArray();
                    Need(activation.Length==(bankai?1:2),"Duplicate/lost world activation ownership");
                    if(bankai)
                    {
                        var l=left!;var r=right!;
                        var transient=activation.Single();
                        Need(transient.Name=="OrchidRankToPetals"&&transient.MaterialOverride is ShaderMaterial,
                            "Wrong Bankai world activation");
                        var mat=(ShaderMaterial)transient.MaterialOverride;
                        TransitionGeometry(transient,l,r);
                        Need(!l.Visible&&!r.Visible&&Alpha(l)<.001f&&Alpha(r)<.001f&&
                            mat.GetShaderParameter("phase").AsSingle()<.015f,
                            "Persistent swarm began before ranks");
                        // Actual native material phase is advanced only by
                        // the production SceneTree tween. Advance actual
                        // actor release clock to the accompanying checkpoint.
                        await Wait(.18f);actor.AdvanceRelease(.18f);
                        float p1=mat.GetShaderParameter("phase").AsSingle();
                        Need(GodotObject.IsInstanceValid(transient)&&p1>.10f&&p1<.45f&&!l.Visible&&!r.Visible,
                            "Rank rise checkpoint not isolated from persistent petal streams");
                        await Wait(.24f);actor.AdvanceRelease(.24f);
                        float p2=mat.GetShaderParameter("phase").AsSingle();
                        Need(GodotObject.IsInstanceValid(transient)&&p2>p1+.15f&&p2<.78f&&!l.Visible&&!r.Visible,
                            "Rank scatter checkpoint not isolated");
                        await Wait(.32f);actor.AdvanceRelease(.32f);
                        Need(GodotObject.IsInstanceValid(transient),"Transient died before handoff");
                        float p3=mat.GetShaderParameter("phase").AsSingle();
                        Need(p3>p2+.20f&&p3<1f&&l.Visible&&r.Visible&&Alpha(l)>.08f&&Alpha(l)<.65f&&
                            Mathf.Abs(Alpha(l)-Alpha(r))<.002f&&l.Rotation.Length()<.002f&&r.Rotation.Length()<.002f,
                            "Handoff lacks timed overlap/identical final formation");
                        await Wait(.27f);actor.AdvanceRelease(.27f);await Frames();
                        Need(!GodotObject.IsInstanceValid(transient)&&Alpha(l)>.995f&&Alpha(r)>.995f,
                            "Transition not cleaned or persistent stream not fully handed off");
                        float a0=l.Rotation.Y;
                        actor.Root.Position=new(.47f,.72f,-.38f);actor.Root.Rotation=Vector3.Up*.61f;
                        actor.InAir=true;actor.BeginStrike(2,aerial:true);
                        for(int f=0;f<18;f++)
                        {
                            actor.Pose(2+f/60f,1/60f,false);actor.AdvanceRelease(1/60f);
                            Need(l.GlobalPosition.DistanceTo(actor.Root.GlobalPosition)<.002f&&
                                r.GlobalPosition.DistanceTo(actor.Root.GlobalPosition)<.002f,
                                "Organized petals detached during real flight motion");
                        }
                        Need(Mathf.Abs(l.Rotation.Y-a0)>.06f&&l.Rotation.Y<0&&r.Rotation.Y>0,
                            "Persistent streams not independently moving after handoff");
                        GD.Print($"ORCHID HANDOFF PASS female={female} phase={p1:F3}/{p2:F3}/{p3:F3} 16 ranks -> 80 identical fragments");
                    }
                    else
                    {
                        Need(world.GetNodeOrNull("OrchidRankToPetals")==null,"Bankai transition leaked into Shikai");
                        actor.AdvanceRelease(1f);await Wait(1.15f);await Frames();
                        Need(activation.All(n=>!GodotObject.IsInstanceValid(n)),"Ordinary Shikai activation leak");
                    }
                    actor.CancelStrike();actor.InAir=false;actor.LocalMotion=Vector3.Zero;
                    // Normal skill route for both stages still emits the
                    // original ordinary signature plus accent. No extra
                    // release-only ranks in combat casts.
                    SchoolSignatures.Draw(world,school.Name,actor.Pos,actor.Pos+Vector3.Forward*5,
                        Vector3.Forward,Vector3.Back,0,false,bankai,true);
                    var cast=world.GetChildren().OfType<MeshInstance3D>().ToArray();
                    Need(cast.Length==2&&world.GetNodeOrNull("OrchidRankToPetals")==null,"Normal cast ownership changed");
                    await Wait(1.05f);await Frames();
                    Need(cast.All(n=>!GodotObject.IsInstanceValid(n)),"Normal world cast leaked");
                    Need(originals.Keys.All(m=>m.Layers==0),"Sealed weapon not masked");
                    actor.RegaliaFx!.Fold();actor.AdvanceRelease(.42f);
                    if(bankai)Need(!left!.Visible&&!right!.Visible&&Alpha(left)<.002f&&Alpha(right)<.002f,
                        "Persistent stream failed to disappear on fold");
                    actor.AdvanceRelease(.60f);await Frames();
                    Need(actor.RegaliaFx==null&&!GodotObject.IsInstanceValid(manifest)&&!GodotObject.IsInstanceValid(weapon)&&
                        (!bankai||!GodotObject.IsInstanceValid(left)&&!GodotObject.IsInstanceValid(right)),
                        "Orchid persistent stage leaked");
                    Need(baseline.SetEquals(actor.Root.GetChildren().Select(n=>n.GetInstanceId()))&&
                        GodotObject.IsInstanceValid(trail)&&trail.Mesh!.GetSurfaceCount()==0&&world.GetChildCount()==0,
                        "Actor/cache/world identity changed");
                    Need(originals.All(p=>GodotObject.IsInstanceValid(p.Key)&&p.Key.Layers==p.Value)&&
                        skins.All(p=>GodotObject.IsInstanceValid(p.Key)&&p.Key.Skin==p.Value)&&
                        Bones(actor)==bones&&look.Pack().SequenceEqual(packed),"Skin/weapon/save changed");
                    GD.Print($"ORCHID STAGE PASS bankai={bankai} female={female}");
                    passes++;
                }
            }
            finally{actor.Root.QueueFree();await Frames();}
        }
        return passes;
    }
}
