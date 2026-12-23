using Godot;

namespace Adventure;

public partial class WorldArt
{
    internal static bool ArcadeUpperArtEnabled=!OS.GetCmdlineUserArgs().Contains("classic-karakura-upper");
    UpperArcadeBatch? arcadeUpper;
    ShaderMaterial? arcadeUpperWindows;
    readonly record struct UpperFace(Vector3 Origin,Vector3 Across,Vector3 Normal,float Width,int Side)
    {
        internal Vector3 P(float x,float y,float depth)=>Origin+Across*x+Vector3.Up*y+Normal*depth;
    }

    sealed class UpperMesh:IDisposable
    {
        readonly SurfaceTool tool=new();
        readonly bool linear;
        internal int Triangles{get;private set;}
        internal UpperMesh(bool linearColors){linear=linearColors;tool.Begin(Mesh.PrimitiveType.Triangles);}
        internal void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 n,Color tint,Vector2 tag,Vector2 ua=default,Vector2 ub=default,Vector2 uc=default)
        {
            var cross=(b-a).Cross(c-a);
            if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(n)>0){(b,c)=(c,b);(ub,uc)=(uc,ub);cross=-cross;}
            tool.SetNormal(-cross.Normalized());tool.SetColor(linear?tint.SrgbToLinear():tint);tool.SetUV2(tag);
            tool.SetUV(ua);tool.AddVertex(a);tool.SetUV(ub);tool.AddVertex(b);tool.SetUV(uc);tool.AddVertex(c);
            Triangles++;
        }
        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n,Color tint,Vector2 tag)
        {
            Tri(a,b,c,n,tint,tag,Vector2.Zero,Vector2.Right,Vector2.One);
            Tri(a,c,d,n,tint,tag,Vector2.Zero,Vector2.One,Vector2.Down);
        }
        internal void Rect(UpperFace f,float x,float y,float w,float h,float depth,Color c,Vector2 tag)
        {
            float l=x-w*.5f,r=x+w*.5f,b=y-h*.5f,t=y+h*.5f;
            Quad(f.P(l,b,depth),f.P(r,b,depth),f.P(r,t,depth),f.P(l,t,depth),f.Normal,c,tag);
        }
        internal ArrayMesh Bake()=>tool.Commit();
        public void Dispose()=>tool.Dispose();
    }

    sealed class UpperArcadeBatch:IDisposable
    {
        internal readonly UpperMesh Walls=new(false),Windows=new(true);
        internal void Frame(UpperFace f,float x,float y,float w,float h,Color outer,Color inner,Color bright,Vector2 tag)
        {
            // Actual closed bevel: outer border rises from the wall,
            // inner edge slopes back toward the recessed opaque glass.
            float l=x-w*.5f,r=x+w*.5f,b=y-h*.5f,t=y+h*.5f;
            const float e=.105f;
            Vector3[] Boundary(float inset,float depth)=>[
                f.P(l+inset,b+inset,depth),f.P(r-inset,b+inset,depth),
                f.P(r-inset,t-inset,depth),f.P(l+inset,t-inset,depth)];
            var back=Boundary(0,.009f);var front=Boundary(0,.130f);var lip=Boundary(e,.055f);
            for(int k=0;k<4;k++)
            {
                int j=(k+1)%4;var n=k switch{0=>Vector3.Down,1=>f.Across,2=>Vector3.Up,_=>-f.Across};
                Walls.Quad(back[k],back[j],front[j],front[k],n,outer.Darkened(.12f),tag);
                Walls.Quad(front[k],front[j],lip[j],lip[k],f.Normal,k==0?bright:k==2?inner.Darkened(.24f):inner,tag);
            }
        }
        public void Dispose(){Walls.Dispose();Windows.Dispose();}
    }

    UpperFace[] UpperFaces()
    {
        var center=_district*new Vector3(lotX,0,lotZ);
        var right=_district.X;var front=_district.Z;
        // Actual old solid building: 13.72 x 13.56. New visible edge
        // stays within the old 14.17 x 14.03 floor belt envelope.
        return [
            new(center+front*6.78f,right,front,13.72f,0),
            new(center-right*6.86f,front,-right,13.56f,1),
            new(center-front*6.78f,-right,-front,13.72f,2),
            new(center+right*6.86f,-front,right,13.56f,3)];
    }

    void QueueArcadeUpperFloor(int shop,int floor,float y,string paint,string accent,string[] glass)
    {
        var batch=arcadeUpper??=new();
        var wall=new Color(paint);var cloth=new Color(accent);var ink=new Color("35404b");
        var tag=new Vector2(shop,floor);
        foreach(var face in UpperFaces())
        {
            bool side=face.Side%2!=0;
            float step=side?2.25f:2.42f;
            // Distinct high-level uses, not six clones of one glass band.
            float w=shop switch {0=>1.69f,1=>1.94f,2=>1.44f,3=>1.77f,4=>1.84f,_=>2.02f};
            float h=shop switch {0=>1.76f,1=>1.65f,2=>2.08f,3=>1.91f,4=>1.70f,_=>1.57f};
            var frame=shop switch {0=>wall.Lerp(ink,.67f),1=>cloth.Lerp(ink,.39f),2=>cloth.Lerp(ink,.82f),
                3=>new Color("71584a"),4=>cloth.Lerp(ink,.54f),_=>ink.Lerp(cloth,.25f)};
            var highlight=wall.Lerp(frame,.23f);
            for(int k=0;k<5;k++)
            {
                float x=(k-2)*step;
                float width=w;
                if((shop is 1 or 4) && (k is 0 or 4))width-=.34f;
                if(shop==3 && k==2)width-=.31f;
                if(shop==5 && (k&1)==1)width-=.22f;
                float height=h;
                var pane=new Vector2(shop+(face.Side*5+k+1)/32f,floor);
                // Capping blue glass occupies part of each old band, with
                // broad genuine wall gaps and individually framed panes.
                batch.Frame(face,x,y,width+.21f,height+.21f,frame,frame.Lightened(.11f),highlight,tag);
                batch.Windows.Rect(face,x,y,width,height,.057f,new Color(glass[k]),pane);
                // Sparse real mullions/sills establish apartment/office
                // rhythm without another object, texture or per-pane draw.
                if(shop is 0 or 3 or 4)
                    batch.Walls.Rect(face,x,y-height*.5f-.12f,width+.34f,.075f,.138f,highlight,tag);
                if(shop is 2 or 5)
                    batch.Walls.Rect(face,x,y+.17f,.077f,height-.05f,.062f,frame,tag);
                if((shop is 1 or 4)&&k==2)
                    batch.Walls.Rect(face,x,y+.04f,width-.1f,.072f,.064f,frame,tag);
            }
            // A few restrained courses: retail residences get plaster
            // string courses; hotel gets narrow vertical piers; offices
            // get graphite/lacquer bands. Full open walls stay solid.
            if(shop==2)
            {
                for(int k=-2;k<=2;k++)
                    batch.Walls.Rect(face,k*step+.96f,y,.16f,2.55f,.043f,wall.Lerp(cloth,.30f),tag);
                batch.Walls.Rect(face,0,y+1.23f,face.Width-.12f,.085f,.09f,frame,tag);
            }
            else
            {
                batch.Walls.Rect(face,0,y-1.24f,face.Width-.18f,.15f,.13f,
                    shop is 0 or 3?wall.Darkened(.08f):frame,tag);
                if(shop is 1 or 5)
                    batch.Walls.Rect(face,0,y+1.16f,face.Width-.18f,.11f,.07f,cloth.Darkened(.14f),tag);
            }
        }
    }

    void QueueArcadeUpperRoof(int shop,float h,string wallText,string accent)
    {
        var batch=arcadeUpper??=new();
        var wall=new Color(wallText);var cloth=new Color(accent);
        var tag=new Vector2(shop,-1);
        var pose=new Transform3D(_district,_district*new Vector3(lotX,0,lotZ));
        var rim=shop is 0 or 3?wall.Lerp(new Color("4c5961"),.65f):cloth.Lerp(new Color("343d49"),.73f);
        // The exact old roof and penthouse mass still cast their old
        // shadows. Add only a shallow painted fascia and roof finish, not
        // another collision-looking eave or rooftop equipment.
        foreach(int s in new[]{-1,1})
        {
            var longFace=new UpperFace(pose*new Vector3(7.07f*s,0,0),pose.Basis.Z,pose.Basis.X*s,14,1);
            var shortFace=new UpperFace(pose*new Vector3(0,0,7*s),pose.Basis.X,pose.Basis.Z*s,14.14f,0);
            batch.Walls.Rect(longFace,0,h-.19f,13.96f,.20f,.008f,rim,tag);
            batch.Walls.Rect(shortFace,0,h-.19f,14.09f,.20f,.008f,rim,tag);
            // Painted rooftop seams sit 12mm over the deck, not a physical obstacle.
            float x=s*4.74f;
            // Draw actual horizontal UV-free thin roof paint along local Z.
            Vector3 P(float a,float z)=>pose*new Vector3(a,h+.012f,z);
            batch.Walls.Quad(P(x-.032f,-5.95f),P(x+.032f,-5.95f),P(x+.032f,5.95f),P(x-.032f,5.95f),
                Vector3.Up,wall.Darkened(.18f),tag);
        }
        // The old service penthouse retains exact 3x2x4 render/solid hull.
        var pp=pose*new Vector3(-3,0,-1);
        var service=new UpperFace(pp,pose.Basis.X,pose.Basis.Z,3,0);
        batch.Walls.Rect(service,0,h+.87f,1.13f,1.74f,.008f,rim,tag);
        batch.Walls.Rect(service,0,h+.87f,.93f,1.54f,.016f,rim.Lightened(.18f),tag);
        batch.Walls.Rect(service,.34f,h+.76f,.07f,.23f,.030f,cloth,tag);
        var flank=new UpperFace(pose*new Vector3(-1.5f,0,-3),-pose.Basis.Z,pose.Basis.X,4,1);
        batch.Walls.Rect(flank,0,h+1.04f,2.36f,.78f,.008f,rim,tag);
        for(int i=-2;i<=2;i++)
            batch.Walls.Rect(flank,0,h+1.04f+.127f*i,2.21f,.037f,.026f,wall,tag);
    }

    void FinishArcadeUpper()
    {
        var batch=arcadeUpper;
        arcadeUpper=null;
        if(batch==null)return;
        using(batch)
        {
            if(batch.Walls.Triangles==0||batch.Windows.Triangles==0)return;
            arcadeUpperWindows=new ShaderMaterial{Shader=GD.Load<Shader>("res://shaders/karakura_upper_windows.gdshader")};
            // Match the ordinary glass paint without changing the authored
            // arcade geometry, UV2 room seed, lighting or night occupancy.
            arcadeUpperWindows.SetShaderParameter("karakura_painted_town",paintedTown);
            _solid.AddChild(new MeshInstance3D{Name="Karakura_UpperArcadeWalls",Mesh=batch.Walls.Bake(),
                MaterialOverride=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,Roughness=.88f},
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
            _solid.AddChild(new MeshInstance3D{Name="Karakura_UpperArcadeWindows",Mesh=batch.Windows.Bake(),
                MaterialOverride=arcadeUpperWindows,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
    }
}
