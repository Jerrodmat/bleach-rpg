using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // This is a visual interpretation of the actual rounded lower release
    // and body-wide eyes seen in Brujería. It never owns a collider, a
    // navigation agent, a new hit range, or the ability to control foes.
    Node3D? brujeriaPelvis;
    MeshInstance3D? brujeriaGourd,brujeriaTorso;
    readonly List<(MeshInstance3D Mesh,uint Layers,GeometryInstance3D.ShadowCastingSetting Shadow)> brujeriaLegs=[];
    float brujeriaOpen;
    bool brujeriaHidden;

    readonly record struct BruRow(float Y,float W,float D);
    static readonly Color BruRose=new("d383ac"),BruShade=new("a25084"),BruPale=new("e7ddd3"),
        BruInk=new("432d43"),BruEyeWhite=new("fff5e8"),BruIris=new("c6a862"),BruPupil=new("17151d");
    static readonly BruRow[] BruGourdRows=[
        new(-.86f,.055f,.047f),new(-.79f,.32f,.29f),new(-.64f,.59f,.53f),
        new(-.42f,.745f,.645f),new(-.18f,.78f,.69f),new(.03f,.66f,.59f),
        new(.15f,.43f,.39f),new(.20f,.23f,.19f),new(.23f,.09f,.08f)];
    static readonly BruRow[] BruTorsoRows=[
        new(-.045f,.247f,.198f),new(.10f,.276f,.218f),new(.23f,.278f,.216f),
        new(.39f,.302f,.223f),new(.54f,.333f,.225f),new(.65f,.235f,.166f),
        new(.72f,.105f,.105f)];

    MeshInstance3D BruEyesBody(Node3D parent,bool gourd)
    {
        var rows=gourd?BruGourdRows:BruTorsoRows;
        float grow=gourd&&Peak?1.12f:1;
        int sides=gourd?48:32;
        var st=new SurfaceTool();st.Begin(Mesh.PrimitiveType.Triangles);
        void Tri(Vector3 a,Vector3 b,Vector3 c,Color color)
        {
            st.SetColor(color);st.AddVertex(a);st.SetColor(color);st.AddVertex(b);st.SetColor(color);st.AddVertex(c);
        }
        // Evaluate actual outer profile. Both lens and base use the same
        // surface function. Tiny inset outer ring intersects the host plane,
        // the raised center remains part of the original batched surface.
        Vector3 P(float y,float a)
        {
            y=Mathf.Clamp(y,rows[0].Y,rows[^1].Y);
            int r=0;while(r<rows.Length-2&&y>rows[r+1].Y)r++;
            float k=(y-rows[r].Y)/(rows[r+1].Y-rows[r].Y);
            float w=Mathf.Lerp(rows[r].W,rows[r+1].W,k),d=Mathf.Lerp(rows[r].D,rows[r+1].D,k);
            float groove=gourd?1+.064f*Mathf.Cos(8*a):1;
            return new(Mathf.Cos(a)*w*grow*groove,y,Mathf.Sin(a)*d*grow*groove);
        }
        for(int r=0;r<rows.Length-1;r++)for(int i=0;i<sides;i++)
        {
            float a=i*Mathf.Tau/sides,b=((i+1)%sides)*Mathf.Tau/sides;
            var A=P(rows[r].Y,a);var B=P(rows[r].Y,b);var C=P(rows[r+1].Y,b);var D=P(rows[r+1].Y,a);
            Color tone=gourd?BruRose.Lerp(BruShade,.14f+.15f*(1-Mathf.Cos(8*a))):
                BruPale.Lerp(new Color("b9afad"),.10f+.09f*Mathf.Sin(a)*Mathf.Sin(a));
            Tri(A,B,C,tone);Tri(A,C,D,tone);
        }
        for(int i=1;i<sides-1;i++)
        {
            float a=i*Mathf.Tau/sides,b=(i+1)*Mathf.Tau/sides;
            Tri(P(rows[0].Y,0),P(rows[0].Y,b),P(rows[0].Y,a),gourd?BruShade:BruPale);
            Tri(P(rows[^1].Y,0),P(rows[^1].Y,a),P(rows[^1].Y,b),gourd?BruRose:BruPale);
        }

        void Eye(float y,float angle,float height,float width)
        {
            const int points=10;
            float[] radii=[1,.80f,.42f,.16f];
            float[] outset=[-.016f,.010f,.030f,.036f];
            var v=new Vector3[radii.Length,points];
            // A vertically pointed ocular shape follows the curves of the
            // real shell. Tiny inset edges intersect the actual shell;
            // sclera/iris/pupil bend outward into a readable lens.
            for(int r=0;r<radii.Length;r++)for(int i=0;i<points;i++)
            {
                float t=Mathf.Tau*i/points;
                float a=angle+width*radii[r]*Mathf.Cos(t)*(1-.18f*Mathf.Abs(Mathf.Sin(t)));
                float yy=y+height*radii[r]*Mathf.Sin(t);
                var profile=P(yy,a);
                var normal=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                v[r,i]=profile+normal*outset[r]*grow;
            }
            for(int r=0;r<radii.Length-1;r++)for(int i=0;i<points;i++)
            {
                int k=(i+1)%points;var col=r==0?BruInk:r==1?BruEyeWhite:BruIris;
                Tri(v[r,i],v[r,k],v[r+1,k],col);Tri(v[r,i],v[r+1,k],v[r+1,i],col);
            }
            var center=P(y,angle)+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*.039f*grow;
            for(int i=0;i<points;i++)Tri(v[3,i],v[3,(i+1)%points],center,BruPupil);
        }
        if(gourd)
        {
            // 24 readable eyes across real lobe rows, not a claim about
            // exact canon eye count. No detached orbiting markers.
            foreach(int ring in new[]{0,1,2})
            {
                float y=ring==0?-.60f:ring==1?-.32f:-.035f;
                for(int i=0;i<8;i++)Eye(y,(i+.5f*(ring%2))*Mathf.Tau/8,.104f,.128f);
            }
        }
        else
        {
            // Twelve smaller fitted eyes across both front and rear pale
            // torso, leaving the actual expression, hair and arms intact.
            foreach(int side in new[]{-1,1})
            foreach(float y in new[]{.26f,.46f})
            foreach(float x in new[]{-.44f,0,.44f})
                Eye(y,side*Mathf.Pi/2+x,.067f,.157f);
        }
        var part=new MeshInstance3D{Name=gourd?"Canon_Brujeria_Gourd":"Canon_Brujeria_EyeTorso",
            Mesh=st.Commit(),MaterialOverride=new StandardMaterial3D{
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,VertexColorUseAsAlbedo=true,
                VertexColorIsSrgb=true,CullMode=BaseMaterial3D.CullModeEnum.Disabled},
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,VisibilityRangeEnd=48};
        parent.AddChild(part);
        return part;
    }

    void BrujeriaCanon()
    {
        // Reuse the exact native lower-leg render reference inventory
        // already proven by Gamuza. Never hide joint/physics nodes.
        foreach(var m in actor.GamuzaOriginalLegs())
            brujeriaLegs.Add((m,m.Layers,m.CastShadow));
        brujeriaPelvis=new Node3D{Name="BrujeriaPelvis"};
        actor.Rig.VisualRoot.AddChild(brujeriaPelvis);
        brujeriaGourd=BruEyesBody(brujeriaPelvis,true);
        brujeriaTorso=BruEyesBody(actor.Rig.UpperBodyPivot,false);
    }

    void ShowBrujeriaLegs(bool show)
    {
        if(brujeriaHidden==!show)return;
        brujeriaHidden=!show;
        foreach(var (m,layers,shadow) in brujeriaLegs)
        {
            if(!GodotObject.IsInstanceValid(m))continue;
            m.Layers=show?layers:0u;
            m.CastShadow=show?shadow:GeometryInstance3D.ShadowCastingSetting.Off;
        }
    }

    internal void RefreshBrujeria()
    {
        if(brujeriaPelvis==null)return;
        var l=actor.GamuzaLeg(0);var r=actor.GamuzaLeg(1);
        Vector3 hip=(l.Thigh.Position+r.Thigh.Position)*.5f;
        brujeriaPelvis.Position=hip;
        // Real hip squat/flight follows native IK. Fit the cosmetic bulb
        // base above the actor-local floor, not the collision body; avoid
        // a giant floating pseudo-hitbox or fabricated movement.
        float yFit=Mathf.Clamp((hip.Y-.045f)/.86f,.38f,1.30f);
        brujeriaPelvis.Scale=new(brujeriaOpen,brujeriaOpen*yFit,brujeriaOpen);
    }

    void MoveBrujeria(float size)
    {
        brujeriaOpen=Mathf.Max(.001f,size);
        if(brujeriaTorso==null)return;
        brujeriaTorso.Scale=Vector3.One*brujeriaOpen;
        ShowBrujeriaLegs(size<.74f);
        RefreshBrujeria();
    }

    void ClearBrujeria()
    {
        ShowBrujeriaLegs(true);
        brujeriaLegs.Clear();
        void Remove(Node3D? n)
        {
            if(!GodotObject.IsInstanceValid(n))return;
            n!.Hide();n.QueueFree();n.GetParent()?.RemoveChild(n);
        }
        Remove(brujeriaPelvis);Remove(brujeriaTorso);
        brujeriaPelvis=null;brujeriaGourd=null;brujeriaTorso=null;brujeriaOpen=0;brujeriaHidden=false;
    }
}
