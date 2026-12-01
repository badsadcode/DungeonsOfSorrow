using System.Collections.Generic;
using System.Linq;
using Godot;

namespace DungeonsOfSorrow.World;

/// <summary>
/// Dozens of torches, but only the few closest to the player cast shadows. Re-sorted a few times
/// a second; cheap, and the shadows are where you're looking anyway.
/// </summary>
public partial class ShadowBudget : Node
{
    public List<Light3D> Lights = new();
    public Node3D Target;
    public int MaxShadowed = 6;

    double _timer;

    public override void _Process(double delta)
    {
        _timer -= delta;
        if (_timer > 0 || Target == null || !IsInstanceValid(Target)) return;
        _timer = 0.25;
        var p = Target.GlobalPosition;
        var closest = Lights.Where(IsInstanceValid)
            .OrderBy(l => l.GlobalPosition.DistanceSquaredTo(p))
            .Take(MaxShadowed)
            .ToHashSet();
        foreach (var l in Lights)
            if (IsInstanceValid(l)) l.ShadowEnabled = closest.Contains(l);
    }
}
