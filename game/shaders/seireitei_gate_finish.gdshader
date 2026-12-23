shader_type spatial;
render_mode diffuse_lambert_wrap, specular_disabled;
uniform bool roof = false;
uniform vec4 cardinal_dye : source_color = vec4(.25,.35,.45,1.);
varying vec3 gate_local;
varying vec3 gate_facing;
void vertex() {
    gate_local=VERTEX;
    gate_facing=normalize(NORMAL);
}
float pigment(vec2 p) {
    vec3 q=fract(p.xyx*vec3(.1031,.103,.0973));
    q+=dot(q,q.yzx+33.33);
    return fract((q.x+q.y)*q.z);
}
void fragment(){
    vec3 n=abs(normalize(gate_facing));
    vec2 p=n.y>.78?gate_local.xz:vec2(n.x>n.z?gate_local.z:gate_local.x,gate_local.y);
    float fade=1.-smoothstep(.012,.13,max(fwidth(p.x),fwidth(p.y)));
    float grain=(pigment(floor(p*17.))-.5)*fade;
    vec3 paint=mix(COLOR.rgb,cardinal_dye.rgb,clamp(UV.x,0.,1.));
    // Restrained aged ink pigment, not fake texture stripes. The visible
    // roof rolls and seal bevels are actual mesh geometry.
    float wash=.96+.055*sin(p.x*.48+p.y*.34)+.035*sin(p.x*1.17-p.y*.61);
    ALBEDO=paint*(wash+.085*grain);
    ROUGHNESS=roof ? .87 : .81;
}
