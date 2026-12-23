using Godot;

namespace Adventure;

// Original spectral archive imagery. Only the real Writ Duty room mounts
// these open, suspended folds. Not solid architecture or a new ward.
internal static class WritCourtyardArt
{
    internal static bool Enabled=OS.GetCmdlineUserArgs().Contains("writ-courtyard-art");
    static readonly Dictionary<int,ArrayMesh> gates=[];
    static ArrayMesh? sealMesh;
    static StandardMaterial3D? gateFinish,sealFinish;
    sealed class Builder:IDisposable
    {
        readonly SurfaceTool t=new();
        readonly Color ink=new("342d48"),red=new("a34544"),verm=new("b96a63"),
            ivory=new("e8d8b8"),gold=new("ba915c"),paper=new("fff0d2");
        readonly bool spectral;
        internal Builder(bool gate)
        {spectral=gate;t.Begin(Godot.Mesh.PrimitiveType.Triangles);}
        void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 n,Color tone,Vector2 tag)
        {
            var cross=(b-a).Cross(c-a);
            if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(n)>0){(b,c)=(c,b);cross=-cross;}
            tone=tone.SrgbToLinear();tone.A=spectral?.78f:1;
            foreach(var v in new[]{a,b,c})
            {t.SetNormal(-cross.Normalized());t.SetColor(tone);t.SetUV2(tag);t.AddVertex(v);}
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n,Color tone,Vector2 tag)
        {Tri(a,b,c,n,tone,tag);Tri(a,c,d,n,tone,tag);}

        // Each row has a real folded cross-section rather than a flat box.
        // The large silhouettes have open space around them, and never
        // present an enterable solid arch or a filled doorway.
        void Fold((Vector3 Point,float Width,float Depth)[] rows,Vector3 across,Color main,Vector2 tag)
        {
            Vector3 P(int r,int k)
            {
                var (p,w,d)=rows[r];
                return p+across*(k is 0 or 3?-w:w)+Vector3.Back*(k is 0 or 1?d:-d);
            }
            for(int r=0;r<rows.Length-1;r++)
            for(int k=0;k<4;k++)
            {
                int j=(k+1)%4;
                var a=P(r,k);var b=P(r,j);var c=P(r+1,j);var d=P(r+1,k);
                var n=(a+b+c+d)*.25f-(rows[r].Point+rows[r+1].Point)*.5f;
                var tone=k==0?main:k==2?ink:k==1?gold:verm;
                Quad(a,b,c,d,n,tone,tag);
            }
            int last=rows.Length-1;
            Quad(P(0,0),P(0,1),P(0,2),P(0,3),rows[0].Point-rows[1].Point,ink,tag);
            Quad(P(last,0),P(last,1),P(last,2),P(last,3),rows[last].Point-rows[last-1].Point,gold,tag);
        }
        internal ArrayMesh Gate(int room)
        {
            // Six folded paper/ink wings frame the approach at x=+/-4 to
            // 6.5m and visibly float above the road. Two torn eaves frame
            // the separate crest, leaving the original 4.5m label clear.
            foreach(int s in new[]{-1,1})
            {
                for(int i=0;i<3;i++)
                {
                    float shift=i*.72f,depth=-i*.36f;
                    (Vector3,float,float) Row(float x,float y,float z,float w,float d)=>
                        (new Vector3(s*(x+shift),y,z+depth),w,d);
                    Fold([Row(4.44f,1.05f+i*.57f,.22f,.09f,.025f),
                        Row(4.21f,2.04f+i*.32f,.07f,.28f,.08f),
                        Row(4.41f,3.52f,-.12f,.36f,.11f),
                        Row(4.72f,4.57f,.11f,.31f,.1f),
                        Row(4.25f,5.45f,.19f,.25f,.07f),
                        Row(3.68f,6.35f+i*.32f,.04f,.05f,.025f)],
                        Vector3.Right,i==1?ivory:red,new(0,(s<0?0:3)+i));
                }
                (Vector3,float,float) Roof(float x,float y,float z,float w)=>
                    (new Vector3(s*x,y,z),w,.09f);
                Fold([Roof(6.45f,5.58f,-.38f,.07f),Roof(5.04f,5.91f,-.29f,.28f),
                    Roof(3.55f,6.10f,-.18f,.32f),Roof(2.45f,6.42f,-.06f,.11f)],
                    Vector3.Up,ivory,new(1,s));
            }
            if(room==0)
            {
                // Outer watch: an open eye of two calligraphic crescents.
                foreach(int s in new[]{-1,1})
                {
                    (Vector3,float,float) R(float x,float y,float w)=>
                        (new Vector3(x,6.57f+s*y,.21f),w,.052f);
                    Fold([R(-1.86f,.01f,.06f),R(-.86f,.49f,.16f),R(0,.72f,.20f),
                        R(.86f,.49f,.16f),R(1.86f,.01f,.06f)],Vector3.Up,gold,new(2,s));
                }
            }
            else if(room==1)
            {
                // Archive: three independent folded sheets, not additional
                // damage targets. Live integrity is displayed only on the
                // original ward seals and labels down in the scene.
                for(int i=-1;i<=1;i++)
                {
                    float x=i*.86f;
                    Fold([(new Vector3(x+.13f,5.98f,.18f),.12f,.05f),
                        (new Vector3(x,6.31f,.24f),.29f,.07f),
                        (new Vector3(x-.08f,6.73f,.11f),.33f,.08f),
                        (new Vector3(x+.03f,7.17f,.23f),.27f,.08f),
                        (new Vector3(x+.10f,7.49f,.18f),.14f,.05f)],
                        Vector3.Right,i==0?paper:ivory,new(3,i));
                }
            }
            else
            {
                // Banner court: two severed standard fragments form an
                // asymmetric broken diamond against the skyline.
                foreach(int s in new[]{-1,1})
                {
                    (Vector3,float,float) R(float x,float y,float w)=>
                        (new Vector3(s*x,6.68f+y+(s<0?.13f:0),.18f),w,.07f);
                    Fold([R(.13f,.79f,.06f),R(1.20f,.34f,.17f),R(1.74f,-.17f,.21f),
                        R(.83f,-.53f,.22f),R(.41f,-.94f,.05f)],Vector3.Up,verm,new(4,s));
                }
            }
            return t.Commit();
        }
        internal ArrayMesh Seal()
        {
            // The existing three stamp owners retain their position, tilt,
            // and actual integrity visibility. A fitted narrow parchment
            // silhouette and red stamp relief replace each single red box.
            Fold([(new Vector3(-.025f,-.43f,.015f),.068f,.018f),
                (new Vector3(.012f,-.25f,.03f),.115f,.027f),
                (new Vector3(0,.02f,.045f),.123f,.032f),
                (new Vector3(-.012f,.29f,.028f),.096f,.023f),
                (new Vector3(.018f,.43f,.015f),.041f,.018f)],Vector3.Right,paper,new(5,0));
            Fold([(new Vector3(0,-.11f,.086f),.05f,.014f),
                (new Vector3(0,-.045f,.105f),.083f,.018f),
                (new Vector3(0,.135f,.105f),.083f,.018f),
                (new Vector3(0,.20f,.086f),.05f,.014f)],Vector3.Right,red,new(6,0));
            return t.Commit();
        }
        public void Dispose()=>t.Dispose();
    }

    internal static MeshInstance3D Gate(Node3D owner,int room)
    {
        if(!gates.TryGetValue(room,out var mesh))
        {using var b=new Builder(true);mesh=b.Gate(room);gates.Add(room,mesh);}
        gateFinish??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=false,
            Transparency=BaseMaterial3D.TransparencyEnum.Alpha,Roughness=.86f};
        var result=new MeshInstance3D{Name="WritSpectralFolds",Mesh=mesh,MaterialOverride=gateFinish,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,VisibilityRangeEnd=85};
        owner.AddChild(result);return result;
    }
    internal static MeshInstance3D Seal(Node3D owner,int id,Vector3 position)
    {
        if(sealMesh==null){using var b=new Builder(false);sealMesh=b.Seal();}
        sealFinish??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=false,Roughness=.78f};
        var result=new MeshInstance3D{Name=$"WritParchmentSeal{id}",Position=position,Mesh=sealMesh,
            MaterialOverride=sealFinish,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        owner.AddChild(result);return result;
    }
}
