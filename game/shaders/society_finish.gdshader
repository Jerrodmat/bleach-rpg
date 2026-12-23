shader_type spatial;

// WorldArt batches boxes, posts, roof hips and light panels independently.
uniform int kind;
uniform bool sokyoku_cliff_art = false;
// Optional CC0 stone microdetail, only on the tall outer enclosure plinths.
uniform bool stone_detail_enabled = false;
uniform sampler2D stone_detail_arm : hint_default_white, filter_linear_mipmap, repeat_enable;
uniform sampler2D stone_detail_normal : hint_normal, filter_linear_mipmap, repeat_enable;
uniform vec4 tint : source_color = vec4(1.0);
varying vec3 world;
varying vec3 part;
varying flat vec3 extent;
varying vec3 facing;
varying flat float side;

void vertex() {
    world = (MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    facing = normalize(MODEL_NORMAL_MATRIX*NORMAL);
    extent = vec3(length(MODEL_MATRIX[0].xyz),length(MODEL_MATRIX[1].xyz),length(MODEL_MATRIX[2].xyz));
    part = VERTEX*extent;
    side = step(.7,abs(NORMAL.x));
}

float pigment(vec2 p) {
    vec3 q=fract(p.xyx*vec3(.1031,.103,.0973));
    q+=dot(q,q.yzx+33.33);
    return fract((q.x+q.y)*q.z);
}

float wash(vec2 p) {
    vec2 q=floor(p);
    vec2 u=smoothstep(vec2(0.),vec2(1.),fract(p));
    return mix(mix(pigment(q),pigment(q+vec2(1.,0.)),u.x),
               mix(pigment(q+vec2(0.,1.)),pigment(q+1.),u.x),u.y)-.5;
}

// Keep fine lines from crawling over distant buildings.
float joint(float p,float width,float pixel) {
    float t=abs(fract(p+.5)-.5);
    float blur=max(.001,pixel*.55);
    return (1.-smoothstep(width-blur,width+blur,t))*(1.-smoothstep(.28,1.,pixel));
}

void fragment() {
    vec3 base=COLOR.rgb*tint.rgb;
    vec3 n=abs(normalize(facing));
    float top=step(.86,n.y);
    vec2 p=top>.5 ? world.xz : vec2(n.x>n.z ? world.z:world.x,world.y);
    vec2 pixel=fwidth(p);
    float fade=1.-smoothstep(.015,.15,max(pixel.x,pixel.y));
    float speckle=(pigment(floor(p*22.))-.5)*fade;
    vec3 col=base;
    float rough=.8;
    float metal=0.;
    vec3 glow=vec3(0.);
    vec3 remnant=.5*extent-abs(part);
    float edge_dist=top>.5 ? min(remnant.x,remnant.z) :
        min(remnant.y,mix(remnant.x,remnant.z,side));
    float edge_blur=.52*max(pixel.x,pixel.y);
    float arris=1.-smoothstep(.007-edge_blur,.033+edge_blur,edge_dist);
    arris*=1.-smoothstep(.036,.16,edge_blur);
    bool slate=base.b>base.r*1.35 && base.b<.185;
    bool rampart=extent.y>6. && base.b>base.r*1.14 && base.b>.18 && base.b<.39;

    // Only the original ExecutionHill base and its tall revetment pieces.
    // No geometry displacement; keep the walkable cap, stairs, posts,
    // actual architectural courses and the rest of Seireitei unchanged.
    bool hill_face=kind==0 && top<.5 && extent.y>15.5 && extent.y<17.6 &&
        world.x>-48. && world.x<-22. && world.z>-117. && world.z<-90.;
    if(sokyoku_cliff_art && hill_face) {
        // A pale wind-cut stone mass rather than another castle brick wall.
        // x+z keeps pigment continuous around the rectangular collision hull,
        // including the visual stone panels attached to its south/east sides.
        vec2 rock=vec2(world.x+world.z,world.y);
        float macro=wash(rock*vec2(.29,.16));
        float fault=rock.x*.22+.14*wash(rock*vec2(.17,.29))+.053*rock.y+
            .048*sin(rock.y*.53+rock.x*.42);
        float seam=joint(fault,.022,fwidth(fault));
        float edge=joint(fault-.061,.035,fwidth(fault));
        float facette=pigment(vec2(floor(fault),17.));
        float strata=sin(rock.y*1.3+.65*wash(rock*.51)+.18*rock.x);
        float bed=sin(rock.y*.48+.38*wash(rock*.22)-.063*rock.x);
        float foot=smoothstep(1.4,5.8,world.y);
        float cap=smoothstep(15.4,17.1,world.y);
        vec3 cool=vec3(.30,.32,.36);
        vec3 warm=vec3(.55,.49,.40);
        col=mix(cool,warm,clamp(.28+.46*foot+.13*cap+.21*macro,0.,1.));
        col*=.91+.19*facette+.096*strata+.078*bed;
        col*=1.-.33*seam+.11*edge;
        col+=vec3(.029,.021,.012)*speckle;
        rough=.96;
    } else if(kind==2) {
        float fiber=sin(UV.x*TAU*89.)*(1.-smoothstep(.003,.009,fwidth(UV.x)));
        float wraps=joint(p.y*20.,.125,pixel.y*20.);
        col=base*(.94+.095*fiber-.22*wraps+.15*speckle+.033*cos(p.y*14.));
        rough=.95;
    } else if(kind==7){
        // Translucent paper, with darker frames and silhouettes inside the hall.
        bool window=max(extent.x,extent.z)>3.;
        // The district can turn a hall a quarter turn. Work in the local
        // panel coordinates for the lattice so it turns with the building.
        vec2 uv=vec2(mix(part.x,part.z,side),part.y);
        vec2 half_size=vec2(mix(extent.x,extent.z,side),extent.y)*.5;
        vec2 count=window ? vec2(6.,4.) : vec2(2.,2.);
        vec2 freq=count/(2.*half_size);
        vec2 grid=(uv+half_size)*freq;
        float slats=max(joint(grid.x,.057,pixel.x*freq.x),joint(grid.y,.039,pixel.y*freq.y));
        float frame=min(half_size.x-abs(uv.x),half_size.y-abs(uv.y));
        float edge=smoothstep(0.,window?.052:.03,frame);
        float screen=(1.-slats*.91)*edge*(1.-top);
        float warmth=.97+.09*cos(uv.y*5.)+.045*speckle;
        float vellum=window ? .71-.35*smoothstep(-.3,.75,part.y) : .98;
        col=mix(vec3(.058,.019,.012),base*vellum*warmth,screen);
        glow=base*screen*warmth*(window ? .095 : 1.05);
    } else if(base.r>.62 && base.g>.24 && base.b<.155){
        // Aged brass. Retain a legible warm midtone under the overhangs.
        float band=pow(max(0.,1.-abs(dot(NORMAL,VIEW))),3.);
        float age=wash(p*vec2(13.,19.))+.35*speckle;
        float bevel=kind==0 ? arris : 0.;
        col=base*(.71+.42*age+.23*band+.43*bevel);
        metal=.44;
        rough=.42+.14*age;
        glow=base*(.125+.085*bevel);
    } else if(kind==3 && base.b>base.r && max(extent.x,extent.z)>4.) {
        // Curved charcoal tiles run down the roof pitch. Cylindrical highlights
        // are broken by the overlap of each successive course.
        // The roof primitive has smooth cylinder normals. Recover each flat
        // hip from its plane, then bend the light across the roll of a tile.
        vec3 plane=normalize(cross(dFdx(world),dFdy(world)));
        plane*=sign(dot(plane,facing));
        bool across=abs(plane.x)>abs(plane.z);
        vec3 tangent=across ? vec3(0.,0.,1.) : vec3(1.,0.,0.);
        vec2 grid=(across ? world.zx : world.xz)*vec2(2.72,1.96);
        vec2 fw=fwidth(grid);
        float detail=1.-smoothstep(.34,.95,fw.x);
        float ridge=joint(grid.x,.15,fw.x);
        float flare=joint(grid.x-.066,.049,fw.x);
        float lip=joint(grid.y,.034,fw.y);
        float shade=joint(grid.x+.178,.058,fw.x);
        float value=1.+.39*(pigment(floor(grid))-.5)*detail;
        float glaze=1.14+.58*ridge+.76*flare-.51*shade+.17*cos(grid.x*TAU)*detail;
        col=base*(glaze*value*(1.-.46*lip)+.22*speckle);
        float curve=(.17+.65*ridge)*detail*sin(grid.x*TAU);
        NORMAL=normalize(mat3(VIEW_MATRIX)*(plane+curve*tangent));
        rough=.62-.19*ridge;
    } else if(kind==0 && slate && extent.y<.63 && max(extent.x,extent.z)>3.){
        float along=extent.x>extent.z ? part.x : part.z;
        float sheet=along*(extent.y>.52 ? .92 : 2.72);
        float width=fwidth(sheet);
        float seam=joint(sheet,.03,width);
        float profile=part.y/extent.y+.5;
        // Use the edge of the coping stone for a fine exposed highlight and
        // a shadow at its foot. Thinner rows are overlapped half-round tiles.
        float lip=smoothstep(.85,.95,profile);
        float bevel=smoothstep(.015,.16,profile);
        float value=.78+.45*bevel+.58*lip-.63*seam+.32*speckle;
        if(extent.y<.4){
            float crown=joint(sheet-.51,.16,width);
            float glaze=joint(sheet-.56,.054,width);
            value+=.78*crown+.89*glaze;
            value*=.72+.28*top+.24*profile;
        }
        col=(base+vec3(.016,.014,.018))*value;
        rough=.55;
    } else if(kind==0 && ((slate && extent.y>.65 && max(extent.x,extent.z)>2.) || rampart)){
        // Basalt plinth courses, laid in a running bond.
        vec2 frequency=rampart ? vec2(.51,1.09) : vec2(.88,2.1);
        vec2 brick=p*frequency;
        vec2 filter_size=pixel*frequency;
        if(rampart) brick+=vec2(wash(p*1.1),wash(p*1.4))*.073;
        brick.x+=.5*mod(floor(brick.y),2.);
        float mortar=max(joint(brick.x,.015,filter_size.x),joint(brick.y,.029,filter_size.y));
        float edge=joint(brick.y+.054,.024,filter_size.y);
        float ashlar=pigment(floor(brick));
        vec3 rock=rampart ? base*vec3(.83,.79,.76) : base+vec3(.059,.045,.041);
        col=rock*(.76+.53*ashlar+.37*speckle+.34*edge-.6*mortar);
        if (rampart) {
            float weathering=.18*wash(p*vec2(.56,.22))+.15*wash(p*vec2(5.2,1.2));
            col*=.53+.42*smoothstep(.0,2.5,16.65-world.y)+weathering;
        }
        col*=.62+.38*smoothstep(.0,.72,world.y);
        // Actual outer-wall plinths: 52m long, 4m high, blue-slate tint.
        // Preserve the authored courses and do not texture the Sokyoku cliff,
        // plaster walls, buildings, roofs or top faces. Fade before subpixel.
        if(stone_detail_enabled && slate && top<.5 && extent.y>=3.7 &&
                extent.y<=4.3 && max(extent.x,extent.z)>40.) {
            float detail_weight=1.-smoothstep(.035,.17,max(pixel.x,pixel.y));
            if(detail_weight>0.) {
                vec2 stone_uv=p/1.9;
                vec3 stone_arm=texture(stone_detail_arm,stone_uv).rgb;
                vec2 slope=texture(stone_detail_normal,stone_uv).rg*2.-1.;
                col*=mix(1.,.82+.18*stone_arm.r,detail_weight);
                rough=mix(rough,clamp(stone_arm.g,.65,.95),detail_weight*.65);
                vec3 world_tangent=n.x>n.z?vec3(0.,0.,1.):vec3(1.,0.,0.);
                vec3 relief=.22*detail_weight*(world_tangent*slope.x+vec3(0.,1.,0.)*slope.y);
                NORMAL=normalize(NORMAL+mat3(VIEW_MATRIX)*relief);
            }
        }
    } else if(kind==0 && min(base.r,min(base.g,base.b))>.37){
        float eave=smoothstep(.0,1.44,extent.y*.5-part.y);
        float ground=smoothstep(.0,1.35,world.y);
        float weather=(.48+.52*eave)*(.52+.48*ground);
        float patina=wash(p*.74)+.4*wash(p*vec2(9.,2.));
        col=base*mix(1.,weather,1.-top)*(.91+.08*speckle+.098*patina+.05*arris);
        rough=.93;
    } else {
        bool upright=kind==1||extent.y>mix(extent.x,extent.z,side);
        vec2 plank=upright ? p.yx : p;
        if(kind==1 && extent.y>4.)plank.y=UV.x*extent.x*PI;
        float drift=wash(plank*vec2(.85,5.2));
        float stripe=sin(plank.y*63.+3.6*drift+1.35*sin(plank.x*2.3+plank.y*6.));
        float veins=(.119*stripe+.047*cos(plank.y*156.+plank.x*.92))*fade;
        float warm=base.r>base.g*1.7 ? 1. : 0.;
        float worn=kind==0 ? arris*(.54+.41*drift+.34*speckle) : 0.;
        float timber=.98+.19*speckle+.29*drift+.095*sin(3.4*plank.y+.12*plank.x)+veins;
        col=base*mix(vec3(1.),timber*vec3(1.27,1.11,.85),warm);
        col+=vec3(.18,.067,.023)*warm*worn;
        float falloff=smoothstep(.0,.94,extent.y*.5-part.y);
        float foot=smoothstep(.0,.85,extent.y*.5+part.y);
        float height_shade=mix(1.,.45+.55*falloff*foot,step(3.,extent.y));
        col*=height_shade;
        if (warm>.5 && base.r>.29) {
            // Lacquered vermilion darkens under the cap and where it meets stone.
            col=base*vec3(.86,.89,.62)*timber*height_shade+vec3(.24,.093,.027)*worn;
            glow=base*vec3(.028,.034,.021);
            rough=.49+.14*drift;
        }
    }
    ALBEDO=col;
    METALLIC=metal;
    ROUGHNESS=rough;
    EMISSION=glow;
}
