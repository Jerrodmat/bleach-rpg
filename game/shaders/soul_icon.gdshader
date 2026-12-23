shader_type canvas_item;
uniform vec4 tone : source_color;

void fragment(){
    vec2 p=UV-.5;
    float r=length(p);
    float pixel=length(dFdx(UV));
    float aa=.5*pixel;
    vec3 ink=vec3(.045,.052,.094);

    // The cached 192px portrait is shown at 52 or 68px. Integrate over the
    // destination pixel so fine lids and individual locks survive downsampling.
    vec2 step_uv=vec2(pixel/3.,0.);
    vec4 face=vec4(0.);
    for(int i=-1;i<=1;i++){
        for(int j=-1;j<=1;j++){
            vec4 tap=texture(TEXTURE,UV+float(i)*step_uv+float(j)*step_uv.yx);
            face+=vec4(tap.rgb*tap.a,tap.a);
        }
    }
    face/=9.;

    // A diagonal break in the aura lights the shaded side of the silhouette.
    float cut=p.y+.46*p.x;
    vec3 aura=mix(tone.rgb,vec3(.78,.87,1.),.24);
    vec3 back=mix(ink,aura,.24+.43*smoothstep(-.43,.38,cut));
    back+=aura*.21*smoothstep(.08-aa,.08+aa,cut);
    back+=aura*.23*(1.-smoothstep(.009,.009+pixel,abs(cut-.045)));
    vec3 image=face.rgb+back*(1.-face.a);

    // Ink keyline and a narrow, lit brass rim.
    vec3 brass=mix(vec3(.71,.48,.28),vec3(1.,.94,.76),clamp(.55-.6*p.x-.9*p.y,0.,1.));
    image=mix(image,ink,smoothstep(.447-aa,.447+aa,r));
    image=mix(image,brass,smoothstep(.472-aa,.472+aa,r));
    COLOR=vec4(image,1.-smoothstep(.494-aa,.494+aa,r));
}
