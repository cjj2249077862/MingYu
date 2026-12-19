// Coordinates are inherited from the warning. Phase starts at the damage
// tick, even if a parry immediately freezes the world on that tick.
const vec3 FLAME = vec3(1.,.365,.052);
const vec3 IVORY = vec3(1.,.987,.81);
const vec3 BLOOD = vec3(.68,.015,.038);

vec4 cut_ink(vec2 p, float t) {
    float r = length(p);
    float a = atan(p.y,p.x+.000001);
    float u = .5 + (reverse_cut ? .5 : -.5) * a / span;
    float aa = max(.0014, fwidth(r)*.65);
    float arch = sin(PI*clamp(u,0.,1.));
    float gate = smoothstep(0.,.028,min(u,1.-u));
    float fade = 1.-smoothstep(.08,1.,t);
    // The leading edge passes the contact point, the tail unravels first.
    float head = .5 + .5*smoothstep(0.,.53,t);
    float flare = exp(-abs(u-head)*8.);
    float flow = smoothstep(-.015,.22,head+.22-u);
    float tail = smoothstep(.0,.33,u+.30-t*.96);
    float strength = gate * (.26+.74*flow) * (.18+.82*tail) * fade;
    float bristle = grain(floor(vec2(u*78.,r*340.)));
    float rake = sin(u*44.+1.)*.0026+sin(137.*u)*.001;
    float edge = 1.-.065*(1.-u)*(1.-u)-.016*arch+.019*t;
    float d = edge-r;
    float pressure = (.26+.74*arch)*(.60+.4*u+.4*flare);
    float width = (.185+.073*power)*pressure*(.76+.24*fade);
    float body = smoothstep(-aa,.032,d+.022*pressure);
    body *= 1.-smoothstep(.12,1.,d/width);
    // A warm, translucent wash drawn into a sharp, white-gold cutting edge.
    vec4 c = over(vec4(0.), BLOOD, strength*body*(.76+.17*bristle)*density);
    c = over(c, RED, exp(-abs(d)*16.)*strength*(.75+.33*flare));
    c = over(c, FLAME, exp(-abs(d)*35.)*strength);
    float w = (.025+.009*power)*pressure;
    c = over(c, GOLD, line_at(d+rake, w*(.68+.62*bristle),aa)*strength);
    c = over(c, IVORY, line_at(d+rake*.42, w*.54,aa)*strength*(.72+.38*flow+.65*flare));

    // Thin split tips peel off the outside. Inside the blade, interrupted
    // strokes pull inward and leave small gaps of dark lacquer.
    for (int i=0; i<8; i++) {
        float k = float(i);
        float seed = fract(.618*k+.127);
        float x = (u-.25*seed+.17-.21*t*seed)*(.91+.51*seed);
        float lift = sin(PI*clamp(x,0.,1.));
        float off = (i<2 ? -.032-.037*k : .022*k) * lift;
        float streak = line_at(d-off+rake*(1.+seed), (.003+.007*seed)*lift,aa);
        float drag = smoothstep(.08,.53,lift)*(.49+.51*bristle);
        vec3 hue = i==4 || i==6 ? BLOOD : (i==0 || i==3 ? IVORY : FLAME);
        c = over(c, hue, strength*streak*drag);
    }
    if (power>1.1) {
        // Verdict bites twice as deep as the preceding backhand.
        float split = d-.115*arch;
        c = over(c, RED, exp(-abs(split)*32.)*strength*.9);
        c = over(c, GOLD, line_at(split,.013*arch,aa)*strength);
        c = over(c, IVORY, line_at(split,.005*arch,aa)*strength);
    }
    return c;
}

vec4 thrust_ink(vec2 p, float t) {
    float x = p.x+.5;
    float y = abs(p.y);
    float aa = max(.006, fwidth(p.y)*.68);
    float trace = grain(floor(vec2(x*66.,y*134.)));
    float taper = smoothstep(.01,.52,x)*smoothstep(.0,.21,1.-x);
    float tail = smoothstep(.02,.63,x+.32-.83*t);
    float fade = tail*smoothstep(.0,.18,x)*smoothstep(.0,.024,1.-x)*(1.-smoothstep(.11,1.,t));
    float width = (.36+.24*power)*taper;
    float shaft = line_at(y,.028+.09*width,aa);
    vec4 c = over(vec4(0.), BLOOD, fade*line_at(y,width*(.64+.36*trace),aa)*.72);
    c = over(c, RED, fade*exp(-y*2.9)*taper);
    c = over(c, FLAME, fade*exp(-y*5.)*1.12);
    c = over(c, GOLD, fade*line_at(y,.04+.29*width,aa));
    c = over(c, IVORY, fade*shaft);
    for (int i=0; i<6; i++) {
        float seed = fract(float(i)*.618+.23);
        float offset = (.17+.79*seed)*smoothstep(.0,.27+.27*seed,1.-x);
        float streak = line_at(p.y+(i%2==0 ? -offset : offset),.011+.016*seed,aa);
        float length_mask = smoothstep(.12,.39,x-.33*seed-.34*t);
        c = over(c,i==3 ? IVORY : GOLD,fade*streak*length_mask*(.48+.52*trace));
    }
    float front = smoothstep(.09,.4,x)*smoothstep(.0,.27,1.-x);
    float rail = line_at(y-(.98-.28*x*x),.028,aa);
    c = over(c, RED, fade*front*rail*.87);
    return c;
}

vec4 burst_ink(float r, float a, float rim, float crack, float hook, float edge, float aa) {
    float t = release_phase;
    float fade = 1.-smoothstep(.04,1.,t);
    float flash = 1.-smoothstep(.0,.45,t);
    float front = .23+.79*(1.-pow(1.-t,3.));
    float grainy = grain(floor(vec2(a*74.,r*209.)));
    float brush = a*29.+sin(23.*r+7.*a)*.32+sin(27.*a)*.34;
    float tear = mix(grain(vec2(floor(brush),0.)),grain(vec2(floor(brush)+1.,0.)),
                     smoothstep(.08,.92,fract(brush)));
    float chip = smoothstep(.04,.51,tear+.33-t+(grainy-.5)*.24);
    float mask = (1.-smoothstep(.94,1.,r))*fade;
    float shock = abs(r-front+.01*sin(27.*a)+.017*(grainy-.5));
    float heat = exp(-shock*14.);
    vec4 c = over(vec4(0.), BLOOD, (.21+.28*flash)*mask*density);
    c = over(c, FLAME, exp(-r*3.1)*flash*1.8);
    c = over(c, INK, line_at(crack,.043*(1.-.75*r),aa)*mask);
    c = over(c, RED, (exp(-crack*27.)+heat)*mask*(.6+.4*grainy));
    c = over(c, GOLD, line_at(crack,.013*(1.-.65*r),aa)*mask*(.57+.64*heat));
    c = over(c, IVORY, line_at(crack,.006,aa)*mask*(flash+heat));
    // The original fault lines and hooks flare in place as the seal breaks.
    c = over(c, RED, exp(-rim*27.)*fade*chip);
    c = over(c, GOLD, (line_at(hook,.014,aa)+line_at(rim,.021,aa)*edge)*fade*chip);
    c = over(c, IVORY, line_at(rim,.007,aa)*edge*flash);
    c = over(c, FLAME, heat*fade*chip);
    c = over(c, IVORY, line_at(shock,.008+.024*grainy,aa)*fade*chip);
    return c;
}
