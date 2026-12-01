using System;
using System.Threading.Tasks;
using Godot;

namespace DungeonsOfSorrow.Rendering;

/// <summary>
/// The Sorrow palette: our own 256 colours, 16 ramps of 16 shades (0 = darkest, 15 = brightest).
/// Every procedural texture is painted from these ramps, and the post pass snaps the whole screen
/// to them, which is most of what makes the game read as "software rendered".
/// Want to change the mood of the whole game? Change the key colours below.
/// </summary>
public static class SorrowPalette
{
    public enum Ramp
    {
        Ash, Bone, Rust, Blood, Ember, Candle, Moss, Bile,
        Teal, ColdBlue, Bruise, Flesh, Leather, Brass, Slate, Fullbright,
    }

    public const int RampCount = 16;
    public const int Shades = 16;

    // dark (shade 0), mid (shade ~7.5), light (shade 15)
    static readonly (string Dark, string Mid, string Light)[] Keys =
    {
        ("#0b0a0c", "#5a5654", "#d8d2c8"), // Ash
        ("#120e0a", "#8a7b62", "#efe4c8"), // Bone
        ("#120805", "#7a3a1e", "#d98a52"), // Rust
        ("#100204", "#7a1018", "#e0505a"), // Blood
        ("#140602", "#b0400e", "#ffb060"), // Ember
        ("#120c02", "#a07a20", "#fff0a0"), // Candle
        ("#060a04", "#3e5a24", "#a8c070"), // Moss
        ("#080a02", "#6a7a14", "#d8e860"), // Bile
        ("#020a0a", "#1e5a58", "#80d0c0"), // Teal (drowned)
        ("#04060e", "#2a4078", "#a0c0f0"), // ColdBlue
        ("#0a040e", "#4e2a66", "#c090e0"), // Bruise
        ("#120806", "#8a5a48", "#f0c0a8"), // Flesh
        ("#0c0704", "#5e4028", "#c09060"), // Leather
        ("#0c0a04", "#7a6430", "#f0d890"), // Brass
        ("#07080a", "#4a5058", "#b8c0c8"), // Slate
        ("#200400", "#ff5000", "#ffffe0"), // Fullbright (lava, flames, ghost eyes)
    };

    static Color[] _colors;
    static ImageTexture3D _lut;

    /// <summary>All 256 colours, ramp-major: index = ramp * 16 + shade.</summary>
    public static Color[] All => _colors ??= Build();

    public static Color Shade(Ramp ramp, int shade) =>
        All[(int)ramp * Shades + Math.Clamp(shade, 0, Shades - 1)];

    /// <summary>A shade picked by brightness 0..1.</summary>
    public static Color Shade(Ramp ramp, float brightness) =>
        Shade(ramp, (int)MathF.Round(Math.Clamp(brightness, 0f, 1f) * (Shades - 1)));

    static Color[] Build()
    {
        var colors = new Color[RampCount * Shades];
        for (int r = 0; r < RampCount; r++)
        {
            var dark = Color.FromHtml(Keys[r].Dark);
            var mid = Color.FromHtml(Keys[r].Mid);
            var light = Color.FromHtml(Keys[r].Light);
            for (int s = 0; s < Shades; s++)
            {
                float t = s / (float)(Shades - 1);
                colors[r * Shades + s] = t < 0.5f ? dark.Lerp(mid, t / 0.5f) : mid.Lerp(light, (t - 0.5f) / 0.5f);
            }
        }
        return colors;
    }

    /// <summary>
    /// A size^3 lookup table: any sRGB colour -> its nearest palette colour. Built once (~0.1 s,
    /// on all cores) and cached. The post shader reads it with texelFetch.
    /// </summary>
    public static ImageTexture3D Lut(int size = 64)
    {
        if (_lut != null) return _lut;
        var pal = All;
        var slices = new byte[size][];
        Parallel.For(0, size, z =>
        {
            var data = new byte[size * size * 3];
            float b = z / (float)(size - 1);
            for (int y = 0; y < size; y++)
            {
                float g = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float r = x / (float)(size - 1);
                    int best = 0;
                    float bestD = float.MaxValue;
                    for (int i = 0; i < pal.Length; i++)
                    {
                        // "redmean" distance: cheap and much closer to how eyes judge colour than plain RGB
                        float rm = (r + pal[i].R) * 0.5f;
                        float dr = r - pal[i].R, dg = g - pal[i].G, db = b - pal[i].B;
                        float d = (2f + rm) * dr * dr + 4f * dg * dg + (3f - rm) * db * db;
                        if (d < bestD) { bestD = d; best = i; }
                    }
                    int o = (y * size + x) * 3;
                    data[o] = (byte)(pal[best].R * 255f + 0.5f);
                    data[o + 1] = (byte)(pal[best].G * 255f + 0.5f);
                    data[o + 2] = (byte)(pal[best].B * 255f + 0.5f);
                }
            }
            slices[z] = data;
        });

        var images = new Godot.Collections.Array<Image>();
        foreach (var slice in slices)
            images.Add(Image.CreateFromData(size, size, false, Image.Format.Rgb8, slice));
        _lut = new ImageTexture3D();
        _lut.Create(Image.Format.Rgb8, size, size, size, false, images);
        return _lut;
    }

    /// <summary>The palette as a 16x16 image (one ramp per row), handy for artists. Saved by F12 in game.</summary>
    public static Image ToImage()
    {
        var img = Image.CreateEmpty(RampCount, Shades, false, Image.Format.Rgb8);
        for (int r = 0; r < RampCount; r++)
            for (int s = 0; s < Shades; s++)
                img.SetPixel(s, r, Shade((Ramp)r, s));
        return img;
    }
}
