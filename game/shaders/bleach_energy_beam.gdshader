shader_type spatial;
render_mode unshaded, cull_disabled, blend_add;

// Scrolling HDR Reiatsu Energy Beam / Slash Arc Shader (Cero, Raikoho, Getsuga, Heilig Pfeil)
uniform vec4 core_color : source_color = vec4(1.0, 0.96, 0.88, 1.0);
uniform vec4 outer_color : source_color = vec4(1.0, 0.25, 0.08, 1.0);
uniform float scroll_speed = 6.5;
uniform float energy_intensity = 3.8;
uniform float alpha_fade : hint_range(0.0, 1.0) = 1.0;

void fragment() {
    float spiral = sin(UV.y * 28.0 - TIME * scroll_speed + UV.x * 12.566) * 0.5 + 0.5;
    float edge = pow(1.0 - abs(dot(normalize(NORMAL), normalize(VIEW))), 1.5);
    vec3 col = mix(core_color.rgb, outer_color.rgb, clamp(edge * 0.85 + spiral * 0.35, 0.0, 1.0));
    ALBEDO = col * energy_intensity;
    ALPHA = clamp((0.68 + spiral * 0.32) * alpha_fade, 0.0, 1.0);
}
