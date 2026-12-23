using Godot;

namespace Adventure;

// Game-original ceremonial perimeter gate, inspired by Bleach's vast
// white-walled Soul Reaper city. No additional collider, asset or light.
internal static class SeireiteiGateArt
{
    internal static bool Enabled=!OS.GetCmdlineUserArgs().Contains("classic-seireitei-gates");
    static readonly Color Ivory=new("fff8e7"), Sand=new("e0d4b9"), Slate=new("293349"),
        Noir=new("171d2d"), Mortar=new("aaa69e"), Vermilion=new("bf382b"),
        Brass=new("efac47"), Timber=new("6d3931"), RoofInk=new("273249"), Tile=new("43536d");
    static ArrayMesh? bodyMesh,roofMesh;
    static ShaderMaterial? roofPaint;
    static readonly Dictionary<string,ShaderMaterial> bodyPaint=[];

    sealed class Surface:IDisposable
    {
        readonly SurfaceTool tool=new();
        internal Surface()=>tool.Begin(Mesh.PrimitiveType.Triangles);
        internal void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 outward,Color tint,bool dye=false)
        {
            var cross=(b-a).Cross(c-a);
            if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(outward)>0){(b,c)=(c,b);cross=-cross;}
            tool.SetNormal(-cross.Normalized());tool.SetColor(tint.SrgbToLinear());
            tool.SetUV(new Vector2(dye?1:0,0));
            tool.AddVertex(a);tool.AddVertex(b);tool.AddVertex(c);
        }
        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 outward,Color tint,bool dye=false)
        {Tri(a,b,c,outward,tint,dye);Tri(a,c,d,outward,tint,dye);}
        internal void Box(Vector3 p,Vector3 size,Color tint,bool dye=false)
        {
            var e=size*.5f;
            Vector3 P(int x,int y,int z)=>p+e*new Vector3(x,y,z);
            var a=P(-1,-1,-1);var b=P(1,-1,-1);var c=P(1,1,-1);var d=P(-1,1,-1);
            var f=P(-1,-1,1);var g=P(1,-1,1);var h=P(1,1,1);var i=P(-1,1,1);
            Quad(a,b,c,d,Vector3.Forward,tint,dye);Quad(f,g,h,i,Vector3.Back,tint,dye);
            Quad(a,f,i,d,Vector3.Left,tint.Darkened(.085f),dye);Quad(b,g,h,c,Vector3.Right,tint,dye);
            Quad(d,c,h,i,Vector3.Up,tint.Lightened(.08f),dye);Quad(a,b,g,f,Vector3.Down,tint.Darkened(.15f),dye);
        }
        internal void Courses(float x,float z,(float Y,float W,float D,Color C)[] rings)
        {
            Vector3 P(int i,int corner)
            {
                var r=rings[i];
                return new(x+((corner==0||corner==3)?-.5f:.5f)*r.W,r.Y,z+(corner<2?-.5f:.5f)*r.D);
            }
            Vector3[] normals=[Vector3.Forward,Vector3.Right,Vector3.Back,Vector3.Left];
            for(int i=0;i<rings.Length-1;i++)
            for(int k=0;k<4;k++)
            {
                var n=normals[k];
                if(Mathf.IsEqualApprox(rings[i].Y,rings[i+1].Y))
                    n=rings[i+1].W>rings[i].W?Vector3.Down:Vector3.Up;
                Quad(P(i,k),P(i,(k+1)%4),P(i+1,(k+1)%4),P(i+1,k),n,rings[i].C);
            }
            int top=rings.Length-1;
            Quad(P(0,0),P(0,1),P(0,2),P(0,3),Vector3.Down,rings[0].C);
            Quad(P(top,0),P(top,1),P(top,2),P(top,3),Vector3.Up,rings[top].C);
        }
        internal void Disk(Vector3 c,float radius,int n,Vector3 facing,Color tint,bool dye=false)
        {
            Vector3 P(int k)=>c+new Vector3(radius*Mathf.Sin(k*Mathf.Tau/n),radius*Mathf.Cos(k*Mathf.Tau/n),0);
            for(int k=0;k<n;k++)Tri(c,P(k),P(k+1),facing,tint,dye);
        }
        internal void Rim(Vector3 c,float ri,float ro,float bevel,int n,Vector3 facing,Color tint)
        {
            Vector3 P(int k,float r,float h)=>c+new Vector3(r*Mathf.Sin(k*Mathf.Tau/n),r*Mathf.Cos(k*Mathf.Tau/n),0)+facing*h;
            for(int k=0;k<n;k++)
            {
                Quad(P(k,ri,bevel),P(k+1,ri,bevel),P(k+1,ro,0),P(k,ro,0),facing,tint);
                var d=(P(k,ro,0)+P(k+1,ro,0)-c*2).Normalized();
                Quad(P(k,ro,0),P(k+1,ro,0),P(k+1,ro,-.10f),P(k,ro,-.10f),d,tint.Darkened(.15f));
            }
        }
        internal ArrayMesh Bake()=>tool.Commit();
        public void Dispose()=>tool.Dispose();
    }

    internal static void Mount(StaticBody3D owner,Transform3D pose,string silk)
    {
        if(bodyMesh==null||roofMesh==null)
        {
            using var body=new Surface();using var roof=new Surface();
            foreach(int s in new[]{-1,1})
            {Tower(body,14.45f*s);Roof(roof,14.45f*s,28,11,13,2.8f);}
            Bridge(body);Roof(roof,0,25.44f,24,10,2.87f);
            bodyMesh=body.Bake();roofMesh=roof.Bake();
        }
        if(!bodyPaint.TryGetValue(silk,out var paint))
        {
            paint=new ShaderMaterial{Shader=GD.Load<Shader>("res://shaders/seireitei_gate_finish.gdshader")};
            paint.SetShaderParameter("cardinal_dye",new Color(silk));
            bodyPaint.Add(silk,paint);
        }
        if(roofPaint==null)
        {
            roofPaint=new ShaderMaterial{Shader=GD.Load<Shader>("res://shaders/seireitei_gate_finish.gdshader")};
            roofPaint.SetShaderParameter("roof",true);
        }
        owner.AddChild(new MeshInstance3D{Name="SeireiteiGateSculpt",Mesh=bodyMesh,MaterialOverride=paint,Transform=pose});
        owner.AddChild(new MeshInstance3D{Name="SeireiteiGateTiles",Mesh=roofMesh,MaterialOverride=roofPaint,Transform=pose});
    }

    static void Tower(Surface m,float x)
    {
        // Old tower collision footprint 8 x 28 x 10.5. Heavy battered
        // charcoal foot, white keep and layered corbel gallery remain
        // within the previously visible plinth/cap envelopes.
        m.Courses(x,0,[
            (0,8.55f,10.89f,Noir),(.28f,8.55f,10.89f,Slate),
            (.58f,8.42f,10.76f,Slate),(4.52f,8.42f,10.69f,Slate),
            (4.61f,8.37f,10.62f,Mortar),(4.82f,8.26f,10.57f,Noir),(5.10f,8.04f,10.53f,Sand)]);
        m.Box(new(x,14.90f,0),new(8,19.60f,10.5f),Ivory);
        m.Courses(x,0,[
            (24.70f,8,10.5f,Timber),(24.89f,8.28f,10.78f,Noir),
            (25.08f,8.42f,10.98f,Vermilion),(26.76f,8.42f,10.98f,Vermilion),
            (26.94f,8.35f,10.91f,Timber),(27.21f,8.20f,10.72f,Noir),(28,8,10.5f,Timber)]);
        // Each approach keeps the existing long dyed standard; its center
        // is intentionally clear of the new carved side panels.
        foreach(int face in new[]{-1,1})
        {
            float z=face*5.27f;
            foreach(int side in new[]{-1,1})
            {
                float a=x+2.83f*side;
                m.Box(new(a,16.1f,z),new(1.32f,12.44f,.15f),Timber);
                m.Box(new(a,16.1f,z+face*.082f),new(.98f,11.94f,.04f),Noir);
                m.Box(new(a,16.1f,z+face*.111f),new(.105f,11.79f,.055f),Sand);
                for(int j=0;j<5;j++)
                    m.Box(new(a,11.22f+2.37f*j,z+face*.12f),new(.99f,.12f,.09f),Brass);
                m.Box(new(x+3.82f*side,14.9f,z),new(.24f,19.61f,.24f),Timber);
                m.Box(new(a,25.98f,face*5.53f),new(1.60f,1.28f,.16f),Noir);
                m.Box(new(a,25.83f,face*5.63f),new(1.25f,.37f,.15f),Brass);
            }
            m.Box(new(x,6.05f,z),new(7.98f,.29f,.19f),Timber);
            m.Box(new(x,23.91f,z),new(7.99f,.30f,.20f),Slate);
            m.Box(new(x,24.26f,z),new(7.98f,.13f,.21f),Brass);
        }
        // Side galleries remain dark, solid-backed panels, never false
        // openings in the actual collision wall.
        foreach(int side in new[]{-1,1})
        {
            float a=x+side*4.025f;
            m.Box(new(a,20.52f,0),new(.06f,3.58f,7.94f),Noir);
            for(int j=-3;j<=3;j++)m.Box(new(a+side*.045f,20.52f,j*1.04f),new(.12f,3.46f,.18f),Timber);
            m.Box(new(a+side*.07f,18.62f,0),new(.17f,.21f,8.39f),Brass);
            m.Box(new(a+side*.07f,22.48f,0),new(.17f,.25f,8.39f),Timber);
            for(int j=-1;j<=1;j++)
                m.Box(new(a+side*.06f,8.32f,j*2.86f),new(.10f,5.76f,.18f),Mortar);
        }
    }

    static void Bridge(Surface m)
    {
        // Actual collision sill is 18.365m. All new central geometry stays
        // above it; nothing is placed in the navigable aperture.
        m.Box(new(0,21.72f,0),new(23,6.71f,7.1f),Slate);
        m.Courses(0,0,[
            (18.80f,23,8.16f,Timber),(19.0f,23,8.28f,Vermilion),
            (19.46f,23,8.28f,Vermilion),(19.55f,22.85f,7.93f,Noir)]);
        m.Courses(0,0,[
            (23.30f,23,8.51f,Noir),(23.46f,23,8.51f,Brass),
            (23.72f,23,8.51f,Brass),(23.95f,22.85f,7.90f,Timber)]);
        foreach(int face in new[]{-1,1})
        {
            var n=Vector3.Back*face;
            m.Box(new(0,21.56f,face*3.56f),new(22.65f,3.63f,.11f),Noir);
            foreach(int s in new[]{-1,1})
            for(int j=1;j<=3;j++)
            {
                float x=s*j*3.07f;
                m.Box(new(x,21.58f,face*3.68f),new(.43f,3.74f,.28f),Timber);
                m.Box(new(x,22.78f,face*3.82f),new(1.06f,.38f,.33f),Vermilion);
                m.Box(new(x,19.95f,face*3.80f),new(.73f,.26f,.27f),Brass);
                m.Box(new(x,21.52f,face*3.82f),new(.18f,2.23f,.12f),Brass);
            }
            m.Box(new(0,21.58f,face*3.91f),new(4.28f,4.40f,.35f),Timber);
            var c=new Vector3(0,21.59f,face*4.15f);
            // Deep, brass-edged twelve-sided ward seal with one cardinal dye.
            // Same plum motif as the existing gate standards, original
            // geometry drawn from both the city and Rukongai approaches.
            m.Disk(c,2.06f,12,n,Noir);
            m.Rim(c,1.78f,2.10f,.18f,12,n,Brass);
            m.Disk(c+n*.19f,1.68f,16,n,Ivory,true);
            m.Disk(c+n*.21f,1.50f,16,n,Noir);
            for(int k=0;k<5;k++)
            {
                float a=Mathf.Tau*k/5;
                var petal=c+n*.24f+new Vector3(Mathf.Sin(a)*.83f,Mathf.Cos(a)*.83f,0);
                m.Disk(petal,.49f,8,n,Brass);
            }
            m.Disk(c+n*.25f,.29f,10,n,Brass);
        }
    }

    static void Roof(Surface m,float x,float y,float w,float d,float rise)
    {
        // Continuous hipped roof over the exact old frustum hull. Main
        // slope stays within .12m; existing eave tips flare by .3m and
        // terminate below the old ridge/corner decorative envelope.
        m.Courses(x,0,[
            (y-.57f,w-.86f,d-.86f,Noir),(y-.35f,w-.33f,d-.33f,Timber),
            (y-.235f,w-.33f,d-.33f,Brass),(y-.18f,w-.08f,d-.08f,Noir),
            (y-.05f,w,d,RoofInk),(y+.04f,w,d,Tile)]);
        Vector3 Point(int face,float u,float t,float add=0)
        {
            float a=Mathf.Lerp(w*.5f,w*.21f,t),b=Mathf.Lerp(d*.5f,d*.21f,t);
            float h=y+rise*t+.10f*Mathf.Sin(Mathf.Pi*t)+.29f*Mathf.Pow(Mathf.Abs(u),6)*Mathf.Pow(1-t,4)+add*(1-.55f*t);
            return face switch{0=>new(x+u*a,h,-b),1=>new(x+a,h,u*b),2=>new(x+u*a,h,b),_=>new(x-a,h,u*b)};
        }
        Vector3[] outward=[Vector3.Forward,Vector3.Right,Vector3.Back,Vector3.Left];
        const int across=10, courses=5;
        for(int face=0;face<4;face++)
        {
            var n=Vector3.Up+outward[face]*.32f;
            for(int row=0;row<courses;row++)
            for(int i=0;i<across;i++)
            {
                float a=Mathf.Lerp(-1,1,i/(float)across),b=Mathf.Lerp(-1,1,(i+1)/(float)across);
                float t=row/(float)courses,q=(row+1)/(float)courses;
                var color=(i+row)%4==0?Tile.Darkened(.09f):Tile;
                m.Quad(Point(face,a,t),Point(face,b,t),Point(face,b,q),Point(face,a,q),n,color);
            }
            // Deliberate coarse, dimensional roof tile rolls along the slope.
            // Each roll has two lit facets and remains welded along its length.
            int tubes=face%2==0?(w>20?16:8):(d>12?10:8);
            for(int k=0;k<tubes;k++)
            {
                float u=Mathf.Lerp(-.91f,.91f,k/(float)(tubes-1)),width=.036f;
                for(int row=0;row<courses;row++)
                {
                    float a=row/(float)courses,b=(row+1)/(float)courses;
                    m.Quad(Point(face,u-width,a,.013f),Point(face,u,a,.149f),
                        Point(face,u,b,.149f),Point(face,u-width,b,.013f),n,Tile.Lightened(.11f));
                    m.Quad(Point(face,u,a,.149f),Point(face,u+width,a,.013f),
                        Point(face,u+width,b,.013f),Point(face,u,b,.149f),n,RoofInk);
                }
            }
            // Curved skirt/soffit at the front edge; no discontinuous stairs.
            for(int i=0;i<across;i++)
            {
                float a=Mathf.Lerp(-1,1,i/(float)across),b=Mathf.Lerp(-1,1,(i+1)/(float)across);
                m.Quad(Point(face,a,0),Point(face,b,0),Point(face,b,0,-.17f),Point(face,a,0,-.17f),outward[face],Noir);
            }
        }
        m.Box(new(x,y+rise,0),new(w*.44f,.22f,d*.44f),Noir);
        foreach(int s in new[]{-1,1})
        foreach(int t in new[]{-1,1})
        {
            // Short beveled upturn at the old hip corner, no new roof height.
            var center=new Vector3(x+s*w*.5f,y+.37f,t*d*.5f);
            m.Box(center,new(.34f,.32f,.34f),RoofInk);
            m.Box(center+Vector3.Up*.20f,new(.27f,.125f,.27f),Brass);
        }
    }
}
