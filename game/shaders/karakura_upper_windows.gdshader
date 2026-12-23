shader_type spatial;
render_mode specular_disabled;
uniform float dark;
uniform bool karakura_painted_town=false;
varying flat float room;
varying flat float style;
void vertex(){
    style=floor(UV2.x);
    room=fract(UV2.x*9.317+UV2.y*7.573);
}
void fragment(){
    float y=UV.y,x=UV.x;
    float fine=1.-smoothstep(.055,.25,length(fwidth(UV)));
    // Individual warm rooms, layered blinds and outdoor reflected sky.
    // No transparency, screen texture, sampler, or additional light.
    float curtain=mix(1.,step(.23,x)*step(x,.81),step(.62,room));
    float slat=1.-.18*fine*step(.71,fract(y*13.+room));
    float reflected=smoothstep(.18,.93,y)*(.60+.40*smoothstep(-.2,.6,-VIEW.y));
    float diagonal=1.-smoothstep(.02,.095,abs(x+y*.57-.73-room*.20));
    vec3 glass=karakura_painted_town?mix(COLOR.rgb,vec3(.18,.31,.37),.30):mix(COLOR.rgb,vec3(.15,.33,.44),.38);
    vec3 indoor=mix(vec3(.27,.20,.16),vec3(.20,.28,.28),step(.5,room));
    vec3 day=mix(indoor,glass,reflected*.82+.13)*(.76+.24*curtain);
    vec3 pale=mix(day,karakura_painted_town?vec3(.49,.51,.53):vec3(.44,.56,.59),diagonal*(karakura_painted_town?.13:.14)*fine);
    float occupancy=style==2. ? .82 : style==5. ? .61 : .72;
    float warm=smoothstep(room*.94+.07,room*.94+.23,dark)*step(room,occupancy);
    vec3 lamp=mix(vec3(1.,.45,.21),vec3(.98,.82,.53),room);
    float warmShade=slat*(.63+.37*curtain);
    ALBEDO=pale*(1.-.43*dark);
    EMISSION=mix(vec3(.022,.047,.071)*(1.-dark),lamp*warmShade*(.61+.55*room),warm);
    ROUGHNESS=.88;
}
