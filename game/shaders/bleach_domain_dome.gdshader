shader_type spatial;
render_mode unshaded, cull_front;

// MMO-Safe Domain Bankai Inner Dome Shader:
// Players inside see a dramatic crimson-black Reiatsu skybox shift; zero global skybox mutation!
uniform vec4 domain_primary : source_color = vec4(0.18, 0.02, 0.05, 1.0);
uniform vec4 domain_accent : source_color = vec4(0.95, 0.10, 0.18, 1.0);
uniform float dome_opacity : hint_range(0.0, 1.0) = 0.78;

void fragment() {
    float horizon = clamp(UV.y, 0.0, 1.0);
    float band = sin(UV.x * 32.0 + TIME * 1.4) * 0.5 + 0.5;
    float glow = pow(1.0 - abs(horizon - 0.5) * 2.0, 3.0) * (0.55 + band * 0.45);
    ALBEDO = mix(domain_primary.rgb, domain_accent.rgb * 2.2, glow);
    ALPHA = dome_opacity;
}
