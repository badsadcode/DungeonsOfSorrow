using System;
using DungeonsOfSorrow.Combat;
using DungeonsOfSorrow.Rendering;
using Godot;
using static DungeonsOfSorrow.Rendering.SorrowPalette;

namespace DungeonsOfSorrow.Weapons;

/// <summary>A viewmodel pose: offset from the hand position and rotation in degrees.</summary>
public readonly struct Pose
{
    public readonly Vector3 Position, Rotation;
    public Pose(Vector3 position, Vector3 rotationDegrees) { Position = position; Rotation = rotationDegrees; }
    public static Pose Lerp(Pose a, Pose b, float t) => new(a.Position.Lerp(b.Position, t), a.Rotation.Lerp(b.Rotation, t));
}

/// <summary>
/// One attack, animated procedurally: ease from idle to Windup, snap through to Strike (the
/// blow lands HitAt of the way through), then ease back to idle. No animation files needed:
/// tune the feel by editing numbers here.
/// </summary>
public sealed class Swing
{
    public Pose Windup, Strike;
    public float WindupTime = 0.15f, StrikeTime = 0.1f, RecoverTime = 0.3f;
    public float HitAt = 0.4f;
    public Action OnHit;
    public float Total => WindupTime + StrikeTime + RecoverTime;
}

/// <summary>
/// Base for melee weapons. Subclasses build a model (handle along +Y, grip at the origin) and
/// define their swings. Left click repeats PrimarySwing while held; right click plays AltSwing
/// if the Penance can be paid.
/// </summary>
public abstract partial class MeleeWeapon : Weapon
{
    protected Node3D Pivot;
    protected Pose IdlePose = new(Vector3.Zero, new Vector3(-35f, 8f, 6f));
    protected Swing PrimarySwing;
    protected Swing AltSwing;
    protected float PenancePerHit = 2f;

    Swing _swing;
    float _t;
    bool _hitDone;
    float _raise;      // 0 = lowered out of view, 1 = ready
    double _idleTime;

    protected abstract Node3D BuildModel();
    protected abstract void Configure();

    public override void _Ready()
    {
        Pivot = new Node3D { Name = "Pivot" };
        AddChild(Pivot);
        Pivot.AddChild(BuildModel());
        NoShadows(this);
        Configure();
        ApplyPose(IdlePose, 0f);
    }

    public override void Equip()
    {
        base.Equip();
        _raise = 0f;
        _swing = null;
    }

    public bool Busy => _swing != null || _raise < 1f;

    public override void Tick(float dt, WeaponInput input)
    {
        _raise = Mathf.MoveToward(_raise, 1f, dt * 4f);
        _idleTime += dt;

        if (_swing == null && _raise >= 1f)
        {
            if (input.AltPressed && AltSwing != null)
            {
                if (TryBeginAlt()) Start(AltSwing);
                else Player.Weapons.Notify($"{AltName} needs {AltCost:0} Penance");
            }
            else if (input.AttackHeld && PrimarySwing != null)
            {
                Start(PrimarySwing);
            }
        }

        var pose = IdlePose;
        if (_swing != null)
        {
            _t += dt;
            var s = _swing;
            if (_t < s.WindupTime)
            {
                pose = Pose.Lerp(IdlePose, s.Windup, EaseOut(_t / s.WindupTime));
            }
            else if (_t < s.WindupTime + s.StrikeTime)
            {
                float k = (_t - s.WindupTime) / s.StrikeTime;
                pose = Pose.Lerp(s.Windup, s.Strike, EaseIn(k));
                if (!_hitDone && k >= s.HitAt) { _hitDone = true; s.OnHit?.Invoke(); }
            }
            else
            {
                if (!_hitDone) { _hitDone = true; s.OnHit?.Invoke(); }
                float k = Mathf.Clamp((_t - s.WindupTime - s.StrikeTime) / s.RecoverTime, 0f, 1f);
                pose = Pose.Lerp(s.Strike, IdlePose, Smooth(k));
                if (_t >= s.Total) _swing = null;
            }
        }
        ApplyPose(pose, (1f - _raise));
    }

    void Start(Swing s)
    {
        _swing = s;
        _t = 0;
        _hitDone = false;
    }

    /// <summary>Pay for the alt attack up front. Override for odd costs (the Grief Bell).</summary>
    protected virtual bool TryBeginAlt() => Player.TrySpendPenance(AltCost);

    void ApplyPose(Pose p, float lowered)
    {
        float breathe = Mathf.Sin((float)_idleTime * 1.6f) * 0.006f;
        Pivot.Position = p.Position + new Vector3(0, breathe - lowered * 0.6f, 0);
        Pivot.RotationDegrees = p.Rotation + new Vector3(lowered * 30f, 0, 0);
    }

    /// <summary>The usual blow: hit everything in the arc, or spark off the wall.</summary>
    protected int StandardHit(float damage, float range, float arcDegrees, float knockback)
    {
        var forward = AimForward;
        var hits = MeleeQuery.InArc(Player, AimOrigin, forward, range, arcDegrees);
        foreach (var enemy in hits)
        {
            ((IDamageable)enemy).TakeDamage(new DamageInfo
            {
                Amount = damage, Direction = forward, Knockback = knockback, Source = Player,
            });
            Effects.Burst(EffectsParent, enemy.GlobalPosition + Vector3.Up * 0.9f, Shade(Ramp.Blood, 9), 18, 3.5f);
            Player.AddPenance(PenancePerHit);
        }
        if (hits.Count > 0)
        {
            Player.Weapons.Kick(0.05f);
        }
        else if (MeleeQuery.WallHit(Player, AimOrigin, AimOrigin + forward * range) is Vector3 wall)
        {
            Effects.Burst(EffectsParent, wall - forward * 0.05f, Shade(Ramp.Candle, 13), 8, 2.5f, 0.04f, 0.35f);
            Player.Weapons.Kick(0.025f);
        }
        return hits.Count;
    }

    static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
    static float EaseIn(float t) => t * t;
    static float Smooth(float t) => t * t * (3f - 2f * t);

    static void NoShadows(Node n)
    {
        if (n is GeometryInstance3D g) g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        foreach (var c in n.GetChildren()) NoShadows(c);
    }

    // ---- placeholder model kit: low-poly primitives in palette colours --------------------

    protected static Pose P(float x, float y, float z, float rx, float ry, float rz) =>
        new(new Vector3(x, y, z), new Vector3(rx, ry, rz));

    protected static MeshInstance3D Part(Node3D parent, Mesh mesh, Material material,
                                         Vector3 position, Vector3 rotationDegrees = default)
    {
        var mi = new MeshInstance3D { Mesh = mesh, MaterialOverride = material, Position = position, RotationDegrees = rotationDegrees };
        parent.AddChild(mi);
        return mi;
    }

    protected static CylinderMesh Cylinder(float radius, float height, float topRadius = -1f) => new()
    {
        TopRadius = topRadius < 0 ? radius : topRadius, BottomRadius = radius, Height = height,
        RadialSegments = 6, Rings = 1,
    };

    protected static BoxMesh Box(float x, float y, float z) => new() { Size = new Vector3(x, y, z) };

    protected static SphereMesh Sphere(float r) => new() { Radius = r, Height = r * 2, RadialSegments = 8, Rings = 4 };

    protected static Material Mat(Ramp ramp, int shade) => RetroMaterials.Viewmodel(ramp, shade);
}
