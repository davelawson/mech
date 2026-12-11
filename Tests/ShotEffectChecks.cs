using Godot;

namespace Mech.Tests;

public partial class SmokeTests
{
    private async Task TestShotEffects()
    {
        var stage = new Node3D(); AddChild(stage);
        var awesome = MechModel.Create(DraftCatalog.Mech("awesome"), CombatSide.Friendly); stage.AddChild(awesome);
        var mounts = DraftCatalog.Mech("awesome").Weapons.Select(weapon => (weapon, marker: awesome.NextFiringMarker(weapon.Id)!)).ToArray();
        Check(mounts.All(item => awesome.Locations[item.weapon.Location].IsAncestorOf(item.marker)
                && item.marker.Name == (item.weapon.Kind == WeaponKind.PPC ? "WeaponMuzzle_PpcEmitter" : "WeaponMuzzle_LaserEmitter")),
            "Awesome PPCs and head laser fire from their own source emitters");
        var atlasSpec = DraftCatalog.Mech("atlas");
        var atlas = MechModel.Create(atlasSpec, CombatSide.Friendly); stage.AddChild(atlas);
        string Marker(WeaponKind kind) => atlas.NextFiringMarker(atlasSpec.Weapons.First(w => w.Kind == kind).Id)!.Name;
        Check(Marker(WeaponKind.AC20) == "CannonMuzzle" && Marker(WeaponKind.LRM20).StartsWith("LrmTube", StringComparison.Ordinal)
                && Marker(WeaponKind.SRM6).StartsWith("MissileTube", StringComparison.Ordinal),
            "Atlas cannon and launchers fire from markers of their own kind");
        var jennerSpec = DraftCatalog.Mech("jenner");
        var jenner = MechModel.Create(jennerSpec, CombatSide.Friendly); stage.AddChild(jenner);
        var srm = jennerSpec.Weapons.First(w => w.Kind == WeaponKind.SRM4).Id;
        Check(Enumerable.Range(0, 4).Select(_ => jenner.NextFiringMarker(srm)!).Distinct().Count() == 4,
            "successive SRM shots cycle through the launcher's tubes");
        stage.QueueFree();

        var roster = ForceRoster.Create("Shot effect checks", [DraftCatalog.Mech("awesome"), DraftCatalog.Mech("atlas")], TestPilots.Warriors.Take(2));
        for (var i = 0; i < 2; i++) roster.Assign(roster.Mechs[i].Id, roster.Warriors[i].Id);
        var field = new CombatViewport { Position = new Vector2(40, 40), Size = new Vector2(900, 650) };
        AddChild(field); await Frames();
        try
        {
            CombatSimulation sim = null!; var shots = new List<CombatShot>(); MechModel[] models = [];
            // Later weapon checks start from a fresh deployment rather than wherever an earlier fight left off.
            void Deploy(bool atlasFires = false, BattlefieldTerrain? terrain = null)
            {
                sim = CombatSimulation.DeployOnTerrain(roster, roster.Mechs.Select(unit => unit.Id), terrain ?? BattlefieldTerrain.Flat);
                var friendly = sim.Units.First(unit => unit.Side == CombatSide.Friendly);
                friendly.Position = Vector2.Zero; friendly.Facing = Vector2.Up;
                var spread = 0;
                foreach (var other in sim.Units.Where(unit => unit != friendly)) other.Position = new Vector2(-1800 + 450 * spread++, 1800);
                var target = sim.Units.First(unit => unit.Side == CombatSide.Enemy);
                target.Position = new Vector2(0, -180); target.Facing = Vector2.Down;
                if (atlasFires)
                {
                    var gunner = sim.Units.Single(unit => unit.Side == CombatSide.Friendly && unit.Spec.Id == "atlas");
                    gunner.Position = new Vector2(120, 0); gunner.Facing = Vector2.Up;
                }
                // Repeated forced volleys must leave the actors alive until a check explicitly destroys them.
                foreach (var unit in sim.Units) foreach (var part in unit.Locations.Values) { part.Armor = part.RearArmor = 10000; part.Structure = 10000; }
                sim.NerveChecksEnabled = false;
                sim.HitRollOverride = () => 0;
                sim.HitLocationOverride = () => MechLocation.CenterTorso;
                sim.LaserSecondLocationOverride = _ => MechLocation.LeftTorso;
                field.Display(sim); sim.RefreshDetection(); sim.Paused = false;
                shots.Clear(); sim.ShotFired += shots.Add;
                models = field.FindChildren("*", "Node3D", true, false).OfType<MechModel>().ToArray();
            }
            Deploy();
            for (var step = 0; step < 2 && (!shots.Any(shot => shot.Hit) || !shots.Any(shot => !shot.Hit)); step++)
            { sim.HitRollOverride = () => step == 0 ? 0 : 1; foreach (var unit in sim.Units) { unit.AddHeat(-unit.Heat); foreach (var weapon in unit.Weapons) weapon.Remaining = 0; } sim.Advance(CombatRules.StepSeconds); field._Process(0); }
            var paths = field.ShotPaths().ToArray();
            Check(paths.Any(path => path.Shot.Hit) && paths.Any(path => !path.Shot.Hit), "the exchange produced visible hits and misses");
            MechModel ModelAt(CombatUnit unit) => field.ModelOf(unit.Id);
            var markers = models.SelectMany(model => model.FindChildren("*", "Node3D", true, false).OfType<Node3D>())
                .Where(node => node is not MeshInstance3D && node.Name.ToString() is var name
                    && (name.StartsWith("WeaponMuzzle_") || name.StartsWith("MissileTube") || name.StartsWith("LrmTube") || name == "CannonMuzzle"))
                .Select(node => node.GlobalPosition).ToArray();
            Check(paths.Length > 0 && paths.All(path => markers.Any(marker => marker.IsEqualApprox(path.From))),
                "every firing effect starts at a weapon's source firing marker");
            // A laser briefly slides between its two struck locations at half the burn.
            bool OnStruck((CombatShot Shot, Vector3 From, Vector3 To, MechLocation Location) path)
            {
                var model = ModelAt(sim.Unit(path.Shot.TargetId));
                var first = model.LocationCenter(path.Shot.Location);
                if (path.Shot.SecondLocation is not { } second) return path.To.IsEqualApprox(first);
                var span = model.LocationCenter(second) - first;
                var t = span.LengthSquared() < 1e-8f ? 0 : Math.Clamp((path.To - first).Dot(span) / span.LengthSquared(), 0, 1);
                return path.To.DistanceTo(first + span * t) < 1e-2f;
            }
            Check(paths.Where(path => path.Shot.Hit).All(OnStruck), "hits end at the struck location on the target model");
            Check(paths.Where(path => !path.Shot.Hit).All(path =>
                    path.To.DistanceTo(ModelAt(sim.Unit(path.Shot.TargetId)).LocationCenter(path.Shot.Location)) > 15 * CombatRules.BodyScale),
                "misses pass beside the rolled location");

            // Follow a laser discharge from the step it fires.
            CombatShot? Fresh(Func<CombatShot, bool> match)
            {
                for (var step = 0; step < 2; step++)
                {
                    sim.HitRollOverride = () => step == 0 ? 0 : 1;
                    foreach (var unit in sim.Units) { unit.AddHeat(-unit.Heat); foreach (var weapon in unit.Weapons) weapon.Remaining = 0; }
                    var before = shots.Count; sim.Advance(CombatRules.StepSeconds); field._Process(0);
                    if (shots.Skip(before).FirstOrDefault(shot => match(shot) && field.Beams().Any(beam => beam.Shot == shot)) is { } found)
                        return found;
                }
                return null;
            }
            var burning = Fresh(shot => shot.SecondLocation is { } second && second != shot.Location);
            Check(burning is not null, "the exchange produced a visible laser hit");
            var kind = sim.Unit(burning!.AttackerId).Spec.Weapons.Single(weapon => weapon.Id == burning.WeaponId).Kind;
            var (_, halo, core) = field.Beams().Single(beam => beam.Shot == burning);
            Check(new Color(((StandardMaterial3D)halo.MaterialOverride).AlbedoColor, 1).IsEqualApprox(CombatViewport.LaserColor(kind))
                    && new Color(((StandardMaterial3D)core.MaterialOverride).AlbedoColor, 1)
                        .IsEqualApprox(CombatViewport.LaserColor(kind).Lerp(Colors.White, .3f)),
                "laser hits draw a 3D beam in their class color with a mostly colored core");
            Check(CombatViewport.LaserColor(WeaponKind.SmallLaser) is { R: 1, G: <= .2f, B: <= .2f }
                    && CombatViewport.LaserColor(WeaponKind.MediumLaser) is { G: 1, R: <= .2f, B: <= .2f }
                    && CombatViewport.LaserColor(WeaponKind.LargeLaser) is { B: 1, R: <= .2f, G: <= .2f }
                    && CombatViewport.LaserColor(WeaponKind.ERLargeLaser) == CombatViewport.LaserColor(WeaponKind.LargeLaser),
                "small lasers are red, medium green, large and ER large blue");
            Check(!halo.Visible, "a beam has no length at the instant it fires");
            sim.Advance(.05); field._Process(0);
            var growing = field.ShotPaths().Single(path => path.Shot == burning);
            Check(halo.Visible && Math.Abs(halo.GlobalTransform.Basis.Y.Length() - growing.From.DistanceTo(growing.To) / 2) < 1e-2f,
                "a beam reaches half its length after half its growth time");
            sim.Advance(.6); field._Process(0);
            var swept = field.ShotPaths().Where(path => path.Shot.Sequence == burning.Sequence).ToArray();
            var struckModel = ModelAt(sim.Unit(burning.TargetId));
            Check(swept.Length == 1 && swept[0].Location == burning.SecondLocation
                    && swept[0].To.DistanceTo(struckModel.LocationCenter(burning.Location)
                        .Lerp(struckModel.LocationCenter(burning.SecondLocation!.Value), .65f)) < 1e-2f
                    && Math.Abs(halo.GlobalTransform.Basis.Y.Length() - swept[0].From.DistanceTo(swept[0].To)) < 1e-2f,
                "a full-length beam sweeps linearly from the first location toward the adjacent one over the burn");
            var large = CombatViewport.LaserRadius(WeaponKind.LargeLaser);
            Check(Mathf.IsEqualApprox(CombatViewport.LaserRadius(WeaponKind.SmallLaser), large / 3) && Mathf.IsEqualApprox(CombatViewport.LaserRadius(WeaponKind.MediumLaser), large * 2 / 3)
                    && Mathf.IsEqualApprox(large, .9f * CombatRules.BodyScale) && CombatViewport.LaserRadius(WeaponKind.ERLargeLaser) == large,
                "beam widths are one, two and three thirds of the large laser's");

            var miss = Fresh(shot => !shot.Hit);
            Check(miss is not null, "the exchange produced a visible laser miss");
            Vector3 MissOffset() => field.ShotPaths().Single(path => path.Shot == miss).To
                - ModelAt(sim.Unit(miss!.TargetId)).LocationCenter(miss.Location);
            var early = MissOffset(); sim.Advance(.7); field._Process(0);
            // Both models may move; the miss stays the same distance beside its location rather than sweeping.
            Check(Math.Abs(MissOffset().Length() - early.Length()) < 1e-2f, "a laser miss keeps its aim for the whole burn");
            // The miss carries on past its aim: solid to maximum range, then fading out by 1.5 times maximum range,
            // unless the ground stops it first.
            float ShaderValue(MeshInstance3D mesh, string name) => (float)((ShaderMaterial)mesh.MaterialOverride).GetShaderParameter(name);
            (Vector3 From, Vector3 Aim, float Range, float End, float? Ground) MissBeam(CombatShot shot)
            {
                var path = field.ShotPaths().Single(item => item.Shot == shot);
                var range = CombatRules.MaximumRangeMetres(sim.Unit(shot.AttackerId).Spec.Weapons.Single(weapon => weapon.Id == shot.WeaponId).Maximum);
                var aim = (path.To - path.From).Normalized();
                var ground = sim.Terrain.RayDistance(path.From, aim, range * CombatViewport.LaserMissReach);
                return (path.From, aim, range, Math.Min(ground ?? float.MaxValue, range * CombatViewport.LaserMissReach), ground);
            }
            bool MissDrawn(CombatShot shot)
            {
                var beam = MissBeam(shot);
                var (_, halo, _) = field.Beams().Single(item => item.Shot == shot);
                var (_, tailHalo, tailCore) = field.LaserTails().Single(item => item.Shot == shot);
                var solid = halo.GlobalTransform.Basis.Y; var tail = tailHalo.GlobalTransform.Basis.Y;
                var solidOk = halo.Visible && Math.Abs(solid.Length() - Math.Min(beam.End, beam.Range)) < .05f
                    && (halo.GlobalPosition - solid / 2).DistanceTo(beam.From) < .05f && solid.Normalized().Dot(beam.Aim) > .9999f;
                if (beam.End <= beam.Range) return solidOk && !tailHalo.Visible && !tailCore.Visible;
                return solidOk && tailHalo.Visible && tailCore.Visible
                    && (tailHalo.GlobalPosition - tail / 2).DistanceTo(beam.From + beam.Aim * beam.Range) < .05f
                    && (tailHalo.GlobalPosition + tail / 2).DistanceTo(beam.From + beam.Aim * beam.End) < .05f
                    && tail.Normalized().Dot(beam.Aim) > .9999f
                    && Math.Abs(ShaderValue(tailHalo, "end_alpha") - (1 - (beam.End - beam.Range) / (beam.Range * (CombatViewport.LaserMissReach - 1)))) < 1e-3f;
            }
            Check(MissDrawn(miss!), "a laser miss stays solid to maximum range, then fades along its aim until 1.5 times maximum range or the ground");

            Check(!field.LaserTails().Any(tail => tail.Shot.Hit), "laser hits have no fading continuation");

            // Behind each mech a hill catches missed beams that clear the flat ground; either scorches where the beam strikes.
            Deploy(terrain: new BattlefieldTerrain(0, [], [new TerrainHill(new Vector2(0, 200), 180, 500), new TerrainHill(new Vector2(0, -380), 180, 500)]));
            // Pick a miss whose beam reaches the ground or a hill, rather than whichever laser happens to miss first.
            var scorching = Fresh(shot => !shot.Hit && field.ShotPaths().Any(path => path.Shot == shot) && MissBeam(shot).Ground is not null);
            Check(scorching is not null, "the hill exchange produced a visible laser miss that strikes the ground");
            foreach (var unit in sim.Units) foreach (var weapon in unit.Weapons) weapon.Enabled = false;
            sim.Advance(.2); field._Process(0);
            var hillMiss = MissBeam(scorching!);
            Check(hillMiss.Ground is not null && MissDrawn(scorching!), "a laser miss stops where it strikes the ground or hill");
            var groundPoint = hillMiss.From + hillMiss.Aim * hillMiss.Ground!.Value;
            var scorchKind = sim.Unit(scorching!.AttackerId).Spec.Weapons.Single(weapon => weapon.Id == scorching.WeaponId).Kind;
            (Vector3 Position, float Alpha, bool Released, float Radius)? Scorch(Vector3 near) =>
                field.BurnMarks().Where(mark => mark.Position.DistanceTo(near) < 2).Cast<(Vector3, float, bool, float)?>().FirstOrDefault();
            Check(Scorch(groundPoint) is { Alpha: 1, Released: false } burning1
                    && Math.Abs(burning1.Radius - CombatViewport.LaserRadius(scorchKind) * CombatViewport.BurnMarkScale) < 1e-3f,
                "the beam scorches the ground where it strikes while it burns");
            var (cameraTransform, cameraSize) = (field.Camera.GlobalTransform, field.Camera.Size);
            field.Camera.Size = 90; field.Camera.Position = groundPoint + new Vector3(-600, 450, 300); field.Camera.LookAt(groundPoint);
            await Capture("laser-burn-mark");
            (field.Camera.GlobalTransform, field.Camera.Size) = (cameraTransform, cameraSize);
            sim.Advance(CombatRules.LaserBurnSeconds + .2); field._Process(0);
            var left = field.BurnMarks().Where(mark => mark.Released).OrderBy(mark => mark.Position.DistanceTo(groundPoint)).First();
            Check(!field.Beams().Any(beam => beam.Shot == scorching) && left.Position.DistanceTo(groundPoint) < 10 && left.Alpha == 1,
                "the scorch stays at full strength where the beam left it when the beam ends");
            sim.Advance(2.5); field._Process(0);
            Check(Scorch(left.Position) is { } fading && Math.Abs(fading.Alpha - (left.Alpha - .5f)) < .01f, "the scorch fades linearly over five seconds");
            sim.Paused = true; sim.Advance(1); field._Process(0);
            Check(Scorch(left.Position) is { } frozenScorch && Math.Abs(frozenScorch.Alpha - (left.Alpha - .5f)) < .01f, "pausing freezes the scorch");
            sim.Paused = false; sim.Advance(2.6); field._Process(0);
            Check(Scorch(left.Position) is null, "the scorch is gone five seconds after the beam");
            Deploy();

            burning = Fresh(shot => shot.Hit);
            var beams = field.Beams().Count();
            sim.Unit(burning!.AttackerId).ApplyDamage(MechLocation.CenterTorso, 100000); field._Process(0);
            Check(!field.ShotPaths().Any(path => path.Shot.Sequence == burning.Sequence) && field.Beams().Count() < beams,
                "a destroyed shooter's beam vanishes immediately");

            Check(new[] { WeaponKind.AC2, WeaponKind.AC5, WeaponKind.AC10, WeaponKind.AC20 }
                    .Select(CombatViewport.ExplosionRadius).Zip(new[] { 4.5f, 7.5f, 12f, 18f }).All(pair => Mathf.IsEqualApprox(pair.First, pair.Second * CombatRules.BodyScale)),
                "autocannon explosions scale with caliber");
            Check(new[] { WeaponKind.AC2, WeaponKind.AC5, WeaponKind.AC10, WeaponKind.AC20 }
                    .Select(CombatViewport.ShellRadius).Zip(new[] { .9f, 1.2f, 1.5f, 1.95f }).All(pair => Mathf.IsEqualApprox(pair.First, pair.Second * CombatRules.BodyScale)),
                "autocannon bullets scale with caliber");
            CombatShot? shell = null;
            Deploy(atlasFires: true);
            for (var step = 0; step < 2 && shell is null; step++)
            {
                var before = shots.Count; sim.Advance(CombatRules.StepSeconds); field._Process(0);
                shell = shots.Skip(before).FirstOrDefault(shot => shot.Hit && shot.InFlight && field.Shells().Any(item => item.Shot == shot));
            }
            Check(shell is not null, "the exchange produced a visible autocannon hit");
            (CombatShot Shot, Vector3 Position, bool Flying, bool Exploding) Shell() => field.Shells().Single(item => item.Shot == shell);
            var launched = Shell().Position;
            sim.Advance(shell!.FlightSeconds / 2); field._Process(0);
            var struck = ModelAt(sim.Unit(shell.TargetId)).LocationCenter(shell.Location);
            Check(Shell().Flying && !Shell().Exploding && Shell().Position.DistanceTo(launched) > 15
                    && Shell().Position.DistanceTo(struck) > 15, "an autocannon shell travels toward its target");
            var bullet = field.Bullets().Single(item => item.Shot == shell).Transform;
            var caliber = CombatViewport.ShellRadius(sim.Unit(shell.AttackerId).Spec.Weapons.Single(weapon => weapon.Id == shell.WeaponId).Kind);
            Check(bullet.Origin.IsEqualApprox(Shell().Position) && Math.Abs(bullet.Basis.Y.Length() - CombatViewport.BulletLength * caliber) < 1.5e-3f
                    && Math.Abs(bullet.Basis.X.Length() - 2 * caliber) < 1.5e-3f && bullet.Basis.Y.Normalized().Dot((struck - launched).Normalized()) > .99f,
                "the shell is a caliber-sized bullet with no trail, centered on the shell and pointing along its flight");
            sim.Advance(shell.FlightSeconds / 2 + .05); field._Process(0);
            struck = ModelAt(sim.Unit(shell.TargetId)).LocationCenter(shell.Location);
            Check(!Shell().Flying && Shell().Exploding && Shell().Position.DistanceTo(struck) < 1e-2f,
                "the shell explodes at the struck location when it lands");

            CombatShot? bolt = null;
            Deploy();
            for (var step = 0; step < 2 && bolt is null; step++)
            {
                var before = shots.Count; sim.Advance(CombatRules.StepSeconds); field._Process(0);
                bolt = shots.Skip(before).FirstOrDefault(shot => shot.Hit && shot.InFlight && field.Ppcs().Any(item => item.Shot == shot));
            }
            Check(bolt is not null, "the exchange produced a visible PPC hit");
            (CombatShot Shot, Vector3 Bolt, bool BeamVisible, bool Flying, bool Bursting, int Arcs) Ppc() => field.Ppcs().Single(item => item.Shot == bolt);
            Check(Ppc().BeamVisible && Ppc().Flying && !Ppc().Bursting && Ppc().Arcs == 0
                    && Ppc().Bolt.DistanceTo(ModelAt(sim.Unit(bolt!.TargetId)).LocationCenter(bolt.Location)) > 15,
                "a PPC flashes its beam at once and launches a bolt from the muzzle");
            sim.Advance(bolt!.FlightSeconds + .03); field._Process(0);
            var splashes = bolt.Splashes.Select(splash => splash.Location).Distinct().Count();
            Check(!Ppc().Flying && Ppc().Bursting && Ppc().BeamVisible && Ppc().Arcs == CombatViewport.PpcRadialArcs + splashes
                    && Ppc().Bolt.DistanceTo(ModelAt(sim.Unit(bolt.TargetId)).LocationCenter(bolt.Location)) < 1e-2f,
                "the bolt bursts at the struck location with radial arcs and one arc per location its splash reached, while the beam still shows");
            sim.Paused = true; var frozen = Ppc(); sim.Advance(1); field._Process(0);
            Check(Ppc() == frozen, "pausing freezes the PPC burst");
            sim.Paused = false;
            sim.Advance(CombatViewport.PpcBeamSeconds); field._Process(0);
            Check(!Ppc().BeamVisible && Ppc().Bursting, "the PPC beam ends after half a second while the burst still crackles");
            sim.Advance(CombatViewport.PpcBurstSeconds); field._Process(0);
            Check(!field.Ppcs().Any(item => item.Shot == bolt), "the PPC effect ends after its burst");

            foreach (var lrm in new[] { true, false })
            {
                var rack = lrm ? "LRM" : "SRM";
                CombatShot? salvo = null;
                Deploy(atlasFires: true);
                var rollIndex = 0;
                for (var step = 0; step < 2 && salvo is null; step++)
                {
                    sim.HitRollOverride = () => rollIndex++ % 2 == 0 ? 0 : 1;
                    foreach (var unit in sim.Units) { unit.AddHeat(-unit.Heat); foreach (var weapon in unit.Weapons) weapon.Remaining = 0; }
                    var before = shots.Count; sim.Advance(CombatRules.StepSeconds); field._Process(0);
                    salvo = shots.Skip(before).FirstOrDefault(shot => shot.Hit && shot.Missiles.Count > 0 && field.Missiles().Any(item => item.Shot == shot)
                        && CombatRules.IsLrm(sim.Unit(shot.AttackerId).Spec.Weapons.Single(weapon => weapon.Id == shot.WeaponId).Kind) == lrm);
                }
                Check(salvo is not null, $"the exchange produced a visible {rack} salvo");
                (CombatShot Shot, CombatMissile Missile, Vector3 Position, Vector3 Course, Vector3 End, float Progress, bool Flying, bool Exploding, float Loft)[] Swarm() =>
                    field.Missiles().Where(item => item.Shot == salvo).ToArray();
                Check(salvo!.Missiles.Any(missile => missile.Hit) && salvo.Missiles.Any(missile => !missile.Hit)
                        && Swarm().Length == salvo.Missiles.Count && Swarm().All(item => item.Progress < .05f),
                    "each missile of a salvo has its own visual flight, starting at the rack");
                sim.Advance(salvo.FlightSeconds / 2); field._Process(0);
                var swarm = Swarm();
                Check(swarm.All(item => item.Flying && !item.Exploding && item.Position.DistanceTo(item.Course)
                        <= CombatViewport.MissileWobble * CombatViewport.WobbleEnvelope(item.Progress) + 1e-2f),
                    "missiles skitter within their wobble envelope mid-flight");
                Check(swarm.Count(item => item.Position.DistanceTo(item.Course) > 1.5f * CombatRules.BodyScale) > swarm.Length / 2
                        && swarm.Select(item => item.Position - item.Course).Distinct().Count() == swarm.Length,
                    "each missile skitters along its own randomized path");
                Check(swarm.Where(item => item.Missile.Hit).All(item => item.Progress < .5f),
                    $"{rack} missiles are still accelerating: less than half the path is covered at half the flight");
                Check(swarm.Where(item => item.Missile.Hit).All(item => item.Position.DistanceTo(item.End) > 15)
                        && swarm.All(item => lrm ? item.Loft > 0 : item.Loft == 0),
                    lrm ? "the LRM swarm is lofted and still short of its impact points" : "the SRM swarm flies flat and is still short of its impact points");
                sim.Advance(salvo.FlightSeconds / 2 + .05); field._Process(0);
                swarm = Swarm();
                Check(swarm.Where(item => item.Missile.Hit).All(item => !item.Flying && item.Exploding && item.Position.DistanceTo(item.End) < 1e-2f
                        && item.End.IsEqualApprox(ModelAt(sim.Unit(salvo.TargetId)).LocationCenter(item.Missile.Location))),
                    "hit missiles gather onto their struck locations and burst");
                Check(swarm.Where(item => !item.Missile.Hit).All(item => Math.Abs(item.End.Y - sim.Terrain.HeightAt(new Vector2(item.End.X, item.End.Z))) < 1e-2f),
                    "missed missiles come down on the ground");
            }
            Check(CombatViewport.TracerRadius * 3 <= CombatViewport.ShellRadius(WeaponKind.AC2) + 1e-6f && CombatViewport.TracerRounds == 15,
                "machine gun tracers are a third of an AC/2 shell's radius, fifteen to a burst");
            var gunners = ForceRoster.Create("Tracer checks", [DraftCatalog.Mech("firestarter")], TestPilots.Warriors.Take(1));
            gunners.Assign(gunners.Mechs[0].Id, gunners.Warriors[0].Id);
            void DeployGunners()
            {
                sim = CombatSimulation.DeployOnTerrain(gunners, [gunners.Mechs[0].Id], BattlefieldTerrain.Flat);
                var gunner = sim.Units.Single(unit => unit.Side == CombatSide.Friendly); var mark = sim.Units.Single(unit => unit.Side == CombatSide.Enemy);
                gunner.Position = Vector2.Zero; gunner.Facing = Vector2.Up; mark.Position = new Vector2(0, -150); mark.Facing = Vector2.Down;
                foreach (var weapon in gunner.Weapons) weapon.Enabled = weapon.Spec.Kind == WeaponKind.MachineGun;
                mark.Firing = FiringMode.HoldFire; sim.EnemyAiEnabled = false;
                // Repeated forced volleys must leave the actors alive until a check explicitly destroys them.
                foreach (var unit in sim.Units) foreach (var part in unit.Locations.Values) { part.Armor = part.RearArmor = 10000; part.Structure = 10000; }
                sim.NerveChecksEnabled = false;
                sim.HitRollOverride = () => 0;
                sim.HitLocationOverride = () => MechLocation.CenterTorso;
                sim.LaserSecondLocationOverride = _ => MechLocation.LeftTorso;
                field.Display(sim); sim.RefreshDetection(); sim.Paused = false;
                shots.Clear(); sim.ShotFired += shots.Add;
                models = field.FindChildren("*", "Node3D", true, false).OfType<MechModel>().ToArray();
            }
            CombatShot? Burst(bool hit)
            {
                for (var step = 0; step < 2; step++)
                {
                    sim.HitRollOverride = () => step == 0 ? 0 : 1;
                    foreach (var unit in sim.Units) { unit.AddHeat(-unit.Heat); foreach (var weapon in unit.Weapons) weapon.Remaining = 0; }
                    var before = shots.Count; sim.Advance(CombatRules.StepSeconds); field._Process(0);
                    if (shots.Skip(before).FirstOrDefault(shot => shot.Hit == hit && !shot.Impact && field.Tracers().Any(item => item.Shot == shot)) is { } found)
                        return found;
                }
                return null;
            }
            DeployGunners();
            var burst = Burst(hit: true);
            Check(burst is not null, "the exchange produced a visible machine gun hit");
            (CombatShot Shot, float Fired, Color Color, bool Launched, Vector3 Head, Vector3 End, MeshInstance3D Streak, bool Sparking)[] Rounds(CombatShot shot) =>
                field.Tracers().Where(item => item.Shot == shot).ToArray();
            var rounds = Rounds(burst!);
            Check(rounds.Length == CombatViewport.TracerRounds && rounds.Count(round => round.Launched) == 1
                    && rounds.All(round => round.Color == CombatViewport.TracerYellow || round.Color == CombatViewport.TracerOrange)
                    && rounds.Select(round => round.Color).Distinct().Count() == 2 && field.MuzzleFlashing(burst!),
                "a burst opens with one round and a muzzle flash, its tracers mixing yellow and orange");
            sim.Advance(.5); field._Process(0);
            rounds = Rounds(burst!);
            var gunModel = ModelAt(sim.Unit(burst!.TargetId));
            struck = gunModel.LocationCenter(burst.Location);
            Check(rounds.Count(round => round.Launched) is >= 7 and <= 9
                    && rounds.Where(round => round.Launched).All(round => round.End.DistanceTo(struck) <= CombatViewport.TracerScatter * Mathf.Sqrt(3) + 1.5e-3f),
                "the burst keeps firing for its second, every hit round aimed within its scatter of the struck location");
            var streaks = rounds.Where(round => round.Streak.Visible).ToArray();
            Check(streaks.All(round => Math.Abs(round.Streak.GlobalTransform.Basis.X.Length() - CombatViewport.TracerRadius) < 1.5e-3f
                    && round.Streak.GlobalTransform.Basis.Y.Length() <= CombatViewport.TracerLength + 1.5e-3f),
                "each tracer is a thin glowing streak no longer than its set length");
            Check(rounds.Any(round => round.Sparking), "hit rounds spark where they strike");
            sim.Advance(.7); field._Process(0);
            Check(!field.Tracers().Any(item => item.Shot == burst), "the burst's effect ends shortly after its last round lands");

            DeployGunners();
            burst = Burst(hit: true);
            sim.Advance(.3); field._Process(0);
            var fired = Rounds(burst!).Count(round => round.Launched);
            sim.Unit(burst!.AttackerId).ApplyDamage(MechLocation.CenterTorso, 100000); field._Process(0);
            // An unbroken burst would have fired another round by now; the effect lingers only for the rounds already in the air.
            sim.Advance(.08); field._Process(0);
            Check(Rounds(burst).Count(round => round.Launched) == fired && fired > 1, "a destroyed gunner stops firing its burst at once");

            DeployGunners();
            var spray = Burst(hit: false);
            Check(spray is not null, "the exchange produced a visible machine gun miss");
            var sparked = false; var wide = true;
            for (var step = 0; step < 30 && Rounds(spray!).Length > 0; step++)
            {
                var aim = ModelAt(sim.Unit(spray!.TargetId)).LocationCenter(spray.Location);
                sparked |= Rounds(spray).Any(round => round.Sparking);
                wide &= Rounds(spray).Where(round => round.Launched).All(round => round.End.DistanceTo(aim) > 15 * CombatRules.BodyScale);
                sim.Advance(CombatRules.StepSeconds); field._Process(0);
            }
            Check(!sparked && wide && Rounds(spray!).Length == 0, "missed rounds spray beside and past the rolled location and vanish without sparks");

            // A flamer pours a one-second stream of fire puffs that cool from white-hot to dark red on their way.
            Check(Math.Abs(CombatViewport.FlameSeconds - 1) < .05f && CombatViewport.FlamePuffs > 0 && CombatViewport.FlamePuffColor(0).B > .7f
                    && CombatViewport.FlamePuffColor(1).G < .2f && CombatViewport.FlamePuffColor(.5f).R == 1,
                "a flamer stream lasts about a second, its fire cooling from white-hot through orange to dark red");
            void DeployFlamer()
            {
                DeployGunners();
                foreach (var weapon in sim.Units.Single(unit => unit.Side == CombatSide.Friendly).Weapons) weapon.Enabled = weapon.Spec.Kind == WeaponKind.Flamer;
            }
            CombatShot? Stream(bool hit)
            {
                for (var step = 0; step < 2; step++)
                {
                    sim.HitRollOverride = () => step == 0 ? 0 : 1;
                    foreach (var unit in sim.Units) { unit.AddHeat(-unit.Heat); foreach (var weapon in unit.Weapons) weapon.Remaining = 0; }
                    var before = shots.Count; sim.Advance(CombatRules.StepSeconds); field._Process(0);
                    if (shots.Skip(before).FirstOrDefault(shot => shot.Hit == hit && field.Flames().Any(item => item.Shot == shot)) is { } found)
                        return found;
                }
                return null;
            }
            (CombatShot Shot, float Fired, bool Launched, Vector3 Position, Vector3 End, MeshInstance3D Fire, MeshInstance3D Smoke)[] Puffs(CombatShot shot) =>
                field.Flames().Where(item => item.Shot == shot).ToArray();
            DeployFlamer();
            var stream = Stream(hit: true);
            Check(stream is not null, "the exchange produced a visible flamer hit");
            var puffs = Puffs(stream!);
            Check(puffs.Length == CombatViewport.FlamePuffs && puffs.Count(puff => puff.Launched) is >= 1 and <= 4 && field.NozzleGlowing(stream!),
                "a stream opens with its first fire puffs at the glowing nozzle");
            sim.Advance(.4); field._Process(0);
            puffs = Puffs(stream!);
            var flameTarget = ModelAt(sim.Unit(stream!.TargetId)).LocationCenter(stream.Location);
            var nozzle = field.ShotPaths().Single(path => path.Shot == stream).From;
            var burning2 = puffs.Where(puff => puff.Fire.Visible).ToArray();
            var emitted = CombatViewport.FlameEmitSeconds / CombatViewport.FlamePuffs;
            Check(puffs.Count(puff => puff.Launched) >= (int)(.4f / emitted) && puffs.Count(puff => puff.Launched) <= (int)(.45f / emitted) + 1
                    && puffs.Where(puff => puff.Launched).All(puff => puff.End.DistanceTo(flameTarget) <= CombatViewport.FlameScatter * Mathf.Sqrt(3) + 1.5e-3f)
                    && burning2.Any(puff => puff.Position.DistanceTo(nozzle) < puff.Position.DistanceTo(flameTarget))
                    && burning2.Any(puff => puff.Position.DistanceTo(flameTarget) < CombatViewport.FlameScatter * 2 + CombatViewport.FlameTurbulence * 1.5f),
                "the stream keeps pouring, reaching from the nozzle to the struck location with every puff aimed there");
            Check(burning2.Select(puff => CombatViewport.FlamePuffTint(puff.Fire).G).Distinct().Count() > 3
                    && puffs.Any(puff => puff.Smoke.Visible),
                "the stream's puffs show a range of fire colors and trail smoke");
            var (flameCamera, flameSize) = (field.Camera.GlobalTransform, field.Camera.Size);
            var middle = (nozzle + flameTarget) / 2;
            field.Camera.Size = 220 * CombatRules.BodyScale * 4; field.Camera.Position = middle + new Vector3(-700, 500, 0); field.Camera.LookAt(middle);
            await Capture("flamer-stream");
            field.Camera.Size = 60 * CombatRules.BodyScale * 4; field.Camera.Position = flameTarget + new Vector3(-700, 500, 0); field.Camera.LookAt(flameTarget);
            await Capture("flamer-close");
            sim.Advance(.3); field._Process(0);
            Check(Puffs(stream).Count(puff => puff.Launched) == CombatViewport.FlamePuffs && !field.NozzleGlowing(stream),
                "the nozzle stops pouring after the emission window");
            await Capture("flamer-tail");
            (field.Camera.GlobalTransform, field.Camera.Size) = (flameCamera, flameSize);
            sim.Advance(CombatViewport.FlameSeconds - .7f + .05f); field._Process(0);
            Check(!field.Flames().Any(item => item.Shot == stream), "the stream's effect ends about a second after it starts");

            DeployFlamer();
            stream = Stream(hit: true);
            sim.Advance(.2); field._Process(0);
            var poured = Puffs(stream!).Count(puff => puff.Launched);
            sim.Unit(stream!.AttackerId).ApplyDamage(MechLocation.CenterTorso, 100000); field._Process(0);
            sim.Advance(.1); field._Process(0);
            Check(Puffs(stream).Count(puff => puff.Launched) == poured && poured > 1, "a destroyed shooter stops its stream at once");

            DeployFlamer();
            var flameMiss = Stream(hit: false);
            Check(flameMiss is not null, "the exchange produced a visible flamer miss");
            sim.Advance(.4); field._Process(0);
            var missAim = ModelAt(sim.Unit(flameMiss!.TargetId)).LocationCenter(flameMiss.Location);
            Check(Puffs(flameMiss).Where(puff => puff.Launched).All(puff => puff.End.DistanceTo(missAim) > 15 * CombatRules.BodyScale
                    && (Math.Abs(puff.End.Y - sim.Terrain.HeightAt(new Vector2(puff.End.X, puff.End.Z))) < .5f
                        || puff.End.DistanceTo(field.ShotPaths().Single(path => path.Shot == flameMiss).From) > 3 * CombatRules.WeaponRangeScale)),
                "a missed stream fans out past the target and splashes on the ground or burns out beyond maximum range");

            // Make every enemy location fragile so the next hit destroys one.
            Deploy(atlasFires: true);
            foreach (var part in sim.Units.Where(unit => unit.Side == CombatSide.Enemy).SelectMany(unit => unit.Locations.Values))
            { part.Armor = 0; part.RearArmor = 0; part.Structure = Math.Min(part.Structure, 1); }
            CombatShot? wrecking = null;
            for (var step = 0; step < 400 && wrecking is null; step++)
            {
                var before = shots.Count; sim.Advance(CombatRules.StepSeconds); field._Process(0);
                wrecking = shots.Skip(before).FirstOrDefault(shot => shot.DamageApplied.Any(part => part.Destroyed));
            }
            Check(wrecking is not null, "an attack destroyed a location");
            var lost = wrecking!.DamageApplied.Where(part => part.Destroyed).Select(part => part.Location).ToArray();
            var blasts = field.Destructions().Where(item => item.TargetId == wrecking.TargetId && lost.Contains(item.Location)).ToArray();
            Check(blasts.Length == lost.Length && blasts.All(item => item.Visible
                    && item.Position.IsEqualApprox(ModelAt(sim.Unit(wrecking.TargetId)).LocationCenter(item.Location))),
                "each destroyed location explodes at its center on the target model");
            sim.Advance(CombatViewport.DestructionSeconds + .05); field._Process(0);
            Check(!field.Destructions().Any(item => item.TargetId == wrecking.TargetId && lost.Contains(item.Location)),
                "a location's destruction explosion ends after its duration");

            // Critical hits set off effects of their own at the blasted location: a large ammunition explosion, and smaller
            // flashes for a destroyed and a damaged system.
            var blasted = sim.Unit(wrecking.TargetId);
            CombatShot Critical(CombatUnit target, params CombatCritical[] criticals) =>
                wrecking with { TargetId = target.Id, Impact = true, Burn = false, DamageApplied = [], Criticals = criticals };
            field.OnShot(Critical(blasted, new CombatCritical(MechLocation.RightTorso, "bin", "Ammo explosion", 600),
                new CombatCritical(MechLocation.RightTorso, "laser", "Critical hit", Destroyed: true), new CombatCritical(MechLocation.RightTorso, "engine", "Critical hit")));
            field._Process(0);
            var blastsByKind = field.CriticalBlasts().Where(item => item.TargetId == blasted.Id).ToDictionary(item => item.Kind);
            var blastCenter = ModelAt(blasted).LocationCenter(MechLocation.RightTorso);
            Check(blastsByKind.Count == 3 && blastsByKind.Values.All(item => item.Visible && item.Location == MechLocation.RightTorso
                    && item.Position.IsEqualApprox(blastCenter) && item.Emitters.All(emitter => emitter.Emitting
                        && emitter.GlobalPosition.IsEqualApprox(blastCenter))),
                "each critical hit flashes at the struck location's center with its particles emitting there");
            Check(blastsByKind[CriticalBlastKind.Explosion].Radius == CombatViewport.AmmoBlastRadius(600) && Mathf.IsEqualApprox(CombatViewport.AmmoBlastRadius(600), 44 * CombatRules.BodyScale)
                    && CombatViewport.AmmoBlastRadius(100) < CombatViewport.AmmoBlastRadius(600) && CombatViewport.AmmoBlastRadius(600) > CombatViewport.DestructionRadius
                    && blastsByKind[CriticalBlastKind.Explosion].Emitters.Count == 3,
                "an ammunition explosion is a fireball sized by its damage with fragments, a smoke plume and embers");
            Check(blastsByKind[CriticalBlastKind.Destroyed].Radius > blastsByKind[CriticalBlastKind.Damaged].Radius
                    && blastsByKind[CriticalBlastKind.Damaged].Radius < CombatViewport.AmmoBlastRadius(0) / 5
                    && blastsByKind[CriticalBlastKind.Destroyed].Emitters.Count == 2 && blastsByKind[CriticalBlastKind.Damaged].Emitters.Count == 1,
                "a destroyed system gets a small flash, sparks and a smoke puff; a damaged one a smaller flash and sparks");
            sim.Paused = true; field._Process(0);
            var particlesFrozen = field.CriticalBlasts().SelectMany(item => item.Emitters).All(emitter => emitter.SpeedScale == 0);
            sim.Paused = false; field._Process(0);
            Check(particlesFrozen && field.CriticalBlasts().SelectMany(item => item.Emitters).All(emitter => emitter.SpeedScale == 1),
                "critical-hit particles freeze while the battle is paused");
            var hidden = sim.Units.FirstOrDefault(unit => unit.Side == CombatSide.Enemy && !sim.Detected(CombatSide.Friendly, unit.Id));
            if (hidden is not null)
            {
                field.OnShot(Critical(hidden, new CombatCritical(MechLocation.CenterTorso, "bin", "Ammo explosion", 600)));
                Check(!field.CriticalBlasts().Any(item => item.TargetId == hidden.Id), "critical hits on undetected enemies show no effects");
            }
            sim.Advance(CombatViewport.DamagedFlashSeconds + .2); field._Process(0);
            Check(field.CriticalBlasts().Count(item => item.TargetId == blasted.Id) == 2
                    && !field.CriticalBlasts().Any(item => item.Kind == CriticalBlastKind.Damaged),
                "a damaged system's sparks end first");
            sim.Advance(CombatViewport.DestroyedSmokeEmitSeconds + CombatViewport.DestroyedSmokeSeconds); field._Process(0);
            var lingering = field.CriticalBlasts().Where(item => item.TargetId == blasted.Id).ToArray();
            Check(lingering is [{ Kind: CriticalBlastKind.Explosion, Visible: false } smoking]
                    && smoking.Emitters[1].Emitting && !smoking.Emitters[2].Emitting,
                "after the fireball, an ammunition explosion keeps smoking once its embers have stopped");
            sim.Advance(CombatViewport.AmmoSmokeEmitSeconds + CombatViewport.AmmoSmokeSeconds); field._Process(0);
            Check(!field.CriticalBlasts().Any(), "an ammunition explosion's smoke ends after its duration");
            if (_screenshots)
            {
                var (savedTransform, savedSize) = (field.Camera.GlobalTransform, field.Camera.Size);
                field.Camera.Size = 260; field.Camera.Position = blastCenter + new Vector3(-600, 450, 300); field.Camera.LookAt(blastCenter);
                field.OnShot(Critical(blasted, new CombatCritical(MechLocation.RightTorso, "bin", "Ammo explosion", 600)));
                sim.Advance(.5); field._Process(0); await ToSignal(GetTree().CreateTimer(.5), SceneTreeTimer.SignalName.Timeout); field._Process(0);
                await Capture("ammo-explosion");
                // Particles run on real time while the battle runs, so let them play before showing the plume.
                sim.Advance(.6); field._Process(0);
                await ToSignal(GetTree().CreateTimer(.6), SceneTreeTimer.SignalName.Timeout); field._Process(0);
                await Capture("ammo-smoke");
                (field.Camera.GlobalTransform, field.Camera.Size) = (savedTransform, savedSize);
            }
            if (_screenshots)
            {
                var (savedTransform, savedSize) = (field.Camera.GlobalTransform, field.Camera.Size);
                field.Camera.Size = 120; field.Camera.Position = blastCenter + new Vector3(-600, 450, 300); field.Camera.LookAt(blastCenter);
                sim.Advance(CombatViewport.AmmoSmokeEmitSeconds + CombatViewport.AmmoSmokeSeconds); field._Process(0); await Frames();
                field.OnShot(Critical(blasted, new CombatCritical(MechLocation.RightTorso, "laser", "Critical hit", Destroyed: true),
                    new CombatCritical(MechLocation.LeftTorso, "engine", "Critical hit")));
                sim.Advance(.1); field._Process(0); for (var frame = 0; frame < 4; frame++) await Frames();
                await Capture("critical-sparks");
                (field.Camera.GlobalTransform, field.Camera.Size) = (savedTransform, savedSize);
            }
            field.OnShot(Critical(blasted, new CombatCritical(MechLocation.RightTorso, "laser", "Critical hit")));
            field.Display(sim);
            Check(!field.CriticalBlasts().Any(), "showing a battle clears earlier critical-hit effects");

            Check(CombatViewport.MissileProgress(0, CombatViewport.LrmLaunchShare) == 0 && CombatViewport.MissileProgress(1, CombatViewport.LrmLaunchShare) == 1
                    && Math.Abs(CombatViewport.MissileProgress(.638f, CombatViewport.LrmLaunchShare) - .5f) < .01f
                    && Math.Abs(CombatViewport.MissileProgress(.01f, CombatViewport.LrmLaunchShare) / .01f - .4f) < .01f
                    && Math.Abs((1 - CombatViewport.MissileProgress(.99f, CombatViewport.LrmLaunchShare)) / .01f - 1.6f) < .01f,
                "LRMs climb at 40% of their average speed and dive in at 160%, reaching the apex after 64% of the flight");
            var flameColors = (Color[])CombatViewport.FlameMesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Color];
            var flameVertices = (Vector3[])CombatViewport.FlameMesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex];
            Check(CombatViewport.FlameColor(1).IsEqualApprox(Colors.White) && CombatViewport.FlameColor(.5f) is { R: 1, G: > .8f, B: < .3f, A: .5f }
                    && CombatViewport.FlameColor(0) is { R: 1, G: < .5f, B: < .1f, A: 0 }
                    && flameVertices.Zip(flameColors).All(pair =>
                    {
                        var expected = CombatViewport.FlameColor(pair.First.Y + .5f);
                        return new Vector4(pair.Second.R - expected.R, pair.Second.G - expected.G, pair.Second.B - expected.B, pair.Second.A - expected.A).Length() < .01f;
                    }),
                "missile trails run from white at the missile through yellow to a fading orange tail");
            Check(CombatViewport.MissileTrailSeconds <= .04f && Mathf.IsEqualApprox(CombatViewport.MissileWobble, 11.25f * CombatRules.BodyScale), "missile trails are short and the skitter is gentle");
            Check(CombatViewport.WobbleEnvelope(0) == 0 && CombatViewport.WobbleEnvelope(1) == 0 && CombatViewport.WobbleEnvelope(.5f) == 1,
                "the skitter builds after launch and vanishes on arrival");

            // A knocked-down mech topples forward, lies face down, then gets up through a kneel and a crouch over the end of its
            // stand-up time.
            Deploy();
            foreach (var unit in sim.Units) unit.Firing = FiringMode.HoldFire;
            var fallen = sim.Units.First(unit => unit.Side == CombatSide.Friendly);
            field._Process(0);
            var body = ModelAt(fallen);
            var bodyKnees = body.FindChildren("KneePivot", "Node3D", true, false).OfType<Node3D>().ToArray();
            sim.PilotingRollOverride = () => 2;
            Check(sim.RecordKnockdownDamage(fallen, 1000) is { Fell: true } && fallen.Prone, "a failed Piloting check knocks the mech down");
            float Tilt() => body.Rotation.X;
            sim.Advance(.3); field._Process(0);
            var toppling = Tilt();
            sim.Advance(.4); field._Process(0);
            Check(toppling is < -.05f and > -Mathf.Pi / 2 + .05f && Mathf.IsEqualApprox(Tilt(), -Mathf.Pi / 2),
                $"a knocked-down mech topples forward over {CombatViewport.FallSeconds}s and lies face down ({toppling:0.00}, {Tilt():0.00})");
            var rise = Math.Min(CombatViewport.RiseSeconds, fallen.Warrior.Piloting);
            while (fallen.StandUpRemaining > rise * .45) { sim.Advance(CombatRules.StepSeconds); field._Process(0); }
            Check(Tilt() is < -.05f and > -Mathf.Pi / 2 + .05f && bodyKnees.All(knee => Math.Abs(knee.Rotation.X) > .3f),
                $"it gets up with bent knees over the end of its stand-up time ({Tilt():0.00})");
            while (fallen.Prone) { sim.Advance(CombatRules.StepSeconds); field._Process(0); }
            field._Process(0);
            Check(Tilt() == 0 && body.Position.X == fallen.Position.X && body.Position.Z == fallen.Position.Y,
                "and stands upright where it fell once it is back on its feet");
        }
        finally { field.QueueFree(); await Frames(); }
    }
}
