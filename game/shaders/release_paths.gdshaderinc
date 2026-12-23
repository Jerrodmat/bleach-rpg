// Path order matches AuraPath in SchoolLightProgress. The same three strips
// can travel in world space, the shoulder plane, or along the ground.
vec3 ribbon(float i, float v, float t) {
    float a=TAU*(i/3.+v);
    float s=mod(i,2.)*2.-1.;
    float h=sin(PI*v);
    float wave=sin(3.*a+t*3.);
    vec3 p=vec3(0.);
    if(path_id==0){ // Crown
        p.xz=polar(a+t*.61)*(.86+.3*h);
        p.y=1.76+h*(.66+.25*cos(6.*a));
    }else if(path_id==1){ // Eclipse
        p.xy=vec2(0.,1.35)+polar(a+t*.43)*(1.12+.09*i);
        p.z=.47+.2*wave;
    }else if(path_id==2){ // Bloom
        p.xz=polar(a+t*.7)*(.45+abs(sin(a*2.5))*.97);
        p.y=.46+.74*h+.19*wave;
    }else if(path_id==3){ // Mantle
        p=vec3((i-1.)*(.35+.85*v)+.17*wave,1.79-1.6*v,.38+.46*v+.13*cos(a+t));
    }else if(path_id==4){ // Coil
        p.xz=polar(a+v*4.+t*1.6)*(.85+.22*cos(3.*a+t));
        p.y=.18+v*1.94;
    }else if(path_id==5){ // Rings
        p.xz=polar(a-t)*(.97+.24*i);
        p.y=.12+i*.39+.11*sin(t*2.+i);
    }else if(path_id==6){ // Maw
        p.xz=polar(a+t*.4)*(.97+.42*h);
        p.y=.26+.48*i+.33*abs(sin(4.*a+t))*s;
    }else if(path_id==7){ // Roots
        p.xz=polar(a*.5+i+.27*t)*(.3+1.52*v);
        p.y=.06+pow(1.-v,3.)*1.22+.21*abs(wave);
    }else if(path_id==8){ // Cross
        p.xy=vec2(0.,1.35)+polar(i*PI/3.+.32*sin(t))*(v-.5)*3.2;
        p.z=.57+.23*sin(a+t);
    }else if(path_id==9){ // Orbit
        p=vec3(cos(a+t),1.12+sin(a+t)*.81,sin(a+t)*.93);
        p.xz=rotate(i*2.094+t*.42)*p.xz;
    }else if(path_id==10){ // Pillars
        p.xz=polar(i*2.094+t*.62)*(.96+.15*wave);
        p.y=.12+v*2.48;
    }else if(path_id==11){ // Tide
        p.xz=polar(a+t*.68)*(.68+.37*i);
        p.y=.14+.33*h+.22*sin(2.*a+t);
    }else if(path_id==12){ // Rift
        p=vec3((i-1.)*1.14+wave*.08+.37*(v-.5),.15+v*2.32,.62-.3*h);
    }else if(path_id==13){ // Wings
        p=vec3(cos(a+t*.5)*1.63,1.38+.72*sin(a*2.+t)+.12*i,.48+.35*h);
    }else if(path_id==14){ // Storm
        p.xz=polar(a-t*2.)*(.58+1.05*v);
        p.y=.17+v*2.03+.19*wave;
    }else if(path_id==15){ // Shell
        p=vec3(cos(a+t)*.94,1.23+1.16*sin(a+t),.11);
        p.xz=rotate(i*PI/3.+t*.27)*p.xz;
    }else if(path_id==16){ // Lattice
        vec2 d=polar(a+t*.24);
        p.xz=d/max(abs(d.x),abs(d.y))*.93;
        p.y=.95+(v-.5)*s*1.23+.18*i;
    }else if(path_id==17){ // Canopy
        p.xz=polar(a+t*.37)*1.5*h;
        p.y=2.56-.86*h+.09*wave;
    }else if(path_id==18){ // Wake
        p=vec3((i-1.)*(.47+.56*v)+.19*wave,.3+.46*h+.14*i,.21+1.84*v);
    }else if(path_id==19){ // Torrent
        p.xz=polar(a+t*2.1)*(.52+1.18*pow(1.-v,2.));
        p.y=.14+v*1.86+.22*h*wave;
    }else if(path_id==20){ // Furnace
        p.xz=polar(a+t*.55)*(.48+.69*h);
        p.y=.08+h*(1.15+.54*wave);
    }else if(path_id==21){ // Claws
        p=vec3(s*(.66+h*.82),.38+v*1.51+.11*i,.65-v*1.57);
    }else if(path_id==22){ // Halo
        p.xz=polar(a+t*.8)*(.54+i*.24);
        p.y=2.28+.18*sin(a+t+i);
    }else{ // Comet
        p=vec3((v-.5)*3.42,.22+1.74*v+.23*i,.46+.21*sin(a+t));
    }
    return p;
}

// Width along the ribbon is independent of its three-dimensional path.
float profile(float v,float i,float t){
    float x=v*TAU*6.-t*4.+i;
    float c=cos(x), b=fract(x/TAU);
    if(border_id==0)return .57+1.55*abs(fract(2.*b)-.5);
    if(border_id==1)return .18+1.9*v;
    if(border_id==2)return .78+.28*cos(x*.33);
    if(border_id==3)return .36+1.32*abs(sin(x));
    if(border_id==4)return .36+1.48*pow(abs(c),3.);
    if(border_id==5)return 2.26+.74*sin(3.*x);
    if(border_id==6)return .47+2.43*pow(max(0.,c),4.);
    if(border_id==7)return .18+2.76*b*b;
    if(border_id==8)return .4+1.48*abs(2.*b-1.);
    if(border_id==9)return .93+.47*sin(x-t);
    if(border_id==10)return 2.1*(1.-v);
    if(border_id==11)return .4+1.73*step(.64,b);
    if(border_id==12)return .4+1.94*sqrt(b);
    if(border_id==13)return 1.85;
    if(border_id==14)return .22+2.2*sqrt(max(0.,c));
    if(border_id==15)return .25+2.52*pow(.5+.5*c,2.);
    if(border_id==16)return .3+1.54*abs(2.*fract(b*2.)-1.);
    if(border_id==17)return 1.14*step(.26,b);
    if(border_id==18)return .48+step(.5,b)*1.12;
    return .78+.74*sin(x*1.5);
}

// Emission paths: position in actor space, with a lifetime between 0 and 1.
vec3 drift(float l,float k,float s,float i,float t,float a,float r){
    vec3 p=vec3(0.);
    float arc=sin(l*PI);
    float hand=mod(i,2.)*2.-1.;
    if(flight_id==0){ // Jolt
        p.xz=polar(a)*(.57+.71*k);
        p.y=l*2.5+.19*sin(39.*l);
        p.x+=.17*sin(25.*l+i);
    }else if(flight_id==1){ // Sweep
        p=vec3(hand*(l-.5)*3.82,.21+k*1.97+.42*arc,.53*cos(a));
    }else if(flight_id==2){ // Swarm
        p.xz=polar(a+l*4.)*r*.71;
        p.y=1.33+sin(l*TAU+i)*(.35+s);
    }else if(flight_id==3){ // Fall
        p.xz=polar(i*2.4+.33*sin(5.*l))*r;
        p.y=3.47-3.54*l;
    }else if(flight_id==4){ // Coil
        p.xz=polar(a+l*TAU*2.)*(.62+.5*k);
        p.y=2.1*l+.08;
    }else if(flight_id==5){ // Burst
        p.xz=polar(i*2.4)*(.33+2.24*l);
        p.y=1.23+l*(3.*k-1.4);
    }else if(flight_id==6){ // Sink
        p.xz=polar(a)*r*(1.-.73*l);
        p.y=2.32*(1.-l*l);
    }else if(flight_id==7){ // Swirl
        p.xz=polar(a+4.*l)*r;
        p.y=.34+arc*(.75+1.18*k);
    }else if(flight_id==8){ // Bounce
        p.xz=polar(i*2.4)*(.38+1.54*l);
        p.y=.09+abs(sin(l*TAU))*(1.52+k)*(1.-l);
    }else if(flight_id==9){ // Inhale
        p.xz=polar(a)*2.02*(1.-l);
        p.y=1.25+(k-.5)*2.74*(1.-l);
    }else if(flight_id==10){ // Loop
        p=vec3(cos(a)*r,1.21+.95*sin(a),.5*sin(2.*a));
    }else if(flight_id==11){ // Slam
        p.xz=polar(i*2.4)*(.65+smoothstep(.42,1.,l)*1.62);
        p.y=.07+max(0.,1.-l*2.)*2.24+.32*abs(sin(l*TAU));
    }else if(flight_id==12){ // Rise
        p.xz=polar(i*2.4)*r*.77;
        p.y=.08+2.79*l*l;
    }else if(flight_id==13){ // Stitch
        p=vec3(sin(l*TAU*2.+i)*1.15,.23+1.72*l,.69*cos(l*TAU*2.+i));
    }else if(flight_id==14){ // Scatter
        p.xz=polar(i*2.4)*(.22+l*2.28);
        p.y=1.1+1.28*k*arc-l*.94;
    }else if(flight_id==15){ // Rain
        p.xz=polar(i*2.4)*r;
        p.x+=1.2*(.5-l);
        p.y=3.47-3.54*l;
    }else if(flight_id==16){ // Bind
        p.xz=polar(a+3.*l)*(.67+1.24*pow(1.-l,3.));
        p.y=.45+1.45*k;
    }else if(flight_id==17){ // Updraft
        p=vec3(hand*(.33+l*1.68),.5+l*1.92+.4*sin(i+l*4.),.24+k*.43);
    }else if(flight_id==18){ // Dive
        p=vec3(hand*(.41+1.1*arc),2.18-l*l*2.,.71-1.52*l);
    }else if(flight_id==19){ // Echo
        float echo=fract(t*.68+floor(k*4.)*.25);
        p.xz=polar(i*2.4)*(.21+echo*1.78);
        p.y=.53+.94*s;
    }else if(flight_id==20){ // Invert
        p.xz=polar(a)*r*.85;
        p.y=1.26+hand*cos(l*PI);
    }else if(flight_id==21){ // Split
        p=vec3(hand*(.18+1.88*l),.29+k*1.93,.77*cos(a));
    }else{ // Sunward
        p.xz=polar(i*2.4)*r*(1.-l);
        p.y=.53+l*2.26;
    }
    return p;
}

// Analytic silhouettes on camera-facing quads. Values below one are solid.
float silhouette(vec2 p){
    float x=abs(p.x), y=abs(p.y);
    float r=length(p),a=atan(p.y,p.x+.0001);
    if(mote_id==0)return 4.*x+y; // needle
    if(mote_id==1)return max(r, .84/max(.02,length(p-vec2(.38,.17))));
    if(mote_id==2)return length(vec2(p.x*1.45+.27*sin(3.*p.y),p.y))+.29*max(0.,p.y);
    if(mote_id==3)return max(r,4.*r*abs(sin(3.*a)));
    if(mote_id==4)return min(max(x*2.2,y),abs(y-.53)*3.4+x);
    if(mote_id==5)return r*(1.53+.55*cos(5.*a));
    if(mote_id==6)return abs(length(vec2(1.57*x,y))-.77)*4.;
    if(mote_id==7)return max(x*1.38,y)+.13*sin(a*5.);
    if(mote_id==8)return max(y,1.6*x+.62*p.y+.42);
    if(mote_id==9)return x*1.45+pow(y,1.7);
    if(mote_id==10)return min(abs(x-.49)*5.+y,max(abs(r-.79)*5.,-p.y*4.));
    if(mote_id==11)return r;
    if(mote_id==12)return max(x*1.77,x+y*.95);
    if(mote_id==13)return r*(1.3+.35*p.y);
    if(mote_id==14)return max(x+y*.5,y+.28*x);
    if(mote_id==15)return 1.9*x+y+.15*sin(14.*y+x*2.);
    if(mote_id==16)return min(x+y*5.,y+5.*x);
    if(mote_id==17)return min(x*4.+y,abs(y-.39)*2.26+x*.79);
    if(mote_id==18)return max(y,abs(p.x+.31*sign(p.y)-p.y)*3.);
    if(mote_id==19)return max(x*2.46,y);
    if(mote_id==20)return abs(p.x-.46*sin(p.y*PI))*4.5+y*.65;
    if(mote_id==21)return abs(r-.72)*3.63;
    if(mote_id==22)return min(r*2.3,abs(r-.7)*5.+abs(cos(4.*a)));
    if(mote_id==23)return max(x,abs(p.y-.41*sin(p.x*PI))*3.);
    if(mote_id==24)return abs(x-.23)*7.+y;
    if(mote_id==25)return length(vec2(p.x*1.82+sin(p.y*4.)*.34,p.y))+.31*p.y;
    if(mote_id==26)return abs(x+y-.68)*3.5;
    if(mote_id==27)return max(min(length(p+vec2(0.,.23))*1.37,max(x*2.4,y*1.1)),.2/max(.01,length(vec2(x-.26,p.y+.18))));
    if(mote_id==28)return min(abs(p.x+.43)*5.+y,max(abs(r-.59)*5.,p.y*4.));
    if(mote_id==29)return r*(1.84-.84*cos(5.*a));
    if(mote_id==30)return min(abs(x-.61)*4.+y,abs(p.y-.63)*4.+x);
    if(mote_id==31)return r*(1.4+.27*sin(a*7.)+.21*sin(a*4.));
    if(mote_id==32)return min(length(p+vec2(0.,.31))*1.85,length(vec2(x-.46,p.y-.37))*3.);
    if(mote_id==33)return min(x*3.+y,abs(x-p.y)*4.+x);
    if(mote_id==34)return min(5.*x+y,abs(x+y-.58)*4.5);
    if(mote_id==35)return length(vec2(x,p.y-.58*sqrt(x)))*1.35;
    if(mote_id==36)return max(r, .21/max(.02,length(vec2(x-.34,p.y+.04))));
    if(mote_id==37)return max(abs(p.x+.18*sin(p.y*PI))*1.44,y);
    if(mote_id==38)return max(x,y);
    return min(abs(r-.79)*5.,max(x*4.,y*2.));
}
