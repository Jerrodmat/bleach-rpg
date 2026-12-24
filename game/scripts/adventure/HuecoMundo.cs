using Godot;

namespace Adventure;

public partial class WorldArt
{
    // Exact v60 color fallback for matched rendered A/B. Only Hueco calls
    // these finishes; the original geometry and collider positions remain.
    internal static readonly bool HuecoBoneArt=!OS.GetCmdlineUserArgs().Contains("--hueco-bone-off");
    static string HmIvory=>HuecoBoneArt?"e5e2db":"e7eeff";
    static string HmIce=>HuecoBoneArt?"a5a3aa":"a2badd";
    static string HmBone=>HuecoBoneArt?"eae3d9":"f2ece4";
    static string HmDusk=>HuecoBoneArt?"514e59":"525c81";
    static string HmVoid=>HuecoBoneArt?"17131c":"12162e";
    static string HmLight=>HuecoBoneArt?"b9e3e5":"83e5ff";

    // Baseline-only QA observers; no implementation in shipping assembly.
    partial void SandseaBeginForQa(Vector2I key);
    partial void SandseaPropForQa(Vector2I key,int kind,Vector3 root,float value,int seedOrCount);
    partial void SandseaBatchForQa(Vector2I key,List<(Transform3D Pose,Color Tint)>[] groups);

    private void HuecoBlock(Vector2I key)
    {
        SandseaBeginForQa(key);
        _district=Basis.Identity;
        // Actual native baseline established these four blocks contain only
        // generic dunes and generic props; no authored story or encounter.
        // Their single new floor/visual domain belongs to Architecture.
        if(huecoSandseaTerrain&&SandseaTerrainCell(key))
        {
            MountHuecoSandseaProps(key);
            SandseaBatchForQa(key,_instances);
            return;
        }
        var rng=new Random(8831+key.X*7187+key.Y*773);
        bool fortress=key.Y==-1 && Math.Abs(key.X)<=1;
        if(fortress) NochesBlock(key.X);
        if(key.X==0 && key.Y==-2) NochesTerrace();
        if(key==Vector2I.Zero) QuartzHollow();
        if(key.X==0 && key.Y==-1) LeviathanRibs();

        // A single mesh and matching collision surface for all sand crests in
        // the block. Leave level paths through the axes and the ritual sites.
        var vertices=new List<Vector3>(1156);
        var normals=new List<Vector3>(1156);
        var indices=new List<int>(6144);
        for(int sx=-1; sx<=1; sx+=2)
        for(int sz=-1; sz<=1; sz+=2)
        {
            if(fortress && (sz<0 || (key.X==0 && sx>0))) continue;
            if(key.X==0 && key.Y==-2 && sz>0) continue; // tiled rear terrace
            if(key==Vector2I.Zero && sx<0 && sz<0) continue;
            int cx=key.X*BlockSize+sx*38, cz=key.Y*BlockSize+sz*38;
            if(Math.Abs(cx)>Limit || Math.Abs(cz)>Limit) continue;
            if(ChronicleVista(2,key,sx,sz))continue;
            if(HuecoDistrict(cx,cz)) continue;
            bool approach=fortress && sz>0;
            float amp=approach ? 4.7f : 2.4f+rng.NextSingle()*6.7f;
            float angle=rng.NextSingle()*2.2f-1.1f;
            float u=Mathf.Cos(angle), v=Mathf.Sin(angle), offset=rng.NextSingle()*11-5.5f;
            int first=vertices.Count;
            const int n=17;
            for(int j=0; j<n; j++)
            for(int i=0; i<n; i++)
            {
                float x=(i-8)*3, z=(j-8)*3;
                float along=x*u+z*v;
                float cross=x*v-z*u+offset+4*Mathf.Sin(.13f*along);
                float crest=Mathf.Exp(-cross*cross/(cross<0 ? 230 : 87)-along*along/620);
                float back=Mathf.Exp(-Mathf.Pow(cross+18,2)/69)*.36f;
                float fade=1-Mathf.SmoothStep(14,24,Mathf.Max(Mathf.Abs(x),Mathf.Abs(z)));
                // A distinct skirt crosses the base at a real slope instead
                // of leaving long almost-coplanar facets on the sand flat.
                float crestY=amp*(crest+back)*fade-.19f;
                vertices.Add(new(cx+x,crestY<.09f ? -.42f : crestY,cz+z));
                if(i==n-1 || j==n-1) continue;
                int k=first+j*n+i;
                indices.Add(k); indices.Add(k+1); indices.Add(k+n);
                indices.Add(k+1); indices.Add(k+n+1); indices.Add(k+n);
            }
            for(int j=0; j<n; j++)
            for(int i=0; i<n; i++)
            {
                int k=first+j*n+i;
                float dx=vertices[k+(i<n-1?1:0)].Y-vertices[k-(i>0?1:0)].Y;
                float dz=vertices[k+(j<n-1?n:0)].Y-vertices[k-(j>0?n:0)].Y;
                normals.Add(new Vector3(-dx,6,-dz).Normalized());
            }
            // Sparse silhouettes at staggered distances. Place roots on
            // actual sampled vertices rather than assuming a level desert.
            var root=vertices[first+rng.Next(6,11)*n+rng.Next(5,12)];
            if(approach) continue;
            if(key==Vector2I.Zero && sz<0)
            {
                CrystalTree(vertices[first+14*n+3],1.07f,487);
                CrystalTree(vertices[first+3*n+14],1.36f,307);
            }
            else if(key==Vector2I.Zero || rng.Next(5)==0)
            {
                float scale=.64f+rng.NextSingle()*.8f;int seed=rng.Next();
                CrystalTree(root,scale,seed);SandseaPropForQa(key,0,root,scale,seed);
            }
            else if(rng.Next(5)==0)
            {
                float height=6+rng.NextSingle()*13;
                BuriedColumn(root,height);SandseaPropForQa(key,1,root,height,0);
            }
            else if(rng.Next(3)==0)
            {
                int count=rng.Next(4,8);
                BrokenSpine(root,count);SandseaPropForQa(key,2,root,count,count);
            }
        }
        if(vertices.Count==0) return;
        using var arrays=new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=vertices.ToArray();
        arrays[(int)Mesh.ArrayType.Normal]=normals.ToArray();
        arrays[(int)Mesh.ArrayType.Index]=indices.ToArray();
        var dunes=new ArrayMesh();
        dunes.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        // Low terrain should receive shadows from trees and ruins. Casting
        // a second shadow onto the continuous ground creates speckles where
        // the two surfaces intersect in the distant shadow cascades.
        _solid.AddChild(new MeshInstance3D{Name="Windward",Mesh=dunes,MaterialOverride=realmGround,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        _solid.AddChild(new CollisionShape3D{Shape=dunes.CreateTrimeshShape()});
        SandseaBatchForQa(key,_instances);
    }

    private void QuartzHollow()
    {
        using var art=QuartzHollowArt.Enabled?new QuartzHollowArt.Builder():null;
        CrystalTree(new(-48,0,-53),2.12f,933,art,0);
        CrystalTree(new(-24,0,-28),1.42f,96,art,1);
        CrystalTree(new(-54,0,-23),.98f,72,art,2);
        CrystalTree(new(-20,0,-57),.7f,14,art,3);
        // An exposed geode around a flat, walk-in clearing.
        for(int i=0; i<19; i++)
        {
            if(i is 1 or 2 or 3 or 11 or 12) continue;
            float a=i*Mathf.Tau/19;
            var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            var foot=new Vector3(-38,0,-41)+dir*(8+1.3f*Mathf.Sin(i*8));
            float h=.57f+.28f*(i%4);
            if(i is 8 or 14 or 16)h*=3.2f;
            var tip=foot+dir*.45f+Vector3.Up*h;
            float width=.62f+h*.18f;
            if(art==null)Crystal(foot,tip,width,HmIce);
            else art.Form(foot,tip,width,HmIce,new(4,i),i is 8 or 14 or 16);
            if(h>1) Collider(foot+Vector3.Up*h*.42f,new(.57f,h*.84f,.57f));
        }
        art?.Mount(_solid,HuecoBoneArt?HuecoBoneStone():null,HmLight);
    }

    // Batch 4 has its wide face at local +Y. Point that face at the root,
    // including for vertical crystals that hang upside down in the court.
    private void Crystal(Vector3 root,Vector3 tip,float width,string color)
    {
        var up=(root-tip).Normalized();
        var right=up.Cross(Mathf.Abs(up.Z)>.99f ? Vector3.Right : Vector3.Back).Normalized();
        Piece(4,(root+tip)*.5f,new(width,root.DistanceTo(tip),width),color,
            new Basis(right,up,right.Cross(up)));
    }

    private void CrystalTree(Vector3 ground,float scale,int seed,QuartzHollowArt.Builder? art=null,int tree=-1,bool authored=false)
    {
        int segment=0;
        // One authored centerline and identical RNG traversal for both
        // the original primitives and the Quartz-only mineral sculpture.
        void Form(Vector3 a,Vector3 b,float width,string color)
        {
            if(authored){}
            else if(art==null)Crystal(a,b,width,color);
            else art.Form(a,b,width,color,new Vector2(tree,segment),false);
            segment++;
        }
        var rng=new Random(seed);
        var trunk=ground-Vector3.Up*(scale*.48f);
        Vector3 At(float x,float y,float z) => trunk+new Vector3(x,y,z)*scale;
        var pivot=At(.6f,5.3f,-.17f);
        var crown=At(-.82f,9.1f,.38f);
        Form(trunk,At(.65f,5.7f,-.2f),2.13f*scale,HmIce);
        Form(pivot,At(-.9f,9.4f,.43f),1.17f*scale,HmIvory);
        Form(crown,At(.2f,13.9f,1),.69f*scale,HmIvory);
        Collider(At(.18f,2.8f,0),new(1.24f*scale,6.4f*scale,1.24f*scale));
        if(authored)MountSandseaV2(0,ground,Vector3.One*scale,Basis.Identity);
        for(int i=0; i<7; i++)
        {
            float a=i*2.4f+.35f*rng.NextSingle();
            var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*scale;
            var up=Vector3.Up*scale;
            var side=dir.Cross(Vector3.Up);
            var foot=pivot.Lerp(crown,i/7f);
            var elbow=foot+dir*(2.8f+rng.NextSingle()*1.3f)+up*(.43f+rng.NextSingle()*1.7f);
            var wrist=elbow+dir*.68f+up*(2.29f+rng.NextSingle()*1.6f);
            Form(foot,elbow+dir*.16f,.82f*scale,HmIvory);
            Form(elbow,wrist+up*.12f,.51f*scale,HmIce);
            Form(wrist,wrist+dir*1.78f+up*1.25f,.29f*scale,HmIvory);
            Form(elbow+up*.4f,elbow+side*1.7f+dir*1.7f+up*1.8f,.38f*scale,HmIvory);
            if(i%2==0)Form(wrist,wrist-dir*.54f+up*1.9f,.21f*scale,HmIvory);
            Form(ground+up*.81f,ground+dir*2.4f-up*.44f,.88f*scale,HmIce);
        }
    }

    private void BuriedColumn(Vector3 p,float h,bool authored=false)
    {
        var tilt=new Basis(Vector3.Back,.29f);
        var at=p+tilt.Y*(h*.5f-1);
        if(!authored){
        Piece(0,at,new(3.3f,h,3.3f),HmIvory,tilt);
        Piece(0,at+tilt.Y*(h*.5f-1.9f),new(3.38f,.55f,3.38f),HmVoid,tilt);
        }else MountSandseaV2(1,at,new(3.3f,h,3.3f),tilt);
        _solid.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(3.3f,h,3.3f)},
            Transform=new(tilt,at)});
    }

    private void BrokenSpine(Vector3 p,int count,bool terrainFirst=false,bool authored=false)
    {
        for(int i=0; i<count; i++)
        {
            var basePoint=p+new Vector3(i*1.57f-4,-.85f,Mathf.Sin(i));
            if(terrainFirst)basePoint.Y=HuecoSandseaHeight(basePoint.X,basePoint.Z)-.85f;
            float h=(1-i*.08f)*4.5f;
            if(!authored)Crystal(basePoint,basePoint+new Vector3(-.73f,h,1.5f),1.52f,HmBone);
            else MountSandseaV2(2,basePoint,new(1,h/4.5f,1),Basis.Identity);
            Collider(basePoint+Vector3.Up*h*.45f,new(.94f,h*.9f,1.21f));
        }
    }
}
