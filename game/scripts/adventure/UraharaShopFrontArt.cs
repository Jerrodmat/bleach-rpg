using Godot;

namespace Adventure;

// The actual first-chapter Urahara Shop, not a new story location.
// Preserve the old structural boxes, doorway, counter, actual brush sign,
// lanterns and interior furnishings. Entirely original local geometry.
internal static class UraharaShopFrontArt
{
    internal static bool Enabled=OS.GetCmdlineUserArgs().Contains("urahara-shop-front");
    static ArrayMesh? geometry;
    static StandardMaterial3D? finish;
    static readonly Color Tile=new("354761"),Rim=new("516678"),Cedar=new("552f39"),Panel=new("809799"),Matcha=new("376b55"),Hem=new("f6e8cd");
    sealed class Surface:IDisposable
    {
        readonly SurfaceTool tool=new();
        internal Surface()=>tool.Begin(Mesh.PrimitiveType.Triangles);
        void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 outward,Color tint,Vector2 tag)
        {
            var cross=(b-a).Cross(c-a);
            if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(outward)>0){(b,c)=(c,b);cross=-cross;}
            tool.SetNormal(-cross.Normalized());tool.SetColor(tint);tool.SetUV2(tag);
            tool.AddVertex(a);tool.AddVertex(b);tool.AddVertex(c);
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 outward,Color tint,Vector2 tag)
        {Tri(a,b,c,outward,tint,tag);Tri(a,c,d,outward,tint,tag);}
        // Recessed/beveled timber sections. The eight-sided sweep has no
        // intersecting corner faces. Its original maximum dimensions are exact.
        internal void Trim(Vector3 center,Vector3 size,bool alongX,Color tone,Vector2 tag)
        {
            float length=(alongX?size.X:size.Y)*.5f;
            float a=(alongX?size.Y:size.X)*.5f,b=size.Z*.5f,bevel=Mathf.Min(a,b)*.24f;
            Vector2[] section=[new(-a+bevel,-b),new(a-bevel,-b),new(a,-b+bevel),new(a,b-bevel),
                new(a-bevel,b),new(-a+bevel,b),new(-a,b-bevel),new(-a,-b+bevel)];
            Vector3 P(int end,int i)=>center+(alongX?new Vector3(end*length,section[i].X,section[i].Y):
                new Vector3(section[i].X,end*length,section[i].Y));
            for(int i=0;i<8;i++)
            {
                int k=(i+1)%8;var p=section[i]+section[k];
                Vector3 n=alongX?new(0,p.X,p.Y):new(p.X,0,p.Y);
                var c=i switch{0=>tone.Darkened(.18f),2 or 4=>tone.Lightened(.10f),3=>tone.Lightened(.035f),_=>tone};
                Quad(P(-1,i),P(-1,k),P(1,k),P(1,i),n,c,tag);
                var axis=alongX?Vector3.Right:Vector3.Up;
                Tri(center-axis*length,P(-1,i),P(-1,k),-axis,tone.Darkened(.09f),tag);
                Tri(center+axis*length,P(1,i),P(1,k),axis,tone.Lightened(.06f),tag);
            }
        }
        // A continuous low tiled roof flush over the original flat physical
        // awning. Profile rib centers use the original .52m tile spacing.
        // Actual bounded upper slope is corrugated, with overlapping-looking
        // courses and a ceramic fascia, not 39 isolated rectangular sticks.
        internal void Eave()
        {
            const int nx=156,nz=12;const float halfX=10.18f,halfZ=1.075f;
            Vector2 tag=new(1,0);
            var pose=new Transform3D(new Basis(Vector3.Right,.27f),new Vector3(0,3.59f,7.63f));
            Vector3 P(int i,int j,bool top)
            {
                float x=-halfX+2*halfX*i/nx,z=-halfZ+2*halfZ*j/nz;
                float ridge=Mathf.Pow(.5f+.5f*Mathf.Cos(x*Mathf.Tau/.52f),2.5f);
                float lap=j%3==0?.013f:j%3==1?-.007f:0;
                float y=top?.068f+ridge*.047f+lap:-.115f;
                return pose*new Vector3(x,y,z);
            }
            for(int i=0;i<nx;i++)
            for(int j=0;j<nz;j++)
            {
                float x=-halfX+2*halfX*(i+.5f)/nx;
                float ridge=Mathf.Pow(.5f+.5f*Mathf.Cos(x*Mathf.Tau/.52f),2.5f);
                var tone=Tile.Lerp(Rim,.24f+.64f*ridge).Darkened(j%3==0?.07f:0);
                Quad(P(i,j,true),P(i+1,j,true),P(i+1,j+1,true),P(i,j+1,true),pose.Basis.Y,tone,tag);
                Quad(P(i,j,false),P(i+1,j,false),P(i+1,j+1,false),P(i,j+1,false),-pose.Basis.Y,Tile.Darkened(.28f),tag);
            }
            for(int i=0;i<nx;i++)
            foreach(int j in new[]{0,nz})
                Quad(P(i,j,false),P(i+1,j,false),P(i+1,j,true),P(i,j,true),pose.Basis.Z*(j==0?-1:1),Rim.Darkened(.17f),tag);
            for(int j=0;j<nz;j++)
            foreach(int i in new[]{0,nx})
                Quad(P(i,j,false),P(i,j+1,false),P(i,j+1,true),P(i,j,true),Vector3.Right*(i==0?-1:1),Tile.Darkened(.17f),tag);
        }
        // Five curtains remain in their authored total width and heights.
        // Front/back thin shell, separate cloth gaps, painted cream hem.
        internal void Noren(int index)
        {
            const int n=12,rows=6;
            float drop=Math.Abs(index)==2?.97f:.49f,xc=index*.87f;
            Vector2 tag=new(2,index);
            Vector3 P(int i,int r,bool face)
            {
                float u=(float)i/n,t=(float)r/rows;
                float y=3.25f-drop*t;
                // Tiny soft scallop is above the old lowest hem; center
                // clearance is identical or greater. Existing side lengths
                // and open entry remain visually recognizable.
                y+=.017f*Mathf.Sin(u*Mathf.Pi)*Mathf.Pow(t,3);
                float fold=.031f*Mathf.Sin(u*Mathf.Tau*2+index*.71f)*Mathf.Sin(t*Mathf.Pi*.5f);
                return new(xc+(u-.5f)*.84f,y,7.39f+fold+(face?.019f:-.019f));
            }
            for(int i=0;i<n;i++)
            for(int r=0;r<rows;r++)
            {
                var c=r==rows-1?Hem:Matcha.Lightened(.03f+.16f*(.5f+.5f*Mathf.Cos(i*Mathf.Tau/6)));
                Quad(P(i,r,true),P(i+1,r,true),P(i+1,r+1,true),P(i,r+1,true),Vector3.Back,c,tag);
                Quad(P(i,r,false),P(i+1,r,false),P(i+1,r+1,false),P(i,r+1,false),Vector3.Forward,c.Darkened(.18f),tag);
            }
            for(int i=0;i<n;i++)
            foreach(int r in new[]{0,rows})
                Quad(P(i,r,false),P(i+1,r,false),P(i+1,r,true),P(i,r,true),r==0?Vector3.Up:Vector3.Down,r==0?Matcha:Hem,tag);
            for(int r=0;r<rows;r++)
            foreach(int i in new[]{0,n})
                Quad(P(i,r,false),P(i,r+1,false),P(i,r+1,true),P(i,r,true),i==0?Vector3.Left:Vector3.Right,Matcha.Darkened(.14f),tag);
        }
        // The old panel rectangles lie only .145m outside the physical
        // end wall. Frame the full 11 upper bays on each street/back side,
        // using the same wall envelope, dark painted inset and timber trim.
        internal void Upper(int bay,int side)
        {
            float x=bay*1.66f,z=side*7.145f;
            Vector2 tag=new(3,bay*2+(side>0?1:0));
            var n=Vector3.Back*side;
            void Face(float lo,float hi,float y0,float y1,float depth,Color c)
            {
                Quad(new(x+lo,y0,z-depth*side),new(x+hi,y0,z-depth*side),
                    new(x+hi,y1,z-depth*side),new(x+lo,y1,z-depth*side),n,c,tag);
            }
            Face(-.755f,.755f,4.685f,6.575f,.018f,Panel.Darkened(.08f));
            Face(-.65f,.65f,4.83f,6.43f,.009f,Panel.Darkened(.22f));
            float inset=z-.025f*side;
            foreach(int sx in new[]{-1,1})
            {
                Trim(new(x+sx*.701f,5.63f,inset),new(.108f,1.89f,.05f),false,Cedar,tag);
                Trim(new(x,5.63f+sx*.89f,inset),new(1.294f,.11f,.05f),true,Cedar,tag);
                Trim(new(x+sx*.216f,5.63f,inset),new(.075f,1.67f,.05f),false,Cedar.Lightened(.12f),tag);
            }
            Trim(new(x,5.63f,inset),new(1.294f,.075f,.05f),true,Cedar,tag);
            for(int j=-1;j<=1;j++)
                Face(j*.432f-.15f,j*.432f+.15f,5.92f,6.27f,.004f,Panel.Lightened(.10f+j*.025f));
        }
        internal void Lattice(int side)
        {
            Vector2 tag=new(4,side);
            for(int j=1;j<=8;j++)
                Trim(new((2.45f+.79f*j)*side,1.74f,7.22f),new(.081f,2.39f,.08f),false,Cedar,tag);
            Trim(new(5.98f*side,1.61f,7.23f),new(6.94f,.1f,.09f),true,Cedar.Lightened(.07f),tag);
        }
        internal ArrayMesh Bake()=>tool.Commit();
        public void Dispose()=>tool.Dispose();
    }
    internal static void Mount(StaticBody3D owner,Transform3D pose)
    {
        if(geometry==null)
        {
            using var s=new Surface();s.Eave();
            for(int j=-2;j<=2;j++)s.Noren(j);
            for(int j=-5;j<=5;j++)foreach(int side in new[]{-1,1})s.Upper(j,side);
            s.Lattice(-1);s.Lattice(1);
            geometry=s.Bake();
        }
        finish??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,Roughness=.87f};
        owner.AddChild(new MeshInstance3D{Name="UraharaShopCraftedFront",Mesh=geometry,MaterialOverride=finish,Transform=pose});
    }
}
