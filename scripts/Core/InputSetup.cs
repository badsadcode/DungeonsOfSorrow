using Godot;

namespace DungeonsOfSorrow.Core;

/// <summary>
/// Default controls, added in code so the project file stays readable. Anything you bind in
/// Project Settings > Input Map wins: we only add actions that don't exist yet.
/// </summary>
public static class InputSetup
{
    public static void EnsureDefaults()
    {
        Key("move_forward", Godot.Key.W);
        Key("move_back", Godot.Key.S);
        Key("move_left", Godot.Key.A);
        Key("move_right", Godot.Key.D);
        Key("jump", Godot.Key.Space);
        Mouse("attack", MouseButton.Left);
        Mouse("alt_attack", MouseButton.Right);
        Key("weapon_1", Godot.Key.Key1);
        Key("weapon_2", Godot.Key.Key2);
        Key("weapon_3", Godot.Key.Key3);
        Key("weapon_4", Godot.Key.Key4);
        Mouse("weapon_next", MouseButton.WheelDown);
        Mouse("weapon_prev", MouseButton.WheelUp);
        Key("cycle_visual_profile", Godot.Key.F1);
        Key("new_level", Godot.Key.F5);
        Key("save_palette", Godot.Key.F12);
        Key("release_mouse", Godot.Key.Escape);
    }

    static void Key(string action, Key key)
    {
        if (InputMap.HasAction(action)) return;
        InputMap.AddAction(action);
        InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = key });
    }

    static void Mouse(string action, MouseButton button)
    {
        if (InputMap.HasAction(action)) return;
        InputMap.AddAction(action);
        InputMap.ActionAddEvent(action, new InputEventMouseButton { ButtonIndex = button });
    }
}
