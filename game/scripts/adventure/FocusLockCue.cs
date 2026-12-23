using Godot;
using System;

namespace Adventure;

// Read-only, screen-space confirmation of the existing explicit target lock.
// An empty mark is not an unlocked target: the ordinary controller alone
// decides focus, range, attacks and loss of lock.
internal readonly record struct FocusLockMark(bool Visible,Vector2 Center,float Radius,bool Ally)
{
    internal Rect2 Bounds=>new(Center-Vector2.One*(Radius+3),Vector2.One*(Radius+3)*2);
}

public partial class Expedition
{
    static Vector3 FocusVisualAnchor(Foe f)=>f.A.Root.ToGlobal(new Vector3(0,
        Mathf.Max(.8f,f.A.Tag.Position.Y-.62f),0));

    void UpdateFocusLockMark()
    {
        hud.LockMark=default;
        if(duel || panel!=null || OnlineBusy || Participating || hud.Sensing || j.OpeningActive ||
            focus is not {Hp:>0} f || !f.A.Rig.VisualRoot.IsVisibleInTree() || !f.A.Tag.IsVisibleInTree())return;
        // Do not reveal a reflection hidden by camera orbit, a raid whose
        // nameplate is intentionally suppressed, or anything behind geometry.
        // This is one environment ray only while an explicit lock is visible;
        // it does not modify the target selected by Track/ToggleFocus.
        var anchor=FocusVisualAnchor(f);
        if(camera.IsPositionBehind(anchor))return;
        var viewport=camera.GetViewport().GetVisibleRect().Size;
        var mark=AdventureHud.ProjectLockMark(camera.UnprojectPosition(anchor),viewport,f.Heavyweight,
            f==allyFocus&&Friendly(f));
        if(!mark.Visible || camera.GlobalPosition.DistanceSquaredTo(anchor)<.001f)return;
        using var ray=PhysicsRayQueryParameters3D.Create(camera.GlobalPosition,anchor,1,[body.GetRid()]);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
        if(hit.Count==0)hud.LockMark=mark;
    }
}

public partial class AdventureHud
{
    internal FocusLockMark LockMark;

    internal static FocusLockMark ProjectLockMark(Vector2 projected,Vector2 viewport,bool heavy,bool ally)
    {
        if(viewport.X<=0||viewport.Y<=0||!float.IsFinite(projected.X+projected.Y))return default;
        float scale=HudScale(viewport);
        if(scale<=0)return default;
        Vector2 logical=viewport/scale,p=(projected/scale).Round();
        float radius=heavy?16:12;
        // Stay entirely in the central playfield. Do not add arrows at the
        // edges, fight the corner story/player panels, or obscure the action
        // cue and hotbar at the bottom. No off-screen or through-wall cue.
        var safe=new Rect2(340,145,Mathf.Max(0,logical.X-680),Mathf.Max(0,logical.Y-315));
        var mark=new FocusLockMark(true,p,radius,ally);
        var b=mark.Bounds;
        return safe.HasPoint(b.Position)&&safe.HasPoint(b.End)?mark:default;
    }

    private void DrawFocusLockMark()
    {
        if(!LockMark.Visible)return;
        Origin(LockMark.Center.X,LockMark.Center.Y);
        float r=LockMark.Radius;
        Color accent=LockMark.Ally?Spirit:Gold,shade=new Color(Ink,.85f);
        // Open diamond corner strokes: a tiny, dark-edged blade-lock seal,
        // not an opaque dot covering a face. Ally selection has a distinct
        // broken circular silhouette as well as the existing mint palette.
        if(LockMark.Ally)
        {
            for(int i=0;i<4;i++)
            {
                float a=i*Mathf.Pi/2-.36f,b=a+.72f;
                _canvas.DrawArc(Vector2.Zero,r,a,b,8,shade,4,true);
                _canvas.DrawArc(Vector2.Zero,r,a,b,8,accent,1.7f,true);
            }
        }
        else
        {
            for(int i=0;i<4;i++)
            {
                var n=Vector2.FromAngle(-Mathf.Pi/2+i*Mathf.Pi/2)*r;
                var tangent=n.Rotated(Mathf.Pi/2).Normalized()*(r*.48f);
                var inset=n*.62f;
                _canvas.DrawLine(n,inset+tangent,shade,4,true);
                _canvas.DrawLine(n,inset-tangent,shade,4,true);
                _canvas.DrawLine(n,inset+tangent,accent,1.7f,true);
                _canvas.DrawLine(n,inset-tangent,accent,1.7f,true);
            }
        }
    }
}
