shader_type canvas_item;

// Makes a still card art move. The texture is the art; the mask says where each effect shows, one per colour channel:
// red sways, green shines, blue glows (black: nothing). The other three are seamless patterns any card can share.
// How to draw a mask: docs/Living card guide.txt

uniform sampler2D mask : repeat_disable, filter_linear, hint_default_black;
// Which way the art is pushed, in red (x) and green (y); half is still
uniform sampler2D flow : repeat_enable, filter_linear;
uniform sampler2D shine_pattern : repeat_enable, filter_linear;
uniform sampler2D glow_pattern : repeat_enable, filter_linear;

// The furthest the art is pushed, as a ratio of its size
uniform float sway : hint_range(0.0, 0.2) = 0.0175;
uniform float shine : hint_range(0.0, 4.0) = 1.1;
uniform float glow : hint_range(0.0, 4.0) = 0.9;
uniform vec3 glow_color : source_color = vec3(1.0, 0.45, 0.85);
uniform float loop_seconds : hint_range(0.5, 30.0) = 4.0;
// How much the flow bends the shine and glow patterns too, so they don't slide by as a flat picture
uniform float pattern_bend : hint_range(0.0, 1.0) = 0.15;

void fragment() {
	// Every pattern moves by its whole size in a loop, so the end meets the start
	float t = TIME / loop_seconds;
	vec3 strength = texture(mask, UV).rgb;
	vec2 push = texture(flow, UV + vec2(t, -t)).rg - 0.5;

	vec4 art = texture(TEXTURE, UV + push * 2.0 * sway * strength.r);
	float shining = texture(shine_pattern, UV + vec2(-t, t) + push * pattern_bend).r * strength.g;
	float glowing = texture(glow_pattern, UV + vec2(t, -t) + push * pattern_bend).r * strength.b;

	COLOR = vec4(art.rgb * (1.0 + shining * shine) + glow_color * glowing * glow, art.a);
}
