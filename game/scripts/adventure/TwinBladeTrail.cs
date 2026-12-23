using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // The actual right blade may be revealed before the independent left
    // grip is ready. Follow the visible authored right blade in that case,
    // and suppress a phantom long sealed-blade streak during the fold.
    internal bool PairedBladeTraceVisible=>(HasPairedBladeMount||Visual.IsReforgedBankai)&&weapon.IsVisibleInTree();
    internal Node3D? PairedTrailPart=>twinWeapon;

    internal bool TryPairedBladeTrail(out Vector3 rightHilt,out Vector3 rightTip,
        out Vector3 leftHilt,out Vector3 leftTip,out bool leftVisible)
    {
        rightHilt=rightTip=leftHilt=leftTip=Vector3.Zero;
        leftVisible=false;
        if(!PairedBladeTraceVisible||Ending)return false;

        // These are the *actual* Forge stroke endpoints for the visible
        // paired blade meshes, in their respective joint spaces, not the
        // old shared katana length or a second gameplay hit trace.
        Vector3 rh,rt,lh,lt;
        if(Visual.IsReforgedBankai)
        {
            rightHilt=weapon.ToGlobal(new Vector3(0,.15f,0));
            rightTip=weapon.ToGlobal(new Vector3(0,1.79f,.30f));
            return true; // combined blade, no secondary trail or hit
        }
        if(Visual.IsTrueTwin)
        {
            rh=new(0,.12f,0);rt=new(0,1.73f,.20f);
            lh=new(0,.13f,0);lt=new(0,.89f,.16f);
        }
        else if(Visual.Equipped?.Name=="Shadow Play")
        {
            rh=lh=new(0,.165f,0);
            rt=new(0,1.54f,.486f);lt=new(0,1.54f*.77f,.486f*.82f);
        }
        else if(Visual.Equipped?.Name=="Twin Rivers")
        {
            rh=lh=new(0,.16f,0);
            rt=lt=new(0,1.47f,.18f);
        }
        else return false;
        rightHilt=weapon.ToGlobal(rh);rightTip=weapon.ToGlobal(rt);
        leftVisible=TwinVisible&&twinWeapon!.IsVisibleInTree();
        if(leftVisible)
        {
            leftHilt=twinWeapon!.ToGlobal(lh);leftTip=twinWeapon.ToGlobal(lt);
        }
        return true;
    }
}
