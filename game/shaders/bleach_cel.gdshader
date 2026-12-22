shader_type spatial;
render_mode diffuse_toon, specular_toon;

// Unified Master "Tite Kubo / Bleach Ink" Cel-Shader
// Enforces stark monochrome contrast, crushed cool ink shadows (#0A0D14),
// and vivid HDR Fresnel Reiatsu rim glow across every character and environment mesh.

uniform vec4 albedo_color : source_color = vec4(0.10, 0.11, 0.14, 1.0);
uniform vec4 shadow_ink_color : source_color = vec4(0.039, 0.051, 0.078, 1.0); // #0A0D14
uniform float cel_threshold : hint_range(-0.5, 0.8) = 0.08;
uniform float cel_softness : hint_range(0.001, 0.2) = 0.025;

uniform vec4 reiatsu_rim_color : source_color = vec4(1.0, 0.42, 0.08, 1.0);
uniform float reiatsu_rim_intensity : hint_range(0.0, 6.0) = 1.6;
uniform float reiatsu_rim_power : hint_range(1.0, 8.0) = 3.2;

uniform vec4 emission_color : source_color = vec4(0.0, 0.0, 0.0, 1.0);
uniform float emission_energy : hint_range(0.0, 8.0) = 0.0;
uniform float hit_flash_amount : hint_range(0.0, 1.0) = 0.0;

void fragment() {
    vec3 base = mix(albedo_color.rgb, vec3(1.0), hit_flash_amount);
    ALBEDO = base;
    ROUGHNESS = 0.85;
    METALLIC = 0.0;

    float fresnel = pow(1.0 - clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0), reiatsu_rim_power);
    vec3 rim = reiatsu_rim_color.rgb * fresnel * reiatsu_rim_intensity;
    EMISSION = rim + emission_color.rgb * emission_energy + vec3(hit_flash_amount * 2.5);
}

void light() {
    float ndotl = dot(NORMAL, LIGHT);
    float band = smoothstep(cel_threshold - cel_softness, cel_threshold + cel_softness, ndotl * ATTENUATION);
    vec3 lit = mix(ALBEDO * shadow_ink_color.rgb * 2.2, ALBEDO, band);
    DIFFUSE_LIGHT += lit * LIGHT_COLOR / PI;
}
