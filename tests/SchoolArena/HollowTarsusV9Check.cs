using Godot;
namespace Adventure;

// Native geometry and original route3 actor rigs, no renderer claim.
public partial class HollowTarsusV9Check:Node3D
{
    public override async void _Ready(){
        try{await Actor.CheckHollowTarsusV9(this);GetTree().Quit();}
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
internal sealed partial class Actor
{
    static void TarsusNeed(bool ok,string note){if(!ok)throw new InvalidOperationException("Hollow tarsus V9: "+note);}
    static Vector3[] TarsusPoints(Mesh mesh){
        using var data=mesh.SurfaceGetArrays(0);return data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
    }
    static void TarsusManifold(Mesh mesh,int components){
        using var data=mesh.SurfaceGetArrays(0);
        var p=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var normals=data[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var ix=data[(int)Mesh.ArrayType.Index].AsInt32Array();
        TarsusNeed(p.Length>0&&p.Length==normals.Length&&normals.All(v=>v.IsFinite()&&Mathf.Abs(v.LengthSquared()-1)<.001f),"finite actual normals");
        TarsusNeed(ix.Length%3==0&&ix.All(i=>i>=0&&i<p.Length),"actual native index stream");
        var edge=new Dictionary<(int,int),int>();var neighbors=new List<int>[p.Length];
        for(int i=0;i<p.Length;i++)neighbors[i]=[];
        for(int i=0;i<ix.Length;i+=3)for(int k=0;k<3;k++){
            int a=ix[i+k],b=ix[i+(k+1)%3];var pair=(Math.Min(a,b),Math.Max(a,b));
            edge[pair]=edge.GetValueOrDefault(pair)+1;neighbors[a].Add(b);neighbors[b].Add(a);
        }
        TarsusNeed(edge.Values.All(n=>n==2),"closed manifold geometry");
        int count=0;var done=new HashSet<int>();
        for(int i=0;i<p.Length;i++){
            if(done.Contains(i))continue;count++;
            var todo=new Stack<int>();todo.Push(i);
            while(todo.Count>0){int n=todo.Pop();if(!done.Add(n))continue;foreach(int q in neighbors[n])todo.Push(q);}
        }
        TarsusNeed(count==components,"expected independent connected claw/pad components "+count);
    }
    static MeshInstance3D TarsusSkin(Actor a,MeshInstance3D raw){
        var p=TarsusPoints(raw.Mesh);var bound=a.bones.GetChildren().OfType<MeshInstance3D>().FirstOrDefault(m=>
            m.Skin!=null&&m.MaterialOverride==raw.MaterialOverride&&TarsusPoints(m.Mesh).Length==p.Length);
        TarsusNeed(bound!=null&&raw.Layers==0,"actual old/new skinned surface");
        using var arr=bound!.Mesh.SurfaceGetArrays(0);
        var weights=arr[(int)Mesh.ArrayType.Weights].AsFloat32Array();var ids=arr[(int)Mesh.ArrayType.Bones].AsInt32Array();
        TarsusNeed(weights.Length==p.Length*4&&ids.Length==weights.Length,"actual four native skin slots");
        for(int i=0;i<weights.Length;i+=4){
            TarsusNeed(Mathf.Abs(weights[i]+weights[i+1]+weights[i+2]+weights[i+3]-1)<.001f,"normalized native weights");
            for(int k=0;k<4;k++)if(weights[i+k]>0)TarsusNeed(ids[i+k]>=0&&ids[i+k]<a.bones.GetBoneCount(),"valid native bone");
        }
        // Disambiguate equal mirrored surfaces through actual neutral bind-pose
        // position and bone IDs, rather than relying on duplicate node names.
        int side=raw.GetParent()==a.feet[0]?0:raw.GetParent()==a.feet[1]?1:-1;
        if(side>=0){
            int foot=a.limbs[side].Foot;int shin=a.limbs[side].Shin;
            bound=a.bones.GetChildren().OfType<MeshInstance3D>().First(m=>{
                if(m.Skin==null||m.MaterialOverride!=raw.MaterialOverride||TarsusPoints(m.Mesh).Length!=p.Length)return false;
                using var d=m.Mesh.SurfaceGetArrays(0);
                var bi=d[(int)Mesh.ArrayType.Bones].AsInt32Array();var bw=d[(int)Mesh.ArrayType.Weights].AsFloat32Array();
                for(int i=0;i<bi.Length;i++)if(bw[i]>.001f&&bi[i]!=foot&&bi[i]!=shin)return false;
                return true;
            });
        }
        return bound!;
    }
    static float TarsusWorldFloor(Actor a,MeshInstance3D bound)
    {
        using var data=bound.Mesh.SurfaceGetArrays(0);
        var p=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();var ids=data[(int)Mesh.ArrayType.Bones].AsInt32Array();
        var w=data[(int)Mesh.ArrayType.Weights].AsFloat32Array();
        var skin=bound.Skin!;var bind=new Transform3D[skin.GetBindCount()];
        for(int i=0;i<bind.Length;i++){
            var name=skin.GetBindName(i);int j=name.ToString().Length>0?a.bones.FindBone(name.ToString()):skin.GetBindBone(i);
            TarsusNeed(j>=0,"actual bind name");bind[i]=a.bones.GetBoneGlobalPose(j)*skin.GetBindPose(i);
        }
        float min=float.PositiveInfinity;
        for(int i=0;i<p.Length;i++){
            var q=Vector3.Zero;
            for(int k=0;k<4;k++){int at=i*4+k;if(w[at]>0)q+=(bind[ids[at]]*p[i])*w[at];}
            min=Mathf.Min(min,bound.ToGlobal(q).Y-a.Root.GlobalPosition.Y);
        }
        return min;
    }
    static void TarsusSame(Transform3D a,Transform3D b,string note){
        TarsusNeed(a.Origin.DistanceTo(b.Origin)<.0002f&&a.Basis.X.DistanceTo(b.Basis.X)<.0002f&&
            a.Basis.Y.DistanceTo(b.Basis.Y)<.0002f&&a.Basis.Z.DistanceTo(b.Basis.Z)<.0002f,note);
    }
    static void TarsusParity(Actor a,Actor b)
    {
        TarsusNeed(a.bones.GetBoneCount()==b.bones.GetBoneCount()&&a.bones.GetBoneCount()>=18,"original route3 skeleton");
        TarsusSame(a.Rig.WeaponSocket.GlobalTransform,b.Rig.WeaponSocket.GlobalTransform,"weapon anchor exact");
        TarsusSame(a.head.GlobalTransform,b.head.GlobalTransform,"mask anchor exact");
        for(int i=0;i<2;i++){
            TarsusSame(a.feet[i].GlobalTransform,b.feet[i].GlobalTransform,"existing foot IK");
            TarsusSame(a.knees[i].GlobalTransform,b.knees[i].GlobalTransform,"existing shin pivot");
            TarsusSame(a.claws![i].Wrist.GlobalTransform,b.claws![i].Wrist.GlobalTransform,"existing claw hand");
        }
        for(int i=0;i<a.bones.GetBoneCount();i++)TarsusSame(a.bones.GetBoneGlobalPose(i),b.bones.GetBoneGlobalPose(i),"existing bone "+i);
    }
    static async Task TarsusPair(Node3D scene,Look look)
    {
        var pack=look.Pack();
        HollowTarsusV9Enabled=false;var old=new Actor(scene,3,"Old Hollow",look:look);
        HollowTarsusV9Enabled=true;var fresh=new Actor(scene,3,"Organic Hollow",look:look);
        try{
            TarsusNeed(!old.hollowTarsusV9&&fresh.hollowTarsusV9&&look.Pack().SequenceEqual(pack),"literal scoped option and original packet");
            var oldSkin=new MeshInstance3D[2];var newSkin=new MeshInstance3D[2];
            for(int i=0;i<2;i++){
                var oldSole=old.feet[i].GetChildren().OfType<MeshInstance3D>().First(m=>Mathf.Abs(m.Mesh.GetAabb().Position.Y+.12f)<.0002f);
                var pad=fresh.feet[i].GetNode<MeshInstance3D>("HollowTarsusPawV9");
                var nails=fresh.feet[i].GetNode<MeshInstance3D>("HollowTarsusNailsV9");
                var shell=fresh.knees[i].GetNode<MeshInstance3D>("HollowTarsusShellV9");
                TarsusManifold(pad.Mesh,1);TarsusManifold(nails.Mesh,3);TarsusManifold(shell.Mesh,2);
                var a=oldSole.Mesh.GetAabb();var b=pad.Mesh.GetAabb();var n=nails.Mesh.GetAabb();
                TarsusNeed(Mathf.Abs(a.Position.Y-b.Position.Y)<.0002f&&Mathf.Abs(a.Position.Z-b.Position.Z)<.0002f&&
                    Mathf.Abs(a.End.Z-b.End.Z)<.0002f&&b.Size.X>a.Size.X+.075f,
                    "exact sagittal sole bounds, substantial toe width");
                TarsusNeed(n.Position.Y>b.Position.Y+.008f&&n.Position.Z>=a.Position.Z-.0002f&&n.End.Z<=a.End.Z,
                    "claw tips clear sole, within original sagittal footprint");
                TarsusNeed(((ShaderMaterial)nails.MaterialOverride).GetShaderParameter("pigment").AsColor()==new Color(Look.Bone[look.Skin]),
                    "saved actual mask-dye bone");
                TarsusNeed(old.knees[i].GetChildCount()+1==fresh.knees[i].GetChildCount()&&shell.Mesh.GetAabb().Size.X>.25f,
                    "paired original knee trim plus visible biological crest");
                TarsusSkin(fresh,(MeshInstance3D)fresh.knees[i]);oldSkin[i]=TarsusSkin(old,oldSole);
                newSkin[i]=TarsusSkin(fresh,pad);TarsusSkin(fresh,nails);
            }
            // Existing production scale values, and original actual stage
            // carapace owners, are re-created in both fixtures exactly by
            // their art API without advancing a saved Journey.
            Vector3[] scale=[new(.64f,.64f,.64f),new(.86f,.86f,.86f),new(1.24f,1.20f,1.22f),
                new(.82f,1.78f,.91f),new(1.29f,1.21f,1.30f),new(.97f,1.14f,.98f)];
            for(int stage=0;stage<scale.Length;stage++){
                var owners=new List<Node3D>();
                foreach(var a in new[]{old,fresh}){
                    a.Root.Scale=scale[stage];a.SetMenosBaseSilhouette(stage==3);
                    var torso=new Node3D();var mask=new Node3D();a.Rig.UpperBodyPivot.AddChild(torso);a.head.AddChild(mask);
                    owners.Add(torso);owners.Add(mask);
                    HollowInkCarapace.Fit(torso,mask,stage,new Color(Look.Bone[look.Skin]),look.AuraColor,0,false);
                    TarsusNeed(torso.GetChildCount()>0&&mask.GetChildCount()>0,"actual six prior carapace stage owners");
                    a.Pose(stage/60f,1f/60f,false);
                }
                TarsusParity(old,fresh);
                foreach(var n in owners)n.Free();
            }
            old.Root.Scale=fresh.Root.Scale=Vector3.One;old.SetMenosBaseSilhouette(false);fresh.SetMenosBaseSilhouette(false);
            float worst=0;int planted=0;
            for(int phase=0;phase<4;phase++){
                if(phase==1){old.LocalMotion=fresh.LocalMotion=new(0,0,-5.4f);}
                if(phase==2){old.LocalMotion=fresh.LocalMotion=Vector3.Zero;old.BeginStrike(2);fresh.BeginStrike(2);}
                if(phase==3){old.CancelStrike();fresh.CancelStrike();old.InAir=fresh.InAir=true;
                    old.VerticalSpeed=fresh.VerticalSpeed=2;old.BeginStrike(3,true);fresh.BeginStrike(3,true);}
                for(int k=0;k<24;k++){
                    float time=phase+k/60f;
                    old.Pose(time,1f/60f,phase==1);fresh.Pose(time,1f/60f,phase==1);TarsusParity(old,fresh);
                    if(k%3!=0||phase==3)continue;
                    for(int i=0;i<2;i++){
                        float a=TarsusWorldFloor(old,oldSkin[i]),b=TarsusWorldFloor(fresh,newSkin[i]);
                        TarsusNeed(float.IsFinite(a+b),"finite native CPU posed contact");
                        worst=Mathf.Min(worst,b-a);
                        if(Mathf.Abs(old.feet[i].Rotation.X)<.015f&&old.feet[i].Position.Y<.12f*old.feet[i].Scale.Y+.003f){
                            TarsusNeed(Mathf.Abs(a-b)<.0035f,"exact planted floor relative original boot");
                            planted++;
                        }
                    }
                }
            }
            TarsusNeed(worst>=-.022f&&planted>0,"no material pitched contact regression; actual planted samples");
            GD.Print($"HOLLOW TARSUS V9 outfit={look.Outfit} female={look.Female} build={look.Build} planted={planted} worst floor delta={worst:F4} original six scale/stage owners and 96 exact poses");
        }finally{old.Root.QueueFree();fresh.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);}
    }
    internal static async Task CheckHollowTarsusV9(Node3D scene)
    {
        bool prior=HollowTarsusV9Enabled;
        try{
            if(Classic){
                HollowTarsusV9Enabled=true;var a=new Actor(scene,3,"Classic",look:Look.Default(3));
                TarsusNeed(!a.hollowTarsusV9,"classic model unchanged");a.Root.QueueFree();
                GD.Print("HOLLOW TARSUS V9 CLASSIC CONTROL PASS");return;
            }
            foreach(bool female in new[]{false,true})foreach(int outfit in new[]{3,9})foreach(int build in new[]{0,1,2})
                await TarsusPair(scene,Look.Portrait(3,female).Style with{Outfit=outfit,Build=build});
            HollowTarsusV9Enabled=true;
            foreach(int race in new[]{0,1,2,4,5}){
                var a=new Actor(scene,race,"Other origin",look:Look.Default(race) with{Outfit=9});
                TarsusNeed(!a.hollowTarsusV9,"original non-hollow route "+race);a.Root.QueueFree();
                await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            }
            var beast=new Actor(scene,3,"NPC beast",monster:true,look:Look.Default(3));
            var other=new Actor(scene,3,"Other wardrobe",look:Look.Default(3) with{Outfit=6});
            TarsusNeed(!beast.hollowTarsusV9&&!other.hollowTarsusV9,"original NPC and other wardrobe");
            beast.Root.QueueFree();other.Root.QueueFree();
            GD.Print("HOLLOW TARSUS V9 PASS 12 pairs, 72 six-stage overlays/scales, 12x96 exact poses, connected pad, 3 claws, original sole, 7 controls");
        }finally{HollowTarsusV9Enabled=prior;}
    }
}
