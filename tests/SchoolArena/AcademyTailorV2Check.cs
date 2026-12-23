using Godot;
namespace Adventure;

public partial class AcademyTailorV2Check:Node3D
{
    public override async void _Ready()
    {
        try{await Actor.CheckAcademyTailorV2(this);GetTree().Quit();}
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
internal sealed partial class Actor
{
    static void AcademyNeed(bool ok,string why){if(!ok)throw new Exception("Academy tailor: "+why);}
    static void AcademySame(Transform3D a,Transform3D b,string why)
    {
        AcademyNeed(a.Origin.DistanceTo(b.Origin)<.0001f&&a.Basis.X.DistanceTo(b.Basis.X)<.0001f&&
            a.Basis.Y.DistanceTo(b.Basis.Y)<.0001f&&a.Basis.Z.DistanceTo(b.Basis.Z)<.0001f,why);
    }
    static MeshInstance3D[] AcademyMeshes(Actor a)=>a.Root.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>().ToArray();
    static void AcademyPattern(Actor old,Actor fresh,MeshInstance3D a,MeshInstance3D b,int columns,int rows,bool sleeve)
    {
        using var aa=a.Mesh.SurfaceGetArrays(0);using var bb=b.Mesh.SurfaceGetArrays(0);
        Vector3[] p=aa[(int)Mesh.ArrayType.Vertex].AsVector3Array(),q=bb[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var n=bb[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var ix=bb[(int)Mesh.ArrayType.Index].AsInt32Array();
        var uv=bb[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        var uv2=bb[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        AcademyNeed(p.Length==(columns+1)*(rows+1)&&q.Length==p.Length&&ix.Length==columns*rows*6,
            "same grid and triangle budget");
        AcademyNeed(ix.SequenceEqual(aa[(int)Mesh.ArrayType.Index].AsInt32Array())&&
            uv.SequenceEqual(aa[(int)Mesh.ArrayType.TexUV].AsVector2Array())&&
            uv2.SequenceEqual(aa[(int)Mesh.ArrayType.TexUV2].AsVector2Array()),"same topology/cloth coordinates");
        AcademyNeed(q.All(v=>v.IsFinite())&&n.All(v=>v.IsFinite()&&Mathf.Abs(v.LengthSquared()-1)<.01f),"finite normals");
        int changed=0;
        float max=0;
        for(int j=0;j<=rows;j++)
        for(int k=0;k<=columns;k++)
        {
            int v=j*(columns+1)+k;float delta=p[v].DistanceTo(q[v]);
            max=Mathf.Max(max,delta);if(delta>.015f)changed++;
            float t=(float)j/rows,u=(float)k/columns;
            if(t<=.12f||sleeve&&Mathf.Sin(Mathf.Tau*u)<=.000001f)
                AcademyNeed(delta<.0001f,"seat/shoulder/wrist leading clearance drift");
            if(k==columns)AcademyNeed(q[v].DistanceTo(q[v-columns])<.0001f,"pattern seam split");
        }
        AcademyNeed(changed>p.Length*.1f&&max>.032f&&max<.115f,"substantive bounded drape");
        if(!sleeve)
        for(int j=0;j<=rows;j++){
            float t=(float)j/rows,side=uv2[j*(columns+1)].X*2-1;
            float oldMin=float.MaxValue,newMin=float.MaxValue;
            for(int k=0;k<=columns;k++){
                int v=j*(columns+1)+k;
                oldMin=Mathf.Min(oldMin,new Vector2(p[v].X-side*.018f*t,p[v].Z).Length());
                newMin=Mathf.Min(newMin,new Vector2(q[v].X-side*.018f*t,q[v].Z).Length());
                AcademyNeed(Mathf.Abs(q[v].Y-p[v].Y)<.019f,"original hem height envelope");
            }
            AcademyNeed(newMin>=oldMin-.0002f,"no reduced minimum leg ring clearance");
        }
        for(int i=0;i<ix.Length;i+=3)AcademyNeed((q[ix[i+1]]-q[ix[i]]).Cross(q[ix[i+2]]-q[ix[i]]).LengthSquared()>1e-14f,
            "collapsed triangle");
        var m=(ShaderMaterial)b.MaterialOverride;var m0=(ShaderMaterial)a.MaterialOverride;
        AcademyNeed(!m0.GetShaderParameter("academy_tailor_v2").AsBool()&&m.GetShaderParameter("academy_tailor_v2").AsBool(),
            "isolated actual surface branch");
        AcademyNeed(m.GetShaderParameter("pigment").AsColor()==m0.GetShaderParameter("pigment").AsColor()&&
            m.GetShaderParameter("piping").AsColor()==m0.GetShaderParameter("piping").AsColor()&&
            m.GetShaderParameter("academy_blue").AsBool()==m0.GetShaderParameter("academy_blue").AsBool(),"existing palette");
        var copy=AcademyMeshes(fresh).FirstOrDefault(v=>v.Skin!=null&&v.MaterialOverride==m&&
             v.Mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length==q.Length);
        AcademyNeed(copy!=null&&b.Layers==0,"actual bound skin");
        using var skin=copy!.Mesh.SurfaceGetArrays(0);
        var ids=skin[(int)Mesh.ArrayType.Bones].AsInt32Array();var ws=skin[(int)Mesh.ArrayType.Weights].AsFloat32Array();
        AcademyNeed(ids.Length==q.Length*4&&ids.Length==ws.Length,"real skin weights");
        for(int i=0;i<ws.Length;i+=4)AcademyNeed(float.IsFinite(ws[i]+ws[i+1]+ws[i+2]+ws[i+3])&&
            Mathf.Abs(ws[i]+ws[i+1]+ws[i+2]+ws[i+3]-1)<.001f&&
            Enumerable.Range(0,4).All(k=>ids[i+k]>=0&&ids[i+k]<fresh.bones.GetBoneCount()),"normalized actual joint weights");
        GD.Print($"TAILOR {(sleeve?"sleeve":"hakama")} changed {changed}/{q.Length}, max delta {max:F4}, same {ix.Length/3} tris");
    }
    internal static async Task CheckAcademyTailorV2(Node3D scene)
    {
        bool prior=AcademyTailorV2Enabled,sculpt=HeroUniformSculptEnabled,hero=HeroAtelier2Enabled;
        try
        {
            HeroUniformSculptEnabled=true;HeroAtelier2Enabled=true;
            int pairs=0,frames=0;
            foreach(var look in new[]{
                Look.Dusk with{Outfit=Look.Academy,Fabric=2,Accent=7},
                Look.Dawn with{Outfit=Look.Academy,Fabric=2,Accent=7,Build=Look.Lean},
                Look.Dusk with{Outfit=Look.Academy,Fabric=2,Accent=3,Build=Look.Broad}})
            {
                AcademyTailorV2Enabled=false;var old=new Actor(scene,1,"Tailor legacy",look:look);
                AcademyTailorV2Enabled=true;var fresh=new Actor(scene,1,"Tailor experimental",look:look);
                try
                {
                    AcademyNeed(!old.academyTailorV2&&fresh.academyTailorV2&&!fresh.heroAtelier2,"scope/default/hero isolation");
                    var a=AcademyMeshes(old).Where(m=>m.Name.ToString()=="Sleeve").ToArray();
                    var b=AcademyMeshes(fresh).Where(m=>m.Name.ToString()=="Sleeve").ToArray();
                    AcademyNeed(a.Length==2&&b.Length==2&&old.trouser.All(m=>m!=null)&&fresh.trouser.All(m=>m!=null),"actual owned cloth parts");
                    for(int i=0;i<2;i++)
                    {
                        AcademyPattern(old,fresh,a[i],b[i],48,30,true);
                        AcademyPattern(old,fresh,old.trouser[i]!,fresh.trouser[i]!,96,30,false);
                    }
                    // Same skeleton, sockets, and real grounded/aerial melee
                    // poses. CPU parity only; no GPU clipping or render claim.
                    old.SwordStyle=fresh.SwordStyle=0;
                    for(int phase=0;phase<4;phase++)
                    {
                        if(phase==1){old.BeginStrike(3);fresh.BeginStrike(3);}
                        if(phase==2){
                            old.CancelStrike();fresh.CancelStrike();old.InAir=fresh.InAir=true;
                            old.VerticalSpeed=fresh.VerticalSpeed=2;old.BeginStrike(2,true);fresh.BeginStrike(2,true);
                        }
                        if(phase==3){old.CancelStrike();fresh.CancelStrike();old.InAir=fresh.InAir=false;old.VerticalSpeed=fresh.VerticalSpeed=0;}
                        for(int i=0;i<24;i++)
                        {
                            float t=phase+i/60f;
                            old.LocalMotion=fresh.LocalMotion=phase==0?new(1,0,-2):Vector3.Zero;
                            old.Pose(t,1f/60f,phase==0);fresh.Pose(t,1f/60f,phase==0);
                            AcademySame(old.Rig.WeaponSocket.GlobalTransform,fresh.Rig.WeaponSocket.GlobalTransform,"actual weapon");
                            AcademySame(old.TwinBladeSocket!.GlobalTransform,fresh.TwinBladeSocket!.GlobalTransform,"actual twin grip");
                            AcademyNeed(old.bones.GetBoneCount()==fresh.bones.GetBoneCount(),"joint count");
                            for(int k=0;k<old.bones.GetBoneCount();k++)
                                AcademySame(old.bones.GetBoneGlobalPose(k),fresh.bones.GetBoneGlobalPose(k),"actual bone pose");
                            frames++;
                        }
                    }
                    pairs++;
                }
                finally
                {
                    old.Root.QueueFree();fresh.Root.QueueFree();
                    await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
                }
            }
            // Actual old default Dusk and a foreign-origin Academy outfit
            // remain outside the experiment even while both flags are on.
            var dusk=new Actor(scene,1,"Dusk control",look:Look.Dusk);
            var other=new Actor(scene,2,"Foreign control",look:Look.Default(2) with{Outfit=Look.Academy});
            try{AcademyNeed(!dusk.academyTailorV2&&!other.academyTailorV2,"nonacademy/foreign scope");}
            finally{dusk.Root.QueueFree();other.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);}
            GD.Print($"ACADEMY TAILOR V2 PASS {pairs} actual build pairs, {frames} live paired poses, skin+UV+socket parity, isolated materials, unchanged topology");
        }
        finally
        {
            AcademyTailorV2Enabled=prior;HeroUniformSculptEnabled=sculpt;HeroAtelier2Enabled=hero;
        }
    }
}
