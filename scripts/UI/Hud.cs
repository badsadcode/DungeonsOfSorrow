using DungeonsOfSorrow.Player;
using Godot;
using static DungeonsOfSorrow.Rendering.SorrowPalette;

namespace DungeonsOfSorrow.UI;

/// <summary>
/// Drawn at full window resolution on top of the low-res world, so text stays sharp.
/// Placeholder layout; a proper status bar (Hexen-style) comes later.
/// </summary>
public partial class Hud : CanvasLayer
{
    PlayerController _player;
    Label _info, _vitals, _weapon, _message, _help, _crosshair;
    ColorRect _damageFlash;
    float _messageTime, _helpTime = 12f, _flash;

    public override void _Ready()
    {
        Name = "Hud";
        _damageFlash = new ColorRect { Color = Shade(Ramp.Blood, 8) with { A = 0 }, MouseFilter = Control.MouseFilterEnum.Ignore };
        _damageFlash.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(_damageFlash);

        _info = MakeLabel(Control.LayoutPreset.TopLeft, 18, Shade(Ramp.Bone, 12), new Vector2(16, 12));
        _vitals = MakeLabel(Control.LayoutPreset.BottomLeft, 26, Shade(Ramp.Bone, 14), new Vector2(16, -64));
        _weapon = MakeLabel(Control.LayoutPreset.BottomRight, 22, Shade(Ramp.Candle, 13), new Vector2(-16, -64), HorizontalAlignment.Right);
        _message = MakeLabel(Control.LayoutPreset.Center, 34, Shade(Ramp.Candle, 14), new Vector2(0, -120), HorizontalAlignment.Center);
        _help = MakeLabel(Control.LayoutPreset.CenterBottom, 16, Shade(Ramp.Ash, 12), new Vector2(0, -28), HorizontalAlignment.Center);
        _crosshair = MakeLabel(Control.LayoutPreset.Center, 20, Shade(Ramp.Bone, 13), Vector2.Zero, HorizontalAlignment.Center);
        _crosshair.Text = "+";
        _help.Text = "WASD move · Space jump · LMB strike · RMB Penance ability · 1-4 / wheel weapons · F1 look · F5 new level · Esc mouse";
    }

    Label MakeLabel(Control.LayoutPreset anchor, int size, Color color, Vector2 offset, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        var l = new Label { HorizontalAlignment = align, MouseFilter = Control.MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        l.AddThemeColorOverride("font_outline_color", Colors.Black);
        l.AddThemeConstantOverride("outline_size", 6);
        AddChild(l);
        l.SetAnchorsAndOffsetsPreset(anchor, Control.LayoutPresetMode.KeepSize);
        l.GrowHorizontal = align switch
        {
            HorizontalAlignment.Right => Control.GrowDirection.Begin,
            HorizontalAlignment.Center => Control.GrowDirection.Both,
            _ => Control.GrowDirection.End,
        };
        l.Position += offset;
        return l;
    }

    public void Bind(PlayerController player)
    {
        _player = player;
        player.Damaged += amount => _flash = Mathf.Min(0.55f, _flash + amount / 40f);
        player.Weapons.Notice += text => ShowMessage(text, 1.5f);
    }

    public void SetInfo(string text) => _info.Text = text;

    public void ShowMessage(string text, float seconds = 2.5f)
    {
        _message.Text = text;
        _messageTime = seconds;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _messageTime -= dt;
        _message.Modulate = Colors.White with { A = Mathf.Clamp(_messageTime * 2f, 0f, 1f) };
        _helpTime -= dt;
        _help.Modulate = Colors.White with { A = Mathf.Clamp(_helpTime / 2f, 0f, 1f) };
        _flash = Mathf.MoveToward(_flash, 0f, dt * 1.5f);
        _damageFlash.Color = _damageFlash.Color with { A = _flash };

        if (_player == null || !IsInstanceValid(_player)) return;
        _vitals.Text = $"HEALTH {Mathf.CeilToInt(_player.Health)}    PENANCE {Bar(_player.Penance / _player.MaxPenance)} {_player.Penance:0}";
        var w = _player.Weapons?.Current;
        _weapon.Text = w == null ? "" : $"{w.DisplayName}\nRMB: {w.AltName} ({w.AltCost:0})";
        _crosshair.Visible = !_player.IsDead;
    }

    static string Bar(float t)
    {
        int filled = Mathf.Clamp(Mathf.RoundToInt(t * 10), 0, 10);
        return new string('|', filled) + new string('.', 10 - filled);
    }
}
