// Water, lava and slime: the classic turbulent warp (sine waves sliding the UVs around).
// Lava and slime set a high emission so they glow (fullbright) and light the fog via glow.
shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_disabled;

#include "res://shaders/retro_light.gdshaderinc"

uniform sampler2D albedo_tex : source_color, filter_nearest_mipmap, repeat_enable, hint_default_white;
uniform float alpha = 1.0;
uniform float emission_energy = 0.0;
uniform float warp_speed = 1.0;
uniform float warp_strength = 0.12;

void fragment() {
	vec2 uv = UV;
	float t = TIME * warp_speed;
	uv += vec2(sin(uv.y * 6.2831 + t), sin(uv.x * 6.2831 + t * 1.3)) * warp_strength;
	vec3 c = texture(albedo_tex, uv).rgb;
	ALBEDO = c;
	ROUGHNESS = 0.6;
	SPECULAR = 0.2;
	EMISSION = c * emission_energy;
	ALPHA = alpha;
}
