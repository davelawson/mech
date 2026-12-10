using Godot;

namespace Mech.Tests;

public partial class SmokeTests
{
    private async Task TestMechVisuals()
    {
        var roster = ForceRoster.Create("Awesome model review", [DraftCatalog.Mech("awesome"), DraftCatalog.Mech("victor")], TestPilots.Warriors.Take(2));
        roster.Assign(roster.Mechs[0].Id, roster.Warriors[0].Id);
        var stage = new Control(); AddChild(stage); stage.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var hangar = new HangarScreen(); stage.AddChild(hangar); hangar.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); hangar.OffsetTop = 72;
        hangar.Open(roster); await Frames();
        var model = hangar.Preview.Model!;
        Check(model.IsAwesome && model.Locations.Count == 8, "AWESOME hangar preview uses its own eight-location chassis model");
        var meshes = model.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().ToArray();
        Check(meshes.All(mesh => model.Locations.Values.Count(root => root.IsAncestorOf(mesh)) == 1), "every visual detail belongs to a damage location, including cockpit and weapons");
        Check(meshes.Count(mesh => mesh.Name.ToString().StartsWith("PpcEmitter", StringComparison.Ordinal)) == 3,
            "AWESOME visibly carries three PPCs");
        Check(model.Locations[MechLocation.RightArm].FindChild("PpcEmitter", true, false) is MeshInstance3D { Position.X: > 0 }
            && model.Locations[MechLocation.LeftArm].FindChild("ForearmAndFist", true, false) is not null,
            "right-arm PPC and left fist retain their anatomical handedness");
        var paint = meshes.SelectMany(mesh => Enumerable.Range(0, mesh.Mesh.GetSurfaceCount())
            .Select(mesh.GetActiveMaterial)).OfType<StandardMaterial3D>()
            .FirstOrDefault(material => material.AlbedoTexture is not null);
        Check(paint?.AlbedoTexture is { } texture && texture.GetSize() == MechTextureSize,
            "Awesome's paint texture has the shipped mech texture size");
        var opponent = MechModel.Create(DraftCatalog.Mech("awesome"), CombatSide.Enemy);
        var friendlyEmitter = (MeshInstance3D)model.Locations[MechLocation.RightArm].FindChild("PpcEmitter", true, false);
        var enemyEmitter = (MeshInstance3D)opponent.Locations[MechLocation.RightArm].FindChild("PpcEmitter", true, false);
        var friendlyPaint = friendlyEmitter.GetActiveMaterial(0);
        var enemyPaint = enemyEmitter.GetActiveMaterial(0);
        Check(ReferenceEquals(friendlyEmitter.Mesh, enemyEmitter.Mesh) && !ReferenceEquals(friendlyPaint, enemyPaint)
            && friendlyPaint.NextPass is ShaderMaterial friendlyOutline && enemyPaint.NextPass is ShaderMaterial enemyOutline
            && friendlyOutline.GetShaderParameter("team_color").AsColor() == MechModel.TeamColor(CombatSide.Friendly)
            && enemyOutline.GetShaderParameter("team_color").AsColor() == MechModel.TeamColor(CombatSide.Enemy),
            "imported meshes are shared while friendly and enemy outlines remain independent");
        opponent.Free();
        var teamColors = Enumerable.Range(0, ForceRoster.MaxLances).Select(lance => MechModel.TeamColor(CombatSide.Friendly, lance))
            .Append(MechModel.TeamColor(CombatSide.Enemy)).ToArray();
        Check(teamColors.Distinct().Count() == teamColors.Length, "every lance and the opposition have their own outline colour");
        var secondLance = MechModel.Create(DraftCatalog.Mech("awesome"), CombatSide.Friendly, lance: 1);
        var secondEmitter = (MeshInstance3D)secondLance.Locations[MechLocation.RightArm].FindChild("PpcEmitter", true, false);
        Check(secondEmitter.GetActiveMaterial(0).NextPass is ShaderMaterial secondOutline
            && secondOutline.GetShaderParameter("team_color").AsColor() == MechModel.TeamColor(CombatSide.Friendly, 1)
            && MechModel.TeamColor(CombatSide.Friendly, 1) != MechModel.TeamColor(CombatSide.Friendly),
            "a second lance's mech is outlined in that lance's colour");
        secondLance.Free();
        var detailCounts = new Dictionary<string, int>();
        foreach (var id in new[] { "awesome", "jenner", "wolverine", "catapult" })
        {
            var sample = id == "awesome" ? model : MechModel.Create(DraftCatalog.Mech(id), CombatSide.Friendly);
            detailCounts[id] = sample.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()
                .Sum(mesh => mesh.Mesh.GetFaces().Length / 3);
            if (id != "awesome") sample.Free();
        }
        GD.Print($"Mech base triangles: {string.Join(", ", detailCounts.Select(pair => $"{pair.Key}={pair.Value}"))}; Awesome render meshes={meshes.Length}, height={model.Height:F3}");
        Check(detailCounts["awesome"] is >= 15000 and <= 25000,
            "MW5 Awesome retains source detail within its geometry budget");
        Check(meshes.Length < 32, "Awesome keeps imported geometry within rigid damage groups to bound render instances");
        TestImportedAwesome(model);
        model.Rotation = Vector3.Zero; hangar.Preview._Process(.5);
        Check(model.Rotation.Y == 0, "hangar blueprint stays front-on until dragged");
        hangar.Refresh();
        Check(ReferenceEquals(model, hangar.Preview.Model), "assignment refresh preserves model instance and rotation");
        hangar.Preview.SetProcess(false); model.Rotation = Vector3.Zero;
        foreach (var size in new[] { new Vector2I(1440, 900), new Vector2I(900, 500) })
        {
            GetWindow().Size = size; await Frames();
            Check(hangar.GetGlobalRect().Encloses(hangar.Preview.GetGlobalRect()) && hangar.Preview.Size.X > 200,
                $"AWESOME preview remains inside hangar at {size}");
            var camera = hangar.Preview.FindChildren("*", "Camera3D", true, false).OfType<Camera3D>().Single();
            var fits = true;
            // The hangar blueprint frames its front view and turns only while dragged.
            {
                model.Rotation = Vector3.Zero;
                foreach (var mesh in meshes) for (var corner = 0; corner < 8; corner++)
                {
                    var point = mesh.GlobalTransform * mesh.Mesh.GetAabb().GetEndpoint(corner);
                    var screen = camera.UnprojectPosition(point);
                    fits &= !camera.IsPositionBehind(point) && new Rect2(Vector2.One,
                        camera.GetViewport().GetVisibleRect().Size - Vector2.One * 2).HasPoint(screen);
                }
            }
            Check(fits, $"Awesome shoulders, PPCs and feet fit the front blueprint at {size}");
            model.Rotation = new(0, .32f, 0);
            await Capture($"awesome-hangar-{size.X}x{size.Y}");
        }
        GetWindow().Size = new(1440, 900); await Frames();
        model.Rotation = new(0, Mathf.Pi + .32f, 0); await Capture("awesome-hangar-rear");
        model.Rotation = new(0, .32f, 0);
        Check(model.HasLocomotion, "Awesome exposes Idle/Walk/Run previews");
        var legs = new[] { model.Locations[MechLocation.LeftLeg], model.Locations[MechLocation.RightLeg] };
        var ankles = legs.Select(leg => (Node3D)leg.FindChild("AnklePivot", true, false)).ToArray();
        var feet = legs.Select(leg => (MeshInstance3D)leg.FindChild("Foot", true, false)).ToArray();
        float Bottom(MeshInstance3D foot)
        {
            var bounds = foot.Mesh.GetAabb();
            return Enumerable.Range(0, 8).Min(i => (foot.GlobalTransform * bounds.GetEndpoint(i)).Y);
        }
        foreach (var gait in new[] { 1, 2 })
        {
            hangar.Preview.Gait = (PreviewGait)gait;
            Check(hangar.Preview.Gait == (PreviewGait)gait, "preview selector drives the shared locomotion controller");
            var articulated = false; var grounded = true;
            for (var frame = 0; frame < 120; frame++)
            {
                hangar.Preview._Process(1d / 60);
                articulated |= Math.Abs(ankles[0].Position.Y - ankles[1].Position.Y) > .001f
                    || Math.Abs(ankles[0].GlobalPosition.Y - ankles[1].GlobalPosition.Y) > .3f * CombatRules.BodyScale;
                grounded &= feet.All(foot => Bottom(foot) >= -.03f * CombatRules.BodyScale) && feet.Any(foot => Bottom(foot) < .3f * CombatRules.BodyScale);
                if (frame is 15 or 35 or 55) await Capture($"awesome-{(gait == 1 ? "walk" : "run")}-{frame}");
            }
            Check(articulated && grounded, $"Awesome gait {gait} articulates legs with ground clearance and a planted support foot");
            TestLongStride(model, (PreviewGait)gait);
            Check(gait == 1 ? model.RunBlend < .01f : model.RunBlend > .99f, "actual preview speed selects the expected walk/run blend");
        }
        var walk = CombatRules.MovementSpeed(roster.Mechs[0].Spec, MovementMode.Walk);
        var run = CombatRules.MovementSpeed(roster.Mechs[0].Spec, MovementMode.Run);
        model.AnimateLocomotion(.1f, -walk, walk, run);
        Check(model.RunBlend < .5f, "reverse walking blends away from the running gait");
        var pivotStepping = false;
        for (var i = 0; i < 90; i++)
        {
            model.AnimateLocomotion(1f / 60, 0, walk, run, Mathf.DegToRad(45));
            pivotStepping |= Math.Abs(ankles[0].GlobalPosition.Y - ankles[1].GlobalPosition.Y) > .3f * CombatRules.BodyScale;
        }
        Check(pivotStepping, "stationary turning produces alternating pivot steps");
        await Capture("awesome-pivot");
        for (var i = 0; i < 180; i++) model.AnimateLocomotion(1f / 60, 0, walk, run);
        Check(legs.All(leg => ((Node3D)leg.FindChild("HipPivot", true, false)).Rotation.Length() < .001f),
            "stopping settles the Awesome back to its neutral pose");
        var frozen = ankles[0].GlobalTransform; model.AnimateLocomotion(0, run, walk, run);
        Check(ankles[0].GlobalTransform.IsEqualApprox(frozen), "zero animation time preserves the exact pose");
        var body = (Node3D)model.FindChild("BodyMotion", true, false);
        var legPoses = ankles.Select(ankle => ankle.GlobalTransform).ToArray();
        var centre = model.Locations[MechLocation.CenterTorso];
        var pelvis = (Node3D)centre.FindChild("Pelvis", true, false); var core = (Node3D)centre.FindChild("Core", true, false);
        var (pelvisPose, coreCentre) = (pelvis.GlobalTransform, core.GlobalPosition);
        var waist = body.GlobalPosition;
        model.SetTorsoTwist(Mathf.Pi / 2);
        Check(Math.Abs(body.Rotation.Y + Mathf.Pi / 2) < .0001f
            && ankles.Select((ankle, i) => ankle.GlobalTransform.IsEqualApprox(legPoses[i])).All(same => same),
            "waist yaw twists the upper body while preserving both leg poses");
        Check(pelvis.GlobalTransform.IsEqualApprox(pelvisPose) && centre.IsAncestorOf(pelvis),
            "the centre torso's pelvis stays with the legs through a twist and keeps its damage location");
        var radius = new Vector2(coreCentre.X - waist.X, coreCentre.Z - waist.Z).Length();
        Check(Math.Abs(new Vector2(core.GlobalPosition.X - waist.X, core.GlobalPosition.Z - waist.Z).Length() - radius) < .001f
            && Math.Abs(core.GlobalPosition.Y - coreCentre.Y) < .001f, "the torso core turns about the source waist joint");
        model.AnimateLocomotion(.1f, run, walk, run);
        Check(Math.Abs(body.Rotation.Y + Mathf.Pi / 2) < .0001f, "gait animation preserves simulated torso yaw");
        Check((pelvis.GlobalBasis * Vector3.Forward).Normalized().IsEqualApprox((model.GlobalBasis * Vector3.Forward).Normalized()),
            "the pelvis faces the legs' way while the twisted body runs");
        model.SetTorsoTwist(0);
        hangar.Select(1); Check(hangar.Preview.Model!.HasLocomotion, "Victor exposes its imported locomotion preview");
        var generic = MechModel.Create(DraftCatalog.Mech("victor") with { Id = "future-generic" }, CombatSide.Friendly);
        Check(!generic.HasLocomotion, "unimported chassis retain generic geometry without unsupported gait previews"); generic.Free();
        // Owned condition is reflected before any battle starts.
        var snapshot = roster.Snapshot(); var saved = snapshot.Mechs[0];
        var damaged = saved with { Locations = saved.Locations.Select(loc => loc.Location == MechLocation.LeftArm
            ? loc with { Armor = 0, Structure = 0 } : loc.Location == MechLocation.RightTorso
            ? loc with { Armor = loc.Armor / 2 } : loc).ToArray() };
        var damagedRoster = ForceRoster.Restore(snapshot with { Mechs = [damaged] }, Campaign.StartDate);
        hangar.Open(damagedRoster); await Frames();
        Check(!hangar.Preview.Model!.Locations[MechLocation.LeftArm].Visible, "hangar model reflects an already-destroyed owned location");
        await Capture("awesome-hangar-damaged");
        hangar.Hide();
        var combat = new CombatScreen(); stage.AddChild(combat); combat.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        combat.Open(damagedRoster, damaged.Id); combat.RandomizedEnemyButton.EmitSignal(BaseButton.SignalName.Pressed);
        combat.ChooseBiome(Biome.Valley);
        combat.Begin(CombatSimulation.DeployOnTerrain(damagedRoster, [damaged.Id], BattlefieldTerrain.Flat, opponent: SimulationOpponent.Randomized)); await Frames();
        var damagedFriendly = combat.Simulation!.Units.First(unit => unit.Side == CombatSide.Friendly);
        Check(combat.Paperdoll.Unit == damagedFriendly
            && damagedFriendly.Locations[MechLocation.RightTorso].Armor == damagedFriendly.Locations[MechLocation.RightTorso].InitialArmor
            && CombatPaperdoll.ConditionColor(damagedFriendly.Locations[MechLocation.RightTorso].Armor,
                damagedFriendly.Spec.Locations.Single(loc => loc.Location == MechLocation.RightTorso).Armor) == CombatPaperdoll.ModerateDamage,
            "randomized battle preserves pre-deployment damage colored against stock maxima");
        combat.Open(damagedRoster, damaged.Id); combat.MirrorMatchButton.EmitSignal(BaseButton.SignalName.Pressed);
        combat.ChooseBiome(Biome.Valley);
        combat.Begin(CombatSimulation.DeployOnTerrain(damagedRoster, [damaged.Id], BattlefieldTerrain.Flat)); await Frames();
        var sim = combat.Simulation!; var friendly = sim.Units.First(unit => unit.Side == CombatSide.Friendly);
        var enemy = sim.Units.First(unit => unit.Side == CombatSide.Enemy);
        // Model review uses the guaranteed clear spawn band, independently of random scenery.
        friendly.Position = new(-69, CombatRules.DeploymentDepth); enemy.Position = new(69, CombatRules.DeploymentDepth); friendly.Facing = enemy.Facing = Vector2.Down;
        sim.RefreshDetection(); combat.Battlefield.Camera.Position += new Vector3(0, 0, 600);
        combat.Battlefield.Camera.Size = 180; await Frames();
        Check(combat.Paperdoll.Unit == friendly && friendly.Locations[MechLocation.RightTorso].Armor == friendly.Locations[MechLocation.RightTorso].InitialArmor
            && CombatPaperdoll.ConditionColor(friendly.Locations[MechLocation.RightTorso].Armor, friendly.Spec.Locations.Single(loc => loc.Location == MechLocation.RightTorso).Armor) == CombatPaperdoll.Full
            && friendly.Intact(MechLocation.LeftArm), "mirror battle restores the friendly model and paperdoll to pristine condition");
        Check(CombatPaperdoll.ConditionColor(100, 100) == CombatPaperdoll.Full
            && CombatPaperdoll.ConditionColor(99, 100) == CombatPaperdoll.LightDamage
            && CombatPaperdoll.ConditionColor(2, 3) == CombatPaperdoll.ModerateDamage
            && CombatPaperdoll.ConditionColor(1, 3) == CombatPaperdoll.CriticalDamage,
            "paperdoll distinguishes full, light, moderate and critical condition at exact third boundaries");
        var combatModels = combat.Battlefield.FindChildren("*", "Node3D", true, false).OfType<MechModel>().ToArray();
        Check(combatModels.Length == 2 && combatModels.All(item => item.IsAwesome), "combat and hangar share the AWESOME model builder");
        await Capture("awesome-combat-friendly");
        foreach (var unit in sim.Units) foreach (var weapon in unit.Weapons) weapon.Enabled = false;
        sim.Move([friendly.Id], friendly.Position + Vector2.Down * 150); sim.Paused = false; sim.Advance(.5);
        combat.Battlefield._Process(.5);
        var friendlyModel = combatModels.Single(item => item.Position.X < 0);
        var combatAnkle = (Node3D)friendlyModel.Locations[MechLocation.LeftLeg].FindChild("AnklePivot", true, false);
        sim.Paused = true; frozen = combatAnkle.Transform; combat.Battlefield._Process(.5);
        Check(combatAnkle.Transform.IsEqualApprox(frozen), "combat pause freezes gait even while viewport processing continues");
        var leftArm = enemy.Locations[MechLocation.LeftArm];
        enemy.ApplyDamage(MechLocation.LeftArm, leftArm.Armor + leftArm.Structure);
        enemy.Locations[MechLocation.LeftTorso].Armor = 0;
        enemy.Locations[MechLocation.LeftTorso].Structure /= 2;
        enemy.Locations[MechLocation.CenterTorso].Armor = 1;
        enemy.Locations[MechLocation.RightTorso].Armor = enemy.Locations[MechLocation.RightTorso].InitialArmor * 4 / 5;
        combat.Battlefield.InspectedEnemy = enemy.Id; combat.SelectUnits([], false); await Frames();
        Check(combat.Paperdoll.Unit == enemy, "enemy selection presents armor and structure through the shared paperdoll");
        foreach (var size in new[] { new Vector2I(1440, 900), new Vector2I(900, 500) })
        {
            GetWindow().Size = size; await Frames(); await Capture($"awesome-combat-enemy-{size.X}x{size.Y}");
            Check(combat.Paperdoll.Size.X > 200, $"paperdoll fits sidebar width at {size}");
        }
        enemy.ApplyDamage(MechLocation.RightTorso, 1000); await Frames();
        var enemyModel = combatModels.Single(item => item.Position.X == enemy.Position.X);
        Check(!enemyModel.Locations[MechLocation.RightTorso].Visible && !enemyModel.Locations[MechLocation.RightArm].Visible,
            "side-torso destruction removes its entire visual region and attached arm");
        enemy.ApplyDamage(MechLocation.CenterTorso, 1000); await Frames();
        Check(!enemyModel.Locations[MechLocation.Head].Visible && !enemyModel.Locations[MechLocation.Head].IsVisibleInTree(),
            "head loss removes visor and laser along with cockpit geometry");
        GetWindow().Size = new(1440, 900);
        stage.QueueFree(); await Frames();
    }
}
