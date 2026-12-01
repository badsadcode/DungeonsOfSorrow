using System.Collections.Generic;
using Godot;
using static DungeonsOfSorrow.Rendering.SorrowPalette;

namespace DungeonsOfSorrow.Rendering;

/// <summary>One place that makes every material, so the whole game shares the retro shaders.</summary>
public static class RetroMaterials
{
    static readonly Shader WorldShader = GD.Load<Shader>("res://shaders/world_lit.gdshader");
    static readonly Shader ViewmodelShader = GD.Load<Shader>("res://shaders/viewmodel.gdshader");
    static readonly Shader LiquidShader = GD.Load<Shader>("res://shaders/liquid.gdshader");
    static readonly Shader SkyShader = GD.Load<Shader>("res://shaders/sky_portal.gdshader");

    static readonly Dictionary<string, Material> LevelCache = new();

    /// <summary>The material for a NoorLevel material name (floor, wall, ceiling, sky, water, hazard_*...).</summary>
    public static Material ForLevel(string name)
    {
        if (LevelCache.TryGetValue(name, out var cached)) return cached;
        Material m = name switch
        {
            "floor" => Textured(ProceduralTextures.Floor),
            "wall" => Textured(ProceduralTextures.Wall),
            "ceiling" => Textured(ProceduralTextures.Ceiling),
            "sky" => Sky(),
            "water" => Liquid(ProceduralTextures.Water, alpha: 0.72f, emission: 0.15f, speed: 0.6f),
            "hazard_lava" => Liquid(ProceduralTextures.Lava, alpha: 1f, emission: 2.5f, speed: 0.35f),
            "hazard_slime" => Liquid(ProceduralTextures.Slime, alpha: 1f, emission: 0.6f, speed: 0.5f),
            "hazard_spikes" => Textured(ProceduralTextures.Spikes),
            _ => Textured(ProceduralTextures.Wall),
        };
        LevelCache[name] = m;
        return m;
    }

    public static ShaderMaterial Textured(Texture2D tex, Color? tint = null)
    {
        var m = new ShaderMaterial { Shader = WorldShader };
        m.SetShaderParameter("albedo_tex", tex);
        m.SetShaderParameter("tint", tint ?? Colors.White);
        return m;
    }

    /// <summary>A flat palette colour with a little grain, for placeholder models.</summary>
    public static ShaderMaterial Solid(Color color, Color? emission = null, float emissionEnergy = 0f) =>
        Make(WorldShader, color, emission, emissionEnergy);

    /// <summary>Same as Solid, but for first-person weapons (never sinks into walls).</summary>
    public static ShaderMaterial Viewmodel(Color color, Color? emission = null, float emissionEnergy = 0f) =>
        Make(ViewmodelShader, color, emission, emissionEnergy);

    public static ShaderMaterial Solid(Ramp ramp, int shade) => Solid(Shade(ramp, shade));
    public static ShaderMaterial Viewmodel(Ramp ramp, int shade) => Viewmodel(Shade(ramp, shade));

    /// <summary>Unshaded glowing colour: flames, eyes, runes.</summary>
    public static StandardMaterial3D Glow(Color color, float energy = 3f) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        AlbedoColor = color,
        EmissionEnabled = true,
        Emission = color,
        EmissionEnergyMultiplier = energy,
    };

    /// <summary>Unshaded square particles coloured per particle (vertex colour).</summary>
    public static StandardMaterial3D Particle() => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        VertexColorUseAsAlbedo = true,
        BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
        TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
    };

    static ShaderMaterial Make(Shader shader, Color color, Color? emission, float emissionEnergy)
    {
        var m = new ShaderMaterial { Shader = shader };
        m.SetShaderParameter("albedo_tex", ProceduralTextures.Grain);
        m.SetShaderParameter("tint", color);
        m.SetShaderParameter("uv_scale", new Vector2(2, 2));
        if (emission != null)
        {
            m.SetShaderParameter("emission_color", emission.Value);
            m.SetShaderParameter("emission_energy", emissionEnergy);
        }
        return m;
    }

    static ShaderMaterial Liquid(Texture2D tex, float alpha, float emission, float speed)
    {
        var m = new ShaderMaterial { Shader = LiquidShader };
        m.SetShaderParameter("albedo_tex", tex);
        m.SetShaderParameter("alpha", alpha);
        m.SetShaderParameter("emission_energy", emission);
        m.SetShaderParameter("warp_speed", speed);
        return m;
    }

    static ShaderMaterial Sky()
    {
        var m = new ShaderMaterial { Shader = SkyShader };
        m.SetShaderParameter("cloud_tex", ProceduralTextures.Sky);
        return m;
    }
}
