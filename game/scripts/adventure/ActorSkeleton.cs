using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    static readonly bool Classic=OS.GetCmdlineUserArgs().Contains("--classic-models");
    readonly bool useSkeleton;
    float HipHeight=>beast?.819f:.954f*figure.Leg.Y/1.156f;
    float HipWidth=>beast?.128f:figure.Hip;
    Skeleton3D bones=null!;
    Skin binding=null!;
    int pelvis,spine,chest,neckJoint,skullJoint,nape,tips;
    readonly Limb[] limbs=[new(),new()];
    sealed class Limb
    {
        public int Shoulder,Arm,Elbow,Hand,Thigh,Shin,Foot;
        public readonly int[,] Finger=new int[5,3];
        public float Grip;
    }

    static Transform3D At(Vector3 position)=>new(Basis.Identity,position);
    int Joint(string name,int parent,Transform3D rest){
        int index=bones.AddBone(name);
        if(parent>=0)bones.SetBoneParent(index,parent);
        bones.SetBoneRest(index,rest);
        return index;
    }

    void BindSkeleton(){
        var upper=Rig.UpperBodyPivot;
        // Construct the neutral pose before the IK solver runs. Entries match
        // the pivots used for targeting, but the skin spans adjacent joints.
        bones=new Skeleton3D{Name="DeformRig"};
        Rig.VisualRoot.AddChild(bones);
        int root=Joint("Root",-1,Transform3D.Identity);
        upper.Position=new(0,HipHeight+.079f,0);
        pelvis=Joint("Pelvis",root,At(upper.Position));
        spine=Joint("Spine",pelvis,At(Vector3.Up*.20f));
        chest=Joint("Chest",spine,new Transform3D(upper.Basis,Vector3.Up*-.20f));
        neckJoint=Joint("Neck",chest,At(Vector3.Up*.72f));
        skullJoint=Joint("Head",neckJoint,At(head.Position-Vector3.Up*.72f)*new Transform3D(head.Basis,default));
        nape=Joint("HairRoot",skullJoint,Transform3D.Identity);
        tips=Joint("HairEnds",nape,At(Vector3.Down*.16f));
        for(int i=0;i<2;i++){
            int s=i*2-1;
            string side=i==0?"Left":"Right";
            var limb=limbs[i];
            var arm=i==0?Rig.LeftArmPivot:Rig.RightArmPivot;
            limb.Shoulder=Joint(side+"Clavicle",chest,At(arm.Position*.76f));
            limb.Arm=Joint(side+"Arm",limb.Shoulder,new(arm.Basis,arm.Position*.24f));
            limb.Elbow=Joint(side+"Forearm",limb.Arm,elbows[i].Transform);
            if(race!=3)BindHand(limb,side,s);
            thighs[i].Position=new(s*HipWidth,HipHeight,0);
            knees[i].Position=thighs[i].Position+Vector3.Down*(.43f*thighs[i].Scale.Y);
            feet[i].Position=knees[i].Position+Vector3.Down*(.292f*thighs[i].Scale.Y);
            limb.Thigh=Joint(side+"Thigh",root,At(thighs[i].Position));
            limb.Shin=Joint(side+"Shin",limb.Thigh,At(knees[i].Position-thighs[i].Position));
            limb.Foot=Joint(side+"Foot",limb.Shin,At(feet[i].Position-knees[i].Position));
        }
        bones.ResetBonePoses();
        binding=bones.CreateSkinFromRestTransforms();
        foreach(var node in upper.GetChildren()){
            if(node is not MeshInstance3D part||!part.Visible||part==tails[0]||part==tails[1]||
                part==ribbons[0]||part==ribbons[1]||part.Mesh==null)continue;
            if(part.GetChildCount()!=0)continue;
            BindSurface(part,upper,p=>{
                float y=p.Y;
                if(y<.25f)return new(pelvis,spine,Ramp(y,.04f,.25f));
                return new(spine,chest,Ramp(y,.25f,.50f));
            },palette:(pelvis,spine,chest));
        }

        for(int i=0;i<2;i++){
            var limb=limbs[i];
            var arm=i==0?Rig.LeftArmPivot:Rig.RightArmPivot;
            foreach(var anchor in new[]{arm,elbows[i]}){
                foreach(var node in anchor.GetChildren()){
                    if(node is not MeshInstance3D part || !part.Visible || part==Rig.ChantOrbMesh ||
                        part.Mesh==null || part.GetChildCount()!=0)continue;
                    bool loose=part.Name.ToString().StartsWith("Sleeve",StringComparison.Ordinal);
                    BindSurface(part,arm,p=>{
                        if(p.Y>-.12f)return new(limb.Shoulder,limb.Arm,.55f+.45f*Ramp(-p.Y,-.05f,.12f));
                        float bend=loose?.74f*Ramp(-p.Y,.17f,.46f):Ramp(-p.Y,.205f,.33f);
                        return new(limb.Arm,limb.Elbow,bend);
                    },palette:(limb.Shoulder,limb.Arm,limb.Elbow));
                }
            }
            // Keep direct references to these actual lower-leg surfaces.
            // Gamuza's temporary visual leg covers can restore these exact
            // meshes without hiding the combat/animation pivots or arms.
            int gamuzaStart=bones.GetChildCount();
            var leg=(limb.Thigh,limb.Shin,limb.Foot);
            BindSurface((MeshInstance3D)thighs[i],thighs[i],p=>new(limb.Thigh,limb.Shin,Ramp(-p.Y,.366f,.495f)),palette:leg);
            BindSurface((MeshInstance3D)knees[i],knees[i],p=>new(limb.Thigh,limb.Shin,Ramp(-p.Y,-.064f,.056f)),palette:leg);
            foreach(var child in feet[i].GetChildren())
                if(child is MeshInstance3D part)BindSurface(part,feet[i],p=>new(limb.Shin,limb.Foot,Ramp(-p.Y,-.068f,.01f)),palette:leg);
            if(trouser[i] is {} pants){
                hakama?.SetShaderParameter("skeletal",true);
                BindSurface(pants,thighs[i],p=>new(limb.Thigh,limb.Shin,.85f*Ramp(-p.Y,.28f,.59f)));
            }
            if(race==5)
                for(int k=gamuzaStart;k<bones.GetChildCount();k++)
                    if(bones.GetChild(k) is MeshInstance3D legSurface)gamuzaSkinLegs.Add(legSurface);
            if(race!=3)SkinHand(limb,i*2-1);
        }
        var locks=fringe.GetNodeOrNull<MeshInstance3D>("Nape");
        if(locks!=null){
            // Preserve model-space coordinates for the illustrated specular bands.
            var paint=(ShaderMaterial)locks.MaterialOverride.Duplicate();
            paint.SetShaderParameter("weighted_hair",true);
            locks.MaterialOverride=paint;
            var menosNapeBefore=MenosV4Before(bones);
            BindSurface(locks,fringe,p=>p.Y>-.10f
                ?new(skullJoint,nape,Ramp(-p.Y,-.165f,.10f))
                :new(nape,tips,Ramp(-p.Y,.10f,.50f)),true,(skullJoint,nape,tips));
            MenosV4RememberNewNape(bones,menosNapeBefore);
        }
    }

    readonly record struct Mix(int First,int Second,float Weight);
    void BindSurface(MeshInstance3D part,Node3D anchor,Func<Vector3,Mix> weights,bool hair=false,
        (int A,int B,int C)? palette=null){
        var toRoot=Rig.VisualRoot.GlobalTransform.AffineInverse()*part.GlobalTransform;
        var local=anchor.GlobalTransform.AffineInverse()*part.GlobalTransform;
        var normal=toRoot.Basis.Inverse().Transposed();
        using var data=part.Mesh.SurfaceGetArrays(0);
        var verts=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var normals=data[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var ids=new int[verts.Length*4];
        var influence=new float[ids.Length];
        // Keep the drawn seams on the clothing as the spine twists. Reuse
        // the thread coordinates on the two existing skinned surfaces.
        int tailoring=part.Name=="Tunic"?1:part.Name=="AcademySash"?2:0;
        var uv=hair||tailoring!=0?new Vector2[verts.Length]:null;
        var depth=tailoring==2?new Vector2[verts.Length]:null;
        // rig.py packs each fitting mesh's three vertex groups into linear RGB.
        // Extra wardrobe layers generated in Godot use their own seam profiles.
        var colors=data[(int)Mesh.ArrayType.Color];
        var mask=palette.HasValue && colors.VariantType==Variant.Type.PackedColorArray
            ?colors.AsColorArray():null;
        for(int i=0;i<verts.Length;i++){
            var v=verts[i];
            if(mask!=null && palette is {} boneset && mask[i].R+mask[i].G+mask[i].B>.001f){
                var c=mask[i];
                float sum=c.R+c.G+c.B;
                ids[4*i]=boneset.A;ids[4*i+1]=boneset.B;ids[4*i+2]=boneset.C;
                influence[4*i]=c.R/sum;influence[4*i+1]=c.G/sum;influence[4*i+2]=c.B/sum;
            }else{
                var w=weights(local*v);
                ids[4*i]=w.First;ids[4*i+1]=w.Second;
                influence[4*i]=1-w.Weight;influence[4*i+1]=w.Weight;
            }
            if(uv!=null)uv[i]=new(v.X,v.Y);
            if(depth!=null)depth[i]=new(v.Z,0);
            verts[i]=toRoot*v;
            normals[i]=(normal*normals[i]).Normalized();
        }
        data[(int)Mesh.ArrayType.Vertex]=verts;
        data[(int)Mesh.ArrayType.Normal]=normals;
        data[(int)Mesh.ArrayType.Bones]=ids;
        data[(int)Mesh.ArrayType.Weights]=influence;
        data[(int)Mesh.ArrayType.Tangent]=default(Variant);
        if(uv!=null)data[(int)Mesh.ArrayType.TexUV2]=uv;
        if(depth!=null)data[(int)Mesh.ArrayType.TexUV]=depth;
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data);
        var skinned=new MeshInstance3D{Mesh=mesh,MaterialOverride=part.MaterialOverride,
            Skin=binding,Skeleton="..",CustomAabb=new(new(-2,-1,-2),new(4,4,4))};
        bones.AddChild(skinned);
        if(tailoring!=0)skinned.SetInstanceShaderParameter("tailoring",tailoring);
        // The original pivots remain the target for the combat solver and FX.
        part.Layers=0;
        part.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
    }

    void DriveSkeleton(float dt){
        UpdatePlates(dt);
        if(!useSkeleton)return;
        var upper=Rig.UpperBodyPivot;
        var q=upper.Quaternion;
        var low=Quaternion.Identity.Slerp(q,.38f);
        var mid=Quaternion.Identity.Slerp(q,.74f);
        bones.SetBonePose(pelvis,new(new Basis(low),upper.Position));
        bones.SetBonePose(spine,new(new Basis(low.Inverse()*mid),Vector3.Up*.2f));
        // Set the chest exactly at the gameplay pivot even while the lower
        // spine counter-rotates. Weapon reach and facial targeting stay fixed.
        bones.SetBonePose(chest,new(new Basis(mid.Inverse())*upper.Basis,mid.Inverse()*(low*(Vector3.Down*.2f))));
        var turn=head.Quaternion;
        var neck=Quaternion.Identity.Slerp(turn,.38f);
        bones.SetBonePoseRotation(neckJoint,neck);
        bones.SetBonePose(skullJoint,new(new Basis(neck.Inverse())*head.Basis,neck.Inverse()*(head.Position-Vector3.Up*.72f)));
        bones.SetBonePoseRotation(nape,fringe.Quaternion);
        bones.SetBonePoseRotation(tips,tipRotation);
        for(int i=0;i<2;i++){
            var limb=limbs[i];
            var arm=i==0?Rig.LeftArmPivot:Rig.RightArmPivot;
            var clavicle=Quaternion.Identity.Slerp(arm.Quaternion,.17f);
            bones.SetBonePoseRotation(limb.Shoulder,clavicle);
            bones.SetBonePose(limb.Arm,new(new Basis(clavicle.Inverse())*arm.Basis,clavicle.Inverse()*(arm.Position*.24f)));
            bones.SetBonePoseRotation(limb.Elbow,elbows[i].Quaternion);
            if(race!=3)AnimateHand(limb,i,dt);
            var thigh=new Transform3D(new Basis(thighs[i].Quaternion),thighs[i].Position);
            var shin=new Transform3D(new Basis(knees[i].Quaternion),knees[i].Position);
            var foot=new Transform3D(new Basis(feet[i].Quaternion),feet[i].Position);
            bones.SetBonePose(limb.Thigh,thigh);
            bones.SetBonePose(limb.Shin,thigh.AffineInverse()*shin);
            bones.SetBonePose(limb.Foot,shin.AffineInverse()*foot);
        }
    }
}
