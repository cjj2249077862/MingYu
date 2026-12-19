shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, fog_disabled;

void fragment() {
    float age = 1.-UV.x;
    float d = UV.y-.924+.065*age*age;
    float aa = max(.003, fwidth(d)*.6);
    float gold = exp(-abs(d)*15.)+.48*exp(-abs(d+.19)*60.);
    float thread = 1.-smoothstep(.006,.013+aa,abs(d));
    float flow = smoothstep(0.,.48,UV.x)*(.32+.68*UV.x);
    float body = smoothstep(.08,.91,UV.y)*(1.-smoothstep(.91,1.,UV.y));
    vec3 hue = mix(vec3(1.,.14,.035),vec3(1.,.65,.17),gold);
    ALBEDO = mix(hue,vec3(1.,1.,.82),thread);
    ALPHA = min(1., .62*body+.52*gold+thread)*flow*COLOR.a;
}
