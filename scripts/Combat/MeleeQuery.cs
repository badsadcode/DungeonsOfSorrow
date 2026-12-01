using System.Collections.Generic;
using DungeonsOfSorrow.Core;
using Godot;

namespace DungeonsOfSorrow.Combat;

/// <summary>Who did that swing hit? A cone in front of the attacker, with line of sight.</summary>
public static class MeleeQuery
{
    public const string EnemyGroup = "enemies";

    /// <summary>Enemies within range whose centre lies inside the arc (degrees) and in plain sight.</summary>
    public static List<Node3D> InArc(Node3D attacker, Vector3 origin, Vector3 forward, float range, float arcDegrees)
    {
        var hits = new List<Node3D>();
        float cosHalf = Mathf.Cos(Mathf.DegToRad(arcDegrees * 0.5f));
        foreach (var node in attacker.GetTree().GetNodesInGroup(EnemyGroup))
        {
            if (node is not Node3D enemy || node is not IDamageable d || d.IsDead) continue;
            var to = enemy.GlobalPosition + Vector3.Up * 0.8f - origin;
            float dist = to.Length();
            if (dist > range + 0.5f) continue;                       // + body radius
            if (dist > 0.6f && to.Normalized().Dot(forward) < cosHalf) continue;
            if (!HasLineOfSight(attacker, origin, origin + to)) continue;
            hits.Add(enemy);
        }
        return hits;
    }

    /// <summary>Enemies within a radius (shockwaves, bell tolls, smoke).</summary>
    public static List<Node3D> InRadius(Node3D from, Vector3 centre, float radius)
    {
        var hits = new List<Node3D>();
        foreach (var node in from.GetTree().GetNodesInGroup(EnemyGroup))
            if (node is Node3D e && node is IDamageable d && !d.IsDead && e.GlobalPosition.DistanceTo(centre) <= radius)
                hits.Add(e);
        return hits;
    }

    public static bool HasLineOfSight(Node3D asker, Vector3 from, Vector3 to)
    {
        var query = PhysicsRayQueryParameters3D.Create(from, to, Layers.World);
        return asker.GetWorld3D().DirectSpaceState.IntersectRay(query).Count == 0;
    }

    /// <summary>First wall point along a ray, or null.</summary>
    public static Vector3? WallHit(Node3D asker, Vector3 from, Vector3 to)
    {
        var query = PhysicsRayQueryParameters3D.Create(from, to, Layers.World);
        var hit = asker.GetWorld3D().DirectSpaceState.IntersectRay(query);
        return hit.Count == 0 ? null : (Vector3)hit["position"];
    }
}
