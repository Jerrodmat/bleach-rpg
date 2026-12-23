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
        uniform float release_beat = 0.;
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
            // The ink lip never moves: it is the authoritative danger boundary.
            // Keep danger orange even for cyan/violet realm motifs. During the
            // actual strike-animation lead, a single warm ivory band widens inward.
            float edge=smoothstep(-.15,-.04,d);
            float lip=smoothstep(-.052,-.012,d);
            float clock=1.-smoothstep(.025,.105,abs(across-width*progress));
            float stripe=1.-smoothstep(.15,.25,fract((point.x+point.y)*1.6));
            float final_band=smoothstep(-mix(.12,.30,release_beat),-.055,d)*release_beat;
            vec3 ink=mix(vec3(.73,.035,.018),vec3(1.,.31,.065),edge);
            ink=mix(ink,accent,.64*clock);
            ink=mix(ink,vec3(1.,.91,.63),final_band);
            ALBEDO=mix(ink,vec3(.08,.014,.012),.85*lip);
            ALPHA=min(.98,.23+.19*progress+.075*stripe+.56*edge+.30*clock+.12*release_beat);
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

    // One small owned note of the Warden's committed art, gold while it
    // can still be broken before locking, violet once the old lock is live.
    // No collision, new ability damage or independent timer.
    void PrimeWardenSealMark(Foe f)
    {
        f.SealMark?.QueueFree();
        f.SealMark=new MeshInstance3D
        {
            Name="WardenSeal_Priming",Position=new(-.68f,2.28f,0),
            Mesh=new TorusMesh{InnerRadius=.30f,OuterRadius=.45f,Rings=4,RingSegments=6},
            RotationDegrees=new(90,0,45),
            MaterialOverride=Glow(new("ffd68e")),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        };
        f.A.Root.AddChild(f.SealMark);
    }

    void TickWardenSealMark(Foe f)
    {
        if(f.SealUntil<=time)
        {
            if(f.SealMark!=null||f.SealPrimingUntil>0)f.ClearSealTell();
            return;
        }
        if(f.SealPrimingUntil<=0)return;
        if(time>=f.SealPrimingUntil)
        {
            f.SealPrimingUntil=0;
            if(IsInstanceValid(f.SealMark))
            {
                f.SealMark!.Name="WardenSeal_Active";
                f.SealMark.Scale=Vector3.One;
                var mat=(StandardMaterial3D)f.SealMark.MaterialOverride;
                mat.AlbedoColor=mat.Emission=new Color("bf78ff");
            }
            audio.Play(AnimeSfxKind.KidoChime,.82f,-9);
        }
        else if(IsInstanceValid(f.SealMark))
            f.SealMark!.Scale=Vector3.One*(1+.12f*Mathf.Sin(time*15));
    }

    // One directional, non-colliding chevron outside the existing echo
    // danger disc. It points to the snapshotted bow, not the moving actor.
    void PaintTollEchoArrow(MeshInstance3D mark,Vector3 bow,float radius)
    {
        var axis=Flat(bow-mark.Position).Normalized();
        if(axis==Vector3.Zero)return;
        var side=axis.Cross(Vector3.Up);
        var mesh=new ImmediateMesh();
        var mat=Glow(new Color("a7f6d4"));
        mat.CullMode=BaseMaterial3D.CullModeEnum.Disabled;
        mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles,mat);
        Vector3 At(float distance,float across)=>axis*(radius+distance)+side*across+Vector3.Up*.025f;
        foreach(int sign in new[]{-1,1})
        {
            mesh.SurfaceAddVertex(At(.68f,0));
            mesh.SurfaceAddVertex(At(.12f,.34f*sign));
            mesh.SurfaceAddVertex(At(.28f,.34f*sign));
        }
        mesh.SurfaceEnd();
        mark.AddChild(new MeshInstance3D{Name="TollEcho_Advance",Mesh=mesh,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }

    // A short inward, four-point riposte stamp. Unlike red ground warnings,
    // this is a sparse gold/ivory glyph at the recovering guardian's own feet.
    // The caller only paints it after the existing damage-free exchange grants
    // OpenUntil. The normal HUD continues to show the exact remaining duration.
    void GuardianOpeningFlash(Foe f,bool parried)
    {
        var mesh=new ImmediateMesh();
        var material=Glow(new Color(parried?"fff2b5":"e4bc70"));
        material.CullMode=BaseMaterial3D.CullModeEnum.Disabled;
        mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles,material);
        for(int i=0;i<4;i++)
        {
            var axis=Vector3.Forward.Rotated(Vector3.Up,Mathf.Pi*i/2);
            var side=axis.Cross(Vector3.Up);
            var tip=axis*.86f;
            var notch=axis*1.15f;
            var left=axis*1.52f+side*.34f;
            var right=axis*1.52f-side*.34f;
            mesh.SurfaceAddVertex(tip);
            mesh.SurfaceAddVertex(left);
            mesh.SurfaceAddVertex(notch);
            mesh.SurfaceAddVertex(tip);
            mesh.SurfaceAddVertex(notch);
            mesh.SurfaceAddVertex(right);
        }
        mesh.SurfaceEnd();
        float size=j.Realm==2?1.58f:1.14f;
        var stamp=new MeshInstance3D{
            Mesh=mesh, Position=f.A.Pos+Vector3.Up*.16f,
            Scale=Vector3.One*(size*1.32f),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        };
        worldActors.AddChild(stamp);
        var tween=stamp.CreateTween();
        tween.TweenProperty(stamp,"scale",Vector3.One*(size*.86f),
            GuardianPresentationProgress.OpeningFlashDuration*.58f)
            .SetTrans(Tween.TransitionType.Quart).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(stamp,"scale",Vector3.One*.015f,
            GuardianPresentationProgress.OpeningFlashDuration*.42f)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(stamp.QueueFree));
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
                if(attack.Move==GuardianMove.Cero)GuardianCeroImpact(f);
                else Line(f.Mark,f.StrikeAxis,.2f);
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
        // A committed Quincy projectile discharge is not a body impact.
        // This is still the same one strike-presentation owner on a hit or
        // miss. Actual Hurt, warnings and other realm effects are untouched.
        if(!audio.PlayGuardianProjectile(attack.Move switch
            { GuardianMove.Arrow=>0,GuardianMove.Volley=>1,GuardianMove.Rain=>2,_=>-1 }))
            audio.Play(attack.Move==GuardianMove.Cero ? AnimeSfxKind.BeamRoar :
                j.Realm==1 ? AnimeSfxKind.SwordSlash : AnimeSfxKind.HitImpact,.95f,-6);
    }
}
