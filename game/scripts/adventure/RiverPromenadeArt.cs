using Godot;
namespace Adventure;

// Original art for the existing Karakura flood banks and low underbridge
// route. No new floor, collision, light, water, story, movement or save state.
// Their physical 8 m slope remains solely owned by WorldArt.RiverBanks.
internal static class RiverPromenadeArt
{
    internal static bool Enabled=OS.GetCmdlineUserArgs().Contains("river-promenade");
    static ArrayMesh? stone,reeds;
    static StandardMaterial3D? stonePaint,reedPaint;
    static readonly Color[] Wall=new[]{"6c7874","78827a","80897e","68716d","8a8f7e","767b72"}
        .Select(x=>new Color(x)).ToArray();
    static readonly Color[] Lane=new[]{"acb29d","b8b7a1","b4baa8","9da99d","bfc1ae"}
        .Select(x=>new Color(x)).ToArray();
    static readonly Color[] Walk=new[]{"c2bca6","b5b09b","c9c2ac","aaa794"}
        .Select(x=>new Color(x)).ToArray();
    static readonly Color[] Reed=new[]{"82935e","60764d","526447"}.Select(x=>new Color(x)).ToArray();
    internal static float BankHeight(float radial)=>-3.4f+(radial-18)*.425f;
    static Vector3 P(int sign,float radial,float z,float lift=0)=>new(sign*radial,BankHeight(radial)+lift,z);

    sealed class MeshDraft:IDisposable
    {
        readonly SurfaceTool mesh=new();
        internal MeshDraft()=>mesh.Begin(Mesh.PrimitiveType.Triangles);
        internal void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 outward,Color tint)
        {
            var cross=(b-a).Cross(c-a);
            if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(outward)>0){(b,c)=(c,b);cross=-cross;}
            mesh.SetColor(tint);mesh.SetNormal(-cross.Normalized());mesh.AddVertex(a);mesh.AddVertex(b);mesh.AddVertex(c);
        }
        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 outward,Color tint)
        {Tri(a,b,c,outward,tint);Tri(a,c,d,outward,tint);}
        internal ArrayMesh Bake()=>mesh.Commit();
        public void Dispose()=>mesh.Dispose();
    }

    static void Bank(MeshDraft m,MeshDraft vegetation,int sign)
    {
        var normal=new Vector3(-sign*.425f,1,0).Normalized();
        void Tile(float a,float b,float z0,float z1,float lift,Color c)=>
            m.Quad(P(sign,a,z0,lift),P(sign,b,z0,lift),P(sign,b,z1,lift),P(sign,a,z1,lift),normal,c);
        void FlatTile(float a,float b,float z0,float z1,float y,Color c)=>
            m.Quad(new(sign*a,y,z0),new(sign*b,y,z0),new(sign*b,y,z1),new(sign*a,y,z1),Vector3.Up,c);
        // The mineral skin replaces only the old visible flat slope and its
        // eight long stripe instances. Lower pavement is a surface cue for
        // the existing actual underbridge ground, never another collision.
        Tile(18,26,-64,64,-.005f,new("58615a"));
        (float Low,float High,int Kind)[] zones=[(18,18.85f,0),(18.85f,20,1),(20,21,2),
            (21,23,3),(23,25.55f,4),(25.55f,26,5)];
        for(int idx=0;idx<zones.Length;idx++)
        {
            var (lo,hi,kind)=zones[idx];
            int nx=Mathf.CeilToInt((hi-lo)/(kind==1 ? .55f:.85f));
            int nz=Mathf.CeilToInt(128/(kind==1?1.38f:2.1f));
            for(int ix=0;ix<nx;ix++)
            for(int iz=0;iz<nz;iz++)
            {
                float a=Mathf.Lerp(lo,hi,ix/(float)nx),b=Mathf.Lerp(lo,hi,(ix+1f)/nx);
                float z0=-64+128*iz/(float)nz,z1=-64+128*(iz+1f)/nz;
                var hues=kind==1?Lane:Wall;
                var tint=hues[(ix*17+iz*31+idx*13+(sign<0?0:2))%hues.Length];
                float da=kind==1 ? .025f:.045f,dz=kind==1 ? .025f:.042f;
                // Millimetre-scale relief above actual ground; the separated
                // bevel/joint color is stable, no new step or false ledge.
                Tile(a+da,b-da,z0+dz,z1-dz,kind==1 ? .020f:.013f,tint);
            }
        }
        foreach(float u in new[]{18.88f,19.95f,25.9f})
            Tile(u-.035f,u+.035f,-64,64,.027f,new("b7b59a"));
        // Two broad diagonal approaches from the existing upper sidewalk.
        // Underbridge headroom remains physical; no tall obstacle placed on
        // the lower path. Stone ribbons guide the *old* smooth bank slope.
        foreach(int g in new[]{-1,1})
        {
            for(int k=0;k<20;k++)
            {
                float ua=Mathf.Lerp(19.33f,26,k/20f),ub=Mathf.Lerp(19.33f,26,(k+1f)/20);
                float za=g*(14+11*k/20f),zb=g*(14+11*(k+1f)/20);
                m.Quad(P(sign,ua,za-.83f,.038f),P(sign,ub,zb-.83f,.038f),
                    P(sign,ub,zb+.83f,.038f),P(sign,ua,za+.83f,.038f),normal,
                    new Color(k%3==0?"abac98":"c2bda4"));
            }
            FlatTile(26,28,g*25-.83f,g*25+.83f,.036f,new("b3b09a"));
        }
        // Replace the old nonphysical upper sidewalk box with a same-width
        // flagstone strip on y.026, preserving its original curb/bench/tree.
        FlatTile(28,32,-64,64,.011f,new("aaa794"));
        for(int i=0;i<64;i++)for(int n=0;n<4;n++)
            FlatTile(28+n+.035f,28+n+.965f,-64+2*i+.045f,-62+2*i-.045f,.026f,Walk[(i+n*3)%4]);
        // Fine river-edge reeds strictly inland of the actual safe low route
        // (radial<18.81). No terrain, obstacle, or collision claim.
        for(int i=0;i<40;i++)
        {
            float z=-62+i*3.2f;if(Mathf.Abs(z)<10)continue;
            float u=18.20f+(i*17%7)*.07f;
            for(int k=0;k<6;k++)
            {
                float a=k*2.4f+i*.44f,h=.38f+.07f*((i+k*3)%5);
                float x=sign*u+.09f*Mathf.Cos(a),zz=z+.16f*Mathf.Sin(a),y=BankHeight(Mathf.Abs(x));
                float dx=.08f*Mathf.Cos(a),dz=.15f*Mathf.Sin(a);
                vegetation.Tri(new(x-.023f,y,zz),new(x+.023f,y,zz),new(x+dx,y+h,zz+dz),
                    new(Mathf.Cos(a),.2f,Mathf.Sin(a)),Reed[k%3]);
            }
        }
    }
    internal static void Mount(StaticBody3D owner,Vector3 center)
    {
        if(stone==null||reeds==null)
        {
            using var m=new MeshDraft();using var v=new MeshDraft();
            foreach(int s in new[]{-1,1})Bank(m,v,s);
            stone=m.Bake();reeds=v.Bake();
        }
        stonePaint??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,Roughness=.96f,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled};
        reedPaint??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,Roughness=.95f,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled};
        owner.AddChild(new MeshInstance3D{Name="RiverPromenadeStone",Mesh=stone,MaterialOverride=stonePaint,Position=center});
        owner.AddChild(new MeshInstance3D{Name="RiverPromenadeReeds",Mesh=reeds,MaterialOverride=reedPaint,Position=center,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }
}
