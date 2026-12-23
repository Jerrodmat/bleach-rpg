using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    internal bool BowString(Node part) => part==strings[0] || part==strings[1];
}

internal sealed partial class ReleaseRegalia
{
    readonly List<(MeshInstance3D Mesh,uint Layers)> sealedParts=[];
    bool wasVisible, replaced, sealedVisible;
    // Keep the original grip, string solver, sword trace and scabbard alive.
    // The pose code changes Visible as it draws the sword, so mask render
    // layers for just those original mesh surfaces until the cast folds.
    void ReplaceWeapon()
    {
        var socket=actor.Rig.WeaponSocket;
        wasVisible=socket.Visible;
        replaced=true;
        socket.Show();
        void Mask(Node n)
        {
            if(n is MeshInstance3D mesh && !actor.BowString(n))
            {
                sealedParts.Add((mesh,mesh.Layers));
                mesh.Layers=0;
            }
            foreach(var child in n.GetChildren())Mask(child);
        }
        foreach(var n in socket.GetChildren())
            if(!n.IsQueuedForDeletion())Mask(n);
    }

    void ShowSealed(bool visible)
    {
        if(sealedVisible==visible)return;
        sealedVisible=visible;
        foreach(var (mesh,layers) in sealedParts)
            mesh.Layers=visible?layers:0;
    }

    void RestoreWeapon()
    {
        if(!replaced)return;
        replaced=false;
        if(GodotObject.IsInstanceValid(actor.Rig.WeaponSocket))actor.Rig.WeaponSocket.Visible=wasVisible;
        foreach(var (mesh,layers) in sealedParts)
            if(GodotObject.IsInstanceValid(mesh))mesh.Layers=layers;
        sealedParts.Clear();
    }

    enum MotionKind { Float, Flap, Spin, Coil, Rise, Tail, Shield, Orbit, Crown, Drift }
    readonly List<(Node3D Model,Vector3 Anchor,MotionKind Motion,int Side)> ornaments=[];

    void Attach(Forge forge,Vector3 position,MotionKind motion,int side=1)
        => ornaments.Add((forge.Mount(root),position,motion,side));

    void MoveOrnaments(float open,float speed)
    {
        float t=clock;
        foreach(var (part,anchor,kind,s) in ornaments)
        {
            float fold=1-open, beat=Mathf.Sin(t*2.89f+s*.18f);
            var p=anchor;
            var angles=Vector3.Zero;
            var scale=Vector3.One*open;
            switch(kind)
            {
                case MotionKind.Float:
                    p.Y+=.069f*beat-.29f*fold;
                    angles.Z=s*(.064f*beat+.55f*fold);
                    break;
                case MotionKind.Flap:
                    angles.Y=-s*(.21f+.18f*beat+.36f*speed+1.24f*fold);
                    angles.Z=s*(.082f*beat-.67f*fold);
                    p.Y+=.04f*beat;
                    break;
                case MotionKind.Spin:
                    angles.Z=s*(t*.74f+1.21f*fold);
                    break;
                case MotionKind.Coil:
                    angles.Y=s*(.54f*Mathf.Sin(t*1.86f)+fold*1.7f);
                    angles.X=.17f*beat;
                    p.Y+=.074f*Mathf.Cos(t*2.13f);
                    break;
                case MotionKind.Rise:
                    scale.Y*=Mathf.Max(.03f,open);
                    p.Y+=.052f*beat-.43f*fold;
                    break;
                case MotionKind.Tail:
                    angles.Y=s*(.34f*Mathf.Sin(3.8f*t)+.11f*Mathf.Sin(5.1f*t));
                    angles.X=.14f*beat-.16f*speed-.52f*fold;
                    break;
                case MotionKind.Shield:
                    angles.Y=-s*(.14f+.09f*beat+.98f*fold);
                    p.X*=open;
                    p.Z+=.044f*beat;
                    break;
                case MotionKind.Orbit:
                    angles.Y=s*(1.14f*t+fold*2.27f);
                    p=anchor.Rotated(Vector3.Up,angles.Y);
                    p.Y+=.078f*beat;
                    break;
                case MotionKind.Crown:
                    angles.Y=s*(.48f*t+1.57f*fold);
                    p.Y+=.052f*beat-.28f*fold;
                    break;
                case MotionKind.Drift:
                    p+=new Vector3(.13f*Mathf.Cos(t*1.71f),.094f*beat,.13f*speed);
                    angles.Z=s*(.19f*Mathf.Cos(t*2.28f)+.68f*fold);
                    break;
            }
            part.Position=p;
            part.Rotation=angles;
            part.Scale=scale;
        }
    }
}
