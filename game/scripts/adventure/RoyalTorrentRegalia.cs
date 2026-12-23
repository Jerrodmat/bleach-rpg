using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // Existing Royal Manifestation is game-original, not a canonical
    // Vollständig. The official story's jet-black eye-filled torrent
    // motivates this fitted power mantle, not another detached eye halo.
    // Actual royal bow and the separately projected face remain unchanged.
    readonly List<(MeshInstance3D Mesh,int Side)> royalMantleParts=[];

    void ClearRoyalMantle()
    {
        foreach(var (mesh,_) in royalMantleParts)
        {
            if(!GodotObject.IsInstanceValid(mesh))continue;
            mesh.Hide();mesh.QueueFree();mesh.GetParent()?.RemoveChild(mesh);
        }
        royalMantleParts.Clear();
    }
    void MoveRoyalMantle(float open,float speed)
    {
        float size=Mathf.Max(.001f,open);
        foreach(var (mesh,side) in royalMantleParts)
        {
            if(!GodotObject.IsInstanceValid(mesh))continue;
            mesh.Scale=Vector3.One*size;
            if(side!=0)
            {
                // Tails bend away from the actual body as speed increases.
                // Their upper attachment stays on the same solved torso.
                float billow=Mathf.Sin(clock*3.05f+side*.57f);
                mesh.Rotation=new(-.09f-.24f*speed+.045f*billow,
                    side*(.085f+.09f*speed+.055f*billow),side*(.035f+.065f*billow));
            }
        }
    }

    sealed class RoyalCloth
    {
        readonly List<Vector3> v=[];
        readonly List<Color> c=[];
        readonly List<int> ix=[];
        readonly Func<float,float,Vector3> surface;
        readonly int cols,rows;
        readonly float thickness;
        readonly Color black=new("17121d"),ridge=new("3e3041"),edge=new("28202d");
        void V(Vector3 p,Color color){v.Add(p);c.Add(color);}
        void T(int a,int b,int e){ix.Add(a);ix.Add(b);ix.Add(e);}
        void Q(int a,int b,int e,int f){T(a,b,e);T(a,e,f);}

        // Closed volumetric drape with two continuous folded faces and
        // connected borders. Not a collection of loose painted fans.
        public RoyalCloth(int columns,int levels,float flesh,Func<float,float,Vector3> shape)
        {
            cols=columns;rows=levels;thickness=flesh;surface=shape;
            int n=cols*rows;
            for(int face=0;face<2;face++)for(int r=0;r<rows;r++)for(int k=0;k<cols;k++)
            {
                float u=2*k/(float)(cols-1)-1,t=r/(float)(rows-1);
                float light=.15f+.45f*(.5f+.5f*Mathf.Sin(u*12+t*4));
                Color paint=face==0?black.Lerp(ridge,light):black.Darkened(.18f);
                V(surface(u,t)+Vector3.Back*(face==0?thickness:-thickness),paint);
            }
            for(int f=0;f<2;f++)for(int r=0;r<rows-1;r++)for(int k=0;k<cols-1;k++)
            {
                int a=f*n+r*cols+k,b=a+1,e=a+cols+1,d=a+cols;
                if(f==0)Q(a,b,e,d);else Q(a,d,e,b);
            }
            for(int r=0;r<rows-1;r++)
            {
                int l=r*cols,u=l+cols;
                Q(l,u,u+n,l+n);
                l+=cols-1;u+=cols-1;
                Q(l,l+n,u+n,u);
            }
            for(int k=0;k<cols-1;k++)
            {
                Q(k,k+n,k+1+n,k+1);
                int b=(rows-1)*cols+k;
                Q(b,b+1,b+1+n,b+n);
            }
        }

        // Exact interpolation of authored triangulated back face, not a
        // separate freely floating decal. Every iris vertex lives on this
        // same cloth sample plus a small local outer relief.
        Vector3 PaintPoint(float u,float t,float relief)
        {
            float x=Mathf.Clamp((u+1)*.5f*(cols-1),0,cols-1);
            float y=Mathf.Clamp(t*(rows-1),0,rows-1);
            int k=Math.Min(cols-2,Mathf.FloorToInt(x)),r=Math.Min(rows-2,Mathf.FloorToInt(y));
            float dx=x-k,dy=y-r;
            Vector3 A(int a,int b)=>surface(2*a/(float)(cols-1)-1,b/(float)(rows-1));
            var a=A(k,r);var b=A(k+1,r);var e=A(k+1,r+1);var d=A(k,r+1);
            Vector3 p=dy<=dx?a+(b-a)*dx+(e-b)*dy:a+(e-d)*dx+(d-a)*dy;
            return p+Vector3.Back*(thickness+relief);
        }

        public void Eye(float u,float t,float w,float h,bool large)
        {
            // Low almond folds with pale sclera, deep purple iris and a
            // dark inward pupil. Not the separate projected facial iris.
            // Shape is integrated within the dark torrent's physical cloth.
            const int sides=12;
            var shade=new Color("665264");var paper=new Color("dcd3ce");
            var iris=new Color("8f344b");var pupil=new Color("1f1521");
            int start=v.Count;
            (float X,float Y) Uv(int i,float rx,float ry)
            {
                float a=Mathf.Tau*i/sides;
                float x=Mathf.Cos(a);
                return (u+rx*x,t+ry*Mathf.Sin(a)*(1-.40f*Mathf.Abs(x)));
            }
            foreach((float rx,float ry,float depth,Color pigment) in new[]{
                (w,h,.006f,shade),(w*.88f,h*.77f,.009f,paper),(w*.27f,h*.61f,.012f,iris),
                (w*.13f,h*.39f,.013f,pupil)})
            for(int i=0;i<sides;i++)
            {
                var p=Uv(i,rx,ry);V(PaintPoint(p.X,p.Y,depth),pigment);
            }
            for(int r=0;r<3;r++)for(int i=0;i<sides;i++)
            {
                int a=start+r*sides+i,b=start+r*sides+(i+1)%sides;
                Q(a,b,b+sides,a+sides);
            }
            int middle=v.Count;V(PaintPoint(u,t,.014f),large?pupil:edge);
            for(int i=0;i<sides;i++)T(start+3*sides+i,start+3*sides+(i+1)%sides,middle);
        }

        public MeshInstance3D Mount(Node3D joint,string name)
        {
            using var d=new Godot.Collections.Array();d.Resize((int)Mesh.ArrayType.Max);
            d[(int)Mesh.ArrayType.Vertex]=v.ToArray();d[(int)Mesh.ArrayType.Color]=c.ToArray();
            d[(int)Mesh.ArrayType.Index]=ix.ToArray();
            var m=new ArrayMesh();m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,d);
            var part=new MeshInstance3D{Name=name,Mesh=m,MaterialOverride=new StandardMaterial3D{
                VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                CullMode=BaseMaterial3D.CullModeEnum.Disabled},
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,VisibilityRangeEnd=48};
            joint.AddChild(part);return part;
        }
    }

    void RoyalTorrentMantle()
    {
        var joint=actor.Rig.UpperBodyPivot;
        // High back collar opens into broad shoulder wrap and an
        // asymmetric flowing coat. Its recess leaves actual face, arms,
        // bow and forward view unobstructed. Upper joint is chest origin.
        Vector3 Main(float u,float t)
        {
            float breadth=.21f+.29f*Mathf.SmoothStep(0,.19f,t)-.09f*Mathf.SmoothStep(.67f,1,t);
            float flutter=Mathf.SmoothStep(.66f,1,t)*.082f*Mathf.Sin(u*9+t*3);
            return new(u*breadth,.81f-1.34f*t+.035f*Mathf.Abs(u)+flutter,
                .23f+.19f*t+.066f*(1-u*u)-.027f*Mathf.Abs(u)+.028f*Mathf.Sin(u*12+t*4)*Mathf.SmoothStep(.10f,.35f,t));
        }
        var main=new RoyalCloth(13,13,.018f,Main);
        foreach(var (u,t,w,h) in new[]{
            (-.57f,.16f,.19f,.034f),(.47f,.22f,.17f,.038f),(0f,.35f,.23f,.045f),
            (-.65f,.46f,.14f,.033f),(.59f,.49f,.15f,.035f),(-.24f,.61f,.19f,.04f),
            (.30f,.72f,.22f,.039f),(-.53f,.83f,.14f,.03f),(.59f,.86f,.13f,.03f)})
            main.Eye(u,t,w,h,w>.20f);
        var back=main.Mount(joint,"Canon_Royal_TorrentMantle");
        royalMantleParts.Add((back,0));

        // Two lower torrent tails share the relieved cloth architecture.
        // True motion is the torso pose + independent small rearward billow;
        // no shoulder-wing collision, camera or target state is introduced.
        foreach(int s in new[]{-1,1})
        {
            Vector3 Tail(float u,float t)
            {
                float span=.14f+.085f*t-.038f*t*t;
                float y=-.035f-(s<0?.94f:.88f)*t+
                    .075f*Mathf.Sin(u*6+s)*Mathf.SmoothStep(.72f,1,t);
                float bend=s*(.035f+.21f*t+.065f*t*t);
                return new(bend+u*span,y,.02f+.44f*t+
                    .055f*(1-u*u)+.026f*Mathf.Sin(u*7+t*5+s));
            }
            var tail=new RoyalCloth(9,13,.014f,Tail);
            foreach(var (u,t,w,h) in new[]{
                (-.18f,.22f,.29f,.045f),(.38f,.42f,.27f,.047f),
                (-.32f,.62f,.25f,.035f),(.23f,.77f,.19f,.03f)})
                tail.Eye(u,t,w,h,w>.25f);
            var flap=tail.Mount(joint,s<0?"Canon_Royal_TorrentTailLeft":"Canon_Royal_TorrentTailRight");
            flap.Position=new(s*.19f,.24f,.31f);
            royalMantleParts.Add((flap,s));
        }
    }
}
