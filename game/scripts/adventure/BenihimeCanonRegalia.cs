using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // Designed as articulated cosmetic cloth/doll surfaces, not hitboxes.
    sealed record BenihimeRig(MeshInstance3D Body, Node3D LeftSleeve, Node3D RightSleeve,
        Node3D LeftPalm, Node3D RightPalm);
    BenihimeRig? benihime;

    // Compact faceted cloth/face skin, using connected indexed loops rather
    // than a bundle of luminous rods. Solid white/ink masses remain legible
    // under the same unshaded vertex-color style as Forge.
    sealed class BenihimeSkin
    {
        readonly List<Vector3> v=[];
        readonly List<Color> c=[];
        readonly List<int> ix=[];
        public readonly record struct Section(float Y,float W,float D,float X=0,float Z=0);

        void V(Vector3 p,Color color){v.Add(p);c.Add(color);}
        void Tri(int a,int b,int d){ix.Add(a);ix.Add(b);ix.Add(d);}
        public void Quad(Vector3 a,Vector3 b,Vector3 d,Vector3 e,Color color)
        {
            int n=v.Count;V(a,color);V(b,color);V(d,color);V(e,color);
            Tri(n,n+1,n+2);Tri(n,n+2,n+3);
        }

        public void Loft(Color pigment,int sides,params Section[] rows)
        {
            // Elliptic closed strips for solid face/cloth volumes. Tiny
            // nonzero end rows avoid degenerate apex triangles.
            int n=v.Count;
            for(int r=0;r<rows.Length;r++)
            for(int i=0;i<sides;i++)
            {
                float a=Mathf.Tau*i/sides;
                var p=rows[r];
                float light=.88f+.12f*Mathf.Cos(a+1.0f);
                V(new(p.X+p.W*Mathf.Cos(a),p.Y,p.Z+p.D*Mathf.Sin(a)),
                    new Color(pigment.R*light,pigment.G*light,pigment.B*light,pigment.A));
            }
            for(int r=0;r<rows.Length-1;r++)
            for(int i=0;i<sides;i++)
            {
                int a=n+r*sides+i,b=n+r*sides+(i+1)%sides;
                Tri(a,a+sides,b);Tri(b,a+sides,b+sides);
            }
            int top=n+(rows.Length-1)*sides;
            for(int i=1;i<sides-1;i++){Tri(n,n+i+1,n+i);Tri(top,top+i,top+i+1);}
        }

        // Little faceted tubes describe fingers, folds and dark seams. The
        // actual robe and face are continuous Loft surfaces.
        public void Bar(Vector3 a,Vector3 b,float w,float tip,Color color)
        {
            var axis=(b-a).Normalized();
            if(axis.LengthSquared()<.5f)return;
            var u=axis.Cross(Mathf.Abs(axis.Dot(Vector3.Back))<.95f?Vector3.Back:Vector3.Up).Normalized();
            var t=axis.Cross(u).Normalized();
            int n=v.Count;
            const int sides=6;
            for(int j=0;j<2;j++)
            for(int i=0;i<sides;i++)
            {
                float angle=Mathf.Tau*i/sides;
                float rad=j==0?w:tip;
                V((j==0?a:b)+rad*(u*Mathf.Cos(angle)+t*Mathf.Sin(angle)),
                    i%3==0?color.Lightened(.12f):color);
            }
            for(int i=0;i<sides;i++)
            {
                int k=(i+1)%sides;Tri(n+i,n+k,n+i+sides);Tri(n+k,n+k+sides,n+i+sides);
            }
            for(int i=1;i<sides-1;i++)
            {Tri(n,n+i+1,n+i);Tri(n+sides,n+sides+i,n+sides+i+1);}
        }

        public MeshInstance3D Mount(Node3D parent,string name)
        {
            using var d=new Godot.Collections.Array();
            d.Resize((int)Mesh.ArrayType.Max);
            d[(int)Mesh.ArrayType.Vertex]=v.ToArray();
            d[(int)Mesh.ArrayType.Color]=c.ToArray();
            d[(int)Mesh.ArrayType.Index]=ix.ToArray();
            var mesh=new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,d);
            var part=new MeshInstance3D{Name=name,Mesh=mesh,
                MaterialOverride=new StandardMaterial3D{
                    ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                    VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,
                    CullMode=BaseMaterial3D.CullModeEnum.Disabled},
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
                VisibilityRangeEnd=48};
            parent.AddChild(part);
            return part;
        }
    }

    void BenihimeBankaiAvatar()
    {
        var skin=new Color("e9d9ce");
        var pale=new Color("fcf0dc");
        var shade=new Color("a69089");
        var lacquer=new Color("201c27");
        var hair=new Color("191721");
        var hairLight=new Color("38313e");
        var red=new Color("902d43");
        var deepRed=new Color("521c30");
        var hem=new Color("b9414c");
        var thread=new Color("6b323b");
        var b=new BenihimeSkin();
        // Long robe taper, sash, layered chest and throat. This giant
        // avatar is cropped at the lower robe, not a legged second fighter.
        b.Loft(deepRed,16,new(.26f,.42f,.23f),new(.30f,.48f,.27f),
            new(.62f,.43f,.235f),new(1.02f,.35f,.23f),new(1.34f,.28f,.21f),
            new(1.59f,.30f,.215f),new(1.67f,.29f,.20f));
        b.Loft(red,16,new(1.29f,.27f,.22f),new(1.39f,.30f,.23f),
            new(1.56f,.30f,.24f),new(1.78f,.35f,.24f),
            new(2.04f,.42f,.22f),new(2.15f,.26f,.18f));
        b.Loft(skin,14,new(2.07f,.15f,.13f),new(2.19f,.13f,.115f),
            new(2.34f,.106f,.105f));
        // Heavy pale kimono collar and intersecting lapels, contrasting
        // the deep red robe. The panels follow the curved chest surface.
        b.Quad(new(-.20f,2.15f,-.141f),new(-.09f,2.22f,-.135f),
            new(.12f,1.73f,-.244f),new(.064f,1.61f,-.249f),pale);
        b.Quad(new(.20f,2.15f,-.145f),new(.09f,2.22f,-.135f),
            new(-.16f,1.59f,-.248f),new(-.08f,1.51f,-.245f),skin);
        b.Loft(lacquer,16,new(1.29f,.285f,.233f),new(1.35f,.295f,.24f),
            new(1.49f,.307f,.247f),new(1.52f,.302f,.239f));
        b.Bar(new(-.25f,1.36f,-.136f),new(.25f,1.36f,-.136f),.016f,.016f,hem);
        // Long ink fold channels, genuinely part of robe geometry instead
        // of a circle/emitter. Continue the outer outline across the rear.
        for(int i=0;i<7;i++)
        {
            float a=Mathf.Tau*(i+.5f)/7;
            Vector3 P(float y,float x,float z)=>new(x*Mathf.Cos(a),y,z*Mathf.Sin(a));
            b.Bar(P(.29f,.463f,.276f),P(.72f,.425f,.248f),.015f,.019f,hem);
            b.Bar(P(.72f,.425f,.248f),P(1.27f,.294f,.224f),.019f,.007f,red);
        }

        // Broad head silhouette: chin, jaw, cheek, brow, temple, crown.
        b.Loft(skin,20,new(2.24f,.060f,.061f,0,-.025f),
            new(2.30f,.107f,.092f,0,-.02f),new(2.40f,.154f,.111f),
            new(2.54f,.171f,.137f),new(2.66f,.165f,.143f),
            new(2.75f,.130f,.13f),new(2.80f,.058f,.075f));
        // Black sculpted hair sweeps down behind the head, without a full
        // hair shell covering the pale face. Side folds and high tied mass.
        b.Loft(hair,16,new(1.83f,.095f,.113f,0,.17f),
            new(2.02f,.20f,.158f,0,.18f),new(2.40f,.217f,.166f,0,.18f),
            new(2.68f,.201f,.170f,0,.12f),new(2.82f,.132f,.134f,0,.055f),
            new(2.88f,.048f,.058f,0,.062f));
        b.Loft(hair,16,new(2.677f,.168f,.149f,0,.020f),new(2.76f,.168f,.157f),
            new(2.86f,.129f,.128f,0,.027f),new(2.91f,.035f,.04f,0,.034f));
        b.Loft(hairLight,14,new(2.86f,.085f,.08f,0,.08f),
            new(2.95f,.121f,.105f,0,.087f),new(3.02f,.101f,.094f,0,.091f),
            new(3.07f,.036f,.04f,0,.085f));
        foreach(int s in new[]{-1,1})
        {
            b.Loft(hair,12,new(2.19f,.031f,.052f,s*.18f,.028f),
                new(2.39f,.065f,.084f,s*.174f,.019f),
                new(2.64f,.068f,.109f,s*.158f,.01f),
                new(2.77f,.041f,.065f,s*.119f,.018f));
            b.Bar(new(s*.108f,2.83f,-.069f),new(s*.171f,2.56f,-.052f),.017f,.011f,hairLight);
            // Closed half-lid, subtle brows, temple seam, no luminous eyes.
            b.Bar(new(s*.026f,2.545f,-.138f),new(s*.099f,2.558f,-.118f),.012f,.008f,lacquer);
            b.Bar(new(s*.041f,2.592f,-.138f),new(s*.10f,2.607f,-.115f),.006f,.005f,shade);
            b.Bar(new(s*.136f,2.465f,-.066f),new(s*.149f,2.428f,-.070f),.009f,.008f,thread);
        }
        b.Bar(new(0,2.535f,-.142f),new(0,2.471f,-.153f),.012f,.009f,skin);
        b.Bar(new(-.037f,2.385f,-.111f),new(.035f,2.388f,-.112f),.009f,.006f,thread);
        var body=b.Mount(root,"Canon_Benihime_Avatar");

        (Node3D Sleeve,Node3D Palm) Arm(int s)
        {
            var sleeve=new Node3D{Name=s<0?"Benihime_LeftSleeve":"Benihime_RightSleeve",
                Position=new(s*.365f,2.06f,-.015f)};
            body.AddChild(sleeve);
            var a=new BenihimeSkin();
            // A folded sleeve widens into a weighty hanging cuff. The
            // solid volume remains legible at mid-distance on a dark map.
            a.Loft(red,14,new(.035f,.125f,.13f),
                new(-.10f,.165f,.163f,s*.024f),
                new(-.33f,.176f,.185f,s*.066f,-.035f),
                new(-.54f,.222f,.213f,s*.096f,-.069f),
                new(-.73f,.207f,.218f,s*.099f,-.114f));
            a.Loft(pale,14,new(-.69f,.209f,.220f,s*.099f,-.114f),
                new(-.76f,.216f,.223f,s*.099f,-.114f),
                new(-.80f,.181f,.187f,s*.10f,-.114f));
            a.Loft(lacquer,14,new(-.80f,.178f,.186f,s*.10f,-.114f),
                new(-.815f,.172f,.174f,s*.10f,-.114f));
            for(int i=0;i<4;i++)
            {
                float angle=Mathf.Tau*i/4;
                a.Bar(new(s*.018f+.154f*Mathf.Cos(angle),-.13f,.153f*Mathf.Sin(angle)),
                    new(s*.099f+.205f*Mathf.Cos(angle),-.68f,-.114f+.216f*Mathf.Sin(angle)),.015f,.020f,deepRed);
            }
            a.Mount(sleeve,"SleeveCloth");
            var palm=new Node3D{Name="PalmPivot",Position=new(s*.10f,-.806f,-.115f)};
            sleeve.AddChild(palm);
            var hand=new BenihimeSkin();
            hand.Loft(skin,12,new(.025f,.088f,.06f),new(-.095f,.119f,.071f),
                new(-.18f,.124f,.064f),new(-.216f,.105f,.049f));
            // Four separate long doll fingers and angled thumb. Three
            // little sutures on every finger remain surface geometry.
            for(int i=0;i<4;i++)
            {
                float x=(i-1.5f)*.062f;
                float end=-.37f-.035f*(1-Mathf.Abs(i-1.5f)/1.5f);
                var knuckle=new Vector3(x,-.18f,-.006f);
                var joint=new Vector3(x*1.11f,-.29f,-.045f);
                var tip=new Vector3(x*1.14f,end,-.09f);
                hand.Bar(knuckle,joint,.032f,.028f,skin);
                hand.Bar(joint,tip,.028f,.016f,pale);
                foreach(float u in new[]{.20f,.43f,.66f})
                {
                    var p=knuckle.Lerp(tip,u)+new Vector3(0,0,-.022f);
                    hand.Bar(p+new Vector3(-.019f,.007f,0),
                        p+new Vector3(.019f,-.006f,0),.005f,.005f,thread);
                }
            }
            var thumb=new Vector3(-s*.095f,-.105f,-.01f);
            hand.Bar(thumb,new(-s*.174f,-.22f,-.04f),.034f,.027f,skin);
            hand.Bar(new(-s*.174f,-.22f,-.04f),new(-s*.184f,-.28f,-.08f),.027f,.014f,pale);
            // Seam down palm with crossing sutures, not a projectile cue.
            hand.Bar(new(0,-.025f,-.067f),new(0,-.19f,-.067f),.006f,.006f,thread);
            for(int i=0;i<5;i++)
            {
                float y=-.045f-i*.031f;
                hand.Bar(new(-.032f,y+.004f,-.069f),new(.032f,y-.005f,-.069f),.006f,.006f,thread);
            }
            hand.Mount(palm,"StitchedHand");
            return (sleeve,palm);
        }
        var left=Arm(-1);var right=Arm(1);
        benihime=new(body,left.Sleeve,right.Sleeve,left.Palm,right.Palm);
    }

    void MoveBenihime(float open,float speed)
    {
        if(benihime is not {} rig || !GodotObject.IsInstanceValid(rig.Body))return;
        // Body follows owner.Root yaw/translation/flight through parenting.
        // Keep avatar on the side behind the actor, not at attack contact.
        // A small scale ceiling prevents the normal release surge expanding
        // the already oversized humanoid beyond the readable chase frame.
        float k=Mathf.Clamp(open,.001f,1.02f);
        rig.Body.Position=new(1.29f,.06f+.035f*Mathf.Sin(clock*1.75f)-.22f*(1-k),.42f);
        rig.Body.Rotation=new(.025f*speed,.38f,.025f*Mathf.Sin(clock*1.93f));
        rig.Body.Scale=Vector3.One*k;
        void Pose(Node3D sleeve,Node3D palm,Node3D joint,int s)
        {
            // Read the real animated shoulder in joint-local coordinates,
            // but attenuate and clamp all response to stay cosmetic.
            float pitch=Mathf.Clamp(joint.Rotation.X,-1f,1f);
            float roll=Mathf.Clamp(joint.Rotation.Z,-1f,1f);
            float wave=Mathf.Sin(clock*2.2f+s*.38f);
            sleeve.Rotation=new(-.13f+.20f*pitch+.06f*wave,
                s*.05f,s*(.13f+.06f*wave)+.10f*roll);
            palm.Rotation=new(.12f+.18f*pitch-.05f*wave,0,s*.085f+.045f*roll);
        }
        Pose(rig.LeftSleeve,rig.LeftPalm,actor.Rig.LeftArmPivot,-1);
        Pose(rig.RightSleeve,rig.RightPalm,actor.Rig.RightArmPivot,1);
        ApplyBenihimeRestructureActing(rig,k);
    }
}
