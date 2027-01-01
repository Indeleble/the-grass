// The fill of the terrain plan (story 101): where two bands overlap, the pixel is blended only once. The first
// fill to reach a pixel marks it in the stencil and the later ones are dropped there, so the render priority of the
// materials, set by PlanMaterials, decides which class is seen. Apart from that it draws as the StandardMaterial3D
// it replaces: unshaded, both faces, colour times pattern, the pattern widened through the UV (story 149b). Every
// design value arrives as a uniform from data/.
shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_disabled, unshaded;
stencil_mode read, write, compare_not_equal, 1;

uniform vec4 albedo : source_color;
// White for a class without a pattern.
uniform sampler2D pattern : source_color, hint_default_white, filter_nearest, repeat_enable;
uniform float uv_scale = 1.0;

void fragment() {
	vec4 texel = texture(pattern, UV * uv_scale);
	ALBEDO = albedo.rgb * texel.rgb;
	ALPHA = albedo.a * texel.a;
}
