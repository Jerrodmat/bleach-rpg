using Godot;
namespace Adventure;

// Original school-ballpark scoreboard and keepsake. The lived-in park and
// existing story remain authoritative; no new gameplay object or light.
internal static class RiversidePitchArt
{
    internal static bool Enabled=!OS.GetCmdlineUserArgs().Contains("classic-riverside-pitch");
    static ArrayMesh? board,keepsake,seven;
    static StandardMaterial3D? paint,cloth;
    static readonly Color Green=new("26504a"), Dark=new("18312f"), Ink=new("253236"),
        Creme=new("e7e2bc"), Brass=new("c59a61"), Leather=new("a76239"),
        Shade=new("583b2d"), Lace=new("e8bd78"), Cotton=new("e8dfc3"), Stitch=new("b04c40");
    sealed class Builder:IDisposable
    {
        readonly SurfaceTool t=new();
        internal Builder()=>t.Begin(Godot.Mesh.PrimitiveType.Triangles);
        internal void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 n,Color col,Vector2 tag)
        {
            var cross=(b-a).Cross(c-a);if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(n)>0){(b,c)=(c,b);cross=-cross;}
            t.SetNormal(-cross.Normalized());t.SetColor(col.SrgbToLinear());t.SetUV2(tag);
            t.AddVertex(a);t.AddVertex(b);t.AddVertex(c);
        }
        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n,Color col,Vector2 tag)
        {Tri(a,b,c,n,col,tag);Tri(a,c,d,n,col,tag);}
        internal void Box(Vector3 p,Vector3 size,Color col,Vector2 tag)
        {
            var e=size*.5f;
            Vector3 P(int x,int y,int z)=>p+e*new Vector3(x,y,z);
            var a=P(-1,-1,-1);var b=P(1,-1,-1);var c=P(1,1,-1);var d=P(-1,1,-1);
            var f=P(-1,-1,1);var g=P(1,-1,1);var h=P(1,1,1);var i=P(-1,1,1);
            Quad(a,b,c,d,Vector3.Forward,col,tag);Quad(f,g,h,i,Vector3.Back,col,tag);
            Quad(a,f,i,d,Vector3.Left,col.Darkened(.12f),tag);Quad(b,g,h,c,Vector3.Right,col.Darkened(.12f),tag);
            Quad(d,c,h,i,Vector3.Up,col.Lightened(.08f),tag);Quad(a,b,g,f,Vector3.Down,col.Darkened(.2f),tag);
        }
        internal void Panel(float x,float y,float w,float h,float z,Color c,Vector2 tag)
        {
            Vector3 P(int a,int b)=>new(x+a*w*.5f,y+b*h*.5f,z);
            Quad(P(-1,-1),P(1,-1),P(1,1),P(-1,1),Vector3.Back,c,tag);
        }
        internal void Beam(Vector3 a,Vector3 b,float width,Color col,Vector2 tag)
        {
            var axis=(b-a).Normalized();var u=axis.Cross(Mathf.Abs(axis.Y)>.95f?Vector3.Back:Vector3.Up).Normalized()*width*.5f;
            var v=axis.Cross(u).Normalized()*width*.5f;Vector3[] q=[-u-v,u-v,u+v,-u+v];
            for(int k=0;k<4;k++)
            {
                int j=(k+1)%4;
                Quad(a+q[k],a+q[j],b+q[j],b+q[k],q[k]+q[j],col,tag);
            }
            Quad(a+q[0],a+q[1],a+q[2],a+q[3],-axis,col,tag);
            Quad(b+q[0],b+q[1],b+q[2],b+q[3],axis,col,tag);
        }
        internal void Text(string s,float x,float y,float pixel,Vector2 tag)
        {
            float start=x-(s.Length*6-1)*pixel*.5f;
            for(int letter=0;letter<s.Length;letter++)
            {
                int[] rows=Font(s[letter]);
                for(int row=0;row<7;row++)
                for(int c=0;c<5;)
                {
                    if((rows[row]&(1<<(4-c)))==0){c++;continue;}
                    int last=c+1;while(last<5&&(rows[row]&(1<<(4-last)))!=0)last++;
                    Panel(start+(letter*6+(c+last)*.5f)*pixel,y+(3-row)*pixel,
                        (last-c)*pixel,pixel*.90f,-21.475f,Creme,tag);
                    c=last;
                }
            }
        }
        static int[] Font(char c)=>c switch
        {
            'R'=>[30,17,17,30,20,18,17], 'I'=>[31,4,4,4,4,4,31],
            'V'=>[17,17,17,17,17,10,4], 'E'=>[31,16,16,30,16,16,31],
            'S'=>[15,16,16,14,1,1,30], 'D'=>[30,17,17,17,17,17,30],
            'H'=>[17,17,17,31,17,17,17], 'O'=>[14,17,17,17,17,17,14],
            'M'=>[17,27,21,21,17,17,17], 'A'=>[14,17,17,31,17,17,17],
            'W'=>[17,17,17,21,21,27,17], 'Y'=>[17,17,10,4,4,4,4],
            'N'=>[17,25,21,19,17,17,17], 'G'=>[14,17,16,23,17,17,15],
            '1'=>[4,12,4,4,4,4,14], '2'=>[14,17,1,2,4,8,31],
            '3'=>[30,1,1,14,1,1,30], '4'=>[2,6,10,18,31,2,2],
            '5'=>[31,16,16,30,1,1,30], '6'=>[14,16,16,30,17,17,14],
            '7'=>[31,1,2,4,8,8,8], '8'=>[14,17,17,14,17,17,14],
            '9'=>[14,17,17,15,1,1,14], _=>[0,0,0,0,0,0,0]
        };
        internal void Finger(Vector3 a,Vector3 b,Vector3 c,float radius,int index)
        {
            // Broad curved leather fingers, six-sided cross-sections and
            // individual rounded end. No actual skeleton or pickup object.
            Vector3[] points=[a,a.Lerp(b,.55f),b,b.Lerp(c,.64f),c];
            float[] radii=[radius,radius*.95f,radius*.88f,radius*.64f,radius*.26f];
            Vector3 P(int r,int k)
            {
                var axis=(points[Math.Min(r+1,4)]-points[Math.Max(0,r-1)]).Normalized();
                var u=axis.Cross(Vector3.Up).Normalized();var v=axis.Cross(u).Normalized();
                float angle=k*Mathf.Tau/6;return points[r]+(u*Mathf.Cos(angle)+v*Mathf.Sin(angle))*radii[r];
            }
            var tag=new Vector2(3,index);
            for(int r=0;r<4;r++)
            for(int k=0;k<6;k++)
            {
                int j=(k+1)%6;var aa=P(r,k);var bb=P(r,j);var cc=P(r+1,j);var dd=P(r+1,k);
                Quad(aa,bb,cc,dd,(aa+bb+cc+dd)*.25f-(points[r]+points[r+1])*.5f,
                    k%2==0?Leather:Leather.Darkened(.12f),tag);
            }
            for(int k=0;k<6;k++)
            {
                int j=(k+1)%6;Tri(a,P(0,k),P(0,j),a-b,Shade,tag);
                Tri(c,P(4,k),P(4,j),c-b,Leather.Lightened(.08f),tag);
            }
        }
        internal void Palm()
        {
            // An oval leather shell into a shallow concave catching pocket,
            // not the old featureless sphere. Recessed dark pocket and
            // raised sewn edge share the same mesh.
            const int n=16;
            Vector3 P(int row,int i)
            {
                float a=i*Mathf.Tau/n;
                float[] r=[.92f,1f,.78f,.39f];
                float[] y=[-.035f,.035f,.079f,.045f];
                return new(.185f*r[row]*Mathf.Cos(a),y[row]+.025f*Mathf.Sin(a),.144f*r[row]*Mathf.Sin(a));
            }
            for(int r=0;r<3;r++)
            for(int i=0;i<n;i++)
            {
                int j=(i+1)%n;var a=P(r,i);var b=P(r,j);var c=P(r+1,j);var d=P(r+1,i);
                var outward=r==0?(a+b)*.5f-new Vector3(0,-.035f,0):Vector3.Up;
                Quad(a,b,c,d,outward,r==2?Shade:Leather,new(2,r));
            }
            for(int i=0;i<n;i++)
            {
                int j=(i+1)%n;
                Tri(new(0,-.05f,0),P(0,i),P(0,j),Vector3.Down,Shade,new(2,0));
                Tri(new(0,.03f,0),P(3,j),P(3,i),Vector3.Up,Shade,new(2,3));
                Vector3 a=P(2,i)+Vector3.Up*.004f,b=P(2,j)+Vector3.Up*.004f;
                Beam(a.Lerp(b,.16f),a.Lerp(b,.72f),.012f,Lace,new(4,i));
            }
        }
        internal ArrayMesh Bake()=>t.Commit();
        public void Dispose()=>t.Dispose();
    }
    static void Board(Builder m)
    {
        // Keep actual original 12x4.8 collider/body underneath; replace
        // only 30 visible trim pieces. Front insets have real depth, no
        // second fictional scoreboard or inferred score.
        m.Box(new(0,5,-21.70f),new(11.8f,4.55f,.14f),Green,new(0,0));
        m.Box(new(0,7.48f,-22),new(12.6f,.22f,.77f),Ink,new(0,1));
        m.Box(new(0,7.61f,-21.98f),new(12.18f,.13f,.66f),Green,new(0,2));
        foreach(int s in new[]{-1,1})
        {
            m.Box(new(s*5.88f,4.98f,-21.60f),new(.17f,4.58f,.25f),Ink,new(0,s*3));
            m.Box(new(s*5.7f,4.98f,-21.48f),new(.045f,4.30f,.065f),Brass,new(0,s*4));
        }
        m.Box(new(0,2.77f,-21.55f),new(12.03f,.19f,.32f),Ink,new(0,5));
        m.Box(new(0,7.25f,-21.52f),new(11.70f,.09f,.20f),Brass,new(0,6));
        // The existing Number/Unlit owners mount in this actual reserved
        // left panel. Their exact Seven anchor and the Q sight line remain.
        m.Box(new(-5.08f,5.20f,-21.59f),new(1.66f,2.48f,.11f),Dark,new(1,0));
        foreach(int s in new[]{-1,1})
        {
            m.Box(new(-5.08f+s*.86f,5.20f,-21.49f),new(.053f,2.53f,.075f),Brass,new(1,s));
            m.Box(new(-5.08f,5.20f+s*1.24f,-21.49f),new(1.72f,.053f,.075f),Brass,new(1,s*2));
        }
        m.Panel(.82f,6.82f,9.79f,.66f,-21.61f,Dark,new(2,0));
        m.Text("RIVERSIDE",.82f,6.82f,.087f,new(2,1));
        m.Text("INNING",-2.65f,6.13f,.052f,new(2,2));
        m.Text("HOME",-3.02f,5.25f,.057f,new(2,3));
        m.Text("AWAY",-3.02f,4.24f,.057f,new(2,4));
        for(int i=0;i<9;i++)
        {
            float x=-1.52f+i*.808f;
            var tag=new Vector2(5,i);
            m.Box(new(x,4.75f,-21.60f),new(.76f,1.84f,.09f),Dark,tag);
            m.Text((i+1).ToString(),x,6.09f,.057f,new(6,i));
            foreach(float y in new[]{4.24f,5.25f})
            {
                m.Panel(x,y,.54f,.64f,-21.49f,Ink,tag);
                m.Panel(x,y-.21f,.37f,.026f,-21.475f,Brass.Darkened(.25f),tag);
            }
            m.Box(new(x,4.75f,-21.485f),new(.73f,.038f,.05f),Green.Lightened(.15f),tag);
        }
        m.Box(new(.89f,3.73f,-21.51f),new(9.17f,.07f,.11f),Brass,new(2,5));
    }
    static void Keepsake(Builder m)
    {
        // Worn folded jersey follows the old two visible panels on the
        // bench. Preserve existing stitched seven and seat stripes.
        for(int i=0;i<6;i++)
        {
            float x=-.30f+i*.12f;
            m.Box(new(x,-.059f,.003f),new(.118f,.041f,.493f),Cotton.Darkened(i%3*.027f),new(0,i));
            m.Box(new(x,.248f,.009f),new(.118f,.366f,.044f),Cotton.Darkened(i%2*.045f),new(1,i));
        }
        foreach(int s in new[]{-1,1})
        {
            m.Box(new(s*.325f,.248f,.033f),new(.035f,.35f,.018f),Stitch,new(1,s));
            m.Box(new(s*.279f,-.03f,.004f),new(.027f,.009f,.49f),Stitch,new(0,s));
        }
        m.Palm();
        for(int i=-2;i<=2;i++)
        {
            float x=.071f*i;
            var a=new Vector3(x,.036f,.068f);
            var b=new Vector3(x*1.18f,.067f,.18f-.024f*Mathf.Abs(i));
            var c=new Vector3(x*1.24f,.118f,.21f-.024f*Mathf.Abs(i));
            m.Finger(a,b,c,i==-2?.055f:.046f,i);
        }
        // Thumb-web lacing and crossed heel strap define the glove's
        // unmistakable catcher silhouette against the cotton jersey.
        m.Quad(new(-.157f,.067f,.058f),new(-.073f,.078f,.055f),
            new(-.043f,.10f,.16f),new(-.163f,.10f,.15f),Vector3.Up,Shade,new(5,0));
        for(int i=0;i<4;i++)
        {
            float z=.07f+i*.022f;
            m.Beam(new(-.158f,.083f,z),new(-.057f,.098f,z+.025f),.011f,Lace,new(5,i+1));
        }
        m.Beam(new(-.105f,.016f,-.123f),new(.11f,.018f,-.123f),.029f,Lace,new(5,6));
    }
    static void Digit(Builder m)
    {
        // Physical two joined 7 strokes with beveled-looking edge thickness.
        // Both actual owner variants share this mesh; only existing material differs.
        Color white=Colors.White;
        void Stroke(Vector2[] q,int i)
        {
            Vector3 P(int k,float z)=>new(q[k].X,q[k].Y,z);
            m.Quad(P(0,.024f),P(1,.024f),P(2,.024f),P(3,.024f),Vector3.Back,white,new(7,i));
            m.Quad(P(0,-.024f),P(1,-.024f),P(2,-.024f),P(3,-.024f),Vector3.Forward,white,new(7,i));
            for(int k=0;k<4;k++)
            {
                int j=(k+1)%4;var a=P(k,-.024f);var b=P(j,-.024f);var c=P(j,.024f);var d=P(k,.024f);
                m.Quad(a,b,c,d,new Vector3(q[j].Y-q[k].Y,q[k].X-q[j].X,0),white,new(7,i));
            }
        }
        Stroke([new(-.63f,.68f),new(.59f,.68f),new(.59f,.98f),new(-.63f,.98f)],0);
        Stroke([new(-.43f,-.96f),new(-.06f,-.96f),new(.59f,.68f),new(.22f,.68f)],1);
    }
    static ArrayMesh Cached(ref ArrayMesh? value,Action<Builder> make)
    {
        if(value==null){using var b=new Builder();make(b);value=b.Bake();}
        return value;
    }
    internal static void MountBoard(Node owner,Transform3D pose)=>owner.AddChild(new MeshInstance3D
    {Name="RiversideScoreboardArt",Transform=pose,Mesh=Cached(ref board,Board),
        MaterialOverride=paint??=new(){VertexColorUseAsAlbedo=true,Roughness=.88f}});
    internal static void MountKeepsake(Node owner,Vector3 at)=>owner.AddChild(new MeshInstance3D
    {Name="RiversideKeepsakeArt",Position=at,Mesh=Cached(ref keepsake,Keepsake),
        MaterialOverride=cloth??=new(){VertexColorUseAsAlbedo=true,Roughness=.96f},CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    internal static void MountSeven(Node owner,Vector3 at,Material existing)=>owner.AddChild(new MeshInstance3D
    {Name="RiversideSevenGlyph",Position=at,Mesh=Cached(ref seven,Digit),MaterialOverride=existing,
        CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
}
