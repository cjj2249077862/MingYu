shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled;

// UV runs down a spline through the actual swung positions. Keeping the
// hot filament and its soft penumbra in one pass also fixes sorting at turns.
void fragment() {
    float t = clamp(UV.x, 0.0, 1.0);
    float x = UV.y;
    float feather = max(fwidth(x) * 0.72, 0.006);
    float core = 1.0 - smoothstep(0.012, 0.031 + feather, abs(x - 0.583));
    float line = 1.0 - smoothstep(0.0, 0.012 + feather, abs(x - 0.76));
    float halo = exp(-11.8 * abs(x - 0.586));
    float broad = max(0.0, 1.0 - abs(x * 2.0 - 1.0));
    vec3 glow = vec3(0.61,0.17,0.033) * broad * broad;
    glow += vec3(0.47,0.25,0.082) * halo;
    glow += vec3(0.71,0.62,0.29) * core + vec3(0.45,0.23,0.049) * line;
    ALBEDO = glow;
    ALPHA = COLOR.a * smoothstep(0.0,0.21,t) * (0.27 + 0.73 * sqrt(t));
}
