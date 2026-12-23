using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // The current Flower Pins school is Orihime's six-flower power.
    // These are the two real hairpin objects and six original spirit
    // miniature silhouettes, not a held wand or a permanently active ward.
    readonly List<MeshInstance3D> orihimePins=[];
    readonly List<MeshInstance3D> orihimeSpirits=[];

    void ClearOrihimeRegalia()
    {
        foreach(var m in orihimePins.Concat(orihimeSpirits))
        {
            if(!GodotObject.IsInstanceValid(m))continue;
            m.Hide();m.QueueFree();m.GetParent()?.RemoveChild(m);
        }
        orihimePins.Clear();orihimeSpirits.Clear();
    }

    void FlowerPinsCanon()
    {
        var head=actor.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot");
        foreach(int s in new[]{-1,1})
        {
            var pin=new BenihimeSkin();
            var pewter=new Color("788fae");var blue=new Color("c2e3f7");
            var frost=new Color("edf4ff");var center=new Color("698dae");
            // Tiny folded clasp on the temple, six solid radially splayed
            // petals, raised middle. All local to the real animated head.
            pin.Bar(new(0,-.040f,.030f),new(0,.044f,.027f),.007f,.009f,pewter);
            pin.Bar(new(0,.044f,.027f),new(0,.027f,.008f),.009f,.005f,pewter);
            for(int i=0;i<6;i++)
            {
                float a=i*Mathf.Tau/6;
                Vector3 dir=new(Mathf.Cos(a),Mathf.Sin(a),0);
                pin.Bar(dir*.007f,dir*.025f+Vector3.Forward*.006f,.009f,.014f,blue);
                pin.Bar(dir*.025f+Vector3.Forward*.006f,dir*.045f,.014f,.0035f,frost);
            }
            pin.Bar(new(0,0,.010f),new(0,0,-.014f),.014f,.011f,center);
            var mesh=pin.Mount(head,s<0?"Canon_Orihime_PinLeft":"Canon_Orihime_PinRight");
            mesh.Position=new(s*.158f,.11f,-.174f);
            mesh.Rotation=new(0,-s*.55f,s*.14f);
            orihimePins.Add(mesh);
        }

        // Distinct original miniature designs rooted in the six spirits
        // idea; exact show character likenesses/colors are not asserted.
        // Every body has shaped head, costume and limb geometry. Varied
        // hoods, brow, robes, wings and pose make the silhouettes readable
        // rather than six generic petal sprites or mere hue changes.
        for(int i=0;i<6;i++)
        {
            var skin=new BenihimeSkin();
            float h=new[]{.94f,.80f,.89f,1.13f,.98f,1.02f}[i];
            float w=new[]{.86f,.78f,1.30f,.78f,.97f,.91f}[i];
            Color cloth=new(new[]{"92b4bd","824f88","c88c4a","e2d6b5","4d536d","6c9dbd"}[i]);
            Color trim=new(new[]{"e4e6cf","f5b0d1","f3d3a2","b9afb5","c0a7a2","deecf0"}[i]);
            Color hair=new(new[]{"3b5361","d46c9d","845132","443e44","2b3345","5881a1"}[i]);
            var face=new Color("eacbb9");var ink=new Color("302936");
            Vector3 P(float x,float y,float z)=>new(x*w,y*h,z*w);
            void L(Color color,int sides,params BenihimeSkin.Section[] rows)=>
                skin.Loft(color,sides,rows.Select(r=>new BenihimeSkin.Section(
                    r.Y*h,r.W*w,r.D*w,r.X*w,r.Z*w)).ToArray());
            void B(Vector3 a,Vector3 b,float r,float tip,Color color)=>
                skin.Bar(P(a.X,a.Y,a.Z),P(b.X,b.Y,b.Z),r*w,tip*w,color);
            void Q(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)=>
                skin.Quad(P(a.X,a.Y,a.Z),P(b.X,b.Y,b.Z),P(c.X,c.Y,c.Z),P(d.X,d.Y,d.Z),color);

            // Fitted tops. Two guardians use stocky/high shoulders; small
            // scout and hooded spirit have narrower tapering bodices.
            float waist=i==2?.053f:.037f;
            L(cloth,8,new(-.055f,waist,.028f),new(-.02f,waist,.030f),
                new(.027f,.047f,.033f),new(.073f,i==2?.069f:.050f,.031f),new(.087f,.025f,.023f));
            L(trim,8,new(.068f,.036f,.026f),new(.087f,.033f,.026f),new(.099f,.022f,.018f));
            L(face,10,new(.087f,.019f,.020f),new(.111f,.031f,.026f),
                new(.150f,.039f,.030f),new(.180f,.034f,.027f),new(.198f,.015f,.016f));

            // Back hair cap and independent side contour, open pale face.
            L(hair,8,new(.123f,.017f,.018f,0,.027f),new(.163f,.041f,.028f,0,.013f),
                new(.192f,.037f,.028f,0,.007f),new(.212f,.016f,.017f,0,.006f));
            if(i is 0 or 5)
            {
                // hood / long front ringlet edges
                foreach(int s in new[]{-1,1})
                    B(new(s*.033f,.18f,.004f),new(s*.040f,.105f,-.006f),.017f,.008f,trim);
            }
            else if(i==1)
            {
                B(new(0,.202f,.012f),new(-.035f,.236f,.015f),.024f,.006f,hair);
                B(new(.024f,.185f,.008f),new(.048f,.152f,-.003f),.013f,.009f,hair);
                // tiny scout visor, game interpretation rather than a
                // claimed exact canon costume or named portrait.
                B(new(-.031f,.149f,-.027f),new(.031f,.149f,-.027f),.008f,.008f,trim);
            }
            else if(i==2)
            {
                L(trim,8,new(.172f,.042f,.031f,0,.006f),new(.199f,.047f,.033f,0,.006f),
                    new(.207f,.026f,.024f,0,.006f));
            }
            else if(i==3)
            {
                L(cloth,8,new(.196f,.034f,.028f),new(.226f,.030f,.023f),
                    new(.247f,.006f,.008f,0,.016f));
            }
            else
            {
                foreach(int s in new[]{-1,1})
                    B(new(s*.026f,.191f,.006f),new(s*.051f,.211f,.012f),.014f,.002f,hair);
            }
            foreach(int s in new[]{-1,1})
            {
                B(new(s*.014f,.147f,-.029f),new(s*.024f,.147f,-.027f),.0041f,.0034f,ink);
                B(new(s*.017f,.165f,-.028f),new(s*.027f,.169f,-.026f),.003f,.002f,hair);
            }
            B(new(-.009f,.123f,-.026f),new(.009f,.123f,-.027f),.003f,.003f,ink);

            // Hood/robe shapes below waist are genuine different silhouettes.
            // Scouts/fighters have defined legs; guardian has stocky boots;
            // two healers have draping split petal-tail costumes.
            if(i is 0 or 3 or 5)
            {
                float flare=i==3?.056f:i==0?.070f:.059f;
                L(cloth,10,new(-.134f,flare*.89f,.039f,0,.007f),
                    new(-.102f,flare,.042f,0,.006f),new(-.028f,.041f,.028f));
                foreach(int s in new[]{-1,1})
                    Q(new(s*.025f,-.025f,-.027f),new(s*.036f,-.025f,-.027f),
                        new(s*flare,-.119f,-.039f),new(s*flare*.79f,-.136f,-.044f),trim);
            }
            else
            {
                foreach(int s in new[]{-1,1})
                {
                    B(new(s*.022f,-.045f,0),new(s*.027f,-.10f,.006f),.017f,.014f,cloth);
                    B(new(s*.027f,-.10f,.006f),new(s*.028f,-.16f,-.015f),i==2?.019f:.014f,.012f,trim);
                }
            }

            // Real miniature arms with each different expressiveness.
            // Two sides are deliberately asymmetric for the scout/fighter.
            foreach(int s in new[]{-1,1})
            {
                float reach=i==2?.091f:.073f;
                Vector3 shoulder=new(s*.048f,.057f,0);
                Vector3 elbow=new(s*reach,i==1?.045f:i==4?.012f:.031f,.008f);
                Vector3 palm=new(s*(reach+.023f),i==1&&s>0?.096f:i==4&&s<0?-.027f:-.002f,-.022f);
                B(shoulder,elbow,i==2?.023f:.017f,.014f,cloth);
                B(elbow,palm,.014f,.009f,face);
                B(palm,palm+new Vector3(s*.011f,.007f,-.004f),.010f,.005f,face);
            }
            // Delicate folded translucent-looking leaf wings, original
            // paper-like silhouette planes; not independent damage objects.
            foreach(int s in new[]{-1,1})
            {
                float span=i==2?.10f:i==3?.115f:.125f;
                float lift=i==1?.145f:i==4?.06f:.112f;
                var a=new Vector3(s*.023f,.048f,.025f);
                var b=new Vector3(s*.065f,.093f,.047f);
                var t=new Vector3(s*span,lift,.089f);
                var d=new Vector3(s*.073f,.019f,.062f);
                var m=new Vector3(s*.075f,.061f,.073f);
                Q(a,b,t,m,trim);
                Q(a,m,t,d,trim.Lightened(.18f));
                // lower lobes differ in length and tilt by spirit type.
                Q(a,new(s*.047f,.011f,.041f),new(s*(span*.80f),-.060f-.012f*(i%3),.073f),
                    new(s*.073f,.019f,.062f),cloth.Lightened(.30f));
            }

            var part=skin.Mount(root,$"Canon_Orihime_Spirit_{i+1}");
            orihimeSpirits.Add(part);
        }
    }

    void MoveOrihimeRegalia(float open,float speed)
    {
        float size=Mathf.Max(.001f,open);
        foreach(var pin in orihimePins)
            if(GodotObject.IsInstanceValid(pin))pin.Scale=Vector3.One*size;
        // Gather toward the caster's hands only during the actual skill
        // animation. No spirit is a combat actor or an extra damage event.
        float cast=actor.Skill>0&&actor.Swing>0?Mathf.Clamp(actor.Swing/.34f,0,1):0;
        for(int i=0;i<orihimeSpirits.Count;i++)
        {
            var m=orihimeSpirits[i];
            if(!GodotObject.IsInstanceValid(m))continue;
            float t=i*Mathf.Tau/6,phase=t+clock*.48f;
            float f=.09f*Mathf.Sin(clock*3.0f+t);
            var idle=new Vector3(Mathf.Cos(phase)*(.73f+.13f*(i%2)),
                1.56f+.26f*Mathf.Sin(t)+f,Mathf.Sin(phase)*.59f+speed*.13f);
            // A broad low cluster around chest while hands are in the cast
            // animation, never a target-follow phantom hit.
            var gather=new Vector3((i-2.5f)*.24f,1.25f+.18f*(i%2)+f,-.61f);
            var pos=idle.Lerp(gather,cast*.80f);
            m.Position=new(pos.X*(.52f+.48f*Mathf.Min(size,1)),pos.Y,pos.Z*(.52f+.48f*Mathf.Min(size,1)));
            m.Rotation=new(.08f*Mathf.Sin(clock*5+t),.22f*Mathf.Sin(phase),.12f*Mathf.Sin(clock*3+t));
            m.Scale=Vector3.One*size;
        }
    }
}
