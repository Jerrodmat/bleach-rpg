shader_type spatial;
render_mode unshaded, cull_front;

// Screen-space pen pressure. Thin for lit contours, heavy underneath.
// Clamp by projected object scale so tiny parts don't turn into blobs.
uniform float stroke_width=1.0;
uniform vec3 society_sun=vec3(0.);
varying float sunlight;
varying float sun_edge;
void vertex(){
    vec4 point=MODELVIEW_MATRIX*vec4(VERTEX,1.);
    vec3 normal=normalize(MODELVIEW_NORMAL_MATRIX*NORMAL);
    // Push the reversed hull just behind the skin. Otherwise fine
    // strands can leave broken black flecks across a nearby lock.
    float object_scale=length(MODELVIEW_MATRIX[0].xyz);
    point.z-=.0016*object_scale;
    vec4 clip=PROJECTION_MATRIX*point;
    vec3 key=vec3(-.67,.63,.52);
    vec3 sun_view=mat3(VIEW_MATRIX)*society_sun;
    if(dot(society_sun,society_sun)>.5)key=normalize(mix(normalize(key),sun_view,.74));
    sunlight=smoothstep(-.69,.70,dot(normal,key));
    sun_edge=smoothstep(.08,.79,dot(normal,sun_view));
    float pressure=mix(1.53,.65,sunlight);
    pressure*=1.-.32*sun_edge;
    float scale=object_scale*PROJECTION_MATRIX[1][1]*VIEWPORT_SIZE.y*.5;
    float radius=min(stroke_width*pressure*clip.w,scale*.007);
    clip.xy+=normal.xy*radius*2./VIEWPORT_SIZE;
    POSITION=clip;
}
void fragment(){
    ALBEDO=mix(vec3(.0018,.0016,.0042),vec3(.012,.008,.018),sunlight);
    ALBEDO+=vec3(.024,.009,.005)*sun_edge;
}
