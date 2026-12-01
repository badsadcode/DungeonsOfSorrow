// Shared "remembered Quake" lighting.
// Quake's software renderer had a limited number of light levels, so light fell off in visible
// rings. We step each light's contribution into `retro_light_steps` bands (0 = smooth, modern).
// The value is a global shader parameter, set from the active VisualProfile.

global uniform int retro_light_steps;

void light() {
	float lit = clamp(dot(NORMAL, LIGHT), 0.0, 1.0) * ATTENUATION;
	if (retro_light_steps > 0) {
		float steps = float(retro_light_steps);
		lit = floor(lit * steps + 0.5) / steps;
	}
	DIFFUSE_LIGHT += lit * LIGHT_COLOR / PI;
}
