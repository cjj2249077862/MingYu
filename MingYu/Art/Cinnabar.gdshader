shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, fog_disabled;

uniform int shape; // 0 blade, 1 lance, 2 broken seal
uniform float span;
uniform float charge;
uniform float power;
uniform float density;
uniform bool parry;
uniform bool reverse_cut;
uniform float release_phase = -1.;
varying vec2 ground;

void vertex() {
    // Local X points along the attack. Padding leaves room for the soft halo.
    ground = VERTEX.xz * (shape == 1 ? vec2(.55, 1.55) : vec2(1.12));
    if (shape == 0 && release_phase >= 0.) {
        VERTEX.y += (reverse_cut ? -1. : 1.) * ground.y * (.18+.32*power) * (1.-release_phase);
    }
}

const vec3 RED = vec3(1., .185, .095);
const vec3 GOLD = vec3(1., .64, .20);
const vec3 INK = vec3(.135, .014, .070);

// Accumulate premultiplied colour so the wash never dims the sharp edge.
vec4 over(vec4 under, vec3 tint, float a) {
    return mix(under, vec4(tint, 1.), clamp(a, 0., 1.));
}
float line_at(float dist, float width, float aa) {
    return 1. - smoothstep(width - aa, width + aa, abs(dist));
}
float grain(vec2 p) {
    vec3 q = fract(p.xyx * vec3(.1031,.11369,.13787));
    q += dot(q, q.yzx + 19.19);
    return fract((q.x+q.y)*q.z);
}

#include "res://Art/StrikeInk.gdshaderinc"

vec4 crescent(vec2 p, vec3 tint, vec3 hot) {
    float r = length(p);
    float angle = atan(p.y, p.x + .000001);
    float u = .5 + (reverse_cut ? -.5 : .5) * angle / span;
    float arc = clamp(u, 0., 1.);
    float side = (span - abs(angle))*r;
    float aa = max(.002, fwidth(r)*.7);
    float inside = smoothstep(-aa, aa, side);
    float mask = inside * smoothstep(-aa, aa, 1.-r);
    float sweep = smoothstep(0., 1., charge);
    // Dense near the cutting edge, translucent but visible all the way to the hilt.
    float wash = (.105 + .074*power + .087*sweep + .22*r*r) * density;
    wash *= .62 + .38*smoothstep(0.,.115,side);
    vec3 body = mix(vec3(.42,.016,.10), vec3(.91,.047,.065), r*r);
    if (parry) {
        body = mix(body, GOLD, .25+.53*r*r*r*r);
        wash *= .7;
    }
    vec4 c = over(vec4(0.), body, wash*mask);
    float rays = line_at(side, .0028, aa)*smoothstep(.09,.78,r)*smoothstep(-aa,aa,1.-r);
    c = over(c, tint, rays*.46);
    float tip = smoothstep(0.,.12,arc)*smoothstep(0.,.24,1.-arc);
    float pressure = (.36+.64*tip)*(.42+.58*arc);
    float d = r-1.;
    float w = (.013+.021*power)*pressure*(.77+.42*sweep);
    float head = 1.-smoothstep(.0,.155,abs(u-(1.-sweep)));
    float flow = .32 + .68*smoothstep(-.035,.04,u+sweep-1.);
    float taper = smoothstep(-.028,.014,min(u,1.-u));
    float fiber = grain(floor(vec2(arc*112.,r*400.)));
    float rough = sin(arc*53.)*.0017 + sin(arc*136.)*.0009;
    float brush = line_at(d+rough,w*(.7+.6*fiber),aa);
    float glow = exp(-abs(d)*28.)*taper;
    c = over(c,tint,glow*(.33+.34*head+.15*power));
    c = over(c,tint,brush*taper*(.73+.27*flow));
    c = over(c,hot,line_at(d,w*.34,aa)*taper*(flow*.86+head*.64));
    // Offset dry bristles, interrupted by the brush lifting off the stone.
    for(int i=0; i<6; i++) {
        float k = float(i);
        float along = fract(arc*(1.+.22*k)+.23*k);
        float off = (.014+.012*k)*sin(along*PI) + rough;
        float strand = line_at(d + (i==1 || i==4 ? -off : off),.0023,aa);
        c = over(c, tint, strand*tip*(.5+.5*fiber)*smoothstep(.08,.45,along));
    }
    vec2 fleck = vec2(arc * 120., (r + .06*arc) * 180.);
    float chip = grain(floor(fleck));
    c = over(c,hot,step(.907,chip)*taper*exp(-abs(d)*33.)*flow);
    // A faint band travels outwards as the physical boundary remains fixed.
    float wave = line_at(r-(.15+.85*sweep),.0025,aa);
    c = over(c, tint, mask*wave*tip*.48);
    if(power > 1.1) c = over(c, hot, mask*line_at(r-.91,.004,aa)*tip*.86);
    return c;
}

vec4 lance(vec2 p, vec3 tint, vec3 hot) {
    float x = p.x+.5;
    float y = abs(p.y);
    float aa = max(.01, fwidth(y)*.7);
    float along = smoothstep(-.005,.005,min(x,1.-x));
    float inside = along*(1.-smoothstep(1.-aa,1.+aa,y));
    float pulse = exp(-abs(x-charge)*16.);
    vec4 c = over(vec4(0.),mix(INK,tint,.68),inside*density*(.19+.14*charge+.11*power));
    c = over(c,tint,along*exp(-abs(y-1.)*6.)*.59);
    c = over(c,tint,line_at(y-1.,.036,aa)*along);
    c = over(c,hot,line_at(y-1.,.018,aa)*along*(.35+pulse));
    c = over(c,tint,line_at(x-1.,.003,.004)*inside*.82);
    float streak = smoothstep(-.31,0.,x-charge)*(1.-smoothstep(0.,.025,x-charge));
    c = over(c,tint,inside*exp(-y*5.)*streak);
    c = over(c,hot,inside*streak*line_at(y,.026,aa));
    return c;
}

float segment(vec2 p, vec2 a, vec2 b) {
    vec2 ab=b-a;
    return length(p-a-ab*clamp(dot(p-a,ab)/dot(ab,ab),0.,1.));
}

vec4 seal(vec2 p) {
    float r=length(p);
    float aa=max(.002, fwidth(r)*.68);
    float a=atan(p.y,p.x+.000001);
    float cell=floor(a*4./PI+.5);
    float t=a-cell*PI*.25;
    vec2 q=vec2(sin(t)*r,cos(t)*r);
    float active_area=1.-smoothstep(1.-aa,1.+aa,r);
    vec4 c=over(vec4(0.),mix(INK,vec3(.54,.018,.115),r*r),active_area*(.48+.16*charge)*density);
    float grainy=grain(floor(vec2(a*110.,r*370.)));
    float tear=abs(abs(t)-.3927)-max(0.,.035+.69*(r-1.));
    float edge=smoothstep(-.003,.009,tear);
    float rim=abs(1.-r+.003*sin(17.*a)+.002*sin(53.*a));
    c=over(c,INK,line_at(rim,.037+.015*grainy,aa)*.93);
    c=over(c,RED,exp(-rim*27.)*(.29+.41*charge));
    c=over(c,RED,line_at(rim,.007+.016*grainy,aa)*edge);
    c=over(c,vec3(1.,.55,.26),line_at(rim,.004,aa)*edge*charge);
    c=over(c,RED,line_at(rim-.039,.002,aa)*grainy*edge);
    // Inward hooks like the squared scrolls on a bronze seal.
    float hook=segment(q,vec2(-.106,.993),vec2(-.03,.877));
    hook=min(hook,segment(q,vec2(-.03,.877),vec2(.071,.877)));
    hook=min(hook,segment(q,vec2(.071,.877),vec2(.071,.945)));
    hook=min(hook,segment(q,vec2(.071,.945),vec2(-.01,.945)));
    hook=min(hook,segment(q,vec2(-.01,.945),vec2(-.01,.912)));
    hook=min(hook,segment(q,vec2(.023,.877),vec2(.082,.80)));
    c=over(c,RED,line_at(hook,.011,aa)*(.49+.41*charge));
    // Independent branching faults grow from the centre. Never rotate with aim.
    float k=sin(cell*7.23+1.);
    float axis=q.x-.15*q.y*k;
    float pos=q.y*(6.+2.*k);
    float zig=mix(grain(vec2(cell,floor(pos))),grain(vec2(cell,floor(pos)+1.)),fract(pos));
    float fault=axis+.11*(zig-.5)+.029*abs(fract(q.y*13.+k)-.5);
    float branch=q.y-.49-.16*k;
    float split=abs(fault+.73*branch)+max(0.,abs(branch-.105)-.105);
    float crack=min(abs(fault),split);
    if (release_phase >= 0.) return burst_ink(r,a,rim,crack,hook,edge,aa);
    float lit=smoothstep(-.04,.12,.14+charge*(.88+.10*k)-r)*active_area*smoothstep(.0,.09,r);
    c=over(c,INK,line_at(crack,.019*(1.-r),aa)*lit);
    c=over(c,RED,(line_at(crack,.007*(1.-r),aa)+.42*exp(-crack*55.))*lit);
    return c;
}

void fragment() {
    vec3 tint=parry ? GOLD : RED;
    vec3 hot=parry ? vec3(1.,.99,.80) : vec3(1.,.55,.27);
    vec4 c;
    if(release_phase>=0. && shape==0) c=cut_ink(ground,release_phase);
    else if(release_phase>=0. && shape==1) c=thrust_ink(ground,release_phase);
    else if(shape==0) c=crescent(ground,tint,hot);
    else if(shape==1) c=lance(ground,tint,hot);
    else c=seal(ground);
    ALBEDO=c.rgb/max(c.a,.0001);
    ALPHA=c.a*(1.-smoothstep(.28,1.,release_phase));
}
