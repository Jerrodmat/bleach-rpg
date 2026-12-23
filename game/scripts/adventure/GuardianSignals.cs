using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    // Same local axes, half-extents and lane spacing as GuardianAttack.Hits.
    readonly Shader guardianWarning = new(){ Code = """
        shader_type spatial;
        render_mode unshaded, cull_disabled, depth_draw_never;
        uniform int shape;
        uniform float width;
        uniform float depth;
        uniform float spacing;
        uniform float progress;
        uniform vec3 accent : source_color;
        varying vec2 point;
        void vertex(){ point=VERTEX.xz; }
        void fragment(){
            vec2 p=abs(point);
            float across=p.x;
            float along=p.y;
            if(shape==0){ across=length(p); along=0.; }
            if(shape==2) across=min(p.x,abs(p.x-spacing));
            if(shape==3){ across=min(p.x,p.y); along=max(p.x,p.y); }
            float d=across-width;
            if(shape!=0) d=max(d,along-depth);
            if(d>0.) discard;
            float edge=smoothstep(-.13,-.04,d);
            float clock=1.-smoothstep(.025,.105,abs(across-width*progress));
            float stripe=1.-smoothstep(.15,.25,fract((point.x+point.y)*1.6));
            float flash=max(edge,clock);
            ALBEDO=mix(vec3(.96,.045,.018),accent,flash);
            ALPHA=min(.98,.23+.23*progress+.065*stripe+.68*flash);
        }
        """ };

    Color GuardianAccent => new(j.Realm switch { 0=>"65e4ff", 1=>"ffc6ff", _=>"ffcf75" });

    void PaintGuardianStrike(Foe f)
    {
        var attack = f.AttackPlan;
        var paint = new ShaderMaterial { Shader=guardianWarning };
        paint.SetShaderParameter("shape",(int)attack.Shape);
        paint.SetShaderParameter("width",attack.Width);
        paint.SetShaderParameter("depth",attack.Depth);
        paint.SetShaderParameter("spacing",GuardianAttack.Spacing);
        paint.SetShaderParameter("accent",GuardianAccent);
        float halfWidth = attack.Shape switch {
            GuardianShape.Parallel => GuardianAttack.Spacing+attack.Width,
            GuardianShape.Cross => attack.Depth,
            _ => attack.Width
        };
        f.Warning = new MeshInstance3D {
            Mesh = new PlaneMesh { Size = new Vector2(halfWidth,Mathf.Max(attack.Depth,attack.Width))*2 },
            Position = f.Mark+Vector3.Up*.08f, Rotation = Vector3.Up*Facing(f.StrikeAxis),
            MaterialOverride = paint, CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        };
        worldActors.AddChild(f.Warning);
    }

    void GuardianStrikeImpact(Foe f)
    {
        var attack = f.AttackPlan;
        Color color = GuardianAccent;
        var side = f.StrikeAxis.Cross(Vector3.Up);
        void Line(Vector3 center, Vector3 direction, float size) =>
            Beam(center-direction*attack.Depth,center+direction*attack.Depth,color,size);
        switch (attack.Shape)
        {
            case GuardianShape.Parallel:
                for (int i=-1;i<=1;i++) Line(f.Mark+side*i*GuardianAttack.Spacing,f.StrikeAxis,.18f);
                break;
            case GuardianShape.Lane:
                Line(f.Mark,f.StrikeAxis,attack.Move==GuardianMove.Cero ? .94f : .2f);
                break;
            case GuardianShape.Cross:
                Line(f.Mark,side,.32f);
                Line(f.Mark,f.StrikeAxis,.32f);
                break;
            case GuardianShape.Disc:
                Pulse(f.Mark,attack.Width*.5f,color,.2f);
                if (attack.Move==GuardianMove.Rain)
                    for (int i=0;i<8;i++)
                    {
                        var p = f.Mark + side.Rotated(Vector3.Up,i*Mathf.Pi/4)*1.9f;
                        Beam(p+Vector3.Up*6,p-Vector3.Up,color,.13f);
                    }
                break;
        }
        audio.Play(attack.Move==GuardianMove.Cero ? AnimeSfxKind.BeamRoar :
            j.Realm==1 ? AnimeSfxKind.SwordSlash : AnimeSfxKind.HitImpact,.95f,-6);
    }
}
