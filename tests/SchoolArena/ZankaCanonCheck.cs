using Godot;
namespace Adventure;

public partial class ZankaCanonCheck : Node3D
{
    public override async void _Ready()
    {
        try
        {
            int n=await Exercise();
            GD.Print($"ZANKA CANON COMPLETE {n} native stage/cleanup checks");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }

    async Task Frames(int n=2)
    {for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
    static void Need(bool ok,string msg){if(!ok)throw new Exception(msg);}
    static bool Finite(Vector3 p)=>float.IsFinite(p.X)&&float.IsFinite(p.Y)&&float.IsFinite(p.Z);
    static MeshInstance3D[] Meshes(Node n)=>n.FindChildren("*","MeshInstance3D",true,false)
        .OfType<MeshInstance3D>().Where(m=>m.Mesh!=null).ToArray();
    static int Bones(Actor actor)=>actor.Rig.VisualRoot.GetNode<Skeleton3D>("DeformRig").GetBoneCount();

    static void SameTransform(Node3D a,Node3D b)
    {
        var x=a.GlobalTransform;var y=b.GlobalTransform;
        Need(Finite(x.Origin)&&x.Origin.DistanceTo(y.Origin)<.002f&&
            x.Basis.X.DistanceTo(y.Basis.X)<.002f&&x.Basis.Y.DistanceTo(y.Basis.Y)<.002f&&
            x.Basis.Z.DistanceTo(y.Basis.Z)<.002f,"Socket/root mounting lag "+a.Name);
    }

    static (int Triangles,float Width) CheckBlade(MeshInstance3D blade)
    {
        Need(blade.Mesh!=null&&blade.Mesh.GetSurfaceCount()==1,"Missing charred surface");
        using var d=blade.Mesh!.SurfaceGetArrays(0);
        var v=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var ix=d[(int)Mesh.ArrayType.Index].AsInt32Array();
        var c=d[(int)Mesh.ArrayType.Color].AsColorArray();
        Need(v.Length>=250&&v.Length<=400&&v.All(Finite)&&
            ix.Length%3==0&&ix.Length>=600&&ix.Length<=1200&&ix.All(i=>i>=0&&i<v.Length)&&
            c.Length==v.Length&&c.All(x=>float.IsFinite(x.R+x.G+x.B+x.A)),
            "Invalid charred indexed geometry");
        for(int i=0;i<ix.Length;i+=3)
        {
            var a=v[ix[i]];var b=v[ix[i+1]];var e=v[ix[i+2]];
            Need((b-a).Cross(e-a).LengthSquared()>1e-15f,"Degenerate charred facet at "+i/3);
        }
        var box=blade.GetAabb();
        Need(box.End.Y>=1.45f&&box.End.Y<1.50f&&box.Position.Y>.13f&&
            box.Size.Z<.26f&&box.Size.X<.05f,"Charred edge no longer a condensed katana");
        // Detect actual silhouette notches from mesh positions, not colors.
        // 15 six-vertex cross sections precede dark scar detail vertices.
        float Width(int r)
        {
            var z=v.Skip(r*6).Take(6).Select(p=>p.Z).ToArray();
            return z.Max()-z.Min();
        }
        Need(Width(3)<Mathf.Min(Width(2),Width(4))*.90f&&
            Width(7)<Mathf.Min(Width(6),Width(8))*.90f,
            "Burnt-edge notches missing; blade is just a recolor");
        Need(c.Count(x=>Mathf.Max(x.R,Mathf.Max(x.G,x.B))<.26f)>.75f*c.Length&&
            c.Count(x=>Mathf.Max(x.R,Mathf.Max(x.G,x.B))>.55f)<.08f*c.Length,
            "Too much bright persistent heat");
        Need(blade.MaterialOverride is StandardMaterial3D{
            VertexColorUseAsAlbedo:true,ShadingMode:BaseMaterial3D.ShadingModeEnum.Unshaded,
            EmissionEnabled:false},"Blade gained an emissive flame material");
        // Both sides contain real fracture/char surface detail.
        Need(v.Skip(90).Any(p=>p.X>.01f)&&v.Skip(90).Any(p=>p.X<-.01f),
            "Missing opposite face fracture geometry");
        return (ix.Length/3,box.Size.Z);
    }

    // Real solid meshes, not a palette-only model. The shader mesh is
    // persistent with the held Shikai and not present in actual Bankai.
    static Vector3[] CheckClosed(MeshInstance3D part,int verts,int indices)
    {
        Need(part.Mesh!=null&&part.Mesh.GetSurfaceCount()==1&&part.VisibilityRangeEnd==48,"Wrong Shikai surface owner");
        using var d=part.Mesh!.SurfaceGetArrays(0);
        var v=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var ix=d[(int)Mesh.ArrayType.Index].AsInt32Array();
        var c=d[(int)Mesh.ArrayType.Color].AsColorArray();
        var uv=d[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        Need(v.Length==verts&&ix.Length==indices&&c.Length==v.Length&&uv.Length==v.Length&&v.All(Finite)&&
            ix.All(i=>i>=0&&i<v.Length),"Wrong Shikai bounded geometry");
        var counts=new Dictionary<(int,int),int>();
        void E(int a,int b)
        {
            var k=(Math.Min(a,b),Math.Max(a,b));counts[k]=counts.GetValueOrDefault(k)+1;
        }
        for(int i=0;i<ix.Length;i+=3)
        {
            int a=ix[i],b=ix[i+1],e=ix[i+2];
            Need((v[b]-v[a]).Cross(v[e]-v[a]).LengthSquared()>1e-15f,"Degenerate flame or sword facet");
            E(a,b);E(b,e);E(e,a);
        }
        Need(counts.Values.All(n=>n==2),"Open Shikai flame/sword component");
        return v;
    }

    static void CheckShikai(MeshInstance3D steel,MeshInstance3D flame,MeshInstance3D wake)
    {
        var v=CheckClosed(steel,324,1836);
        var f=CheckClosed(flame,378,2160);var w=CheckClosed(wake,180,1008);
        var bounds=steel.GetAabb();var fire=flame.GetAabb();var bed=wake.GetAabb();
        Need(bounds.End.Y>1.44f&&bounds.End.Y<1.45f&&bounds.Size.Z<.31f&&
            bounds.Position.Y<-.41f&&v.Take(54).Max(p=>p.Z)<.132f,
            "Katana is not the slender real curved edge");
        Need(v.Take(54).Any(p=>p.DistanceTo(new Vector3(0,1.443f,.109f))<.002f),
            "Held blade tip diverged from existing trace");
        Need(fire.Position.Y>=.159f&&fire.End.Y>1.68f&&fire.End.Y<1.72f&&
            fire.Size.X>.52f&&fire.Size.Z>.56f&&fire.Size.X<.65f&&fire.Size.Z<.65f,
            "Physical flame envelope is missing or oversized");
        Need(bed.Position.Y>.05f&&bed.End.Y<.40f&&bed.Size.X<1.24f&&bed.Size.Z<1.24f,
            "Local ember bed grew into fake damage area");
        Need(steel.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,EmissionEnabled:false},
            "Solid steel should be distinct from luminous flux");
        foreach(var (part,n,flutter) in new[]{(flame,54,.045f),(wake,36,.026f)})
        {
            var mat=part.MaterialOverride as ShaderMaterial;
            Need(mat!=null&&mat.Shader!.Code.Contains("TIME*10.")&&mat.Shader.Code.Contains("smoothstep(.03,.78,rise)")&&
                Mathf.Abs(mat.GetShaderParameter("flutter").AsSingle()-flutter)<.0001f,
                "Persistent flame shader is not bounded and time driven");
            using var d=part.Mesh!.SurfaceGetArrays(0);
            var raw=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var uv=d[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var c=d[(int)Mesh.ArrayType.Color].AsColorArray();
            Need(uv.Count(q=>q.X<.001f)==n&&uv.Count(q=>q.X>.999f)==n&&
                c.Any(q=>q.R>.85f&&q.G>.60f)&&c.Any(q=>q.R>.70f&&q.G<.35f)&&
                c.All(q=>q.A>0&&q.A<.85f),"flame foot/stream gradient missing");
            if(part==flame)
                for(int i=0;i<raw.Length;i++)if(uv[i].X<.001f)
                {
                    var p=raw[i];
                    float t=Mathf.Clamp((p.Y-.15f)/1.28f,0,1);
                    Need(new Vector2(p.X,p.Z-.106f*t*t).Length()<.065f,"flame base floats away from actual blade");
                }
        }
        Need(f.Length==378&&w.Length==180,"native flame budget");
    }

    async Task<int> Exercise()
    {
        int index=Array.FindIndex(SchoolCatalog.Routes[1],s=>s.Name=="Ember Compass");
        Need(index>=0,"Missing Ember Compass");
        var school=SchoolCatalog.Routes[1][index];
        bool oldBuild=OS.GetCmdlineUserArgs().Contains("--ryujin-old");
        int passes=0;
        foreach(bool female in new[]{false,true})foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
        {
            var look=Look.Default(1) with {Hair=8,Build=build,Female=female};
            var actor=new Actor(this,1,"Zanka QA",look:look);
            try
            {
                actor.AttachPressure();
                // Actor's ordinary ribbon is an intentionally retained lazy
                // ImmediateMesh. Warm and verify it, then baseline identity.
                var baseIds=actor.Root.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
                actor.BeginStrike(3);
                for(int frame=1;frame<=40;frame++)actor.Pose(frame/60f,1/60f,false);
                actor.CancelStrike();await Frames();
                var extra=actor.Root.GetChildren().Where(n=>!baseIds.Contains(n.GetInstanceId())).ToArray();
                Need(extra.Length==1&&extra[0] is MeshInstance3D{TopLevel:true,Mesh:ImmediateMesh},
                    "Unexpected warm-up node");
                var trail=(MeshInstance3D)extra[0];
                Need(trail.Mesh!.GetSurfaceCount()==0&&
                    baseIds.All(id=>actor.Root.GetChildren().Any(n=>n.GetInstanceId()==id)),
                    "Normal trail not empty or actor node lost");
                var baseline=actor.Root.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
                var socket=actor.Rig.WeaponSocket;
                var originals=Meshes(socket).Where(m=>!actor.BowString(m)).ToDictionary(m=>m,m=>m.Layers);
                Need(originals.Count>0,"No old socket meshes");
                int bones=Bones(actor);
                byte[] packed=look.Pack();
                var skins=Meshes(actor.Root).Where(m=>m.Skin!=null).ToDictionary(m=>m,m=>m.Skin);
                int? shikaiHash=null;
                foreach(bool bankai in new[]{false,true,false})
                {
                    actor.WearRelease(new ReleaseVisual(1,school.Motif,school.Pattern,0,Index:index,Bankai:bankai),1f);
                    actor.AdvanceRelease(.016f);
                    var manifest=actor.Root.GetNode<Node3D>("Manifestation");
                    var weapon=socket.GetNode<Node3D>("SpiritEdge");
                    var blade=weapon.GetNodeOrNull<MeshInstance3D>("Canon_Zanka_CharredEdge");
                    var ash=manifest.GetNodeOrNull<MeshInstance3D>("Canon_Zanka_QuietAsh");
                    Need((blade!=null)==bankai&&(ash!=null)==bankai,"Charred props wrong stage");
                    var shikaiSteel=weapon.GetNodeOrNull<MeshInstance3D>("Canon_Ryujin_Katana");
                    var shikaiFire=weapon.GetNodeOrNull<MeshInstance3D>("Canon_Ryujin_LivingFlame");
                    var shikaiWake=manifest.GetNodeOrNull<MeshInstance3D>("Canon_Ryujin_EmberBed");
                    bool living=!bankai&&!oldBuild;
                    Need((shikaiSteel!=null)==living&&(shikaiFire!=null)==living&&(shikaiWake!=null)==living,
                        "Shikai flames retained in charred Bankai or missing in actual Shikai");
                    Need(manifest.GetChildCount()==2,"Unexpected persistent root effects");
                    Need(weapon.GetChildCount()==(bankai||living?2:1)&&weapon.Visible,"Wrong released weapon geometry");
                    Need(originals.Keys.All(m=>m.Layers==0),"Original blade not masked");
                    if(!bankai)
                    {
                        // Fingerprint actual Shikai geometry before/after
                        // Bankai. Root first child is shared pressure.
                        var hash=new HashCode();
                        if(oldBuild)
                        {
                            var shikai=weapon.GetChild<MeshInstance3D>(0);
                            Need(shikai.GetAabb().Size.Z>.35f,"Actual larger original Shikai geometry");
                            using var arr=shikai.Mesh!.SurfaceGetArrays(0);
                            Need(arr[(int)Mesh.ArrayType.Color].AsColorArray().Any(x=>x.R>.65f&&x.R>x.B+.25f),
                                "Original hot color treatment missing");
                            Need(shikai.MaterialOverride is StandardMaterial3D,"old generic static Shikai did not match");
                            GD.Print($"RYUJIN OLD baseline static wide blade={shikai.GetAabb().Size.Z:F3} m, no mounted living flame");
                            foreach(var part in new[]{shikai,manifest.GetChild<MeshInstance3D>(1)})
                                foreach(var p in part.Mesh.GetFaces())hash.Add(p.Snapped(Vector3.One*.0001f));
                        }
                        else
                        {
                            CheckShikai(shikaiSteel!,shikaiFire!,shikaiWake!);
                            foreach(var part in new[]{shikaiSteel!,shikaiFire!,shikaiWake!})
                                foreach(var p in part.Mesh.GetFaces())hash.Add(p.Snapped(Vector3.One*.0001f));
                            var start=shikaiSteel!.ToGlobal(new(0,1.443f,.109f));float motion=0;
                            for(int phase=0;phase<3;phase++)
                            {
                                actor.Root.Position=new(.3f+phase*.25f,phase==2?.72f:0,-.2f*phase);
                                actor.Root.Rotation=Vector3.Up*(.25f+phase*.45f);
                                actor.InAir=phase==2;actor.LocalMotion=phase==0?new(3,0,2):Vector3.Zero;
                                if(phase>0)actor.BeginStrike(phase==2?2:3,aerial:phase==2);
                                for(int f=1;f<=16;f++)
                                {
                                    actor.Pose(1+phase*.3f+f/60f,1/60f,phase==0);actor.AdvanceRelease(1/60f);
                                    SameTransform(shikaiSteel!,weapon);SameTransform(shikaiFire!,weapon);
                                    SameTransform(weapon,socket);SameTransform(shikaiWake!,actor.Root);
                                    motion=Mathf.Max(motion,shikaiSteel!.ToGlobal(new(0,1.443f,.109f)).DistanceTo(start));
                                }
                            }
                            Need(motion>.55f,"real held sword / flame did not follow combat movement");
                            actor.CancelStrike();actor.InAir=false;actor.LocalMotion=Vector3.Zero;
                            GD.Print($"RYUJIN SHIKAI steel 324, flame 378, ember bed 180 vertices, motion={motion:F3}");
                        }
                        int value=hash.ToHashCode();
                        if(shikaiHash.HasValue)Need(value==shikaiHash.Value,"Shikai geometry changed after Bankai");
                        else shikaiHash=value;
                    }
                    else
                    {
                        var geometry=CheckBlade(blade!);
                        var ashBox=ash!.GetAabb();
                        Need(ashBox.End.Y<.23f&&ashBox.Size.X<1.12f&&ashBox.Size.Z<1.12f&&
                            ash.Mesh.GetFaces().Length<=192,"Peak ash is no longer quiet/local");
                        Need(manifest.FindChildren("*","CollisionObject3D",true,false).Count==0&&
                            weapon.FindChildren("*","CollisionShape3D",true,false).Count==0,
                            "Cosmetic regalia became a collider");
                        var initial=blade!.GlobalPosition;float maxMove=0;
                        for(int phase=0;phase<3;phase++)
                        {
                            if(phase==0){actor.Root.Position=new(.43f,0,-.64f);actor.LocalMotion=new(3,0,2);}
                            if(phase==1){actor.Root.Rotation=Vector3.Up*.83f;actor.LocalMotion=Vector3.Zero;actor.BeginStrike(3);}
                            if(phase==2){actor.InAir=true;actor.BeginStrike(2,aerial:true);actor.Root.Position+=Vector3.Up*.75f;}
                            for(int f=0;f<12;f++)
                            {
                                actor.Pose(1+phase*.2f+f/60f,1/60f,phase==0);actor.AdvanceRelease(1/60f);
                                SameTransform(blade,weapon);SameTransform(weapon,socket);SameTransform(ash,actor.Root);
                                maxMove=Mathf.Max(maxMove,blade.GlobalPosition.DistanceTo(initial));
                                Need(Bones(actor)==bones,"Release mutated actor skeleton");
                            }
                        }
                        Need(maxMove>.5f,"No real socket motion was exercised");
                        actor.CancelStrike();actor.LocalMotion=Vector3.Zero;actor.InAir=false;
                        GD.Print($"ZANKA GEOMETRY PASS female={female} triangles={geometry.Triangles} width={geometry.Width:F3} motion={maxMove:F3}");
                    }
                    actor.RegaliaFx!.Fold();
                    actor.AdvanceRelease(.42f);
                    if(bankai)Need(ash!.Scale.X<.15f,"Quiet ash didn't fold");
                    if(living)Need(shikaiWake!.Scale.X<.15f&&!weapon.Visible,"Shikai flame failed normal fold");
                    actor.AdvanceRelease(.60f);await Frames();
                    Need(actor.RegaliaFx==null&&!actor.Root.HasNode("Manifestation")&&!socket.HasNode("SpiritEdge")&&
                        !GodotObject.IsInstanceValid(manifest)&&!GodotObject.IsInstanceValid(weapon),
                        "Released root/socket did not clean up");
                    if(bankai)Need(!GodotObject.IsInstanceValid(blade)&&!GodotObject.IsInstanceValid(ash),
                        "Charred edge or low ash retained after fold");
                    if(living)Need(!GodotObject.IsInstanceValid(shikaiSteel)&&!GodotObject.IsInstanceValid(shikaiFire)&&
                        !GodotObject.IsInstanceValid(shikaiWake),"Shikai flame or katana retained after fold");
                    Need(baseline.SetEquals(actor.Root.GetChildren().Select(n=>n.GetInstanceId()))&&
                        GodotObject.IsInstanceValid(trail)&&trail.Mesh!.GetSurfaceCount()==0,"Actor identity/cache changed");
                    Need(originals.All(p=>GodotObject.IsInstanceValid(p.Key)&&p.Key.Layers==p.Value),"Original weapon layers lost");
                    Need(skins.All(p=>GodotObject.IsInstanceValid(p.Key)&&p.Key.Skin==p.Value)&&
                        Bones(actor)==bones&&look.Pack().SequenceEqual(packed),"Skin/skeleton/save mutated");
                    GD.Print($"ZANKA STAGE PASS bankai={bankai} female={female}");
                    passes++;
                }
            }
            finally{actor.Root.QueueFree();await Frames();}
        }
        Need(passes==18,"Wrong native stage count");
        return passes;
    }
}
