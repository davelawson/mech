using Godot;

namespace Mech;

internal sealed partial class LaunchEffects
{
    // The reverse angle and the flight through the salvo share the same animated origins and clock.
    private readonly List<(Node3D Tube, Vector3 End, float Start, Vector3 Bow)> _salvo = [];
    private Node3D _atlasGun = null!, _leadGun = null!, _laser = null!, _plasma = null!;
    private Vector3 _ridge;

    public void PrepareVolley(MechModel atlas, MechModel lead, MechModel hawk, MechModel griffin, MechModel catapult, Vector3 ridge)
    {
        static Node3D Marker(MechModel model, WeaponKind kind, int index = 0)
        {
            var mount = DraftCatalog.Mech(model.ChassisId).Weapons.Where(w => w.Kind == kind).ElementAt(index);
            return model.NextFiringMarker(mount.Id) ?? model.Locations[mount.Location];
        }
        _ridge = ridge;
        _atlasGun = Marker(atlas, WeaponKind.AC20);
        _leadGun = Marker(lead, WeaponKind.AC10);
        _laser = Marker(hawk, WeaponKind.MediumLaser);
        _plasma = Marker(griffin, WeaponKind.PPC);
        for (int i = 0; i < 14; i++)
        {
            var end = ridge + new Vector3(3 * Mathf.Cos(i * 1.7f), 8 + 2 * Mathf.Sin(i * 1.7f), 2);
            var bow = new Vector3(8 * Mathf.Cos(i * 2.1f), 9 + i % 5 * 1.5f, 0);
            _salvo.Add((Marker(catapult, WeaponKind.LRM15, i % 2), end, 11.55f + .049f * i, bow));
        }
    }

    private float Volley(float t, float previous, SoundPlayer sound)
    {
        bool Crossed(float at) => previous < at && t >= at;
        if (t < 8.2f) return 0;

        float shake = 0;
        var target = _ridge + new Vector3(0, 8, 2);
        if (t < 11.8f)
        {
            // Torn curtains of ash part around the approaching Atlas.
            for (int i = 0; i < 20; i++)
            {
                var offset = new Vector3((i % 2 == 0 ? -1 : 1) * (3 + i % 6 + 5 * (t - 8.2f)), i * 7 % 16, i * 3 % 12);
                Puff(_smoke, _ridge + offset, 12 + i % 7, new(.44f, .28f, .22f, .32f));
            }
        }
        void Fire(Node3D source, Vector3 destination, float start)
        {
            if (Crossed(start)) sound.Play(Cue.FireAutocannon, .82f, -3);
            var age = t - start;
            if (age is < 0 or > .44f) return;
            var from = source.GlobalPosition;
            var flash = 1 - Mathf.SmoothStep(0, .24f, age);
            Puff(_glow, from, 14, new(1, .53f, .08f, flash));
            _flash.Position = from;
            _flash.LightEnergy = 10 * flash;
            shake += flash * .16f;
            var head = from.Lerp(destination, Math.Min(1, age * 2.5f));
            Streak(from.Lerp(destination, Math.Max(0, age * 2.5f - .34f)), head, 1.15f);
            Puff(_glow, head, 4, new(1, .52f, .14f));
        }
        Fire(_atlasGun, new(12, 2, -24), 9.45f);
        Fire(_leadGun, target + Vector3.Right * 2, 10.51f);
        if (Crossed(10.91f)) sound.Play(Cue.ShellExplosion, .9f, -5);
        shake += Burst(target + Vector3.Right * 2, t - 10.91f);
        if (Crossed(10.04f)) sound.Play(Cue.FireSmallLaser, .86f, -2);
        if (t is > 10.04f and < 11.03f)
        {
            var burn = 1 - Mathf.SmoothStep(10.69f, 11.03f, t);
            var from = _laser.GlobalPosition;
            var to = from.Lerp(target + Vector3.Up * (t - 10.5f) * 3, Mathf.SmoothStep(10.04f, 10.18f, t));
            var width = (to - from).Cross(_view.Z).Normalized();
            Quad(_glow, (to + from) / 2, to - from, width * 1.9f, new(.08f, 1, .4f, burn * .6f), true);
            Quad(_glow, (to + from) / 2, to - from, width * .48f, new(.56f, 1, .82f, burn), true);
            Puff(_glow, to, 9, new(.16f, 1, .37f, burn));
        }
        if (Crossed(11.01f)) sound.Play(Cue.FirePpc, .9f);
        if (t is >= 11.01f and < 11.46f)
        {
            var start = _plasma.GlobalPosition;
            var u = (t - 11.01f) / .45f;
            var head = start.Lerp(target, u);
            Puff(_glow, start, 12, new(.15f, .69f, 1, 1 - u));
            _flash.Position = start;
            _flash.LightColor = new Color("48caff");
            _flash.LightEnergy = 6 * (1 - u);
            Puff(_glow, head, 11, new(.09f, .52f, 1));
            var tail = start.Lerp(target, Math.Max(0, u - .36f));
            Quad(_glow, (head + tail) / 2, head - tail, (head - tail).Cross(_view.Z).Normalized() * 2, new(.09f, .48f, 1), true);
        }
        if (Crossed(11.46f)) sound.Play(Cue.PpcBurst);
        if (t is >= 11.46f and < 11.91f)
            Puff(_glow, target, 20, new(.25f, .71f, 1, 1 - Mathf.SmoothStep(11.46f, 11.91f, t)));

        Salvo(t, previous, sound);
        shake += Collapse(t, previous, sound, target);
        return shake;
    }

    private void Salvo(float t, float previous, SoundPlayer sound)
    {
        bool Crossed(float at) => previous < at && t >= at;
        if (Crossed(11.55f)) sound.Play(Cue.FireMissiles, .79f);
        if (Crossed(11.92f)) sound.Play(Cue.FireMissiles, 1.08f);
        foreach (var (tube, end, start, bow) in _salvo)
        {
            const float flight = 2;
            var u = (t - start) / flight;
            if (u is < 0 or > 1.36f) continue;
            var origin = tube.GlobalPosition;
            if (u < .09f)
            {
                Puff(_glow, origin, 5, new(1, .48f, .14f, 1 - u / .09f));
                _flash.Position = origin + Vector3.Forward;
                _flash.LightEnergy = 1.7f;
            }
            Vector3 At(float f) => origin.Lerp(end, f) + bow * (4 * f * (1 - f));
            if (u < 1)
            {
                var head = At(u);
                var wake = At(Math.Max(0, u - .046f));
                Quad(_glow, (head + wake) / 2, head - wake, (head - wake).Cross(_view.Z).Normalized() * .56f,
                    new(1, .43f, .04f), true);
                Puff(_glow, head, 2.7f, new(1, .77f, .34f));
            }
            // Sample the wake back along the arc. Older smoke expands and is carried sideways.
            for (int i = 0; i < 24; i++)
            {
                var f = u - i * .014f;
                if (f is < 0 or > 1) continue;
                Puff(_smoke, At(f) + Vector3.Right * i * .05f, .74f + i * .09f, new(.84f, .76f, .67f, .59f - i * .024f));
            }
            if (Crossed(start + flight)) sound.Play(Cue.MissileExplosion, .88f, -4);
            if (u >= 1) Puff(_glow, end, 8, new(1, .54f, .12f, MathF.Exp(-15 * (u - 1))));
        }
    }

    private float Collapse(float t, float previous, SoundPlayer sound, Vector3 target)
    {
        bool Crossed(float at) => previous < at && t >= at;
        float shake = Burst(target + Vector3.Left * 3, t - 13.55f);
        shake += Burst(target + Vector3.Right * 3, t - 13.91f);
        if (Crossed(14.27f)) sound.Play(Cue.MechDestroyed, .8f, -2);
        shake += Burst(target + Vector3.Down * 5, t - 14.27f);
        if (Crossed(15.26f)) sound.Play(Cue.Knockdown, .7f);
        if (t is > 15.26f and < 16.66f)
        {
            var age = t - 15.26f;
            shake += .29f * MathF.Exp(-age * 9);
            for (int i = 0; i < 22; i++)
            {
                var dust = new Vector3(Mathf.Cos(i * 2.4f) * (2 + age * 7), 1, 8 + Mathf.Sin(i * 2.4f) * (4 + age * 9));
                Puff(_smoke, _ridge + dust, 3 + age * 4, new(.55f, .39f, .29f, .7f - age * .5f));
            }
        }
        return shake;
    }
}
