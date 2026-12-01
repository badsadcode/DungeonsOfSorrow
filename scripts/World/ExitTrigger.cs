using DungeonsOfSorrow.Core;
using DungeonsOfSorrow.Player;
using DungeonsOfSorrow.Rendering;
using Godot;
using static DungeonsOfSorrow.Rendering.SorrowPalette;

namespace DungeonsOfSorrow.World;

/// <summary>The level exit: a glowing column. Walk in and the level is done.</summary>
public partial class ExitTrigger : Area3D
{
    [Signal] public delegate void PlayerExitedLevelEventHandler();

    public void Setup(Vector3 center, Vector3 size)
    {
        Name = "Exit";
        Position = center;
        CollisionLayer = 0;
        CollisionMask = Layers.Player;
        AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(size.X * 0.6f, 0.05f, size.Z * 0.6f) },
            MaterialOverride = RetroMaterials.Glow(Shade(Ramp.Teal, 13), 3f),
            Position = new Vector3(0, -size.Y / 2 + 0.03f, 0),
        });
        AddChild(new OmniLight3D
        {
            LightColor = Shade(Ramp.Teal, 12), LightEnergy = 2f, OmniRange = 6f,
            Position = new Vector3(0, -size.Y / 2 + 0.5f, 0),
        });
        BodyEntered += body =>
        {
            if (body is PlayerController) EmitSignal(SignalName.PlayerExitedLevel);
        };
    }
}
