shader_type spatial;
render_mode cull_disabled, specular_disabled, diffuse_lambert_wrap, world_vertex_coords;

varying vec3 broad_normal;

void vertex() {
    // The same travelling breeze that moves the cherry sprays. UV.x holds
    // the distance that a tip can bend, with stems and stones fixed in place.
    float gust = sin(TIME*1.23 - dot(VERTEX.xz, vec2(.42,.19)));
    float ripple = sin(3.6*TIME+VERTEX.x*.86+VERTEX.z);
    VERTEX.x += UV.x*(.71*gust+.29*ripple);
    VERTEX.y += UV.x*.22*gust*ripple;
    broad_normal = mat3(VIEW_MATRIX)*NORMAL;
}

void fragment() {
    NORMAL = normalize(broad_normal);
    ALBEDO = COLOR.rgb;
    BACKLIGHT = COLOR.rgb*UV.y*.28;
}
