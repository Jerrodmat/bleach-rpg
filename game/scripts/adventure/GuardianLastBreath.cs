using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // These are the real three bells, eight seal blades or three mask
    // singers, as posed at the accepted final contact. Not target guesses.
    internal Vector3[] GuardianFallingMarks()
    {
        var marks=new Vector3[ornaments.Length];
        for(int i=0;i<marks.Length;i++)marks[i]=ornaments[i].Position*Root.Scale;
        return marks;
    }
}

public partial class Expedition
{
    bool guardianLastBreathEnabled=OS.GetCmdlineUserArgs().Contains("guardian-last-breath");
    Shader? guardianLastBreathShader;
    const float GuardianLastBreathDuration=.72f;

    bool GuardianLastBreathEligible(Foe f)=>
        guardianLastBreathEnabled&&cinematic&&!Online&&!OnlineBusy&&!duel&&!inDojo&&
        !PartyJoined&&PartyMembers.Count<=1&&!j.OpeningActive&&f.Boss&&!f.IsRaid&&
        f.ContractKind<0&&f.WorldId==7&&f.Hp<=0&&!foes.Contains(f)&&
        f.A.Root.IsInsideTree()&&f.A.Root.GetParent()==worldActors;

    // Called after the existing accepted lethal hit, target removal, tag
    // hide and warning/art cleanup. The original immediate journey reward
    // stays in that call stack; neither the actor nor the shard node can hit,
    // be targeted, block motion or delay a crossing.
    void GuardianLastBreath(Foe f)
    {
        var root=f.A.Root;
        var pose=root.Rotation;
        var scale=root.Scale;
        var marks=f.A.GuardianFallingMarks();
        int realm=j.Realm;
        var direction=(root.Basis.Inverse()*Flat(f.A.Pos-body.Position)).Normalized();
        float side=direction.X<0?-1:1;
        var fall=root.CreateTween();
        // A brief readable bowed silhouette rather than a single fast
        // uniform shrink. The old .23-second retirement remains intact.
        fall.SetParallel(true);
        fall.TweenProperty(root,"rotation",pose+new Vector3(realm==2?.22f:.16f,0,.095f*side),.15f)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        fall.TweenProperty(root,"scale",scale*.94f,.15f)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        fall.Chain().TweenProperty(root,"scale",Vector3.One*.01f,.23f)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        fall.Chain().TweenCallback(Callable.From(root.QueueFree));

        guardianLastBreathShader??=new Shader{Code="""
            shader_type spatial;
            render_mode unshaded,cull_disabled,depth_draw_never;
            uniform float phase=0.;
            varying float born;
            void vertex(){
                born=UV.x;
                float p=clamp((phase-born)/max(.01,1.-born),0.,1.);
                float rise=smoothstep(0.,1.,p);
                VERTEX+=vec3(cos(UV2.x)*UV2.y*rise,UV.y*rise,sin(UV2.x)*UV2.y*rise);
            }
            void fragment(){
                float fade=smoothstep(born,born+.09,phase)*(1.-smoothstep(.57,1.,phase));
                ALBEDO=COLOR.rgb;
                EMISSION=COLOR.rgb*.14*fade;
                ALPHA=COLOR.a*fade;
            }
            """};
        using var tool=new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        var ink=new Color(.046f,.022f,.062f,.86f);
        var light=realm switch{0=>new Color("ffd399"),1=>new Color("e4a9ff"),_=>new Color("a6fff1")};
        var mid=realm switch{0=>new Color("d99450"),1=>new Color("9562c9"),_=>new Color("4aa8ad")};
        light.A=.84f;mid.A=.72f;

        // Native geometry is an authored broken emblem and narrow drifting
        // ink splinters, not a substitute enemy model or full-screen flash.
        void Tri(Vector3 a,Vector3 b,Vector3 c,Color tint,float born,float angle,float rise,float drift)
        {
            tool.SetColor(tint);tool.SetUV(new(born,rise));tool.SetUV2(new(angle,drift));
            tool.AddVertex(a);tool.AddVertex(b);tool.AddVertex(c);
        }
        void Ribbon(Vector3 a,Vector3 b,float width,Color tint,float born,float angle,float rise,float drift)
        {
            var delta=b-a;
            var across=delta.Cross(Vector3.Back).Normalized()*width;
            if(across.LengthSquared()<.00001f)across=Vector3.Right*width;
            Tri(a-across,b-across,b+across,tint,born,angle,rise,drift);
            Tri(a-across,b+across,a+across,tint,born,angle,rise,drift);
        }
        float size=Mathf.Max(scale.X,scale.Y);
        for(int k=0;k<marks.Length;k++)
        {
            var at=marks[k];
            float angle=(k+.25f)*Mathf.Tau/marks.Length;
            float born=.045f+.017f*(k%4),drift=.34f+.08f*(k%3),rise=1.05f+.19f*(k%3);
            float r=.175f*size;
            if(realm==0)
            {
                // Bell mouth: a split arch and two detached clappers.
                Vector3 P(float a)=>at+new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r*1.45f,-.06f);
                for(int i=0;i<6;i++)
                {
                    float a=.31f+i*.39f;
                    Ribbon(P(a),P(a+.31f),.022f*size,i is 1 or 4?light:mid,born,angle,rise,drift);
                }
                Ribbon(at+new Vector3(-r,-r*.72f,-.07f),at+new Vector3(-r*.10f,-r*.72f,-.07f),.025f*size,light,born,angle,rise,drift);
                Ribbon(at+new Vector3(r*.10f,-r*.72f,-.07f),at+new Vector3(r,-r*.72f,-.07f),.025f*size,mid,born+.03f,angle+.3f,rise,drift);
            }
            else if(realm==1)
            {
                // Severed seal blades: separate two angular metal strips.
                var v=new Vector3(Mathf.Sin(angle),Mathf.Cos(angle),0);
                var n=new Vector3(v.Y,-v.X,0);
                Tri(at-v*r,at-v*r*.13f+n*r*.28f,at-v*r*.13f-n*r*.28f,mid,born,angle,rise,drift);
                Tri(at+v*r*1.35f,at+v*r*.11f-n*r*.19f,at+v*r*.11f+n*r*.19f,light,born+.04f,angle+.2f,rise+.2f,drift);
                Ribbon(at+v*r*.23f,at+v*r*.99f,.015f*size,ink,born+.04f,angle+.2f,rise+.2f,drift);
            }
            else
            {
                // Cracked paired cheek planes, central gap remains open.
                foreach(int s in new[]{-1,1})
                {
                    var a=at+new Vector3(s*r*.12f,r*.89f,-.06f);
                    var b=at+new Vector3(s*r*1.14f,r*.36f,-.06f);
                    var c=at+new Vector3(s*r*.76f,-r*.68f,-.06f);
                    var d=at+new Vector3(s*r*.16f,-r*.29f,-.06f);
                    Tri(a,b,d,light,born,angle+s*.32f,rise,drift);
                    Tri(d,b,c,mid,born,angle+s*.32f,rise,drift);
                    Ribbon(a,d,.016f*size,ink,born,angle+s*.32f,rise,drift);
                }
            }
        }
        for(int i=0;i<36;i++)
        {
            // All shards originate close to the now-defeated body. The
            // modest drift and rise have a conservative explicit cull box.
            float a=i*2.399963f;
            float rad=(.17f+.105f*(i%7))*size;
            var across=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            var origin=across*rad+Vector3.Up*(.42f+.083f*i)*size;
            var tangent=across.Cross(Vector3.Up);
            float h=(.12f+.025f*(i%5))*size,w=(.019f+.006f*(i%3))*size;
            Tri(origin-tangent*w,origin+tangent*w,origin+Vector3.Up*h+across*h*.37f,
                i%5==0?light:i%3==0?mid:ink,.12f+.013f*(i%11),a,.72f+.035f*i,.35f+.026f*(i%9));
        }
        var mesh=tool.Commit();
        var mat=new ShaderMaterial{Shader=guardianLastBreathShader};mat.SetShaderParameter("phase",0f);
        var fx=new MeshInstance3D{Name="Guardian_LastBreath",Mesh=mesh,MaterialOverride=mat,
            Position=root.Position,Rotation=new Vector3(0,pose.Y,0),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb=mesh.GetAabb().Grow(2.2f)};
        worldActors.AddChild(fx);
        var fade=fx.CreateTween();
        fade.TweenMethod(Callable.From<float>(phase=>mat.SetShaderParameter("phase",phase)),0f,1f,GuardianLastBreathDuration);
        fade.TweenCallback(Callable.From(fx.QueueFree));
    }
}
