using Godot;
using System;

namespace Adventure;

/// <summary>
/// Original stage silhouettes drawn as layered, faceted carapaces. All coordinates
/// are local to the pre-existing chest or head pivot; no gameplay, physics, rig or
/// save information depends on this drawing. The base mask and its eyes are retained.
/// </summary>
internal static partial class HollowInkCarapace
{
    sealed class Sculpt : IDisposable
    {
        readonly SurfaceTool mesh = new();
        int faces;
        public Sculpt() => mesh.Begin(Mesh.PrimitiveType.Triangles);

        void Tri(Vector3 a,Vector3 b,Vector3 c,Color pigment)
        {
            var n=(c-a).Cross(b-a).Normalized();
            if(n.LengthSquared()<.001f)return;
            mesh.SetColor(pigment);
            mesh.SetNormal(n);
            mesh.AddVertex(a);mesh.AddVertex(b);mesh.AddVertex(c);
            faces++;
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color p)
        {
            Tri(a,b,c,p);Tri(a,c,d,p);
        }

        // A raised polygon is broad enough to read from the combat camera, with
        // bevel planes and a closed rim rather than a smooth generic sphere.
        public void Plate(Vector3[] edge,Vector3 apex,Color pigment,Color rim,float depth=.025f)
        {
            Vector3 average=Vector3.Zero;
            foreach(var q in edge)average+=q;
            average/=edge.Length;
            var back=average+(average-apex).Normalized()*depth;
            for(int i=0;i<edge.Length;i++)
            {
                int k=(i+1)%edge.Length;
                var a=edge[i];var b=edge[k];
                var ai=a.Lerp(apex,.18f);var bi=b.Lerp(apex,.18f);
                Quad(a,b,bi,ai,rim);
                Tri(ai,bi,apex,i%3==0?pigment.Lightened(.075f):i%3==2?pigment.Darkened(.055f):pigment);
                Tri(a,back,b,rim.Darkened(.12f));
            }
        }

        // Bent tapered ivory/tusk/tendon segments. Six facets make a stronger
        // silhouette than primitive cones and allow true swept-back bone ridges.
        public void Barb(Vector3[] path,float[] radii,Color pigment,Color ridge,float flatten=1f)
        {
            const int slices=6;
            if(path.Length<2||path.Length!=radii.Length)return;
            var rings=new Vector3[path.Length,slices];
            for(int i=0;i<path.Length;i++)
            {
                var axis=(path[Math.Min(path.Length-1,i+1)]-path[Math.Max(0,i-1)]).Normalized();
                if(axis.LengthSquared()<.001f)axis=Vector3.Up;
                var across=axis.Cross(Vector3.Forward).Normalized();
                if(across.LengthSquared()<.001f)across=axis.Cross(Vector3.Right).Normalized();
                var across2=axis.Cross(across).Normalized()*flatten;
                for(int j=0;j<slices;j++)
                {
                    float angle=Mathf.Tau*j/slices;
                    rings[i,j]=path[i]+radii[i]*(across*Mathf.Cos(angle)+across2*Mathf.Sin(angle));
                }
            }
            for(int i=0;i<path.Length-1;i++)
                for(int j=0;j<slices;j++)
                {
                    int k=(j+1)%slices;
                    var tint=j==0?ridge:j%2==0?pigment.Lightened(.045f):pigment.Darkened(.05f);
                    Quad(rings[i,j],rings[i,k],rings[i+1,k],rings[i+1,j],tint);
                }
            for(int j=0;j<slices;j++)
                Tri(path[0],rings[0,(j+1)%slices],rings[0,j],ridge);
        }

        // Draped torn sheets are backed by separate visible fold planes, giving the
        // Gillian a sable taper while leaving legs free to run, leap and fight.
        public void Mantle(Vector3[] upper,Vector3[] waist,Vector3[] hem,Color pigment)
        {
            for(int i=0;i<upper.Length-1;i++)
            {
                Color face=i%2==0?pigment:pigment.Darkened(.24f);
                Quad(upper[i],upper[i+1],waist[i+1],waist[i],face.Lightened(.055f));
                Quad(waist[i],waist[i+1],hem[i+1],hem[i],face);
            }
        }

        public void Finish(Node3D node,string name)
        {
            if(faces==0)return;
            var material=new StandardMaterial3D
            {
                VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,
                Roughness=.85f,CullMode=BaseMaterial3D.CullModeEnum.Disabled
            };
            node.AddChild(new MeshInstance3D{Name=name,Mesh=mesh.Commit(),MaterialOverride=material});
        }
        public void Dispose()=>mesh.Dispose();
    }

    static Vector3 Mir(int side,float x,float y,float z)=>new(side*x,y,z);

    public static void Fit(Node3D torso,Node3D mask,int stage,Color bone,Color spirit,int mutationCount,bool talons,Actor? actor=null)
    {
        using var chest=new Sculpt();using var face=new Sculpt();
        Color shade=new("17141f"), darkBone=bone.Darkened(.41f), ivory=bone.Lerp(new Color("e9e3d6"),.32f);
        // Keep ordinary mask sockets readable. Every stage contour is designed
        // around (rather than over) the original narrow luminous eye openings.
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 M(float x,float y,float z)=>Mir(side,x,y,z);
            switch(stage)
            {
                case 0: // Small: narrow cheek crescents, minimal agile carapace.
                    face.Plate([M(.137f,.053f,-.315f),M(.204f,.083f,-.268f),M(.177f,-.096f,-.341f),M(.097f,-.163f,-.357f)],
                        M(.157f,-.054f,-.383f),bone,darkBone);
                    chest.Plate([M(.13f,.40f,-.166f),M(.235f,.35f,-.13f),M(.10f,.17f,-.16f)],
                        M(.148f,.31f,-.213f),bone,darkBone);
                    break;
                case 1: // Medium: distinct hooked jawline and short sharp raised collar.
                    face.Barb([M(.165f,-.075f,-.303f),M(.221f,-.133f,-.337f),M(.148f,-.245f,-.405f)],
                        [.075f,.054f,0],bone,ivory,.67f);
                    chest.Plate([M(.17f,.57f,-.14f),M(.37f,.49f,-.06f),M(.27f,.28f,-.18f),M(.13f,.37f,-.197f)],
                        M(.265f,.47f,-.238f),bone,darkBone);
                    chest.Barb([M(.29f,.49f,.08f),M(.39f,.67f,.15f),M(.43f,.79f,.20f)],
                        [.086f,.047f,0],bone,ivory);
                    break;
                case 2: // Large: heavier fused shoulder carapace and paired chin fangs.
                    chest.Plate([M(.10f,.53f,-.18f),M(.32f,.69f,-.01f),M(.48f,.53f,.08f),M(.40f,.30f,-.055f),M(.22f,.26f,-.19f)],
                        M(.30f,.48f,-.253f),bone,darkBone);
                    chest.Plate([M(.19f,.28f,-.17f),M(.31f,.37f,-.19f),M(.29f,.16f,-.15f),M(.10f,.02f,-.19f)],
                        M(.23f,.21f,-.228f),bone,darkBone);
                    chest.Barb([M(.34f,.57f,.065f),M(.52f,.66f,.10f),M(.65f,.82f,.25f)],
                        [.13f,.078f,0],bone,ivory,.86f);
                    face.Barb([M(.16f,-.10f,-.31f),M(.21f,-.22f,-.37f),M(.12f,-.37f,-.51f)],
                        [.105f,.064f,0],ivory,darkBone,.75f);
                    face.Barb([M(.105f,-.17f,-.365f),M(.072f,-.29f,-.435f)],
                        [.041f,0],bone,ivory);
                    break;
                case 3: // Menos Grande: long mask, black collar and jagged funeral mantle.
                    chest.Plate([M(.035f,.68f,-.16f),M(.34f,.78f,-.055f),M(.49f,.55f,.052f),M(.26f,.33f,-.14f),M(.04f,.41f,-.19f)],
                        M(.22f,.61f,-.23f),shade,shade.Lightened(.12f));
                    chest.Mantle([M(.04f,.59f,.18f),M(.22f,.62f,.21f),M(.40f,.54f,.12f),M(.43f,.49f,-.045f)],
                        [M(.06f,.08f,.28f),M(.25f,.05f,.29f),M(.37f,.0f,.19f),M(.42f,-.04f,-.01f)],
                        [M(.06f,-.61f,.39f),M(.24f,-.50f,.36f),M(.40f,-.67f,.25f),M(.43f,-.45f,.04f)],shade);
                    face.Plate([M(.035f,.027f,-.339f),M(.18f,.064f,-.327f),M(.17f,-.12f,-.405f),M(.08f,-.31f,-.455f),M(.023f,-.43f,-.48f)],
                        M(.05f,-.145f,-.50f),ivory,darkBone);
                    face.Barb([M(.137f,-.13f,-.439f),M(.108f,-.22f,-.48f),M(.073f,-.33f,-.50f)],
                        [.012f,.011f,0],spirit.Darkened(.12f),spirit,.45f);
                    break;
                case 4: // Adjuchas: broad prowling angular plates, recurved predator crest.
                    chest.Plate([M(.11f,.55f,-.19f),M(.42f,.72f,.01f),M(.56f,.52f,.15f),M(.44f,.32f,-.09f),M(.17f,.27f,-.22f)],
                        M(.38f,.55f,-.25f),bone,darkBone);
                    chest.Plate([M(.10f,.30f,-.19f),M(.38f,.40f,-.16f),M(.34f,.15f,-.21f),M(.10f,.10f,-.20f)],
                        M(.245f,.24f,-.255f),bone,darkBone);
                    chest.Barb([M(.33f,.59f,.13f),M(.52f,.72f,.30f),M(.61f,.81f,.54f),M(.60f,.77f,.71f)],
                        [.146f,.104f,.058f,0],bone,ivory,.78f);
                    chest.Barb([M(.27f,.37f,.18f),M(.44f,.40f,.44f),M(.52f,.44f,.63f)],
                        [.092f,.052f,0],bone,darkBone,.82f);
                    face.Plate([M(.135f,.09f,-.29f),M(.245f,.13f,-.21f),M(.254f,-.05f,-.30f),M(.151f,-.15f,-.40f)],
                        M(.228f,.02f,-.365f),ivory,darkBone);
                    face.Barb([M(.18f,.16f,-.10f),M(.30f,.28f,.06f),M(.30f,.34f,.31f)],
                        [.095f,.055f,0],bone,ivory,.65f);
                    break;
                case 5: // Vasto Lorde: compact crown, lean ribs and an exposed sable core.
                    for(int rib=0;rib<3;rib++)
                    {
                        float y=.48f-rib*.12f,x=.31f-rib*.042f;
                        chest.Plate([M(.05f,y-.04f,-.20f),M(x,y+.05f,-.11f),M(x+.015f,y-.04f,-.06f),M(.07f,y-.105f,-.22f)],
                            M(.16f,y-.025f,-.245f),ivory,darkBone,.014f);
                    }
                    chest.Plate([M(.175f,.56f,-.095f),M(.34f,.60f,.01f),M(.38f,.49f,.06f),M(.22f,.42f,-.14f)],
                        M(.29f,.53f,-.143f),ivory,darkBone);
                    chest.Barb([M(.28f,.54f,.10f),M(.39f,.70f,.21f),M(.41f,.85f,.31f)],
                        [.084f,.038f,0],bone,ivory,.72f);
                    face.Barb([M(.137f,.175f,-.12f),M(.205f,.38f,-.075f),M(.178f,.53f,.04f),M(.107f,.615f,.12f)],
                        [.101f,.065f,.032f,0],ivory,bone,.80f);
                    face.Plate([M(.12f,.075f,-.315f),M(.21f,.115f,-.24f),M(.178f,-.075f,-.34f),M(.088f,-.17f,-.39f)],
                        M(.17f,-.015f,-.395f),ivory,darkBone,.02f);
                    break;
            }
            if(stage>=3&&mutationCount>0)
            {
                // Small, pigment-tinted barbs make later mutations visually
                // distinguishable without affecting their equipped identity.
                for(int i=0;i<Math.Min(mutationCount,3);i++)
                {
                    float y=.28f+i*.10f,x=stage==5?.18f:.25f;
                    var root=M(x,y,.18f);
                    var elbow=M(x+.055f,y+.055f,.25f);
                    var tip=M(x+.09f,y+.09f,.32f+(talons?.06f:0));
                    chest.Barb([root,elbow,tip],[.037f,.024f,0],spirit.Darkened(.14f),spirit.Lightened(.19f));
                }
            }
        }
        if(stage==3)
        {
            face.Plate([new(-.062f,-.055f,-.37f),new(.062f,-.055f,-.37f),new(.041f,-.27f,-.46f),new(0,-.46f,-.51f),new(-.041f,-.27f,-.46f)],
                new(0,-.18f,-.56f),ivory,darkBone);
        }
        chest.Finish(torso,"HollowStageCarapace");
        face.Finish(mask,"HollowStageMask");
        if(stage==3 && (!MenosV4Enabled || actor==null || !TryFitMenosV4(torso,mask,actor)))
            FitMenosSignature(torso,mask,bone);
    }
}
