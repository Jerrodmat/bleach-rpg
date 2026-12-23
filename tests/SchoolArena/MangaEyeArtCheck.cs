using Godot;
namespace Adventure;

// No renderer pixels: inspect native actual ArrayMesh vertices and seven
// expression target arrays that the game submits to the real portrait.
internal sealed partial class Actor
{
    internal MeshInstance3D EyeArtExpressionForTest=>expression!;
    internal float EyeArtProjectionLiftForTest(Vector3 v)
    {
        if(!(heroAtelier2?HeroFaces:Faces).TryGetValue((race,female),out var face))throw new Exception("actual imported sculpt missing");
        return face.Surface.Project(new(v.X,v.Y),0).Z-v.Z;
    }
}
public partial class MangaEyeArtCheck : Node3D
{
    static void Need(bool v,string why){if(!v)throw new Exception(why);}
    static Vector2 XY(Vector3 v)=>new(v.X,v.Y);
    static (Vector3[][] P,int[] I,Color[] C) Actual(MeshInstance3D part)
    {
        var m=(ArrayMesh)part.Mesh;
        Need(m.GetBlendShapeCount()==7&&m.GetSurfaceCount()==1,"native facial key/surface count");
        using var a=m.SurfaceGetArrays(0);
        var points=a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var ix=a[(int)Mesh.ArrayType.Index].AsInt32Array();
        var colors=a[(int)Mesh.ArrayType.Color].AsColorArray();
        var all=new Vector3[8][];all[0]=points;
        var shapes=m.SurfaceGetBlendShapeArrays(0);
        Need(shapes.Count==7,"native mesh did not expose seven blend target arrays");
        for(int i=0;i<7;i++)all[i+1]=shapes[i][(int)Mesh.ArrayType.Vertex].AsVector3Array();
        foreach(var s in all)Need(s.Length==points.Length&&s.All(v=>float.IsFinite(v.X+v.Y+v.Z)),"native projected target points");
        Need(colors.Length==points.Length&&ix.All(i=>i>=0&&i<points.Length),"native color/index topology");
        return(all,ix,colors);
    }
    static bool NearTri(Vector2 p,Vector2 a,Vector2 b,Vector2 c)
    {
        // Test the actual triangulated white surface, independent of ClipEye.
        // The small 0.35 mm tolerance covers nonlinear interpolation across
        // independently tessellated stroke edges, not entire painted pixels.
        float d=(b-a).Cross(c-a);
        if(Mathf.Abs(d)>1e-10f){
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
    static (int Miss,int Iris,int White) Coverage(Actor a,MeshInstance3D expr,MeshInstance3D? overlay,bool requireClosed)
    {
        var (lid,indices,colors)=Actual(expr);
        bool[] isWhite=new bool[lid[0].Length];bool[] isIris=new bool[lid[0].Length];
        for(int i=0;i<lid[0].Length;i++)
        {
            Vector3 p=lid[0][i];
            if(Mathf.Abs(p.X)<.015f||Mathf.Abs(p.X)>.16f||p.Y<-.05f||p.Y>.05f)continue;
            float lift=a.EyeArtProjectionLiftForTest(p);
            isWhite[i]=colors[i].IsEqualApprox(new Color("fff6f0"))&&Mathf.Abs(lift-.0024f)<.00009f;
            isIris[i]=new[]{.0037f,.0042f,.0048f,.0054f,.0058f,.0064f}.Any(x=>Mathf.Abs(lift-x)<.00009f);
        }
        var triangles=new List<(int A,int B,int C)>();
        for(int i=0;i<indices.Length;i+=3)
            if(isWhite[indices[i]]&&isWhite[indices[i+1]]&&isWhite[indices[i+2]])
                triangles.Add((indices[i],indices[i+1],indices[i+2]));
        Need(triangles.Count>20,"actual sclera geometry unavailable");
        var irises=overlay==null?lid:Actual(overlay).P;
        var selected=overlay==null?Enumerable.Range(0,isIris.Length).Where(i=>isIris[i]).ToArray():
            Enumerable.Range(0,irises[0].Length).ToArray();
        Need(selected.Length>60,"actual iris geometry unavailable");
        int misses=0;
        for(int k=0;k<8;k++)
        {
            // Blink and left wince fully close. New iris triangle vertices
            // must collapse to the seam (no visible lens or catchlight).
            foreach(int side in new[]{-1,1})
            {
                var ids=selected.Where(i=>Mathf.Sign(irises[0][i].X)==side).ToArray();
                Need(ids.Length>20,"one eye missing");
                if(k==2||(k==6&&side<0))
                {
                    if(requireClosed){
                        Vector2 first=XY(irises[k][ids[0]]);
                        Need(ids.All(i=>XY(irises[k][i]).DistanceTo(first)<.00003f),"iris did not disappear on closed key");
                    }
                    continue;
                }
                foreach(int i in ids)
                {
                    Vector2 p=XY(irises[k][i]);
                    bool inside=triangles.Any(t=>NearTri(p,XY(lid[k][t.A]),XY(lid[k][t.B]),XY(lid[k][t.C])));
                    if(!inside)misses++;
                }
            }
        }
        return(misses,selected.Length,triangles.Count);
    }
    static float LashTip(Actor a,MeshInstance3D expr)
    {
        var (v,_,c)=Actual(expr);float far=0;
        for(int i=0;i<v[0].Length;i++)
        {
            var p=v[0][i];
            if(Mathf.Abs(p.X)>.102f&&p.Y>0&&p.Y<.075f&&c[i].IsEqualApprox(new Color("140f1c"))
                &&Mathf.Abs(a.EyeArtProjectionLiftForTest(p)-.007f)<.00009f)
                far=Mathf.Max(far,Mathf.Abs(p.X));
        }
        Need(far>.1f,"actual outer angular lash unavailable");
        return far;
    }
    Actor Make(int race,Look look,bool art){
        Actor.MangaEyeArtEnabled=art;return new Actor(this,race,"Eye ink QA",look:look);
    }
    static void Same(Transform3D a,Transform3D b,string noun)
    {
        Need(a.Origin.DistanceTo(b.Origin)<.0001f&&a.Basis.X.DistanceTo(b.Basis.X)<.0001f&&
            a.Basis.Y.DistanceTo(b.Basis.Y)<.0001f&&a.Basis.Z.DistanceTo(b.Basis.Z)<.0001f,noun+" changed pose");
    }
    void Poses(Actor a,Actor b)
    {
        const float dt=1f/60;
        for(int i=0;i<30;i++)
        {
            if(i==8){a.BeginStrike(3);b.BeginStrike(3);}
            if(i==19){a.CancelStrike();b.CancelStrike();a.InAir=b.InAir=true;a.BeginStrike(2,true);b.BeginStrike(2,true);}
            a.ExpressionPreview=b.ExpressionPreview=1+i/8;
            a.Pose(i*dt,dt,false);b.Pose(i*dt,dt,false);
            Same(a.Rig.WeaponSocket.GlobalTransform,b.Rig.WeaponSocket.GlobalTransform,"weapon");
            Same(a.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot").GlobalTransform,
                b.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot").GlobalTransform,"head");
            for(int k=0;k<7;k++)Need(Mathf.Abs(a.EyeArtExpressionForTest.GetBlendShapeValue(k)-b.EyeArtExpressionForTest.GetBlendShapeValue(k))<.0001f,"face key timing changed");
        }
    }
    public override void _Ready()
    {
        bool prior=Actor.MangaEyeArtEnabled;
        try{
            int oldMisses=0,newMisses=0,coverage=0;
            foreach(int race in new[]{0,1,2,4,5})
            foreach(bool female in new[]{false,true})
            {
                var look=Look.Portrait(race,female).Style with{Mark=0};
                var a=Make(race,look,false);var b=Make(race,look,true);
                try{
                    var old=Coverage(a,a.EyeArtExpressionForTest,null,false);
                    var fresh=Coverage(b,b.EyeArtExpressionForTest,null,true);
                    GD.Print($"MANGA EYE {race} female {female} native outside {old.Miss}->{fresh.Miss}, iris {old.Iris}/{fresh.Iris}, white tris {old.White}/{fresh.White}");
                    oldMisses+=old.Miss;newMisses+=fresh.Miss;coverage+=fresh.Iris;
                    Need(fresh.Miss==0&&old.Iris==fresh.Iris&&old.White==fresh.White,"iris escapes real aperture or existing eye geometry changed");
                    var orig=Actual(a.EyeArtExpressionForTest);var candidate=Actual(b.EyeArtExpressionForTest);
                    Need(candidate.P[0].Length<orig.P[0].Length*1.08f,"unbounded contour tessellation");
                    float oldTip=LashTip(a,a.EyeArtExpressionForTest),newTip=LashTip(b,b.EyeArtExpressionForTest);
                    if(race is 1 or 2 or 5)
                        Need(newTip>oldTip+.0015f,"angular manga outer pen tip did not become bolder");
                    else Need(Mathf.Abs(oldTip-newTip)<.00001f,"human/fullbring eye line altered");
                    if(race==2)
                    {
                        // Actual canonical multipupil overlay inherits the
                        // captured owner branch, even after another portrait.
                        var overlayA=a.CreateAlmightyIris(true)!;var overlayB=b.CreateAlmightyIris(true)!;
                        var first=Coverage(a,a.EyeArtExpressionForTest,overlayA,false);
                        var later=Coverage(b,b.EyeArtExpressionForTest,overlayB,true);
                        Need(later.Miss==0&&first.Iris==later.Iris,"Almighty pupils no longer stay in owner's aperture");
                        overlayA.Free();overlayB.Free();
                    }
                    Poses(a,b);
                }finally{a.Root.Free();b.Root.Free();}
            }
            foreach(bool female in new[]{false,true})
            {
                var look=Look.Portrait(3,female).Style;
                var a=Make(3,look,false);var b=Make(3,look,true);
                try{
                    var old=Actual(a.EyeArtExpressionForTest);var fresh=Actual(b.EyeArtExpressionForTest);
                    Need(old.P.Zip(fresh.P,(x,y)=>x.SequenceEqual(y)).All(x=>x)&&old.I.SequenceEqual(fresh.I)
                        &&old.C.SequenceEqual(fresh.C),"Hollow mask aperture changed");
                }finally{a.Root.Free();b.Root.Free();}
            }
            Need(oldMisses>0&&newMisses==0&&coverage>600,"missing real baseline/candidate contour improvement");
            GD.Print($"PASS actual ten face designs, all eight facial target states, outside {oldMisses}->{newMisses}, {coverage} iris vertices, actual Almighty and Hollow controls, 300 paired pose samples.");
            GetTree().Quit();
        }catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{Actor.MangaEyeArtEnabled=prior;}
    }
}
