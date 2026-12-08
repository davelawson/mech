using Godot;

namespace Mech.Tests;

internal static partial class CombatChecks
{
    private static CombatUnit SensorUnit(string id, string definition, int sensors, CombatSide side, Vector2 position)
    {
        var spec = DraftCatalog.Mech(definition);
        return new(id, spec, TestPilots.Warriors[0] with { Sensors = sensors }, side,
            spec.Locations.Select(loc => new LocationCondition(loc.Location, loc.Armor, loc.RearArmor, loc.Structure)),
            spec.Weapons.Select(w => w.Id).Concat(spec.Components.Select(c => c.Id)).Concat(spec.Ammo.Select(a => a.Id))
                .Select(item => new EquipmentCondition(item, ComponentCondition.Operational)),
            spec.Ammo.Select(a => new AmmoCondition(a.Id, a.Shots)), position);
    }
    private static void CheckSensors(Action<bool, string> check)
    {
        CheckCircleUnions(check);
        foreach (var (sensors, tonnage, expected) in new[]
        {
            (6, 20, 750f), (6, 60, 1125f), (6, 100, 1500f),
            (4, 20, 1125f), (4, 60, 1687.5f), (4, 100, 2250f),
            (2, 20, 1500f), (2, 60, 2250f), (2, 100, 3000f)
        })
            check(CombatRules.DetectionRadius(sensors, tonnage) == expected, $"Sensors {sensors}, {tonnage}t gives {expected} m");
        foreach (var sensors in Enumerable.Range(2, 5))
        foreach (var definition in new[] { "locust", "dragon", "atlas" })
        {
            var observer = SensorUnit("observer", "awesome", sensors, CombatSide.Friendly, Vector2.Zero);
            var target = SensorUnit("target", definition, 6, CombatSide.Enemy, Vector2.Zero);
            var sim = new CombatSimulation([observer, target], 41);
            var radius = sim.DetectionRadius(observer, target);
            check(Math.Abs(radius - CombatRules.DetectionRadius(observer, target) * CombatRules.StillSignature) < 1e-3f,
                $"{sensors}/{definition}: a standing, cold target in the open is seen at two thirds of the range");
            target.Position = Vector2.Right * radius; sim.RefreshDetection();
            check(sim.Detected(observer.Side, target.Id) && !sim.DetailsVisible(observer.Side, target.Id),
                $"{sensors}/{definition}: full-radius boundary identifies model only");
            target.Position = Vector2.Right * (radius + .3f); sim.RefreshDetection();
            check(!sim.Detected(observer.Side, target.Id), $"{sensors}/{definition}: beyond full radius is hidden");
            target.Position = Vector2.Right * (radius * .5f); sim.RefreshDetection();
            check(sim.DetailsVisible(observer.Side, target.Id), $"{sensors}/{definition}: half-radius boundary reveals details");
            target.Position += Vector2.Right * .3f; sim.RefreshDetection();
            check(sim.Detected(observer.Side, target.Id) && !sim.DetailsVisible(observer.Side, target.Id),
                $"{sensors}/{definition}: leaving half radius immediately hides live details");
        }
        var novice = SensorUnit("novice", "atlas", 6, CombatSide.Friendly, Vector2.Zero);
        var scout = SensorUnit("scout", "locust", 2, CombatSide.Friendly, new Vector2(600, 0));
        var enemy = SensorUnit("enemy", "locust", 2, CombatSide.Enemy, new Vector2(800, 0));
        // A second enemy far away keeps the battle going once the first is destroyed.
        var spare = SensorUnit("spare", "locust", 6, CombatSide.Enemy, new Vector2(-2800, 2800));
        var shared = new CombatSimulation([novice, scout, enemy, spare], 41) { NerveChecksEnabled = false };
        check(shared.Detected(CombatSide.Enemy, scout.Id) && shared.Detected(CombatSide.Enemy, novice.Id)
            && shared.DetailsVisible(CombatSide.Friendly, enemy.Id), "both sides calculate target mass and share their best current observation");
        scout.Position = new Vector2(0, 400); shared.RefreshDetection();
        check(shared.Detected(novice.Side, enemy.Id) && !shared.DetailsVisible(novice.Side, enemy.Id),
            "shared detailed contact downgrades when the scout leaves detailed range");
        var lastKnown = shared.Contacts(novice.Side)[enemy.Id].LastKnownPosition;
        scout.ApplyDamage(MechLocation.CenterTorso, 10000); shared.RefreshDetection();
        check(!shared.Detected(novice.Side, enemy.Id) && !shared.DetailsVisible(novice.Side, enemy.Id)
            && shared.Contacts(novice.Side)[enemy.Id].LastKnownPosition == lastKnown, "inactive observers lose both information tiers while retaining last-known position");
        enemy.Position = new Vector2(150, 0); enemy.ApplyDamage(MechLocation.CenterTorso, 10000); shared.RefreshDetection();
        // Its pilot had better Sensors, but a wreck has no Sensors skill at all.
        check(CombatRules.DetectionDelay(novice, enemy) == 0 && shared.DetailsVisible(novice.Side, enemy.Id),
            "destroyed targets remain observable within detailed range, with no detection delay");
        CheckSignature(check);
        CheckDetectionDelay(check);
        var damaged = SensorUnit("damaged", "awesome", 4, CombatSide.Enemy, Vector2.Zero);
        var weapon = damaged.Weapons.First(w => w.Spec.Location is MechLocation.LeftArm or MechLocation.RightArm);
        damaged.ApplyDamage(weapon.Spec.Location, damaged.Locations[weapon.Spec.Location].Armor + damaged.Locations[weapon.Spec.Location].Structure);
        check(damaged.Equipment[weapon.Spec.Id] == ComponentCondition.Operational && !damaged.WeaponUsable(weapon)
            && CombatPaperdoll.LocationSystems(damaged, weapon.Spec.Location).Any(item => item.Name.StartsWith(weapon.Spec.Name) && item.Condition == ComponentCondition.Destroyed),
            "paperdoll inspection derives lost equipment from location integrity");
    }

    private static void CheckSignature(Action<bool, string> check)
    {
        static bool Near(float a, float b) => Math.Abs(a - b) < 1e-4f;
        check(Near(CombatRules.MovementSignature(0, false), 2 / 3f) && Near(CombatRules.MovementSignature(50, false), 13 / 12f)
            && Near(CombatRules.MovementSignature(100, false), 1.5f) && Near(CombatRules.MovementSignature(150, false), 1.5f),
            "the movement factor rises evenly from two thirds standing still to 1.5 at 100 km/h, and no further");
        check(Near(CombatRules.MovementSignature(0, true), 4 / 3f) && Near(CombatRules.MovementSignature(120, true), 3),
            "jumping doubles the movement factor");
        check(Near(CombatRules.HeatSignature(0), 1) && Near(CombatRules.HeatSignature(30), 2) && Near(CombatRules.HeatSignature(60), 3)
            && Near(CombatRules.HeatSignature(75), 3), "the heat factor rises evenly from 1 at no heat to 3 at 60, and no further");
        check(Near(CombatRules.VegetationSignature(VegetationLevel.None, false), 1) && Near(CombatRules.VegetationSignature(VegetationLevel.Light, false), 2 / 3f)
            && Near(CombatRules.VegetationSignature(VegetationLevel.Heavy, false), 1 / 3f) && Near(CombatRules.VegetationSignature(VegetationLevel.Heavy, true), 1),
            "light vegetation cuts the range by a third and heavy by two thirds, but neither hides a jumping mech");

        // Ten trees around the target's spot make heavy vegetation there.
        var woods = new BattlefieldTerrain(1, [], [], trees: Enumerable.Range(0, 10).Select(i => new TerrainTree(new Vector2(1000, 0) + Vector2.FromAngle(i * Mathf.Tau / 10) * 20, 1)));
        var observer = SensorUnit("observer", "awesome", 4, CombatSide.Friendly, Vector2.Zero);
        var target = SensorUnit("target", "atlas", 4, CombatSide.Enemy, new Vector2(1000, 0));
        var sim = new CombatSimulation([observer, target], 41, woods);
        var open = CombatRules.DetectionRadius(observer, target);
        check(sim.Vegetation(target) == VegetationLevel.Heavy && Near(sim.Signature(target).Total, 2 / 9f) && Near(sim.DetectionRadius(observer, target), open * 2 / 9f)
            && !sim.Detected(observer.Side, target.Id), "a standing, cold Atlas in heavy woods is seen at two ninths of the range: 500 m instead of 2,250 m");
        target.AddHeat(60); target.CurrentSpeed = 100 / CombatRules.KmhPerMetrePerSecond;
        check(Near(sim.Signature(target).Total, 1 / 3f * 1.5f * 3), $"running at 100 km/h at shutdown heat multiplies it by 1.5 and 3 ({sim.Signature(target)})");
        target.CurrentSpeed = -50 / CombatRules.KmhPerMetrePerSecond;
        check(Near(sim.Signature(target).Movement, 13 / 12f), "reversing counts its speed like moving forward");
        target.Position = new Vector2(-1000, 0); target.CurrentSpeed = 0; target.AddHeat(-target.Heat); sim.RefreshDetection();
        check(sim.Detected(observer.Side, target.Id) && Near(sim.DetectionRadius(observer, target), open * 2 / 3f), "out of the woods, it is in sight again");
    }

    private static void CheckDetectionDelay(Action<bool, string> check)
    {
        var observer = SensorUnit("observer", "awesome", 5, CombatSide.Friendly, Vector2.Zero);
        var helper = SensorUnit("helper", "awesome", 5, CombatSide.Friendly, new Vector2(0, 600));
        var target = SensorUnit("target", "awesome", 2, CombatSide.Enemy, new Vector2(500, 0));
        foreach (var unit in new[] { observer, helper, target }) unit.Firing = FiringMode.HoldFire;
        var sim = new CombatSimulation([observer, helper, target], 41) { NerveChecksEnabled = false, EnemyAiEnabled = false, Paused = false };
        check(CombatRules.DetectionDelay(observer, target) == 3 && CombatRules.DetectionDelay(target, observer) == 0,
            "the delay is a second per level the target's Sensors beat the observer's, and none the other way");
        check(!sim.Detected(observer.Side, target.Id) && sim.Detected(target.Side, observer.Id), "a better pilot is not seen at once, but sees at once");
        sim.Advance(2.8);
        check(!sim.Detected(observer.Side, target.Id), "not within its delay");
        sim.Advance(.3);
        check(sim.Detected(observer.Side, target.Id) && sim.Contacts(observer.Side)[target.Id].SpottedBy == observer.Id,
            "once its delay has passed, it is seen; of both observers, the closer spotted it");
        observer.Stress = StressLevel.Stressed;
        check(CombatRules.DetectionDelay(observer, target) == 4, "stress lengthens the delay");
        helper.Position = new Vector2(0, -2800); sim.Advance(.1);
        check(sim.Detected(observer.Side, target.Id), "an observer that has seen the target keeps the contact when another loses it");
        observer.Position = new Vector2(-2800, 0); sim.Advance(.1);
        check(!sim.Detected(observer.Side, target.Id), "out of range of every observer, the contact is lost");
        observer.Position = Vector2.Zero; sim.Advance(.1);
        check(!sim.Detected(observer.Side, target.Id), "coming back into range starts the delay again");
        sim.Advance(4.1);
        check(sim.Detected(observer.Side, target.Id), "and it is seen once the delay has passed again");
    }

    private static void CheckCircleUnions(Action<bool, string> check)
    {
        void Boundary(string name, CircleUnion.Circle[] circles, float? expectedLength = null)
        {
            var arcs = CircleUnion.Boundary(circles).ToArray();
            if (expectedLength is { } length)
                check(Math.Abs(arcs.Sum(arc => arc.Radius * (arc.End - arc.Start)) - length) < .0001f,
                    $"{name}: union has the expected exposed perimeter without duplicate strokes");
            var correct = true;
            foreach (var circle in circles)
            for (var sample = 0; sample < 360; sample++)
            {
                var angle = (sample + .37f) * Mathf.Tau / 360;
                var point = circle.Center + Vector2.FromAngle(angle) * circle.Radius;
                var exposed = !circles.Any(other => other != circle && point.DistanceTo(other.Center) < other.Radius - .00001f);
                var drawn = arcs.Any(arc => arc.Center == circle.Center && arc.Radius == circle.Radius && angle >= arc.Start && angle <= arc.End);
                correct &= exposed == drawn;
            }
            check(correct, $"{name}: boundary includes every uncovered arc and excludes covered arcs");
        }
        Boundary("single circle", [new(Vector2.Zero, 1)], Mathf.Tau);
        Boundary("disjoint circles", [new(Vector2.Zero, 1), new(new(3, 0), 1)], 2 * Mathf.Tau);
        Boundary("overlapping circles", [new(Vector2.Zero, 1), new(Vector2.Right, 1)], 8 * Mathf.Pi / 3);
        Boundary("externally tangent circles", [new(Vector2.Zero, 1), new(new(2, 0), 1)], 2 * Mathf.Tau);
        Boundary("contained circles", [new(Vector2.Zero, 2), new(new(.5f, 0), 1)], 2 * Mathf.Tau);
        Boundary("internally tangent circles", [new(Vector2.Zero, 2), new(Vector2.Right, 1)], 2 * Mathf.Tau);
        Boundary("concentric circles", [new(Vector2.Zero, 1), new(Vector2.Zero, 2)], 2 * Mathf.Tau);
        Boundary("coincident circles", [new(Vector2.Zero, 1), new(Vector2.Zero, 1)], Mathf.Tau);
        Boundary("unequal overlapping circles", [new(Vector2.Zero, 2), new(new(2, 0), 1)]);
        CircleUnion.Circle[] ring = Enumerable.Range(0, 3).Select(index => new CircleUnion.Circle(Vector2.FromAngle(index * Mathf.Tau / 3) * 2, 1.8f)).ToArray();
        Boundary("three-circle hole", ring);
        check(CircleUnion.Boundary(ring).Any(arc => (arc.Center + Vector2.FromAngle((arc.Start + arc.End) * .5f) * arc.Radius).Length() < .5f),
            "union preserves the inner boundary of an uncovered hole");
        CircleUnion.Circle[] surrounded = [new(Vector2.Zero, 1), new(Vector2.Right, 1.1f), new(Vector2.Up, 1.1f), new(Vector2.Left, 1.1f), new(Vector2.Down, 1.1f)];
        Boundary("collectively covered circle", surrounded);
        check(CircleUnion.Boundary(surrounded).All(arc => arc.Center != Vector2.Zero), "several circles can cover an entire internal boundary");
        check(!CircleUnion.Boundary([]).Any(), "empty selection has no range boundary");
    }
}
