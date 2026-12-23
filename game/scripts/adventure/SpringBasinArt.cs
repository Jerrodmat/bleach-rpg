using Godot;

namespace Adventure;

// Original shallow slate spring/pipes. All seeded stones and the actual
// existing koi plane, physical basin and refuge authority stay unchanged.
internal static class SpringBasinArt
{
    internal static bool Enabled=OS.GetCmdlineUserArgs().Contains("fourth-division-spring");
    static (float Height,string Tone)[]? last;
    static ArrayMesh? stoneMesh,flowMesh;
    static StandardMaterial3D? finish;
    static ShaderMaterial? flowFinish;
    sealed class Builder:IDisposable
    {
        readonly SurfaceTool t=new();
        readonly Color shale=new("293349"),slate=new("505c62"),moss=new("638176"),bamboo=new("749454"),
            green=new("41745c"),cut=new("b0bd83"),dark=new("171d2d");
        internal Builder(){t.Begin(Godot.Mesh.PrimitiveType.Triangles);}
        void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 n,Color tone,Vector2 tag)
        {
            var cross=(b-a).Cross(c-a);if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(n)>0){(b,c)=(c,b);cross=-cross;}
            t.SetNormal(-cross.Normalized());t.SetColor(tone.SrgbToLinear());t.SetUV2(tag);
            t.AddVertex(a);t.AddVertex(b);t.AddVertex(c);
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n,Color tone,Vector2 tag)
        {Tri(a,b,c,n,tone,tag);Tri(a,c,d,n,tone,tag);}
        void StoneBox(Vector3 p,Vector3 size,Color tone,Vector2 tag,float bevel)
        {
            float w=size.X*.5f,d=size.Z*.5f,h=size.Y*.5f,r=Mathf.Min(bevel,Mathf.Min(w,d)*.46f);
            Vector2[] ring=[new(-w+r,-d),new(w-r,-d),new(w,-d+r),new(w,d-r),
                new(w-r,d),new(-w+r,d),new(-w,d-r),new(-w,-d+r)];
            Vector3 P(int k,int sign)=>p+new Vector3(ring[k].X,sign*h,ring[k].Y);
            for(int k=0;k<8;k++)
            {
                int j=(k+1)%8;var n=(P(k,1)+P(j,1))*.5f-p-Vector3.Up*h;
                Quad(P(k,-1),P(j,-1),P(j,1),P(k,1),n,tone.Darkened(k%2==0?.04f:.17f),tag);
                Tri(p+Vector3.Up*h,P(k,1),P(j,1),Vector3.Up,tone.Lightened(.1f),tag);
                Tri(p+Vector3.Down*h,P(k,-1),P(j,-1),Vector3.Down,tone.Darkened(.2f),tag);
            }
        }
        void Basin()
        {
            const float z=-8.74f;
            // Exact original 16x.44x5.98 physical rectangular basin. The
            // original transparent water stays at .48. These are visible
            // cut-stone skins flush within its old envelope, not new steps.
            StoneBox(new(0,.20f,z),new(15.86f,.40f,5.84f),shale,new(0,0),.035f);
            StoneBox(new(0,.42f,z),new(16,.04f,5.98f),slate,new(0,1),.025f);
            foreach(int s in new[]{-1,1})
            for(int row=0;row<2;row++)
            {
                float y=.105f+row*.20f;
                for(int i=0;i<12;i++)
                {
                    float x=(i-5.5f)*1.30f;
                    StoneBox(new(x,y,z+s*2.93f),new(1.275f,.19f,.12f),
                        (i+row)%5==0?moss:slate.Lerp(shale,.18f+.06f*((i+row)%4)),new(1,(s<0?0:24)+row*12+i),.04f);
                }
                for(int k=0;k<5;k++)
                {
                    float at=z+(k-2)*1.15f;
                    StoneBox(new(s*7.94f,y,at),new(.12f,.19f,1.12f),
                        (k+row)%3==0?moss:slate,new(2,(s<0?0:10)+row*5+k),.04f);
                }
            }
            // The two originally non-solid side rim caps retain exact x,
            // y, z and old outer dimensions, now visibly jointed stone.
            foreach(int s in new[]{-1,1})
            for(int k=0;k<5;k++)
                StoneBox(new(s*7.84f,.42f,-8.78f+(k-2)*1.112f),new(.54f,.84f,1.087f),
                    k%2==0?slate:moss.Lerp(slate,.67f),new(3,(s<0?0:5)+k),.09f);
        }
        void Rock(int id,float height,string tone)
        {
            // All 19 old y choices and tint draws are consumed by the caller
            // unchanged. No extra RNG. Asymmetric broad river stones are
            // ornament, not extra support surfaces.
            int j=id-9;var center=new Vector3(j*.9f,0,-5.82f);
            var spin=new Basis(Vector3.Up,j*.39f);const int sides=10;
            float[] hs=[0,.19f,.68f,1],rs=[.70f,1,.87f,.55f];
            Vector3 P(int row,int k)
            {
                float a=k*Mathf.Tau/sides;
                float f=.86f+.13f*Mathf.Sin(k*2.41f+id*1.31f);
                float y=height*hs[row];
                if(row==3)y-=height*.045f*(.5f+.5f*Mathf.Sin(k*2.3f+id));
                return center+spin*new Vector3(.77f*Mathf.Cos(a)*rs[row]*f,y,.675f*Mathf.Sin(a)*rs[row]*f);
            }
            var paint=new Color(tone);
            for(int row=0;row<3;row++)for(int k=0;k<sides;k++)
            {
                int l=(k+1)%sides;var a=P(row,k);var b=P(row,l);var c=P(row+1,l);var d=P(row+1,k);
                var n=(a+b+c+d)*.25f-center-new Vector3(0,height*.45f,0);
                Quad(a,b,c,d,n,row==2&&k%3==id%3?moss:paint.Lerp(shale,.08f*(k%4)),new(4,id));
            }
            for(int k=0;k<sides;k++)
            {
                int l=(k+1)%sides;
                Tri(center,P(0,k),P(0,l),Vector3.Down,shale,new(4,id));
                Tri(center+Vector3.Up*height,P(3,k),P(3,l),Vector3.Up,paint.Lightened(.1f),new(4,id));
            }
        }
        void BambooSupport(int s)
        {
            const int sides=12;float x=s*3.28f;
            Vector3 C(float f)=>new(x,.44f+f*1.67f,-10.68f);
            float[] f=[0,.35f,.68f,1],r=[.13f,.125f,.13f,.115f];
            Vector3 P(int i,int k)
            {
                float a=k*Mathf.Tau/sides;return C(f[i])+new Vector3(Mathf.Cos(a)*r[i],0,Mathf.Sin(a)*r[i]);
            }
            for(int i=0;i<3;i++)for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;var n=(P(i,k)+P(i,j))*.5f-C(f[i]);
                Quad(P(i,k),P(i,j),P(i+1,j),P(i+1,k),n,k%3==0?green:bamboo,new(5,s));
            }
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;
                Tri(C(0),P(0,k),P(0,j),Vector3.Down,green,new(5,s));
                Tri(C(1),P(3,k),P(3,j),Vector3.Up,cut,new(5,s));
            }
        }
        void Mouth(int s)
        {
            // Exact old bamboo start and real old dark mouth tip. The
            // original water ribbon will originate under the open lip.
            var start=new Vector3(s*3.28f,1.92f,-11.13f);var end=new Vector3(s*3.28f,1.62f,-9.11f);
            var axis=(end-start).Normalized();var u=Vector3.Right;var w=axis.Cross(u).Normalized();
            const int sides=12;
            float[] f=[0,.72f,.91f,1],r=[.16f,.16f,.145f,.095f];
            Vector3 C(float x)=>start.Lerp(end,x);
            Vector3 Ring(Vector3 c,float radius,int k)
            {float a=k*Mathf.Tau/sides;return c+radius*(u*Mathf.Cos(a)+w*Mathf.Sin(a));}
            Vector3 P(int i,int k)=>Ring(C(f[i]),r[i],k);
            for(int i=0;i<3;i++)for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;var n=(P(i,k)+P(i,j))*.5f-C(f[i]);
                Quad(P(i,k),P(i,j),P(i+1,j),P(i+1,k),n,k%4==0?green:bamboo,new(6,s));
            }
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;
                Tri(start,P(0,k),P(0,j),-axis,cut,new(6,s));
                var a=Ring(end,.071f,k);var b=Ring(end,.071f,j);
                Quad(P(3,k),P(3,j),b,a,axis,cut,new(7,s));
                Quad(a,b,Ring(end-axis*.18f,.071f,j),Ring(end-axis*.18f,.071f,k),
                    end-(a+b)*.5f,dark,new(8,s));
            }
        }
        internal ArrayMesh Stone((float Height,string Tone)[] seeds)
        {
            Basin();
            for(int i=0;i<seeds.Length;i++)Rock(i,seeds[i].Height,seeds[i].Tone);
            foreach(int s in new[]{-1,1}){BambooSupport(s);Mouth(s);}
            return t.Commit();
        }
        internal ArrayMesh Flow()
        {
            // Two thin crossing curved cascades per real old tap. Their
            // source and arrival use the old line endpoints; no new water
            // hazard or healing circle.
            var tint=new Color("a5eae6");
            foreach(int s in new[]{-1,1})for(int plane=0;plane<2;plane++)
            {
                Vector3 P(int i,int side)
                {
                    float f=i/8f;float y=Mathf.Lerp(1.61f,.51f,f),z=Mathf.Lerp(-9.13f,-9.08f,f)+.035f*Mathf.Sin(f*Mathf.Pi);
                    var at=new Vector3(s*3.28f,y,z);
                    float radius=Mathf.Lerp(.035f,.058f,f);
                    return at+(plane==0?Vector3.Right:Vector3.Back)*(side*radius);
                }
                for(int i=0;i<8;i++)Quad(P(i,-1),P(i,1),P(i+1,1),P(i+1,-1),
                    plane==0?Vector3.Back:Vector3.Right,tint,new(9,s*2+plane));
            }
            return t.Commit();
        }
        public void Dispose()=>t.Dispose();
    }
    internal static void Mount(Node3D owner,Transform3D pose,(float Height,string Tone)[] seeds)
    {
        if(stoneMesh==null||last==null||!last.SequenceEqual(seeds))
        {
            using var b=new Builder();stoneMesh=b.Stone(seeds);last=seeds.ToArray();
        }
        if(flowMesh==null){using var b=new Builder();flowMesh=b.Flow();}
        finish??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=false,Roughness=.88f};
        flowFinish??=new ShaderMaterial{Shader=new Shader{Code="""
            shader_type spatial;
            render_mode unshaded, cull_disabled, depth_draw_never;
            varying float fall_height;
            void vertex(){fall_height=VERTEX.y;}
            void fragment(){
                float streak=smoothstep(.65,.94,.5+.5*sin(fall_height*29.+TIME*12.));
                ALBEDO=COLOR.rgb*(.76+.30*streak)+vec3(.05,.17,.16)*streak;
                ALPHA=.54+.24*streak;
            }
            """}};
        owner.AddChild(new MeshInstance3D{Name="FourthDivisionSpringStone",Transform=pose,Mesh=stoneMesh,MaterialOverride=finish});
        owner.AddChild(new MeshInstance3D{Name="FourthDivisionSpringFlow",Transform=pose,Mesh=flowMesh,MaterialOverride=flowFinish,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }
}
