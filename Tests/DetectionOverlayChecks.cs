using Godot;

namespace Mech.Tests;

public partial class SmokeTests
{
    private async Task TestDetectionOverlay()
    {
        var warriors = new[] { TestPilots.Warriors.First(warrior => warrior.Sensors == 6) }
            .Concat(TestPilots.Warriors.Where(warrior => warrior.Sensors == 2).Take(2)).ToArray();
        var roster = ForceRoster.Create("Range checks", Enumerable.Repeat(DraftCatalog.Mech("locust"), 3), warriors);
        for (var i = 0; i < 3; i++) roster.Assign(roster.Mechs[i].Id, roster.Warriors[i].Id);
        var sim = CombatSimulation.DeployOnTerrain(roster, roster.Mechs.Select(unit => unit.Id), BattlefieldTerrain.Flat);
        var friends = sim.Units.Where(unit => unit.Side == CombatSide.Friendly).ToArray();
        for (var i = 0; i < friends.Length; i++) friends[i].Position = new(i * 600, 0);
        // Standing at heat 15, the enemy's signature is exactly ×1.
        var enemy = sim.Units.First(unit => unit.Side == CombatSide.Enemy); enemy.Position = new(150, 0); enemy.AddHeat(15);
        sim.RefreshDetection();
        var field = new CombatViewport { Size = new(900, 650) };
        AddChild(field);
        try
        {
            field.Display(sim); field.Selection = [friends[0].Id, friends[1].Id]; await Frames();
            Check(field.DetectionRanges.Select(range => range.Observer).SequenceEqual(friends.Take(2))
                && field.DetectionRanges.Select(range => range.Identification).SequenceEqual([1500f, 3000f])
                && field.DetectionRanges.All(range => range.Detail is null),
                "generic group overlay includes each selected active friendly with its own sensor radius");
            Check(field.SensorRangeText == "Selected mechs · 100t: identify 1500–3000 m (blue) · 20–100t: 750–3000 m",
                "generic group readout distinguishes contributor ranges from the target-mass span");
            await Capture("combat-range-union");
            field.InspectedEnemy = enemy.Id; await Frames();
            Check(field.DetectionRanges.Select(range => range.Identification).SequenceEqual([750f, 1500f])
                && field.DetectionRanges.Select(range => range.Detail).SequenceEqual([(float?)375f, 750f])
                && field.SensorRangeText.Contains("identify 750–1500 m (blue) · status 375–750 m (gold)"),
                "target-specific group readout reports separate identification and status minimum–maximum ranges");
            await Capture("combat-range-union-inspection");
            static bool Near(IEnumerable<float> ranges, params float[] expected) => ranges.Zip(expected).All(pair => Math.Abs(pair.First - pair.Second) < .01f);
            enemy.AddHeat(30 - enemy.Heat); sim.RefreshDetection();
            Check(Near(field.DetectionRanges.Select(range => range.Identification), 1000, 2000),
                "a detailed contact's rings count its whole signature: standing at heat 30, ×⅔ × 2");
            enemy.Position = new(-1100, 0); sim.RefreshDetection();
            Check(sim.Detected(CombatSide.Friendly, enemy.Id) && !sim.DetailsVisible(CombatSide.Friendly, enemy.Id)
                && Near(field.DetectionRanges.Select(range => range.Identification), 500, 1000),
                "an identified contact's rings count only the movement it can be seen making");
            enemy.Position = new(150, 0); enemy.AddHeat(15 - enemy.Heat); sim.RefreshDetection();
            field.Selection = [friends[1].Id, friends[0].Id];
            Check(field.DetectionRanges.Select(range => range.Identification).Order().SequenceEqual([750f, 1500f]),
                "changing selection order preserves the group's coverage");
            foreach (var location in new[] { MechLocation.LeftLeg, MechLocation.RightLeg })
                friends[1].ApplyDamage(location, friends[1].Locations[location].Armor + friends[1].Locations[location].Structure);
            field.Selection = [friends[1].Id, friends[0].Id]; await Frames();
            Check(field.DetectionRanges is [{ Observer: var observer, Identification: 750f, Detail: 375f }] && observer == friends[0]
                && field.SensorRangeText.StartsWith(friends[0].Warrior.Callsign),
                "disabled selections are excluded and one active contributor keeps the single-mech readout");
            friends[0].ApplyDamage(MechLocation.CenterTorso, 10000); await Frames();
            Check(field.DetectionRanges.Count == 0 && field.SensorRangeText == "",
                "destroyed and disabled selections produce no overlay despite an unselected active observer");
            field.Selection = []; Check(field.DetectionRanges.Count == 0, "empty selection produces no overlay");
            field.Selection = [friends[2].Id]; field.InspectedEnemy = null;
            Check(field.DetectionRanges is [{ Identification: 3000f, Detail: null }] && field.SensorRangeText.Contains("circle: 100t"),
                "single-mech generic readout retains its existing form");
            field.InspectedEnemy = enemy.Id; enemy.Position = new(-2700, -2700); sim.RefreshDetection(); field._Process(0);
            Check(field.DetectionRanges is [{ Identification: 3000f, Detail: null }] && field.SensorRangeText.Contains("circle: 100t"),
                "losing the inspected contact restores generic identification ranges");
            Check(field.WeaponRangeCircles.Count == 0 && field.FiringArcWedges.Count == 0, "sensor mode draws no weapon overlays");
            field.Overlay = RangeOverlay.WeaponRanges; await Frames();
            Check(field.DetectionRanges.Count == 0 && field.FiringArcWedges.Count == 0
                && field.WeaponRangeCircles.Select(circle => (circle.Unit, circle.Range))
                    .SequenceEqual(CombatRules.WeaponRangeCircles(friends[2]).Select(circle => (friends[2], circle.Range))),
                "weapon range mode replaces the sensor rings with the selection's weapon circles");
            field.Overlay = RangeOverlay.FiringArcs; await Frames();
            Check(field.WeaponRangeCircles.Count == 0 && field.FiringArcWedges.Count == CombatRules.FiringArcWedges(friends[2]).Count
                && field.FiringArcWedges.Count > 0, "firing arc mode draws the selection's wedges");
            // The sight field behind the fill is worked out off the main thread.
            for (var frame = 0; frame < 120 && !field.ArcFills.Any(fill => fill.Ready); frame++) await Frames();
            Check(field.ArcFills.SequenceEqual([(friends[2].Id, true, field.FiringArcWedges.Count)]),
                "firing arc mode fills each selected mech's wedges once its sight field is ready");
            await Capture("combat-firing-arc-fill");
            field.Selection = [friends[0].Id, friends[2].Id]; await Frames();
            Check(field.FiringArcWedges.All(wedge => wedge.Unit == friends[2]), "disabled and destroyed selections draw no wedges");
            Check(field.ArcFills.Select(fill => fill.UnitId).SequenceEqual([friends[2].Id]), "disabled and destroyed selections get no fill");
            field.Overlay = RangeOverlay.Sensors; await Frames();
            Check(field.ArcFills.Count == 0, "leaving firing arc mode removes the fills");
        }
        finally { field.QueueFree(); await Frames(); }
    }
}
