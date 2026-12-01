using Godot;
using static DungeonsOfSorrow.Rendering.SorrowPalette;

namespace DungeonsOfSorrow.Rendering;

/// <summary>
/// The world's environment (fog, glow, AO, GI) and the moonlight that shines through grates.
/// Built in code for now so it follows the VisualProfile. Move it to a .tres when art direction
/// wants to fiddle in the inspector.
/// </summary>
public partial class Atmosphere : Node3D
{
    public WorldEnvironment WorldEnvironment { get; private set; }
    public DirectionalLight3D Moon { get; private set; }

    public override void _Ready()
    {
        Name = "Atmosphere";
        var env = new Environment
        {
            BackgroundMode = Environment.BGMode.Color,
            BackgroundColor = Shade(Ramp.Bruise, 1),
            AmbientLightSource = Environment.AmbientSource.Color,
            AmbientLightColor = Shade(Ramp.Bruise, 6),
            AmbientLightEnergy = 0.35f,
            TonemapMode = Environment.ToneMapper.Agx,
            TonemapExposure = 1.1f,

            GlowIntensity = 0.7f,
            GlowBloom = 0.04f,
            GlowHdrThreshold = 0.9f,
            GlowBlendMode = Environment.GlowBlendModeEnum.Additive,

            SsaoRadius = 1.2f,
            SsaoIntensity = 2.5f,

            SdfgiUseOcclusion = true,
            SdfgiEnergy = 0.6f,

            VolumetricFogAlbedo = Shade(Ramp.Ash, 10),
            VolumetricFogEmission = Shade(Ramp.Bruise, 2),
            VolumetricFogEmissionEnergy = 0.4f,
            VolumetricFogLength = 48f,
            VolumetricFogGIInject = 0.6f,
            VolumetricFogAnisotropy = 0.5f,
        };
        WorldEnvironment = new WorldEnvironment { Environment = env };
        AddChild(WorldEnvironment);

        // Cold moonlight, steep, so it falls through grates and skylights in shafts.
        Moon = new DirectionalLight3D
        {
            Name = "Moon",
            LightColor = Shade(Ramp.ColdBlue, 12),
            LightEnergy = 0.9f,
            ShadowEnabled = true,
            LightVolumetricFogEnergy = 3f,
            DirectionalShadowMaxDistance = 60f,
        };
        AddChild(Moon);
        Moon.RotationDegrees = new Vector3(-68f, 35f, 0f);
    }

    public void ApplyProfile(VisualProfile p)
    {
        var env = WorldEnvironment.Environment;
        env.VolumetricFogEnabled = p.VolumetricFog;
        env.VolumetricFogDensity = p.FogDensity;
        env.GlowEnabled = p.Glow;
        env.SsaoEnabled = p.Ssao;
        env.SsilEnabled = p.Ssil;
        env.SdfgiEnabled = p.Sdfgi;
    }
}
