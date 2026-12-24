using Godot;
using System;

namespace Adventure;

// Only a presentation lease on ordinary field enemy idle names. Combat text
// and the native Label3D visibility/targeting relationship remain untouched.
internal readonly record struct NameplateHudBounds(Rect2 Player,Rect2 Center,Rect2 Objective)
{
    private static float Clearance(Rect2 label,Rect2 panel)
    {
        if(panel.Size.X<=0||panel.Size.Y<=0)return 1;
        float gap=Mathf.Max(Mathf.Max(panel.Position.X-label.End.X,label.Position.X-panel.End.X),
            Mathf.Max(panel.Position.Y-label.End.Y,label.Position.Y-panel.End.Y));
        return Mathf.Clamp(gap/12,0,1);
    }
    internal float Opacity(Rect2 label)=>Mathf.Min(Clearance(label,Player),
        Mathf.Min(Clearance(label,Center),Clearance(label,Objective)));
}

internal readonly record struct IdleNameplatePlan(float PixelSize,float Opacity,Rect2 Bounds)
{
    // unitsPerPixel is projected screen logical pixels per native font pixel
    // at the original world-space pixel size, including the actor's scale.
    internal static IdleNameplatePlan Read(Vector2 center,Vector2 extent,float unitsPerPixel,
        float baseSize,bool focused,NameplateHudBounds hud)
    {
        if(!float.IsFinite(center.X+center.Y+extent.X+extent.Y+unitsPerPixel)||
            extent.X<=0||extent.Y<=0||unitsPerPixel<=0)return new(baseSize,1,default);
        float goal=focused?30:26; // Full padded bounds: ~15/13 logical glyph pixels.
        float ideal=Mathf.Min(1,goal/(extent.Y*unitsPerPixel));
        // Discrete size steps keep Label3D mesh regeneration bounded during
        // ordinary camera motion. Never upscale distant labels.
        float ratio=Mathf.Max(1/64f,Mathf.Floor(ideal*64)/64f);
        Vector2 screen=extent*unitsPerPixel*ratio;
        Rect2 bounds=new(center-screen*.5f,screen);
        return new(baseSize*ratio,hud.Opacity(bounds),bounds);
    }
}

public partial class AdventureHud
{
    internal NameplateHudBounds FieldNameplateBounds(Vector2 viewport)
    {
        float scale=HudScale(viewport);
        float w=viewport.X/scale,h=viewport.Y/scale;
        float left=207,rightWidth=378,right=0;
        if(CompactAt(viewport))
        {
            var p=BuildCompactField(viewport);left=Mathf.Max(105,p.PlayerDetail.End.Y);
            rightWidth=w-p.Quest.Position.X+6;right=p.Quest.End.Y+6;
        }
        else if(Tracked!=null)
        {
            int instructions=MeasuredLines(Objective,316,15).Length;
            int context=MeasuredLines(Fighting?"":Stakes,316,14).Length;
            right=22+76+(context>0?context*19+9:0)+instructions*22+(Stakes.Length>0?25:0)+29+6;
        }
        else if(QuestTitle.Length>0||Objective.Length>0)
        {right=22+41+MeasuredLines(Objective,266,15).Length*21+6;}
        // These are the existing DrawPlayer/DrawLocation/DrawQuest regions.
        // The open scene is not occupied by a second UI layer.
        float center=TargetName.Length>0?(FieldNotice.Length>0?133:108):FieldNotice.Length>0?84:57;
        return new(new Rect2(0,0,Mathf.Min(423,w*.5f),Mathf.Min(left+6,h)),
            new Rect2(w*.5f-180,0,360,center),
            new Rect2(w-rightWidth,0,rightWidth,Mathf.Min(right,h)));
    }
}

public partial class Expedition
{
    private static readonly bool FieldNameplatesEnabled=Array.IndexOf(OS.GetCmdlineUserArgs(),"--field-nameplate-clarity")>=0;
    sealed partial class Foe
    {
        public bool IdleNameplateLease;
        public float IdleNameplateBaseSize,IdleNameplateFillAlpha,IdleNameplateOutlineAlpha;
        public string IdleNameplateMeasuredText="";
        public Vector2 IdleNameplateExtent;
    }
    static void RestoreIdleNameplate(Foe f)
    {
        if(!f.IdleNameplateLease)return;
        var tag=f.A.Tag;
        tag.PixelSize=f.IdleNameplateBaseSize;
        tag.Modulate=new Color(tag.Modulate,f.IdleNameplateFillAlpha);
        tag.OutlineModulate=new Color(tag.OutlineModulate,f.IdleNameplateOutlineAlpha);
        f.IdleNameplateLease=false;
    }
    bool IsIdleFieldName(Foe f)=>f.Hp>0&&!f.Heavyweight&&!f.FieldGuard&&
        f.ContractKind<0&&!Friendly(f)&&EnemyProgress.Role(f.WorldId)!=EnemyRole.None&&
        f.InvasionRole==RiftPhase.Quiet&&f.Windup<=0&&f!=practice&&
        f.A.Tag.IsVisibleInTree()&&f.A.Tag.Text==EnemyName(f)&&f.A.Tag.Text==FoeName(f);

    private void UpdateFieldNameplates()
    {
        // Disabled by default until the exact GPU screenshot gate is met. No
        // behavior or settings file change; the flag is for private A/B only.
        if(!FieldNameplatesEnabled)return;
        ApplyFieldNameplates();
    }
    private void ApplyFieldNameplates()
    {
        bool eligible=hud.Visible&&!duel&&!j.OpeningActive&&!inDojo&&!hud.Sensing&&
            !Participating&&!WarActive&&!RaidActive&&!ContractActive&&!hud.GuardianEncounter&&panel==null;
        var viewport=camera.GetViewport().GetVisibleRect().Size;
        if(viewport.X<=0||viewport.Y<=0)eligible=false;
        float hudScale=eligible?AdventureHud.HudScale(viewport):1;
        NameplateHudBounds? reserved=null;
        foreach(var f in foes)
        {
            if(!eligible||!IsIdleFieldName(f)){RestoreIdleNameplate(f);continue;}
            var tag=f.A.Tag;var point=tag.GlobalPosition;
            if(camera.IsPositionBehind(point)){RestoreIdleNameplate(f);continue;}
            if(!f.IdleNameplateLease)
            {
                f.IdleNameplateLease=true;f.IdleNameplateBaseSize=tag.PixelSize;
                f.IdleNameplateFillAlpha=tag.Modulate.A;f.IdleNameplateOutlineAlpha=tag.OutlineModulate.A;
            }
            if(f.IdleNameplateMeasuredText!=tag.Text)
            {
                var font=tag.Font??ThemeDB.FallbackFont;
                f.IdleNameplateMeasuredText=tag.Text;
                float pad=2*tag.OutlineSize+2;
                f.IdleNameplateExtent=new(font.GetStringSize(tag.Text,fontSize:tag.FontSize).X+pad,
                    font.GetHeight(tag.FontSize)+pad);
            }
            // Actual billboard plane camera right/up projections include the
            // inherited actor scale. Conservative max keeps both axes bounded.
            var basis=camera.GlobalTransform.Basis;
            var scale=tag.GlobalTransform.Basis.Scale;
            float worldSize=f.IdleNameplateBaseSize*Mathf.Max(Mathf.Abs(scale.X),Mathf.Abs(scale.Y));
            var center=camera.UnprojectPosition(point);
            float units=Mathf.Max((camera.UnprojectPosition(point+basis.X.Normalized()*worldSize)-center).Length(),
                (camera.UnprojectPosition(point+basis.Y.Normalized()*worldSize)-center).Length())/hudScale;
            if(reserved==null)reserved=hud.FieldNameplateBounds(viewport);
            var plan=IdleNameplatePlan.Read(center/hudScale,f.IdleNameplateExtent,units,
                f.IdleNameplateBaseSize,f==focus,reserved.Value);
            // Do not change Visible: native FocusLockCue and OrbitVisibility
            // continue to use that actual world-state presentation authority.
            if(!Mathf.IsEqualApprox(tag.PixelSize,plan.PixelSize))tag.PixelSize=plan.PixelSize;
            float fill=f.IdleNameplateFillAlpha*plan.Opacity,outline=f.IdleNameplateOutlineAlpha*plan.Opacity;
            if(!Mathf.IsEqualApprox(tag.Modulate.A,fill))tag.Modulate=new Color(tag.Modulate,fill);
            if(!Mathf.IsEqualApprox(tag.OutlineModulate.A,outline))tag.OutlineModulate=new Color(tag.OutlineModulate,outline);
        }
    }
}
