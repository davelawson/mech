using Godot;

namespace Mech.Tests;

public partial class SmokeTests
{
    private async Task TestCombatLayouts()
    {
        await TestDeploymentPanelLayout();
        await TestPaperdollScrollLayout();
        await TestContactPreviewLayout();
        await TestHeatControls();
        await TestMixedAmmoGauge();
        await TestWeaponTooltip();
        await TestTacticalEnhancements();
    }

    private async Task TestDeploymentPanelLayout()
    {
        var roster = ForceRoster.Create("Deployment layout check",
            new[] { "commando", "enforcer", "jagermech", "cyclops" }.Select(DraftCatalog.Mech), TestPilots.Warriors.Take(4));
        for (var i = 0; i < 3; i++) roster.Assign(roster.Mechs[i].Id, roster.Warriors[i].Id);
        // Show mixed condition states: operational, armor-damaged, and unassigned.
        var save = roster.Snapshot();
        roster = ForceRoster.Restore(save with { Mechs = [save.Mechs[0], save.Mechs[1] with { Locations = [.. save.Mechs[1].Locations
            .Select(item => item.Location == MechLocation.CenterTorso ? item with { Armor = Math.Max(0, item.Armor - 4) } : item)] }, save.Mechs[2], save.Mechs[3]] }, new DateOnly(3025, 1, 1));
        var window = GetWindow();
        var originalSize = window.Size;
        var originalMinimum = window.MinSize;
        var tactical = new CombatScreen { Theme = Ui.CreateTheme(), Size = new Vector2(1440, 900) };
        AddChild(tactical);
        try
        {
            window.MinSize = new Vector2I(900, 500);
            tactical.Open(roster, roster.Mechs[0].Id);
            tactical.MirrorMatchButton.EmitSignal(BaseButton.SignalName.Pressed);
            tactical.ForceChoices[1].ButtonPressed = true;
            tactical.ChooseBiome(Biome.Valley);
            tactical.TerrainSeedInput.Text = "183";
            tactical.TerrainSeedInput.EmitSignal(LineEdit.SignalName.TextChanged, "183");
            string[] VisibleModalText() => tactical.ModalPanel.FindChildren("*", "Label", true, false).OfType<Label>()
                .Where(label => label.IsVisibleInTree()).Select(label => label.Text).ToArray();
            string[] removed = ["MISSION DEPLOYMENT", "SIMULATED DEPLOYMENT", "Starts paused", "BRIEFING", "SIMULATION", "BATTLEFIELD", "SELECT 1–4 BATTLEMECHS", "Click a card to toggle"];
            Check(!VisibleModalText().Any(text => removed.Any(label => text.Contains(label))),
                "simulated deployment panel omits removed headers and hints");
            foreach (var size in new[] { new Vector2I(1440, 900), new Vector2I(900, 500) })
            {
                window.Size = size; tactical.Size = size;
                await Frames(); await Frames();
                var modal = tactical.ModalPanel.GetGlobalRect();
                Check(tactical.GetGlobalRect().Encloses(modal)
                    && !tactical.ModalPanel.FindChildren("*", "ScrollContainer", true, false).OfType<ScrollContainer>().Any(scroll => scroll.IsVisibleInTree())
                    && tactical.ForceChoices.All(choice => modal.Encloses(choice.GetGlobalRect()))
                    && modal.Encloses(tactical.BiomePicker.GetGlobalRect())
                    && modal.Encloses(tactical.TerrainSeedInput.GetGlobalRect())
                    && modal.Encloses(tactical.NewTerrainButton.GetGlobalRect())
                    && modal.Encloses(tactical.BackButton.GetGlobalRect())
                    && modal.Encloses(tactical.LaunchButton.GetGlobalRect()),
                    $"simulated deployment panel fits without scrolling at {size}");
                await Capture($"deployment-sim-{size.X}x{size.Y}");
            }
            roster.Assign(roster.Mechs[3].Id, roster.Warriors[3].Id);
            var offer = MissionGenerator.SimulatedPatrol(new MissionRandom(3025), new Reputation(), roster.LanceMechCount)
                with { Name = "Border watch at Oliver", Employer = Party.Of(Faction.Marik), Opponent = Party.Of(Faction.Liao), SystemId = StarChart.Instance.StartingSystemId };
            tactical.OpenMission(roster, offer, roster.Mechs[0].Id, null);
            tactical.ForceChoices[1].ButtonPressed = true;
            Check(!VisibleModalText().Any(text => removed.Any(label => text.Contains(label))),
                "mission deployment panel omits removed headers and hints");
            foreach (var size in new[] { new Vector2I(1440, 900), new Vector2I(900, 500) })
            {
                window.Size = size; tactical.Size = size;
                await Frames(); await Frames();
                var modal = tactical.ModalPanel.GetGlobalRect();
                Check(tactical.GetGlobalRect().Encloses(modal)
                    && !tactical.ModalPanel.FindChildren("*", "ScrollContainer", true, false).OfType<ScrollContainer>().Any(scroll => scroll.IsVisibleInTree())
                    && tactical.ForceChoices.All(choice => modal.Encloses(choice.GetGlobalRect()))
                    && modal.Encloses(tactical.BiomePicker.GetGlobalRect())
                    && modal.Encloses(tactical.LaunchButton.GetGlobalRect()),
                    $"mission deployment panel fits without scrolling at {size}");
                await Capture($"deployment-mission-{size.X}x{size.Y}");
            }
        }
        finally
        {
            window.MinSize = originalMinimum;
            window.Size = originalSize;
            RemoveChild(tactical); tactical.QueueFree();
            await Frames();
        }
    }

    private async Task TestPaperdollScrollLayout()
    {
        // This small layout reproduced the callback-queue exhaustion at height 355.
        // Run with an external timeout: a layout loop prevents even timers from firing.
        var panel = new PanelContainer { Size = new Vector2(318, 348) };
        panel.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Panel, Ui.Line));
        AddChild(panel);
        try
        {
            var body = RosterUi.Scroll(panel);
            var scroll = body.GetParent<ScrollContainer>();
            var paper = new CombatPaperdoll(); body.AddChild(paper);
            body.AddChild(new Control { CustomMinimumSize = new Vector2(0, 100) });
            var resizes = 0;
            paper.Resized += () => resizes++;
            var heights = Enumerable.Range(348, 22).ToArray();
            foreach (var height in heights.Concat(heights.Reverse()))
            {
                panel.Size = new Vector2(318, height);
                await Frames();
                var size = paper.Size;
                var minimum = paper.CustomMinimumSize;
                var scrollbar = scroll.GetVScrollBar().Visible;
                var settledResizes = resizes;
                await Frames();
                Check(paper.Size == size && paper.CustomMinimumSize == minimum
                    && scroll.GetVScrollBar().Visible == scrollbar && resizes == settledResizes,
                    $"paperdoll and automatic scrollbar settle at panel height {height}");
            }
        }
        finally
        {
            RemoveChild(panel); panel.QueueFree();
            await Frames();
        }
    }

    private async Task TestContactPreviewLayout()
    {
        var roster = ForceRoster.Create("Contact layout check", [DraftCatalog.Mech("atlas")], [TestPilots.Warrior("amir-solano")]);
        roster.Assign(roster.Mechs[0].Id, roster.Warriors[0].Id);
        var window = GetWindow();
        var originalSize = window.Size;
        var originalMinimum = window.MinSize;
        var tactical = new CombatScreen { Theme = Ui.CreateTheme(), Size = new Vector2(1440, 900) };
        AddChild(tactical);
        try
        {
            window.MinSize = new Vector2I(900, 500);
            tactical.Open(roster, roster.Mechs[0].Id);
            tactical.MirrorMatchButton.EmitSignal(BaseButton.SignalName.Pressed);
            tactical.TerrainSeedInput.Text = "183";
            tactical.TerrainSeedInput.EmitSignal(LineEdit.SignalName.TextChanged, "183");
            tactical.ChooseBiome(Biome.Valley);
            tactical.Begin(CombatSimulation.DeployOnTerrain(roster, roster.Mechs.Select(mech => mech.Id), BattlefieldTerrain.Flat)); await Frames();
            var sim = tactical.Simulation!;
            var friendly = sim.Units.Single(unit => unit.Side == CombatSide.Friendly);
            var enemy = sim.Units.Single(unit => unit.Side == CombatSide.Enemy);
            sim.EnemyAiEnabled = false;
            foreach (var unit in sim.Units)
            {
                unit.Firing = FiringMode.HoldFire;
                // Keep this fixture's identification-before-weapons case after the LRM range increase.
                foreach (var weapon in unit.Weapons) weapon.Enabled = weapon.MaximumRange < 1440;
            }
            sim.Paused = false;
            Check(CombatRules.DetectionRadius(friendly, enemy) == 1500 && friendly.Weapons.Where(weapon => weapon.Enabled).All(weapon => weapon.MaximumRange < 1440),
                "contact layout fixture detects a target before any weapon can reach it");

            Vector2 PositionAt(float distance) => Enumerable.Range(0, 96)
                .Select(index => friendly.Position + Vector2.FromAngle(index * Mathf.Tau / 96) * distance)
                .First(point => CombatRules.Clamp(point) == point && sim.Terrain.Passable(point)
                    && sim.Terrain.ClearSight(friendly.Position, point));
            async Task ContactAt(float distance)
            {
                // Standing at heat 15, its signature is exactly ×1.
                enemy.Position = PositionAt(distance); enemy.AddHeat(15 - enemy.Heat);
                sim.RefreshDetection();
                tactical._Process(.15); tactical.Battlefield._Process(.15); await Frames();
            }
            string[] VisibleText() => tactical.FindChildren("*", "Label", true, false).OfType<Label>()
                .Where(label => label.IsVisibleInTree()).Select(label => label.Text).ToArray();

            string[] SidebarText() => tactical.Sidebar.FindChildren("*", "Label", true, false).OfType<Label>()
                .Where(label => label.IsVisibleInTree()).Select(label => label.Text).ToArray();

            foreach (var size in new[] { new Vector2I(900, 500), new Vector2I(1440, 900) })
            {
                window.Size = size; tactical.Size = size;
                await Frames();
                for (var cycle = 0; cycle < 3; cycle++)
                {
                    await ContactAt(1800);
                    Check(!sim.Detected(friendly.Side, enemy.Id) && VisibleText().Any(text => text.Contains("No contact")),
                        $"lost contact clears the ordinary preview at {size}, cycle {cycle}");
                    await ContactAt(1440);
                    Check(sim.Detected(friendly.Side, enemy.Id) && !sim.DetailsVisible(friendly.Side, enemy.Id)
                        && VisibleText().Any(text => text.Contains("Aim preview: Atlas")),
                        $"identification outside weapon range updates the ordinary preview at {size}, cycle {cycle}");
                    await ContactAt(720);
                    Check(sim.DetailsVisible(friendly.Side, enemy.Id) && tactical.Paperdoll.Unit == friendly
                        && tactical.Battlefield.InspectedEnemy is null,
                        $"close detection keeps the friendly sidebar without enemy inspection at {size}, cycle {cycle}");
                }
                await ContactAt(1440);
                await Capture($"combat-contact-preview-{size.X}x{size.Y}");

                // Exercise information masking through the same UI refresh, without desktop input.
                // Production keyboard/mouse focus guards remain enabled.
                await ContactAt(720);
                tactical.Battlefield.InspectedEnemy = enemy.Id;
                tactical.SelectUnits([friendly.Id], false);
                Check(tactical.Paperdoll.Unit == enemy && !tactical.PilotRow.IsVisibleInTree()
                    && VisibleText().Any(text => text.StartsWith($"OPPOSITION · {enemy.Spec.Tonnage}t"))
                    && !VisibleText().Any(text => text.Contains("Cooling ")),
                    $"detailed inspection shows live condition without the pilot block at {size}");
                Check(SidebarText().Any(text => text.Contains("KNOWN WEAPONS") && enemy.Weapons.All(weapon => text.Contains(weapon.Spec.Name))
                    && text.Contains($"{friendly.Warrior.Callsign} · 720 m · ")), $"detailed inspection lists the enemy's weapons and the selection's best shot at {size}: {string.Join(" / ", SidebarText())}");
                await Capture($"combat-contact-details-{size.X}x{size.Y}");
                tactical.Battlefield.InspectedEnemy = null; tactical.SelectUnits([friendly.Id], false); await Frames();
                var sidebarPanel = tactical.Paperdoll.GetParent().GetParent<Control>();
                Check(tactical.GetGlobalRect().Encloses(sidebarPanel.GetGlobalRect()) && sidebarPanel.GetGlobalRect().Encloses(tactical.Paperdoll.GetGlobalRect()),
                    $"the padded sidebar, its wrapping buttons and the doll fit the window at {size}: panel {sidebarPanel.GetGlobalRect()}");
                tactical.Battlefield.InspectedEnemy = enemy.Id; tactical.SelectUnits([friendly.Id], false); await Frames();
                await ContactAt(1440);
                Check(tactical.Paperdoll.Unit is null && !SidebarText().Any(text => text.Contains("Heat ") || text.Contains("KNOWN WEAPONS"))
                    && SidebarText().Any(text => text.StartsWith("YOUR BEST SHOTS")), $"model-only inspection clears detailed readouts including heat at {size}");
                await Capture($"combat-contact-model-{size.X}x{size.Y}");
                await ContactAt(1800);
                Check(tactical.Battlefield.InspectedEnemy is null && tactical.Paperdoll.Unit == friendly,
                    $"lost inspection restores the friendly sidebar at {size}");
                tactical.SelectUnits([], false);
                Check(tactical.Paperdoll.Unit is null, $"clearing selection removes the stale paperdoll at {size}");
                tactical.SelectUnits([friendly.Id], false);
                Check(sim.Units.All(unit => unit.ShotsFired == 0) && sim.Outcome == CombatOutcome.Ongoing,
                    $"layout transitions remain responsive without firing at {size}");
            }
        }
        finally
        {
            RemoveChild(tactical); tactical.QueueFree();
            window.MinSize = originalMinimum; window.Size = originalSize;
            await Frames();
        }
    }
}
