using Godot;

namespace Mech;

/// <summary>Camera-facing smoke, sparks and incoming streaks in the same 3D space as the falling lance.</summary>
internal sealed partial class LaunchEffects
{
    // Seconds from the surface cut. The last incoming shell leads into the reverse shot.
    private static readonly (float Time, Vector3 At)[] Hits =
    [
        (.82f, new(-25, 36, 4)), (1.73f, new(21, 33, -10)), (2.78f, new(-14, 20, -4)),
        (3.46f, new(20, 0, -11)), (3.94f, new(-22, 0, -6)), (4.58f, new(-2, 0, 5)),
        (5.29f, new(15, 0, 9)), (6.06f, new(-3, 0, -12)), (6.99f, new(14, 0, -17)),
        (8.05f, new(4, 0, -30))
    ];

    private readonly (Vector3 At, float Time)[] _landings;
    private readonly ImmediateMesh _smoke = new(), _glow = new();
    private readonly OmniLight3D _flash = new() { LightColor = new("ff8a37"), OmniRange = 32, OmniAttenuation = .6f };
    private Basis _view;
    private readonly Node3D _fires = new() { Visible = false };
    private readonly ShaderMaterial _flames = new() { RenderPriority = 1 };

    public LaunchEffects(Node3D ground, Texture2D noise, (Vector3, float)[] landings)
    {
        _landings = landings;
        ground.AddChild(_flash);
        ground.AddChild(_fires);
        // Two staggered fronts of fire. The side bank carries the flames through the reverse angle on the fall.
        _flames.Shader = new Shader { Code = """
            shader_type spatial;
            render_mode unshaded, cull_disabled, depth_draw_never;
            uniform sampler2D noise_map : repeat_enable, filter_linear;
            uniform float elapsed;
            varying float seed;
            void vertex() {
                seed = dot(MODEL_MATRIX[3].xz, vec2(0.54, 0.71));
            }
            float noise(vec2 p) {
                return texture(noise_map, (p + seed) / 256.0).r;
            }
            void fragment() {
                float h = 1.0 - UV.y;
                vec2 p = vec2(UV.x * 15.0 - h * 2.8, h * 6.0 - elapsed * 2.7);
                float roll = noise(p * 0.48);
                p += vec2(roll, noise(p * 1.3)) * 0.9;
                float n = roll * 0.43 + noise(p) * 0.28 + noise(p * 2.9) * 0.18 + noise(p * 6.1) * 0.11;
                float edge = smoothstep(0.0, 0.18, min(UV.x, 1.0 - UV.x));
                float heat = n + 0.13 * noise(p * 5.0 + vec2(0.0, -elapsed * 6.0)) - h * 1.12;
                float flame = smoothstep(0.15, 0.36, heat);
                vec3 smoke = mix(vec3(0.095, 0.079, 0.094), vec3(0.44, 0.205, 0.115), n * (1.0 - h));
                vec3 fire = mix(vec3(0.85, 0.11, 0.01), vec3(1.85, 0.87, 0.18), smoothstep(0.24, 0.59, heat));
                ALBEDO = mix(smoke, fire, flame);
                ALPHA = edge * smoothstep(0.0, 0.21, n + 0.35 - h) * (1.0 - smoothstep(0.74, 1.0, h));
            }
            """ };
        _flames.SetShaderParameter("noise_map", noise);
        void Bank(float x, float z, float width, float height, float yaw)
        {
            _fires.AddChild(new MeshInstance3D
            {
                Mesh = new QuadMesh { Size = new(width, height) }, MaterialOverride = _flames,
                Position = new(x, height * .5f - 1, z), RotationDegrees = new(0, yaw, 0),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });
        }
        Bank(-37, -121, 70, 37, 12);
        Bank(13, -129, 76, 45, -10);
        Bank(50, -112, 53, 29, -30);
        Bank(-49, -72, 93, 31, 81);
        Bank(2, -115, 65, 23, 0);
        Bank(24, -110, 23, 36, 0);
        Bank(-19, -112, 27, 33, 0);
        void Layer(ImmediateMesh mesh, string shader, int order)
        {
            var material = new ShaderMaterial { Shader = new Shader { Code = shader }, RenderPriority = order };
            if (mesh == _smoke) material.SetShaderParameter("noise_map", noise);
            ground.AddChild(new MeshInstance3D
            {
                Mesh = mesh, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });
        }
        Layer(_smoke, """
            shader_type spatial;
            render_mode unshaded, cull_disabled, depth_draw_never;
            uniform sampler2D noise_map : repeat_enable, filter_linear;
            void fragment() {
                vec2 p = UV * 0.04;
                float n = texture(noise_map, p).r * 0.55 + texture(noise_map, p * 3.0).r * 0.3
                    + texture(noise_map, p * 9.0).r * 0.15;
                ALBEDO = COLOR.rgb * (0.64 + n * 0.72);
                float r = length(UV - 0.5);
                ALPHA = COLOR.a * smoothstep(0.0, 0.45, n + 0.28 - r * 1.95) * (1.0 - smoothstep(0.39, 0.5, r));
            }
            """, 3);
        Layer(_glow, """
            shader_type spatial;
            render_mode unshaded, cull_disabled, blend_add, depth_draw_never;
            void fragment() {
                float r = UV.x > 1.0 ? abs(UV.y - 0.5) * 2.0 : length(UV - 0.5) * 2.0;
                ALBEDO = COLOR.rgb + vec3(0.7, 0.64, 0.5) * exp(-r * 13.0);
                ALPHA = COLOR.a * (1.0 - smoothstep(0.0, 1.0, r)) * (0.22 + 1.8 * exp(-r * 7.0));
            }
            """, 4);
    }

    public void Draw(float t, float previous, Camera3D camera, SoundPlayer sound)
    {
        _view = camera.Basis;
        _smoke.ClearSurfaces();
        _glow.ClearSurfaces();
        _smoke.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        _glow.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        // Wind carries the ash and the glowing cinders across the valley throughout the drop.
        for (var i = 0; i < 64; i++)
        {
            var drift = new Vector3((i * 29 + t * 3) % 104 - 52, (i * 17 + t * .85f) % 47, i * 13 % 48 - 25);
            Puff(_glow, drift, .25f + i % 4 * .06f, new(1, .32f, .02f, .8f));
            if (i % 4 == 0) Puff(_smoke, drift with { Y = 3, Z = drift.Z + 46 }, 39, new(.62f, .41f, .32f, .27f));
        }
        _flash.LightEnergy = 0;
        _flash.LightColor = new Color("ff8a37");
        DrawFires(t);
        float shake = 0;
        foreach (var (at, time) in _landings)
        {
            float age = t - time;
            if (age < -.3f || age > 2) continue;
            shake += MathF.Exp(-Math.Abs(age) * 10) * .14f;
            var radius = 2 + 6 * MathF.Sqrt(age + .3f);
            for (var i = 0; i < 12; i++)
            {
                var offset = new Vector3(Mathf.Cos(i * 2.4f), .12f, Mathf.Sin(i * 2.4f)) * radius;
                Puff(_smoke, at + offset, radius * .72f, new(.62f, .45f, .33f, .7f * (1 - Mathf.SmoothStep(0, 2, age))));
            }
        }
        for (int i = 0; i < Hits.Length; i++)
        {
            var (time, at) = Hits[i];
            var age = t - time;
            if (age < -.7f || age > 2.6f) continue;
            var side = i % 2 == 0 ? 1 : -1;
            var path = new Vector3(side * 100, at.Y > 0 ? -25 : 36, -38);
            for (int j = 0; j < 3; j++)
            {
                var u = age + j * .085f;
                if (u < -.5f || u > .09f) continue;
                var head = at - path * (u * 2) + new Vector3(0, j * 1.5f, j * 2);
                Streak(head, head + path * .26f, .78f);
            }
            if (previous < time - .32f && t >= time - .32f) sound.Play(Cue.FireAutocannon, 1.2f, -8);
            if (age < 0) continue;
            if (previous < time) sound.Play(Cue.ShellExplosion, .78f, -4);
            shake += Burst(at, age);
        }
        shake += Volley(t, previous, sound);
        camera.Position += shake * new Vector3(Mathf.Sin(93 * t), Mathf.Sin(72 * t), 0);
        _smoke.SurfaceEnd();
        _glow.SurfaceEnd();
    }

    private void DrawFires(float t)
    {
        _fires.Visible = t >= 8.2f;
        if (_fires.Visible)
        {
            _flames.SetShaderParameter("elapsed", t);
            // Windblown ash crosses in front of the fire and briefly veils the advancing silhouettes.
            var timeFromFall = t - LaunchDrop.Collapse;
            var density = (.15f + .34f * Mathf.SmoothStep(.6f, 2, timeFromFall)) * (1 - Mathf.SmoothStep(1.8f, 4.7f, timeFromFall));
            for (int i = 0; i < 38; i++)
            {
                var height = (i * 17 + t * 2.5f) % 37;
                var point = new Vector3(i * 23 % 87 - 48 + height * .43f, height, -111 - i % 7);
                Puff(_smoke, point, 17 + i % 12, new(.2f, .14f, .14f,
                    .67f * Mathf.SmoothStep(2, 14, height) * (1 - Mathf.SmoothStep(26, 37, height))));
                var ash = new Vector3((i * 47 + t * 6) % 69 - 34, i * 5 % 13, -94 + i % 8);
                Puff(_smoke, ash, 13 + i % 8, new(.38f, .26f, .22f, density));
                var ember = new Vector3((i * 27 + t * 4) % 72 - 36, (i * 13 + t * 3) % 19, -99 + i % 30);
                Puff(_glow, ember, .28f + .075f * (i % 5), new(1, .37f, .03f));
            }
        }
        var sinceWreck = t - LaunchDrop.Collapse - 1.1f;
        if (sinceWreck > 0)
        {
            var wreck = new Vector3(-2.4f, 4.6f, -70);
            var fire = .66f + .25f * Mathf.Sin(t * 23);
            Puff(_glow, wreck, 5, new(1, .25f, .01f, fire));
            _flash.Position = wreck + Vector3.Up;
            _flash.LightEnergy = fire * 1.3f;
            for (int i = 0; i < 14; i++)
            {
                float age = Mathf.PosMod(sinceWreck - i * .14f, 1.96f);
                if (age > sinceWreck) continue;
                var drift = new Vector3(-age * age * 4, age * 2.7f, .5f * Mathf.Sin(i));
                Puff(_smoke, wreck + drift, 2 + age * 2, new(.13f, .1f, .1f, .55f - .28f * age));
            }
        }
    }

    private float Burst(Vector3 at, float age)
    {
        if (age < 0 || age > 2.6f) return 0;
        var light = MathF.Exp(-age * 6);
        if (_flash.LightEnergy < light * 9)
        {
            _flash.Position = at + Vector3.Up * 3;
            _flash.LightEnergy = light * 9;
        }

        var center = at + Vector3.Up * (1 + 1.6f * age);
        var burst = 1 - MathF.Exp(-age * 9);
        Puff(_glow, center, 12 + 11 * burst, new(1, .46f, .08f, 1 - Mathf.SmoothStep(0, .65f, age)));
        for (int j = 0; j < 15; j++)
        {
            var direction = new Vector3(Mathf.Cos(j * 2.4f), .35f + (j % 5) * .27f, Mathf.Sin(j * 2.4f));
            var cloud = center + direction * (burst * (1 + j % 4)) + Vector3.Right * age * 2;
            cloud.Y += age * (j % 6 - 1.5f);
            var fire = 1 - Mathf.SmoothStep(.05f, .53f + .03f * (j % 5), age);
            var smoke = new Color(.15f, .13f, .14f).Lerp(new(1, .48f, .06f), fire);
            Puff(_smoke, cloud, 2 + burst * 3 + age, smoke with { A = 1 - Mathf.SmoothStep(.25f, 2.6f, age) });
            if (fire > 0) Puff(_glow, cloud, 4, new(1, .48f, .1f, fire));
            if (age > .86f) continue;
            var velocity = direction * (10 + j % 7 * 2);
            var spark = at + velocity * age + Vector3.Down * (10 * age * age);
            Streak(spark, spark - (velocity + Vector3.Down * (20 * age)) * .065f, .12f);
        }
        return light * .23f;
    }

    private void Puff(ImmediateMesh layer, Vector3 at, float size, Color color) =>
        Quad(layer, at, _view.X * size, _view.Y * size, color);

    private void Streak(Vector3 from, Vector3 to, float width)
    {
        var along = to - from;
        var across = along.Cross(_view.Z).Normalized() * width;
        Quad(_glow, (from + to) * .5f, along, across * 3, new(1, .12f, .015f));
        Quad(_glow, (from + to) * .5f, along, across, new(1, .74f, .38f));
    }

    private static void Quad(ImmediateMesh layer, Vector3 at, Vector3 x, Vector3 y, Color color, bool beam = false)
    {
        layer.SurfaceSetColor(color);
        void Corner(float u, float v)
        {
            layer.SurfaceSetUV(new(beam ? 2 : u, v));
            layer.SurfaceAddVertex(at + x * (u - .5f) + y * (v - .5f));
        }
        Corner(0, 0); Corner(1, 0); Corner(1, 1);
        Corner(0, 0); Corner(1, 1); Corner(0, 1);
    }
}
