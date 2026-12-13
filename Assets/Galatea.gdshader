shader_type canvas_item;
render_mode unshaded;

uniform vec2 frame;
uniform bool surface = false;
uniform mat3 view;
uniform float shot; // Seconds from the reverse cut
uniform sampler2D noise_map : repeat_enable, filter_linear;

float noise(vec2 p) {
    return texture(noise_map, (p + 0.5) / 256.0).r;
}

float clouds(vec2 p) {
    float v = 0.0;
    float amplitude = 0.48;
    for (int i = 0; i < 8; i++) {
        v += amplitude * noise(p);
        p = mat2(vec2(1.64, 1.23), vec2(-1.23, 1.64)) * p;
        amplitude *= 0.52;
    }
    return v;
}

vec3 stars(vec2 p, float scale) {
    vec2 cell = floor(p * scale);
    vec2 seed = vec2(noise(cell), noise(cell + 56.0));
    vec2 d = fract(p * scale) - 0.15 - 0.7 * seed;
    float brightness = pow(noise(cell + 137.0), 10.0);
    float spot = exp(-length(d) * 18.0) + 0.055 * exp(-length(d) * 4.0);
    return mix(vec3(0.62, 0.81, 1.0), vec3(1.0, 0.87, 0.72), seed.x) * brightness * spot * 2.0;
}

vec3 ash_sky(vec3 dir) {
    float altitude = max(dir.y, 0.0);
    vec2 wind = dir.xz / (altitude + 0.12);
    float ash = clouds(wind * 1.7 + clouds(wind * 2.7));
    float sun = length(dir - normalize(vec3(0.45, 0.21, 1.0)));
    vec3 light = vec3(1.0, 0.51, 0.21);
    vec3 sky = mix(vec3(1.0, 0.62, 0.38), vec3(0.14, 0.21, 0.33), smoothstep(0.0, 0.58, altitude));
    sky = mix(sky, vec3(0.19, 0.14, 0.18), smoothstep(0.34, 0.74, ash) * 0.89);
    sky += light * (exp(-sun * 3.4) + exp(-sun * 13.0)) * (1.8 - ash * 2.0);
    sky += vec3(1.0, 0.9, 0.68) * (1.0 - smoothstep(0.048, 0.052, sun));
    return mix(vec3(0.64, 0.39, 0.32), sky, smoothstep(0.0, 0.11, dir.y));
}

vec3 orbit(vec2 p) {
    bool dawn = shot >= 0.0;
    // Keep the sun on the limb as the camera rolls and the ship passes the terminator.
    float roll = dawn ? 0.13 - shot * 0.012 : -0.24 - shot * 0.02;
    vec2 q = mat2(vec2(cos(roll), sin(roll)), vec2(-sin(roll), cos(roll))) * p;
    float radius = dawn ? 2.35 : 1.85;
    float horizon = dawn ? 0.116 + 0.012 * shot : 0.056 + 0.018 * shot;
    vec2 planet = q - vec2(0.0, horizon + radius);
    float depth = radius - length(planet);
    float sun_x = dawn ? -0.59 + 0.013 * shot : 1.15 + 0.038 * shot;
    float rise = dawn ? -0.01 + shot * 0.009 : -0.045;
    vec2 sun = vec2(sun_x, horizon + radius - sqrt(radius * radius - sun_x * sun_x) - rise);
    vec2 ray = q - sun;
    float r = length(ray);
    float light = exp(-1.75 * abs(ray.x));
    vec3 amber = vec3(1.0, 0.46, 0.16);
    vec3 rim = mix(vec3(0.18, 0.41, 0.73), vec3(1.0, 0.69, 0.39), light);
    vec3 col;
    if (depth < 0.0) {
        vec2 sky = q + vec2(shot * 0.012, -horizon);
        float dust = clouds(sky * vec2(2.6, 5.7));
        col = vec3(0.012, 0.023, 0.047) + vec3(0.09, 0.14, 0.22) * pow(dust, 3.0);
        col += stars(sky, 39.0) + stars(sky + 19.0, 104.0) * 0.48;
        col += rim * (0.6 * exp(depth * 80.0) + 0.2 * exp(depth * 14.0));
        col += vec3(1.0, 0.85, 0.62) * (1.0 - smoothstep(0.028, 0.031, r));
    } else {
        // The near hemisphere foreshortens to the horizon. Wind shears the cloud deck above the lava fields.
        float z = sqrt(max(0.0, radius * radius - dot(planet, planet)));
        vec2 crust = vec2(q.x + shot * 0.037, z) * 5.0;
        float terrain = clouds(crust);
        float faults = abs(terrain - 0.51);
        float lava = exp(-faults * 126.0) * smoothstep(0.46, 0.72, clouds(crust * 2.6 + 22.0));
        vec2 wind = crust * vec2(0.49, 1.2) + vec2(shot * 0.035, 0.0);
        wind += vec2(clouds(wind * 0.6), terrain) * 1.9;
        float vapour = clouds(wind * 2.1);
        float cover = smoothstep(0.38, 0.76, vapour);
        vec3 rock = vec3(0.021, 0.033, 0.056) + vec3(0.11, 0.12, 0.14) * terrain;
        rock += lava * vec3(1.65, 0.42, 0.08);
        vec3 ash = mix(vec3(0.165, 0.245, 0.36), vec3(1.0, 0.66, 0.4), light * exp(-depth * 3.2));
        col = mix(rock, ash * (0.5 + vapour), cover);
        col += rim * (0.54 * exp(-depth * 28.0) + 0.17 * exp(-depth * 5.0));
        col += amber * exp(-abs(ray.x) * 8.0 - depth * 4.0) * (cover + 0.12);
    }
    col += rim * exp(-abs(depth) * 390.0) * 0.85;
    col += amber * (0.35 * exp(-r * 3.4) + 0.8 * exp(-r * 14.0));
    col += vec3(1.0, 0.87, 0.66) * 1.4 * exp(-r * 25.0);
    col += amber * 0.45 * exp(-abs(ray.y) * 250.0 - abs(ray.x) * 3.0);
    col *= 1.0 - 0.3 * dot(p, p);
    return col;
}

void fragment() {
    vec2 p = (UV - 0.5) * frame;
    vec3 dir = view * normalize(vec3(p.x * 0.7, -p.y * 0.7, -1.0));
    COLOR = vec4(surface ? ash_sky(dir) : orbit(p), 1.0);
}
