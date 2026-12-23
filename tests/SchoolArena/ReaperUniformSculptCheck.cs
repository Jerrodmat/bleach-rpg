using Godot;
using Adventure;

// Actual constructed service uniforms, skin binding and paired sampled poses;
// headless CPU geometry only. Do not mistake this for a rendered screenshot.
public partial class ReaperUniformSculptCheck : Node3D
{
    const float Eps=.0001f;
    void Need(bool pass,string detail){if(!pass)throw new Exception(detail);}
    MeshInstance3D[] Meshes(Actor a)=>a.Root.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>().ToArray();
    MeshInstance3D[] Named(Actor a,string name)=>Meshes(a).Where(m=>m.Name.ToString()==name).ToArray();
    static Vector3[] Points(MeshInstance3D m)=>m.Mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
    static int Length(MeshInstance3D m)=>Points(m).Length;
    static int Tris(MeshInstance3D m)=>m.Mesh.GetFaces().Length/3;
    void Same(Transform3D a,Transform3D b,string name)
    {
        Need(a.Origin.DistanceTo(b.Origin)<Eps &&
            a.Basis.X.DistanceTo(b.Basis.X)<Eps &&
            a.Basis.Y.DistanceTo(b.Basis.Y)<Eps &&
            a.Basis.Z.DistanceTo(b.Basis.Z)<Eps,name+" joint drift");
    }

    Actor Make(int route,Look l,bool enabled){
        Actor.HeroUniformSculptEnabled=enabled;
        return new Actor(this,route,"Uniform sculpture QA",look:l);
    }

    void Skinned(Actor a,MeshInstance3D part)
    {
        var copy=Meshes(a).FirstOrDefault(m=>m.Skin!=null&&m.MaterialOverride==part.MaterialOverride&&Length(m)==Length(part));
        Need(copy!=null&&part.Layers==0,part.Name+" not bound to actual deform rig");
        using var data=copy!.Mesh.SurfaceGetArrays(0);
        var bones=data[(int)Mesh.ArrayType.Bones].AsInt32Array();
        var weights=data[(int)Mesh.ArrayType.Weights].AsFloat32Array();
        Need(bones.Length==4*Length(copy)&&weights.Length==bones.Length,part.Name+" malformed skin");
        for(int i=0;i<weights.Length;i+=4)
            Need(float.IsFinite(weights[i]+weights[i+1]+weights[i+2]+weights[i+3])&&
                Mathf.Abs(weights[i]+weights[i+1]+weights[i+2]+weights[i+3]-1)<.001f,part.Name+" unnormalized skin");
    }

    void PoseSame(Actor old,Actor fresh)
    {
        const float dt=1f/60;
        old.SwordStyle=fresh.SwordStyle=0;
        for(int phase=0;phase<4;phase++)
        {
            if(phase==1){old.BeginStrike(3);fresh.BeginStrike(3);}
            if(phase==2)
            {
                old.CancelStrike();fresh.CancelStrike();
                old.InAir=fresh.InAir=true;
                old.VerticalSpeed=fresh.VerticalSpeed=2;
                old.BeginStrike(2,true);fresh.BeginStrike(2,true);
            }
            if(phase==3){old.CancelStrike();fresh.CancelStrike();old.InAir=fresh.InAir=false;old.VerticalSpeed=fresh.VerticalSpeed=0;}
            int frames=phase==1?32:phase==2?26:12;
            for(int i=0;i<frames;i++)
            {
                float t=phase+i*dt;
                old.LocalMotion=fresh.LocalMotion=phase==0?new(1,0,-2):Vector3.Zero;
                old.Pose(t,dt,phase==0);fresh.Pose(t,dt,phase==0);
                Same(old.Rig.WeaponSocket.GlobalTransform,fresh.Rig.WeaponSocket.GlobalTransform,"right sword");
                Same(old.TwinBladeSocket!.GlobalTransform,fresh.TwinBladeSocket!.GlobalTransform,"left sword");
                for(int side=0;side<2;side++)
                {
                    Same(old.RimeElbow(side).GlobalTransform,fresh.RimeElbow(side).GlobalTransform,"elbow");
                    Same(old.RimeKnee(side).GlobalTransform,fresh.RimeKnee(side).GlobalTransform,"knee");
                    Same(old.RimeFoot(side).GlobalTransform,fresh.RimeFoot(side).GlobalTransform,"foot");
                }
            }
        }
    }
    void Check( Look l)
    {
        var old=Make(1,l,false);var fresh=Make(1,l,true);
        try{
            var sleeves=Named(fresh,"Sleeve");var original=Named(old,"Sleeve");
            Need(sleeves.Length==2&&original.Length==2,"two actual primary sleeves");
            for(int i=0;i<2;i++)
            {
                var a=sleeves[i];var b=original[i];var box=a.GetAabb();var prior=b.GetAabb();
                GD.Print($"SCULPT sleeve outfit {l.Outfit} {i} minY {prior.Position.Y:F3}->{box.Position.Y:F3}, width {prior.Size.X:F3}->{box.Size.X:F3}, tris {Tris(b)}->{Tris(a)}");
                Need(Length(a)==49*31&&Length(b)==49*25&&Tris(a)==48*30*2&&Tris(b)==48*24*2,"actual cuff topology");
                Need(box.Position.Y<prior.Position.Y-.06f&&box.Size.X>prior.Size.X+.04f,"dramatic lower and wider profile");
                // Folded return is inside the live opening at the same angular
                // sample, and raised inside the sleeve instead of a detached ring.
                var p=Points(a);
                Vector3 lip=p[24*49+12],turn=p[27*49+12],end=p[30*49+12];
                Need(turn.Z<lip.Z-.020f&&end.Y>lip.Y+.035f&&end.DistanceTo(lip)<.08f,"turned cloth return");
                Need(a.MaterialOverride==b.MaterialOverride || (a.MaterialOverride is ShaderMaterial ma&&b.MaterialOverride is ShaderMaterial mb&&
                    ma.GetShaderParameter("piping").AsColor()==mb.GetShaderParameter("piping").AsColor()&&
                    ma.GetShaderParameter("pigment").AsColor()==mb.GetShaderParameter("pigment").AsColor()),"existing dye altered");
                Skinned(fresh,a);
            }
            foreach(var name in new[]{"TabiSock","WarajiSole","WarajiTies"})
            {
                var pieces=Named(fresh,name);
                Need(pieces.Length==2&&Named(old,name).Length==0,"native footwear branch "+name);
                foreach(var p in pieces)
                {
                    Need(Tris(p)>0&&Tris(p)<800&&Points(p).All(v=>v.IsFinite()),"bounded original shoe geometry");
                    Skinned(fresh,p);
                    using var surface=p.Mesh.SurfaceGetArrays(0);
                    var normals=surface[(int)Mesh.ArrayType.Normal].AsVector3Array();
                    var verts=Points(p);
                    Need(normals.Length==verts.Length&&normals.All(v=>v.IsFinite()),"shoe normals invalid");
                    if(name!="WarajiTies")
                    {
                        var outward=Enumerable.Range(0,verts.Length).Where(i=>Mathf.Abs(verts[i].X)>.075f&&verts[i].Z<.025f&&verts[i].Z>-.15f).ToArray();
                        Need(outward.Length>0&&outward.Average(i=>normals[i].X*Mathf.Sign(verts[i].X))>.25f,"shoe sides facing inward");
                    }
                    if(name=="WarajiSole")Need(Mathf.Abs(p.GetAabb().Position.Y+.12f)<Eps&&Mathf.Abs(p.GetAabb().Position.Z+.284f)<Eps,"sole contact/length changed");
                    if(name=="TabiSock")
                    {
                        // Beyond the vamp, every triangle is on one side of
                        // the actual split. Both separately modeled toes project.
                        var v=p.Mesh.GetFaces();int medial=0,lateral=0;
                        for(int n=0;n<v.Length;n+=3)
                        {
                            if(v[n].Z>-.211f||v[n+1].Z>-.211f||v[n+2].Z>-.211f)continue;
                            float lo=Mathf.Min(v[n].X,Mathf.Min(v[n+1].X,v[n+2].X));
                            float hi=Mathf.Max(v[n].X,Mathf.Max(v[n+1].X,v[n+2].X));
                            Need(lo>.003f||hi<-.003f,"toe split welded");
                            if(lo>0)medial++;else lateral++;
                        }
                        Need(medial>0&&lateral>0,"both distinct toe shells missing");
                    }
                }
            }
            PoseSame(old,fresh);
        }finally{old.Root.Free();fresh.Root.Free();}
    }
    void Excluded(int route,Look look){
        var a=Make(route,look,false);var b=Make(route,look,true);
        try{
            Need(Named(b,"TabiSock").Length==0,"foreign outfit got service shoes");
            var first=Meshes(a).Select(m=>m.Mesh?.GetAabb()).ToArray();
            var second=Meshes(b).Select(m=>m.Mesh?.GetAabb()).ToArray();
            Need(first.SequenceEqual(second),"foreign outfit mesh changed");
        }finally{a.Root.Free();b.Root.Free();}
    }
    public override void _Ready()
    {
        bool prior=Actor.HeroUniformSculptEnabled;
        try{
            Check(Look.Dusk);Check(Look.Dawn with{Build=Look.Lean});Check(Look.Dusk with{Build=Look.Broad,Fabric=2});
            Check(Look.Dusk with{Outfit=Look.Academy,Fabric=2,Accent=7});Check(Look.Dawn with{Outfit=Look.Academy,Fabric=2,Accent=3});
            Excluded(1,Look.River);Excluded(2,Look.Default(2) with{Outfit=7});
            Excluded(3,Look.Default(3));Excluded(0,Look.Default(0) with{Outfit=Look.School});
            GD.Print("PASS 5 actual uniform pairs: cuff/lining, split tabi, original sole plane, real skin arrays and 410 paired rig samples; four foreign wardrobe controls unchanged.");
            GetTree().Quit();
        }catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{Actor.HeroUniformSculptEnabled=prior;}
    }
}
