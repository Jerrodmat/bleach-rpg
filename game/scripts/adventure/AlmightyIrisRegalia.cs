using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Captured only for the existing Quincy portrait. Reuses exactly its
    // sculpt projection and all seven facial pose keys, not an eye decal
    // approximated in actor-root space or a replacement face/skin.
    Func<Vector2,float,Vector3>? almightyEyeProject;

    internal MeshInstance3D? CreateAlmightyIris(bool peak)
    {
        if(race!=2||expression==null||almightyEyeProject is not {} project)return null;
        var drawing=new FacialDrawing(female,race,project,mangaEyes:mangaEyes);
        var rim=new Color("26131e");
        var ruby=new Color("9f293e");
        var bright=new Color("e27878");
        var pupil=new Color("0a0a14");
        var glint=new Color("ffcdc7");
        float radius=(female?.0205f:.0162f)*1.02f;
        float width=radius*(female?.96f:1.03f);
        for(int side=-1;side<=1;side+=2)
        {
            float x=female?.068f:.069f;
            Vector2 ProjectedPoint(float u,float v)=>new(side*(x+u*width),-.005f+v*radius);
            void Disk(float u,float v,float ru,float rv,float lift,Color pigment)
            {
                // Exactly the same iris stroke category clips behind the
                // animated upper lid and follows gaze, blink and expression.
                void Vertex(Vector2 p)=>drawing.Add(p,lift,pigment,StrokePart.Iris);
                Vector2 P(int i,float r)
                {
                    float a=i*Mathf.Tau/16;
                    return ProjectedPoint(u+ru*r*Mathf.Cos(a),v+rv*r*Mathf.Sin(a));
                }
                var center=ProjectedPoint(u,v);
                for(int i=0;i<16;i++)
                {
                    int j=(i+1)%16;
                    Vertex(center);Vertex(P(i,.52f));Vertex(P(j,.52f));
                    Vertex(P(i,.52f));Vertex(P(i,1));Vertex(P(j,1));
                    Vertex(P(i,.52f));Vertex(P(j,1));Vertex(P(j,.52f));
                }
            }
            void Pupil(float u,float v,float ru,float rv)
            {
                Disk(u,v,ru,rv,.0068f,pupil);
                Disk(u-ru*.29f,v+rv*.31f,ru*.21f,rv*.17f,.0069f,glint);
            }
            // The original iris is under this opaque overlay only while the
            // advanced game stage is active. Keep the real lashes in front.
            Disk(0,0,1,1,.0063f,rim);
            Disk(0,-.015f,.85f,.88f,.0065f,ruby);
            Disk(0,-.49f,.57f,.27f,.0066f,bright);
            if(peak)
            {
                // Original gameplay-stage interpretation of the canon
                // multipupil eye; not a claim of a canonical Vollständig.
                Pupil(0,.28f,.21f,.255f);
                Pupil(-.39f,-.23f,.205f,.28f);
                Pupil(.39f,-.23f,.205f,.28f);
            }
            else
            {
                Pupil(-.34f,.015f,.235f,.48f);
                Pupil(.34f,.015f,.235f,.48f);
            }
        }
        var ink=Ink(Colors.White);
        ink.VertexColorUseAsAlbedo=true;
        ink.VertexColorIsSrgb=true;
        var overlay=Part(head,ink,drawing.Bake(),default);
        overlay.Name="Canon_Almighty_MultipupilIris";
        overlay.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        overlay.Visible=false;
        // Resculpt/rejoin may begin mid-expression. Seed all keys before
        // the next Actor.Pose so no one-frame open/blink mismatch occurs.
        for(int i=0;i<7;i++)
            overlay.SetBlendShapeValue(i,expression.GetBlendShapeValue(i));
        return overlay;
    }
}

internal sealed partial class ReleaseRegalia
{
    internal MeshInstance3D? AlmightyEyes{get;private set;}

    void ShowAlmightyEyes(bool peak)
    {
        AlmightyEyes=actor.CreateAlmightyIris(peak);
    }

    void MoveAlmightyEyes(float size)
    {
        if(GodotObject.IsInstanceValid(AlmightyEyes))
            AlmightyEyes!.Visible=size>=.55f;
    }

    void ClearAlmightyEyes()
    {
        if(AlmightyEyes is {} part&&GodotObject.IsInstanceValid(part))
        {
            part.QueueFree();
            part.GetParent()?.RemoveChild(part);
        }
        AlmightyEyes=null;
    }
}
