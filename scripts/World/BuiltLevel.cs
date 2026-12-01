using System.Collections.Generic;
using Godot;
using NoorLevel;
using Node = Godot.Node;

namespace DungeonsOfSorrow.World;

/// <summary>A NoorLevel level turned into Godot nodes, plus quick questions about it.</summary>
public partial class BuiltLevel : Node3D
{
    public Level Data { get; init; }
    public Vector3 PlayerStart { get; set; }
    public float PlayerStartYaw { get; set; }
    public List<Light3D> Lights { get; } = new();

    /// <summary>Water surface height (Godot Y) at this spot, or null if there's no water here.</summary>
    public float? WaterSurfaceAt(Vector3 p) =>
        Data.Water.TryGetValue(LevelCoords.CellOf(Data, p), out var z) ? LevelCoords.HeightToGodot(z) : null;

    /// <summary>"lava", "slime", "spikes" or null; plus the floor height of the hazard.</summary>
    public (string Kind, float FloorY)? HazardAt(Vector3 p)
    {
        var c = LevelCoords.CellOf(Data, p);
        if (!Data.Hazard.TryGetValue(c, out var kind)) return null;
        if (!Data.Spans.TryGetValue(c, out var spans) || spans.Count == 0) return null;
        return (kind, LevelCoords.HeightToGodot(spans[0].Floor));
    }
}
