using System;
using System.Collections.Generic;
using DungeonsOfSorrow.Player;
using Godot;

namespace DungeonsOfSorrow.Weapons;

/// <summary>
/// Sits under the camera: owns the class's weapons, switches between them (1-4, mouse wheel),
/// feeds them input and adds the viewmodel bob, sway and kick.
/// </summary>
public partial class WeaponHolder : Node3D
{
    public PlayerController Player;

    /// <summary>Short messages for the HUD ("Flay needs 15 Penance").</summary>
    public event Action<string> Notice;

    public IReadOnlyList<Weapon> Arsenal => _weapons;
    public Weapon Current => _current >= 0 ? _weapons[_current] : null;

    readonly List<Weapon> _weapons = new();
    int _current = -1;

    // Where the hand rests, in camera space (right, down, forward).
    readonly Vector3 _rest = new(0.26f, -0.30f, -0.42f);
    Vector2 _sway;
    float _kick;
    double _bobTime;

    public override void _Ready()
    {
        Name = "Weapons";
        // The Flagellant's four. Other classes will get their own list.
        foreach (var w in new Weapon[] { new Scourge(), new CenserFlail(), new PenitentsMaul(), new GriefBell() })
        {
            w.Player = Player;
            w.Visible = false;
            AddChild(w);
            _weapons.Add(w);
        }
        Select(1);   // start with the Censer-Flail: it's the showpiece
    }

    public void Select(int index)
    {
        if (index < 0 || index >= _weapons.Count || index == _current) return;
        Current?.Holster();
        _current = index;
        Current.Equip();
    }

    public void Notify(string text) => Notice?.Invoke(text);
    public void Kick(float amount) => _kick = Mathf.Max(_kick, amount);
    public void AddSway(Vector2 mouseDelta) => _sway += mouseDelta * 0.00035f;

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        if (Player == null || Player.IsDead) { Visible = false; return; }
        Visible = true;

        bool captured = Input.MouseMode == Input.MouseModeEnum.Captured;
        if (captured)
        {
            for (int i = 0; i < _weapons.Count; i++)
                if (Input.IsActionJustPressed($"weapon_{i + 1}")) Select(i);
            if (Input.IsActionJustPressed("weapon_next")) Select((_current + 1) % _weapons.Count);
            if (Input.IsActionJustPressed("weapon_prev")) Select((_current + _weapons.Count - 1) % _weapons.Count);
        }

        Current?.Tick(dt, new WeaponInput
        {
            AttackPressed = captured && Input.IsActionJustPressed("attack"),
            AttackHeld = captured && Input.IsActionPressed("attack"),
            AltPressed = captured && Input.IsActionJustPressed("alt_attack"),
        });

        // Bob with walking speed, lag behind mouse turns, jolt back on impact.
        float speed = Mathf.Min(Player.HorizontalSpeed / Player.MaxSpeed, 1f);
        if (Player.IsOnFloor()) _bobTime += dt * Player.HorizontalSpeed * 1.1f;
        var bob = new Vector3(Mathf.Cos((float)_bobTime) * 0.012f, -Mathf.Abs(Mathf.Sin((float)_bobTime)) * 0.018f, 0) * speed;
        _sway = _sway.Lerp(Vector2.Zero, 1f - Mathf.Exp(-10f * dt));
        _sway = _sway.LimitLength(0.06f);
        _kick = Mathf.MoveToward(_kick, 0f, dt * 0.6f);
        Position = _rest + bob + new Vector3(-_sway.X, _sway.Y, _kick);
    }
}
