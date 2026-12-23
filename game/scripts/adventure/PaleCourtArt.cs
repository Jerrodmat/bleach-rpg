using Godot;

namespace Adventure;

// Original interior relief and reliquary for the existing Pale Court.
// The actual artificial sky, two lane marks, rain song, pool, lights,
// upper beams and every collider remain owned by WorldArt.PaleCourt.
internal static class PaleCourtArt
{
    internal static bool Enabled=!OS.GetCmdlineUserArgs().Contains("classic-pale-court");
    static ArrayMesh? stoneMesh,lightMesh;
    static StandardMaterial3D? lightPaint;
    readonly record struct Palette(Color Ivory,Color Ash,Color Bone,Color Dusk,Color Void,Color Light);

    sealed class Surface:IDisposable
    {
        readonly SurfaceTool tool=new();
        internal Surface()=>tool.Begin(Mesh.PrimitiveType.Triangles);
        internal void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 outward,Color tint)
        {
            var cross=(b-a).Cross(c-a);
            if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(outward)>0){(b,c)=(c,b);cross=-cross;}
            tool.SetNormal(-cross.Normalized());tool.SetColor(tint.SrgbToLinear());
            tool.AddVertex(a);tool.AddVertex(b);tool.AddVertex(c);
        }
        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 outward,Color tint)
        {Tri(a,b,c,outward,tint);Tri(a,c,d,outward,tint);}
        internal void Box(Vector3 p,Vector3 size,Color tint)
        {
            var e=size*.5f;
            Vector3 P(int x,int y,int z)=>p+e*new Vector3(x,y,z);
            var a=P(-1,-1,-1);var b=P(1,-1,-1);var c=P(1,1,-1);var d=P(-1,1,-1);
            var f=P(-1,-1,1);var g=P(1,-1,1);var h=P(1,1,1);var i=P(-1,1,1);
            Quad(a,b,c,d,Vector3.Forward,tint);Quad(f,g,h,i,Vector3.Back,tint);
            Quad(a,f,i,d,Vector3.Left,tint.Darkened(.07f));Quad(b,g,h,c,Vector3.Right,tint);
            Quad(d,c,h,i,Vector3.Up,tint);Quad(a,b,g,f,Vector3.Down,tint.Darkened(.13f));
        }
        internal void Chamfered(float x,float z,(float Y,float W,float D,float B,Color C)[] rows)
        {
            Vector3 P(int i,int k)
            {
                var r=rows[i];float a=r.W*.5f,b=r.D*.5f,q=r.B;
                var p=k switch{
                    0=>new Vector2(-a+q,-b),1=>new Vector2(a-q,-b),2=>new Vector2(a,-b+q),3=>new Vector2(a,b-q),
                    4=>new Vector2(a-q,b),5=>new Vector2(-a+q,b),6=>new Vector2(-a,b-q),_=>new Vector2(-a,-b+q)};
                return new(x+p.X,r.Y,z+p.Y);
            }
            for(int i=0;i<rows.Length-1;i++)
            for(int k=0;k<8;k++)
            {
                var a=P(i,k);var b=P(i,(k+1)%8);
                var n=a+b-new Vector3(2*x,2*rows[i].Y,2*z);
                if(Mathf.IsEqualApprox(rows[i].Y,rows[i+1].Y))
                    n=rows[i+1].W>rows[i].W?Vector3.Down:Vector3.Up;
                Quad(a,b,P(i+1,(k+1)%8),P(i+1,k),n,k%2==0?rows[i].C:rows[i].C.Darkened(.09f));
            }
            int top=rows.Length-1;
            for(int k=0;k<8;k++)
            {
                Tri(new(x,rows[0].Y,z),P(0,k),P(0,(k+1)%8),Vector3.Down,rows[0].C);
                Tri(new(x,rows[top].Y,z),P(top,k),P(top,(k+1)%8),Vector3.Up,rows[top].C);
            }
        }

        // An actual pointed relief with front and recessed inner depth.
        // Tangent is perpendicular to the outward wall/column normal.
        static readonly float[] LancetX=[0,-.62f,-1,-1,0,1,1,.62f];
        static readonly float[] LancetY=[0,.07f,.22f,.80f,1,.80f,.22f,.07f];
        static Vector3 Point(Vector3 foot,Vector3 n,Vector3 t,int k,float w,float lo,float hi,float depth)
            =>foot+n*depth+t*(LancetX[k]*w*.5f)+Vector3.Up*Mathf.Lerp(lo,hi,LancetY[k]);
        internal void Panel(Vector3 foot,Vector3 n,Vector3 tangent,float width,float lo,float hi,
            float edgeDepth,float insetDepth,float rim,Color border,Color well)
        {
            float low=lo+rim*2,high=hi-rim*2;
            for(int k=0;k<8;k++)
            {
                int a=(k+1)%8;
                var p=Point(foot,n,tangent,k,width,lo,hi,edgeDepth);
                var q=Point(foot,n,tangent,a,width,lo,hi,edgeDepth);
                var ip=Point(foot,n,tangent,k,width-rim*2,low,high,insetDepth);
                var iq=Point(foot,n,tangent,a,width-rim*2,low,high,insetDepth);
                Quad(p,q,iq,ip,n,border);
                var edge=(p+q)*.5f-foot-n*edgeDepth-Vector3.Up*((lo+hi)*.5f);
                Quad(Point(foot,n,tangent,k,width,lo,hi,0),Point(foot,n,tangent,a,width,lo,hi,0),q,p,edge,border.Darkened(.14f));
                Tri(foot+n*insetDepth+Vector3.Up*((lo+hi)*.5f),ip,iq,n,well);
            }
        }
        internal void Glyph(Vector3 foot,Vector3 n,Vector3 tangent,float width,float lo,float hi,float depth,Color tone)
        {
            var center=foot+n*depth+Vector3.Up*((lo+hi)*.5f);
            for(int k=0;k<8;k++)
                Tri(center,Point(foot,n,tangent,k,width,lo,hi,depth),Point(foot,n,tangent,(k+1)%8,width,lo,hi,depth),n,tone);
        }

        internal void Crystal(Vector3 start,Vector3 end,float width,Color paint,Color edge)
        {
            var axis=(end-start).Normalized();
            var right=axis.Cross(Vector3.Back).Normalized();
            var back=right.Cross(axis);
            const int sides=8;
            Vector3 P(float t,float radius,int k)
            {
                float a=k*Mathf.Tau/sides;
                return start.Lerp(end,t)+(right*Mathf.Cos(a)+back*Mathf.Sin(a))*radius;
            }
            float[] t=[0,.20f,.68f,.92f,1];
            float[] r=[width*.5f,width*.47f,width*.19f,width*.045f,0];
            for(int i=0;i<t.Length-1;i++)
            for(int k=0;k<sides;k++)
            {
                float a=(k+.5f)*Mathf.Tau/sides;
                var n=right*Mathf.Cos(a)+back*Mathf.Sin(a);
                Quad(P(t[i],r[i],k),P(t[i],r[i],k+1),P(t[i+1],r[i+1],k+1),P(t[i+1],r[i+1],k),n,k%3==0?edge:paint);
            }
            for(int k=0;k<sides;k++)Tri(start,P(0,r[0],k),P(0,r[0],k+1),-axis,edge);
        }

        internal ArrayMesh Bake()=>tool.Commit();
        public void Dispose()=>tool.Dispose();
    }

    internal static void Mount(StaticBody3D owner,Material plaster,string ivory,string ash,string bone,string dusk,string dark,string light)
    {
        var p=new Palette(new(ivory),new(ash),new(bone),new(dusk),new(dark),new(light));
        if(stoneMesh==null||lightMesh==null)
        {
            using var stone=new Surface();using var seams=new Surface();
            foreach(int s in new[]{-1,1})
            {
                Wall(stone,p,s);
                for(int i=0;i<5;i++)Column(stone,seams,p,s,-144-9.3f*i);
                Spire(stone,seams,p,s);
            }
            Reliquary(stone,seams,p);
            stoneMesh=stone.Bake();lightMesh=seams.Bake();
        }
        lightPaint??=new StandardMaterial3D{
            ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,VertexColorUseAsAlbedo=true,
            EmissionEnabled=true,Emission=p.Light,EmissionEnergyMultiplier=.22f,
            CullMode=BaseMaterial3D.CullModeEnum.Back};
        owner.AddChild(new MeshInstance3D{Name="PaleCourtReliefStone",Mesh=stoneMesh,MaterialOverride=plaster});
        owner.AddChild(new MeshInstance3D{Name="PaleCourtReliquarySeams",Mesh=lightMesh,MaterialOverride=lightPaint,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }

    static void Wall(Surface m,Palette p,int s)
    {
        // Match the plain wall and its two previous courses. New inset
        // bays hug the existing interior face, not the navigable floor.
        m.Box(new(19*s,14.2f,-163),new(3.31f,28.4f,48),p.Ivory);
        m.Box(new(19*s,24.5f,-163),new(3.55f,2.5f,48),p.Dusk);
        m.Box(new(19*s,18,-163),new(3.56f,.22f,48),p.Ash);
        for(int i=0;i<4;i++)
        {
            float z=-148.65f-9.3f*i;
            var foot=new Vector3(17.345f*s,0,z);
            var n=Vector3.Left*s;
            // Large dark lancets between the pale column shafts.
            m.Panel(foot,n,Vector3.Back,4.8f,4.2f,23.2f,.095f,.018f,.33f,p.Bone,p.Dusk.Darkened(.18f));
            m.Glyph(foot,n,Vector3.Back,.14f,5.7f,21.7f,.031f,p.Ash);
        }
    }

    static void Column(Surface m,Surface seams,Palette p,int s,float z)
    {
        float x=16*s;
        // Every major outer dimension remains the old visual max:
        // base 4.24 x 3.70, body 3 x 2.40, cap 4.50 x 3.55.
        m.Chamfered(x,z,[
            (0,4.24f,3.7f,.22f,p.Dusk),(.19f,4.24f,3.7f,.22f,p.Ash),
            (.45f,4.12f,3.61f,.22f,p.Ash),(2.46f,4.12f,3.61f,.22f,p.Bone),
            (2.76f,3.01f,2.41f,.12f,p.Ivory),(3.05f,3,2.4f,.11f,p.Ivory),
            (20.295f,3,2.4f,.11f,p.Ash),(20.54f,4.28f,3.3f,.23f,p.Ash),
            (22.27f,4.28f,3.3f,.23f,p.Void),(22.32f,4.50f,3.55f,.25f,p.Void),
            (22.86f,4.50f,3.55f,.25f,p.Ash),(22.91f,4.28f,3.3f,.23f,p.Ash),
            (24.62f,4.28f,3.3f,.23f,p.Bone),(24.885f,3,2.4f,.11f,p.Ivory),
            (26,3,2.4f,.11f,p.Ivory)]);
        var foot=new Vector3(14.5f*s,0,z);
        var n=Vector3.Left*s;
        m.Panel(foot,n,Vector3.Back,1.72f,3.55f,20.0f,.094f,.015f,.19f,p.Bone,p.Void);
        m.Glyph(foot,n,Vector3.Back,.14f,4.25f,19.08f,.033f,p.Dusk);
        // Old light was a narrow vertical beam y5.55–17.45 inside the
        // colonnade. Preserve that envelope with one actual pointed seam.
        seams.Glyph(foot,n,Vector3.Back,.14f,5.55f,17.45f,.107f,p.Light);
        for(int face=-1;face<=1;face+=2)
        {
            var basePoint=new Vector3(x,0,z+face*1.2f);
            var normal=Vector3.Back*face;
            m.Panel(basePoint,normal,Vector3.Right,1.83f,4.0f,19.72f,.075f,.014f,.22f,p.Ash,p.Dusk);
            m.Glyph(basePoint,normal,Vector3.Right,.16f,5.1f,18.5f,.031f,p.Bone);
        }
    }

    static void Spire(Surface m,Surface seams,Palette p,int s)
    {
        const float z=-170;
        float x=11.8f*s,h=s<0?14.1f:17.87f;
        m.Chamfered(x,z,[
            (0,2.62f,3.14f,.19f,p.Dusk),(.32f,2.62f,3.14f,.19f,p.Ash),
            (1.06f,2.60f,3.11f,.19f,p.Dusk),(h-.82f,2.60f,3.11f,.18f,p.Ash),
            (h-.45f,2.62f,3.14f,.19f,p.Dusk),(h,2.62f,3.14f,.19f,p.Bone)]);
        var foot=new Vector3(x,0,z+1.57f);
        m.Panel(foot,Vector3.Back,Vector3.Right,1.47f,.02f,h-.05f,.16f,.025f,.18f,p.Bone,p.Void);
        seams.Glyph(foot,Vector3.Back,Vector3.Right,.18f,.02f,h-.02f,.245f,p.Light);
        m.Crystal(new(x,h,z),new(10.4f*s,h+4,z),2.66f,p.Ivory,p.Ash);
    }

    static void Reliquary(Surface m,Surface seams,Palette p)
    {
        // Closed eight-sided faceted crystal, same actual old y=7.3..13.5,
        // no solid body in the player's lane, no new activation logic.
        var c=new Vector3(0,0,-170);
        float[] height=[7.3f,8.35f,10.64f,11.32f,11.7f,12.38f,13.5f];
        float[] rad=[0,.43f,1.16f,1.47f,1.54f,.86f,0];
        Color[] color=[p.Bone,p.Ash,p.Ivory,p.Dusk,p.Ash,p.Ivory,p.Bone];
        const int sides=8;
        Vector3 At(int row,float a,float dr=0)=>c+new Vector3((rad[row]+dr)*Mathf.Sin(a),height[row],(rad[row]+dr)*Mathf.Cos(a));
        for(int row=0;row<height.Length-1;row++)
        for(int k=0;k<sides;k++)
        {
            float a=k*Mathf.Tau/sides,b=(k+1)*Mathf.Tau/sides,angle=(a+b)*.5f;
            Vector3 n=new(Mathf.Sin(angle),0,Mathf.Cos(angle));
            Color tone=k%3==0?color[row].Darkened(.22f):color[row];
            m.Quad(At(row,a),At(row,b),At(row+1,b),At(row+1,a),n,tone);
            // Four thin inset luminous facet tracks, attached to the
            // actual crystal face plane (not another floating effect).
            if(k%2!=0||row==0||row==height.Length-2)continue;
            Vector3 Face(int j,float u)=>At(j,a).Lerp(At(j,b),u)+n*.012f;
            seams.Quad(Face(row,.44f),Face(row,.56f),Face(row+1,.56f),Face(row+1,.44f),n,p.Light);
        }
    }
}
