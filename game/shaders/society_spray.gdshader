shader_type spatial;
render_mode cull_disabled, specular_disabled, diffuse_lambert_wrap, world_vertex_coords;

uniform sampler2D blossom : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
varying vec3 leaf_normal;

void vertex() {
    // Bend the tips further than the bases. A broad travelling gust is
    // shared by adjacent sprays, including their shadow pass.
    float gust = sin(TIME*1.23 - dot(VERTEX.xz, vec2(.42,.19)));
    float tip = (1.0-UV.y)*(.5+.5*sin(3.6*TIME+VERTEX.x*.86+VERTEX.z));
    float stem = min(1.,VERTEX.y*.32);
    VERTEX.x += stem*(.066*gust+.038*tip);
    VERTEX.y += stem*.030*tip*gust;
    leaf_normal = mat3(VIEW_MATRIX)*NORMAL;
}

void fragment() {
    vec4 petals = texture(blossom, UV);
    float flower = COLOR.a;
    float luminance = dot(petals.rgb,vec3(.44,.46,.10));
    vec3 pink = mix(petals.rgb,vec3(1.,.71,.81),.24);
    vec3 green = vec3(.32+1.18*luminance);
    vec3 base = COLOR.rgb*mix(green,pink,flower);
    // The card orientation controls the silhouette, not the light. Keep
    // broad patches of sun across neighbouring flowers seen from any side.
    NORMAL = normalize(leaf_normal);
    ALBEDO = base;
    BACKLIGHT = base*.34;
    EMISSION = base*mix(vec3(.07,.11,.09),vec3(.31,.20,.25),flower);
    // Looking down from a roof, edge-on sprays would otherwise stretch
    // low mips across long thin strips. Test the actual plane after wind.
    vec3 plane = cross(dFdx(VERTEX),dFdy(VERTEX));
    float facing = abs(dot(plane,VIEW))*inversesqrt(max(dot(plane,plane),1e-20));
    // An open crown reads through the lower mips, even against bright sky.
    // Soften obstruction when the chase camera moves inside a bough.
    float distance_to_eye = length(VERTEX);
    float near_fade = smoothstep(.36,1.58,distance_to_eye);
    ALPHA = petals.a*near_fade*smoothstep(.07,.32,facing);
    ALPHA_SCISSOR_THRESHOLD = mix(.39,.20,smoothstep(12.,110.,distance_to_eye));
}
