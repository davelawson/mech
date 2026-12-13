shader_type spatial;
render_mode cull_disabled;

uniform sampler2D noise_map : repeat_enable, filter_linear;
varying vec3 ground;

float noise(vec2 p) {
    return textureLod(noise_map, (p + 0.5) / 256.0, 0.0).r;
}

void vertex() {
    vec2 p = VERTEX.xz;
    // Extend the valley downrange, leaving the surrounding peaks intact.
    float hills = smoothstep(39.0, 149.0, length(p - vec2(0.0, clamp(p.y, -93.0, 0.0))));
    VERTEX.y = hills * (33.0 * noise(p / 33.0) + 16.0 * noise(p / 11.0) + 6.0 * noise(p / 3.0) - 14.0);
    VERTEX.y += 0.16 * (noise(p * 2.0) - 0.5);
    ground = VERTEX;
}

void fragment() {
    vec2 p = ground.xz;
    float grit = noise(p * 11.0) * 0.25 + noise(p * 2.0) * 0.28 + noise(p * 0.67) * 0.26 + noise(p * 0.18) * 0.21;
    float fault = abs(noise(p / 9.0 + grit * 0.45) - 0.49);
    float heat = exp(-fault * 90.0) * smoothstep(0.58, 0.84, noise(p * 0.23));
    float haze = smoothstep(36.0, 177.0, length(VERTEX));
    NORMAL = normalize(cross(dFdx(VERTEX), dFdy(VERTEX)));
    ALBEDO = vec3(0.29, 0.24, 0.21) * (0.2 + grit * 1.5) * (1.0 - haze) * (1.0 - 0.56 * smoothstep(35.0, 99.0, length(VERTEX)));
    // Scattered light from the burning valley rim behind the Atlas.
    float firelight = smoothstep(84.0, 116.0, -p.y) * (1.0 - smoothstep(115.0, 152.0, -p.y));
    firelight += smoothstep(24.0, 50.0, -p.x) * smoothstep(29.0, 66.0, -p.y);
    ROUGHNESS = 0.94;
    vec3 reflected = vec3(0.43, 0.125, 0.025) * firelight * grit * grit;
    EMISSION = mix(vec3(1.0, 0.31, 0.05) * heat + reflected, vec3(0.59, 0.36, 0.31), haze);
}
