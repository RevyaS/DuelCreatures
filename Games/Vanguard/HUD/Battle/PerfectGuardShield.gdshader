shader_type canvas_item;

// A picture of bright outlines on black, shown as the outlines only: the darker, the more see-through.
uniform vec4 tint : source_color = vec4(0.35, 0.75, 1.0, 1.0);
// The higher, the less is left of what lies between the outlines
uniform float sharpness : hint_range(1.0, 12.0, 0.1) = 9.0;
uniform float strength : hint_range(0.0, 4.0, 0.05) = 1.3;
// How far the brightest parts go towards white, as if they glowed
uniform float whitening : hint_range(0.0, 1.0, 0.05) = 0.5;

void fragment() {
	vec4 picture = texture(TEXTURE, UV);
	float light = pow(dot(picture.rgb, vec3(0.299, 0.587, 0.114)), sharpness);
	// COLOR's alpha so far: the picture's own, the node's fading, and nothing in a nine-patch's middle when it isn't drawn
	COLOR = vec4(mix(tint.rgb, vec3(1.0), light * whitening), clamp(light * strength, 0.0, 1.0) * COLOR.a * tint.a);
}
