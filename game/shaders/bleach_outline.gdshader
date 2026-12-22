shader_type spatial;
render_mode cull_front, unshaded;

// Variable-weight inverted-hull manga ink outline (distance-clamped to stay clean in crowds).
uniform vec4 outline_color : source_color = vec4(0.02, 0.02, 0.03, 1.0);
uniform float outline_width : hint_range(0.002, 0.08) = 0.022;
uniform float max_distance_scale : hint_range(1.0, 3.0) = 1.8;

void vertex() {
    vec4 world_pos = MODEL_MATRIX * vec4(VERTEX, 1.0);
    float dist = length(CAMERA_POSITION_WORLD - world_pos.xyz);
    float scale = clamp(dist * 0.09, 0.75, max_distance_scale);
    VERTEX += NORMAL * outline_width * scale;
}

void fragment() {
    ALBEDO = outline_color.rgb;
}
