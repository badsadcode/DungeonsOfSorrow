// Faces open to the sky (grates, skylights). Like Quake's sky brushes they're windows onto two
// cloud layers drifting at different speeds, projected on a flattened dome over the viewer.
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;

uniform sampler2D cloud_tex : source_color, filter_nearest_mipmap, repeat_enable;
uniform vec4 sky_tint : source_color = vec4(1.0);
uniform vec4 low_color : source_color = vec4(0.05, 0.03, 0.08, 1.0);
uniform float layer_scale = 0.5;

void fragment() {
	vec3 dir = normalize(mat3(INV_VIEW_MATRIX) * VERTEX);
	vec2 dome = dir.xz / (abs(dir.y) + 0.35);
	vec4 back = texture(cloud_tex, dome * layer_scale + TIME * vec2(0.010, 0.006));
	vec4 front = texture(cloud_tex, dome * layer_scale * 1.7 + TIME * vec2(0.030, 0.018));
	float m = smoothstep(0.45, 0.65, front.r + front.g);
	vec3 c = mix(back.rgb * 0.7, front.rgb, m) * sky_tint.rgb;
	ALBEDO = mix(low_color.rgb, c, smoothstep(-0.2, 0.3, dir.y));
}
