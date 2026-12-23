using Godot;

namespace Adventure;

// Original petrified moon arch and earned visual return at the existing
// Moonwell refuge. Only the original rescuedMoon state changes the two
// inlays; no new quest, save bit, physics, light or interaction.
internal static class MoonwellArt
{
    internal static bool Enabled=!OS.GetCmdlineUserArgs().Contains("classic-moonwell-arch");
    static ArrayMesh? stone,glyphs;
    static StandardMaterial3D? legacy;
    internal static ShaderMaterial GlyphMaterial()=>new(){Shader=new Shader{Code="""
        shader_type spatial;
        render_mode unshaded,cull_disabled;
        uniform bool rescued=false;
        varying flat float warm;
        void vertex(){warm=UV2.x;}
        void fragment(){
            // Same actual rescue state as the existing water reflection:
            // the lost warm crescent vanishes, the pale crescent remains.
            if(rescued && warm>.5)discard;
            ALBEDO=COLOR.rgb;
            EMISSION=COLOR.rgb*.72;
        }
        """}};

    internal sealed class Builder:IDisposable
    {
        readonly SurfaceTool body=new(),glint=new();
        readonly bool build=stone==null||glyphs==null;
        internal Builder(){body.Begin(Mesh.PrimitiveType.Triangles);glint.Begin(Mesh.PrimitiveType.Triangles);}
        static void Tri(SurfaceTool tool,Vector3 a,Vector3 b,Vector3 c,Vector3 n,Color color,Vector2 tag)
        {
            var cross=(b-a).Cross(c-a);
            if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(n)>0){(b,c)=(c,b);cross=-cross;}
            tool.SetNormal(-cross.Normalized());tool.SetColor(color.SrgbToLinear());tool.SetUV2(tag);
            tool.AddVertex(a);tool.AddVertex(b);tool.AddVertex(c);
        }
        static void Quad(SurfaceTool tool,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n,Color color,Vector2 tag)
        {Tri(tool,a,b,c,n,color,tag);Tri(tool,a,c,d,n,color,tag);}

        internal void Rim(Vector3 center,Basis turn,int index,string color)
        {
            if(!build)return;
            // Existing 34 low oval rim stones become dimensional pale
            // cut mineral pieces, inside the same original oriented box.
            var tint=new Color(color);var tag=new Vector2(3,index);
            Vector3 P(int row,int k)
            {
                const float w=.73f,d=.415f,e=.12f;
                Vector2[] q=[new(-w+e,-d),new(w-e,-d),new(w,-d+e),new(w,d-e),
                    new(w-e,d),new(-w+e,d),new(-w,d-e),new(-w,-d+e)];
                float scale=row==0?.98f:.86f;
                return center+turn*new Vector3(q[k].X*scale,row==0?-.155f:.155f,q[k].Y*scale);
            }
            for(int k=0;k<8;k++)
            {
                int j=(k+1)%8;var a=P(0,k);var b=P(0,j);var c=P(1,j);var d=P(1,k);
                Quad(body,a,b,c,d,(a+b+c+d)*.25f-center,k%2==0?tint:tint.Darkened(.16f),tag);
                Tri(body,center-Vector3.Up*.155f,a,b,Vector3.Down,tint.Darkened(.24f),tag);
                Tri(body,center+Vector3.Up*.155f,d,c,Vector3.Up,tint.Lightened(.09f),tag);
            }
        }

        internal void Spike(Vector3 root,Vector3 tip,float width,string color,Vector2 tag)
        {
            if(!build)return;
            var axis=(tip-root).Normalized();
            var x=axis.Cross(Mathf.Abs(axis.Z)>.99f?Vector3.Right:Vector3.Back).Normalized();
            var z=x.Cross(axis).Normalized();var tint=new Color(color);
            (float T,float R)[] rings=[(0,.5f),(.18f,.43f),(.65f,.27f),(.90f,.09f)];
            Vector3 R(int k)=>x*Mathf.Cos(k*Mathf.Tau/6)+z*Mathf.Sin(k*Mathf.Tau/6);
            Vector3 P(int row,int k)=>root.Lerp(tip,rings[row].T)+R(k)*(width*rings[row].R);
            for(int row=0;row<rings.Length-1;row++)
            for(int k=0;k<6;k++)
            {
                int j=(k+1)%6;Quad(body,P(row,k),P(row,j),P(row+1,j),P(row+1,k),R(k)+R(j),
                    k%3==0?tint.Darkened(.17f):tint,tag);
            }
            for(int k=0;k<6;k++)
            {
                int j=(k+1)%6;
                Tri(body,root,P(0,k),P(0,j),-axis,tint.Darkened(.22f),tag);
                Tri(body,P(3,k),P(3,j),tip,R(k)+R(j)+axis*.3f,tint.Lightened(.07f),tag);
            }
        }

        internal void Arch(Vector3 root,Vector3 fork,Vector3 arch,int side,string ivory,string ice)
        {
            if(!build)return;
            // The three previous overlapping cones become one continuous
            // faceted arch running through the actual old root/fork/arch
            // and the same original inward tip. The suspended droplets
            // attach along the unchanged fork-to-arch line.
            Vector3[] points=[root-Vector3.Up,fork,arch,new(-side*2,18.5f,14)];
            float[] radius=[2.35f,1.36f,.78f,.06f];
            var pale=new Color(ivory);var blue=new Color(ice);
            var rings=new List<(Vector3 P,float R,Color C)>();
            for(int part=0;part<3;part++)
            for(int k=0;k<3;k++)
            {
                float t=k/3f;
                rings.Add((points[part].Lerp(points[part+1],t),Mathf.Lerp(radius[part],radius[part+1],t),
                    part==1?blue:pale));
            }
            rings.Add((points[3],radius[3],pale));
            const int sides=8;
            Vector3 Axis(int row)=>(rings[Math.Min(rings.Count-1,row+1)].P-rings[Math.Max(0,row-1)].P).Normalized();
            Vector3 Radial(int row,int k)
            {
                var axis=Axis(row);var u=axis.Cross(Vector3.Back).Normalized();var v=u.Cross(axis).Normalized();
                return u*Mathf.Cos(k*Mathf.Tau/sides)+v*Mathf.Sin(k*Mathf.Tau/sides);
            }
            Vector3 P(int row,int k)=>rings[row].P+Radial(row,k)*rings[row].R;
            var tag=new Vector2(0,side);
            for(int row=0;row<rings.Count-1;row++)
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;
                Quad(body,P(row,k),P(row,j),P(row+1,j),P(row+1,k),Radial(row,k)+Radial(row,j),
                    k%3==0?rings[row].C.Darkened(.17f):rings[row].C,tag);
            }
            int last=rings.Count-1;
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;
                Tri(body,rings[0].P,P(0,k),P(0,j),-Axis(0),pale.Darkened(.18f),tag);
                Tri(body,rings[last].P,P(last,k),P(last,j),Axis(last),pale,tag);
            }
            int id=side<0?0:3;
            // The original three lateral/vertical crystal branches retain
            // exact old endpoints and widths as real faceted terminals.
            Spike(arch,new(side*6.4f,22.3f,14),1.34f,ivory,new(1,id));
            Spike(fork,new(side*19,18,12),2.2f,ivory,new(1,id+1));
            Spike(new(side*15,13.5f,13),new(side*21,13,8),1.33f,ice,new(1,id+2));
        }

        internal void Moonstone(string ivory,string dusk)
        {
            if(!build)return;
            var pale=new Color(ivory);var dark=new Color(dusk);
            // Existing pendant center, diamond silhouette and original
            // dimensional depth envelope. Actual recessed center face
            // sits behind the luminous two crescent inlays.
            Vector2[] shape=[new(0,2.34f),new(1.25f,1.36f),new(2.34f,0),new(1.34f,-1.25f),
                new(0,-2.34f),new(-1.34f,-1.25f),new(-2.34f,0),new(-1.25f,1.36f)];
            Vector3 P(float scale,float z,int k)=>new(shape[k].X*scale,11.7f+shape[k].Y*scale,z);
            var tag=new Vector2(4,0);
            for(int k=0;k<8;k++)
            {
                int j=(k+1)%8;
                var outer=P(1,13.55f,k);var next=P(1,13.55f,j);
                var a=P(.80f,12.93f,k);var b=P(.80f,12.93f,j);
                var c=P(.72f,13.10f,k);var d=P(.72f,13.10f,j);
                var frontTint=k%2==0?pale.Lightened(.14f):pale.Darkened(.13f);
                Quad(body,outer,next,b,a,Vector3.Forward,frontTint,tag);
                Quad(body,a,b,d,c,Vector3.Forward,dark.Lightened(.17f),tag);
                Tri(body,new(0,11.7f,13.10f),c,d,Vector3.Forward,dark,tag);
                var e=P(.85f,14.61f,k);var f=P(.85f,14.61f,j);
                Quad(body,outer,next,f,e,new(shape[k].X+shape[j].X,shape[k].Y+shape[j].Y,0),pale,tag);
                Tri(body,new(0,11.7f,14.61f),e,f,Vector3.Back,pale.Darkened(.14f),tag);
            }
            foreach(int side in new[]{-1,1})Crescent(side);
        }

        void Crescent(int side)
        {
            // Actual curved open crescent silhouette in the pendant's
            // dark inset. Analytically intersect the two circles and
            // weld both arc endpoints; no texture or alpha decal.
            const float R=.60f,r=.515f,d=.31f;const int n=16;
            float cross=(R*R-r*r+d*d)/(2*d);
            float a=Mathf.Acos(cross/R),b=Mathf.Acos((cross-d)/r);
            Vector3 At(float x,float y)=>new(side*.67f-side*x,11.7f+y,13.08f);
            Vector3 Outer(int i)
            {
                float t=a+(Mathf.Tau-2*a)*i/n;
                return At(R*Mathf.Cos(t),R*Mathf.Sin(t));
            }
            Vector3 Inner(int i)
            {
                if(i==0||i==n)return Outer(i);
                float t=b+(Mathf.Tau-2*b)*i/n;
                return At(d+r*Mathf.Cos(t),r*Mathf.Sin(t));
            }
            var tint=new Color(side<0?"e5a689":"d8f7ec");
            var tag=new Vector2(side<0?1:0,side);
            for(int i=0;i<n;i++)
            {
                if(i==0)Tri(glint,Outer(i),Outer(i+1),Inner(i+1),Vector3.Forward,tint,tag);
                else if(i==n-1)Tri(glint,Outer(i),Outer(i+1),Inner(i),Vector3.Forward,tint,tag);
                else Quad(glint,Outer(i),Outer(i+1),Inner(i+1),Inner(i),Vector3.Forward,tint,tag);
            }
        }

        internal void Mount(StaticBody3D owner,Vector3 center,Material? bone,ShaderMaterial state)
        {
            if(build){stone=body.Commit();glyphs=glint.Commit();}
            legacy??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=false,Roughness=.92f};
            owner.AddChild(new MeshInstance3D{Name="MoonwellPetrifiedArch",Mesh=stone,Position=center,MaterialOverride=bone??legacy});
            owner.AddChild(new MeshInstance3D{Name="MoonwellRescueCrescents",Mesh=glyphs,Position=center,MaterialOverride=state,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
        public void Dispose(){body.Dispose();glint.Dispose();}
    }
}
