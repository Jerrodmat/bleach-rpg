using Godot;
namespace Adventure;
public partial class HeroPortraitV3Check:Node3D
{
    public override async void _Ready()
    {
        try{await Actor.CheckHeroPortraitV3(this);GetTree().Quit();}
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
internal sealed partial class Actor
{
    static void PortraitV3Need(bool ok,string why){if(!ok)throw new Exception("Hero portrait V3: "+why);}
    static bool PortraitV3Near(Vector2 p,Vector2 a,Vector2 b,Vector2 c)
    {
        float d=(b-a).Cross(c-a);
        if(Mathf.Abs(d)>1e-10f)
        {
            float u=(p-a).Cross(c-a)/d,v=(b-a).Cross(p-a)/d;
            if(u>=-.0001f&&v>=-.0001f&&u+v<=1.0001f)return true;
        }
        float Distance(Vector2 x,Vector2 y)
        {
            Vector2 e=y-x;
            float f=Mathf.Clamp((p-x).Dot(e)/Mathf.Max(1e-10f,e.LengthSquared()),0,1);
            return p.DistanceTo(x+e*f);
        }
        return Mathf.Min(Distance(a,b),Mathf.Min(Distance(b,c),Distance(c,a)))<=.00035f;
    }
    static Vector2 PortraitXY(Vector3 p)=>new(p.X,p.Y);
    static (float Area,int Iris,int White,int Points) PortraitV3Coverage(Actor a)
    {
        var m=(ArrayMesh)a.expression!.Mesh;
        string[] names=["Focus","Blink","Exert","GazeLeft","GazeRight","Wince","Smirk"];
        PortraitV3Need(m.GetBlendShapeCount()==names.Length&&m.GetSurfaceCount()==1,"actual seven expression keys");
        for(int j=0;j<names.Length;j++)PortraitV3Need(m.GetBlendShapeName(j).ToString()==names[j],"key sequence");
        using var arr=m.SurfaceGetArrays(0);
        var points=arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var ix=arr[(int)Mesh.ArrayType.Index].AsInt32Array();
        var color=arr[(int)Mesh.ArrayType.Color].AsColorArray();
        var all=new Vector3[8][];all[0]=points;
        var shapes=m.SurfaceGetBlendShapeArrays(0);
        PortraitV3Need(shapes.Count==7&&color.Length==points.Length&&ix.All(i=>i>=0&&i<points.Length),"actual index/key arrays");
        for(int k=0;k<7;k++)all[k+1]=shapes[k][(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var cache=a.heroPortraitV3?HeroPortraitFaces:Faces;
        PortraitV3Need(cache.TryGetValue((a.race,a.female),out var face),"actual imported sculpt cache");
        foreach(var pose in all)
            PortraitV3Need(pose.Length==points.Length&&pose.All(v=>v.IsFinite()&&v.Z<-.045f),"actual face geometry projection outside skull");
        bool[] white=new bool[points.Length],iris=new bool[points.Length];
        float[] lift=new float[points.Length];
        for(int j=0;j<points.Length;j++)
        {
            var p=points[j];lift[j]=face.Surface.Project(PortraitXY(p),0).Z-p.Z;
            if(Mathf.Abs(p.X)<.015f||Mathf.Abs(p.X)>.16f||p.Y<-.05f||p.Y>.05f)continue;
            white[j]=color[j].IsEqualApprox(new Color("fff6f0"))&&Mathf.Abs(lift[j]-.0024f)<.00009f;
            iris[j]=new[]{.0037f,.0042f,.0048f,.0054f,.0058f,.0064f}.Any(v=>Mathf.Abs(lift[j]-v)<.00009f);
        }
        var tris=new List<(int A,int B,int C)>();float area=0;
        for(int i=0;i<ix.Length;i+=3)
        {
            int p=ix[i],q=ix[i+1],r=ix[i+2];
            if(!white[p]||!white[q]||!white[r])continue;
            tris.Add((p,q,r));
            area+=.5f*Mathf.Abs((PortraitXY(points[q])-PortraitXY(points[p])).Cross(PortraitXY(points[r])-PortraitXY(points[p])));
        }
        var selected=Enumerable.Range(0,points.Length).Where(i=>iris[i]).ToArray();
        PortraitV3Need(tris.Count>20&&selected.Length>60&&area>0,"actual white/iris surfaces");
        int miss=0;
        for(int k=0;k<all.Length;k++)
        foreach(int side in new[]{-1,1})
        {
            int[] ids=selected.Where(i=>Mathf.Sign(points[i].X)==side).ToArray();
            PortraitV3Need(ids.Length>20,"actual bilateral iris");
            if(k==2||(k==6&&side<0))
            {
                var p=PortraitXY(all[k][ids[0]]);
                PortraitV3Need(ids.All(i=>PortraitXY(all[k][i]).DistanceTo(p)<.00003f),"fully closed iris");
                continue;
            }
            foreach(int j in ids)
            {
                Vector2 p=PortraitXY(all[k][j]);
                if(!tris.Any(t=>PortraitV3Near(p,PortraitXY(all[k][t.A]),PortraitXY(all[k][t.B]),PortraitXY(all[k][t.C]))))miss++;
                // Must project on the actual variant's surface at this key,
                // not on a fixed old skull or on an arbitrary flat overlay.
                PortraitV3Need(Mathf.Abs(face.Surface.Project(p,0).Z-all[k][j].Z-lift[j])<.00012f,"iris actual projected face");
            }
        }
        PortraitV3Need(miss==0,"iris outside real painted aperture in "+miss+" states/vertices");
        return(area,selected.Length,tris.Count,points.Length);
    }
    static void PortraitV3Same(Transform3D a,Transform3D b,string why)
    {
        PortraitV3Need(a.Origin.DistanceTo(b.Origin)<.0001f&&a.Basis.X.DistanceTo(b.Basis.X)<.0001f&&
            a.Basis.Y.DistanceTo(b.Basis.Y)<.0001f&&a.Basis.Z.DistanceTo(b.Basis.Z)<.0001f,why);
    }
    internal static async Task CheckHeroPortraitV3(Node3D scene)
    {
        bool prev=HeroPortraitV3Enabled,manga=MangaEyeArtEnabled,atelier=HeroAtelier2Enabled;
        try
        {
            MangaEyeArtEnabled=true;HeroAtelier2Enabled=false;
            int pairs=0,frames=0;
            foreach(int build in new[]{Look.Athletic,Look.Lean,Look.Broad})
            {
                var look=Look.Dusk with{Build=build,Mark=0};
                HeroPortraitV3Enabled=false;var old=new Actor(scene,1,"Original hero portrait",look:look);
                HeroPortraitV3Enabled=true;var fresh=new Actor(scene,1,"V3 hero portrait",look:look);
                try
                {
                    PortraitV3Need(!old.heroPortraitV3&&fresh.heroPortraitV3&&!fresh.heroAtelier2,"default/scope");
                    var a=PortraitV3Coverage(old);var b=PortraitV3Coverage(fresh);
                    float ratio=b.Area/a.Area;
                    PortraitV3Need(ratio>1.4f&&ratio<1.9f&&b.Points<a.Points*1.30f,"readability improvement or bounded tessellation");
                    var baseline=Faces[(1,false)];var candidate=HeroPortraitFaces[(1,false)];
                    PortraitV3Need(baseline.Skull!=candidate.Skull&&baseline.Skull.GetFaces().Length==candidate.Skull.GetFaces().Length,"separate original skull asset topology");
                    foreach(float x in new[]{-.12f,-.06f,.03f,.12f})
                    {
                        // Upper face/temple preserved; changes below the eye
                        // plane are legitimate and evaluated on new projection.
                        var p=new Vector2(x,.09f);
                        PortraitV3Need(baseline.Surface.Project(p,0).DistanceTo(candidate.Surface.Project(p,0))<.0001f,"hairline anchor");
                    }
                    PortraitV3Need(old.crownLocks!.Mesh==fresh.crownLocks!.Mesh&&
                        old.forelock!.Mesh!=fresh.forelock!.Mesh&&((ArrayMesh)fresh.forelock.Mesh).GetBlendShapeCount()==3&&
                        fresh.forelock.Mesh.GetFaces().Length==old.forelock.Mesh.GetFaces().Length,"same scalp and live Gale bend keys/budget");
                    var p0=old.forelock!.Mesh!.GetAabb();var p1=fresh.forelock!.Mesh!.GetAabb();
                    PortraitV3Need(p1.End.Y<p0.End.Y-.03f&&p1.End.Z>p0.End.Z+.06f,"meaningful lower swept crest");
                    PortraitV3Need(FringeDepth.TryGetValue((12,true),out var oldShadow)&&
                        FringeDepth.TryGetValue((3012,true),out var newShadow)&&oldShadow!=newShadow,
                        "own actual rebuilt fringe shadow cache");
                    GD.Print($"HERO PORTRAIT V3 build={build} actual paint area {a.Area:F6}->{b.Area:F6} ({ratio:F3}x), tris {a.White}->{b.White}, iris vertices {a.Iris}->{b.Iris}, points {a.Points}->{b.Points}");
                    for(int i=0;i<60;i++)
                    {
                        float t=i/60f;
                        if(i==10){old.BeginStrike(3);fresh.BeginStrike(3);}
                        if(i==31){old.CancelStrike();fresh.CancelStrike();old.InAir=fresh.InAir=true;old.BeginStrike(2,true);fresh.BeginStrike(2,true);}
                        old.ExpressionPreview=fresh.ExpressionPreview=1+i/10;
                        old.Pose(t,1f/60f,false);fresh.Pose(t,1f/60f,false);
                        PortraitV3Same(old.head.GlobalTransform,fresh.head.GlobalTransform,"head anchor");
                        PortraitV3Same(old.Rig.WeaponSocket.GlobalTransform,fresh.Rig.WeaponSocket.GlobalTransform,"actual sword socket");
                        PortraitV3Same(old.TwinBladeSocket!.GlobalTransform,fresh.TwinBladeSocket!.GlobalTransform,"actual twin socket");
                        PortraitV3Need(old.bones.GetBoneCount()==fresh.bones.GetBoneCount(),"bone count");
                        for(int k=0;k<old.bones.GetBoneCount();k++)PortraitV3Same(old.bones.GetBoneGlobalPose(k),fresh.bones.GetBoneGlobalPose(k),"actual skeleton pose");
                        for(int k=0;k<7;k++)PortraitV3Need(Mathf.Abs(old.expression!.GetBlendShapeValue(k)-fresh.expression!.GetBlendShapeValue(k))<.0001f,"actual expression timing");
                        frames++;
                    }
                    pairs++;
                }
                finally
                {
                    old.Root.QueueFree();fresh.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
                }
            }
            var female=new Actor(scene,1,"Female control",look:Look.Dawn);
            var academy=new Actor(scene,1,"Academy control",look:Look.Dusk with{Outfit=Look.Academy});
            var other=new Actor(scene,2,"Foreign control",look:Look.Default(2));
            try{PortraitV3Need(!female.heroPortraitV3&&!academy.heroPortraitV3&&!other.heroPortraitV3,"mixed actors unchanged");}
            finally{female.Root.QueueFree();academy.Root.QueueFree();other.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);}
            if(HeroArt.Value!=null)
            {
                HeroAtelier2Enabled=true;var both=new Actor(scene,1,"Existing Hero Atelier control",look:Look.Dusk);
                try{PortraitV3Need(both.heroAtelier2&&!both.heroPortraitV3,"existing Hero Atelier priority");}
                finally{both.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);}
            }
            HeroAtelier2Enabled=false;MangaEyeArtEnabled=false;var classic=new Actor(scene,1,"Classic eye control",look:Look.Dusk);
            try{PortraitV3Need(!classic.heroPortraitV3,"classic eye A/B priority");}
            finally{classic.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);}
            GD.Print($"HERO PORTRAIT V3 PASS {pairs} actual build pairs, actual 8 projected expression states, {frames} paired posed frames/socket+bone parity, own cache and no default/cross-over");
        }
        finally{HeroPortraitV3Enabled=prev;MangaEyeArtEnabled=manga;HeroAtelier2Enabled=atelier;}
    }
}
