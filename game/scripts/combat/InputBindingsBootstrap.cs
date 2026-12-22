using Godot;

namespace BleachRpg.GodotGame.Combat;

/// <summary>
/// Guarantees 100% accurate KBM + 1:1 Gamepad InputMap registration at runtime using
/// compile-time Godot.Key / MouseButton / JoyButton enums (immune to magic keycode typos).
/// </summary>
public static class InputBindingsBootstrap
{
    public static void EnsureAllBindings()
    {
        EnsureKey("move_forward", Key.W);
        EnsureKey("move_back", Key.S);
        EnsureKey("move_left", Key.A);
        EnsureKey("move_right", Key.D);

        EnsureMouse("light_attack", MouseButton.Left);
        EnsureJoyButton("light_attack", JoyButton.X);

        EnsureMouse("guard_parry", MouseButton.Right);
        EnsureJoyButton("guard_parry", JoyButton.LeftShoulder);

        EnsureKey("heavy_attack", Key.E);
        EnsureJoyButton("heavy_attack", JoyButton.Y);

        EnsureKey("blink_dash", Key.Shift);
        EnsureJoyButton("blink_dash", JoyButton.B);

        EnsureKey("jump_ascend", Key.Space);
        EnsureJoyButton("jump_ascend", JoyButton.A);

        EnsureKey("flight_descend", Key.Ctrl);
        EnsureJoyButton("flight_descend", JoyButton.LeftStick);

        EnsureKey("lock_on", Key.Tab);
        EnsureMouse("lock_on", MouseButton.Middle);
        EnsureJoyButton("lock_on", JoyButton.RightStick);

        EnsureKey("attack_1", Key.Key1);
        EnsureKey("attack_2", Key.Key2);
        EnsureKey("attack_3", Key.Key3);
        EnsureKey("attack_4", Key.Key4);

        EnsureKey("defense_1", Key.Q);
        EnsureKey("defense_2", Key.F);
        EnsureKey("defense_3", Key.X);

        EnsureKey("overlay_cancel", Key.R);
        EnsureKey("progressive_release", Key.V);
        EnsureJoyButton("progressive_release", JoyButton.DpadUp);

        EnsureKey("realm_portal_toggle", Key.G);
        EnsureJoyButton("realm_portal_toggle", JoyButton.Back);

        EnsureKey("trigger_boss_clash", Key.K);
        EnsureKey("trigger_boss_beam", Key.B);

        EnsureKey("toggle_squad", Key.F1);
        EnsureKey("cycle_race", Key.F2);
        EnsureKey("save_char", Key.F3);
        EnsureKey("respawn_boss", Key.F4);
        EnsureKey("net_host", Key.F5);
        EnsureKey("net_join", Key.F6);
        EnsureKey("net_solo", Key.F7);

        // Left-stick 1:1 gamepad movement axes
        EnsureJoyAxis("move_left", JoyAxis.LeftX, -1.0f);
        EnsureJoyAxis("move_right", JoyAxis.LeftX, 1.0f);
        EnsureJoyAxis("move_forward", JoyAxis.LeftY, -1.0f);
        EnsureJoyAxis("move_back", JoyAxis.LeftY, 1.0f);
    }

    private static void EnsureAction(string action)
    {
        if (!InputMap.HasAction(action))
            InputMap.AddAction(action, 0.2f);
    }

    private static void EnsureKey(string action, Key key)
    {
        EnsureAction(action);
        foreach (InputEvent existing in InputMap.ActionGetEvents(action))
        {
            if (existing is InputEventKey ek && (ek.Keycode == key || ek.PhysicalKeycode == key))
                return;
        }
        InputMap.ActionAddEvent(action, new InputEventKey { Keycode = key, PhysicalKeycode = key });
    }

    private static void EnsureMouse(string action, MouseButton button)
    {
        EnsureAction(action);
        foreach (InputEvent existing in InputMap.ActionGetEvents(action))
        {
            if (existing is InputEventMouseButton emb && emb.ButtonIndex == button)
                return;
        }
        InputMap.ActionAddEvent(action, new InputEventMouseButton { ButtonIndex = button });
    }

    private static void EnsureJoyButton(string action, JoyButton button)
    {
        EnsureAction(action);
        foreach (InputEvent existing in InputMap.ActionGetEvents(action))
        {
            if (existing is InputEventJoypadButton jb && jb.ButtonIndex == button)
                return;
        }
        InputMap.ActionAddEvent(action, new InputEventJoypadButton { ButtonIndex = button });
    }

    private static void EnsureJoyAxis(string action, JoyAxis axis, float axisValue)
    {
        EnsureAction(action);
        foreach (InputEvent existing in InputMap.ActionGetEvents(action))
        {
            if (existing is InputEventJoypadMotion jm && jm.Axis == axis && Mathf.Sign(jm.AxisValue) == Mathf.Sign(axisValue))
                return;
        }
        InputMap.ActionAddEvent(action, new InputEventJoypadMotion { Axis = axis, AxisValue = axisValue });
    }
}
