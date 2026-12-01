using System;
using System.Collections.Generic;
using DungeonsOfSorrow.Player;
using DungeonsOfSorrow.World;
using Godot;

namespace DungeonsOfSorrow.Enemies;

/// <summary>
/// NoorLevel leaves monsters to the game, so: a few Sorrows per room, more in big rooms, none in
/// the start room or in stairwells, never too close to the player start. Seeded, so the same
/// level gets the same ambush every time.
/// </summary>
public static class EnemySpawner
{
    static readonly HashSet<string> SkipRooms = new() { "start", "stairwell", "lift", "ladder", "spiral" };

    public static List<Sorrow> Spawn(BuiltLevel level, Node3D parent, PlayerController target, int seed, float density = 1f)
    {
        var data = level.Data;
        var rng = new Random(seed * 7919 + 17);
        var spawned = new List<Sorrow>();
        foreach (var room in data.Rooms)
        {
            if (SkipRooms.Contains(room.Kind)) continue;
            int count = (int)Math.Round(Math.Clamp(room.W * room.H / 60.0, 0, 4) * density);
            for (int i = 0; i < count; i++)
            {
                for (int attempt = 0; attempt < 8; attempt++)
                {
                    var cell = new NoorLevel.Cell(room.X + rng.Next(Math.Max(1, room.W)), room.Y + rng.Next(Math.Max(1, room.H)));
                    if (!data.Spans.TryGetValue(cell, out var spans) || spans.Count == 0) continue;
                    if (data.Water.ContainsKey(cell) || data.Hazard.ContainsKey(cell)) continue;
                    var span = spans[0];
                    if (span.Ceil - span.Floor < 80) continue;   // needs ~2.5 m of headroom
                    var pos = LevelCoords.ToGodot((cell.X + 0.5) * data.CellSize, (cell.Y + 0.5) * data.CellSize, span.Floor);
                    if (pos.DistanceTo(level.PlayerStart) < 10f) continue;
                    var sorrow = new Sorrow { Target = target, Name = $"Sorrow{spawned.Count}" };
                    parent.AddChild(sorrow);
                    sorrow.GlobalPosition = pos + Vector3.Up * 0.2f;
                    spawned.Add(sorrow);
                    break;
                }
            }
        }
        return spawned;
    }
}
