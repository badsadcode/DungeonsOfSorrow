using DungeonsOfSorrow.Player;
using Godot;

namespace DungeonsOfSorrow.Weapons;

public struct WeaponInput
{
    public bool AttackPressed, AttackHeld, AltPressed;
}

/// <summary>Base for every first-person weapon. The WeaponHolder ticks the equipped one.</summary>
public abstract partial class Weapon : Node3D
{
    public PlayerController Player;

    public abstract string DisplayName { get; }
    /// <summary>The right-click ability, paid for with Penance ("" = none).</summary>
    public virtual string AltName => "";
    public virtual float AltCost => 0f;

    public virtual void Equip() => Visible = true;
    public virtual void Holster() => Visible = false;
    public abstract void Tick(float dt, WeaponInput input);

    /// <summary>Where effects go: the world the player lives in.</summary>
    protected Node3D EffectsParent => Player.GetParent<Node3D>();
    protected Vector3 AimOrigin => Player.Camera.GlobalPosition;
    protected Vector3 AimForward => -Player.Camera.GlobalBasis.Z;
}
