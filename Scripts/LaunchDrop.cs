using Godot;

namespace Mech;

/// <summary>The surface shots of the opening film. Positions are in metres, relative to the Leopard's hover point.</summary>
internal sealed class LaunchDrop
{
    private const float Hover = 42, Fall = 3.2f;
    private sealed record Rider(MechModel Model, Vector3 Bay, Vector3 Landing, float Release);
    private readonly List<Rider> _lance = [];
    private readonly Node3D _ground = new() { Name = "DropZone", Visible = false };
    private readonly DropshipModel _ship;
    private readonly MechModel _atlas;
    private readonly List<(MechModel Model, Vector3 Start, float Speed)> _reinforcements = [];
    // All surface shots and effects use seconds since the cut from orbit.
    internal const float OpenFire = 10, Detonation = 17.05f, Collapse = Detonation + 1.15f, Reveal = Collapse + 1.95f;
    private static readonly Vector3 Ridge = new(0, 0, -80);
    private readonly SoundPlayer _sound;
    private readonly LaunchEffects _effects;
    private float _previous = -1;

    public LaunchDrop(SubViewport world, DropshipModel ship, SoundPlayer sound, Texture2D noise)
    {
        _ship = ship;
        _sound = sound;
        world.AddChild(_ground);
        // Blue skylight on the fronts of the mechs opposite the low, warm sun.
        _ground.AddChild(new DirectionalLight3D
        {
            RotationDegrees = new(-32, 148, 0), LightColor = new Color("b7d7ff"), LightEnergy = 1.26f
        });
        var basalt = new ShaderMaterial { Shader = GD.Load<Shader>("res://Assets/DropZone.gdshader") };
        basalt.SetShaderParameter("noise_map", noise);
        _ground.AddChild(new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new(440, 440), SubdivideWidth = 320, SubdivideDepth = 320 },
            MaterialOverride = basalt, ExtraCullMargin = 60
        });
        void Board(string id, int bay, float release, float x, float z)
        {
            var model = MechModel.Create(DraftCatalog.Mech(id), CombatSide.Friendly, hullOutline: false);
            _ground.AddChild(model);
            // Stretch the short combat plumes for the high-altitude braking burn, keeping their rigged origins.
            model.SetJetting(1, 0);
            foreach (var nozzle in model.FindChildren("JumpJet_*", "Node3D", true, false).OfType<RocketExhaust>())
                nozzle.Scale = new(1.25f, 2.5f, 1.25f);
            model.SetJetting(0, 0);
            _lance.Add(new(model, ship.BayFloor(bay) + Vector3.Up * Hover, new(x, 0, z), release));
        }
        Board("highlander", 1, .84f, 6, -9);
        Board("shadow-hawk", 3, 1.16f, -7, -6);
        Board("griffin", 2, 1.51f, 21, 4);
        Board("catapult", 4, 1.84f, -22, 6);
        _atlas = Opponent("atlas");
        // The outer pair trail the centre, leaving a gap above the fallen Atlas.
        _reinforcements.Add((Opponent("warhammer"), new(-18, 0, -109), 3.6f));
        _reinforcements.Add((Opponent("king-crab"), new(-6.5f, 0, -102), 3.1f));
        _reinforcements.Add((Opponent("stalker"), new(6.5f, 0, -104), 3.3f));
        _reinforcements.Add((Opponent("marauder"), new(18, 0, -110), 3.9f));
        _effects = new LaunchEffects(_ground, noise, _lance.Select(r => (r.Landing, r.Release + Fall)).ToArray());
        _effects.PrepareVolley(_atlas, _lance[0].Model, _lance[1].Model, _lance[2].Model, _lance[3].Model, Ridge);
    }

    private MechModel Opponent(string id)
    {
        var model = MechModel.Create(DraftCatalog.Mech(id), CombatSide.Enemy, hullOutline: false);
        model.Name = id;
        model.Hide();
        _ground.AddChild(model);
        // Paint this opponent only. The imported materials are shared with the model viewer and combat.
        var paint = new Dictionary<(StandardMaterial3D, string), StandardMaterial3D>();
        foreach (var mesh in model.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
            for (var i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
            {
                if (mesh.GetActiveMaterial(i) is not StandardMaterial3D original) continue;
                var part = mesh.Name.ToString();
                var plate = part.EndsWith("TorsoShell") || part.EndsWith("ShoulderAndUpperarm") || part.EndsWith("Shin");
                var tint = part.EndsWith("AmberCanopy") ? "ff471b" :
                    id == "atlas" ? (plate ? "ba3734" : "797f92") : (plate ? "922e27" : "505469");
                if (!paint.TryGetValue((original, tint), out var material))
                {
                    material = (StandardMaterial3D)original.Duplicate();
                    material.AlbedoColor *= new Color(tint);
                    if (part.EndsWith("AmberCanopy"))
                    {
                        material.EmissionEnabled = true;
                        material.Emission = new Color("ff421a");
                        material.EmissionEnergyMultiplier = 2;
                    }
                    paint.Add((original, tint), material);
                }
                mesh.SetSurfaceOverrideMaterial(i, material);
            }
        return model;
    }

    public void Pose(float t, Camera3D camera)
    {
        _ground.Visible = true;
        var climb = Math.Max(0, t - 2.45f);
        _ship.Position = new(0, Hover + 6 * climb * climb, 0);
        _ship.SetDoors(Mathf.SmoothStep(0, .8f, t) - Mathf.SmoothStep(2.4f, 3.3f, t), "BombBayDoor");
        _ship.SetThrust(0, .83f, t);
        if (_previous < 0) _sound.Play(Cue.JumpJets, .48f, -4);
        foreach (var rider in _lance) Descend(rider, t);

        // Track the release from below, cut wide for all four touchdowns, then dolly beside the advancing lead.
        Vector3 eye, focus;
        if (t < 3.1f)
        {
            eye = new(37 - t * 8, 5 + t * 2, -62 + t * 8);
            focus = new(0, 47 - 25 * Mathf.SmoothStep(.95f, 3.55f, t), 0);
        }
        else if (t < 5.8f)
        {
            eye = new(-2 + 2 * (t - 3.1f), 2.2f, -47 + (t - 3.1f) * 1.4f);
            focus = new(0, 7.6f + 13 * (1 - Mathf.SmoothStep(2.8f, 4.8f, t)), 0);
        }
        else if (t < 8.2f)
        {
            var lead = _lance[0].Model.Position;
            eye = lead + new Vector3(10 - 6 * (t - 5.8f), 2, -21 + 1.9f * (t - 5.8f));
            focus = lead + new Vector3(-2, 6.7f, 0);
        }
        else
        {
            PoseAtlas(t);
            if (t < 9.96f)
            {
                var push = t - 8.2f;
                eye = _atlas.Position + new Vector3(-8 + 5 * push, 4 + push, 19 - 3.8f * push);
                focus = _atlas.Position + Vector3.Up * (8 + push);
            }
            else if (t < 11.72f)
            {
                // Establish all four firing lines in a single shot.
                var push = t - OpenFire;
                eye = new(-3 + 1.7f * push, 18 + 2 * push, 35 - 1.7f * push);
                focus = new(0, 6, -28);
            }
            else if (t < 13.25f)
            {
                // Drop in behind the front rank. The other two fire past either side of the camera.
                var slide = t - 11.72f;
                eye = new(-3 + 4 * slide, 11 + slide, -8 - 2 * slide);
                focus = Ridge + new Vector3(-1, 4, 0);
            }
            else if (t < 14.4f)
            {
                var along = (t - 13.25f) / 1.15f;
                eye = new(-27 + along * 16, 23 - 6 * along, -23 - 31 * along);
                focus = Ridge + new Vector3(-6 * (1 - along), 16 - along * 9, 0);
            }
            else if (t < Detonation - .24f)
            {
                // Hold on the Atlas while the last volleys cross the frame.
                var arc = t - 14.4f;
                eye = Ridge + new Vector3(-24 + 5 * arc, 5 + arc * 1.4f, 13 + arc * 2);
                focus = Ridge + new Vector3(0, 8, 4);
            }
            else if (t < Reveal)
            {
                // Pull back for the internal blast, then swing around to catch the fall.
                var arc = t - Collapse;
                var pull = Mathf.SmoothStep(-1.15f, -.32f, arc);
                eye = Ridge + new Vector3(18 + 6 * pull + arc * 2, 5 + arc, 15 - arc * 7);
                focus = Ridge + new Vector3(0, 8 - 4 * Mathf.SmoothStep(.3f, 1.35f, arc), 4 + arc * 1.4f);
            }
            else
            {
                // Start at the wreck and tilt up as the second lance walks out of the smoke.
                var age = t - Reveal;
                var lift = Mathf.SmoothStep(0, 2.4f, age);
                eye = new(5 - age, 5 + 3 * lift, -55 - age);
                focus = new(0, 2 + 6.6f * lift, -74 - 14 * lift);
                AdvanceReinforcements(t);
            }
        }
        camera.LookAtFromPosition(eye, focus);
        _effects.Draw(t, _previous, camera, _sound);
        _previous = t;
    }

    private void AdvanceReinforcements(float t)
    {
        foreach (var (model, start, speed) in _reinforcements)
        {
            model.Show();
            model.Rotation = new(0, Mathf.Pi - start.X * .007f, 0);
            model.Position = start - model.Basis.Z.Normalized() * (speed * (t - Reveal));
            var steps = model.Footfalls;
            model.AnimateLocomotion(t - Math.Max(Reveal, _previous), speed, speed, 8);
            model.SetTorsoTwist(.09f * Mathf.Sin(t + start.X));
            if (model.Footfalls > steps) _sound.Play(Cue.Footstep, .55f + speed * .04f, 2);
        }
    }

    private void PoseAtlas(float t)
    {
        _atlas.Show();
        _atlas.Position = Ridge + Vector3.Forward * (Math.Max(0, OpenFire - t) * 3);
        _atlas.Rotation = new(0, Mathf.Pi, 0);
        if (t < Collapse)
        {
            _atlas.AnimateLocomotion(t - Math.Max(8.2f, _previous), t < OpenFire ? 3 : 0, 3, 7);
            var recoil = LaunchEffects.Recoil(t);
            _atlas.SetTorsoTwist(.22f * (1 - Mathf.SmoothStep(8.2f, 9.6f, t)) + recoil * .21f);
            _atlas.Rotation = new(.07f * Math.Abs(recoil), Mathf.Pi, -.055f * recoil);
            return;
        }
        _atlas.SetTorsoTwist(0);
        var fall = Mathf.SmoothStep(0, 1.25f, t - Collapse);
        var posture = _atlas.AnimateStandUp(1 - fall);
        _atlas.Rotation = new(posture.Pitch, Mathf.Pi, 0);
        _atlas.Position = Ridge + new Basis(Vector3.Up, Mathf.Pi) * posture.Offset * _atlas.Scale.X
            + Vector3.Down * (.7f * Mathf.SmoothStep(1.03f, 1.26f, t - Collapse));
    }

    private void Descend(Rider rider, float t)
    {
        var (model, bay, landing, release) = rider;
        var fall = Math.Clamp((t - release) / Fall, 0, 1);
        var age = t - release - Fall;
        var spread = Mathf.SmoothStep(.21f, .81f, fall);
        model.Rotation = new(0, -.009f * landing.X * spread, 0);
        model.Position = bay.Lerp(landing, spread) with { Y = bay.Y * (1 - Mathf.SmoothStep(0, 1, fall)) };
        model.SetJetting(Mathf.SmoothStep(.37f, .65f, fall) * (1 - Mathf.SmoothStep(.94f, 1, fall)), t);
        if (_previous < release + 1.3f && t >= release + 1.3f) _sound.Play(Cue.JumpJets, .82f, -10);
        if (age < 0) { model.AnimateJump(.12f + .88f * fall); return; }

        if (_previous < release + Fall) _sound.Play(Cue.Landing, .7f, -1);
        if (age < MechModel.LandingSeconds) model.AnimateLanding(age);
        else
        {
            const float speed = 3.9f;
            var walk = Math.Min(t, 9.1f) - release - Fall - MechModel.LandingSeconds;
            model.Position -= model.Basis.Z.Normalized() * (speed * walk);
            var steps = model.Footfalls;
            model.AnimateLocomotion(Math.Min(walk, t - _previous), t < 9.1f ? speed : 0, speed, 9);
            var toRidge = model.ToLocal(Ridge);
            model.SetTorsoTwist(Mathf.Lerp(.28f * Mathf.Sin(walk * 1.75f + landing.X * .1f),
                Mathf.Atan2(toRidge.X, -toRidge.Z), Mathf.SmoothStep(8, 10, t)));
            if (model.Footfalls > steps) _sound.Play(Cue.Footstep, .76f, -5);
        }
    }
}
