using DungeonsOfSorrow.Combat;
using DungeonsOfSorrow.Core;
using DungeonsOfSorrow.Weapons;
using DungeonsOfSorrow.World;
using Godot;

namespace DungeonsOfSorrow.Player;

/// <summary>
/// First-person player with Quake-flavoured movement: ground friction + acceleration, air
/// strafing (a tiny air wish speed with full acceleration, which is what makes strafe-jumping
/// work), stair stepping, and swimming. Also holds the class resources: Health and Penance.
///
/// Origin is at the feet. Units are metres (Quake's 320 units/s = 10 m/s).
/// </summary>
public partial class PlayerController : CharacterBody3D, IDamageable
{
    [Signal] public delegate void DamagedEventHandler(float amount);
    [Signal] public delegate void DiedEventHandler();

    [ExportGroup("Movement")]
    [Export] public float MaxSpeed = 9f;
    [Export] public float GroundAccel = 10f;
    [Export] public float Friction = 6f;
    [Export] public float StopSpeed = 3f;
    [Export] public float AirAccel = 10f;
    [Export] public float AirWishSpeed = 0.95f;
    [Export] public float Gravity = 25f;
    [Export] public float JumpVelocity = 8.4f;
    [Export] public float StepHeight = 0.6f;     // NoorLevel's stairs are 16 units = 0.5 m per step
    [Export] public float SwimSpeed = 5f;
    [Export] public float MouseSensitivity = 0.0022f;

    [ExportGroup("Body")]
    [Export] public float Radius = 0.4f;
    [Export] public float BodyHeight = 1.7f;
    [Export] public float EyeHeight = 1.55f;

    [ExportGroup("Flagellant")]
    [Export] public float MaxHealth = 120f;
    [Export] public float MaxPenance = 100f;
    /// <summary>Penance gained per point of damage taken: the Flagellant's whole deal.</summary>
    [Export] public float PenancePerDamage = 0.8f;

    public float Health { get; private set; }
    public float Penance { get; private set; }
    public bool IsDead => Health <= 0;
    public bool Swimming { get; private set; }
    public float HorizontalSpeed => new Vector2(Velocity.X, Velocity.Z).Length();

    /// <summary>Set by the game before adding the player: water, hazards...</summary>
    public BuiltLevel Level;

    public Node3D Head { get; private set; }
    public Camera3D Camera { get; private set; }
    public WeaponHolder Weapons { get; private set; }

    float _pitch;
    float _stepOffset;     // smooths the camera when we pop up a stair
    double _bobTime;

    public override void _Ready()
    {
        Name = "Player";
        Health = MaxHealth;
        CollisionLayer = Layers.Player;
        CollisionMask = Layers.World | Layers.Enemies;
        FloorMaxAngle = Mathf.DegToRad(46f);
        FloorSnapLength = StepHeight;

        AddChild(new CollisionShape3D
        {
            Shape = new CapsuleShape3D { Radius = Radius, Height = BodyHeight },
            Position = new Vector3(0, BodyHeight / 2, 0),
        });

        Head = new Node3D { Name = "Head", Position = new Vector3(0, EyeHeight, 0) };
        AddChild(Head);
        Camera = new Camera3D { Name = "Camera", Fov = 90f, Near = 0.03f, Far = 400f, Current = true };
        Head.AddChild(Camera);
        Weapons = new WeaponHolder { Player = this };
        Camera.AddChild(Weapons);
    }

    // ---- look ------------------------------------------------------------------------------

    public void Look(Vector2 mouseDelta)
    {
        if (IsDead) return;
        RotateY(-mouseDelta.X * MouseSensitivity);
        _pitch = Mathf.Clamp(_pitch - mouseDelta.Y * MouseSensitivity, Mathf.DegToRad(-89f), Mathf.DegToRad(89f));
        Head.Rotation = new Vector3(_pitch, 0, 0);
        Weapons?.AddSway(mouseDelta);
    }

    public void SetYaw(float yaw)
    {
        Rotation = new Vector3(0, yaw, 0);
        _pitch = 0;
        if (Head != null) Head.Rotation = Vector3.Zero;
    }

    // ---- movement --------------------------------------------------------------------------

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        var v = Velocity;

        if (IsDead)
        {
            v.X *= 0.9f; v.Z *= 0.9f;
            v.Y -= Gravity * dt;
            Velocity = v;
            MoveAndSlide();
            return;
        }

        var input = Input.GetVector("move_left", "move_right", "move_forward", "move_back");
        var water = Level?.WaterSurfaceAt(GlobalPosition);
        Swimming = water.HasValue && water.Value - GlobalPosition.Y > 1.0f;

        if (Swimming)
        {
            // Swim where you look; jump swims up; near the surface, jump climbs out.
            var wish = Camera.GlobalBasis * new Vector3(input.X, 0, input.Y);
            if (Input.IsActionPressed("jump")) wish += Vector3.Up;
            v = v.Lerp(wish.LimitLength(1f) * SwimSpeed, 1f - Mathf.Exp(-4f * dt));
            if (wish == Vector3.Zero) v.Y -= 0.8f * dt;   // drift down slowly
            if (Input.IsActionPressed("jump") && water.Value - GlobalPosition.Y < 1.5f) v.Y = JumpVelocity * 0.75f;
        }
        else
        {
            var wishDir = GlobalBasis * new Vector3(input.X, 0, input.Y);
            wishDir.Y = 0;
            float wishSpeed = MaxSpeed * Mathf.Min(input.Length(), 1f);
            if (wishDir != Vector3.Zero) wishDir = wishDir.Normalized();

            if (IsOnFloor())
            {
                v = ApplyFriction(v, dt);
                v = Accelerate(v, wishDir, wishSpeed, GroundAccel, dt);
                if (Input.IsActionPressed("jump")) v.Y = JumpVelocity;   // hold to hop, like Quake
            }
            else
            {
                v = AirAccelerate(v, wishDir, wishSpeed, dt);
                v.Y -= Gravity * dt;
            }
        }

        Velocity = v;
        if (IsOnFloor() && !Swimming) TryStepUp(dt);
        MoveAndSlide();
        ApplyHazards(dt);

        if (GlobalPosition.Y < -200f) TakeDamage(new DamageInfo { Amount = 9999 });
    }

    Vector3 ApplyFriction(Vector3 v, float dt)
    {
        float speed = new Vector2(v.X, v.Z).Length();
        if (speed < 0.01f) return new Vector3(0, v.Y, 0);
        float drop = Mathf.Max(speed, StopSpeed) * Friction * dt;
        float scale = Mathf.Max(speed - drop, 0f) / speed;
        return new Vector3(v.X * scale, v.Y, v.Z * scale);
    }

    static Vector3 Accelerate(Vector3 v, Vector3 wishDir, float wishSpeed, float accel, float dt)
    {
        float current = v.Dot(wishDir);
        float add = wishSpeed - current;
        if (add <= 0) return v;
        float accelSpeed = Mathf.Min(accel * dt * wishSpeed, add);
        return v + wishDir * accelSpeed;
    }

    /// <summary>
    /// Quake's air control: only a tiny speed may be added along the wish direction (AirWishSpeed),
    /// but at the full acceleration rate. Turning while strafing keeps finding "new" directions
    /// to add speed in, which is strafe-jumping.
    /// </summary>
    Vector3 AirAccelerate(Vector3 v, Vector3 wishDir, float wishSpeed, float dt)
    {
        if (wishDir == Vector3.Zero) return v;
        float add = Mathf.Min(wishSpeed, AirWishSpeed) - v.Dot(wishDir);
        if (add <= 0) return v;
        return v + wishDir * Mathf.Min(AirAccel * wishSpeed * dt, add);
    }

    /// <summary>
    /// Walked into something low? Test whether the body fits on top of it, and if so pop up.
    /// (CharacterBody3D doesn't climb steps by itself.)
    /// </summary>
    void TryStepUp(float dt)
    {
        var motion = new Vector3(Velocity.X, 0, Velocity.Z) * dt;
        if (motion.LengthSquared() < 1e-8f) return;
        var from = GlobalTransform;
        var hit = new KinematicCollision3D();
        if (!TestMove(from, motion, hit)) return;             // nothing in the way
        if (Mathf.Abs(hit.GetNormal().Y) > 0.7f) return;      // floor or gentle slope: MoveAndSlide copes

        var up = Vector3.Up * StepHeight;
        if (TestMove(from, up)) return;                       // no headroom
        var raised = from.Translated(up);
        var probe = motion.Normalized() * Mathf.Max(motion.Length(), 0.1f);
        if (TestMove(raised, probe)) return;                  // still blocked up there: a wall, not a step
        var down = new KinematicCollision3D();
        if (!TestMove(raised.Translated(probe), -up, down)) return;   // nothing to stand on
        if (down.GetNormal().Y < Mathf.Cos(FloorMaxAngle)) return;
        float rise = StepHeight - down.GetTravel().Length();
        if (rise <= 0.01f) return;
        GlobalPosition += Vector3.Up * rise;
        _stepOffset -= rise;
    }

    void ApplyHazards(float dt)
    {
        var hazard = Level?.HazardAt(GlobalPosition);
        if (hazard == null || GlobalPosition.Y - hazard.Value.FloorY > 0.3f) return;
        float dps = hazard.Value.Kind switch { "lava" => 40f, "slime" => 12f, "spikes" => 9999f, _ => 0f };
        if (dps > 0) TakeDamage(new DamageInfo { Amount = dps * dt });
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        // Camera: stair smoothing + a gentle Quake-ish bob.
        _stepOffset = Mathf.MoveToward(_stepOffset, 0f, dt * 3f);
        float speed = HorizontalSpeed;
        if (IsOnFloor() && speed > 0.5f) _bobTime += dt * speed * 1.1f;
        float bob = Mathf.Sin((float)_bobTime) * 0.035f * Mathf.Min(speed / MaxSpeed, 1f);
        Head.Position = new Vector3(0, (IsDead ? 0.3f : EyeHeight) + _stepOffset + bob, 0);
    }

    // ---- health & penance ------------------------------------------------------------------

    public void TakeDamage(DamageInfo info)
    {
        if (IsDead || info.Amount <= 0) return;
        Health = Mathf.Max(0, Health - info.Amount);
        Penance = Mathf.Min(MaxPenance, Penance + info.Amount * PenancePerDamage);
        if (info.Knockback > 0) Velocity += info.Direction.Normalized() * info.Knockback;
        EmitSignal(SignalName.Damaged, info.Amount);
        if (IsDead)
        {
            Head.Rotation = new Vector3(0, 0, Mathf.DegToRad(25f));   // slump
            EmitSignal(SignalName.Died);
        }
    }

    public void AddPenance(float amount) => Penance = Mathf.Clamp(Penance + amount, 0, MaxPenance);

    public bool TrySpendPenance(float amount)
    {
        if (Penance < amount) return false;
        Penance -= amount;
        return true;
    }

    /// <summary>Spend everything (the Grief Bell's toll). Returns how much was spent.</summary>
    public float SpendAllPenance()
    {
        float p = Penance;
        Penance = 0;
        return p;
    }
}
