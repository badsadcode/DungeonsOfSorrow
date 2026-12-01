using Godot;

namespace DungeonsOfSorrow.Combat;

public struct DamageInfo
{
    public float Amount;
    public Vector3 Direction;   // the way the blow travels (for knockback)
    public float Knockback;     // metres per second added
    public Node Source;
}

/// <summary>Anything that can be hit: enemies, the player, breakable stuff later.</summary>
public interface IDamageable
{
    bool IsDead { get; }
    void TakeDamage(DamageInfo info);
}

/// <summary>Anything that can be dazed by the Grief Bell.</summary>
public interface IStunnable
{
    void Stun(float seconds);
}
