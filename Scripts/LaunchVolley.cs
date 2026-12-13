using Godot;

namespace Mech;

internal sealed partial class LaunchEffects
{
    // The four pilots open up together on every beat. Even the last wave launches over five seconds after the first.
    private const int Waves = 6;
    private const float Interval = 1.04f, ShellFlight = .36f, PlasmaFlight = .51f, MissileFlight = 1.28f;
    private readonly List<(Node3D Tube, Vector3 End, float Start, Vector3 Bow)> _salvo = [];
    private Node3D _atlasGun = null!, _leadGun = null!, _laser = null!, _plasma = null!;
    private Vector3 _ridge;

    private static float Wave(int index) => LaunchDrop.OpenFire + index * Interval;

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
        for (int wave = 0; wave < Waves; wave++)
        for (int i = 0; i < 8; i++)
        {
            float angle = i * 1.7f + wave;
            var end = ridge + new Vector3(3 * Mathf.Cos(angle), 8 + 2 * Mathf.Sin(angle), 2);
            var bow = new Vector3(8 * Mathf.Cos(i * 2.1f + wave), 9 + i % 5 * 1.5f, 0);
            _salvo.Add((Marker(catapult, WeaponKind.LRM15, i % 2), end, Wave(wave) + .05f * i, bow));
        }
    }

    // Impacts kick the torso back, then the final internal blast wrenches it sideways.
    public static float Recoil(float t)
    {
        static float Kick(float age) => age < 0 ? 0 : Mathf.Sin(13 * age) * MathF.Exp(-5 * age);
        float twist = 0;
        for (int wave = 0; wave < Waves; wave++)
        {
            var age = t - Wave(wave);
            twist += .65f * Kick(age - ShellFlight) - .48f * Kick(age - PlasmaFlight);
        }
        var blast = t - LaunchDrop.Detonation;
        return twist + 2 * Kick(blast) - 1.3f * Kick(blast - .28f);
    }

    private float Volley(float t, float previous, SoundPlayer sound)
    {
        bool Crossed(float at) => previous < at && t >= at;
        if (t < 8.2f) return 0;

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
        if (Crossed(9.45f)) sound.Play(Cue.FireAutocannon, .82f, -3);
        float shake = Cannon(_atlasGun.GlobalPosition, new(12, 2, -24), t - 9.45f);
        for (int wave = 0; wave < Waves; wave++)
        {
            var start = Wave(wave);
            if (t < start) break;
            if (Crossed(start))
            {
                sound.Play(Cue.FireSmallLaser, .86f, -4);
                sound.Play(Cue.FireAutocannon, .82f, -6);
                sound.Play(Cue.FirePpc, .9f, -5);
                sound.Play(Cue.FireMissiles, .85f + .04f * wave, -4);
            }
            if (Crossed(start + ShellFlight)) sound.Play(Cue.ShellExplosion, .9f, -7);
            if (Crossed(start + PlasmaFlight)) sound.Play(Cue.PpcBurst, .97f, -8);
            var age = t - start;
            if (age > Interval) continue;
            var shell = target + new Vector3(2.3f, wave % 3 - 1, 0);
            shake += Cannon(_leadGun.GlobalPosition, shell, age);
            Hit(shell, age - ShellFlight, new(1, .43f, .07f));
            Plasma(target + new Vector3(-2, 1 - wave % 3, 0), age);
        }
        Laser(target, t - LaunchDrop.OpenFire);
        Salvo(t, previous, sound);
        return shake + Collapse(t, previous, sound, target);
    }

    private float Cannon(Vector3 from, Vector3 destination, float age)
    {
        if (age < 0 || age > ShellFlight) return 0;
        var flash = 1 - Mathf.SmoothStep(0, .24f, age);
        Puff(_glow, from, 14, new(1, .53f, .08f, flash));
        _flash.Position = from;
        _flash.LightEnergy = 8 * flash;
        var head = from.Lerp(destination, age / ShellFlight);
        Streak(from.Lerp(destination, Math.Max(0, age / ShellFlight - .34f)), head, 1.15f);
        Puff(_glow, head, 4, new(1, .52f, .14f));
        return flash * .09f;
    }

    private void Laser(Vector3 target, float age)
    {
        const float end = Interval * Waves;
        if (age < 0 || age > end) return;
        var burn = (1 - Mathf.SmoothStep(end - .2f, end, age)) * (.86f + .14f * Mathf.Cos(Mathf.Tau * age / Interval));
        var from = _laser.GlobalPosition;
        target += new Vector3(1.6f * Mathf.Sin(age * 3), 1.8f * Mathf.Sin(age * 4), 0);
        var to = from.Lerp(target, Mathf.SmoothStep(0, .08f, age));
        var width = (to - from).Cross(_view.Z).Normalized();
        Quad(_glow, (to + from) / 2, to - from, width * 1.9f, new(.08f, 1, .4f, burn * .6f), true);
        Quad(_glow, (to + from) / 2, to - from, width * .48f, new(.56f, 1, .82f, burn), true);
        Puff(_glow, to, 8, new(.16f, 1, .37f, burn));
    }

    private void Plasma(Vector3 target, float age)
    {
        if (age >= PlasmaFlight)
        {
            Hit(target, age - PlasmaFlight, new(.14f, .64f, 1));
            return;
        }
        var start = _plasma.GlobalPosition;
        var u = age / PlasmaFlight;
        var head = start.Lerp(target, u);
        Puff(_glow, start, 12, new(.15f, .69f, 1, 1 - u));
        Puff(_glow, head, 10, new(.09f, .52f, 1));
        var tail = start.Lerp(target, Math.Max(0, u - .36f));
        Quad(_glow, (head + tail) / 2, head - tail, (head - tail).Cross(_view.Z).Normalized() * 2, new(.09f, .48f, 1), true);
    }

    private void Hit(Vector3 at, float age, Color color)
    {
        if (age is < 0 or > .5f) return;
        float fade = 1 - Mathf.SmoothStep(.04f, .5f, age);
        Puff(_glow, at, 13, color with { A = fade });
        for (int i = 0; i < 9; i++)
        {
            var travel = new Vector3(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f), .5f) * (9 + i);
            var spark = at + age * travel + Vector3.Down * (age * age * 12);
            Streak(spark, spark - travel * (.06f * fade), .1f);
        }
    }

    private void Salvo(float t, float previous, SoundPlayer sound)
    {
        bool Crossed(float at) => previous < at && t >= at;
        foreach (var (tube, end, start, bow) in _salvo)
        {
            if (Crossed(start + MissileFlight)) sound.Play(Cue.MissileExplosion, .88f, -7);
            var u = (t - start) / MissileFlight;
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
            if (u >= 1) Puff(_glow, end, 8, new(1, .54f, .12f, MathF.Exp(-15 * (u - 1))));
        }
    }

    private float Collapse(float t, float previous, SoundPlayer sound, Vector3 target)
    {
        var blast = t - LaunchDrop.Detonation;
        if (blast < 0) return 0;
        if (previous < LaunchDrop.Detonation) sound.Play(Cue.AmmoExplosion, .76f);
        // A chain of ruptures inside the torso, with a spray of hot fragments through the smoke.
        float shake = Burst(target + Vector3.Right * 2, blast);
        shake += Burst(target + new Vector3(-2, 1, -2), blast - .28f);
        shake += Burst(target + new Vector3(0, -2, -1), blast - .54f);
        if (blast < 1.3f)
        {
            Puff(_glow, target, 42, new(1, .67f, .2f, 1 - Mathf.SmoothStep(0, .37f, blast)));
            for (int i = 0; i < 45; i++)
            {
                var age = blast - i % 6 * .045f;
                if (age is < 0 or > 1) continue;
                var velocity = new Vector3(Mathf.Cos(i * 2.4f), .2f + i % 7 * .18f, Mathf.Sin(i * 2.4f)) * (12 + i % 11);
                var ember = target + velocity * age + Vector3.Down * (16 * age * age);
                Streak(ember, ember - (velocity + Vector3.Down * (32 * age)) * .07f, .19f * (1 - age));
                Puff(_glow, ember, 1.6f, new(1, .4f, .04f, 1 - age));
            }
        }
        if (previous < LaunchDrop.Detonation + .54f && t >= LaunchDrop.Detonation + .54f) sound.Play(Cue.MechDestroyed, .8f, -2);
        const float impact = LaunchDrop.Collapse + 1.06f;
        if (previous < impact && t >= impact) sound.Play(Cue.Knockdown, .7f);
        var dustAge = t - impact;
        if (dustAge is > 0 and < 1.4f)
        {
            shake += .29f * MathF.Exp(-dustAge * 9);
            for (int i = 0; i < 22; i++)
            {
                var dust = new Vector3(Mathf.Cos(i * 2.4f) * (2 + dustAge * 7), 1, 8 + Mathf.Sin(i * 2.4f) * (4 + dustAge * 9));
                Puff(_smoke, _ridge + dust, 3 + dustAge * 4, new(.55f, .39f, .29f, .7f - dustAge * .5f));
            }
        }
        return shake;
    }
}
