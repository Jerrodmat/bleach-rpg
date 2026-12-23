using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // The secondary blade has an actual articulated left-palm socket.
    // It is owned by this manifestation and explicitly freed on fold,
    // replacement and disposal; no duplicate permanent weapon children.
    Node3D? twinWeapon;
    internal bool TwinVisible => GodotObject.IsInstanceValid(twinWeapon) && twinWeapon!.Visible;
    void ClearTwinWeapon()
    {
        if(GodotObject.IsInstanceValid(twinWeapon))
        {
            twinWeapon!.Hide();
            twinWeapon.QueueFree();
            twinWeapon.GetParent()?.RemoveChild(twinWeapon);
        }
        twinWeapon=null;
    }

    void UpdateTwinWeapon()
    {
        if(!GodotObject.IsInstanceValid(twinWeapon))return;
        twinWeapon!.Visible=weapon.Visible && actor.TwinGripReady;
        twinWeapon.Scale=weapon.Scale;
    }

    void NightArcTwinBlades(Forge right)
    {
        // Original refashioned twin-Zangetsu silhouettes: the long angular
        // dark blade has a TRUE geometric opening, the companion is short.
        // Both use the existing visual grips; no additional gameplay trace.
        var dark=new Color(Visual.IsDemiHollow?"c0c3c8":"171b24");
        var steel=new Color(Visual.IsDemiHollow?"e4e2db":"464d59");
        var rim=new Color(Visual.IsDemiHollow?"fff9ee":"d4d8de");
        var wrap=new Color("eeeae1");
        CanonGrip(right,.29f,new Color("171b24"),wrap);
        if(Visual.IsDemiHollow)DemiAnatomy();
        // Solid heel, then two narrow rails surrounding an open channel.
        right.Stroke(new(0,.12f,0),new(0,.45f,0),.085f,.175f,dark,steel,Vector3.Right);
        right.Stroke(new(0,.45f,-.11f),new(0,.71f,-.21f),.10f,.068f,dark,steel,Vector3.Right);
        right.Stroke(new(0,.71f,-.21f),new(0,1.34f,-.19f),.068f,.075f,dark,rim,Vector3.Right);
        right.Stroke(new(0,.45f,.11f),new(0,.79f,.25f),.10f,.095f,dark,steel,Vector3.Right);
        right.Stroke(new(0,.79f,.25f),new(0,1.35f,.21f),.095f,.084f,dark,rim,Vector3.Right);
        // The upper facets close the cutout without filling its middle.
        right.Stroke(new(0,1.34f,-.19f),new(0,1.53f,.02f),.075f,.12f,dark,steel,Vector3.Right);
        right.Stroke(new(0,1.35f,.21f),new(0,1.53f,.02f),.084f,.12f,dark,rim,Vector3.Right);
        right.Stroke(new(0,1.53f,.02f),new(0,1.73f,.20f),.12f,0,steel,rim,Vector3.Right);
        right.Stroke(new(0,.79f,.33f),new(0,1.35f,.294f),.017f,.017f,rim,rim,Vector3.Right);
        right.Stroke(new(0,1.35f,.294f),new(0,1.73f,.20f),.017f,0,rim,rim,Vector3.Right);

        if(actor.TwinBladeSocket is not {} socket)return;
        var left=new Forge();
        // The short companion retains its dark steel, including transformed state.
        dark=new Color("171b24");steel=new Color("464d59");rim=new Color("d4d8de");
        CanonGrip(left,.20f,dark,wrap);
        left.Stroke(new(0,.13f,0),new(0,.37f,-.015f),.053f,.108f,dark,steel,Vector3.Right);
        left.Stroke(new(0,.37f,-.015f),new(0,.69f,.045f),.108f,.088f,dark,steel,Vector3.Right);
        left.Stroke(new(0,.69f,.045f),new(0,.89f,.16f),.088f,0,steel,rim,Vector3.Right);
        left.Stroke(new(0,.37f,.083f),new(0,.69f,.127f),.018f,.016f,rim,rim,Vector3.Right);
        left.Stroke(new(0,.69f,.127f),new(0,.89f,.16f),.016f,0,rim,rim,Vector3.Right);
        twinWeapon=left.Mount(socket);
        twinWeapon.Name="Canon_Zangetsu_TrueTwin_Left";
    }
}
