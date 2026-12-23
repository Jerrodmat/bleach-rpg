shader_type canvas_item;
uniform vec4 sun : source_color;
float grain(vec2 p) { return fract(sin(dot(p,vec2(41.13,139.17)))*17482.1); }
float ridge(float x) {
    return .025*sin(12.*x)+.012*sin(31.*x)+.004*sin(93.*x)+.002*sin(217.*x);
}
void fragment(){
    vec2 p=vec2((UV.x-.5)*.8375,UV.y-.47);
    float r=length(p);
    float a=atan(p.y,p.x);
    float n=grain(floor(UV*1000.))-.5;
    vec3 ink=vec3(.068,.095,.15);
    vec3 paper=mix(vec3(.985,.953,.878),vec3(.71,.747,.76),smoothstep(.07,.7,r));
    float brush=sin(4.*a)*.005+sin(a*27.)*.0015+n*.002;
    float d=r+brush;
    vec3 pigment=mix(sun.rgb,vec3(1.,.78,.49),smoothstep(.27,.83,UV.y));
    vec3 c=mix(paper,pigment,1.-smoothstep(.28,.282,d));
    if(abs(d-.303)<.009&&sin(2.*a+.25)>.05)c=mix(c,ink,.91);
    if(abs(r-.326)<.0009||abs(r-.319)<.00055)c=mix(c,ink,.59);
    for (int i=0;i<4;i++){
        float layer=float(i);
        float edge=.70+.047*layer-abs(p.x)*.56+ridge(UV.x+layer*.51);
        float fog=1.-smoothstep(edge,edge+.12,UV.y);
        c=mix(c,ink,(.2+layer*.16)*smoothstep(edge-.001,edge+.001,UV.y)*fog);
    }
    float foot=length((UV-vec2(.5,.827))*vec2(4.,36.));
    c*=1.-.42*exp(-foot*foot);
    COLOR=vec4(c+.056*n,1.);
}
