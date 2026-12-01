using DungeonsOfSorrow.Combat;
using DungeonsOfSorrow.Rendering;
using Godot;
using static DungeonsOfSorrow.Rendering.SorrowPalette;

namespace DungeonsOfSorrow.Weapons;

/// <summary>The Censer-Flail's burning incense: a smouldering cloud that hurts Sorrows inside it.</summary>
public partial class SmokeCloud : Node3D
{
    [Export] public float Radius = 2.4f;
    [Export] public float Lifetime = 6f;
    [Export] public float DamagePerTick = 7f;
    [Export] public float TickInterval = 0.4f;

    float _age, _tick;
    OmniLight3D _light;
    CpuParticles3D _smoke;

    public override void _Ready()
    {
        Name = "SmokeCloud";
        _smoke = new CpuParticles3D
        {
            Amount = 80,
            Lifetime = 2.2f,
            Mesh = new QuadMesh { Size = new Vector2(0.12f, 0.12f) },
            MaterialOverride = RetroMaterials.Particle(),
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = Radius * 0.8f,
            Direction = Vector3.Up,
            Spread = 25f,
            InitialVelocityMin = 0.2f,
            InitialVelocityMax = 0.7f,
            Gravity = new Vector3(0, 0.3f, 0),
            ColorRamp = new Gradient
            {
                Offsets = new[] { 0f, 0.3f, 1f },
                Colors = new[] { Shade(Ramp.Ember, 12), Shade(Ramp.Ash, 7), Shade(Ramp.Ash, 2) },
            },
        };
        AddChild(_smoke);
        _light = new OmniLight3D { LightColor = Shade(Ramp.Ember, 12), LightEnergy = 2f, OmniRange = Radius * 2.5f, Position = Vector3.Up * 0.6f };
        AddChild(_light);
        _light.AddChild(new LightStyle { Pattern = LightStyle.Library[2] });
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _age += dt;
        _tick -= dt;
        if (_tick <= 0)
        {
            _tick = TickInterval;
            foreach (var e in MeleeQuery.InRadius(this, GlobalPosition, Radius))
                ((IDamageable)e).TakeDamage(new DamageInfo { Amount = DamagePerTick, Direction = Vector3.Up, Source = this });
        }
        if (_age > Lifetime - 1.5f) _smoke.Emitting = false;
        if (_age > Lifetime) QueueFree();
    }
}
