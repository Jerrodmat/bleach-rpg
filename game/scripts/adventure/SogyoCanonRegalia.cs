using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // The paired Shikai remains physically identical in the game's advanced
    // phase: Ukitake's Bankai is unrevealed. Two independently posed hands,
    // joined at real pommels by a cosmetic cord, never a second hit trace.
    const int SogyoCordCount=24,SogyoTagCount=5;
    MultiMeshInstance3D? sogyoCord,sogyoTags;
    float[]? sogyoCordData,sogyoTagData;

    void SogyoPair(Forge right)
    {
        var dark=new Color("353b44");var silver=new Color("c6cfd1");
        var edge=new Color("f5f6eb");var wrap=new Color("8d2438");
        var bronze=new Color("a28752");
        void Sword(Forge blade)
        {
            CanonGrip(blade,.32f,dark,wrap);
            blade.Arc(new(0,-.35f,0),Vector3.Right*.033f,Vector3.Up*.045f,.012f,bronze,count:14);
            blade.Stroke(new(0,.12f,-.17f),new(0,.12f,.17f),.041f,.041f,bronze,silver,Vector3.Right);
            void Blade(Vector3[] path,float[] widths)
            {
                for(int i=1;i<path.Length;i++)
                {
                    var a=path[i-1];var b=path[i];
                    float w=widths[i-1],v=widths[i];
                    blade.Stroke(a,b,w,v,dark,silver,Vector3.Right);
                    var across=Vector3.Right.Cross(b-a).Normalized();
                    blade.Stroke(a+across*w*.84f,b+across*v*.84f,w*.18f,v*.18f,silver,edge,Vector3.Right);
                }
            }
            Blade([new(0,.16f,0),new(0,.52f,.015f),new(0,.87f,.01f),
                new(0,1.23f,.07f),new(0,1.47f,.18f)],[.055f,.083f,.077f,.055f,0]);
            // Backward fishhook branch at the blade heel, not another welded sword.
            Blade([new(0,.43f,-.025f),new(0,.58f,-.18f),new(0,.81f,-.27f),
                new(0,.87f,-.34f),new(0,.72f,-.43f)],[.075f,.073f,.065f,.045f,0]);
        }
        Sword(right);
        if(actor.TwinBladeSocket is not {} socket)return;
        var left=new Forge();Sword(left);
        twinWeapon=left.Mount(socket);
        twinWeapon.Name="Canon_Sogyo_Left";

        MultiMeshInstance3D Batch(string name,Mesh mesh,Color color,int count)
        {
            var data=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
                Mesh=mesh,InstanceCount=count,
                CustomAabb=new Aabb(new(-4,-3,-4),new(8,8,8))};
            var batch=new MultiMeshInstance3D{Name=name,Multimesh=data,
                MaterialOverride=new StandardMaterial3D{AlbedoColor=color,
                    ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded},
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
                VisibilityRangeEnd=48};
            root.AddChild(batch);batch.Hide();
            return batch;
        }
        sogyoCord=Batch("Sogyo_RedCord",new CylinderMesh{TopRadius=.018f,
            BottomRadius=.018f,Height=1,RadialSegments=6,Rings=1},new("9d2637"),SogyoCordCount);
        sogyoTags=Batch("Sogyo_Plaques",new BoxMesh{Size=new(.070f,.18f,.035f)},
            new("d6c49c"),SogyoTagCount);
        sogyoCordData=new float[SogyoCordCount*12];
        sogyoTagData=new float[SogyoTagCount*12];
    }

    void ClearSogyoCord()
    {
        foreach(var part in new[]{sogyoCord,sogyoTags})
        {
            if(!GodotObject.IsInstanceValid(part))continue;
            part!.Hide();part.QueueFree();part.GetParent()?.RemoveChild(part);
        }
        sogyoCord=sogyoTags=null;
        sogyoCordData=sogyoTagData=null;
    }

    // Called again after the actual skeleton pose. No per-frame allocations
    // of meshes, nodes, arrays or materials, no additional simulated bodies.
    internal void UpdateSogyoCord()
    {
        if(sogyoCord==null||sogyoTags==null||twinWeapon==null||
            sogyoCordData==null||sogyoTagData==null)return;
        sogyoCord.Visible=sogyoTags.Visible=TwinVisible&&!Ending;
        if(!sogyoCord.Visible)return;
        var a=root.ToLocal(weapon.ToGlobal(new(0,-.35f,0)));
        var b=root.ToLocal(twinWeapon.ToGlobal(new(0,-.35f,0)));
        float sag=Mathf.Clamp(Mathf.Min(a.Y,b.Y)-.10f,0,.32f);
        Vector3 P(float t)=>a.Lerp(b,t)+(Vector3.Down*sag+Vector3.Back*.13f)*Mathf.Sin(Mathf.Pi*t);
        for(int i=0;i<SogyoCordCount;i++)
        {
            var start=P(i/(float)SogyoCordCount);
            var end=P((i+1)/(float)SogyoCordCount);
            var d=end-start;float len=d.Length();
            var axis=len>.00001f?d/len:Vector3.Up;
            var basis=new Basis(new Quaternion(Vector3.Up,axis)).ScaledLocal(new(1,Mathf.Max(.001f,len),1));
            PackSogyoTransform(sogyoCordData,i,basis,(start+end)*.5f);
        }
        for(int i=0;i<SogyoTagCount;i++)
        {
            float t=(i+1)/(float)(SogyoTagCount+1);
            var basis=Basis.Identity.Rotated(Vector3.Up,.19f*Mathf.Sin(clock*3+i));
            PackSogyoTransform(sogyoTagData,i,basis,P(t)+Vector3.Down*.09f);
        }
        // Submit the exact affine payload in two batches instead of 29
        // individual renderer calls. Arrays are reused, allocated only for
        // the paired school. Godot's Dummy backend retains the full buffer
        // but deliberately ignores the individual transform setter/getter.
        sogyoCord.Multimesh.Buffer=sogyoCordData;
        sogyoTags.Multimesh.Buffer=sogyoTagData;
    }

    // Godot MultiMesh 3D transform layout: three basis rows plus origin
    // components (12 floats, with no colors or custom data enabled).
    // Godot 6b1d9928d drivers/gles3/storage/mesh_storage.cpp 1651-1674.
    static void PackSogyoTransform(float[] data,int i,Basis basis,Vector3 origin)
    {
        int p=i*12;
        data[p]=basis.X.X;data[p+1]=basis.Y.X;data[p+2]=basis.Z.X;data[p+3]=origin.X;
        data[p+4]=basis.X.Y;data[p+5]=basis.Y.Y;data[p+6]=basis.Z.Y;data[p+7]=origin.Y;
        data[p+8]=basis.X.Z;data[p+9]=basis.Y.Z;data[p+10]=basis.Z.Z;data[p+11]=origin.Z;
    }
}
