using DungeonsOfSorrow.Combat;
using DungeonsOfSorrow.Core;
using DungeonsOfSorrow.Player;
using DungeonsOfSorrow.Rendering;
using Godot;
using static DungeonsOfSorrow.Rendering.SorrowPalette;

namespace DungeonsOfSorrow.Enemies;

/// <summary>
/// A Sorrow: grief given a body. This placeholder is the basic one, a hooded weeping wraith that
/// floats (so stairs and pits don't bother it), drifts until it sees you, then glides in and
/// claws. Built from primitives; swap the visual for a BadCharacters model later.
///
/// Its animation follows VisualProfile.AnimationFps: at 10 it snaps between poses like an
/// original Quake model.
/// </summary>
public partial class Sorrow : CharacterBody3D, IDamageable, IStunnable
{
    [Signal] public delegate void DiedEventHandler();

    [Export] public float MaxHealth = 45f;
    [Export] public float Speed = 3.8f;
    [Export] public float SightRange = 22f;
    [Export] public float AttackRange = 1.7f;
    [Export] public float AttackDamage = 12f;

    public PlayerController Target;
    public bool IsDead => _state == State.Dead;

    enum State { Idle, Chase, Windup, Recover, Stunned, Dead }

    State _state = State.Idle;
    float _health, _stateTimer, _senseTimer, _stuckTimer, _sidestepTimer, _flash;
    bool _alerted;
    Vector3 _lastSeen, _sidestep;
    Node3D _visual;
    OmniLight3D _light;
    readonly System.Collections.Generic.List<GeometryInstance3D> _meshes = new();
    double _time, _animAccum;
    float _phase;

    public override void _Ready()
    {
        _health = MaxHealth;
        _phase = GD.Randf() * 10f;
        AddToGroup(MeleeQuery.EnemyGroup);
        MotionMode = MotionModeEnum.Floating;
        CollisionLayer = Layers.Enemies;
        CollisionMask = Layers.World | Layers.Player | Layers.Enemies;
        AddChild(new CollisionShape3D
        {
            Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.5f },
            Position = new Vector3(0, 0.85f, 0),
        });
        BuildVisual();
    }

    void BuildVisual()
    {
        _visual = new Node3D { Name = "Visual" };
        AddChild(_visual);
        var robe = RetroMaterials.Solid(Ramp.Ash, 4);
        var hood = RetroMaterials.Solid(Ramp.Bruise, 3);
        Add(new CylinderMesh { TopRadius = 0.13f, BottomRadius = 0.42f, Height = 1.3f, RadialSegments = 7, Rings = 2 }, robe, new Vector3(0, 0.75f, 0));
        Add(new SphereMesh { Radius = 0.2f, Height = 0.42f, RadialSegments = 7, Rings = 4 }, hood, new Vector3(0, 1.45f, 0));
        Add(new BoxMesh { Size = new Vector3(0.22f, 0.18f, 0.08f) }, RetroMaterials.Solid(Ramp.Ash, 0), new Vector3(0, 1.43f, -0.15f));
        var eye = RetroMaterials.Glow(Shade(Ramp.Teal, 14), 5f);
        Add(new BoxMesh { Size = new Vector3(0.04f, 0.03f, 0.02f) }, eye, new Vector3(-0.05f, 1.46f, -0.2f));
        Add(new BoxMesh { Size = new Vector3(0.04f, 0.03f, 0.02f) }, eye, new Vector3(0.05f, 1.46f, -0.2f));
        // Ragged sleeves reaching forward.
        Add(new BoxMesh { Size = new Vector3(0.09f, 0.09f, 0.5f) }, robe, new Vector3(-0.26f, 1.05f, -0.2f));
        Add(new BoxMesh { Size = new Vector3(0.09f, 0.09f, 0.5f) }, robe, new Vector3(0.26f, 1.05f, -0.2f));

        _light = new OmniLight3D { LightColor = Shade(Ramp.Teal, 11), LightEnergy = 0.7f, OmniRange = 3.5f, Position = new Vector3(0, 1.4f, -0.3f) };
        _visual.AddChild(_light);

        // Tears: little teal squares dripping from the eyes.
        _visual.AddChild(new CpuParticles3D
        {
            Amount = 10, Lifetime = 0.9f, LocalCoords = false,
            Mesh = new QuadMesh { Size = new Vector2(0.025f, 0.025f) },
            MaterialOverride = RetroMaterials.Particle(),
            Position = new Vector3(0, 1.42f, -0.2f),
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(0.06f, 0.01f, 0.01f),
            Direction = Vector3.Down, Spread = 10f, InitialVelocityMin = 0.1f, InitialVelocityMax = 0.3f,
            Gravity = new Vector3(0, -4f, 0),
            Color = Shade(Ramp.Teal, 12),
        });
    }

    void Add(Mesh mesh, Material material, Vector3 position)
    {
        var mi = new MeshInstance3D { Mesh = mesh, MaterialOverride = material, Position = position };
        _visual.AddChild(mi);
        _meshes.Add(mi);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (_state == State.Dead || Target == null || !IsInstanceValid(Target)) return;

        var eye = GlobalPosition + Vector3.Up * 1.4f;
        var targetPoint = Target.GlobalPosition + Vector3.Up * 1.0f;
        float dist = eye.DistanceTo(targetPoint);

        _senseTimer -= dt;
        if (_senseTimer <= 0 && !Target.IsDead)
        {
            _senseTimer = 0.2f;
            if (dist < SightRange && MeleeQuery.HasLineOfSight(this, eye, targetPoint))
            {
                _alerted = true;
                _lastSeen = Target.GlobalPosition;
            }
        }

        _stateTimer -= dt;
        var desired = Vector3.Zero;
        switch (_state)
        {
            case State.Idle:
                desired = new Vector3(Mathf.Sin((float)_time * 0.4f + _phase), 0, Mathf.Cos((float)_time * 0.3f + _phase)) * 0.4f;
                if (_alerted) _state = State.Chase;
                break;

            case State.Chase:
                desired = Steer(dt) * Speed;
                if (dist < AttackRange && !Target.IsDead) { _state = State.Windup; _stateTimer = 0.45f; }
                break;

            case State.Windup:
                desired = (Target.GlobalPosition - GlobalPosition).Normalized() * 0.8f;
                if (_stateTimer <= 0)
                {
                    if (dist < AttackRange + 0.6f)
                        Target.TakeDamage(new DamageInfo { Amount = AttackDamage, Direction = Target.GlobalPosition - GlobalPosition, Knockback = 4f, Source = this });
                    _state = State.Recover;
                    _stateTimer = 0.6f;
                }
                break;

            case State.Recover:
                if (_stateTimer <= 0) _state = State.Chase;
                break;

            case State.Stunned:
                if (_stateTimer <= 0) _state = State.Chase;
                break;
        }

        Velocity = Velocity.Lerp(desired, 1f - Mathf.Exp(-3f * dt));
        var before = GlobalPosition;
        MoveAndSlide();

        // Stuck on a corner? Slide sideways for a moment.
        if (_state == State.Chase && desired.Length() > 1f && (GlobalPosition - before).Length() < desired.Length() * dt * 0.3f)
        {
            _stuckTimer += dt;
            if (_stuckTimer > 0.35f)
            {
                _stuckTimer = 0;
                _sidestepTimer = 0.7f;
                _sidestep = desired.Cross(Vector3.Up).Normalized() * (GD.Randf() > 0.5f ? 1f : -1f);
            }
        }
        else _stuckTimer = 0;
    }

    Vector3 Steer(float dt)
    {
        // Float towards where we last saw the player, keeping roughly at their height.
        var goal = _lastSeen + Vector3.Up * 0.2f;
        var dir = goal - GlobalPosition;
        if (_sidestepTimer > 0)
        {
            _sidestepTimer -= dt;
            dir = dir.Normalized() * 0.3f + _sidestep;
        }
        return dir.LengthSquared() < 0.04f ? Vector3.Zero : dir.Normalized();
    }

    public override void _Process(double delta)
    {
        _time += delta;
        _flash = Mathf.MoveToward(_flash, 0f, (float)delta * 6f);
        foreach (var m in _meshes) m.SetInstanceShaderParameter("flash", _flash);

        // Pose update, optionally at a choppy fixed rate (VisualProfile.AnimationFps).
        int fps = VisualProfile.Current?.AnimationFps ?? 0;
        _animAccum += delta;
        if (fps > 0 && _animAccum < 1.0 / fps) return;
        _animAccum = 0;
        if (_state == State.Dead) return;

        float t = (float)_time + _phase;
        float lunge = _state == State.Windup ? 0.25f : 0f;
        _visual.Position = new Vector3(0, 0.15f + Mathf.Sin(t * 2f) * 0.08f, -lunge);
        _visual.Rotation = new Vector3(_state == State.Windup ? -0.35f : Mathf.Sin(t * 1.3f) * 0.05f, _visual.Rotation.Y, Mathf.Sin(t * 0.9f) * 0.06f);
        if (Target != null && IsInstanceValid(Target) && _state != State.Idle)
        {
            var to = Target.GlobalPosition - GlobalPosition;
            if (to.LengthSquared() > 0.01f)
                _visual.Rotation = _visual.Rotation with { Y = Mathf.Atan2(-to.X, -to.Z) - Rotation.Y };
        }
    }

    public void TakeDamage(DamageInfo info)
    {
        if (IsDead) return;
        _health -= info.Amount;
        _flash = 1f;
        _alerted = true;
        if (Target != null) _lastSeen = Target.GlobalPosition;
        if (info.Knockback > 0 && info.Direction != Vector3.Zero) Velocity += info.Direction.Normalized() * info.Knockback;
        if (_state == State.Idle) _state = State.Chase;
        if (_health <= 0) Die();
    }

    public void Stun(float seconds)
    {
        if (IsDead) return;
        _state = State.Stunned;
        _stateTimer = seconds;
    }

    void Die()
    {
        _state = State.Dead;
        RemoveFromGroup(MeleeQuery.EnemyGroup);
        SetDeferred(PropertyName.CollisionLayer, 0u);
        SetDeferred(PropertyName.CollisionMask, 0u);
        var parent = GetParent<Node3D>();
        Effects.Burst(parent, GlobalPosition + Vector3.Up * 1f, Shade(Ramp.Teal, 12), 40, 4f, 0.07f, 0.9f, -6f);
        Effects.Burst(parent, GlobalPosition + Vector3.Up * 1f, Shade(Ramp.Ash, 10), 20, 2f, 0.09f, 1.2f, 1f);
        EmitSignal(SignalName.Died);

        var tween = CreateTween().SetParallel();
        tween.TweenProperty(_visual, "scale", new Vector3(1.4f, 0.05f, 1.4f), 0.5f).SetEase(Tween.EaseType.In);
        tween.TweenProperty(_light, "light_energy", 0f, 0.5f);
        tween.Chain().TweenCallback(Callable.From(QueueFree));
    }
}
