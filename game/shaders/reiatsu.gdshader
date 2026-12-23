shader_type spatial;
render_mode blend_mix, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;

instance uniform vec4 tone : source_color = vec4(.09,.8,1.,1.);
instance uniform int race = 1;
instance uniform int style = 0; // wave, static, flame, orb
instance uniform vec3 grip = vec3(.5,1.,0.);
instance uniform bool released = false;
instance uniform bool returning = false;
instance uniform bool quiet = false;
instance uniform bool concealed = false;
instance uniform float offset_time = 0.;
instance uniform float phase = 1.;
instance uniform float clock = 0.;
instance uniform float burst_power = 0.;

varying flat float layer;
varying flat float seed;
varying float opacity;
varying vec2 clearance;

float hash(float n) { return fract(sin(n * 54.92 + 3.14) * 4231.92); }
vec2 polar(float a) { return vec2(cos(a),sin(a)); }

void vertex() {
    float t = released ? clock : TIME + offset_time;
    bool echo = UV2.x>2.5;
    float i = UV2.y+(echo ? 51. : 0.);
    float x = UV.x*2.-1.;
    float v = UV.y;
    layer = UV2.x-(echo ? 2. : 0.);
    seed = hash(i+4.);
    float k = hash(i+39.);
    bool draw = race==2;
    vec3 source = draw ? grip : vec3(0.,1.04,0.);
    float power = burst_power;
    // Tier changes affect the short cast only. The second front trails the
    // first, or arrives at the formed bow just after the first intake.
    float delay = .12+.22*power;
    float local_time = phase-(echo ? delay : 0.);
    float ambient = quiet || concealed ? 0. : (released ? .65 : .40);
    float pulse = returning ? 0. : smoothstep(0.,.095,phase)*(1.-smoothstep(.34,.75,phase));
    float unit = length(MODEL_MATRIX[1].xyz);
    vec3 p = source;
    vec2 offset = vec2(0.);
    opacity = 0.;
    bool mote = layer==1.;
    bool idle = !echo && i<(mote ? 13. : 4.);
    bool inactive = !idle && (returning || local_time<0. || local_time>=.78 ||
        (echo && UV2.y>=(mote ? 26. : 7.)*power));

    if(layer<.5) {
        float flare = draw ? smoothstep(.14,.39,phase)*(1.-smoothstep(.4,.68,phase)) : pulse;
        float follow = phase-delay;
        float second = draw ? smoothstep(.16,.38,follow)*(1.-smoothstep(.39,.68,follow))
                            : smoothstep(0.,.09,follow)*(1.-smoothstep(.15,.67,follow));
        flare = returning ? 0. : max(flare,second*power*.80);
        float size = draw ? .46 : 1.12;
        offset = vec2(x,2.*v-1.)*size*(1.+(.53+.81*power)*flare);
        opacity = ambient*.29+flare*(draw ? .94 : .54+.29*power);
    } else if(!inactive) {
        // The first few strands and motes are a quiet continuous current.
        float force = idle ? 0. : power;
        float age = idle ? fract(t*(.48+.38*seed)+k) :
            clamp((local_time-.13*k)/(.44+.19*seed),0.,1.);
        float envelope = smoothstep(0.,.13,age)*(1.-smoothstep(draw ? .77 : .55,1.,age));
        opacity = envelope*(idle ? ambient : (echo ? .49+.38*force : 1.));
        float a = i*2.4 + (idle ? t*.58 : seed*.52)+(echo ? .8-.4*age : 0.);
        float radius = idle ? .59+.31*k : (1.16+.97*k)*(1.+.90*force)*(echo ? .76 : 1.);
        float height = idle ? 1.03 : 1.54*(1.+.52*force);
        // Menos is tall and narrow, Vasto Lorde compact. Keep burst reach
        // in world units so body proportions cannot reverse the progression.
        if(race==3 && !idle) {
            radius /= max(.1,length(MODEL_MATRIX[0].xyz));
            height /= max(.1,unit);
        }
        vec2 direction = polar(a);
        vec3 ray = vec3(direction.x*radius, (seed*1.54-.52)*height, direction.y*radius);
        // Heads accelerate into the bow, or break away from the torso and coast.
        float head = draw ? max(0.,1.-pow(age*1.25,1.45)) : 1.-(1.-age)*(1.-age);
        float travel = mix(draw ? 0. : .16,1.,head);
        if(mote) {
            p += ray*travel;
            p.xz += polar(a+1.57)*sin(PI*travel)*.22;
            float size = (idle ? .034 : .048)*(.57+k)*(1.+.42*force);
            if(style==3) size*=1.84;
            offset = vec2(x,v*2.-1.)*size;
            if(style!=3) {
                vec2 axis = (MODELVIEW_MATRIX*vec4(ray,0.)).xy;
                axis /= max(.001,length(axis));
                offset = vec2(-axis.y,axis.x)*offset.x + axis*offset.y*(idle ? 1.38 : 2.58);
            }
        } else if(style==0) {
            // A broken wave front. Reishi instead sweeps along a narrowing
            // curve whose leading end meets the palm.
            float arc = (v-.5)*(idle ? 1.45 : 1.83);
            float r = radius*travel;
            if(draw) {
                r += (1.-v)*radius*.51;
                arc *= .43;
            }
            p.xz += polar(a+arc)*r;
            p.y += ray.y*r/radius + r*(.14*sin(arc*2.+i)+.14*arc);
            float w = (idle ? .085 : .15)*sin(PI*v)*(1.+.65*force);
            p.y += x*w;
            p.xz += polar(a+arc)*x*w*.52;
        } else {
            float trail = idle ? .56 : .49;
            float f = travel+(draw ? 1. : -1.)*(1.-v)*trail;
            f = max(0.,f);
            float bend = sin(PI*v);
            vec2 side = polar(a+1.57);
            float width;
            if(style==1) {
                // Hold each branch for several frames while its tip travels.
                float tick = floor(t*9.+i);
                float step_id = v*8.;
                float base = tick*39.+i*7.;
                float jag = mix(hash(floor(step_id)+base),hash(ceil(step_id)+base),fract(step_id))-.5;
                p += ray*f;
                p.xz += side*(.28*jag+.15)*bend;
                p.y += jag*bend*.28;
                width = (.055+.048*bend)*(idle ? .68 : 1.);
                opacity *= .6+.4*hash(tick);
            } else if(style==2) {
                float curl = sin(8.*v-5.*t+i)+.45*sin(17.*v-9.*t+i);
                ray.y = draw ? (seed-.35)*height : (.72+seed)*height;
                p += ray*f;
                p.y -= draw ? 0. : .84;
                p.xz += side*(.15*curl*bend);
                width = (.22+.14*k)*pow(draw ? v : 1.-v,.62)*(idle ? .68 : 1.);
            } else {
                // Each round mote has a soft, curling wake.
                p += ray*f;
                p.xz += side*sin(f*3.14)*.32;
                p.y += .16*sin(f*5.);
                width = (.025+.076*v)*(idle ? .65 : 1.);
            }
            vec2 axis = (MODELVIEW_MATRIX*vec4(ray,0.)).xy;
            vec2 normal = vec2(-axis.y,axis.x)/max(.001,length(axis));
            offset = normal*x*width*(1.+.55*force);
            opacity *= smoothstep(0.,.07,f);
        }
    }
    if(returning) opacity *= 1.-smoothstep(0.,.36,phase);
    vec4 view = MODELVIEW_MATRIX*vec4(p,1.);
    view.xy += offset*unit;
    vec4 face = MODELVIEW_MATRIX*vec4(0.,1.77,0.,1.);
    // Compare points at the same depth even for off-center party members.
    float depth_ratio = PROJECTION_MATRIX[3][3]>.5 ? 1. : face.z/min(-.01,view.z);
    clearance = (view.xy*depth_ratio-face.xy)/unit;
    opacity *= smoothstep(.22,1.26,-view.z);
    // All four vertices of an inactive mote (or an entire inactive
    // strip) collapse together once the short burst has passed.
    POSITION = inactive ? vec4(2.,2.,2.,1.) : PROJECTION_MATRIX*view;
}

void fragment() {
    vec2 q = UV*2.-1.;
    float x = abs(q.x);
    float v = UV.y;
    float r = length(q);
    float core;
    float alpha;
    if(layer<.5) {
        core = .45*exp(-r*6.);
        alpha = pow(max(0.,1.-r),2.);
    } else if(layer<1.5) {
        float d = style==3 ? r : x+abs(q.y);
        core = 1.-smoothstep(.11,.45,d);
        alpha = (1.-smoothstep(.37,.54,d))+.52*exp(-r*3.);
        alpha *= 1.-smoothstep(.65,1.,r);
    } else {
        float taper = smoothstep(0.,.17,v)*(1.-smoothstep(.82,1.,v));
        if(style==2) {
            float t = released ? clock : TIME+offset_time;
            float rim = .62+.18*sin(13.*v+seed*27.-t*6.)+.09*sin(v*29.-t*8.);
            core = 1.-smoothstep(.16,.38,x+v*.29);
            alpha = (.52*(1.-smoothstep(rim-.09,rim,x))+.46*core+
                .35*exp(-abs(x-rim)*24.))*taper;
        } else {
            float d = style==0 ? abs(q.x-.28) : x;
            core = 1.-smoothstep(.045,.22,d);
            alpha = (core+.79*exp(-d*4.))*(1.-smoothstep(.76,1.,x))*taper;
            if(style==3) alpha *= v*.74;
        }
    }

    // Mix blending keeps the charcoal vein dark against bright scenery.
    // A saturated outer edge keeps the same vein legible in shadow.
    vec3 hue = tone.rgb;
    if(race==3 || race==5) {
        vec3 ash = vec3(.075,.073,.085);
        vec3 rim = mix(ash,hue*1.12,.78);
        ALBEDO = mix(rim,vec3(.003,.002,.006),core);
    } else {
        ALBEDO = mix(hue*1.35+vec3(.035),vec3(1.42),core*.94);
    }
    float mask = smoothstep(.22,.46,length(clearance*vec2(1.,.88)));
    ALPHA = clamp(alpha*opacity*mask,0.,1.);
}
