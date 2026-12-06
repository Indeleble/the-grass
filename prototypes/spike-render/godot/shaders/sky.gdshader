// SPIKE — NO PARA PRODUCCIÓN / SP-8: sky by shader fed by global parameters (ADR-0019 D3): gradient + sun disc that follows the direct energy / 2026-12-06
shader_type sky;
uniform vec3 sky_top : source_color = vec3(0.35, 0.5, 0.8);
uniform vec3 sky_horizon : source_color = vec3(0.7, 0.78, 0.88);
uniform vec3 sun_dir = vec3(0.3, 0.7, 0.3);
uniform float direct_energy = 1.0;
void sky() {
	float t = clamp(EYEDIR.y, 0.0, 1.0);
	vec3 c = mix(sky_horizon, sky_top, sqrt(t));
	float s = max(dot(EYEDIR, normalize(sun_dir)), 0.0);
	c += vec3(1.0, 0.95, 0.8) * (pow(s, 900.0) * 6.0 + pow(s, 12.0) * 0.15) * direct_energy;
	COLOR = c;
}
