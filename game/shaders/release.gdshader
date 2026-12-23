shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;

instance uniform vec4 tint : source_color = vec4(0.12,0.66,1.,1.);
instance uniform float phase = 0.;
instance uniform float clock = 0.;
instance uniform float burst_power = 0.;
instance uniform int race = 0;
instance uniform int motif = 0;
instance uniform int pattern = 0;
instance uniform bool returning = false;
instance uniform int path_id = -1;
instance uniform int border_id = -1;
instance uniform int mote_id = -1;
instance uniform int flight_id = -1;

varying flat float layer;
varying flat float seed;
varying float opacity;
varying float heat;

float rand(float n) { return fract(sin(97.12*n+3.88)*2745.31); }
vec2 polar(float a) { return vec2(cos(a),sin(a)); }
mat2 rotate(float a) {vec2 d=polar(a);return mat2(d,vec2(-d.y,d.x));}

#include "res://shaders/release_paths.gdshaderinc"

void vertex() {
    layer=UV2.x;
    float i=UV2.y;
    float x=UV.x*2.-1.;
    float y=UV.y;
    float t=clock;
    float u=phase;
    float m=float(motif);
    seed=rand(i+m*27.);
    float k=rand(i+37.);
    // Fullbring keeps its school crest and scales only the initial discharge.
    float power=returning ? 0. : burst_power;
    float progress=smoothstep(.04,.94,u);
    float pulse=smoothstep(.02,.21,u)*(1.-smoothstep(.24,.95,u));
    float echo=smoothstep(.38,.59,u)*(1.-smoothstep(.63,1.13,u))*power;
    pulse=max(pulse,.81*echo);
    float alive=returning?1.-smoothstep(.02,.65,u):smoothstep(.04,.34,u);
    float expanding=returning?1.-progress:progress;
    float strength=.76+.35*power*pulse;
    float sweep=mod(float(pattern),4.)*.24+.92;
    float side=mod(i,2.)*2.-1.;
    vec3 p=vec3(0.);
    vec2 offset=vec2(0.);
    opacity=alive;
    heat=.0;
    if(layer<.5){
        // Veils of light with alternating massive and needle-thin cores. Each
        // shaft lives in world space, with its width facing the active camera.
        float angle=i*2.4+t*.19;
        float r=.49+seed*.98;
        float spread=r*(1.+y*(race==2?1.68:1.12));
        float lean=race==2?-.32:race==5?.16:.04;
        p.xz=polar(angle)*spread;
        p.x+=lean*y*3.;
        p.y=.07+y*(4.4+4.*k)*strength;
        float wid=mod(i,3.)<.5?.056:.29+.32*k;
        offset.x=x*wid*(.27+1.48*y);
        float flicker=.68+.32*sin(t*3.1+i*1.82);
        opacity=flicker*(pulse*(returning?.59:.82)+.145*alive*.65);
        heat=k*.48;
    } else if(layer<1.5){
        // A shock front ejects hot slivers. On exit, the particles drain back
        // into the torso with a stagger rather than disappearing at timeout.
        float a=i*2.4+seed*.9;
        float delay=mod(i,3.)==0. ? .34*power : 0.;
        float age=clamp((u-delay-k*.19)/(.46+seed*.32),0.,1.);
        float travel=returning?(1.-age*age):1.-pow(1.-age,3.);
        vec3 d=normalize(vec3(cos(a),k*1.39-.34,sin(a)));
        if(flight_id>=0){
            vec3 toward=drift(.71,k,seed,i,t,a,1.5)-vec3(0.,1.15,0.);
            d=normalize(d*.53+toward+.001);
        }
        float radius=(1.57+seed*2.6)*.76*(1.+.90*power);
        p=vec3(0.,1.15,0.)+d*(.18+radius*travel);
        p+=d*(y-.5)*(.15+.65*k)*(1.-.75*age);
        vec2 screen_axis=(MODELVIEW_MATRIX*vec4(d,0.)).xy;
        offset=vec2(-screen_axis.y,screen_axis.x)*x*(.009+.024*seed);
        opacity=smoothstep(0.,.065,age)*(1.-smoothstep(.57,1.,age));
        heat=.29+seed*.69;
    } else if(layer<2.5){
        float life=fract(t*(.238+.234*k)+seed);
        float a=i*2.4+t*sweep*(.59+seed*.35)+life*.57;
        float r=.49+1.41*k+.17*sin(6.*life+t);
        p.xz=polar(a)*r;
        p.y=.07+life*(1.8+1.45*k);
        if(race==1 && (motif==1 || motif==2)) p.y=3.1-p.y;
        if(race==2){p.x+=side*.35*life;p.y+=.31*abs(p.x);}
        float size=(.012+.038*seed)*strength;
        float angle=clock*(.7+k*1.4)+i;
        if(flight_id>=0){
            p=drift(life,k,seed,i,t,a,r);
            if(returning)p=mix(vec3(0.,1.19,0.),p,expanding);
            offset=rotate(angle*.56)*vec2(x,y*2.-1.)*(.039+.059*seed)*strength;
        }else offset=rotate(angle)*vec2(x*(.46+.38*cos(i+t*5.)),(2.*y-1.)*(race==5?2.38:1.43))*size;
        opacity*=smoothstep(0.,.14,life)*(1.-smoothstep(.68,1.,life));
        heat=.63*k;
    } else if(layer<3.5){
        float a=i*2.094+t*sweep*1.62+y*4.66;
        float radius=(.71+.56*y+.09*sin(t*3.+i)+1.1*pulse*y);
        if(returning)radius*=expanding;
        p.xz=polar(a)*radius;
        p.y=.13+y*(1.22+1.4*pulse)+.19*sin(3.*a+t);
        p.y+=x*(.021+.083*pulse)*sin(y*PI);
        opacity*=(.38+.47*pulse)*smoothstep(.0,.2,y)*(1.-smoothstep(.6,1.,y));
        if(path_id>=0){
            p=ribbon(i,y,t);
            if(border_id==0)p.xz+=.095*vec2(rand(y+i+floor(t*9.)),rand(i-y+floor(t*11.)))-.047;
            if(border_id==19)p.y+=.104*sin(32.*y+t*4.);
            p=mix(vec3(0.,1.22,0.),p,(.76+.24*alive+.28*pulse)*(returning?expanding:1.));
            vec2 line=(MODELVIEW_MATRIX*vec4(ribbon(i,y+.003,t)-ribbon(i,y-.003,t),0.)).xy;
            vec2 normal=vec2(-line.y,line.x)/max(length(line),.0001);
            offset=normal*x*(.048+.064*pulse)*profile(y,i,t)*sin(PI*y);
            opacity*=border_id==5?.64:1.63;
        }
        heat=.32;
    } else if(layer<4.5){
        float scale=i<.5?(.91+.14*sin(t*2.)):(.48+expanding*3.1*(1.+.68*power));
        p.xz=rotate(t*side*.43)*vec2(x,y*2.-1.)*scale;
        p.y=.04+i*.025;
        opacity=i<.5?.57*alive:pulse;
        heat=i*.56;
    } else if(layer<5.5){
        float a=i*2.4+t*.39;
        p=vec3(cos(a)*(.66+seed*1.29),.45+2.45*k,sin(a)*1.15);
        float glint=pow(max(0.,cos(i*7.+t*4.1)),7.);
        offset=vec2(x,(y*2.-1.)*1.4)*(.13+.17*k)*glint;
        opacity*=glint;
        heat=.91;
    } else {
        // Soft bloom behind the shoulder line. Test depth normally, keeping
        // the face readable and the field occluded by level geometry.
        p=vec3(side*(.51+.14*sin(t*2.1)),1.45,.57);
        offset=vec2(x,(y*2.-1.)*1.28)*(1.31+(.66+.75*power)*pulse);
        opacity=alive*.26+pulse*.23;
    }
    vec4 view=MODELVIEW_MATRIX*vec4(p,1.);
    vec4 center=MODELVIEW_MATRIX*vec4(0.,1.46,0.,1.);
    view.xy+=offset;
    float clearance=length((view.xy-center.xy)*vec2(1.,.69));
    if(view.z>center.z && layer!=4.)opacity*=mix(.09,1.,smoothstep(.14,.65,clearance));
    opacity*=smoothstep(.24,1.5,-view.z);
    POSITION=PROJECTION_MATRIX*view;
}

void fragment() {
    vec2 q=UV*2.-1.;
    float x=abs(q.x);
    float y=abs(q.y);
    float v=UV.y;
    float glow=0.;
    if(layer<.5){
        float strands=.76+.24*cos(q.x*12.+seed*16.+clock*1.6);
        glow=(.42*pow(1.-x,1.75)+.28*pow(1.-x,14.))*strands;
        glow*=smoothstep(.0,.14,v)*(1.-smoothstep(.15,1.,v));
    } else if(layer<1.5){
        glow=pow(1.-x,1.6)*sin(PI*v)*2.35;
    } else if(layer<2.5){
        float shape=x+y;
        if(motif==1 || motif==3 || motif==4)shape=length(q+vec2(.28*sin(v*PI),0.));
        if(motif==8 || motif==2 || motif==13)shape=min(x*4.+y,y*4.+x);
        if(motif==9 || motif==10)shape=abs(shape-.65)*4.;
        if(mote_id>=0)shape=silhouette(q);
        glow=(1.-smoothstep(.58,1.,shape))*1.47;
    } else if(layer<3.5){
        glow=pow(1.-x,2.)+.6*pow(1.-x,11.);
        if(border_id==13 || border_id==3)glow=pow(1.-abs(x-.51),3.);
    } else if(layer<4.5){
        float d=length(q);
        float a=atan(q.y,q.x+.0001);
        float g=abs(d-.86);
        float bars=smoothstep(.64,.94,cos(a*(6.+mod(float(pattern),5.))));
        glow=.85*exp(-g*28.)+1.44*exp(-g*153.)+bars*exp(-abs(d-.76)*97.);
        glow+=.65*exp(-abs(d-.61)*93.)*step(.1,cos(a*3.));
    } else if(layer<5.5){
        glow=(exp(-x*29.)+exp(-y*29.)+exp(-length(q)*5.)*1.5)*max(0.,1.-length(q));
    } else {
        glow=pow(max(0.,1.-length(q)),2.);
    }
    ALBEDO=mix(tint.rgb,vec3(1.),heat)*1.36;
    ALPHA=clamp(glow*opacity,0.,1.);
}
