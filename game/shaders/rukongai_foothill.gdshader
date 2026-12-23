shader_type spatial;

// Stable world-space flagstones, including the uninterrupted path at cell seams.
varying vec2 ground;
varying vec3 terrain_normal;
void vertex() {
    ground = (MODEL_MATRIX * vec4(VERTEX, 1.)).xz;
    terrain_normal = normalize(MODEL_NORMAL_MATRIX * NORMAL);
}

float hash(vec2 p) {
    vec3 h = fract(p.xyx * vec3(.1031, .103, .0973));
    h += dot(h, h.yzx + 33.33);
    return fract((h.x + h.y) * h.z);
}

float wash(vec2 uv){
    vec2 i=floor(uv), f=fract(uv);
    f=f*f*(3.-2.*f);
    return mix(mix(hash(i),hash(i+vec2(1.,0.)),f.x),
               mix(hash(i+vec2(0.,1.)),hash(i+1.),f.x),f.y);
}

void fragment(){
    vec2 p = ground;
    float radius = length(p);
    float extent = max(abs(p.x), abs(p.y));
    vec2 road = abs(mod(p+64.,128.)-64.);
    float path = min(road.x, road.y);
    float px = max(.0001,length(fwidth(p)));
    float close = 1. - smoothstep(.016, .16, px);
    float yard = 1.-smoothstep(16.92,17.,extent);
    float street = 1.-smoothstep(11.89,12.,path);
    float in_city = 1.-smoothstep(190.,192.,extent);

    vec2 size = vec2(1.32,.72);
    vec2 grid = p/size;
    grid.x += mod(floor(grid.y),2.)*.5;
    vec2 tile = floor(grid);
    float shade = hash(tile);
    vec2 to_edge = (.5-abs(fract(grid)-.5))*size;
    float edge = min(to_edge.x,to_edge.y);
    float mottled = wash(p*.57);
    float patch = wash(p*2.71+3.*mottled);
    float fleck = wash(p*13.+patch);
    float grain = (wash(p*65.)-.5) * (1.-smoothstep(.011,.055,px));
    float d = edge + (fleck-.5) * .015 + grain*.008;
    float grout = (1.-smoothstep(.001,.009+px*.37,d))*close;
    float wear = (1.-smoothstep(.008,.045,d))*close;
    float vein = .22*mottled + .18*patch + .22*fleck + .30*grain;
    vec3 stone = mix(vec3(.31,.30,.335), vec3(.50,.46,.485), shade);
    stone *= .66 + vein - .44*grout - .09*wear;
    float shore = path+3.*(mottled-.5)+1.8*(patch-.5)+fleck+.51*grain;
    float moss = smoothstep(6.6,10.8,shore);
    vec3 verge = mix(vec3(.065,.115,.076),vec3(.194,.274,.102),mottled*.52+patch*.48);
    vec3 earth = mix(vec3(.329,.218,.149),verge,moss);
    // Faded cart ruts and scraps of old paving survive outside the city.
    float track = abs(abs(path+.26*(mottled-.5)-3.1)-.78);
    float ruts = (1.-smoothstep(.06,.28,track))*smoothstep(6.,11.,max(road.x,road.y));
    earth *= .49+vein+.2*(1.-moss)+.24*mottled-.18*ruts;
    earth += .06*moss*close*smoothstep(.72,.9,.34*grain+.5*fleck+.41*patch);
    float broken = smoothstep(.42,.75,.54*wash(p*.25)+.28*patch+.13*fleck+.16*shade);
    float pavement = smoothstep(4.4,5.6,shore)*(1.-smoothstep(7.8,9.8,shore));
    float paving = mix((.69*pavement+.15)*broken,max(yard,street),in_city);
    vec3 surface = mix(earth, stone, paving);
    // Narrow slate verge. The warm inlay is flush with the walking surface.
    float border = in_city*(1.-yard);
    float curb = abs(path-8.45);
    surface *= 1.-border*(.49*(1.-smoothstep(.43,.47,curb))+.16*smoothstep(8.9,9.,path));
    surface *= 1.-border*.48*(1.-smoothstep(.05,.11,abs(path-11.89)));
    float inlay = border*(1.-smoothstep(.023,.044+px*.3,abs(path-8.19)))*close;
    float strip = abs(radius-11.);
    float brass = max(inlay, 1.-smoothstep(.007,.016+px*.26,strip))*close;
    surface *= 1.-.56*(1.-smoothstep(.014,.022+px*.35,strip))*close;
    surface = mix(surface,vec3(.59,.34,.12)*(.55+vein),brass);
    // Water collects in shallow, uneven depressions after the rain.
    float damp = smoothstep(.618,.715,.49*wash(p*1.13)+.28*patch+.21*fleck+.105*grain);
    damp *= (1.-smoothstep(0.,.9,grout)) * paving * smoothstep(1.25,4.75,abs(p.x));
    float ridge = mix(-.8,1.,smoothstep(.0,.02,d))*wear;
    vec2 sign_uv = sign(fract(grid)-.5);
    vec2 bevel = (to_edge.x<to_edge.y ? vec2(sign_uv.x,0.) : vec2(0.,sign_uv.y))*ridge;
    vec2 slope=(.19*bevel+.043*(vec2(fleck,patch)-.5)+.03*vec2(grain)) * close;
    slope *= paving*(1.-.84*damp);
    // The original pavement shader flattens the normal. Keep its exact
    // flat-road behavior but let the actual hill receive directional light.
    vec3 n = normalize(terrain_normal);
    float relief = smoothstep(.07,.29,1.-n.y);
    vec3 shale = mix(vec3(.18,.13,.079),vec3(.31,.25,.14),mottled*.6+patch*.4);
    surface = mix(surface,shale*(.65+vein),relief*.31);
    NORMAL = normalize((VIEW_MATRIX * vec4(n + vec3(slope.x,0.,slope.y),0.)).xyz);
    ALBEDO = surface * (1.-damp*.48) * (.91+.12*wash(p*.3));
    ROUGHNESS = mix(.83-.12*patch-.14*brass,.065,damp);
    SPECULAR = .33+.53*damp;
    METALLIC = brass*.48;
}
