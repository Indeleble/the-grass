// SPIKE — NO PARA PRODUCCIÓN / SP-8: settler animated by a vertex animation texture (ADR-0018 D11). UV2.x = vertex id; INSTANCE_CUSTOM = (clip, phase, load, hash) / 2026-12-06
shader_type spatial;
uniform sampler2D vat : filter_nearest, repeat_disable;
uniform int frames_per_clip = 32;
uniform vec3 cloth : source_color = vec3(0.35, 0.3, 0.55);
varying vec4 custom;
void vertex() {
	custom = INSTANCE_CUSTOM;
	int vid = int(UV2.x + 0.5);
	int clip = int(custom.x + 0.5);
	int frame = clip * frames_per_clip + int(fract(custom.y) * float(frames_per_clip)) % frames_per_clip;
	VERTEX = texelFetch(vat, ivec2(vid, frame), 0).rgb;
}
void fragment() {
	ALBEDO = mix(cloth, vec3(0.8, 0.6, 0.45), step(1.62, custom.z)) * (0.8 + 0.4 * custom.w);
	ROUGHNESS = 0.9;
}
