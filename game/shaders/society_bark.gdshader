shader_type spatial;
render_mode specular_disabled;

float hash(vec2 p) { return fract(52.982*fract(dot(p,vec2(.06711,.00583)))); }

void fragment() {
    // The UV follows the branch rings, so bark ridges turn with the wood.
    vec2 p=vec2(UV.x*41.,UV.y*4.0);
    p.x+=.6*sin(p.y*1.25+UV.x*5.)+.32*sin(p.y*2.6);
    vec2 f=smoothstep(vec2(.12),vec2(.87),fract(p));
    vec2 i=floor(p);
    float grain=mix(mix(hash(i),hash(i+vec2(1.,0.)),f.x),
                    mix(hash(i+vec2(0.,1.)),hash(i+vec2(1.)),f.x),f.y);
    float detail=1.-smoothstep(.35,1.1,length(fwidth(p)));
    float ridge=.62+.68*grain+.17*sin(p.x*3.14);
    vec3 honey=vec3(.056,.017,.004)*smoothstep(.64,.96,grain);
    ALBEDO=mix(COLOR.rgb,COLOR.rgb*ridge+honey,detail);
}
