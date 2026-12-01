using DungeonsOfSorrow.Rendering;
using Godot;
using static DungeonsOfSorrow.Rendering.SorrowPalette;

namespace DungeonsOfSorrow.World;

/// <summary>
/// A wall torch (warm, flickering) or a hanging lamp (pale, steadier). The light is real and,
/// if it's among the closest to the player, casts shadows (see ShadowBudget).
/// </summary>
public partial class Torch : Node3D
{
    public bool IsTorch = true;
    public int Index;
    public OmniLight3D Light { get; private set; }

    MeshInstance3D _flame;
    double _t;

    public Torch()
    {
        Light = new OmniLight3D { Name = "Light" };
    }

    public override void _Ready()
    {
        Name = $"{(IsTorch ? "Torch" : "Lamp")}{Index}";
        var flameColor = IsTorch ? Shade(Ramp.Fullbright, 9) : Shade(Ramp.Candle, 13);

        Light.LightColor = IsTorch ? Shade(Ramp.Ember, 13) : Shade(Ramp.Candle, 12);
        Light.LightEnergy = IsTorch ? 2.2f : 1.6f;
        Light.OmniRange = IsTorch ? 9f : 11f;
        Light.OmniAttenuation = 1.2f;
        Light.LightVolumetricFogEnergy = 0.7f;
        Light.ShadowEnabled = false;
        Light.Position = new Vector3(0, 0.15f, 0);
        AddChild(Light);
        Light.AddChild(new LightStyle
        {
            Pattern = LightStyle.Library[IsTorch ? Index % 3 : 0],
            Phase = Index * 0.37f,
        });

        // Bracket and flame: tiny, they're mostly there to show where the light comes from.
        AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.08f, 0.3f, 0.08f) },
            MaterialOverride = RetroMaterials.Solid(Ramp.Leather, 4),
            Position = new Vector3(0, -0.2f, 0),
        });
        _flame = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.1f, 0.16f, 0.1f) },
            MaterialOverride = RetroMaterials.Glow(flameColor, 4f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_flame);
    }

    public override void _Process(double delta)
    {
        _t += delta;
        float s = 1f + Mathf.Sin((float)_t * 13f + Index) * 0.15f;
        _flame.Scale = new Vector3(1f, s, 1f);
    }
}
