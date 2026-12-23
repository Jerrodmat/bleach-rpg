shader_type sky;

uniform sampler2D valley : source_color, filter_linear_mipmap, repeat_disable;
uniform vec3 sun_dir;

// Project a distant alpine valley onto the horizon. Fold the azimuth at the
// east and west ridges, where the two halves see exactly the same texels.
void sky() {
    vec3 d = EYEDIR;
    vec2 az = d.xz / max(.00001, length(d.xz));
    float turn = asin(clamp(az.x, -1., 1.)) / PI;
    float height = asin(clamp(d.y, -1., 1.));
    float v = .925 - 1.59 * height - .133 * smoothstep(0.,.82,az.y);
    vec2 uv = vec2(.50 + turn, v);
    vec3 vista = textureLod(valley, clamp(uv, vec2(.001),vec2(.999)), 0.).rgb;
    vec3 zenith = mix(vec3(.06,.19,.48),vec3(.026,.09,.285),smoothstep(.48,1.4,height));
    float fade = smoothstep(-.015,.16,v);
    vista = mix(zenith, vista * vec3(1.04,.84,1.), fade);
    vista = mix(vista,vec3(.41,.48,.70),.54*smoothstep(.42,1.,v));
    vista = mix(vista,vec3(.47,.60,.79),smoothstep(.924,1.05,v));
    float r = length(d-sun_dir);
    vec3 sunlight = vec3(1.,.71,.44) * (.48*exp(-4.*r)+1.25*exp(-18.*r)
        + 3.2*(1.-smoothstep(.025,.029,r)));
    // Low, sunlit cloud over the western ridge.
    float bank = length(d-normalize(vec3(-.80,.29,-1.)));
    COLOR = vista + sunlight + vec3(1.,.53,.18)*(.48*exp(-4.*bank)+.92*exp(-14.*bank));
}
