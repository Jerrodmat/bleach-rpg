using Godot;
namespace Adventure;

/// <summary>One cached headshot per form. Only redraw the portrait when equipment changes.</summary>
internal sealed partial class SoulIcon : SubViewport
{
    readonly Node3D mount=new();
    readonly Camera3D camera=new(){Projection=Camera3D.ProjectionType.Orthogonal,Current=true};
    Look? previous;
    int previousRoute=-1;
    Actor? figure;
    public override void _Ready(){
        // Cached portraits render once, so the first frame must use the new camera and pose.
        PhysicsInterpolationMode=PhysicsInterpolationModeEnum.Off;
        OwnWorld3D=true;TransparentBg=true;Size=new(192,192);Msaa3D=Msaa.Msaa4X;
        RenderTargetUpdateMode=UpdateMode.Disabled;
        AddChild(camera);AddChild(mount);
    }
    public Texture2D Render(int route,Look style){
        if(previous==style&&previousRoute==route)return GetTexture();
        if(figure!=null){mount.RemoveChild(figure.Root);figure.Root.QueueFree();}
        previous=style;previousRoute=route;
        figure=new Actor(mount,route,"",look:style);
        figure.Root.Rotation=new(0,Mathf.Pi+.21f,0);
        figure.Rig.WeaponSocket.Hide();
        // Keep the eyes close to the centre even when a knot or horns need extra space.
        var pivot=figure.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot").GlobalPosition;
        bool tall=style.Hair is 1 or 4 or 8 or 10 || route==5;
        camera.Size=route==3 ? .805f : tall ? .498f : .436f;
        camera.Position=new(pivot.X+.011f,pivot.Y+(route==3 ? .033f : tall ? .025f : .004f),4);
        RenderTargetUpdateMode=UpdateMode.Once;
        return GetTexture();
    }
    public static TextureRect Badge(Texture2D tex,float size,Color accent){
        var paint=new ShaderMaterial{Shader=GD.Load<Shader>("res://shaders/soul_icon.gdshader")};
        paint.SetShaderParameter("tone",accent);
        return new TextureRect{ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,Texture=tex,Size=Vector2.One*size,
            MouseFilter=Control.MouseFilterEnum.Ignore,Material=paint};
    }
}
