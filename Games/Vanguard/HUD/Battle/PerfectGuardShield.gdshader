shader_type canvas_item;

// A picture of bright outlines on black, shown as the outlines only: the darker, the more see-through.
uniform vec4 tint : source_color = vec4(0.35, 0.75, 1.0, 1.0);
// The higher, the less is left of what lies between the outlines
uniform float sharpness : hint_range(1.0, 12.0, 0.1) = 9.0;
uniform float strength : hint_range(0.0, 4.0, 0.05) = 1.3;

void fragment() {
	vec4 picture = texture(TEXTURE, UV);
	float light = pow(dot(picture.rgb, vec3(0.299, 0.587, 0.114)), sharpness);
	// The brightest parts go towards white, as if they glowed
	COLOR = vec4(mix(tint.rgb, vec3(1.0), light * 0.5), clamp(light * strength, 0.0, 1.0) * picture.a * tint.a);
}
