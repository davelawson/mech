using Godot;

namespace Mech.Tests;

internal static partial class CombatChecks
{
    private static void CheckSystemsOfficer(Action<bool, string> check)
    {
        var specialist = new Officer("specialist", "Mara Vale", "mara-vale", OfficerPost.Systems, Officer.Pool(OfficerPost.Systems));
        var roster = Roster(2, "griffin");
        roster.Appoint(specialist);
        var ids = roster.Mechs.Select(item => item.Id).ToArray();
        var sim = Deploy(roster, ids);
        var friendly = Friendly(sim); var enemy = Enemy(sim);
        var skills = new SystemsSkills(true, true, true, true, true);
        void CheckSides(CombatSimulation battle) =>
            check(battle.Units.All(unit => unit.Systems == (unit.Side == CombatSide.Friendly ? skills : default)),
                "the company alone receives the Systems officer's skills on every deployment");
        CheckSides(sim);
        foreach (var offer in new[] { MissionGenerator.SimulatedPatrol(new MissionRandom(17), new Reputation()), TakeAndHoldChecks.Offer(),
            TakeAndHoldChecks.Offer() with { Kind = MissionKind.Raid } })
            CheckSides(CombatSimulation.DeployMissionOnTerrain(roster, ids, offer, 1, 4242, Biome.Grassland, terrain: BattlefieldTerrain.Flat));

        roster.DismissOfficer(specialist.Id);
        check(Deploy(roster, ids).Units.All(unit => unit.Systems == default) && friendly.Systems == skills,
            "dismissal affects future deployments without altering a battle already launched");
        roster.Appoint(specialist with { Expertise = ["Cold Start"] });
        check(Friendly(Deploy(roster, ids)).Systems == new SystemsSkills(false, true, false, false, false),
            "a single-skill officer grants only the listed bonus");

        // Two matching observers in each direction, all outside detailed range.
        var second = sim.Unit(ids[1]);
        friendly.Position = Vector2.Zero; second.Position = new(0, 70);
        enemy.Position = new(sim.DetectionRadius(friendly, enemy) * .75f, 0);
        sim.Unit("enemy-2").Position = enemy.Position + new Vector2(0, 70);
        sim.RefreshDetection();
        check(sim.DetailsVisible(CombatSide.Friendly, enemy.Id) && sim.Detected(CombatSide.Enemy, friendly.Id)
            && !sim.DetailsVisible(CombatSide.Enemy, friendly.Id), "Sensor Fusion upgrades two independent identifications only for the company");
        second.Position = new(-2000, 0); sim.RefreshDetection();
        check(sim.Detected(CombatSide.Friendly, enemy.Id) && !sim.DetailsVisible(CombatSide.Friendly, enemy.Id),
            "losing one observer immediately removes fused details");

        var baseRate = enemy.CoolingRate;
        foreach (var (heat, rate) in new[] { (0, 1.1), (20, 1.15), (40, 1.2), (60, 1.2) })
        {
            friendly.AddHeat(heat - friendly.Heat);
            check(Math.Abs(friendly.CoolingRate - baseRate * rate) < .00001, $"Thermodynamics at heat {heat}");
        }
        enemy.AddHeat(60); friendly.AddHeat(-30); enemy.AddHeat(-30);
        check(friendly.Shutdown && enemy.Shutdown, "Cold Start still requires cooling below 30");
        friendly.AdvanceHeat(.05); enemy.AdvanceHeat(.05);
        check(!friendly.Shutdown && enemy.Shutdown && friendly.Heat < enemy.Heat && friendly.HeatBand == "Warm",
            "Cold Start restarts warm and Thermodynamics removes extra heat");

        sim.PilotingRollOverride = () => 2;
        var brake = sim.RecordKnockdownDamage(second, 111);
        check(brake is { JumpBraked: true, Fell: false } && brake.Text.Contains("Jump Braking") && !second.Prone
            && second.Heat == 3 && second.JumpRecharge == 10 && second.Use.FootingKept == 0, "ready jets arrest a failed check without awarding pilot credit");
        check(sim.RecordKnockdownDamage(second, 1) is null && sim.RecordKnockdownDamage(second, 111) is { Fell: true }
            && second.Prone && second.Heat == 3, "braking clears the damage window and cannot repeat while charging");
        foreach (var jet in friendly.Spec.Components.Where(part => part.Kind == ComponentKind.JumpJet)) Hit(friendly, jet.Id);
        check(friendly.EffectiveJumpMp == 0 && sim.RecordKnockdownDamage(friendly, 111) is { Fell: true }, "lost jets cannot brake a fall");

        var arm = friendly.Locations[MechLocation.LeftArm]; var torso = friendly.Locations[MechLocation.LeftTorso];
        var armour = torso.Armor;
        friendly.ApplyDamage(MechLocation.LeftArm, arm.Armor + arm.Structure + 10);
        check(arm.Structure == 0 && torso.Armor == armour, "Damage Isolation stops overflow on the hit that destroys an arm");
        friendly.ApplyDamage(MechLocation.LeftArm, 10);
        check(torso.Armor == armour - 10, "later hits to the missing arm transfer normally");
        var center = friendly.Locations[MechLocation.CenterTorso]; armour = center.Armor;
        friendly.ApplyInternalDamage(MechLocation.RightLeg, 10000);
        check(!friendly.Intact(MechLocation.RightLeg) && center.Armor == armour, "Damage Isolation covers an explosion that destroys a leg");
        friendly.ApplyDamage(MechLocation.LeftTorso, torso.Armor + torso.Structure + 10);
        check(center.Armor == armour - 10, "torso overflow is unaffected");
    }
}
