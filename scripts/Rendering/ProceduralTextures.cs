using System;
using Godot;
using static DungeonsOfSorrow.Rendering.SorrowPalette;

namespace DungeonsOfSorrow.Rendering;

/// <summary>
/// Placeholder textures painted in code from the Sorrow palette, 64x64 like Quake's (NoorLevel's
/// UVs repeat every 2 m, so that's 32 texels per metre). All tile seamlessly. Replace any of them
/// with a hand-painted PNG later: the material library just needs a Texture2D.
/// </summary>
public static class ProceduralTextures
{
    public const int Size = 64;

    static Texture2D _wall, _floor, _ceiling, _water, _lava, _slime, _spikes, _sky, _grain;

    public static Texture2D Wall => _wall ??= Paint(PaintWall);
    public static Texture2D Floor => _floor ??= Paint(PaintFloor);
    public static Texture2D Ceiling => _ceiling ??= Paint(PaintCeiling);
    public static Texture2D Water => _water ??= Paint((x, y) => Shade(Ramp.Teal, 0.25f + Fbm(x, y, 4, 3, 11) * 0.35f));
    public static Texture2D Lava => _lava ??= Paint((x, y) => Shade(Ramp.Fullbright, 0.30f + Fbm(x, y, 4, 3, 12) * 0.55f));
    public static Texture2D Slime => _slime ??= Paint((x, y) => Shade(Ramp.Bile, 0.25f + Fbm(x, y, 4, 3, 13) * 0.45f));
    public static Texture2D Spikes => _spikes ??= Paint(PaintSpikes);
    public static Texture2D Sky => _sky ??= Paint(PaintSky);
    /// <summary>Grey noise to multiply with a tint: gives flat-coloured placeholder models some grit.</summary>
    public static Texture2D Grain => _grain ??= Paint((x, y) =>
    {
        float v = 0.75f + Fbm(x, y, 8, 2, 14) * 0.25f + (Hash(x, y, 15) - 0.5f) * 0.12f;
        return new Color(v, v, v);
    });

    // ---- painters -------------------------------------------------------------------------

    /// <summary>Castle bricks: 16x8, every other row offset, a few mossy or ashen ones.</summary>
    static Color PaintWall(int x, int y)
    {
        int row = y / 8;
        int bx = (x + (row % 2) * 8) % Size;
        int brick = bx / 16 + row * 4;
        bool mortar = y % 8 == 7 || bx % 16 == 15;
        if (mortar) return Shade(Ramp.Slate, 1);

        float n = Fbm(x, y, 8, 3, 1);
        float v = 0.38f + Hash(brick, row, 2) * 0.18f + n * 0.2f;
        if (y % 8 == 0 || bx % 16 == 0) v += 0.07f;            // lit top/left edge
        if (y % 8 == 6 || bx % 16 == 14) v -= 0.08f;           // shadowed bottom/right edge
        if (Hash(x, y, 3) > 0.94f) v -= 0.15f;                 // pits
        var ramp = Hash(brick, row, 4) > 0.8f ? Ramp.Ash : Ramp.Slate;
        if (Fbm(x, y, 4, 2, 5) > 0.68f) ramp = Ramp.Moss;       // damp patches
        return Shade(ramp, v);
    }

    /// <summary>Flagstones: 32x32 slabs with dark grout, cracks and grime.</summary>
    static Color PaintFloor(int x, int y)
    {
        int gx = x % 32, gy = y % 32;
        if (gx < 1 || gy < 1) return Shade(Ramp.Ash, 1);
        int slab = x / 32 + (y / 32) * 2;
        float v = 0.35f + Hash(slab, 0, 6) * 0.15f + Fbm(x, y, 8, 3, 7) * 0.22f;
        if (gx == 1 || gy == 1) v += 0.06f;
        float crack = MathF.Abs(Fbm(x, y, 4, 2, 8) - 0.5f);
        if (crack < 0.015f) v -= 0.2f;
        var ramp = Hash(slab, 1, 9) > 0.5f ? Ramp.Bone : Ramp.Ash;
        return Shade(ramp, v);
    }

    /// <summary>Rough dark stone with soot.</summary>
    static Color PaintCeiling(int x, int y)
    {
        float v = 0.18f + Fbm(x, y, 8, 3, 10) * 0.25f + (Hash(x, y, 16) - 0.5f) * 0.06f;
        return Shade(Ramp.Slate, v);
    }

    static Color PaintSpikes(int x, int y)
    {
        int cx = x % 8, cy = y % 8;
        float d = MathF.Abs(cx - 3.5f) + MathF.Abs(cy - 3.5f);
        float v = d < 2.5f ? 0.75f - d * 0.15f : 0.15f + Fbm(x, y, 8, 2, 17) * 0.2f;
        return Shade(d < 2.5f ? Ramp.Rust : Ramp.Blood, v);
    }

    static Color PaintSky(int x, int y)
    {
        float n = Fbm(x, y, 4, 4, 18);
        return n > 0.55f ? Shade(Ramp.Ash, 0.25f + (n - 0.55f) * 1.4f) : Shade(Ramp.Bruise, 0.12f + n * 0.3f);
    }

    // ---- noise (tileable: the lattice wraps at `period`) ----------------------------------

    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777216f;
        }
    }

    static float ValueNoise(float x, float y, int period, int seed)
    {
        int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3 - 2 * fx);
        fy = fy * fy * (3 - 2 * fy);
        int Wrap(int v) => ((v % period) + period) % period;
        float a = Hash(Wrap(x0), Wrap(y0), seed), b = Hash(Wrap(x0 + 1), Wrap(y0), seed);
        float c = Hash(Wrap(x0), Wrap(y0 + 1), seed), d = Hash(Wrap(x0 + 1), Wrap(y0 + 1), seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    /// <summary>Fractal noise in 0..1. basePeriod = lattice cells across the texture.</summary>
    static float Fbm(int px, int py, int basePeriod, int octaves, int seed)
    {
        float sum = 0, amp = 0.5f, norm = 0;
        int period = basePeriod;
        for (int o = 0; o < octaves; o++)
        {
            float s = period / (float)Size;
            sum += ValueNoise(px * s, py * s, period, seed + o * 31) * amp;
            norm += amp;
            amp *= 0.5f;
            period *= 2;
        }
        return sum / norm;
    }

    static Texture2D Paint(Func<int, int, Color> painter)
    {
        var img = Image.CreateEmpty(Size, Size, false, Image.Format.Rgb8);
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                img.SetPixel(x, y, painter(x, y));
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    }
}
