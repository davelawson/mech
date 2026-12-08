using Godot;

namespace Mech.Tests;

public partial class SmokeTests
{
    /// <summary>The tactical HUD: a full-window battlefield under translucent overlays, card clicks that carry the camera,
    /// enemy contact cards, the details panel hidden with nothing selected, the objective and fading notices.</summary>
    private async Task TestCombatHud()
    {
        var roster = ForceRoster.Create("HUD check", [DraftCatalog.Mech("locust"), DraftCatalog.Mech("griffin")], TestPilots.Warriors.Take(2));
        for (var i = 0; i < 2; i++) roster.Assign(roster.Mechs[i].Id, roster.Warriors[i].Id);
        var tactical = new CombatScreen { Theme = Ui.CreateTheme(), Size = new Vector2(1440, 900) };
        AddChild(tactical);
        try
        {
            tactical.Open(roster, roster.Mechs[0].Id);
            tactical.MirrorMatchButton.EmitSignal(BaseButton.SignalName.Pressed);
            foreach (var choice in tactical.ForceChoices) choice.ButtonPressed = true;
            tactical.Begin(CombatSimulation.DeployOnTerrain(roster, roster.Mechs.Select(mech => mech.Id), BattlefieldTerrain.Flat)); await Frames();
            var sim = tactical.Simulation!; sim.Paused = true; sim.NerveChecksEnabled = false;
            foreach (var unit in sim.Units) unit.Firing = FiringMode.HoldFire;
            var friends = sim.Units.Where(unit => unit.Side == CombatSide.Friendly).ToArray();
            var enemy = sim.Units.First(unit => unit.Side == CombatSide.Enemy);
            var field = tactical.Battlefield; var cards = tactical.UnitButtons;
            tactical._Process(.15); tactical.Battlefield._Process(.15); await Frames();

            Check(field.GetGlobalRect().IsEqualApprox(tactical.GetGlobalRect()), $"the battlefield fills the window: {field.GetGlobalRect()}");
            bool Centred(Vector2 point) => field.ScreenPoint(point).DistanceTo(field.ViewCenter) < 2;
            float Alpha(Control control) => control.GetThemeStylebox("normal") is StyleBoxFlat box ? box.BgColor.A : 1;
            Check(CombatScreen.HudFill.A < 1 && Alpha(tactical.PlayButton) < 1 && tactical.PauseButton.GetParent().GetParent().GetParent<Control>().GetThemeStylebox("panel") is StyleBoxFlat { BgColor.A: < 1 } && cards.All(card => Alpha(card) < 1),
                "the time controls and mech cards are translucent");
            Check(tactical.ObjectiveLabel.Visible && tactical.ObjectiveLabel.Text == "Defeat the opposing force.", $"the objective floats at the top left: {tactical.ObjectiveLabel.Text}");

            tactical.SelectUnits([], false); tactical._Process(.15); tactical.Battlefield._Process(.15); await Frames();
            Check(!tactical.Sidebar.Visible, "with nothing selected the details panel is hidden");
            await Capture("combat-hud-nothing-selected");
            await Click(cards[0]);
            Check(tactical.Selected.SequenceEqual([friends[0].Id]) && tactical.Sidebar.Visible && !field.Gliding,
                "a card click selects its mech and shows the details panel without moving the camera");
            var size = field.Camera.Size;
            await Click(cards[0]);
            Check(field.Gliding && tactical.Selected.SequenceEqual([friends[0].Id]), "clicking the card of the only selected mech carries the camera to it");
            tactical._Process(CombatViewport.FocusSeconds + .2); tactical.Battlefield._Process(CombatViewport.FocusSeconds + .2); await Frames();
            Check(!field.Gliding && Centred(friends[0].Position) && field.Camera.Size == size,
                $"the camera brings the mech to the middle of the uncovered view with its zoom unchanged: {field.ScreenPoint(friends[0].Position)} vs {field.ViewCenter}");
            Check(field.ViewCenter.X < field.Size.X / 2 - 100 && field.SafeArea.End.X <= tactical.Sidebar.Position.X && field.SafeArea.End.Y <= cards[0].GetGlobalRect().Position.Y,
                $"the uncovered view stops at the details panel and the cards: {field.SafeArea}");
            tactical.SelectUnits([.. friends.Select(unit => unit.Id)], false);
            await Click(cards[1]);
            Check(tactical.Selected.SequenceEqual([friends[1].Id]) && !field.Gliding, "with a group selected a card click only selects its mech");

            Check(tactical.ContactButtons.Count == 0, "no contact cards before anything is detected");
            enemy.Position = friends[0].Position + new Vector2(0, -250); sim.RefreshDetection(); tactical._Process(.15); tactical.Battlefield._Process(.15); await Frames();
            var contact = tactical.ContactButtons.SingleOrDefault();
            Check(contact is not null && tactical.ContactIds[0] == enemy.Id && contact.GetChildren().OfType<Label>().First().Text == enemy.Spec.Chassis
                && contact.GetGlobalRect().Position.DistanceTo(tactical.GlobalPosition + new Vector2(8, 8)) < 1 && Alpha(contact) < 1,
                "a detected enemy gets a translucent card at the top left, named by its chassis");
            Check(tactical.ObjectiveLabel.GetGlobalRect().Position.Y > contact!.GetGlobalRect().End.Y, "the objective sits below the contact cards");
            Check(tactical.ContactRanges[0].Text == $"{friends[1].Position.DistanceTo(enemy.Position):0} m · {enemy.Spec.Tonnage}t" && !tactical.ContactMarks[0].Visible,
                $"the contact card gives the range from the selected mech and the tonnage: {tactical.ContactRanges[0].Text}");
            sim.SetPriority([friends[1].Id], enemy.Id); tactical._Process(.15); tactical.Battlefield._Process(.15); await Frames();
            Check(tactical.ContactMarks[0].Visible && tactical.ClearPriorityButton.IsVisibleInTree(), "a priority target's card is marked, and the details panel offers to clear it");
            await Capture("combat-hud-contact");
            tactical.ClearPriorityButton.EmitSignal(BaseButton.SignalName.Pressed); tactical._Process(.15); tactical.Battlefield._Process(.15); await Frames();
            Check(friends[1].PriorityTarget is null && !tactical.ContactMarks[0].Visible && !tactical.ClearPriorityButton.IsVisibleInTree(), "clearing it removes the mark and the row");
            var selected = tactical.Selected.ToArray();
            await Click(contact);
            Check(field.InspectedEnemy == enemy.Id && tactical.Selected.SequenceEqual(selected) && field.Gliding,
                "clicking a contact card inspects it, keeps the selection and carries the camera to it");
            tactical._Process(CombatViewport.FocusSeconds + .2); tactical.Battlefield._Process(CombatViewport.FocusSeconds + .2); await Frames();
            Check(Centred(enemy.Position), "the camera arrives at the contact");
            var seen = enemy.Position;
            // The far corner from the company, well beyond its sensors.
            enemy.Position = new Vector2(-Math.Sign(friends[0].Position.X), -Math.Sign(friends[0].Position.Y)) * (CombatRules.ArenaHalfSize - 100); sim.RefreshDetection(); tactical._Process(.15); tactical.Battlefield._Process(.15); await Frames();
            Check(tactical.ContactButtons.Count == 1 && contact.Modulate.A < 1 && field.InspectedEnemy is null, $"a lost contact keeps its card, dimmed: {tactical.ContactButtons.Count} cards, alpha {contact.Modulate.A}, inspected {field.InspectedEnemy}, detected {sim.Detected(CombatSide.Friendly, enemy.Id)}, friend {friends[0].Position}");
            await Click(contact); tactical._Process(CombatViewport.FocusSeconds + .2); tactical.Battlefield._Process(CombatViewport.FocusSeconds + .2); await Frames();
            Check(Centred(seen) && field.InspectedEnemy is null, "a lost contact's card carries the camera to where it was last seen");

            tactical.SelectUnits([friends[0].Id], false); tactical.ToggleJump(); await Frames();
            Check(tactical.Notice?.StartsWith("Cannot jump") == true && tactical.NoticeStrip.Visible
                && tactical.NoticeLabel.GetThemeColor("font_color").R > .8f && tactical.NoticeLabel.GetThemeColor("font_color").G < .5f
                && tactical.NoticeStrip.GetGlobalRect().Position.Y > tactical.PauseButton.GetGlobalRect().End.Y,
                $"a refused jump shows a red notice below the time panel: {tactical.Notice}");
            await Capture("combat-hud-notice");
            tactical._Process(CombatScreen.NoticeSeconds + .3); tactical.Battlefield._Process(CombatScreen.NoticeSeconds + .3); await Frames();
            Check(tactical.Notice is null && !tactical.NoticeStrip.Visible, "the notice fades after a few seconds");
        }
        finally { RemoveChild(tactical); tactical.QueueFree(); await Frames(); }
        await TestAlertFeed();
        await TestBattlefieldMarks();
    }

    /// <summary>The alert feed: what raises a line, the card that flashes, the click that carries the camera, fading, and auto-pause.</summary>
    private async Task TestAlertFeed()
    {
        var roster = ForceRoster.Create("Alert check", [DraftCatalog.Mech("griffin"), DraftCatalog.Mech("griffin")], TestPilots.Warriors.Take(2));
        for (var i = 0; i < 2; i++) roster.Assign(roster.Mechs[i].Id, roster.Warriors[i].Id);
        var tactical = new CombatScreen { Theme = Ui.CreateTheme(), Size = new Vector2(1440, 900) };
        AddChild(tactical);
        try
        {
            tactical.Open(roster, roster.Mechs[0].Id);
            tactical.MirrorMatchButton.EmitSignal(BaseButton.SignalName.Pressed);
            foreach (var choice in tactical.ForceChoices) choice.ButtonPressed = true;
            tactical.Begin(CombatSimulation.DeployOnTerrain(roster, roster.Mechs.Select(mech => mech.Id), BattlefieldTerrain.Flat)); await Frames();
            var sim = tactical.Simulation!; sim.Paused = true; sim.NerveChecksEnabled = false; sim.EnemyAiEnabled = false;
            foreach (var unit in sim.Units) unit.Firing = FiringMode.HoldFire;
            var friends = sim.Units.Where(unit => unit.Side == CombatSide.Friendly).ToArray(); var field = tactical.Battlefield;
            var enemy = sim.Units.First(unit => unit.Side == CombatSide.Enemy); var feed = tactical.AlertFeed;
            tactical._Process(.15); tactical.Battlefield._Process(.15); await Frames();
            Check(feed.Alerts.Count == 0, $"a battle opens with no alerts: {string.Join(", ", feed.Alerts)}");
            enemy.Position = friends[0].Position + new Vector2(0, -250); sim.RefreshDetection(); tactical._Process(.25); tactical.Battlefield._Process(.25); await Frames();
            Check(feed.Alerts is [{ Kind: AlertKind.Contact } contact] && contact.Text == $"New contact: {enemy.Spec.Chassis}" && contact.UnitId == enemy.Id,
                $"a new contact raises an alert: {string.Join(", ", feed.Alerts)}");
            var spotter = sim.Unit(sim.Contacts(CombatSide.Friendly)[enemy.Id].SpottedBy!);
            Check(feed.Alerts[0].Voice == PilotVoices.Find(spotter.Warrior.Voice)!.Clip(PilotVoices.Spotted(enemy.Spec.WeightClass)),
                $"the MechWarrior who spotted it calls it in ({feed.Alerts[0].Voice})");
            Check(feed.GetGlobalRect().End.X <= tactical.Sidebar.GetGlobalRect().Position.X && feed.GetGlobalRect().Position.X >= tactical.PauseButton.GetParent().GetParent().GetParent<Control>().GetGlobalRect().End.X,
                $"the feed sits between the time panel and the details panel: {feed.GetGlobalRect()}");
            friends[1].ApplyDamage(MechLocation.LeftArm, friends[1].Locations[MechLocation.LeftArm].Armor + friends[1].Locations[MechLocation.LeftArm].Structure); tactical._Process(.25); tactical.Battlefield._Process(.25); await Frames();
            Check(feed.Alerts[0] is { Kind: AlertKind.Crippled, Level: AlertLevel.Critical } lost && lost.Text == $"{friends[1].Warrior.Callsign} lost the left arm"
                && tactical.CardFlashing(friends[1].Id) && !tactical.CardFlashing(friends[0].Id), $"a lost location raises an urgent alert and flashes that mech's card: {feed.Alerts[0]}");
            Check(feed.Alerts[0].Voice == PilotVoices.Clip(friends[1], "suffered-component-loss"), $"and its MechWarrior reports it ({feed.Alerts[0].Voice})");
            await Capture("combat-alerts");
            await Click(feed.Buttons[0]); tactical._Process(CombatViewport.FocusSeconds + .2); tactical.Battlefield._Process(CombatViewport.FocusSeconds + .2); await Frames();
            Check(field.ScreenPoint(friends[1].Position).DistanceTo(field.ViewCenter) < 2, "clicking an alert carries the camera to its mech");
            tactical._Process(3.2); tactical.Battlefield._Process(3.2); await Frames();
            Check(!tactical.CardFlashing(friends[1].Id) && feed.Alerts.Count == 2, "the card stops flashing while the line stays");
            feed.Advance(CombatAlertFeed.Seconds); await Frames();
            Check(feed.Alerts.All(alert => alert.Level == AlertLevel.Critical), "ordinary lines fade before urgent ones");
            feed.Advance(CombatAlertFeed.CriticalSeconds); await Frames();
            Check(feed.Alerts.Count == 0 && feed.Buttons.Count == 0, "and then those fade too");

            // Auto-pause: off by default, then for a panicking pilot of the player's own.
            sim.Paused = false; friends[0].Stress = StressLevel.Panicked; tactical._Process(.25); tactical.Battlefield._Process(.25); await Frames();
            Check(!sim.Paused && feed.Alerts.Any(alert => alert.Kind == AlertKind.Panicked), "a panicking pilot raises an alert without pausing by default");
            friends[0].Stress = StressLevel.Calm; tactical._Process(.25); tactical.Battlefield._Process(.25); await Frames();
            tactical.Options.PauseOnPanic = true; friends[0].Stress = StressLevel.Panicked; tactical._Process(.25); tactical.Battlefield._Process(.25); await Frames();
            Check(sim.Paused && tactical.TimeMode == "Pause", "with the option on, it pauses the battle");
            friends[0].AddHeat(45); tactical._Process(.25); tactical.Battlefield._Process(.25); await Frames();
            Check(feed.Alerts.Any(alert => alert.Kind == AlertKind.Overheating && alert.UnitId == friends[0].Id), "an overheating mech is named");
            sim.Paused = false; tactical._Process(.1); tactical.Battlefield._Process(.1); await Frames();
            Check(tactical.CardFlashing(friends[0].Id), "and its card flashes with the alarm");
        }
        finally { RemoveChild(tactical); tactical.QueueFree(); await Frames(); }
    }

    /// <summary>Marks on the battlefield: condition bars, labels that keep clear of one another, icons once zoomed out, edge markers, the shot
    /// preview, zoom about the pointer, and the minimap.</summary>
    private async Task TestBattlefieldMarks()
    {
        var roster = ForceRoster.Create("Marks check", [DraftCatalog.Mech("griffin"), DraftCatalog.Mech("griffin")], TestPilots.Warriors.Take(2));
        for (var i = 0; i < 2; i++) roster.Assign(roster.Mechs[i].Id, roster.Warriors[i].Id);
        var sim = CombatSimulation.DeployOnTerrain(roster, roster.Mechs.Select(unit => unit.Id), BattlefieldTerrain.Flat);
        var friends = sim.Units.Where(unit => unit.Side == CombatSide.Friendly).ToArray(); var enemy = sim.Units.First(unit => unit.Side == CombatSide.Enemy);
        friends[0].Position = Vector2.Zero; friends[1].Position = new(12, 4); enemy.Position = new(0, -300); sim.RefreshDetection();
        var field = new CombatViewport { Size = new(1000, 700) }; var map = new CombatMinimap { Battlefield = field, Position = new(1010, 0), Size = new(180, 180) };
        AddChild(field); AddChild(map);
        try
        {
            field.Display(sim); map.Display(sim); field.Selection = [friends[0].Id]; field.CentreOn(Vector2.Zero); await Frames(); await Frames();
            Check(field.Labels.Count == 3 && field.Labels.All(label => label.Condition) && field.Labels.Count(label => label.Heat) == 2,
                $"every mech whose condition is known carries a condition bar, and friendlies a heat bar: {string.Join(", ", field.Labels.Select(label => label.Text))}");
            var pairs = field.Labels.SelectMany(a => field.Labels.Where(b => b != a).Select(b => a.Rect.Intersects(b.Rect)));
            Check(!pairs.Any(overlap => overlap), $"labels of mechs standing together do not overlap: {string.Join("; ", field.Labels.Select(label => label.Rect))}");
            enemy.Position = new(0, -CombatRules.DetectionRadius(friends[0], enemy) * .75f); sim.RefreshDetection(); await Frames(); await Frames();
            Check(!sim.DetailsVisible(CombatSide.Friendly, enemy.Id) && field.Labels.Single(label => label.Unit == enemy).Condition == false, "an enemy's condition stays hidden until its details are known");
            var plain = field.Labels.Single(label => label.Unit == friends[0]).Size.Y;
            friends[0].SpeedEvasiveness = 2.2; friends[0].JankEvasiveness = .4; enemy.SpeedEvasiveness = 1.6; enemy.JankEvasiveness = 2.5; await Frames();
            var (own, theirs) = (field.Labels.Single(label => label.Unit == friends[0]), field.Labels.Single(label => label.Unit == enemy));
            Check(own is { SpeedIcons: 2, JankIcons: 0 } && theirs is { SpeedIcons: 2, JankIcons: 3 } && field.Labels.Single(label => label.Unit == friends[1]) is { SpeedIcons: 0, JankIcons: 0 },
                $"each mech's label shows a speed and a jank icon per whole point of evasiveness, an enemy's even before its details are known: {own.SpeedIcons}/{own.JankIcons}, {theirs.SpeedIcons}/{theirs.JankIcons}");
            Check(own.Size.Y == plain + CombatViewport.EvasivenessIconSize + 2, $"the icon row sits beneath the label's bars: {plain} → {own.Size.Y}");
            friends[0].SpeedEvasiveness = friends[0].JankEvasiveness = enemy.SpeedEvasiveness = enemy.JankEvasiveness = 0;
            Check(CombatViewport.ConditionBarColor(friends[0]) == CombatPaperdoll.Healthy && friends[0].ConditionFraction == 1 && friends[0].VitalFraction == 1, "an untouched mech's bar is full and green");
            friends[0].ApplyDamage(MechLocation.CenterTorso, friends[0].Locations[MechLocation.CenterTorso].Armor + 5);
            Check(friends[0].ConditionFraction < 1 && CombatViewport.ConditionBarColor(friends[0]) != CombatPaperdoll.Healthy, "a holed center torso colours the bar even while the rest is whole");

            Check(!field.IconsShown && field.EdgeMarkers.Count == 1 - (new Rect2(Vector2.Zero, field.Size).HasPoint(field.ScreenPoint(enemy.Position)) ? 1 : 0), "mechs on screen need no icons or markers");
            enemy.Position = new(0, -300); sim.RefreshDetection();
            field.CentreOn(new Vector2(0, 2400)); await Frames();
            Check(field.EdgeMarkers.Count == 3 && field.EdgeMarkers.All(marker => field.SafeArea.HasPoint(marker.At) && marker.Direction.Y < 0),
                $"mechs off the top of the view are marked at its edge: {string.Join("; ", field.EdgeMarkers.Select(marker => marker.At))}");
            field.Camera.Size = 6600; field.CentreOn(Vector2.Zero); await Frames();
            Check(field.IconsShown, "a distant view draws icons");
            var beside = field.ScreenPoint(enemy.Position) + new Vector2(7, 0);
            Check(field.PickMech(beside) == enemy && field.PickMech(field.ScreenPoint(new Vector2(1500, 0))) is null, "an icon is clickable across its whole size, and only there");
            await Capture("combat-icons");

            field.Camera.Size = 3000; field.CentreOn(Vector2.Zero); await Frames();
            var at = new Vector2(300, 250); var under = field.GroundPoint(at);
            field._GuiInput(new InputEventMouseButton { Position = at, ButtonIndex = Godot.MouseButton.WheelUp, Pressed = true }); await Frames();
            Check(field.Camera.Size < 3000 && field.GroundPoint(at).DistanceTo(under) < 2, $"the wheel zooms about the pointer: {under} then {field.GroundPoint(at)}");

            Check(map.MapPoint(Vector2.Zero).IsEqualApprox(map.Size / 2) && map.GroundAt(map.MapPoint(new Vector2(900, -400))).DistanceTo(new Vector2(900, -400)) < .5f, "the minimap covers the arena, north up");
            map._GuiInput(new InputEventMouseButton { Position = map.MapPoint(new Vector2(900, -400)), ButtonIndex = Godot.MouseButton.Left, Pressed = true });
            map._GuiInput(new InputEventMouseButton { Position = map.MapPoint(new Vector2(900, -400)), ButtonIndex = Godot.MouseButton.Left, Pressed = false }); await Frames();
            Check(field.ScreenPoint(new Vector2(900, -400)).DistanceTo(field.ViewCenter) < 2, "clicking the minimap carries the camera there");
            var outline = map.ViewOutline();
            Check(outline.Length == 4 && Geometry2D.IsPointInPolygon(map.MapPoint(new Vector2(900, -400)), outline), "the minimap outlines what is on screen");
            await Capture("combat-minimap");

            Check(sim.PreviewShot(friends[0], enemy) is { Best: not null, Chance: > 0 }, "the preview finds a shot at an enemy in range");
        }
        finally { RemoveChild(field); field.QueueFree(); RemoveChild(map); map.QueueFree(); await Frames(); }
    }
}
