using Godot;
namespace Adventure;

public partial class AdventureHud
{
    // A presentation of two existing controller-resolved hints only. The same
    // row stays reserved and all other instructions keep their normal priority.
    static readonly bool DefenseReadoutEnabled = OS.GetCmdlineUserArgs().Contains("defense-readout");
    const string DefenseResource = "res://scenes/ui/defense_readout.tscn";
    Control? defenseReadout;
    bool defenseLoadAttempted;

    void SyncDefenseReadout()
    {
        if (!DefenseReadoutEnabled) return;
        bool ring = CombatHint == "Move inside the ring";
        bool show = !Directing && (ring || CombatHint == "Dodge or parry");
        if (!defenseLoadAttempted)
        {
            defenseLoadAttempted = true;
            if (ResourceLoader.Exists(DefenseResource))
            {
                var candidate = GD.Load<PackedScene>(DefenseResource)?.Instantiate();
                if (candidate is Control control && control.GetNodeOrNull<Control>("Avoid") != null &&
                    control.GetNodeOrNull<Control>("Center") != null)
                {
                    defenseReadout = control;
                    _canvas.AddChild(control);
                }
                else candidate?.Free();
            }
        }
        if (defenseReadout == null) return; // Existing ribbon is the fallback.
        defenseReadout.Visible = show;
        if (!show) return;
        defenseReadout.Position = new(Mathf.Round((_width - defenseReadout.Size.X) / 2), Mathf.Round(_height - 147));
        defenseReadout.GetNode<Control>("Avoid").Visible = !ring;
        defenseReadout.GetNode<Control>("Center").Visible = ring;
    }
}
