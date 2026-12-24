// Original game-specific visualization of hypnosis: visual reflection, not a literal
// attack or canon extra ability. Local model X right, Y up, -Z forward.
// No collision, damage or gameplay clock changes.
shader_type spatial;
render_mode unshaded,cull_disabled,depth_draw_never,shadows_disabled,fog_disabled;
uniform float phase : hint_range(0.0,1.0) = 0.0;
varying float fade;
varying float role;
varying float angle_mark;
void vertex() {
    role=UV2.x;
    angle_mark=UV2.y;
    float age=clamp((phase-UV.x)/max(0.025,UV.y-UV.x),0.0,1.0);
    fade=smoothstep(0.0,role<0.5?0.09:0.055,age)*(1.0-smoothstep(role<0.5?0.43:0.37,1.0,age));
    // Plane outward separation begins at the original admitted blade reveal onset,
    // .17 seconds / .90s = .189, and resolves before native .76s blade veil lease.
    float fracture=smoothstep(0.189,0.78,phase);
    if(role<0.5) {
        float water=smoothstep(0.02,0.62,phase);
        VERTEX.xz *= 1.0 + 0.50*water;
        VERTEX.y += 0.009*sin(phase*12.0 + length(VERTEX.xz)*5.0);
    } else {
        vec3 radial=vec3(cos(angle_mark),0.0,-sin(angle_mark));
        VERTEX += radial*fracture*(role<1.5?0.43:0.36);
        VERTEX.y += fracture*(role<1.5?0.22:0.29);
        float rot=(role<1.5?0.13:0.07)*fracture;
        float cs=cos(rot),sn=sin(rot);
        VERTEX.xz=vec2(VERTEX.x*cs-VERTEX.z*sn,VERTEX.x*sn+VERTEX.z*cs);
    }
}
void fragment() {
    float glint=0.90+0.10*sin(phase*14.0+angle_mark*1.7);
    ALBEDO=COLOR.rgb*glint;
    EMISSION=COLOR.rgb*(role<0.5?0.10:0.16)*fade;
    ALPHA=COLOR.a*fade;
}
