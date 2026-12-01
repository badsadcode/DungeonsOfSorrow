// First-person weapon models. Same look as world_lit, plus Quake's old trick: squash the depth
// towards the near plane so the weapon never sinks into walls you're standing next to.
// (Godot 4.3+ uses reversed Z: the near plane is depth 1.0.)
shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back;

#include "res://shaders/retro_light.gdshaderinc"

uniform sampler2D albedo_tex : source_color, filter_nearest_mipmap_anisotropic, repeat_enable, hint_default_white;
uniform vec4 tint : source_color = vec4(1.0);
uniform vec2 uv_scale = vec2(1.0);
uniform vec4 emission_color : source_color = vec4(0.0, 0.0, 0.0, 1.0);
uniform float emission_energy = 0.0;
uniform float depth_squash = 0.08;

void vertex() {
	POSITION = PROJECTION_MATRIX * MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
	POSITION.z = mix(POSITION.w, POSITION.z, depth_squash);
}

void fragment() {
	ALBEDO = texture(albedo_tex, UV * uv_scale).rgb * tint.rgb;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
	EMISSION = emission_color.rgb * emission_energy;
}
