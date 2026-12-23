using Godot;

namespace Adventure;

// Original sculpted Las Noches entrance. This is a game-authored
// interpretation of the white stronghold, not a ripped canonical asset.
internal static class NochesEntranceArt
{
    internal static bool Enabled=!OS.GetCmdlineUserArgs().Contains("classic-noches-entrance");
    sealed class Surface : IDisposable
    {
        readonly SurfaceTool tool=new();
        internal Surface()=>tool.Begin(Mesh.PrimitiveType.Triangles);
        // Godot front faces are clockwise. Explicit outward normals keep
        // the existing culled plaster shader and the real shadow pass.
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
            Quad(a,b,c,d,Vector3.Forward,tint.Darkened(.10f));Quad(f,g,h,i,Vector3.Back,tint);
            Quad(a,f,i,d,Vector3.Left,tint.Darkened(.13f));Quad(b,g,h,c,Vector3.Right,tint.Lightened(.035f));
            Quad(d,c,h,i,Vector3.Up,tint.Lightened(.12f));Quad(a,b,g,f,Vector3.Down,tint.Darkened(.20f));
        }
        internal void Rings(Vector3 center,(float Y,float R,Color Paint)[] profile,int count)
        {
            Vector3 P(int i,int k)
            {
                float a=Mathf.Tau*k/count;
                return center+new Vector3(profile[i].R*Mathf.Sin(a),profile[i].Y,profile[i].R*Mathf.Cos(a));
            }
            for(int i=0;i<profile.Length-1;i++)
            for(int k=0;k<count;k++)
            {
                float a=Mathf.Tau*(k+.5f)/count;
                Vector3 d=new(Mathf.Sin(a),0,Mathf.Cos(a));
                // Use true up/down normal for horizontal ring caps.
                if(Mathf.Abs(profile[i+1].Y-profile[i].Y)<.0001f)
                    d=profile[i+1].R>profile[i].R?Vector3.Down:Vector3.Up;
                var tone=profile[i].Paint;
                if(k%7==2)tone=tone.Darkened(.028f);
                Quad(P(i,k),P(i,k+1),P(i+1,k+1),P(i+1,k),d,tone);
            }
            int row=profile.Length-1;
            for(int k=0;k<count;k++)
            {
                Tri(center+Vector3.Up*profile[0].Y,P(0,k),P(0,k+1),Vector3.Down,profile[0].Paint);
                Tri(center+Vector3.Up*profile[row].Y,P(row,k),P(row,k+1),Vector3.Up,profile[row].Paint);
            }
        }
        internal ArrayMesh Bake()=>tool.Commit();
        public void Dispose()=>tool.Dispose();
    }
    readonly record struct Palette(Color Ivory,Color Chill,Color Dusk,Color Void,Color Light);
    internal static void Build(StaticBody3D owner,Material plaster,string ivory,string chill,string dusk,string dark,string light)
    {
        var colors=new Palette(new(ivory),new(chill),new(dusk),new(dark),new(light));
        using var stone=new Surface();using var glow=new Surface();
        Gate(stone,glow,colors);
        foreach(int s in new[]{-1,1})
        {
            Tower(stone,glow,colors,24*s,-111,8.3f,43,true);
            Tower(stone,glow,colors,56*s,-109,6.9f,32,false);
        }
        owner.AddChild(new MeshInstance3D{Name="NochesEntranceSculptedStone",Mesh=stone.Bake(),MaterialOverride=plaster});
        owner.AddChild(new MeshInstance3D{Name="NochesEntranceQuietSeams",Mesh=glow.Bake(),
            MaterialOverride=new StandardMaterial3D{
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,VertexColorUseAsAlbedo=true,
                EmissionEnabled=true,Emission=colors.Light,EmissionEnergyMultiplier=.26f,
                CullMode=BaseMaterial3D.CullModeEnum.Back},
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }

    static void Gate(Surface stone,Surface glow,Palette p)
    {
        // Roof cap retains its old top at 22.05; the barrel
        // terminates slightly inside that cap, not on a coplanar face.
        const float z=-112,h=22,span=10,top=21.43f;
        float Arch(float x)=>h-3.20f-6.5f*(1-Mathf.Sqrt(Mathf.Max(0,1-(x/span)*(x/span))));
        const int steps=32;
        Vector3 Pt(float x,float y,float dz)=>new(x,y,z+dz);
        // One continuous deep vaulted aperture, replacing the old 16 step
        // boxes. Same decorative curve and roof/jamb collision envelope.
        for(int i=0;i<steps;i++)
        {
            float a=Mathf.Lerp(-span,span,i/(float)steps),b=Mathf.Lerp(-span,span,(i+1)/(float)steps);
            for(int face=-1;face<=1;face+=2)
            {
                var n=Vector3.Back*face;float d=2.5f*face;
                stone.Quad(Pt(a,Arch(a),d),Pt(b,Arch(b),d),Pt(b,top,d),Pt(a,top,d),n,p.Ivory);
                // Nested carved archivolts. All rise away from the existing
                // aperture and remain within the old deep trim depth.
                void Band(float low,float high,float depth,Color tone)
                {
                    float at=face*depth;
                    stone.Quad(Pt(a,Arch(a)+low,at),Pt(b,Arch(b)+low,at),
                        Pt(b,Arch(b)+high,at),Pt(a,Arch(a)+high,at),n,tone);
                }
                Band(0,.31f,2.68f,p.Chill);
                Band(.31f,1.16f,2.75f,p.Void);
                Band(1.16f,1.42f,2.84f,p.Ivory);
                Band(1.42f,1.67f,2.78f,p.Dusk);
                Band(1.67f,1.99f,2.88f,p.Ivory);
                // Actual stone depth between adjacent bands, not coplanar
                // overlapping black and white sheets.
                stone.Quad(Pt(a,Arch(a)+.31f,face*2.68f),Pt(b,Arch(b)+.31f,face*2.68f),
                    Pt(b,Arch(b)+.31f,face*2.75f),Pt(a,Arch(a)+.31f,face*2.75f),Vector3.Down,p.Dusk);
                stone.Quad(Pt(a,Arch(a)+1.16f,face*2.75f),Pt(b,Arch(b)+1.16f,face*2.75f),
                    Pt(b,Arch(b)+1.16f,face*2.84f),Pt(a,Arch(a)+1.16f,face*2.84f),Vector3.Down,p.Chill);
                // A narrow reishi seam inside the dark ring, not dozens
                // of bright staircase strips. Shadowless separate batch.
                if(i%8!=7)
                    glow.Quad(Pt(a,Arch(a)+.60f,face*2.77f),Pt(b,Arch(b)+.60f,face*2.77f),
                        Pt(b,Arch(b)+.68f,face*2.77f),Pt(a,Arch(a)+.68f,face*2.77f),n,p.Light);
            }
            var slope=Pt(b,Arch(b),0)-Pt(a,Arch(a),0);
            var underside=new Vector3(slope.Y,-slope.X,0);
            stone.Quad(Pt(a,Arch(a),-2.5f),Pt(b,Arch(b),-2.5f),
                Pt(b,Arch(b),2.5f),Pt(a,Arch(a),2.5f),underside,p.Chill.Darkened(.15f));
            stone.Quad(Pt(a,top,-2.5f),Pt(b,top,-2.5f),Pt(b,top,2.5f),Pt(a,top,2.5f),Vector3.Up,p.Ivory);
        }
        foreach(int side in new[]{-1,1})
        {
            stone.Quad(Pt(side*span,Arch(side*span),-2.5f),Pt(side*span,Arch(side*span),2.5f),
                Pt(side*span,top,2.5f),Pt(side*span,top,-2.5f),Vector3.Right*side,p.Ivory);
            // Keep the same main jamb boxes at their previous collision
            // locations, then articulate recessed outward-facing fins.
            stone.Box(new(side*10.96f,7.4f,z),new(1.8f,14.8f,7.3f),p.Dusk);
            stone.Box(new(side*11.69f,7.4f,z),new(1.63f,14.8f,7.55f),p.Ivory);
            stone.Box(new(side*11.60f,.78f,z),new(1.77f,1.56f,7.60f),p.Chill);
            stone.Box(new(side*11.58f,13.65f,z),new(1.77f,.62f,7.61f),p.Ivory);
            foreach(int face in new[]{-1,1})
            {
                var n=Vector3.Back*face;float d=face*3.79f;
                float x=side*10.46f;
                glow.Quad(Pt(x-.075f,.40f,d),Pt(x+.075f,.40f,d),
                    Pt(x+.075f,14.50f,d),Pt(x-.075f,14.50f,d),n,p.Light);
            }
        }
        stone.Box(new(0,h-.92f,z),new(20,1.15f,5.11f),p.Dusk);
        stone.Box(new(0,h-.27f,z),new(20,.64f,5.85f),p.Ivory);
        // Original game-authored ivory mask emblem inside the former diamond
        // medallion footprint; not a claimed canonical Las Noches emblem.
        foreach(int face in new[]{-1,1})
        {
            var n=Vector3.Back*face;
            var c=new Vector3(0,h-2.53f,z+face*2.97f);
            Vector3 Q(float x,float y,float depth=0)=>c+new Vector3(x,y,face*depth);
            stone.Quad(Q(0,2.2f),Q(2.2f,0),Q(0,-2.2f),Q(-2.2f,0),n,p.Void);
            stone.Quad(Q(0,1.98f,.035f),Q(1.98f,0,.035f),Q(0,-1.98f,.035f),Q(-1.98f,0,.035f),n,p.Dusk);
            foreach(int side in new[]{-1,1})
            {
                stone.Quad(Q(side*.10f,1.40f,.07f),Q(side*1.05f,.61f,.07f),
                    Q(side*.68f,-.75f,.07f),Q(side*.10f,-1.35f,.07f),n,p.Ivory);
                stone.Tri(Q(side*.27f,.47f,.09f),Q(side*.78f,.25f,.09f),
                    Q(side*.36f,.02f,.09f),n,p.Void);
                stone.Quad(Q(side*.19f,-.64f,.09f),Q(side*.39f,-.58f,.09f),
                    Q(side*.32f,-.90f,.09f),Q(side*.16f,-.97f,.09f),n,p.Chill);
            }
            glow.Quad(Q(-.055f,.76f,.10f),Q(.055f,.76f,.10f),Q(.055f,-.90f,.10f),Q(-.055f,-.90f,.10f),n,p.Light);
        }
    }

    static void Tower(Surface stone,Surface glow,Palette p,float x,float z,float radius,float h,bool primary)
    {
        const int sides=18;
        var center=new Vector3(x,0,z);float r=radius;
        // Exact old drum radius/height hierarchy, now continuous dimensional
        // rings and tapered engaged buttresses instead of repeated chunks.
        stone.Rings(center,[
            (0,r,p.Chill),(.18f,r*1.028f,p.Chill),(h*.04f+1.8f,r*1.028f,p.Ivory),
            (h*.04f+1.86f,r,p.Ivory),(h*.76f,r,p.Ivory),(h*.79f,r,p.Chill),
            (h*.79f,r*1.053f,p.Chill),(h*.79f+.63f,r*1.053f,p.Chill),
            (h*.81f,r,p.Dusk),(h*.81f,r*.91f,p.Void),(h*.895f,r*.91f,p.Void),
            (h*.895f,r*1.025f,p.Ivory),(h-.67f,r*1.025f,p.Dusk),
            (h-.67f,r*1.04f,p.Dusk),(h,r*1.04f,p.Ivory),
            (h,r*1.049f,p.Ivory),(h+.38f,r*1.049f,p.Ivory),
            (h+.38f,r*.80f,p.Void),(h+.59f,r*.80f,p.Void)],sides);

        Vector3 R(float a,float height,float rad)=>center+new Vector3(Mathf.Sin(a)*rad,height,Mathf.Cos(a)*rad);
        Vector3 N(float a)=>new(Mathf.Sin(a),0,Mathf.Cos(a));
        const int ribs=8;
        for(int k=0;k<ribs;k++)
        {
            float a=(k+.5f)*Mathf.Tau/ribs;
            float tip=(k%2==0?1.115f:1.045f)*h;
            // Real upward tapered white crown staves with charcoal inset.
            float[] y=[h*.61f,h*.79f,h*.955f,tip];
            float[] wide=[.055f,.070f,.053f,.001f];
            float[] radial=[1.012f,1.065f,1.055f,.74f];
            Vector3 P(int i,int side,bool inner)=>R(a+side*wide[i],y[i],r*(radial[i]-(inner?.075f:0)));
            for(int i=0;i<y.Length-1;i++)
            {
                stone.Quad(P(i,-1,false),P(i,1,false),P(i+1,1,false),P(i+1,-1,false),N(a),p.Ivory);
                stone.Quad(P(i,-1,true),P(i,-1,false),P(i+1,-1,false),P(i+1,-1,true),N(a-.25f),p.Chill);
                stone.Quad(P(i,1,false),P(i,1,true),P(i+1,1,true),P(i+1,1,false),N(a+.25f),p.Dusk);
                stone.Quad(P(i,1,true),P(i,-1,true),P(i+1,-1,true),P(i+1,1,true),-N(a),p.Void);
            }
            stone.Quad(P(0,-1,true),P(0,1,true),P(0,1,false),P(0,-1,false),Vector3.Down,p.Chill);
        }
        // Same eccentric tower needle motif and prior maximum height, now
        // faceted bone spires rather than rectangular floating antennae.
        float sign=Mathf.Sign(x);
        var offset=center+Vector3.Right*(r*.58f*sign);
        stone.Rings(offset,[(h-.06f,1.17f,p.Ivory),(h*1.07f,1.01f,p.Ivory),
            (h*1.19f,.55f,p.Chill),(h*1.225f,.085f,p.Ivory)],8);
        var small=center+Vector3.Right*(r*.31f*sign);
        stone.Rings(small,[(h-.04f,.61f,p.Chill),(h*1.055f,.43f,p.Ivory),(h*1.125f,.08f,p.Ivory)],6);
        // Long, pointed lancet shadow on the approach-facing side. The old
        // straight window blank is replaced by a true radial surface with
        // a bevel rim and much narrower quiet inner seam.
        const int rows=18,across=6;
        void Lancet(Surface part,float centerAngle,float rad,float width,Color tone)
        {
            Vector3 P(int i,int k)
            {
                float t=i/(float)rows;
                float bell=Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*Mathf.Pi)),.62f);
                float angle=centerAngle+width*(2*k/(float)across-1)*bell;
                return R(angle,h*(.36f+.43f*t),r*rad);
            }
            for(int i=0;i<rows;i++)
            for(int j=0;j<across;j++)
            {
                float angle=centerAngle+width*(2*(j+.5f)/across-1);
                part.Quad(P(i,j),P(i,j+1),P(i+1,j+1),P(i+1,j),N(angle),tone);
            }
        }
        Lancet(stone,0,1.006f,primary?.292f:.263f,p.Chill);
        Lancet(stone,0,1.014f,primary?.239f:.222f,p.Void);
        // Thin authored bright metal, not a separate spell or light.
        Lancet(glow,0,1.019f,primary?.013f:.010f,p.Light);
    }
}
