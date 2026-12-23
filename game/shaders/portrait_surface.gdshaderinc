uniform vec4 pigment : source_color;
uniform int surface_kind = 0; // textile, hair, skin, metal, bone
uniform float glow = 0.0;
uniform float hit_flash_amount = 0.0;
uniform int panel = 0; // 1 haori, 2 scarf, 3 hakama, 4 sleeve, 5 cowl, 6 obi, 7 mantle
// Material-local original garment pattern study; never affects old dyes.
uniform int hero_wardrobe_detail=0;
// Battle-cut is specific to the original Soul Reaper hakama geometry.
uniform bool hero_battle_cut_v8=false;
// 8 split coat, 9 fitted jacket, 10 short sleeve, 11 streamer, 12 tail, 13 hip, 14 skirt
uniform vec4 piping : source_color = vec4(1.);
uniform bool skeletal=false;
uniform vec4 motion = vec4(0.); // lateral drag, lift, airflow and phase
uniform vec4 left_drive=vec4(0.);  // knee and lift, or wrist lag and bend
uniform vec4 right_drive=vec4(0.);
uniform vec4 hips=vec4(0.);
uniform vec3 left_heel=vec3(0.);
uniform vec3 right_heel=vec3(0.);
uniform bool face_ink=false;
uniform bool reaper_ink=false;
uniform bool reaper_uniform=false;
// Opt-in only on the actual Soul Reaper black shihakusho sleeves and hakama.
uniform bool manga_fold_ink=false;
// Original directional paint study. Off by default; texture is data.
uniform int hero_paint_kind=0;
uniform sampler2D hero_paint : filter_linear_mipmap, repeat_disable, hint_default_black;
uniform bool academy_blue=false;
uniform bool academy_tailor_v2=false;
// Coherent original full uniform/model study; false on old shaders/actors.
uniform bool hero_cut_v4=false;
uniform bool hero_cut_v5_lock=false;
uniform bool hero_hair_v6=false; // reviewed closed lofts only
uniform bool hero_hair_frost_v7=false; // original Frost Sweep only
uniform bool hero_hair_ribbon_v9=false; // original gathered Ribbon Tail only
uniform bool hero_hair_wild_v10=false; // original upright Wild Crest only
// Optional combat-distance hair paint. Material flag is never saved.
uniform bool hero_hair_distance_v8=false;
uniform float hero_hair_reference_span=.224; // fitted head diameter, world units
uniform bool hero_cut_v5_face=false;
uniform bool hero_face_v7=false;
uniform bool hero_face_v7b=false;
uniform bool short_jaw=false;
uniform vec3 face_shape=vec3(0.); // jaw width change, chin extension, bridge projection
uniform sampler2D face_planes : filter_linear, repeat_disable;
uniform sampler2D bang_depth : filter_linear, repeat_disable, hint_default_white;
uniform vec2 bang_offset=vec2(0.);
uniform bool weighted_hair=false;
uniform sampler2D silk : filter_linear, repeat_disable, hint_default_black;
varying vec3 local_point;
varying float side;
instance uniform vec4 knee_turn=vec4(0.,0.,0.,1.);
instance uniform int tailoring=0; // 1 fitted tunic, 2 Academy waist wrap
uniform vec3 leg_scale=vec3(1.);

// Sweep the cloth over a capsule running from hip to knee. Project only
// penetrating points and ease in near the waist to keep the belt attached.
float academy_knife(float phase){
    float f=fract(phase/TAU);
    return smoothstep(.035,.255,f)*(1.-smoothstep(.285,.94,f));
}
float hero_cut_knife(float phase){
    float f=fract(phase/TAU);
    return smoothstep(.035,.23,f)*(1.-smoothstep(.27,.94,f));
}
float hero_cut_phase(float a,float t,float limb){
    return 6.*a+.27*sin(3.*a)+.16*t+.12*limb;
}
vec2 hero_cut_ease(float a,float t,float limb){
    float ease=smoothstep(.12,.63,t);
    return ease*vec2(.026+.052*max(0.,limb*cos(a)),.028+.012*abs(sin(a)));
}
// Exact shared authored local seam and ankle rise from ActorHeroBattleCutV8.
// Only applied when the original actual skinned panel flexes toward the
// leg bridge; never erase the medial clearance at a high knee bend.
float hero_battle_inner_x(float x,float a,float t,float limb){
    float inner=max(0.,-limb*cos(a));
    float free=smoothstep(.14,.48,t);
    float inset=.126*free*pow(inner,1.15)*(.76+.24*t);
    float centered=x-limb*.018*t;
    float clearance=max(0.,abs(centered)-.102*inner);
    return x+limb*min(inset,clearance);
}
float hero_battle_hem_lift(float a,float t,float limb){
    float inner=max(0.,-limb*cos(a));
    return .049*smoothstep(.64,1.,t)*(.91+.09*inner);
}
vec3 clear_thigh(vec3 p,vec3 knee,float limb,float radius){
    vec3 hip=hips.xyz+vec3(limb*hips.w,0.,0.);
    vec3 thigh=knee-hip;
    float along=clamp(dot(p-hip,thigh)/max(.0001,dot(thigh,thigh)),0.,1.);
    vec3 d=p-(hip+along*thigh);
    float distance_to_leg=length(d);
    return d*max(0.,radius-distance_to_leg)/max(.001,distance_to_leg);
}

void vertex(){
    local_point=weighted_hair?vec3(UV2,0.):VERTEX;
    side=UV2.x*2.-1.;
    if(panel>0 && panel!=5){
        float wind=length(motion.xyz);
        float wave=motion.w-UV.y*5.25;
        float trail=UV.y*UV.y;
        vec4 limb=side>0.?right_drive:left_drive;
        if(panel==1 || panel==7 || panel==8){
            // The sewn waist stays put. A broad wave travels diagonally
            // from armhole to hem, with a shorter fold at the free corner.
            float release=smoothstep(panel==8?.39:.31,1.,UV.y);
            float corner=1.-smoothstep(0.,.62,UV.x);
            float sweep=sin(wave+UV.x*4.6+side*.68);
            float curl=cos(wave*1.5+UV.x*9.+side);
            float kick=limb.w*corner;
            float lift=.12*motion.y+.028*sweep+.024*wind*curl;
            vec2 pull=vec2(.045*sweep+.264*motion.x,.041+.035*curl+.34*motion.z);
            pull.x+=side*(.071*wind+.097*kick);
            if(panel==7){
                pull.x-=.078+.096*wind;
                pull.y+=.038*wind;
            }
            // Roll the bottom up as the panel swings out, avoiding a
            // rubbery increase in the length of the long back seam.
            VERTEX.xz+=release*pull;
            VERTEX.y+=release*(lift+.43*dot(pull,pull)+.057*kick);
            float pleat=sin(22.*UV.x+wave+.33*sweep);
            VERTEX+=NORMAL*release*(.009+.015*wind)*pleat;
            if(skeletal){
                float radius=hips.w*(panel==8?1.27:1.62);
                float loose=smoothstep(.37,.58,UV.y);
                VERTEX+=loose*clear_thigh(VERTEX,left_drive.xyz,-1.,radius);
                VERTEX+=loose*clear_thigh(VERTEX,right_drive.xyz,1.,radius);
                VERTEX.y=max(.025,VERTEX.y);
            }
        }else if(panel==2){
            float follow=smoothstep(0.,1.,UV.y);
            float fold=sin(wave+.74*(UV.x-.5));
            VERTEX.x+=follow*(.071*fold-.21*wind+.16*motion.x);
            VERTEX.y+=follow*(.069*cos(wave)+.123*motion.y+.046*sin(2.*wave)*wind);
            VERTEX.z+=follow*(.067+.071*cos(wave)+.474*motion.z);
        }else if(panel==3){
            if(!skeletal){
                vec3 from_knee=(VERTEX+vec3(0.,.43,0.))*leg_scale;
                vec3 q=knee_turn.xyz;
                vec3 shift=2.*cross(q,cross(q,from_knee)+knee_turn.w*from_knee);
                VERTEX+=shift*smoothstep(.32,.87,UV.y)/leg_scale;
            }
            // A rising knee compresses the folds across the front. Spread
            // the folds on the back of the leg only below that point.
            float angle=TAU*UV.x;
            if(skeletal){
                // The pressed front follows the kneecap; the loose back hangs
                // in one line from seat to heel. Blending in that second
                // surface keeps a deeply flexed knee from folding inside out.
                vec3 hip=hips.xyz+vec3(side*hips.w,0.,0.);
                vec3 heel=side>0.?right_heel:left_heel;
                vec3 thigh=normalize(limb.xyz-hip);
                vec3 shank=normalize(heel-limb.xyz);
                float flex=smoothstep(.12,.94,1.-dot(thigh,shank));
                float loose_back=smoothstep(-.65,.55,sin(angle));
                float slack=smoothstep(.12,.62,UV.y)*(1.-.64*smoothstep(.79,1.,UV.y));
                vec3 bridge=mix(hip+vec3(0.,.06,0.),heel,UV.y*.936);
                // Preserve matching pressed pleat phase when flexing a robe.
                float fold=cos((reaper_uniform?6.:8.)*angle+.33*sin(3.*angle)+.24*UV.y);
                float ridge=pow(.5+.5*fold,3.);
                if(academy_tailor_v2){
                    float pressed=smoothstep(.14,.47,UV.y);
                    float knife=academy_knife(6.*angle+.33*sin(3.*angle)+.24*UV.y);
                    ridge=mix(ridge,knife,pressed);
                }
                if(hero_cut_v4){
                    float pressed=smoothstep(.08,.41,UV.y);
                    ridge=mix(ridge,hero_cut_knife(hero_cut_phase(angle,UV.y,side)),pressed);
                }
                float radius=.16+(reaper_uniform?.203:.177)*UV.y
                    -(reaper_uniform?.052:.042)*ridge;
                vec2 radius_xz=vec2(radius);
                if(academy_tailor_v2){
                    float ease=smoothstep(.15,.67,UV.y);
                    radius_xz+=ease*vec2(.034*max(0.,side*cos(angle))+.012,
                                         .021+.012*abs(sin(angle)));
                }
                if(hero_cut_v4) radius_xz+=hero_cut_ease(angle,UV.y,side);
                if(hero_battle_cut_v8){
                    float outward=cos(angle);
                    float inner=max(0.,-side*outward);
                    float flare=pow(UV.y,1.17)+.09*sin(PI*UV.y);
                    float seam=1.-.30*inner*flare;
                    float cut=radius_xz.x*outward*seam+side*.018*UV.y;
                    cut=hero_battle_inner_x(cut,angle,UV.y,side);
                    bridge.xz+=leg_scale.xz*vec2(cut,sin(angle)*radius_xz.y);
                    bridge.y+=leg_scale.y*hero_battle_hem_lift(angle,UV.y,side);
                }else bridge.xz+=leg_scale.xz*vec2(cos(angle),sin(angle))*radius_xz;
                bridge.y-=.042*slack;
                VERTEX=mix(VERTEX,bridge,.84*flex*slack*loose_back);
            }
            float pleat=sin(wave+angle*3.);
            float crease=limb.w*sin(24.*UV.y+1.7*cos(angle));
            float knee_band=smoothstep(.32,.59,UV.y)*(1.-smoothstep(.59,.85,UV.y));
            VERTEX+=NORMAL*(.014*crease*knee_band+trail*pleat*(.003+.008*wind));
            VERTEX.x+=trail*(.009*sin(wave)+.041*motion.x+side*.024*limb.w);
            VERTEX.z+=trail*(.009*cos(wave)+.056*motion.z);
            VERTEX.y+=trail*(.045*motion.y+.044*limb.w+.013*wind*sin(2.*angle+wave));
            if(skeletal)VERTEX.y=max(.024,VERTEX.y);
        }else if(panel==4 || panel==10){
            // Wrist-facing seams follow the skeleton. Slack on the
            // opposite edge swings past the hand after it stops.
            float hanging=.5+.5*sin(TAU*UV.x);
            float loose=panel==4?1.:.16;
            float sweep=trail*hanging*loose;
            float ripple=sin(1.25*wave+TAU*UV.x*2.);
            float dart=sin(23.*UV.y+2.1*cos(TAU*UV.x)+limb.w);
            float bend=smoothstep(.22,.52,UV.y)*(1.-smoothstep(.52,.94,UV.y));
            VERTEX+=NORMAL*(.011*limb.w*bend*dart+sweep*.009*ripple);
            if(skeletal)VERTEX+=sweep*limb.xyz*.49;
            VERTEX+=sweep*vec3(.014*ripple+.055*motion.x,.01*cos(wave)+.035*motion.y,.011*ripple+.07*motion.z);
        }else if(panel==6){
            float drag=smoothstep(.13,1.,UV.y);
            float knee=limb.w*smoothstep(.04,.38,-limb.z);
            VERTEX.x+=drag*(.014*sin(wave+side)+.069*motion.x+side*.028*wind);
            VERTEX.y+=trail*(.009*cos(wave)+.059*motion.y+.087*knee);
            VERTEX.z-=drag*(.016+.009*sin(wave)+.053*wind+.121*knee);
        }else if(panel==9){
            float pull=sin(TAU*UV.x);
            float bias=25.*UV.y+3.*pull+motion.x*4.;
            VERTEX+=NORMAL*(.004+.006*wind)*sin(bias)*sin(PI*UV.y);
        }else if(panel==11 || panel==12){
            float ripple=sin(wave+side*1.3+UV.x*.79);
            float twist=(UV.x-.5)*cos(wave+side)*(.069+.083*wind);
            float slack=panel==11?1.:.66;
            float drag=trail*slack;
            vec2 swing=vec2(.055*ripple+.21*motion.x+side*.071*wind,
                            .036+.034*cos(wave)+.18*max(-.11,motion.z));
            VERTEX.xz+=drag*swing;
            VERTEX.z+=drag*twist;
            VERTEX.y+=drag*(.031*ripple+.102*motion.y+.49*dot(swing,swing));
        }else if(panel==14 && skeletal){
            // Stretch each horizontal ring over the span between the thighs.
            // Blending around the center seam keeps the pleats continuous.
            float a=TAU*UV.x;
            float drop=UV.y;
            vec2 dir=vec2(sin(a),-cos(a));
            vec3 left=mix(hips.xyz-vec3(hips.w,0.,0.),left_drive.xyz,drop*.84);
            vec3 right=mix(hips.xyz+vec3(hips.w,0.,0.),right_drive.xyz,drop*.84);
            // The highest knee needs extra ease across the front of the fold.
            float ease=sin(PI*drop)*.32;
            left.xz+=ease*left_drive.w*(left_drive.xz-hips.xz);
            right.xz+=ease*right_drive.w*(right_drive.xz-hips.xz);
            float toward=smoothstep(-.12,.12,dot(dir,right.xz-left.xz));
            vec3 center=mix(left,right,toward);
            float fold=pow(.5+.5*cos(16.*a),2.);
            vec3 hem=center;
            hem.xz+=dir*(.122+.068*drop-.028*drop*fold);
            hem.y-=.017*drop+.016*abs(sin(a));
            VERTEX=mix(VERTEX,hem,smoothstep(.018,.28,drop));
            VERTEX+=clear_thigh(VERTEX,left_drive.xyz,-1.,.118);
            VERTEX+=clear_thigh(VERTEX,right_drive.xyz,1.,.118);
        }else if(panel==13){
            float thigh=limb.w*(1.-smoothstep(.11,.62,UV.x));
            float fold=sin(19.*UV.x+wave+side);
            VERTEX+=NORMAL*trail*(.006*fold+.017*thigh);
            VERTEX.y+=trail*(.037*thigh+.009*wind*fold);
            VERTEX.z-=trail*.038*thigh;
        }
    }
}

// The key follows the camera like a painted lighting pass. Keep shadow boundaries
// narrow on large faces and widen the transition for distant, subpixel details.
float edge(float threshold, float value){
    // Narrow UV-space stitching can be finer than one percent of a panel.
    // Preserve a sharp pen edge in portraits and antialias at game distance.
    float aa = max(panel==0?.009:.00085, fwidth(value)*.78);
    return smoothstep(threshold-aa, threshold+aa, value);
}
// Interpolate the signed light field when the key crosses the bridge of
// the nose. Swapping the two finished shadows would pop on a head turn.
float portrait_plane(float lateral, float front){
    vec2 uv=vec2(.5+local_point.x/.384,(.228-local_point.y)/.480);
    float a=texture(face_planes,uv).r;
    float b=texture(face_planes,vec2(1.-uv.x,uv.y)).r;
    float field=mix(a,b,smoothstep(-.18,.18,lateral));
    float cutoff=.55+.22*(front-.5)-.19*(abs(lateral)-.62);
    // Keep the painted eye shelf and nose wedge. Lower down, draw the
    // shadow as two planes connected at the cheekbone. The second plane
    // must continue to the chin, even as the short jaw turns in profile.
    float chin=(short_jaw?.203:.236)+face_shape.y;
    float y=-local_point.y*.236/chin;
    float x=-sign(lateral)*local_point.x;
    float jaw=.159-1.18*min(y,.074)-.236*max(0.,y-.074)-.536*max(0.,y-.159);
    jaw*=1.+face_shape.x*smoothstep(.05,.14,y);
    jaw+=.006*max(0.,1.-abs(y-.082)/.011);
    float turn=clamp(.18*(cutoff-.55),-.035,.036);
    float shadow=edge(0.,10.*(x-jaw-turn*(1.-smoothstep(.114,.238,y))));
    shadow*=smoothstep(.055,.32,abs(lateral));
    float nose=(1.-smoothstep(.026,.038,abs(local_point.x)))*(1.-smoothstep(.095,.111,-local_point.y));
    float preserve=max(nose,1.-smoothstep(.01,.036,y));
    return mix(shadow,edge(cutoff,field),preserve);
}

// As the face turns, pick up the bridge with a tapered brush line. Keep
// the break above the tip so the front view reads as a small shadow wedge.
float nose_ink(float view_side){
    float tip=short_jaw?74.:83.;
    float start=(short_jaw?44.:26.)-face_shape.z*620.;
    float t=clamp((-1000.*local_point.y-start)/(tip-start),0.,1.);
    float r=4.*t*(1.-t);
    float x=local_point.x*1000.;
    float turn=smoothstep(.15,.71,abs(view_side));
    float ridge=abs(x-view_side*(1.6+2.8*(1.-t)));
    float width=r*(short_jaw?.94:1.18);
    float line=edge(0.,width-ridge)*r*turn;
    float tip_x=x-view_side*3.;
    float cut=abs(tip_x)/9.+abs(-1000.*local_point.y-tip-(short_jaw?6.:9.)+.23*tip_x)/3.;
    float base=edge(0.,1.-cut);
    return max(line,base)*(short_jaw?.71:.83)*smoothstep(.15,.18,-local_point.z);
}

void fragment(){
    vec3 n=normalize(NORMAL);
    if(dot(n,VIEW)<0.) n=-n;
    // Carry the painted shadow boundary around a rolling fold. The smooth
    // normals keep the broad cel shapes between the cloth grid's vertices.
    if(panel>0 && panel!=5){
        vec3 plane=cross(dFdx(VERTEX),dFdy(VERTEX));
        plane*=inversesqrt(max(dot(plane,plane),1e-18));
        if(dot(plane,VIEW)<0.)plane=-plane;
        n=normalize(n+.41*plane);
    }
    vec3 key=normalize(vec3(-.67,.63,.52));
#ifdef SOCIETY
    // Follow the sun on cloth and hair without flipping the drawn face planes
    // or the baked fringe shadow when the player orbits behind an actor.
    vec3 sun_view=mat3(VIEW_MATRIX)*society_sun;
    float sun_dot=dot(n,sun_view);
    if(surface_kind!=2) key=normalize(mix(key,sun_view,.74));
#endif
    float light=dot(n,key);
    float facing=clamp(dot(n,VIEW),0.,1.);
    vec3 base=pigment.rgb;
#ifdef SOCIETY
    // The indigo threads are darker and less reflective than the ivory.
    vec3 indigo=vec3(.91,.505,.561);
    if(academy_blue && panel!=4) base*=indigo;
#endif
    vec3 ink=vec3(.0024,.0019,.0062);
    float luma=dot(base,vec3(.213,.715,.072));
    float lit=edge(.285,light);
    float dark=1.-edge(-.23,light);
    float crest=edge(.78,light);
    vec3 value;
    if(surface_kind==2){
        // Warm light, a rose umbra beneath the fringe and a single
        // reflected sliver along the shadow-side jaw. Tint in linear
        // space so a deep complexion keeps its own local colour.
        float cast=0.;
        float ridge=0.;
        float cheek=1.-edge(.045,light);
        if(face_ink){
            vec2 sway=bang_offset*(1.-smoothstep(-.065,.15,local_point.y));
            vec2 q=(local_point.xy+local_point.z*vec2(.32,.48)+.32-sway)/.56;
            float z=texture(bang_depth,q).r-.5;
            cast=smoothstep(.002,.009,local_point.z-z)
                 *smoothstep(-.135,-.06,local_point.y)
                 *(1.-smoothstep(-.14,-.055,local_point.z));
            mat4 axes=VIEW_MATRIX*MODEL_MATRIX;
            float lateral=dot(normalize(axes[0].xyz),key);
            float front=dot(-normalize(axes[2].xyz),key);
            ridge=nose_ink(normalize(axes[0].xyz).z);
            float region=1.-smoothstep(-.128,-.034,local_point.z);
            cheek=mix(cheek,portrait_plane(lateral,front),region);
            if(hero_face_v7){
                // A broad softer ceramic-anime plane. The sculpted socket,
                // cheek and small bridge now carry volume; avoid doubling
                // the geometry with a dark red wedge. Keep fringe ownership.
                float soft=1.-smoothstep(-.13,.26,light);
                cheek=mix(soft,cheek,hero_face_v7b?.42:.36);
                ridge*=.32;
            }
        }
        vec3 warm=base*vec3(1.035,.995,.985);
        vec3 shadow=base*vec3(.675,.447,.533)+vec3(.001,.0008,.004);
        if(reaper_ink){
            warm=base*vec3(1.025,1.012,1.0);
            shadow=base*vec3(.59,.385,.49)+vec3(.001,.001,.004);
        }
        if(hero_cut_v5_face){
            // Less red-black nose cast; the actual sculpt carries eye and
            // cheek planes instead of doubling them with heavy pigment.
            shadow=mix(shadow,base*vec3(.74,.56,.60),.38);
        }
        if(hero_face_v7)shadow=mix(shadow,base*vec3(.81,.66,.70),hero_face_v7b?.53:.64);
        value=mix(warm,shadow,max(cheek,cast));
        value*=1.-.19*cast*cheek;
        float bounce=cheek*(1.-cast)*(1.-edge(.207,facing));
        value+=bounce*(base*vec3(.091,.122,.17)+vec3(.003,.002,.004));
        value=mix(value,base*vec3(.24,.118,.15),ridge);
    }else if(surface_kind==1){
        // Group the locks into broad value masses. The lower tips and
        // underlayers share a cool, dark fill. The broken light stroke
        // follows the painted crown even when the nape swings away.
        vec3 p=local_point;
        vec2 brush=vec2(.5+p.x/.512,(.286-p.y)/.256);
        float brush_ink=texture(silk,brush).r;
        // Actual projection footprint: orthographic Studio and combat
        // perspective use one formula. Each fragment tracks its view depth;
        // reference span is the actor's fitted scalp, not its mesh AABB.
        float major_detail=1.;
        float minor_detail=1.;
        float macro_mix=0.;
        if(hero_hair_distance_v8){
            float depth=PROJECTION_MATRIX[3][3]>.5?1.:max(.05,-VERTEX.z);
            float head_px=hero_hair_reference_span*abs(PROJECTION_MATRIX[1][1])*VIEWPORT_SIZE.y*.5/depth;
            float close=smoothstep(58.,80.,head_px);
            float band_view=smoothstep(22.,56.,head_px);
            // Old silk's brush strokes have no strand UV or mip filtering.
            // Suppress only those tiny strokes, not the underlying shape.
            brush_ink*=band_view;
            bool authored=hero_cut_v5_lock || hero_hair_v6 || hero_hair_frost_v7 || hero_hair_ribbon_v9 || hero_hair_wild_v10;
            if(authored){
                // Only actual authored strand UVs are queried. Conservative
                // width/length pixel footprint avoids aliasing at oblique
                // angles; broad ribbon survives longer than the fine nib.
                float width_px=1./max(max(fwidth(UV.x),fwidth(UV.y)),.0001);
                major_detail=mix(smoothstep(1.8,4.8,width_px),1.,close);
                minor_detail=mix(smoothstep(3.8,8.,width_px),1.,close);
            }
            macro_mix=(1.-band_view)*(authored?1.-.64*major_detail:1.);
        }
        float pearl=smoothstep(.32,.84,luma);
        float layer=light+.11*clamp(p.y*6.,-1.,1.);
        vec3 shadow=base*vec3(.345,.342,.53);
        vec3 deep=base*vec3(.129,.109,.236);
        vec3 light_tint=mix(base,base*vec3(.809,.861,.961),pearl);
        value=mix(shadow,light_tint,edge(.27,layer));
        value=mix(deep,value,edge(-.21,layer));
        float shine=edge(.81,layer);
        value+=shine*(vec3(.012,.016,.031)+base*vec3(.072,.081,.106));
        // Keep the brush clear against both midnight and pearl hair.
        float glint=brush_ink*edge(-.15,layer)*edge(.24,facing);
        if(hero_cut_v4){
            // Suppress the repeated jagged cross-head highlight band.
            // The same locks and their material keep a restrained, broad
            // crown mass with individual dark/light planes from real normals.
            float crown=smoothstep(.07,.17,p.y)*(1.-smoothstep(.26,.37,p.y));
            float broad=crown*edge(.56,layer)*edge(.38,facing);
            glint=.28*glint+.30*broad;
            value*=mix(.89,1.02,smoothstep(-.12,.16,p.y));
        }
        vec3 reflection=vec3(.093,.125,.201)+base*vec3(.21,.24,.27);
        if(hero_cut_v5_lock){
            // Strand-space UV follows the actual closed curved loft. One
            // tapered directional highlight across each lock and no noisy
            // cross-head highlight band. Keep the selected hair dye.
            float strand=smoothstep(.18,.39,UV.x)*(1.-smoothstep(.58,.79,UV.x));
            float taper=smoothstep(.09,.22,UV.y)*(1.-smoothstep(.61,.88,UV.y));
            float diffuse_strand=strand*taper*edge(.41,layer)*edge(.24,facing);
            glint=.13*glint+.43*diffuse_strand*major_detail;
        }
        if(hero_hair_v6){
            // Arc-space painted planes follow every curved closed loft.
            // One broad taper and a restrained, narrower parallel stroke.
            // Root/scalp t=0 and pinned terminal t=1 have no strand shine.
            float arc=UV.y;
            float curve=.08*sin(3.14159*arc)-.045*arc;
            float u=UV.x+curve;
            float life=smoothstep(.06,.18,arc)*(1.-smoothstep(.70,.96,arc));
            float band=smoothstep(.13,.28,u)*(1.-smoothstep(.43,.61,u));
            float filament=smoothstep(.61,.68,u)*(1.-smoothstep(.73,.82,u));
            float taper=smoothstep(.22,.37,arc)*(1.-smoothstep(.62,.81,arc));
            float plane=edge(.39,layer)*edge(.20,facing)*life;
            float seam=(1.-smoothstep(.035,.15,u)+smoothstep(.86,.98,u))*life;
            // A shape-defined shadow rather than a cross-head painted stripe.
            value*=1.-.11*seam*minor_detail;
            glint=.045*glint+plane*(.72*band*major_detail+.24*filament*taper*minor_detail);
            reflection=vec3(.105,.139,.218)+base*vec3(.17,.22,.27);
        }
        if(hero_hair_frost_v7){
            // Deliberate anime ink planes. Each real broad curved lock gets
            // one arched ribbon highlight, a narrow offset accent, and a
            // darker seam at the adjacent lock. The cap/root is matte.
            float t=UV.y;
            float u=UV.x+.12*sin(3.14159*t)-.07*t;
            float life=smoothstep(.06,.20,t)*(1.-smoothstep(.72,.97,t));
            float sweep=smoothstep(.14,.31,t)*(1.-smoothstep(.58,.80,t));
            float broad=smoothstep(.10,.25,u)*(1.-smoothstep(.50,.68,u));
            float nib=smoothstep(.65,.70,u)*(1.-smoothstep(.755,.82,u));
            float niblength=smoothstep(.26,.36,t)*(1.-smoothstep(.54,.69,t));
            float occlusion=(1.-smoothstep(.03,.17,u)+smoothstep(.82,.97,u))*life;
            value=mix(value,deep,.34*occlusion*minor_detail);
            float keyplane=edge(.31,layer)*edge(.19,facing);
            glint=.035*glint+keyplane*life*(.96*broad*sweep*major_detail+.37*nib*niblength*minor_detail);
            reflection=(vec3(.11,.147,.24)+base*vec3(.37,.48,.64))*(1.-.32*pearl);
        }
        if(hero_hair_ribbon_v9){
            // The gathered cap and actual five long tie-local lock meshes
            // have the same width/arc UV contract. One curved satin ribbon
            // and a narrower staggered accent follow the long flow. Do not
            // paint the separate original knot, band or cloth bow.
            float t=UV.y;
            float u=UV.x+.11*sin(6.28318*t)-.035*t;
            float life=smoothstep(.07,.20,t)*(1.-smoothstep(.75,.97,t));
            float broad=smoothstep(.10,.29,u)*(1.-smoothstep(.53,.72,u));
            float taper=smoothstep(.14,.27,t)*(1.-smoothstep(.68,.87,t));
            float nib=smoothstep(.67,.71,u)*(1.-smoothstep(.77,.86,u));
            float niblength=smoothstep(.27,.38,t)*(1.-smoothstep(.62,.79,t));
            float seam=(1.-smoothstep(.035,.17,u)+smoothstep(.83,.98,u))*life;
            float plane=edge(.34,layer)*edge(.21,facing)*life;
            value=mix(value,deep,.25*seam*minor_detail);
            glint=.035*glint+plane*(.89*broad*taper*major_detail+.32*nib*niblength*minor_detail);
            reflection=(vec3(.10,.143,.228)+base*vec3(.30,.40,.53))*(1.-.34*pearl);
        }
        if(hero_hair_wild_v10){
            // Bold drawn flame-flake plane on each continuous sculpted
            // brow-to-crest lock, not unconnected petal highlights. Warm
            // copper/flax and darker dyes retain their own selected pigment.
            float t=UV.y;
            float u=UV.x+.10*sin(3.14159*t)-.045*t;
            float life=smoothstep(.055,.18,t)*(1.-smoothstep(.77,.97,t));
            float blade=smoothstep(.11,.29,u)*(1.-smoothstep(.51,.69,u));
            float taper=smoothstep(.17,.29,t)*(1.-smoothstep(.64,.86,t));
            float nib=smoothstep(.68,.73,u)*(1.-smoothstep(.79,.86,u));
            float seam=(1.-smoothstep(.035,.16,u)+smoothstep(.84,.98,u))*life;
            float plane=edge(.34,layer)*edge(.21,facing)*life;
            value=mix(value,deep,.27*seam*minor_detail);
            glint=.030*glint+plane*(.94*blade*taper*major_detail+.25*nib*taper*minor_detail);
            reflection=(vec3(.105,.135,.207)+base*vec3(.37,.42,.52))*(1.-.34*pearl);
        }
        if(hero_hair_distance_v8 && macro_mix>0.){
            // At a 16-35 px scalp, one readable directional crown mass is
            // better than repeatedly alternating half-pixel stripes. Keep
            // the silhouette dark and respect dye, including white/pearl.
            float crown=mix(.30,1.,smoothstep(-.11,.22,p.y));
            float mass=crown*edge(.40,layer)*edge(.22,facing);
            vec3 macro_reflect=(vec3(.075,.109,.177)+base*vec3(.20,.25,.29))*(1.-.52*pearl);
            reflection=mix(reflection,macro_reflect,macro_mix);
            glint=mix(glint,.60*mass,macro_mix);
            value*=1.-.075*pearl*(1.-edge(.04,layer))*macro_mix;
        }
        value+=reflection*glint*(reaper_ink?.62:1.);
        float rim=(1.-edge(.32,facing))*edge(-.04,n.y)*edge(-.48,layer);
        value+=rim*(vec3(.041,.062,.113)+.105*base);
#ifdef SOCIETY
        // A cool reflection shows through the tapered ends of the locks.
        float tips=1.-smoothstep(-.22,.04,p.y);
        value+=tips*(1.-pearl)*(.23+.77*rim)*vec3(.026,.042,.079);
        value*=1.-.17*smoothstep(.12,.29,p.y)*(1.-shine);
#endif
    }else if(surface_kind==3){
        value=mix(base*vec3(.45,.22,.18),base,lit);
        value=mix(value,vec3(1.,.89,.54),edge(.82,light));
        value=mix(value,vec3(1.,.98,.86),edge(.946,light));
    }else if(surface_kind==4){
        // The mask, horn and carapace edges catch a harder, colder
        // highlight than the neighbouring cloth, even in muted dyes.
        vec3 under=base*vec3(.125,.116,.233);
        vec3 violet=base*vec3(.426,.443,.615);
        vec3 enamel=base*vec3(.977,.976,1.);
        value=mix(under,violet,edge(-.15,light));
        value=mix(value,enamel,edge(.334,light));
        float bevel=(1.-edge(.35,facing))*edge(-.21,n.y);
        value=mix(value,vec3(1.,.993,.987),max(.48*edge(.86,light),.38*bevel));
    }else{
        // A cool shadow on ivory and a distinct slate crest on black.
        // Keep bright fabric dyes saturated through the key transition.
        vec3 shadow=base*vec3(.344,.377,.553);
#ifdef SOCIETY
        // Keep the crisp two planes of a cel shadow. Soften the shoulder
        // transition where the sleeve and fitted body meet on pale cloth.
        float cotton=smoothstep(.26,.69,luma);
        shadow+=cotton*base*vec3(.218,.204,.14);
        lit=mix(lit,smoothstep(.06,.53,light),.48*cotton);
        dark*=1.-.31*cotton;
#endif
        value=mix(shadow,base,lit);
        value=mix(value,base*vec3(.119,.115,.229),dark);
        float slate=1.-smoothstep(.05,.48,luma);
        value+=crest*(slate*vec3(.018,.026,.044)+.058*base);
        float rim=(1.-edge(.267,facing))*edge(.16,n.y);
        value+=rim*(slate*vec3(.033,.047,.079)+.18*base);
        if(reaper_ink){
            // Kuro/ivory fabric reads as two solid ink planes rather than shiny plastic.
            float charcoal=1.-smoothstep(.025,.16,luma);
            value=mix(value,mix(ink,base*vec3(.73,.8,.97),lit),charcoal*.66);
            value+=charcoal*crest*vec3(.009,.012,.024);
        }
#ifdef SOCIETY
        if(tailoring==1){
            // Pinched at the obi, with a pair of tapering creases that
            // follow the underarm and the raised seam around the nape.
            vec2 p=UV2;
            float arc=p.y-.659+.53*p.x*p.x;
            float tuck=p.y-.237-.27*p.x-.55*p.x*p.x;
            float dart=abs(p.x)-(.043+.344*p.y);
            float taper=smoothstep(.25,.41,p.y)*(1.-smoothstep(.47,.61,p.y));
            float pulled=taper*(1.-edge(.021,abs(dart)));
            float cinch=1.-edge(.017,abs(tuck));
            float seam=1.-edge(.005,abs(arc));
            value*=1.-.25*pulled-.22*cinch-.59*seam;
            value+=base*(.083*(1.-edge(.012,abs(tuck-.031)))+.055*edge(.01,arc));
        }else if(tailoring==2){
            // A small knotted tie drawn on the back of the existing
            // wrap. The forward-facing linen obi remains unobstructed.
            vec2 p=UV2-vec2(-.008,.007);
            float rear=smoothstep(.05,.15,UV.x);
            float x=abs(p.x);
            float bands=abs(abs(p.y+.026*x)-.015-.11*x);
            float pull=abs(p.y+.59*x-.003);
            float folds=max(1.-edge(.007,bands),1.-edge(.008,pull));
            float knot=max(.78*abs(p.x-.21*p.y),abs(p.y+.13*p.x));
            float braid=1.-edge(.031,knot);
            float inner=1.-edge(.021,knot);
            value*=.75;
            vec3 tie=value*(1.-.68*folds);
            tie=mix(tie,ink,braid);
            tie+=inner*(value*1.19+base*.14);
            value=mix(value,tie,rear);
        }
#endif
        if(panel==1){
            bool inside=FRONT_FACING!=(side>0.);
            if(inside) value*=vec3(.057,.103,.19);
            value*=1.-.55*(1.-edge(.0027,abs(UV.x-.031)));
        }else if(panel==7){
            // Folded inner facing and a split chevron woven into the hem.
            float point=abs(fract(UV.x*6.)-.5);
            float border=UV.y-.117*point;
            float facing_band=1.-edge(.048,UV.x);
            float chevron=edge(.858,border)*(1.-edge(.883,border));
            float trim=max(max(facing_band,chevron),edge(.962,UV.y));
            value=mix(value,piping.rgb*mix(.42,.97,lit),trim);
            value*=1.-.56*(1.-edge(.004,abs(UV.x-.059)));
        }else if(panel==3){
            float phase=UV.x*TAU;
            float fold=(reaper_uniform?6.:8.)*phase+.33*sin(3.*phase)+.24*UV.y;
            float groove=edge(.48,cos(fold))*smoothstep(.02,.56,UV.y);
            if(hero_cut_v4){
                float f=fract(hero_cut_phase(phase,UV.y,side)/TAU);
                float press=smoothstep(.08,.41,UV.y);
                float facet=hero_cut_knife(hero_cut_phase(phase,UV.y,side));
                float seam=(1.-edge(.022,abs(f-.26)))*smoothstep(.16,.46,UV.y);
                // Wide real folds, a single dark valley and narrow raised
                // edge, keeping the original fabric dye visible.
                value*=1.-mix(.37*groove,.37*facet+.19*seam,press);
                value+=press*(1.-edge(.050,abs(f-.10)))*lit*(base*.14+vec3(.008,.012,.022));
            }else if(academy_tailor_v2){
                // Match the sculpted knife facets. Keep dark crease in the
                // fold and soften the distal pen stroke into the real hem.
                float pressed=smoothstep(.14,.47,UV.y);
                float knife=academy_knife(6.*phase+.33*sin(3.*phase)+.24*UV.y);
                float f=fract((6.*phase+.33*sin(3.*phase)+.24*UV.y)/TAU);
                float edge_ink=(1.-edge(.021,abs(f-.28)))*smoothstep(.26,.52,UV.y);
                value*=1.-mix(.73*groove,.43*knife*edge(.25,knife)+.19*edge_ink,pressed);
                value+=vec3(.009,.012,.023)*edge(.80,sin(fold))*lit*(1.-pressed);
                value+=pressed*(1.-edge(.035,abs(f-.115)))*lit*base*.12;
            }else{
                value+=vec3(.009,.012,.023)*edge(.80,sin(fold))*lit;
                value*=1.-.73*groove;
                value*=1.-.57*(1.-edge(.042,abs(cos(fold)-.67)))*smoothstep(.36,.87,UV.y);
            }
            value*=mix(.58,1.,smoothstep(0.,.32,UV.y));
#ifdef SOCIETY
            // The narrow crest of each pleat catches more sky than
            // the broad plane beside it, especially on midnight cloth.
            float raised=edge(.69,sin(fold))*smoothstep(.04,.32,UV.y);
            value*=.76+.24*slate;
            value+=raised*(base*.053+slate*vec3(.009,.013,.026));
#endif
            if(manga_fold_ink && reaper_uniform && !hero_cut_v4) {
                // Wide, tapered blue-black pen facets complement the existing
                // physically gathered pleats instead of adding fine noise.
                float charcoal=1.-smoothstep(.035,.12,luma);
                float taper=smoothstep(.08,.32,UV.y)*(1.-smoothstep(.89,.97,UV.y));
                float bevel=edge(.22,sin(fold))*edge(.08,light);
                float ink_fold=edge(.08,-sin(fold))*(1.-edge(.03,light));
                float ink_weight=charcoal*taper;
                value*=1.-.24*ink_weight*ink_fold;
                value+=ink_weight*bevel*vec3(.031,.043,.071);
            }
        }else if(panel==4){
            // Repeat the broad angular highlight beneath the flared sleeve;
            // exclude the shoulder seam, cuff trim and bright dye choices.
            if(manga_fold_ink && reaper_uniform && !hero_cut_v4) {
                float charcoal=1.-smoothstep(.035,.12,luma);
                float taper=smoothstep(.16,.54,UV.y)*(1.-smoothstep(.84,.93,UV.y));
                float fan=sin(TAU*UV.x-.47*side)+.34*(UV.y-.5);
                float bevel=edge(.03,fan)*edge(.13,light);
                float ink_fold=(1.-edge(-.22,fan))*(1.-edge(.05,light));
                float ink_weight=charcoal*taper;
                value*=1.-.28*ink_weight*ink_fold;
                value+=ink_weight*bevel*vec3(.026,.038,.064);
            }
            if(academy_tailor_v2){
                float back=max(0.,sin(TAU*UV.x));
                float phase=3.*TAU*UV.x+.45*UV.y+side*.42;
                float fan=academy_knife(phase);
                float press=smoothstep(.15,.68,UV.y)*(1.-smoothstep(.84,.95,UV.y))*back*back;
                value*=1.-.23*press*fan;
                value+=base*(.14*press*(1.-fan)*lit);
            }
            if(hero_cut_v4){
                float rear=max(0.,sin(TAU*UV.x));
                float outer=max(0.,side*cos(TAU*UV.x));
                float drape=smoothstep(.10,.44,UV.y)*(1.-smoothstep(.78,1.,UV.y));
                float facet=hero_cut_knife(3.*TAU*UV.x+.26*UV.y+side*.19);
                value*=1.-.30*drape*rear*rear*facet;
                value+=drape*(.12*rear+.06*outer)*(1.-facet)*lit*(base+vec3(.012,.015,.024));
            }
            float band=reaper_uniform?edge(.992,UV.y)*.62:max(edge(.962,UV.y),1.-edge(.008,abs(UV.y-.914)));
            vec3 lining=piping.rgb;
#ifdef SOCIETY
            if(academy_blue) lining*=indigo;
#endif
            value=mix(value,lining*mix(.43,.95,lit),band);
            value*=1.-(reaper_uniform?.20:.56)*(1.-edge(.006,abs(UV.y-.949)));
            float bend=side>0.?right_drive.w:left_drive.w;
            float pinch=UV.y-.59-.094*cos(UV.x*TAU)-.04*bend;
            float dart=1.-edge(.012+.014*bend,abs(pinch));
            value*=1.-.49*dart*bend;
#ifdef SOCIETY
            float drape=UV.y-.68-.19*cos(TAU*UV.x-.47*side);
            float crease=(1.-edge(.018,abs(drape)))*smoothstep(.48,.81,UV.y);
            value*=1.-.19*crease;
#endif
        }else if(panel==6){
            float ridge=cos(UV.x*TAU+UV.y*2.4);
            value*=1.-.29*edge(.72,ridge);
            value=mix(value,piping.rgb*.59,1.-edge(.015,abs(.89-UV.y)));
        }else if(panel==5){
            float fold=cos(15.*UV.y+3.1*sin(TAU*UV.x-.62));
            value*=1.-.34*(1.-edge(-.77,fold));
        }else if(panel==8){
            // A single line of piping follows each split, thinning towards the tail.
            float run=smoothstep(.35,.76,UV.y);
            float edge_line=1.-edge(.033-.019*run,UV.x);
            float cuff=edge(.964,UV.y);
            float vent=run*edge(.984,UV.x);
            float border=max(max(edge_line,cuff),vent);
            value=mix(value,piping.rgb*mix(.48,1.,lit),border);
            float seam_line=1.-edge(.005,abs(UV.x-.047+.019*run));
            value*=1.-.33*seam_line;
            float pleat=UV.x-.82-.11*run;
            value*=1.-.23*run*(1.-edge(.018,abs(pleat)));
        }else if(panel==9){
            // Work around both sides of the jacket so the seams follow
            // the actual folds through crouches and shoulder turns.
            float arc=min(UV.x,1.-UV.x);
            float lateral=min(arc,.5-arc);
            float cut=UV.y+.071*sin(UV.y*3.);
            float seam=lateral-(.141-.087*cut);
            float welt=1.-edge(.012-.008*cut,abs(seam));
            float center=1.-edge(.003,arc);
            float tuck=1.-edge(.012,abs(seam-.016));
            float shoulder=1.-edge(.34,UV.y+1.35*lateral);
            value*=1.-.49*tuck-.21*shoulder;
            value=mix(value,piping.rgb*mix(.42,.96,lit),welt);
            value*=1.-.64*center;
        }else if(panel==10){
            float band=UV.y-.084*sin(UV.x*TAU);
            value=mix(value,piping.rgb*mix(.47,1.,lit),1.-edge(.048,abs(band-.455)));
            value=mix(value,vec3(.92,.877,.77)*mix(.53,1.,lit),1.-edge(.019,abs(band-.553)));
            value*=1.-.34*edge(.936,UV.y);
        }else if(panel==11 || panel==12){
            float binding=UV.y-.036*abs(UV.x-.5);
            float trim=max(edge(.952,binding),1.-edge(.008,abs(binding-.908)));
            float ridge=sin(8.*UV.x+4.*UV.y+.74*sin(motion.w-5.*UV.y));
            value*=1.-.38*edge(.71,ridge)*smoothstep(.07,.46,UV.y);
            value=mix(value,piping.rgb*mix(.44,.94,lit),trim);
        }else if(panel==13){
            value=mix(value,piping.rgb*mix(.46,.83,lit),.67*edge(.94,UV.y));
            value*=1.-.41*(1.-edge(.015,abs(.891-UV.y)));
        }
        if(panel!=0){
            float hem=1.-UV.y;
            if(panel==1 || panel==2 || panel==6 || panel==7 || panel==8 || panel>=11) hem=min(hem,min(UV.x,1.-UV.x));
            value=mix(ink,value,edge(.0035,hem));
        }
    }
    // Preserve outfit dye, face-plane art, existing highlight and ink.
    // Tunic uses its original instance tailoring flag; code-native sleeves
    // and hakama keep their dynamic panel UV. Other shared coat pieces skip.
    if(hero_paint_kind==1 || hero_paint_kind==2 ||
       (hero_paint_kind==3 && (tailoring==1 || panel==3 || panel==4))) {
        vec3 marks=texture(hero_paint,UV).rgb;
        float scope=hero_paint_kind==1?1.-smoothstep(-.15,-.085,local_point.z):1.;
        value*=1.-scope*.22*marks.r;
        if(hero_paint_kind==2) {
            // A restrained blue pen stroke aligned with each loft's UV.
            // The existing dynamic cel lighting still owns the silhouette.
            value+=scope*marks.g*(vec3(.065,.09,.145)+.08*base)*smoothstep(-.4,.45,light);
        } else value+=scope*marks.g*base*.12;
        value*=1.-scope*.05*marks.b;
    }
    if(hero_wardrobe_detail==1){
        // Sewn edge stays on the original rolled lapel's pattern UV. A
        // restrained raised thread plane, not an emissive stripe.
        float run=smoothstep(.03,.18,UV.y)*(1.-smoothstep(.87,1.,UV.y));
        float seam=1.-smoothstep(.007,.018,abs(UV.x-.36));
        float welt=1.-smoothstep(.012,.029,abs(UV.x-.407));
        float stitch=smoothstep(.18,.38,fract(UV.y*49.))*(1.-smoothstep(.75,.90,fract(UV.y*49.)));
        value*=1.-run*(.19*seam+.11*welt);
        value+=run*stitch*welt*lit*base*.11;
    }else if(hero_wardrobe_detail==2){
        float hem=1.-smoothstep(.007,.017,abs(UV.y-.944));
        float welt=1.-smoothstep(.008,.019,abs(UV.y-.965));
        value*=1.-.23*hem;
        value+=welt*base*(.035+.08*lit);
    }else if(hero_wardrobe_detail==3){
        float edge_band=1.-smoothstep(.010,.024,min(abs(UV.y-.13),abs(UV.y-.87)));
        value*=1.-.14*edge_band;
        value+=edge_band*base*.05*lit;
    }else if(hero_wardrobe_detail==4 && surface_kind==2){
        // A small nail plate on the actual dorsal distal phalanx. The
        // fingertip and original grip length remain physical mesh geometry.
        float nail=smoothstep(.78,.92,UV.x)*smoothstep(.79,.87,UV.y)*(1.-smoothstep(.955,.987,UV.y));
        value=mix(value,value*vec3(1.05,.96,.96)+base*.046,nail*.72);
        float fold=(1.-smoothstep(.014,.034,abs(UV.y-.47)))*smoothstep(.55,.85,UV.x);
        value*=1.-.07*fold;
    }else if(hero_wardrobe_detail==5){
        // Subtle directional woven rattan/cloth grain only on sole/ties.
        float braid=.5+.5*sin(UV.x*TAU*9.+UV.y*TAU*13.);
        value*=.94+.06*braid;
    }else if(hero_wardrobe_detail==6 && surface_kind==2){
        float fold=(1.-smoothstep(.014,.035,abs(UV.y-.78-.08*UV.x)))*(1.-smoothstep(.60,.82,UV.x));
        value*=1.-.08*fold;
    }
    // The nib narrows into the light. Keep the face contours fine and
    // put the heavier weight under locks, folded hems and armour edges.
    float pressure=1.-.35*light;
    float width=surface_kind==2?.059:surface_kind==1?.146:.118;
    if(reaper_ink)width*=surface_kind==2?1.10:1.15;
    if(hero_cut_v4) width*=surface_kind==1?.84:surface_kind==2?.90:.93;
    if(hero_face_v7&&surface_kind==2)width*=.79;
    float line=1.-edge(width*pressure,facing);
    value=mix(value,ink,line*.95);
#ifdef SOCIETY
    // The cold sky fills the shadow, with a soft band of reflected stone
    // under the arms. Dark garments keep their ink and pale ones retain hue.
    float up=dot(n,VIEW_MATRIX[1].xyz);
    float shoulder=smoothstep(-.42,.86,up);
    float wrap=smoothstep(-.40,.68,sun_dot);
    float fabric=surface_kind==0?1.:0.;
    float skin=surface_kind==2?1.:0.;
    float hair=surface_kind==1?1.:0.;
    float deep_dye=1.-smoothstep(.035,.26,luma);
    float silhouette=1.-smoothstep(.07,.40,facing);
    float clean=1.-line;
    float fill=smoothstep(-.3,.85,light);
    vec3 textile=value*(.85+.13*fill+.06*shoulder);
    if(panel==3 || panel==4) {
        // Bind the gradient to the fabric so it moves with every fold.
        float hem=smoothstep(.57,1.,UV.y);
        textile*=mix(vec3(1.),vec3(.79,.84,.93),hem);
        textile+=base*vec3(.021,.035,.061)*shoulder*clean;
    }
    value=mix(value,textile,fabric);
    vec3 shade=mix(vec3(.53,.59,.80),vec3(.70,.77,.95),shoulder);
    shade=mix(shade,vec3(.92,.92,.98),skin);
    vec3 fill_tint=value*shade;
    fill_tint+=value*.041*fabric;
    fill_tint+=clean*(.33+.67*deep_dye)*mix(vec3(.009,.005,.005),vec3(.005,.011,.027),shoulder);
    float glint=hair*smoothstep(.12,.32,local_point.y)*smoothstep(.37,.74,up);
    fill_tint+=glint*clean*vec3(.015,.023,.05);

    // A narrow warm turn on the lit silhouette separates dark locks and
    // shoulders from the background without washing out dyes or the ink.
    float rim=silhouette*smoothstep(.14,.68,sun_dot)*clean;
    vec3 direct=value*vec3(.493,.373,.205)*(.55+.45*wrap);
    direct*=1.-skin*.65;
    direct+=vec3(.5,.286,.132)*rim*(.67+.74*hair);
    direct+=vec3(.075,.048,.022)*glint*clean;
    if(glow>0.) {
        fill_tint=value+base*glow;
        direct=vec3(0.);
    }
    ALBEDO=direct*(1.-hit_flash_amount);
    EMISSION=mix(fill_tint,vec3(1.4),hit_flash_amount);
    SPECULAR=0.;
#else
    ALBEDO=mix(value+base*glow,vec3(1.4),hit_flash_amount);
#endif
}
