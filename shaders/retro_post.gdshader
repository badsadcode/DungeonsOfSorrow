// The "Remembered Quake" screen pass, drawn by RetroScreen (a SubViewportContainer) while it
// stretches the low-resolution 3D image up to the window with nearest filtering.
//  1. underwater wobble
//  2. ordered (Bayer 4x4) dithering, in low-res pixels
//  3. snap every pixel to the 256-colour Sorrow palette through a 3D lookup table
shader_type canvas_item;

uniform sampler3D palette_lut : filter_nearest;
uniform int lut_size = 64;
uniform bool palette_enabled = true;
uniform float dither_strength = 0.5;
uniform float warp_amount = 0.0;
uniform vec4 underwater_tint : source_color = vec4(0.55, 0.85, 0.80, 1.0);

const float BAYER[16] = float[16](0.0, 8.0, 2.0, 10.0, 12.0, 4.0, 14.0, 6.0,
                                  3.0, 11.0, 1.0, 9.0, 15.0, 7.0, 13.0, 5.0);

void fragment() {
	vec2 uv = UV;
	if (warp_amount > 0.0) {
		uv += vec2(sin(uv.y * 24.0 + TIME * 2.1), cos(uv.x * 19.0 + TIME * 1.7)) * 0.0045 * warp_amount;
	}
	vec3 c = texture(TEXTURE, uv).rgb;
	c = mix(c, c * underwater_tint.rgb, clamp(warp_amount, 0.0, 1.0));

	if (palette_enabled) {
		vec2 px = floor(uv / TEXTURE_PIXEL_SIZE);
		int i = int(mod(px.x, 4.0)) + int(mod(px.y, 4.0)) * 4;
		float b = (BAYER[i] + 0.5) / 16.0 - 0.5;
		c += b * dither_strength * 0.09;
		ivec3 cell = ivec3(clamp(c, 0.0, 1.0) * float(lut_size - 1) + 0.5);
		c = texelFetch(palette_lut, cell, 0).rgb;
	}
	COLOR = vec4(c, 1.0);
}
