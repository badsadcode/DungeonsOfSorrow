using Godot;
using NoorLevel;
using Node = Godot.Node;

namespace DungeonsOfSorrow.World;

/// <summary>
/// NoorLevel works in Quake map units, Z up (32 units = 1 m = one cell).
/// Godot is Y up, metres, -Z forward. One place for the conversion so nobody gets it wrong twice.
/// </summary>
public static class LevelCoords
{
    public const float UnitsPerMetre = 32f;

    public static Vector3 ToGodot(double x, double y, double z) =>
        new((float)(x / UnitsPerMetre), (float)(z / UnitsPerMetre), (float)(-y / UnitsPerMetre));

    public static Vector3 ToGodot(Vec3 v) => ToGodot(v.X, v.Y, v.Z);

    public static Vector3 NormalToGodot(float nx, float ny, float nz) => new(nx, nz, -ny);

    /// <summary>Godot position -> NoorLevel grid cell.</summary>
    public static Cell CellOf(Level level, Vector3 p) =>
        new((int)Mathf.Floor(p.X * UnitsPerMetre / level.CellSize), (int)Mathf.Floor(-p.Z * UnitsPerMetre / level.CellSize));

    public static float HeightToGodot(double z) => (float)(z / UnitsPerMetre);

    /// <summary>A Quake "angle" (degrees, 0 = +X/east, counter-clockwise seen from above) -> Godot yaw in radians.</summary>
    public static float AngleToYaw(double quakeAngleDegrees) => Mathf.DegToRad((float)quakeAngleDegrees - 90f);
}
