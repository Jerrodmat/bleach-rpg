using Godot;
namespace Adventure;

// Actual constructed mesh arrays and sampled rig transforms. Headless
// CPU/native evidence only; this is not a rendered-quality assertion.
public partial class HeroCutV4Check:Node3D
{
    public override async void _Ready()
    {
        try{await Actor.CheckHeroCutV4(this);GetTree().Quit();}
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
internal sealed partial class Actor
{
    static void CutNeed(bool value,string label){if(!value)throw new Exception("Hero Cut 4: "+label);}
    static MeshInstance3D[] CutMeshes(Actor a)=>a.Root.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>().ToArray();
    static Vector3[] CutPoints(Mesh m)
    {
        using var d=m.SurfaceGetArrays(0);
        return d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
    }
    static float CutDelta(Mesh a,Mesh b)
    {
        var x=CutPoints(a);var y=CutPoints(b);
        CutNeed(x.Length==y.Length,"topology vertex count");
        return x.Zip(y,(p,q)=>p.DistanceSquaredTo(q)).Average();
    }
    static void CutSurface(Mesh m,string part)
    {
        using var d=m.SurfaceGetArrays(0);
        var p=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var n=d[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var ix=d[(int)Mesh.ArrayType.Index];
        CutNeed(p.Length>0&&p.All(v=>v.IsFinite())&&n.Length==p.Length&&
            n.All(v=>v.IsFinite()&&Mathf.Abs(v.LengthSquared()-1)<.07f),part+" finite normalized points/normals");
        if(ix.VariantType==Variant.Type.PackedInt32Array)
        {
            var ids=ix.AsInt32Array();
            CutNeed(ids.Length%3==0&&ids.All(i=>i>=0&&i<p.Length),part+" actual indices");
        }
    }
    static void CutSkin(Actor a,MeshInstance3D raw,string part)
    {
        var bound=CutMeshes(a).FirstOrDefault(m=>m.Skin!=null&&m.MaterialOverride==raw.MaterialOverride&&
            CutPoints(m.Mesh).Length==CutPoints(raw.Mesh).Length);
        CutNeed(bound!=null&&raw.Layers==0,part+" actual skin owner");
        using var d=bound!.Mesh.SurfaceGetArrays(0);
        var weight=d[(int)Mesh.ArrayType.Weights].AsFloat32Array();
        var boneset=d[(int)Mesh.ArrayType.Bones].AsInt32Array();
        CutNeed(weight.Length==4*CutPoints(bound.Mesh).Length&&boneset.Length==weight.Length,part+" bone/weight stream");
        for(int i=0;i<weight.Length;i+=4)
        {
            CutNeed(Mathf.Abs(weight[i]+weight[i+1]+weight[i+2]+weight[i+3]-1)<.001f,part+" normalized weights");
            for(int j=0;j<4;j++)if(weight[i+j]>.0001f)CutNeed(boneset[i+j]>=0&&boneset[i+j]<a.bones.GetBoneCount(),part+" bone id");
        }
    }
    static void CutSame(Transform3D x,Transform3D y,string part)
        =>CutNeed(x.Origin.DistanceTo(y.Origin)<.0001f&&x.Basis.X.DistanceTo(y.Basis.X)<.0001f&&
            x.Basis.Y.DistanceTo(y.Basis.Y)<.0001f&&x.Basis.Z.DistanceTo(y.Basis.Z)<.0001f,part+" pose drift");

    static void CutFace(Actor a)
    {
        CutNeed(HeroCutFaces.TryGetValue((1,a.female),out var face),"actual projected skull cache");
        var m=(ArrayMesh)a.expression!.Mesh;
        using var d=m.SurfaceGetArrays(0);
        var p=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        CutNeed(m.GetBlendShapeCount()==7&&p.Length>0&&p.All(v=>v.IsFinite()),"seven face keys");
        var all=m.SurfaceGetBlendShapeArrays(0);
        CutNeed(all.Count==7,"native key array count");
        foreach(var variant in all)
        {
            var pts=variant[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            CutNeed(pts.Length==p.Length&&pts.All(v=>v.IsFinite()&&v.Z<-.045f),"actual expression key on face");
            for(int j=0;j<p.Length;j++)
            {
                // Every iris layer is on the newly sculpted actual face,
                // including closed/blink and gaze keys. Distinct original
                // brow/lip ink offsets remain untouched.
                if(Mathf.Abs(p[j].X)<.015f||Mathf.Abs(p[j].X)>.16f||p[j].Y<-.05f||p[j].Y>.05f)continue;
                float lift=face.Surface.Project(new(p[j].X,p[j].Y),0).Z-p[j].Z;
                if(!new[]{.0037f,.0042f,.0048f,.0054f,.0058f,.0064f}.Any(v=>Mathf.Abs(lift-v)<.00009f))continue;
                float fitted=face.Surface.Project(new(pts[j].X,pts[j].Y),0).Z;
                CutNeed(Mathf.Abs(fitted-pts[j].Z-lift)<.00018f,"face key still projected on actual new mesh");
            }
        }
    }

    static void CutPose(Actor old,Actor fresh)
    {
        CutNeed(old.bones.GetBoneCount()==fresh.bones.GetBoneCount()&&old.bones.GetBoneCount()>=50,"actual skeleton count");
        old.SwordStyle=fresh.SwordStyle=0;
        for(int phase=0;phase<3;phase++)
        {
            if(phase==1){old.BeginStrike(3);fresh.BeginStrike(3);}
            if(phase==2)
            {
                old.CancelStrike();fresh.CancelStrike();old.InAir=fresh.InAir=true;
                old.VerticalSpeed=fresh.VerticalSpeed=2;old.BeginStrike(2,true);fresh.BeginStrike(2,true);
            }
            for(int i=0;i<24;i++)
            {
                float t=phase+i/60f;
                old.LocalMotion=fresh.LocalMotion=phase==0?new(1,0,-2):Vector3.Zero;
                old.Pose(t,1/60f,phase==0);fresh.Pose(t,1/60f,phase==0);
                CutSame(old.Rig.WeaponSocket.GlobalTransform,fresh.Rig.WeaponSocket.GlobalTransform,"weapon");
                CutSame(old.head.GlobalTransform,fresh.head.GlobalTransform,"head anchor");
                CutSame(old.TwinBladeSocket!.GlobalTransform,fresh.TwinBladeSocket!.GlobalTransform,"twin");
                for(int j=0;j<old.bones.GetBoneCount();j++)
                    CutSame(old.bones.GetBoneGlobalPose(j),fresh.bones.GetBoneGlobalPose(j),"bone "+j);
            }
        }
    }
    static async Task CutPair(Node3D scene,Look look,bool pose)
    {
        var packed=look.Pack();
        HeroCutV4Enabled=false;var old=new Actor(scene,1,"Hero old",look:look);
        HeroCutV4Enabled=true;var fresh=new Actor(scene,1,"Hero cut",look:look);
        try
        {
            CutNeed(!old.heroCutV4&&fresh.heroCutV4&&!fresh.heroAtelier2&&!fresh.heroPortraitV3&&
                look.Pack().SequenceEqual(packed),"literal isolated variant and appearance packet");
            CutNeed(CutMeshes(old).Length==CutMeshes(fresh).Length,"no extra model/draw owners");
            var tunicOld=(MeshInstance3D)old.Rig.UpperBodyPivot.GetNode("Tunic");
            var tunic=(MeshInstance3D)fresh.Rig.UpperBodyPivot.GetNode("Tunic");
            var torsoRms=Mathf.Sqrt(CutDelta(tunicOld.Mesh,tunic.Mesh));
            CutNeed(torsoRms>.002f&&tunic.Mesh.GetAabb().Size.X>tunicOld.Mesh.GetAabb().Size.X+.025f,"actual larger shoulder/rib silhouette");
            CutSurface(tunic.Mesh,"torso");
            CutSkin(fresh,tunic,"torso");
            CutNeed(Faces.ContainsKey((1,look.Female))&&HeroCutFaces.ContainsKey((1,look.Female)),"separate skull cache");
            var oldFace=Faces[(1,look.Female)];var face=HeroCutFaces[(1,look.Female)];
            CutNeed(face.Skull!=oldFace.Skull&&Mathf.Sqrt(CutDelta(oldFace.Skull,face.Skull))>.003f,"actual broader head/jaw plane");
            CutSurface(face.Skull,"skull");
            CutFace(fresh);
            CutNeed(old.crownLocks!=null&&fresh.crownLocks!=null&&
                Mathf.Sqrt(CutDelta(old.crownLocks.Mesh,fresh.crownLocks.Mesh))>.0005f,"actual new crown geometry");
            CutNeed(((ArrayMesh)fresh.crownLocks!.Mesh).GetBlendShapeCount()==3&&
                ((ArrayMesh)fresh.forelock!.Mesh).GetBlendShapeCount()==3,"real moving hair shapes");
            CutNeed(FringeDepth.TryGetValue((look.Hair+4000,look.Hair==12),out var depth)&&
                depth==fresh.fringeReceiver!.GetShaderParameter("bang_depth").AsGodotObject(),"new hair shadow owner");
            var newSleeves=CutMeshes(fresh).Where(m=>m.Name.ToString()=="Sleeve").ToArray();
            var oldSleeves=CutMeshes(old).Where(m=>m.Name.ToString()=="Sleeve").ToArray();
            CutNeed(newSleeves.Length==2&&oldSleeves.Length==2,"two actual sleeve surfaces");
            for(int i=0;i<2;i++)
            {
                var a=old.trouser[i]!;var b=fresh.trouser[i]!;
                CutNeed(Mathf.Sqrt(CutDelta(a.Mesh,b.Mesh))>.020f&&b.Mesh.GetAabb().Size.X>a.Mesh.GetAabb().Size.X+.03f,"hakama outer plane");
                var p=CutPoints(a.Mesh);var q=CutPoints(b.Mesh);
                CutNeed(p.Length==97*31&&p.Take(97).SequenceEqual(q.Take(97)),"exact cloth waist seam");
                CutSurface(b.Mesh,"hakama");CutSkin(fresh,b,"hakama");
                var s0=oldSleeves[i];var s1=newSleeves[i];
                var q0=CutPoints(s0.Mesh);var q1=CutPoints(s1.Mesh);
                CutNeed(q0.Length==49*31&&q0.Take(49).SequenceEqual(q1.Take(49))&&
                    q0.Skip(24*49).SequenceEqual(q1.Skip(24*49)),"exact shoulder cap/turned cuff and wrist");
                CutNeed(Mathf.Sqrt(CutDelta(s0.Mesh,s1.Mesh))>.008f,"draped sleeve planes");
                CutSurface(s1.Mesh,"sleeve");CutSkin(fresh,s1,"sleeve");
            }
            CutNeed(((ShaderMaterial)tunic.MaterialOverride).GetShaderParameter("hero_cut_v4").AsBool()&&
                !((ShaderMaterial)tunicOld.MaterialOverride).GetShaderParameter("hero_cut_v4").AsBool(),"private material option");
            CutNeed(old.hakama!.GetShaderParameter("pigment").AsColor()==fresh.hakama!.GetShaderParameter("pigment").AsColor(),"original robe dye");
            if(pose)CutPose(old,fresh);
            GD.Print($"HERO CUT 4 {look.Outfit} hair {look.Hair} female={look.Female} build={look.Build} torso RMS={torsoRms:F4} jaw RMS={Mathf.Sqrt(CutDelta(oldFace.Skull,face.Skull)):F4} hakama RMS={Mathf.Sqrt(CutDelta(old.trouser[0]!.Mesh,fresh.trouser[0]!.Mesh)):F4}");
        }
        finally
        {
            old.Root.QueueFree();fresh.Root.QueueFree();
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
        }
    }

    internal static async Task CheckHeroCutV4(Node3D scene)
    {
        bool prior=HeroCutV4Enabled,priorBattle=HeroBattleCutV8Enabled,atelier=HeroAtelier2Enabled,portrait=HeroPortraitV3Enabled,
            academy=AcademyTailorV2Enabled,manga=MangaEyeArtEnabled,uniform=HeroUniformSculptEnabled;
        try
        {
            HeroBattleCutV8Enabled=false;
            HeroAtelier2Enabled=HeroPortraitV3Enabled=AcademyTailorV2Enabled=false;
            MangaEyeArtEnabled=HeroUniformSculptEnabled=true;
            int pairs=0;
            // Every haircut for both fitting figures. Alternate the two
            // actual wardrobes and all three build values.
            for(int sex=0;sex<2;sex++)
            for(int hair=0;hair<Look.Haircuts.Length;hair++)
            {
                var l=(sex==0?Look.Dusk:Look.Dawn) with{Hair=hair,Outfit=(hair+sex)%2==0?7:Look.Academy,
                    Build=(hair+sex)%3,Fabric=hair%2==0?0:2,Mark=hair%5};
                await CutPair(scene,l,false);pairs++;
            }
            // Full outfit x sex x build cross product, with all actual
            // bones and both weapon sockets through travel/ground/air.
            for(int sex=0;sex<2;sex++)
            foreach(int outfit in new[]{7,Look.Academy})
            foreach(int build in new[]{Look.Athletic,Look.Lean,Look.Broad})
            {
                var l=(sex==0?Look.Dusk:Look.Dawn) with{Outfit=outfit,Build=build};
                await CutPair(scene,l,true);pairs++;
            }
            foreach(int route in new[]{0,2,3,4,5})
            {
                var look=Look.Default(route);
                HeroCutV4Enabled=false;var old=new Actor(scene,route,"Old control",look:look);
                HeroCutV4Enabled=true;var fresh=new Actor(scene,route,"New control",look:look);
                CutNeed(!fresh.heroCutV4&&CutMeshes(old).Length==CutMeshes(fresh).Length,"excluded origin");
                old.Root.QueueFree();fresh.Root.QueueFree();
                await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            }
            GD.Print($"HERO CUT 4 PASS {pairs} paired actual meshes, 12x72 paired poses, all 14 hair choices and both sexes/all builds, original sockets, dye/packet/expression keys, 5 controls");
        }
        finally
        {
            HeroCutV4Enabled=prior;HeroBattleCutV8Enabled=priorBattle;HeroAtelier2Enabled=atelier;HeroPortraitV3Enabled=portrait;
            AcademyTailorV2Enabled=academy;MangaEyeArtEnabled=manga;HeroUniformSculptEnabled=uniform;
        }
    }
}
