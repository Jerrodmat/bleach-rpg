shader_type spatial;
render_mode unshaded;

uniform float range_ring_meters = 4.0;
varying vec2 p;

void vertex(){
    p=VERTEX.xz;
}

float hash21(vec2 v){
    vec3 q=fract(v.xyx*vec3(.1031,.103,.0973));
    q+=dot(q,q.yzx+33.33);
    return fract((q.x+q.y)*q.z);
}
float soft_noise(vec2 x){
    vec2 i=floor(x),f=fract(x);
    f=f*f*(3.-2.*f);
    return mix(mix(hash21(i),hash21(i+vec2(1.,0.)),f.x),
        mix(hash21(i+vec2(0.,1.)),hash21(i+vec2(1.)),f.x),f.y);
}
void fragment(){
    float r=length(p);
    // Irregular low and mid wavelengths. No repeated hard, full-width
    // sine stripes and no framebuffer/depth/texture sample.
    float broad=soft_noise(p*.16+vec2(TIME*.035,-TIME*.027));
    float patch=soft_noise(p*vec2(.27,.57)+vec2(-.045,.10)*TIME);
    float swell=sin(p.y*2.3+p.x*.47+4.2*broad+TIME*.60);
    float cross_wave=sin(p.x*2.48-p.y*.71+2.8*patch-TIME*.48);
    float ridge=smoothstep(.68,.97,swell)*smoothstep(.34,.77,patch);
    float seam=smoothstep(.80,.99,cross_wave)*smoothstep(.60,.94,patch);
    float distant=1.-smoothstep(24.,78.,r);
    vec3 lake=mix(vec3(.012,.031,.067),vec3(.031,.077,.119),
        clamp(.28+.53*broad+.055*swell+.040*cross_wave,0.,1.));
    lake+=vec3(.050,.105,.147)*ridge*(.38+.62*distant);
    lake+=vec3(.038,.074,.099)*seam*.23*distant;

    // Painted, broken reflection impressions, not screen-space reflections.
    // Cardinal gold lamps and vermilion posts exist at the corresponding
    // outer geometry positions. The central fight remains cool and calm.
    vec2 a=abs(p);
    vec2 gate=vec2(min(a.x,a.y),max(a.x,a.y));
    float outer=smoothstep(19.,30.,gate.y)*(1.-smoothstep(33.,46.,gate.y));
    float lamp=exp(-2.8*abs(mod(gate.x+2.4+.18*swell,4.8)-2.4))
        *smoothstep(2.,4.2,gate.x)*(1.-smoothstep(28.,31.,gate.x));
    float posts=exp(-.94*abs(gate.x-6.9+.36*cross_wave));
    lake+=outer*ridge*(lamp*vec3(.12,.082,.034)+posts*vec3(.066,.016,.019));
    // Moon direction is the unchanged existing sky's north azimuth.
    float silver=exp(-abs(p.x+.38*cross_wave)/(.85+.085*max(0.,-p.y)))
        *smoothstep(5.,26.,-p.y)*(1.-smoothstep(51.,91.,-p.y));
    lake+=silver*ridge*vec3(.085,.135,.174);

    // Exact original 4m concentric range-marker positions and width near
    // the duel; derivative filtering controls distant crawl. No new rings
    // that could be mistaken for attack telegraphs inside the play circle.
    float half_step=.5*range_ring_meters;
    float distance_to_ring=abs(mod(r+half_step,range_ring_meters)-half_step);
    float aa=clamp(.50*fwidth(r),.003,.10);
    float ring=1.-smoothstep(max(.003,.025-aa),.060+aa,distance_to_ring);
    ring*=1.-smoothstep(31.,45.,r);
    lake+=vec3(.27,.42,.54)*ring*.61;
    ALBEDO=lake;
}
