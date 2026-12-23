shader_type spatial;
render_mode cull_disabled;

uniform vec4 dye : source_color;
uniform float ratio;
varying flat float aspect;
uniform bool cloth;
uniform bool sleeve;

void vertex() {
    aspect=ratio*length(MODEL_MATRIX[1].xyz)/length(MODEL_MATRIX[0].xyz);
    if(cloth) {
        // Both ends are weighted by a rod. Keep the cloth clear of the upright.
        float t=sin(UV.y*PI);
        float gust=TIME*1.6+MODEL_MATRIX[3].x*.39;
        float wave=t*(.038+.023*sin(7.*UV.x+gust)+.017*cos(18.*UV.x+gust*.87));
        if (sleeve) {
            // The two faces meet along their selvedges and fit over the post.
            VERTEX.z+=(.115+wave)*smoothstep(.0,.27,min(UV.x,1.-UV.x));
        } else {
            VERTEX.z+=wave;
            VERTEX.x+=.021*t*sin(gust+UV.y*3.);
        }
    }
}

float fill(float d,float aa) {
    return 1.-smoothstep(-aa,aa,d);
}

void fragment(){
    vec2 uv=UV-vec2(.5);
    vec2 p=uv*vec2(1.,aspect);
    float aa=max(.00075,.55*length(fwidth(p)));
    vec2 inset=vec2(.5,.5*aspect)-abs(p);
    float border=min(inset.x,inset.y);
    vec2 knot=abs(inset-.064);
    float fastening=abs(knot.x+knot.y-.037);
    float frame=min(abs(border-.033)-.005,fastening-.006);
    frame=min(frame,abs(border-.049)-.002);
    // The Academy's standard hangs from a central gilt clasp.
    float clasp=abs(p.x)+abs(inset.y-.048);
    if(cloth)frame=min(frame,min(abs(clasp-.059)-.011,clasp-.03));
    float fillet=length(knot-vec2(.024))-.012;
    frame=min(frame,min(fillet,length(knot)-.008));
    // Fold the polar angle around the five petals so the flower retains
    // its negative space and hairline engraving at any viewing distance.
    if(cloth && !sleeve) p.y+=aspect*.5-.63;
    float radius=length(p);
    float angle=atan(p.x,-p.y+.000001);
    float petal=mod(angle+PI/5.,TAU/5.)-PI/5.;
    vec2 lobe=vec2(sin(petal),cos(petal))*radius;
    float shape=length((lobe-vec2(0.,.202))*vec2(1.1,1.))-.101;
    float vein=abs(lobe.x)-.0035;
    float core=length(lobe-vec2(0.,.042))-.021;
    float pattern=min(frame,min(min(shape,radius-.034),core));
    float gold=fill(pattern,aa);
    float detail=1.-smoothstep(.008,.022,aa);
    float linework=max(fill(vein,aa),fill(abs(shape+.017)-.0024,aa))*fill(shape,aa)*detail;
    float fold=cloth ? sin(uv.x*24.+.6*sin(TIME+uv.y*2.2)) : 0.;
    float weave=sin(uv.x*610.)*sin(p.y*620.)*(1.-smoothstep(.0009,.003,aa));
    vec3 silk=dye.rgb*COLOR.rgb*(.94+.18*fold+.052*weave)+vec3(.0015,.001,.002)*fold;
    vec3 thread=mix(vec3(.66,.26,.047),vec3(1.,.68,.29),.5+.46*sin(22.*p.x-9.*p.y+fold*.46));
    float veins=cos(lobe.x*334.+abs(lobe.y-.2)*72.)*detail;
    thread*=.98+.072*weave-.34*linework+.058*veins;
    ALBEDO=mix(silk,thread,gold);
    ROUGHNESS=mix(.76,.39,gold);
    METALLIC=gold*.29;
    EMISSION=thread*gold*.24;
}
