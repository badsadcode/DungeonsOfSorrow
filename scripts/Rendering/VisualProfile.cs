using Godot;

namespace DungeonsOfSorrow.Rendering;

/// <summary>
/// The "Retro Dial": every look-related setting in one resource. The presets live in
/// res://visual_profiles/*.tres and F1 cycles them in game. Tweak them in the inspector.
/// </summary>
[GlobalClass]
public partial class VisualProfile : Resource
{
    /// <summary>The profile in use right now (set by the game), for code that needs to follow it.</summary>
    public static VisualProfile Current { get; set; }

    [Export] public string ProfileName = "Remembered";

    [ExportGroup("Retro")]
    /// <summary>Most lines the 3D image may have (360 = chunky, 540 = medium); pixels stay whole multiples. 0 = native resolution.</summary>
    [Export(PropertyHint.Range, "0,1080,1")] public int TargetHeight = 540;
    [Export] public bool PaletteEnabled = true;
    [Export(PropertyHint.Range, "0,1,0.05")] public float DitherStrength = 0.35f;
    /// <summary>Light bands per light (Quake-style stepped falloff). 0 = smooth.</summary>
    [Export(PropertyHint.Range, "0,32,1")] public int LightSteps = 10;
    /// <summary>Frame rate of enemy animation, unblended (original Quake models snapped between frames). 0 = smooth.</summary>
    [Export(PropertyHint.Range, "0,60,1")] public int AnimationFps = 0;

    [ExportGroup("Modern")]
    [Export] public bool VolumetricFog = true;
    [Export(PropertyHint.Range, "0,0.2,0.001")] public float FogDensity = 0.025f;
    [Export] public bool Glow = true;
    [Export] public bool Ssao = true;
    [Export] public bool Ssil = false;
    [Export] public bool Sdfgi = true;
    /// <summary>Only the N lights closest to the player cast shadows (cheap and still dramatic).</summary>
    [Export(PropertyHint.Range, "0,32,1")] public int MaxShadowedLights = 6;

    /// <summary>Fallbacks used if the .tres files are missing.</summary>
    public static VisualProfile[] BuiltInPresets() => new[]
    {
        new VisualProfile { ProfileName = "1996", TargetHeight = 360, PaletteEnabled = true, DitherStrength = 1f,
            LightSteps = 6, AnimationFps = 10, Ssao = false, Ssil = false, Sdfgi = false, MaxShadowedLights = 4 },
        new VisualProfile(),
        new VisualProfile { ProfileName = "Modern", TargetHeight = 0, PaletteEnabled = false, DitherStrength = 0f,
            LightSteps = 0, AnimationFps = 0, Ssil = true, MaxShadowedLights = 10 },
    };
}
