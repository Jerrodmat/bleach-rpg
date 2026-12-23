shader_type spatial;
render_mode cull_disabled, ambient_light_disabled, specular_disabled;

// Keep a carefully lit base even when the fighter passes under a roof. The
// second layer receives Godot's actual building, foliage and self shadows.
#define SOCIETY
uniform vec3 society_sun;
#include "res://shaders/portrait_surface.gdshaderinc"

void light() {
    if (LIGHT_IS_DIRECTIONAL) {
        DIFFUSE_LIGHT += vec3(ATTENUATION);
    }
}
