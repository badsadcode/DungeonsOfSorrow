using Godot;

namespace DungeonsOfSorrow.Rendering;

/// <summary>
/// Renders the 3D world at a low resolution and stretches it to the window with nearest
/// filtering, through the retro post shader (palette, dither, underwater wobble).
/// The HUD is drawn separately at full resolution, so text stays crisp.
///
///   RetroScreen (SubViewportContainer, post shader) -> SubViewport -> your 3D world
/// </summary>
public partial class RetroScreen : SubViewportContainer
{
    public SubViewport Viewport { get; private set; }

    /// <summary>Underwater wobble, 0..1. Set by the game when the camera is below the water line.</summary>
    public float WarpAmount
    {
        set => _material.SetShaderParameter("warp_amount", value);
    }

    ShaderMaterial _material;
    VisualProfile _profile;

    public override void _Ready()
    {
        Name = "RetroScreen";
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Stretch = true;
        TextureFilter = TextureFilterEnum.Nearest;
        // We read input through the Input singleton, the container needn't forward any.
        MouseFilter = MouseFilterEnum.Ignore;

        Viewport = new SubViewport
        {
            Name = "World",
            Msaa3D = Godot.Viewport.Msaa.Disabled,
            PositionalShadowAtlasSize = 4096,
            AudioListenerEnable3D = true,
        };
        AddChild(Viewport);

        _material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/retro_post.gdshader") };
        _material.SetShaderParameter("palette_lut", SorrowPalette.Lut());
        _material.SetShaderParameter("lut_size", 64);
        Material = _material;

        GetTree().Root.SizeChanged += UpdateShrink;
    }

    public void ApplyProfile(VisualProfile profile)
    {
        _profile = profile;
        _material.SetShaderParameter("palette_enabled", profile.PaletteEnabled);
        _material.SetShaderParameter("dither_strength", profile.DitherStrength);
        RenderingServer.GlobalShaderParameterSet("retro_light_steps", profile.LightSteps);
        UpdateShrink();
    }

    void UpdateShrink()
    {
        if (_profile == null) return;
        int windowHeight = (int)GetTree().Root.Size.Y;
        StretchShrink = _profile.TargetHeight <= 0
            ? 1
            : Mathf.Max(1, Mathf.CeilToInt(windowHeight / (float)_profile.TargetHeight - 0.01f));
    }
}
