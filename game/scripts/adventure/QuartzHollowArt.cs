using Godot;

namespace Adventure;

// Original Quartz Hollow mineral sculpture for the first Rain Song
// quest. Geometry only: old authored ring/tree centerlines and colliders
// remain the literal WorldArt source and all other Hueco crystals unchanged.
internal static class QuartzHollowArt
{
    internal static bool Enabled=!OS.GetCmdlineUserArgs().Contains("classic-quartz-hollow");
    static ArrayMesh? crystalMesh,throatMesh;
    static StandardMaterial3D? legacy,glint;

    internal sealed class Builder:IDisposable
    {
        readonly SurfaceTool body=new(),throats=new();
        readonly bool build=crystalMesh==null||throatMesh==null;
        internal Builder(){body.Begin(Mesh.PrimitiveType.Triangles);throats.Begin(Mesh.PrimitiveType.Triangles);}
        static void Tri(SurfaceTool tool,Vector3 a,Vector3 b,Vector3 c,Vector3 outward,Color color,Vector2 tag)
        {
            var cross=(b-a).Cross(c-a);
            if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(outward)>0){(b,c)=(c,b);cross=-cross;}
            tool.SetNormal(-cross.Normalized());tool.SetColor(color.SrgbToLinear());tool.SetUV2(tag);
            tool.AddVertex(a);tool.AddVertex(b);tool.AddVertex(c);
        }
        static void Quad(SurfaceTool tool,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 outward,Color color,Vector2 tag)
        {
            Tri(tool,a,b,c,outward,color,tag);Tri(tool,a,c,d,outward,color,tag);
        }

        // The actual three authored tall spikes have small distinct open
        // mouths with interior depth. Ratios refer to full original base
        // width (not a larger terrain or player-enterable tunnel).
        internal static float MouthRadius(int index)=>index switch
        {
            8=>.135f,14=>.165f,16=>.118f,_=>0
        };

        internal void Form(Vector3 root,Vector3 tip,float width,string pigment,Vector2 tag,bool hollow)
        {
            if(!build)return;
            var axis=(tip-root).Normalized();
            // Old branch axis and radial basis; only the primitive shape
            // is replaced by six-sided, dimensional continuous quartz.
            var basis=-axis;
            var x=basis.Cross(Mathf.Abs(basis.Z)>.99f?Vector3.Right:Vector3.Back).Normalized();
            var z=x.Cross(basis).Normalized();
            Vector3 Center(float t)=>root.Lerp(tip,t);
            Vector3 Radial(int k)=>x*Mathf.Cos(k*Mathf.Tau/6)+z*Mathf.Sin(k*Mathf.Tau/6);
            Vector3 P(float t,float radius,int k)=>Center(t)+Radial(k)*(width*radius);
            var tint=new Color(pigment);
            Color Facet(int k,int row)
            {
                // Broad ink/ivory facets separated in actual geometry, not
                // a noisy sampler or extra alpha/translucency draw.
                float shade=k switch {0=>.15f,1=>-.12f,2=>-.27f,3=>-.06f,4=>.18f,_=>.055f};
                shade+=row==0?-.08f:row==2?.035f:0;
                return shade>=0?tint.Lightened(shade):tint.Darkened(-shade);
            }
            // Original base radius .5 of authored full width. The
            // shoulders persist farther up than a cone, ending in a true
            // tapered faceted terminal, contained along the original axis.
            (float t,float r)[] rings=hollow
                ?[(0,.5f),(.17f,.455f),(.66f,.365f),(.89f,.275f),(1,.235f)]
                :[(0,.5f),(.18f,.43f),(.65f,.27f),(.90f,.11f)];
            for(int row=0;row<rings.Length-1;row++)
            for(int k=0;k<6;k++)
            {
                int j=(k+1)%6;
                var a=P(rings[row].t,rings[row].r,k);var b=P(rings[row].t,rings[row].r,j);
                var c=P(rings[row+1].t,rings[row+1].r,j);var d=P(rings[row+1].t,rings[row+1].r,k);
                var n=Radial(k)+Radial(j);
                Quad(body,a,b,c,d,n,Facet(k,row),tag);
            }
            for(int k=0;k<6;k++)
            {
                int j=(k+1)%6;
                Tri(body,root,P(0,.5f,k),P(0,.5f,j),-axis,tint.Darkened(.22f),tag);
            }
            if(!hollow)
            {
                for(int k=0;k<6;k++)
                {
                    int j=(k+1)%6;
                    Tri(body,P(.90f,.11f,k),P(.90f,.11f,j),tip,
                        Radial(k)+Radial(j)+axis*.3f,Facet(k,3),tag);
                }
                return;
            }

            float mouth=MouthRadius((int)tag.Y);
            var inside=WorldArt.HuecoBoneArt?new Color("35323e"):new Color("32475b");
            for(int k=0;k<6;k++)
            {
                int j=(k+1)%6;
                // Real edge/rim aperture. No central polygon caps the
                // mouth: it leads to a short, closed recessed throat.
                Quad(body,P(1,.235f,k),P(1,.235f,j),P(1,mouth,j),P(1,mouth,k),axis,tint.Lightened(.39f),tag);
                Quad(body,P(1,mouth,k),P(1,mouth,j),P(.67f,mouth*.66f,j),P(.67f,mouth*.66f,k),
                    -(Radial(k)+Radial(j)),inside.Lightened(k%2==0?.07f:0),tag);
                Tri(body,Center(.67f),P(.67f,mouth*.66f,k),P(.67f,mouth*.66f,j),axis,inside.Darkened(.19f),tag);
                // Only this quiet mineral inlay uses an unshaded surface.
                // It is below the opening, not a glowing solid cap.
                Tri(throats,Center(.695f),P(.695f,mouth*.46f,k),P(.695f,mouth*.46f,j),
                    axis,Colors.White,tag);
            }
        }

        internal void Mount(StaticBody3D owner,Material? bone,string paleLight)
        {
            if(build){crystalMesh=body.Commit();throatMesh=throats.Commit();}
            legacy??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=false,Roughness=.89f};
            glint??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=false,
                AlbedoColor=new Color(paleLight).Darkened(.42f),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded};
            owner.AddChild(new MeshInstance3D{Name="QuartzHollowFacets",Mesh=crystalMesh,
                MaterialOverride=bone??legacy});
            owner.AddChild(new MeshInstance3D{Name="QuartzHollowMineralThroats",Mesh=throatMesh,
                MaterialOverride=glint,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
        public void Dispose(){body.Dispose();throats.Dispose();}
    }
}
