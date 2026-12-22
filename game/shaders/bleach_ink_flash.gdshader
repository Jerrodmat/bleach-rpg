shader_type canvas_item;

// 2-3 Frame High-Contrast B&W Manga Impact Flash (Bleach: Rebirth of Souls signature punch)
uniform float flash_intensity : hint_range(0.0, 1.0) = 0.0;
uniform bool invert_ink = true;
uniform sampler2D screen_texture : hint_screen_texture, repeat_disable, filter_linear_mipmap;

void fragment() {
    vec4 src = texture(screen_texture, SCREEN_UV);
    if (flash_intensity <= 0.001) {
        COLOR = vec4(src.rgb, 0.0);
    } else {
        float luma = dot(src.rgb, vec3(0.299, 0.587, 0.114));
        float crushed = step(0.42, luma);
        vec3 ink = invert_ink ? vec3(1.0 - crushed) : vec3(crushed);
        COLOR = vec4(mix(src.rgb, ink, flash_intensity), flash_intensity * 0.92);
    }
}
