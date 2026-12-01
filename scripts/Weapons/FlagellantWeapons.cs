using DungeonsOfSorrow.Combat;
using Godot;
using static DungeonsOfSorrow.Rendering.SorrowPalette;

namespace DungeonsOfSorrow.Weapons;

// The Flagellant's arsenal, as code-built placeholders. Each one: BuildModel() makes the
// look (swap it for Tom's .glb later, keeping the grip at the origin and the handle along +Y),
// Configure() makes the feel. Left click: the weapon's swing. Right click: a Penance ability.

/// <summary>Weapon 1. Barbed multi-tailed whip: fast, wide, light.</summary>
public partial class Scourge : MeleeWeapon
{
    public override string DisplayName => "Scourge";
    public override string AltName => "Flay";
    public override float AltCost => 15f;

    protected override Node3D BuildModel()
    {
        var m = new Node3D { Name = "Scourge" };
        Part(m, Cylinder(0.022f, 0.30f), Mat(Ramp.Leather, 6), new Vector3(0, 0.15f, 0));
        Part(m, Sphere(0.035f), Mat(Ramp.Brass, 9), Vector3.Zero);
        Part(m, Cylinder(0.03f, 0.03f), Mat(Ramp.Brass, 8), new Vector3(0, 0.30f, 0));
        for (int i = 0; i < 5; i++)
        {
            var tail = new Node3D { Position = new Vector3(0, 0.31f, 0), RotationDegrees = new Vector3(155f + i * 3f, i * 72f, 12f) };
            m.AddChild(tail);
            Part(tail, Box(0.012f, 0.40f, 0.012f), Mat(Ramp.Rust, 5), new Vector3(0, 0.20f, 0));
            Part(tail, Box(0.03f, 0.04f, 0.03f), Mat(Ramp.Blood, 6), new Vector3(0, 0.41f, 0));
        }
        return m;
    }

    protected override void Configure()
    {
        PrimarySwing = new Swing
        {
            Windup = P(0.12f, 0.08f, 0.05f, 10, -10, -40),
            Strike = P(-0.28f, -0.12f, -0.15f, -80, 25, 50),
            WindupTime = 0.08f, StrikeTime = 0.07f, RecoverTime = 0.16f,
            OnHit = () => StandardHit(damage: 14f, range: 2.2f, arcDegrees: 100f, knockback: 2f),
        };
        AltSwing = new Swing
        {
            Windup = P(0.2f, 0f, 0.1f, 0, -60, -70),
            Strike = P(-0.3f, 0f, -0.1f, 0, 120, 70),
            WindupTime = 0.12f, StrikeTime = 0.18f, RecoverTime = 0.25f,
            OnHit = Flay,
        };
    }

    /// <summary>A full spin: everything around you gets lashed.</summary>
    void Flay()
    {
        var centre = Player.GlobalPosition + Vector3.Up * 0.9f;
        foreach (var e in MeleeQuery.InRadius(Player, centre, 2.8f))
        {
            var away = (e.GlobalPosition - Player.GlobalPosition) with { Y = 0 };
            ((IDamageable)e).TakeDamage(new DamageInfo { Amount = 22f, Direction = away, Knockback = 5f, Source = Player });
            Effects.Burst(EffectsParent, e.GlobalPosition + Vector3.Up * 0.9f, Shade(Ramp.Blood, 9), 14, 3f);
        }
        Effects.Ring(EffectsParent, Player.GlobalPosition, 2.8f, Shade(Ramp.Blood, 10), 0.3f);
        Player.Weapons.Kick(0.04f);
    }
}

/// <summary>Weapon 2. A burning censer on a chain (the chain is simulated). Alt leaves burning incense.</summary>
public partial class CenserFlail : MeleeWeapon
{
    public override string DisplayName => "Censer-Flail";
    public override string AltName => "Incense";
    public override float AltCost => 20f;

    const int Links = 6;
    const float LinkLength = 0.07f;

    Node3D _anchor;
    Node3D[] _links;
    Node3D _head;
    Vector3[] _p, _prev;
    bool _settled;

    protected override Node3D BuildModel()
    {
        var m = new Node3D { Name = "CenserFlail" };
        Part(m, Cylinder(0.025f, 0.42f), Mat(Ramp.Leather, 5), new Vector3(0, 0.21f, 0));
        Part(m, Cylinder(0.035f, 0.04f), Mat(Ramp.Brass, 9), new Vector3(0, 0.43f, 0));
        _anchor = new Node3D { Name = "ChainAnchor", Position = new Vector3(0, 0.46f, 0) };
        m.AddChild(_anchor);

        // Chain and head live in world space (TopLevel) so they swing with real momentum.
        _links = new Node3D[Links];
        for (int i = 0; i < Links; i++)
        {
            _links[i] = new Node3D { TopLevel = true, Name = $"Link{i}" };
            m.AddChild(_links[i]);
            Part(_links[i], Box(0.018f, LinkLength, 0.018f), Mat(Ramp.Brass, 5), Vector3.Zero);
        }
        _head = new Node3D { TopLevel = true, Name = "Censer" };
        m.AddChild(_head);
        Part(_head, Sphere(0.085f), Mat(Ramp.Brass, 8), new Vector3(0, -0.085f, 0));
        Part(_head, Cylinder(0.088f, 0.025f), Rendering.RetroMaterials.Glow(Shade(Ramp.Ember, 13), 4f), new Vector3(0, -0.07f, 0));
        Part(_head, Cylinder(0.03f, 0.04f), Mat(Ramp.Brass, 10), new Vector3(0, 0.0f, 0));
        var glow = new OmniLight3D
        {
            LightColor = Shade(Ramp.Ember, 13), LightEnergy = 1.4f, OmniRange = 4.5f,
            Position = new Vector3(0, -0.08f, 0), LightVolumetricFogEnergy = 2f,
        };
        _head.AddChild(glow);
        glow.AddChild(new Rendering.LightStyle { Pattern = Rendering.LightStyle.Library[2] });
        return m;
    }

    protected override void Configure()
    {
        PrimarySwing = new Swing
        {
            Windup = P(0.18f, 0.12f, 0.08f, 25, -15, -50),
            Strike = P(-0.30f, -0.15f, -0.22f, -95, 30, 55),
            WindupTime = 0.18f, StrikeTime = 0.14f, RecoverTime = 0.30f,
            OnHit = () => StandardHit(damage: 28f, range: 2.6f, arcDegrees: 70f, knockback: 4f),
        };
        AltSwing = new Swing
        {
            Windup = P(0.18f, 0.2f, 0.1f, 40, -15, -50),
            Strike = P(-0.25f, -0.2f, -0.3f, -110, 20, 40),
            WindupTime = 0.22f, StrikeTime = 0.14f, RecoverTime = 0.35f,
            OnHit = () =>
            {
                StandardHit(damage: 28f, range: 2.6f, arcDegrees: 70f, knockback: 4f);
                SpawnIncense();
            },
        };
    }

    void SpawnIncense()
    {
        var forward = AimForward;
        var spot = MeleeQuery.WallHit(Player, AimOrigin, AimOrigin + forward * 3f) is Vector3 wall
            ? wall - forward * 0.4f
            : AimOrigin + forward * 3f;
        if (MeleeQuery.WallHit(Player, spot, spot + Vector3.Down * 4f) is Vector3 floor) spot = floor;
        var cloud = new SmokeCloud();
        EffectsParent.AddChild(cloud);
        cloud.GlobalPosition = spot + Vector3.Up * 0.2f;
    }

    public override void Equip()
    {
        base.Equip();
        _settled = false;
    }

    public override void _Process(double delta)
    {
        if (!Visible || _anchor == null || !_anchor.IsInsideTree()) return;
        float dt = Mathf.Min((float)delta, 1f / 30f);
        var anchor = _anchor.GlobalPosition;

        // Teleported, respawned or just equipped? Re-hang the chain instead of letting it
        // stretch across the room.
        if (_p != null && _p[1].DistanceTo(anchor) > 1f) _settled = false;
        if (!_settled || _p == null)
        {
            _p = new Vector3[Links + 1];
            _prev = new Vector3[Links + 1];
            for (int i = 0; i <= Links; i++) _p[i] = _prev[i] = anchor + Vector3.Down * LinkLength * i;
            _settled = true;
        }

        // Verlet: keep last frame's motion (with damping), add gravity, then fix the link lengths.
        _p[0] = anchor;
        var g = new Vector3(0, -9.8f, 0) * dt * dt;
        for (int i = 1; i <= Links; i++)
        {
            var v = (_p[i] - _prev[i]) * 0.985f;
            _prev[i] = _p[i];
            _p[i] += v + g;
        }
        for (int iter = 0; iter < 8; iter++)
        {
            _p[0] = anchor;
            for (int i = 0; i < Links; i++)
            {
                var d = _p[i + 1] - _p[i];
                float len = d.Length();
                if (len < 1e-6f) continue;
                var corr = d * ((len - LinkLength) / len);
                if (i == 0) _p[1] -= corr;
                else { _p[i] += corr * 0.5f; _p[i + 1] -= corr * 0.5f; }
            }
        }

        for (int i = 0; i < Links; i++)
            _links[i].GlobalTransform = Segment(_p[i], _p[i + 1]);
        var tail = _p[Links] - _p[Links - 1];
        _head.GlobalTransform = Segment(_p[Links] - tail, _p[Links]) with { Origin = _p[Links] };
    }

    /// <summary>A transform at the middle of a..b with +Y pointing from b to a.</summary>
    static Transform3D Segment(Vector3 a, Vector3 b)
    {
        var y = (a - b).Normalized();
        if (y == Vector3.Zero) y = Vector3.Up;
        var x = Mathf.Abs(y.Dot(Vector3.Forward)) > 0.95f ? y.Cross(Vector3.Right).Normalized() : y.Cross(Vector3.Forward).Normalized();
        var z = x.Cross(y);
        return new Transform3D(new Basis(x, y, z), (a + b) * 0.5f);
    }
}

/// <summary>Weapon 3. Two-handed maul: slow and brutal. Alt slams the ground.</summary>
public partial class PenitentsMaul : MeleeWeapon
{
    public override string DisplayName => "Penitent's Maul";
    public override string AltName => "Contrition";
    public override float AltCost => 30f;

    protected override Node3D BuildModel()
    {
        var m = new Node3D { Name = "Maul" };
        Part(m, Cylinder(0.03f, 0.80f), Mat(Ramp.Leather, 5), new Vector3(0, 0.30f, 0));
        Part(m, Box(0.15f, 0.15f, 0.32f), Mat(Ramp.Slate, 7), new Vector3(0, 0.72f, 0));
        Part(m, Box(0.17f, 0.17f, 0.03f), Mat(Ramp.Brass, 8), new Vector3(0, 0.72f, 0.1f));
        Part(m, Box(0.17f, 0.17f, 0.03f), Mat(Ramp.Brass, 8), new Vector3(0, 0.72f, -0.1f));
        Part(m, Cylinder(0.04f, 0.1f, 0f), Mat(Ramp.Rust, 7), new Vector3(0, 0.84f, 0));
        return m;
    }

    protected override void Configure()
    {
        IdlePose = P(-0.12f, -0.05f, 0f, -25, 15, 25);
        PrimarySwing = new Swing
        {
            Windup = P(0.1f, 0.15f, 0.12f, 30, 0, -60),
            Strike = P(-0.32f, -0.2f, -0.25f, -100, 20, 50),
            WindupTime = 0.32f, StrikeTime = 0.12f, RecoverTime = 0.45f,
            OnHit = () => StandardHit(damage: 55f, range: 2.4f, arcDegrees: 60f, knockback: 7f),
        };
        AltSwing = new Swing
        {
            Windup = P(0f, 0.3f, 0.15f, 45, 0, 0),
            Strike = P(0f, -0.35f, -0.25f, -120, 0, 0),
            WindupTime = 0.35f, StrikeTime = 0.1f, RecoverTime = 0.5f,
            OnHit = Slam,
        };
    }

    /// <summary>Ground slam: a shockwave that hurts and throws everything nearby.</summary>
    void Slam()
    {
        const float radius = 5f;
        var forward = AimForward with { Y = 0 };
        var spot = Player.GlobalPosition + forward.Normalized() * 1.2f;
        foreach (var e in MeleeQuery.InRadius(Player, spot, radius))
        {
            float falloff = 1f - Mathf.Clamp(e.GlobalPosition.DistanceTo(spot) / radius, 0f, 1f);
            var away = (e.GlobalPosition - spot) with { Y = 0 };
            ((IDamageable)e).TakeDamage(new DamageInfo { Amount = 10f + 45f * falloff, Direction = away + Vector3.Up * 0.6f, Knockback = 9f, Source = Player });
        }
        Effects.Ring(EffectsParent, spot, radius, Shade(Ramp.Ember, 12));
        Effects.Burst(EffectsParent, spot, Shade(Ramp.Ash, 9), 30, 3f, 0.05f, 0.7f, spread: 50f);
        Player.Weapons.Kick(0.12f);
    }
}

/// <summary>
/// Weapon 4 (assembled from pieces in the full game; always available in Milestone 0).
/// A great bronze bell. Alt tolls it: spends ALL Penance, stuns and hurts everything nearby,
/// harder the more Penance you had.
/// </summary>
public partial class GriefBell : MeleeWeapon
{
    public override string DisplayName => "The Grief Bell";
    public override string AltName => "Toll";
    public override float AltCost => 25f;

    protected override Node3D BuildModel()
    {
        var m = new Node3D { Name = "GriefBell" };
        Part(m, Cylinder(0.028f, 0.60f), Mat(Ramp.Leather, 4), new Vector3(0, 0.30f, 0));
        Part(m, Cylinder(0.17f, 0.24f, 0.07f), Mat(Ramp.Brass, 8), new Vector3(0, 0.74f, 0));
        Part(m, Sphere(0.05f), Mat(Ramp.Brass, 11), new Vector3(0, 0.88f, 0));
        Part(m, Sphere(0.04f), Mat(Ramp.Slate, 4), new Vector3(0, 0.63f, 0));
        Part(m, Cylinder(0.172f, 0.02f), Rendering.RetroMaterials.Glow(Shade(Ramp.Candle, 13), 2.5f), new Vector3(0, 0.66f, 0));
        return m;
    }

    protected override void Configure()
    {
        IdlePose = P(-0.05f, -0.1f, 0f, -20, 10, 15);
        PrimarySwing = new Swing
        {
            Windup = P(0.15f, 0.12f, 0.1f, 25, -10, -55),
            Strike = P(-0.3f, -0.15f, -0.25f, -95, 25, 50),
            WindupTime = 0.30f, StrikeTime = 0.15f, RecoverTime = 0.5f,
            OnHit = () => StandardHit(damage: 40f, range: 2.6f, arcDegrees: 80f, knockback: 5f),
        };
        AltSwing = new Swing
        {
            Windup = P(0f, 0.15f, -0.05f, 0, 0, -35),
            Strike = P(0f, 0.15f, -0.05f, 0, 0, 35),
            WindupTime = 0.15f, StrikeTime = 0.12f, RecoverTime = 0.45f,
            HitAt = 0.5f,
            OnHit = Toll,
        };
    }

    protected override bool TryBeginAlt() => Player.Penance >= AltCost;

    void Toll()
    {
        float spent = Player.SpendAllPenance();
        float radius = 6f + spent * 0.06f;
        float stun = 1.5f + spent / 40f;
        foreach (var e in MeleeQuery.InRadius(Player, Player.GlobalPosition, radius))
        {
            ((IDamageable)e).TakeDamage(new DamageInfo { Amount = spent * 0.9f, Direction = e.GlobalPosition - Player.GlobalPosition, Knockback = 3f, Source = Player });
            (e as IStunnable)?.Stun(stun);
        }
        Effects.Ring(EffectsParent, Player.GlobalPosition, radius, Shade(Ramp.Candle, 13), 0.7f);
        Player.Weapons.Kick(0.08f);
        Player.Weapons.Notify($"TOLL  ({spent:0} Penance)");
    }
}
