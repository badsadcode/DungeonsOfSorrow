using DungeonsOfSorrow.Rendering;
using Godot;

namespace DungeonsOfSorrow.Combat;

/// <summary>Quake-style square particles: blood, sparks, embers. Fire and forget.</summary>
public static class Effects
{
    public static void Burst(Node3D parent, Vector3 position, Color color, int amount = 24,
                             float speed = 4f, float size = 0.06f, float lifetime = 0.6f, float gravity = -12f,
                             float spread = 180f)
    {
        if (parent == null || !parent.IsInsideTree()) return;
        var p = new CpuParticles3D
        {
            Emitting = false,
            OneShot = true,
            Explosiveness = 1f,
            Amount = amount,
            Lifetime = lifetime,
            Mesh = new QuadMesh { Size = new Vector2(size, size) },
            MaterialOverride = RetroMaterials.Particle(),
            Direction = Vector3.Up,
            Spread = spread,
            InitialVelocityMin = speed * 0.4f,
            InitialVelocityMax = speed,
            Gravity = new Vector3(0, gravity, 0),
            Color = color,
        };
        parent.AddChild(p);
        p.GlobalPosition = position;
        p.Emitting = true;
        p.GetTree().CreateTimer(lifetime + 0.2f).Timeout += p.QueueFree;
    }

    /// <summary>An expanding glowing ring on the floor (shockwaves, the Grief Bell's toll) with a flash of light.</summary>
    public static void Ring(Node3D parent, Vector3 position, float radius, Color color, float duration = 0.45f)
    {
        if (parent == null || !parent.IsInsideTree()) return;
        var ring = new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.92f, OuterRadius = 1f, Rings = 32, RingSegments = 4 },
            MaterialOverride = RetroMaterials.Glow(color, 4f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Scale = Vector3.One * 0.1f,
        };
        parent.AddChild(ring);
        ring.GlobalPosition = position + Vector3.Up * 0.1f;
        var light = new OmniLight3D { LightColor = color, LightEnergy = 4f, OmniRange = radius * 1.5f };
        ring.AddChild(light);

        var tween = ring.CreateTween().SetParallel();
        tween.TweenProperty(ring, "scale", new Vector3(radius, 1f, radius), duration)
             .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(light, "light_energy", 0f, duration);
        tween.Chain().TweenCallback(Callable.From(ring.QueueFree));
    }
}
