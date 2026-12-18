shader_type spatial;
render_mode cull_disabled, ambient_light_disabled;

// U from 0..1 maps shop panels, 2..3 maps floor inlays. Plain props use zero,
// negative values select a finish in Shapes.Surface, one draw per batch.
uniform sampler2D shops : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D inlays : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D slate : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D lamplight : filter_linear, repeat_disable;
uniform bool jade;
uniform float wind;
uniform vec4 ember;
varying vec3 world;
varying float sheen;
varying float key_weight;

void vertex() {
    world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    if (UV.x <= 0.0 && UV.y > 0.5) {
        float swing = sin(wind*2.2 + world.x*0.48 + world.z*0.51);
        VERTEX.x += max(0.0, UV.y-world.y)*swing*0.068;
    } else if (UV.x > 2.5 && UV.y > 0.5 && world.y > 0.09) {
        VERTEX.z += sin(wind*2.33 + world.y*2.61 + world.x) * 0.092 * (UV.y - 0.49);
    }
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
    if (UV.x > 1.0) {
        vec2 p = UV - vec2(2.0,0.0);
        vec3 paint = texture(inlays,p).rgb;
        base *= paint * vec3(0.87,0.86,0.9) + vec3(0.035,0.038,0.056);
        fill = vec3(0.54,0.59,0.73);
        key_weight = 0.56;
        glow = light_pool * lantern * (0.12 + paint.r * 0.69);
        rim = 0.0;
        sheen = 0.0;
    } else if (UV.x > 0.0) {
        base *= texture(shops, UV).rgb;
        if (jade) {
            base = mix(base, dot(base,vec3(0.35,0.48,0.17)) * vec3(0.39,1.31,1.38), 0.88);
        }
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
        float eddy = texture(slate, q * vec2(0.043,0.137) + vec2(0.008,-0.013) * wind).g;
        float a = sin(21.0 * q.y + q.x + 1.13 * wind + 5.4 * eddy + sin(q.x * 2.69 + q.y * 1.71));
        float b = sin(14.0 * q.y - 0.57 * q.x - wind + sin(q.x * 3.24 - 2.6 * eddy));
        float wave = smoothstep(1.36, 1.94, a + b);
        float ref = texture(lamplight, (world.xz + vec2(0.52*a + 1.4*eddy, b*0.34)) / 64.0 + 0.5).r;
        glow = vec3(0.057,0.098,0.112) * wave + ref * lantern * (0.24 + wave + 0.22*a);
        base *= 0.58 + eddy * 0.82 + a * 0.043;
        sheen = 0.0;
        rim = 0.0;
    } else if (finish == 3) {
        vec2 st = world.xz / vec2(13.8,8.82) + vec2(0.16,0.5);
        vec2 p = vec2(0.005,0.503) + fract(st) * vec2(0.488,0.493);
        vec3 oak = textureGrad(inlays,p,dFdx(st)*0.49,dFdy(st)*0.49).rgb;
        base *= 0.27 + oak * vec3(1.43,1.79,2.22);
        sheen = 0.018;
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
    } else if (finish == 9) {
        vec3 stone = texture(slate, (world.xz + world.y * vec2(0.41, 0.89)) / vec2(13.0,9.0)).rgb;
        base *= 0.63 + 1.08 * stone.g;
        sheen = 0.01;
        glow = light_pool * lantern * (0.25 + 0.18*base);
    } else if (finish == 10) {
        glow = base * (1.2 + 0.13*sin(11.8*wind + world.x*4.91 + world.y*4.4));
        key_weight = 0.0;
        fill = vec3(0.0);
        sheen = 0.0;
    }
    if (UV.x <= 0.0 && (finish == 0 || finish == 4 || finish == 5 || finish == 7)) {
        glow += lantern * light_pool * (0.085 + 0.64 * base) * (0.69 + 0.31 * n.x);
    }
    // Cool upper contour against warm reflected light. The directional
    // term below stays separate so it can disappear in a moving shadow.
    glow += vec3(0.19, 0.235, 0.31) * rim * max(0.0, n.y + 0.15);
    if (ember.w > 0.0) {
        vec3 toward = ember.xyz - world;
        float reflectance = max(0.0, 1.0-dot(toward,toward)*0.139);
        glow += vec3(1.0,0.41,0.087)*reflectance*reflectance*ember.w;
    }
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
