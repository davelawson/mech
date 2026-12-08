using Godot;

namespace Mech.Tests;

public partial class SmokeTests
{
    private async Task TestChassisVisuals()
    {
        var definitions = new[] { "jenner", "wolverine", "catapult", "atlas" };
        var roster = ForceRoster.Create("Chassis model review", definitions.Select(DraftCatalog.Mech), TestPilots.Warriors.Take(4));
        for (var i = 0; i < definitions.Length; i++) roster.Assign(roster.Mechs[i].Id, roster.Warriors[i].Id);
        var stage = new Control(); AddChild(stage); stage.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var hangar = new HangarScreen(); stage.AddChild(hangar); hangar.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); hangar.OffsetTop = 72;
        hangar.Open(roster); hangar.Preview.SetProcess(false); await Frames();
        var heights = new Dictionary<string, float>(); var widths = new Dictionary<string, float>();
        static MeshInstance3D[] Meshes(Node node) => node.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().ToArray();
        static int Count(Node node, string prefix) => Meshes(node).Count(mesh => mesh.Name.ToString().StartsWith(prefix, StringComparison.Ordinal));
        static float Bottom(MeshInstance3D mesh) => Enumerable.Range(0, 8)
            .Min(i => (mesh.GlobalTransform * mesh.Mesh.GetAabb().GetEndpoint(i)).Y);
        for (var chassis = 0; chassis < definitions.Length; chassis++)
        {
            GetWindow().Size = new(1440, 900); hangar.Select(chassis); await Frames();
            var model = hangar.Preview.Model!; var spec = roster.Mechs[chassis].Spec;
            model.Rotation = Vector3.Zero;
            heights[spec.Id] = model.Height; widths[spec.Id] = model.RestBounds.Size.X * model.Scale.X;
            var meshes = Meshes(model);
            Check(model.ChassisId == spec.Id && model.HasLocomotion && model.Locations.Count == 8,
                $"{spec.Chassis} receives its own articulated eight-location model");
            Check(meshes.All(mesh => model.Locations.Values.Count(root => root.IsAncestorOf(mesh)) == 1),
                $"{spec.Chassis} owns every detail beneath exactly one damage location");
            foreach (var (location, root) in model.Locations)
            {
                var weapons = spec.Weapons.Where(weapon => weapon.Location == location).ToArray();
                var tubes = weapons.Where(weapon => weapon.DamageProfile.Kind == DamageKind.Missile)
                    .Sum(weapon => weapon.DamageProfile.ProjectileCount);
                // Imported weapons retain non-rendering source Fire socket markers.
                var displayedTubes = root.FindChildren("MissileTube*", "Node3D", true, false).Count
                    + root.FindChildren("LrmTube*", "Node3D", true, false).Count;
                // The Atlas LRM 20 reuses a ten-tube source launcher.
                if (spec.Id == "atlas") tubes -= weapons.Where(weapon => weapon.Kind == WeaponKind.LRM20).Sum(w => w.DamageProfile.ProjectileCount) / 2;
                var displayedCannons = root.FindChildren("CannonMuzzle", "Node3D", true, false).Count;
                Check(displayedTubes == tubes && Count(root, "LaserEmitter") == weapons.Count(weapon => weapon.Kind == WeaponKind.MediumLaser)
                    && displayedCannons == weapons.Count(weapon => weapon.Kind is WeaponKind.AC5 or WeaponKind.AC20),
                    $"{spec.Chassis} {location} displays stock weapon counts rather than illustration discrepancies");
            }
            if (spec.Id == "atlas")
            {
                Check(Math.Abs(model.Height - 4f * MechModel.MetresPerModelUnit) < .02f * MechModel.MetresPerModelUnit && meshes.Length == 24, "Atlas retains its complete articulated source silhouette");
                Check(model.Locations[MechLocation.Head].FindChild("AmberCanopy", true, false) is not null
                    && model.Locations[MechLocation.Head].FindChild("CockpitFrame", true, false) is not null, "Atlas keeps its skull and separate glowing eyes");
                Check(model.Locations[MechLocation.LeftTorso].FindChildren("LrmTube*", "Node3D", true, false).Count == 10,
                    "Atlas LRM 20 preserves the ten source launcher positions");
            }
            if (spec.Id == "jenner") TestImportedJenner(model);
            if (spec.Id == "catapult") TestImportedCatapult(model);
            if (spec.Id == "wolverine") TestImportedWolverine(model);
            Check(model.HasLocomotion, $"{spec.Chassis} exposes its gait preview");
            var legs = new[] { model.Locations[MechLocation.LeftLeg], model.Locations[MechLocation.RightLeg] };
            var ankles = legs.Select(root => (Node3D)root.FindChild("AnklePivot", true, false)).ToArray();
            var feet = legs.SelectMany(Meshes).Where(mesh => mesh.Name == "Foot" || mesh.Name.ToString().StartsWith("ToeCap", StringComparison.Ordinal)).ToArray();
            var footBounds = feet.ToDictionary(foot => foot, foot => foot.Mesh.GetAabb());
            var shoulders = new[] { MechLocation.LeftArm, MechLocation.RightArm }
                .Select(location => (Node3D)model.Locations[location].FindChild("ShoulderPivot", true, false)).ToArray();
            var maximumArmSwing = new float[2];
            foreach (var gait in new[] { PreviewGait.Walk, PreviewGait.Run })
            {
                hangar.Preview.Gait = gait;
                var grounded = true; var articulated = false;
                for (var frame = 0; frame < 180; frame++)
                {
                    hangar.Preview._Process(1d / 60);
                    grounded &= feet.All(foot => Bottom(foot) >= -.03f * CombatRules.BodyScale) && feet.Any(foot => Bottom(foot) < .3f * CombatRules.BodyScale);
                    articulated |= Math.Abs(ankles[0].GlobalPosition.Y - ankles[1].GlobalPosition.Y) > .375f * CombatRules.BodyScale;
                    for (var arm = 0; arm < 2; arm++) maximumArmSwing[arm] = Math.Max(maximumArmSwing[arm], Math.Abs(shoulders[arm].Rotation.X));
                    if (frame is 15 or 40 or 70)
                    {
                        model.Rotation = new(0, .32f, 0);
                        await Capture($"{spec.Id}-{gait.ToString().ToLowerInvariant()}-{frame}");
                    }
                }
                Check(grounded && articulated, $"{spec.Chassis} {gait} articulates both legs, clears the floor and maintains foot support");
                TestLongStride(model, gait);
                Check(gait == PreviewGait.Walk ? model.RunBlend < .01f : model.RunBlend > .99f,
                    $"{spec.Chassis} actual speed selects the {gait} gait");
                Check(hangar.Preview.Gait == gait, $"{spec.Chassis} preview control selects {gait}");
            }
            if (spec.Id == "wolverine")
                Check(maximumArmSwing[0] > maximumArmSwing[1] * 5 && maximumArmSwing[1] < .025f,
                    "Wolverine braces its right-arm cannon while the left arm swings");
            else if (spec.Id == "atlas") Check(maximumArmSwing.All(value => value > .04f), "Atlas swings both arms while moving");
            else Check(maximumArmSwing.All(value => value < .02f), $"{spec.Chassis} weapon pods have restrained motion");
            var reverseGrounded = true;
            for (var frame = 0; frame < 180; frame++)
            {
                model.AnimateLocomotion(1f / 60, -CombatRules.MovementSpeed(spec, MovementMode.Walk),
                    CombatRules.MovementSpeed(spec, MovementMode.Walk), CombatRules.MovementSpeed(spec, MovementMode.Run));
                reverseGrounded &= feet.All(foot => Bottom(foot) >= -.03f * CombatRules.BodyScale) && feet.Any(foot => Bottom(foot) < .3f * CombatRules.BodyScale);
            }
            Check(reverseGrounded && model.RunBlend < .01f, $"{spec.Chassis} reverse travel uses grounded backward walking");
            foreach (var turn in new[] { -1, 1 })
            {
                var steps = false;
                for (var frame = 0; frame < 150; frame++)
                {
                    model.AnimateLocomotion(1f / 60, 0, CombatRules.MovementSpeed(spec, MovementMode.Walk),
                        CombatRules.MovementSpeed(spec, MovementMode.Run), turn * Mathf.DegToRad(45));
                    steps |= Math.Abs(ankles[0].GlobalPosition.Y - ankles[1].GlobalPosition.Y) > .375f * CombatRules.BodyScale;
                }
                Check(steps, $"{spec.Chassis} steps during a pivot in direction {turn}");
            }
            for (var frame = 0; frame < 180; frame++) model.AnimateLocomotion(1f / 60, 0,
                CombatRules.MovementSpeed(spec, MovementMode.Walk), CombatRules.MovementSpeed(spec, MovementMode.Run));
            Check(legs.All(root => ((Node3D)root.FindChild("HipPivot", true, false)).Rotation.Length() < .001f),
                $"{spec.Chassis} settles back to its authored neutral joint positions");
            var frozen = ankles[0].GlobalTransform;
            model.AnimateLocomotion(0, 1, 1, 2);
            Check(ankles[0].GlobalTransform.IsEqualApprox(frozen), $"{spec.Chassis} freezes its pose without animation time");
            foreach (var size in new[] { new Vector2I(1440, 900), new Vector2I(900, 500) })
            {
                GetWindow().Size = size; await Frames();
                var camera = hangar.Preview.FindChildren("*", "Camera3D", true, false).OfType<Camera3D>().Single();
                var viewport = camera.GetViewport(); var fits = true;
                // The hangar blueprint frames its front view and turns only while dragged.
                {
                    model.Rotation = Vector3.Zero;
                    foreach (var mesh in meshes) for (var corner = 0; corner < 8; corner++)
                    {
                        var point = mesh.GlobalTransform * mesh.Mesh.GetAabb().GetEndpoint(corner);
                        var screen = camera.UnprojectPosition(point);
                        fits &= !camera.IsPositionBehind(point) && new Rect2(Vector2.One, viewport.GetVisibleRect().Size - Vector2.One * 2).HasPoint(screen);
                    }
                }
                Check(fits, $"{spec.Chassis} front blueprint fits its preview at {size}");
                model.Rotation = new(0, .32f, 0);
                hangar.Preview.Gait = PreviewGait.Idle;
                await Capture($"{spec.Id}-hangar-{size.X}x{size.Y}");
            }
            foreach (var location in Enum.GetValues<MechLocation>())
            {
                model.SetCondition(part => part != location);
                Check(Meshes(model.Locations[location]).All(mesh => !mesh.IsVisibleInTree()),
                    $"{spec.Chassis} hides all {location} details when the location is destroyed");
            }
            model.SetCondition(_ => true); hangar.Refresh();
            Check(ReferenceEquals(model, hangar.Preview.Model), $"{spec.Chassis} assignment refresh preserves its model");
        }
        Check(heights["jenner"] < heights["wolverine"] && heights["wolverine"] < heights["catapult"]
            && heights["catapult"] > 3f * MechModel.MetresPerModelUnit && heights["catapult"] < 3.276f * MechModel.MetresPerModelUnit, "new chassis have agreed relative heights beneath the Awesome");
        Check(widths["catapult"] > heights["catapult"] * .65f && widths["jenner"] > 1.4f * MechModel.MetresPerModelUnit && widths["jenner"] < 1.5f * MechModel.MetresPerModelUnit,
            "MW5 Catapult keeps its broad launcher silhouette and Jenner retains its source width");

        GetWindow().Size = new(1440, 900); hangar.Hide();
        var field = new CombatViewport(); stage.AddChild(field); field.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); field.OffsetTop = 72;
        var sim = CombatSimulation.DeployOnTerrain(roster, roster.Mechs.Select(mech => mech.Id), BattlefieldTerrain.Flat, 183); sim.EnemyAiEnabled = false;
        var friends = sim.Units.Where(unit => unit.Side == CombatSide.Friendly).ToArray();
        var enemies = sim.Units.Where(unit => unit.Side == CombatSide.Enemy).ToArray();
        for (var i = 0; i < friends.Length; i++)
        {
            friends[i].Position = new((i - 1) * 67.5f, 195); enemies[i].Position = new((i - 1) * 67.5f, 105);
            friends[i].Facing = enemies[i].Facing = Vector2.Down;
        }
        foreach (var unit in sim.Units) foreach (var weapon in unit.Weapons) weapon.Enabled = false;
        sim.RefreshDetection(); field.Display(sim); field.Camera.Size = 195; field.SetProcess(false); await Frames();
        var combatModels = field.FindChildren("*", "Node3D", true, false).OfType<MechModel>().ToArray();
        Check(combatModels.Length == definitions.Length * 2 && definitions.All(id => combatModels.Count(model => model.ChassisId == id && model.HasLocomotion) == 2),
            "both combat sides use the same custom chassis and animation rigs as the hangar");
        await Capture("chassis-combat-idle");
        foreach (var unit in friends) { unit.Movement = MovementMode.Run; sim.Move([unit.Id], unit.Position + Vector2.Down * 210); }
        sim.Paused = false;
        for (var frame = 0; frame < 195; frame++) { sim.Advance(1d / 60); field._Process(1d / 60); }
        var movingModels = combatModels.Where(model => model.Position.Z > 195).ToArray();
        Check(movingModels.Length == definitions.Length && movingModels.All(model => model.RunBlend > .9f),
            "combat supplies actual speed to all chassis gait controllers");
        await Capture("chassis-combat-running");
        sim.Paused = true;
        var snapshots = combatModels.Select(model => ((Node3D)model.FindChild("AnklePivot", true, false)).GlobalTransform).ToArray();
        field._Process(1);
        Check(combatModels.Select((model, i) => ((Node3D)model.FindChild("AnklePivot", true, false)).GlobalTransform.IsEqualApprox(snapshots[i])).All(value => value),
            "combat pause preserves all new chassis poses");
        foreach (var enemy in enemies)
        {
            var torso = enemy.Locations[MechLocation.LeftTorso]; enemy.ApplyDamage(MechLocation.LeftTorso, torso.Armor + torso.Structure);
        }
        field._Process(0);
        Check(combatModels.Where(model => model.Position.Z < 150).All(model => !model.Locations[MechLocation.LeftTorso].Visible && !model.Locations[MechLocation.LeftArm].Visible),
            "combat side-torso loss removes attached new-chassis weapons and arms");
        await Capture("chassis-combat-damaged");
        stage.QueueFree(); await Frames();
        TestStrideProportions();
    }
    // Strides are sized for each chassis's target cadence, capped at leg reach: a chassis steps no slower than its target, and
    // exactly at it whenever its legs can reach the stride.
    private void TestStrideProportions()
    {
        foreach (var id in new[] { "marauder", "annihilator", "commando" })
        {
            var spec = DraftCatalog.Mech(id);
            var model = MechModel.Create(spec, CombatSide.Friendly);
            var gait = PreparedMechModels.Models[id].Rig.Gait;
            foreach (var mode in new[] { MovementMode.Walk, MovementMode.Run })
            {
                var speed = CombatRules.MovementSpeed(spec, mode);
                var metres = model.StrideAmplitude(speed, mode == MovementMode.Run) * model.Scale.X;
                var (stance, cadence) = mode == MovementMode.Run ? (Math.Max(.5f, gait.RunStance), gait.RunCadence) : (gait.WalkStance, gait.WalkCadence);
                Check(metres > 0 && speed * stance / metres >= .99f * cadence,
                    $"{spec.Chassis} {mode} steps no slower than its {cadence:F2} footfalls/s target: {metres:F2} m amplitude");
            }
            Check(model.StrideAmplitude(1, false) * model.Scale.X is var slow && Math.Abs(slow - gait.WalkStance / gait.WalkCadence) < .01f,
                $"{spec.Chassis} strides land at the target cadence below leg reach");
            model.Free();
        }
    }
    private void TestLongStride(MechModel model, PreviewGait gait)
    {
        var ankles = new[] { MechLocation.LeftLeg, MechLocation.RightLeg }
            .Select(location => (Node3D)model.Locations[location].FindChild("AnklePivot", true, false)).ToArray();
        var feet = model.FindChildren("Foot", "MeshInstance3D", true, false).OfType<MeshInstance3D>().ToArray();
        var footBounds = feet.ToDictionary(foot => foot, foot => foot.Mesh.GetAabb());
        var minimumZ = new[] { float.PositiveInfinity, float.PositiveInfinity };
        var maximumZ = new[] { float.NegativeInfinity, float.NegativeInfinity };
        var supportContact = true;
        var spec = DraftCatalog.Mech(model.ChassisId);
        var walk = CombatRules.MovementSpeed(spec, MovementMode.Walk);
        var run = CombatRules.MovementSpeed(spec, MovementMode.Run);
        // Fine sampling distinguishes leg-reach clipping from 60 Hz endpoint sampling.
        for (var sample = 0; sample < 450; sample++)
        {
            model.AnimateLocomotion(1f / 150, gait == PreviewGait.Walk ? walk : run, walk, run);
            supportContact &= feet.Any(foot => Math.Abs(Enumerable.Range(0, 8)
                .Min(i => (foot.GlobalTransform * footBounds[foot].GetEndpoint(i)).Y)) < .03f);
            for (var leg = 0; leg < 2; leg++)
            {
                var z = (model.GlobalTransform.AffineInverse() * ankles[leg].GlobalPosition).Z;
                minimumZ[leg] = Math.Min(minimumZ[leg], z);
                maximumZ[leg] = Math.Max(maximumZ[leg], z);
            }
        }
        var excursion = 2 * model.StrideAmplitude(gait == PreviewGait.Walk ? walk : run, gait == PreviewGait.Run);
        GD.Print($"{model.ChassisId} {gait} foot travel: {maximumZ[0] - minimumZ[0]:F4}, {maximumZ[1] - minimumZ[1]:F4}; support contact: {supportContact}");
        // A weighted gait's rolling foot keeps its heel or toe fixed rather than its ankle, so its ankle travels a little less.
        var weighted = PreparedMechModels.Models.TryGetValue(model.ChassisId, out var prepared) && prepared.Rig.Gait.Weighted;
        Check(weighted || Enumerable.Range(0, 2).All(leg => Math.Abs(maximumZ[leg] - minimumZ[leg] - excursion) < .002f),
            $"{model.ChassisId} {gait} feet cover the speed-proportional stride");
        // A flight run leaves the ground between steps by design.
        var flight = weighted && prepared!.Rig.Gait.Flight && gait == PreviewGait.Run;
        Check(supportContact || flight, $"{model.ChassisId} {gait} keeps a support foot planted throughout its stride");
    }

}
