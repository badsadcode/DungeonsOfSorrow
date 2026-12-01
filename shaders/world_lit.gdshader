// Level geometry, enemies and props: chunky nearest-filtered texture + stepped lighting.
shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back;

#include "res://shaders/retro_light.gdshaderinc"

uniform sampler2D albedo_tex : source_color, filter_nearest_mipmap_anisotropic, repeat_enable, hint_default_white;
uniform vec4 tint : source_color = vec4(1.0);
uniform vec2 uv_scale = vec2(1.0);
uniform vec4 emission_color : source_color = vec4(0.0, 0.0, 0.0, 1.0);
uniform float emission_energy = 0.0;
// Hit flash: 0 = normal, 1 = fully white (set per instance by enemies when hurt).
instance uniform float flash = 0.0;

void fragment() {
	vec3 albedo = texture(albedo_tex, UV * uv_scale).rgb * tint.rgb;
	ALBEDO = mix(albedo, vec3(1.0), flash);
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
	EMISSION = emission_color.rgb * emission_energy + vec3(flash * 2.0);
}
