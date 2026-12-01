namespace DungeonsOfSorrow.Core;

/// <summary>Physics layer bits. Names match [layer_names] in project.godot.</summary>
public static class Layers
{
    public const uint World = 1 << 0;
    public const uint Player = 1 << 1;
    public const uint Enemies = 1 << 2;
}
