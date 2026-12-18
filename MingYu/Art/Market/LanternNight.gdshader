shader_type spatial;
render_mode cull_disabled, ambient_light_disabled;

// Positive U maps to painted shop panels. Flat-colour props use zero,
// negative values select a finish in Shapes.Surface, one draw per batch.
uniform sampler2D shops : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D slate : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D lamplight : filter_linear, repeat_disable;
uniform bool jade;
uniform float wind;
varying vec3 world;
varying float sheen;
varying float key_weight;

void vertex() {
    world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    vec3 n = normalize(NORMAL);
    // Orthographic eye rays remain parallel at the edges of the viewport.
    if (n.z < 0.0) { n = -n; }
    NORMAL = n;
    vec3 base = COLOR.rgb;
    float light_pool = texture(lamplight, world.xz / 64.0 + 0.5).r;
    vec3 lantern = jade ? vec3(0.07, 0.65, 0.51) : vec3(0.82, 0.335, 0.075);
    light_pool *= 0.97 + 0.03 * sin(3.4 * wind + world.x * 0.7);
    float rim = pow(clamp(1.0 - n.z, 0.0, 1.0), 3.0);
    vec3 fill = vec3(0.61, 0.64, 0.77);
    vec3 glow = vec3(0.0);
    sheen = 0.065;
    key_weight = 0.57;
    int finish = int(round(-UV.x));
    if (UV.x > 0.0) {
        base *= texture(shops, UV).rgb;
        fill = vec3(0.88, 0.84, 0.85);
        glow = base * base * vec3(0.22, 0.19, 0.1);
        key_weight = 0.13;
        sheen = 0.0;
    } else if (finish == 1) {
        // Use eleven complete ashlar blocks, stopping at the last grout
        // joint in the atlas. Align UVs to the world so the floor never swims.
        vec2 st = world.xz / vec2(22.55, 15.68) + vec2(0.45, 0.0);
        vec2 p = vec2(fract(st.x) * 0.9705, st.y);
        vec3 stone = textureGrad(slate, p, dFdx(st), dFdy(st)).rgb;
        float grain = smoothstep(0.17, 0.42, stone.g);
        float haze = 0.975 + 0.025 * sin(world.z * 0.71 + world.x * 0.49);
        base *= (stone * vec3(0.69, 0.62, 0.52) + vec3(0.137, 0.152, 0.175)) * haze;
        float glimmer = smoothstep(0.20, 0.32, stone.g);
        glow = lantern * light_pool * (0.48 + grain * 0.74 + glimmer * 0.64);
        glow += vec3(0.014, 0.021, 0.029) * grain;
        fill = vec3(0.47, 0.51, 0.62);
        key_weight = 0.66;
        sheen = 0.0;
        rim = 0.0;
    } else if (finish == 2) {
        vec2 q = world.xz;
        float a = sin(12.0 * q.y + q.x + 0.8 * wind + sin(q.x * 1.9 + q.y * 3.4));
        float b = sin(16.0 * q.y - 0.6 * q.x - wind + sin(q.x * 3.24));
        float wave = smoothstep(1.2, 1.92, a + b);
        glow = vec3(0.08, 0.17, 0.23) * wave + light_pool * lantern * (0.27 + wave);
        base *= 0.87 + a * 0.074;
        sheen = 0.0;
    } else if (finish == 3) {
        float ripple = sin(world.x * 1.43) + 0.4 * sin(world.x * 2.52);
        base *= 0.94 + 0.042 * sin(world.z * 49.0 + ripple) + 0.035 * sin(world.z * 31.4 + ripple);
        glow = light_pool * lantern * 0.58;
    } else if (finish == 4) {
        sheen = 0.81;
        fill = vec3(0.72, 0.59, 0.51);
        glow = vec3(1.0, 0.72, 0.28) * 0.11 * max(0.0, n.y);
    } else if (finish == 5) {
        sheen = 0.18;
        glow = base * 0.102;
    } else if (finish == 6) {
        // Thin red paper over a bright warm heart. The cooler side of a
        // lantern stays visible even beside another light of the same kind.
        float center = pow(max(n.z, 0.0), 1.7);
        float ribs = 0.966 + 0.033 * sin(world.y * 62.0);
        glow = mix(base * vec3(0.93, 0.46, 0.25), vec3(1.37, 0.92, 0.41), center) * ribs;
        if (jade) { glow = mix(vec3(0.05, 0.58, 0.57), vec3(0.68, 1.14, 0.87), center) * ribs; }
        key_weight = 0.0;
        sheen = 0.0;
        fill = vec3(0.0);
    } else if (finish == 7) {
        fill = vec3(0.87, 0.82, 0.79);
        sheen = 0.34;
    } else if (finish == 8) {
        vec3 stone = texture(slate, world.xz / vec2(16.0, 10.0)).rgb;
        base *= 0.67 + 0.90 * stone.g;
        glow = light_pool * lantern * (0.21 + 1.14 * stone.g);
        sheen = 0.0;
        rim = 0.0;
    }
    if (UV.x <= 0.0 && (finish == 0 || finish == 4 || finish == 5 || finish == 7)) {
        glow += lantern * light_pool * (0.085 + 0.64 * base) * (0.69 + 0.31 * n.x);
    }
    // Cool upper contour against warm reflected light. The directional
    // term below stays separate so it can disappear in a moving shadow.
    glow += vec3(0.19, 0.235, 0.31) * rim * max(0.0, n.y + 0.15);
    ALBEDO = base;
    EMISSION = base * fill + glow;
}

void light() {
    float sun = max(dot(NORMAL, LIGHT), 0.0);
    float band = 0.42 * smoothstep(0.03, 0.26, sun) + 0.62 * sun;
    DIFFUSE_LIGHT += ALBEDO * vec3(1.0, 0.985, 0.98) * band * key_weight * ATTENUATION;
    vec3 half_dir = normalize(LIGHT + vec3(0.0, 0.0, 1.0));
    float glint = pow(max(0.0, dot(NORMAL, half_dir)), 28.0);
    SPECULAR_LIGHT += vec3(1.0, 0.84, 0.54) * glint * sheen * ATTENUATION;
}
