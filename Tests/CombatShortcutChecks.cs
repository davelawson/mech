using Godot;

namespace Mech.Tests;

public partial class SmokeTests
{
    /// <summary>The Hold fire checkbox and F over the selected mechs, and the checkbox keeping its size under the cursor.</summary>
    private async Task CheckHoldFire(CombatScreen tactical, CombatUnit[] friends)
    {
        var toggle = tactical.HoldFireToggle;
        void All(FiringMode mode, string message) =>
            Check(friends.All(unit => unit.Firing == mode) && toggle.ButtonPressed == (mode == FiringMode.HoldFire), message);
        var away = tactical.Battlefield.GlobalPosition + tactical.Battlefield.Size / 2;
        foreach (var unit in friends) unit.Firing = FiringMode.FireAtWill;
        await PressKey(Key.F); All(FiringMode.HoldFire, "F holds fire and ticks the checkbox");
        await PressKey(Key.F); All(FiringMode.FireAtWill, "F again lets the selected mechs fire");
        await PressKey(Key.G); All(FiringMode.FireAtWill, "G does nothing");
        friends[0].Firing = FiringMode.HoldFire;
        tactical.SelectUnits(friends.Select(unit => unit.Id).ToArray(), false); await Frames();
        Check(!toggle.ButtonPressed, "the checkbox is unticked while only some of the selection holds fire");
        await PressKey(Key.F); All(FiringMode.HoldFire, "F makes a mixed selection hold fire");
        await PressKey(Key.F);
        tactical.SidebarScroll.EnsureControlVisible(toggle); await Frames();
        async Task<Rect2> Rect(bool hovered)
        {
            MouseMotion(hovered ? toggle.GetGlobalRect().GetCenter() : away, Vector2.Zero); await Frames();
            Check(toggle.IsHovered() == hovered, $"the Hold fire checkbox is {(hovered ? "" : "not ")}hovered");
            return toggle.GetGlobalRect();
        }
        var rect = await Rect(false);
        Check(await Rect(true) == rect, "hovering the unticked checkbox leaves its size alone");
        await Click(toggle); All(FiringMode.HoldFire, "ticking the checkbox holds fire");
        Check(await Rect(true) == rect && await Rect(false) == rect, "the ticked checkbox keeps that size, hovered or not");
        await Click(toggle); All(FiringMode.FireAtWill, "unticking the checkbox lets the selected mechs fire");
        MouseMotion(away, Vector2.Zero); tactical.Battlefield.GrabFocus(); await Frames();
    }

    /// <summary>Order hotkeys, Alt/Ctrl right-click movement modes, the location systems tooltip and unit-card paperdolls.</summary>
    private async Task TestCombatShortcuts()
    {
        var tactical = _app.Tactical; var field = tactical.Battlefield; var sim = tactical.Simulation!;
        var friends = sim.Units.Where(unit => unit.Side == CombatSide.Friendly).ToArray();
        var selection = tactical.Selected.ToArray();
        var settings = friends.Select(unit => (unit.Movement, unit.Firing)).ToArray();
        CheckLocationSystems(Check);
        try
        {
            tactical.SelectUnits(friends.Select(unit => unit.Id).ToArray(), false); field.GrabFocus();
            await PressKey(Key.C);
            Check(friends.All(unit => unit.Movement == MovementMode.Run), "C sets the selected mechs to Run");
            await PressKey(Key.X);
            Check(friends.All(unit => unit.Movement == MovementMode.Walk), "X sets the selected mechs to Walk");
            await CheckHoldFire(tactical, friends);
            Check(field.Overlay == RangeOverlay.Sensors && tactical.RangeOverlayButton.Text == "Sensor range [R]",
                "battles start on the sensor range overlay");
            await PressKey(Key.R);
            Check(field.Overlay == RangeOverlay.WeaponRanges && tactical.RangeOverlayButton.Text == "Weapon range [R]", "R shows weapon ranges");
            tactical.RangeOverlayButton.EmitSignal(BaseButton.SignalName.Pressed); await Frames();
            Check(field.Overlay == RangeOverlay.FiringArcs && tactical.RangeOverlayButton.Text == "Firing arcs [R]",
                "the range button cycles like R, to firing arcs");
            await PressKey(Key.R);
            Check(field.Overlay == RangeOverlay.Sensors && tactical.RangeOverlayButton.Text == "Sensor range [R]", "R cycles back to sensor range");
            var strip = tactical.CommandStrip.GetChildren().OfType<Button>().ToArray();
            Check(strip.Select(button => button.Text).SequenceEqual(["Stop [Z]", "Walk [X]", "Run [C]", "Jump [J]", "Sensor range [R]", "View [T]", "Log [~]", "Help [?]"])
                && strip.All(button => tactical.GetGlobalRect().Encloses(button.GetGlobalRect()) && button.GetGlobalRect().End.Y <= tactical.UnitButtons[0].GetGlobalRect().Position.Y),
                $"the command strip sits above the unit cards, each button with its hotkey: {string.Join(", ", strip.Select(button => button.Text))}");
            await Click(tactical.RunButton);
            Check(friends.All(unit => unit.Movement == MovementMode.Run) && tactical.RunButton.GetThemeColor("font_color") == Ui.Gold && tactical.WalkButton.GetThemeColor("font_color") != Ui.Gold,
                "the strip's Run button sets Run and is marked while it holds");
            await Click(tactical.WalkButton);
            Check(friends.All(unit => unit.Movement == MovementMode.Walk), "the strip's Walk button sets Walk");
            await Click(tactical.LogButton); Check(tactical.BattleLog.Visible, "the strip's Log button opens the battle log");
            await Click(tactical.LogButton); Check(!tactical.BattleLog.Visible, "and closes it");
            await Click(tactical.HelpButton); Check(tactical.ControlsPanel.Visible, "the strip's Help button opens the controls");
            await Click(tactical.HelpButton); Check(!tactical.ControlsPanel.Visible, "and closes them");
            Check(tactical.Minimap.IsVisibleInTree(), "the minimap shows");
            await PressKey(Key.M); Check(!tactical.Minimap.Visible, "M hides the minimap");
            await PressKey(Key.M); Check(tactical.Minimap.Visible, "M shows it again");
            tactical.SelectUnits([], false); await PressKey(Key.Key5);
            Check(tactical.Selected.SequenceEqual(friends.Select(unit => unit.Id)), "5 selects the whole lance");
            var sound = _app.Sound; sound.StopVoice();
            tactical.IssueCommand(new Vector2(0, 600), null);
            Check(friends.All(unit => unit.Order == CombatOrder.Move), "a ground command moves the group");
            Check(sound.VoiceClip == PilotVoices.Clip(friends[0], PilotVoices.MovementAck) && sound.VoicesWaiting == 0,
                $"the first mech selected answers a move, and only it: {sound.VoiceClip}");
            sound.StopVoice();
            await PressKey(Key.Z);
            Check(friends.All(unit => unit.Order == CombatOrder.Hold), "Z stops the selected mechs and clears their orders");
            var labels = tactical.FindChildren("*", "Button", true, false).OfType<Button>().Select(button => button.Text).ToArray();
            Check(tactical.HoldFireToggle.Text == "Hold fire [F]" && !labels.Any(text => text.Contains("Fire at will") || text.Contains("[G]")),
                "the Hold fire checkbox shows its hotkey and is the only firing control");
            Check(!tactical.Sidebar.FindChildren("*", "Button", true, false).OfType<Button>().Any(button => button.Text.Contains("Walk") || button.Text.Contains("Run") || button.Text.Contains("Jump") || button.Text.Contains("Stop")),
                $"the sidebar itself has no movement buttons: {string.Join(", ", labels)}");

            Check(new BaseButton[] { tactical.PauseButton, tactical.UnitButtons[0], tactical.MaintainRangeToggle }
                .All(button => button.GetFocusModeWithOverride() == Control.FocusModeEnum.None) && GetViewport().GuiGetFocusOwner() is not BaseButton, "tactical panels never take keyboard focus");
            field.ReleaseFocus();
            await PressKey(Key.C);
            Check(friends.All(unit => unit.Movement == MovementMode.Run), "order hotkeys work without battlefield focus");
            await PressKey(Key.X);
            field.GrabFocus();

            var at = field.GlobalPosition + field.Size / 2;
            async Task ModifiedRightClick(bool ctrl, bool alt, bool shift = false)
            {
                MouseMotion(at, Vector2.Zero);
                foreach (var pressed in new[] { true, false })
                    Input.ParseInputEvent(new InputEventMouseButton
                    {
                        Position = ToWindow(at), GlobalPosition = ToWindow(at), ButtonIndex = Godot.MouseButton.Right,
                        Pressed = pressed, CtrlPressed = ctrl, AltPressed = alt, ShiftPressed = shift
                    });
                await Frames();
            }
            await ModifiedRightClick(ctrl: true, alt: false);
            Check(friends.All(unit => unit.Movement == MovementMode.Run && unit.Order == CombatOrder.Move),
                "Ctrl+right-click orders the group to run to the target");
            await ModifiedRightClick(ctrl: false, alt: true);
            Check(friends.All(unit => unit.Movement == MovementMode.Walk && unit.Order == CombatOrder.Move),
                "Alt+right-click orders the group to walk to the target");
            await ModifiedRightClick(ctrl: false, alt: false);
            Check(friends.All(unit => unit.Movement == MovementMode.Walk), "a plain right-click keeps each mech's movement mode");
            Check(friends.All(unit => unit.QueuedOrders.Count == 0), "a plain right-click queues nothing");
            await ModifiedRightClick(ctrl: false, alt: false, shift: true);
            Check(friends.All(unit => unit.Order == CombatOrder.Move && unit.QueuedOrders.Count == 1), "Shift+right-click queues a Move for the group");
            await ModifiedRightClick(ctrl: true, alt: false, shift: true);
            Check(friends.All(unit => unit.Movement == MovementMode.Run && unit.QueuedOrders.Count == 2), "Ctrl+Shift+right-click queues and sets Run");
            await ModifiedRightClick(ctrl: false, alt: true, shift: true);
            tactical.IssueCommand(Vector2.Zero, friends[1].Id, queue: true);
            Check(friends[0].QueuedOrders.Count == 4 && friends[0].QueuedOrders[3].Follow == friends[1].Id && friends[1].QueuedOrders.Count == 3
                && field.QueuedPoints(friends[0]).Last() == friends[1].Position, "Shift+right-click on a friendly queues a Follow, drawn to where it stands");
            await Frames(); await Capture("combat-order-queue");
            Check(tactical.Notice?.Contains("queue full") != true, "a queue with room shows no notice");
            for (var i = 0; i < 20; i++) tactical.IssueCommand(new Vector2(i * 30, 600), null, queue: true);
            Check(friends.All(unit => unit.QueuedOrders.Count == CombatRules.OrderQueueLimit) && tactical.Notice?.Contains("queue full") == true,
                $"a full queue ignores more orders and says so: {tactical.Notice}");
            sound.StopVoice(); tactical.IssueCommand(new Vector2(0, 600), null, queue: true);
            Check(sound.VoiceClip is null, "no one answers an order every full queue refuses");
            await PressKey(Key.Z);
            Check(friends.All(unit => unit.Order == CombatOrder.Hold && unit.QueuedOrders.Count == 0), "Z clears queued orders");
            // Later checks expect no notice on show.
            tactical._Process(CombatScreen.NoticeSeconds + .1); await Frames();
            Check(tactical.Notice is null, "the full queue's notice fades");
            await ModifiedRightClick(ctrl: false, alt: false);
            var enemy = sim.Units.First(unit => unit.Side == CombatSide.Enemy);
            var enemyHome = enemy.Position; enemy.Position = friends[0].Position + new Vector2(0, -300); sim.RefreshDetection();
            sound.StopVoice(); friends[0].Stress = StressLevel.Stressed;
            tactical.IssueCommand(Vector2.Zero, enemy.Id, MovementMode.Run);
            Check(friends.All(unit => unit.Movement == MovementMode.Run && unit.Order == CombatOrder.Move && unit.PriorityTarget == enemy.Id),
                "Ctrl+right-click on an enemy sets Run and the priority target without replacing the Move order");
            var acquired = PilotVoices.Clip(friends[0], PilotVoices.TargetAck);
            Check(sound.VoiceClip == acquired && acquired!.EndsWith("_stressed.ogg"), $"a priority target is answered, stressed by a stressed MechWarrior: {sound.VoiceClip}");
            tactical.IssueCommand(new Vector2(0, 600), null);
            Check(sound.VoiceClip == acquired && sound.VoicesWaiting == 0, "an order while a MechWarrior speaks goes unanswered rather than waiting");
            friends[0].Stress = StressLevel.Calm; sound.StopVoice();
            enemy.Position = enemyHome; sim.RefreshDetection();
            sim.SetPriority(tactical.Selected, null); sim.Hold(tactical.Selected);

            tactical.SelectUnits([friends[0].Id], false); await Frames();
            var doll = tactical.Paperdoll;
            var found = new HashSet<MechLocation>();
            var hits = new Dictionary<MechLocation, Vector2>();
            for (var x = 0f; x < doll.Size.X; x += 3)
                for (var y = 0f; y < doll.Size.Y; y += 3)
                    if (doll.LocationAt(new(x, y)) is { } location && found.Add(location)) hits[location] = new(x, y);
            Check(found.Count == 8, $"every paperdoll location can be hovered: {string.Join(", ", found)}");
            var tooltip = doll._GetTooltip(hits[MechLocation.CenterTorso]);
            Check(tooltip.StartsWith(DraftCatalog.LocationName(MechLocation.CenterTorso).ToUpperInvariant() + "\n"),
                $"hovering the center torso lists its systems: {tooltip}");
            // Godot frees a tooltip it shows itself; one built directly by the test must be freed here.
            var custom = doll._MakeCustomTooltip(tooltip);
            Check(custom is VBoxContainer box && box.GetChildCount() >= 2, "the systems tooltip is a coloured list");
            (custom as Node)?.Free();

            Check(tactical.UnitDolls.Count == tactical.UnitButtons.Count
                && tactical.UnitDolls.Select((card, i) => card.Unit == friends[i] && card.Compact && card.Visible
                    && tactical.UnitButtons[i].GetGlobalRect().Encloses(card.GetGlobalRect()) && card.Size.X > 40).All(item => item),
                "each unit card carries a compact paperdoll of its mech");
            Check(tactical.UnitDolls[0]._GetTooltip(tactical.UnitDolls[0].Size / 2) == "", "unit card paperdolls have no location tooltip");

            await CheckControlsPanel(tactical);
        }
        finally
        {
            tactical.ControlsPanel.Hide();
            for (var i = 0; i < friends.Length; i++) (friends[i].Movement, friends[i].Firing) = settings[i];
            tactical.SelectUnits(selection, false); field.GrabFocus();
        }
    }

    /// <summary>J and the Jump button arm jump targeting; Escape disarms it; a ground right-click jumps and a mech click keeps it armed.
    /// Uses its own Jenner and Awesome rather than the randomly drafted company, which may have no jump jets.</summary>
    private async Task TestCombatJumping()
    {
        var roster = ForceRoster.Create("Jump checks", new[] { "jenner", "awesome" }.Select(DraftCatalog.Mech), TestPilots.Warriors.Take(2));
        for (var i = 0; i < 2; i++) roster.Assign(roster.Mechs[i].Id, roster.Warriors[i].Id);
        // Open through navigation, as the hangar does, so keys route to the combat screen.
        var tactical = _app.Tactical; _app.Navigation.Push(CommandScreen.Tactical, _app.Hangar.DeploymentButton);
        tactical.Open(roster, roster.Mechs[0].Id); await Frames();
        await Click(tactical.MirrorMatchButton);
        if (!tactical.ForceChoices[1].ButtonPressed) await Click(tactical.ForceChoices[1]);
        tactical.ChooseBiome(Biome.Valley);
        await Click(tactical.LaunchButton); await Land(tactical);
        var field = tactical.Battlefield; var sim = tactical.Simulation!;
        var friends = sim.Units.Where(unit => unit.Side == CombatSide.Friendly).ToArray();
        var jumper = friends.Single(unit => unit.Spec.Id == "jenner"); var grounded = friends.Single(unit => unit.Spec.Id == "awesome");
        tactical.SelectUnits([grounded.Id], false); field.GrabFocus(); await PressKey(Key.J);
        Check(!tactical.SettingJump && tactical.JumpBlockedReason?.Contains("No jump jets") == true,
            $"mechs without jump jets cannot arm a jump and say why: {tactical.JumpBlockedReason}");
        Check(tactical.JumpNotice?.Contains("No jump jets") == true, $"a refused J shows why in the notice strip: {tactical.JumpNotice}");
        Check(!tactical.FindChildren("*", "Label", true, false).OfType<Label>().Any(label => label.Text.Contains("Jump: no jump jets")),
            "selected details leave jump availability to the Jump button");
        Check(tactical.UnitDolls.Single(doll => doll.Unit == jumper).ShowsFuel && !tactical.UnitDolls.Single(doll => doll.Unit == grounded).ShowsFuel
            && CombatPaperdoll.FuelFraction(jumper) == 1, "only jump-capable cards show a fuel bar, full while ready");
        tactical.SelectUnits([jumper.Id], false); field.GrabFocus();
        await PressKey(Key.J);
        Check(tactical.SettingJump && field.JumpArmed, "J arms jump targeting");
        await PressKey(Key.Escape);
        Check(!tactical.SettingJump && !field.JumpArmed && tactical.Modal == CombatModal.None, "Escape cancels jump targeting before opening the menu");
        await PressKey(Key.J);
        Check(tactical.SettingJump, "J arms jump targeting again after Escape");
        await Frames(); await Capture("combat-jump-targeting");
        var enemy = sim.Units.First(unit => unit.Side == CombatSide.Enemy);
        _app.Sound.StopVoice();
        tactical.IssueCommand(enemy.Position, enemy.Id);
        Check(tactical.SettingJump && !jumper.Airborne && _app.Sound.VoiceClip is null, "right-clicking a mech keeps jump targeting armed, unanswered");
        tactical.IssueCommand(jumper.Position + jumper.Facing * 100, null);
        Check(!tactical.SettingJump && jumper.Airborne && jumper.JumpTo.DistanceTo(jumper.Position) <= jumper.JumpRange + .01f,
            "a ground right-click sends the selection on a jump and disarms targeting");
        Check(_app.Sound.VoiceClip == PilotVoices.Clip(jumper, PilotVoices.MovementAck), $"the jumper answers the jump: {_app.Sound.VoiceClip}");
        _app.Sound.StopVoice();
        var paused = sim.Paused; sim.Paused = false; sim.Advance(1); sim.Paused = paused; await Frames();
        await Capture("combat-jump-flight");
        Check(jumper.Altitude > 10 && tactical.JumpBlockedReason?.Contains("Airborne") == true,
            $"the mech rises in flight and cannot jump again until it lands: {tactical.JumpBlockedReason}");
        Check(CombatPaperdoll.FuelFraction(jumper) == 0 && tactical.Paperdoll.ShowsFuel, "the fuel bar empties from takeoff");
        tactical.SelectUnits([jumper.Id, grounded.Id], false); await Frames();
        Check(tactical.JumpBlockedReason is not null, "a group with no mech able to jump cannot arm a jump");
        sim.Paused = false; sim.Advance(jumper.JumpDuration + CombatRules.JumpRechargeSeconds / 2 - 1); sim.Paused = true;
        Check(!jumper.Airborne && CombatPaperdoll.FuelFraction(jumper) is > .3f and < .7f, $"the fuel bar refills over the recharge after landing: {CombatPaperdoll.FuelFraction(jumper)}");
        sim.Paused = false; sim.Advance(CombatRules.JumpRechargeSeconds + 5); sim.Paused = true; tactical.SelectUnits([jumper.Id, grounded.Id], false);
        Check(tactical.JumpBlockedReason is null && jumper.JumpUnavailableReason is null,
            "a group jumps when any member can, and its jets read ready");
        tactical.SelectUnits([jumper.Id], false); field.GrabFocus(); await PressKey(Key.J);
        Check(tactical.SettingJump, "J arms jump targeting with ready jets");
        // Any refresh, here a Stop order, would notice a reason to lapse; heat over the limit is not one.
        jumper.AddHeat(jumper.HeatLimit + 5 - jumper.Heat); await PressKey(Key.Z);
        Check(tactical.SettingJump && tactical.JumpBlockedReason is null && CombatPaperdoll.FuelFraction(jumper) == 1,
            $"armed targeting stays armed over the heat limit, with the fuel bar full: {tactical.JumpNotice}");
        await PressKey(Key.Escape); await PressKey(Key.J);
        Check(tactical.SettingJump, "J over the heat limit still arms a jump");
        await PressKey(Key.Escape);
        await PressKey(Key.Escape); await Click(tactical.EndButton); await Click(tactical.ReturnButton);
    }
    /// <summary>? opens the controls reference without pausing; Escape and × close it before anything else.</summary>
    private async Task CheckControlsPanel(CombatScreen tactical)
    {
        var sim = tactical.Simulation!; var panel = tactical.ControlsPanel;
        async Task Question()
        {
            foreach (var pressed in new[] { true, false })
            {
                Input.ParseInputEvent(new InputEventKey { Keycode = Key.Slash, PhysicalKeycode = Key.Slash, ShiftPressed = true,
                    Unicode = pressed ? '?' : 0, Pressed = pressed });
                await Frames();
            }
        }
        var paused = sim.Paused;
        await Question();
        Check(panel.Visible && tactical.Modal == CombatModal.None && sim.Paused == paused, "? opens the controls panel without pausing or a modal");
        var text = string.Join("\n", panel.FindChildren("*", "Label", true, false).OfType<Label>().Select(label => label.Text));
        Check(new[] { "Weapon toggles", "heat limit", "Maintain Range", "Walk / Run", "1x", "Pause" }.All(item => text.Contains(item)),
            "the controls panel explains weapon toggles, the heat limit and speed controls");
        Check(panel.GetGlobalRect().Intersects(tactical.Battlefield.GetGlobalRect()) && panel.Size.Y > 200
            && !panel.GetGlobalRect().Intersects(tactical.PauseButton.GetParent().GetParent().GetParent<Control>().GetGlobalRect())
            && !panel.GetGlobalRect().Intersects(tactical.Sidebar.GetGlobalRect()) && !panel.GetGlobalRect().Intersects(tactical.CommandStrip.GetGlobalRect()),
            $"the controls panel lies over the battlefield, clear of the time panel, details panel and command strip: {panel.GetGlobalRect()}");
        sim.Paused = false; var before = sim.Clock;
        await Frames(); await Frames();
        Check(sim.Clock > before, "the battle keeps running with the controls panel open");
        sim.Paused = paused;
        var movement = tactical.Simulation!.Unit(tactical.Selected.First()).Movement;
        await PressKey(movement == MovementMode.Run ? Key.X : Key.C);
        Check(sim.Unit(tactical.Selected.First()).Movement != movement, "order hotkeys work with the controls panel open");
        await PressKey(movement == MovementMode.Run ? Key.C : Key.X);
        await Capture("combat-controls-panel");
        await PressKey(Key.Escape);
        Check(!panel.Visible && tactical.Modal == CombatModal.None, "Escape closes the controls panel before opening the combat menu");
        await Question(); await Question();
        Check(!panel.Visible, "? toggles the controls panel closed");
        await Question(); await Click(panel.CloseButton);
        Check(!panel.Visible, "× closes the controls panel");
        Check(!tactical.FindChildren("*", "Label", true, false).OfType<Label>().Any(label => label.Text.Contains("Click / drag") && !panel.IsAncestorOf(label)),
            "the combat screen has no hint bar");
        var cards = tactical.UnitButtons[0].GetParent<Control>().GetGlobalRect();
        Check(tactical.GetGlobalRect().End.Y - cards.End.Y <= 10, $"the unit cards sit at the foot of the screen: {cards} in {tactical.GetGlobalRect()}");
    }
    private static void CheckLocationSystems(Action<bool, string> check)
    {
        WeaponSpec Laser(string id, bool rear = false) =>
            new(id, "Medium Laser", MechLocation.LeftTorso, rear, 3, new(DamageKind.Direct, 5, 1, 0), 0, 9, null, WeaponKind.MediumLaser);
        var spec = DraftCatalog.Mech("atlas") with
        {
            Weapons = [Laser("ml1"), Laser("ml2"), Laser("ml3"), Laser("ml4", rear: true), Laser("ml5") with { Location = MechLocation.RightArm }],
            Components = [new("hs1", "Heat Sink", MechLocation.LeftTorso, 1, ComponentKind.HeatSink, 1)],
            Ammo = [new("ac", "AC/20 Ammo", MechLocation.LeftTorso, AmmoKind.AC20, 5)]
        };
        var conditions = new Dictionary<string, ComponentCondition>
        {
            ["ml1"] = ComponentCondition.Operational, ["ml2"] = ComponentCondition.Destroyed, ["ml3"] = ComponentCondition.Operational,
            ["ml4"] = ComponentCondition.Operational, ["ml5"] = ComponentCondition.Operational,
            ["hs1"] = ComponentCondition.Damaged, ["ac"] = ComponentCondition.Operational
        };
        CombatUnit Unit() => new("systems", spec, TestPilots.Warriors[0], CombatSide.Friendly,
            spec.Locations.Select(loc => new LocationCondition(loc.Location, loc.Armor, loc.RearArmor, loc.Structure)),
            conditions.Select(item => new EquipmentCondition(item.Key, item.Value)), [new AmmoCondition("ac", 5)], Vector2.Zero);
        var unit = Unit();
        var groups = CombatPaperdoll.LocationSystems(unit, MechLocation.LeftTorso);
        check(groups.SequenceEqual([
            new SystemGroup(2, "Medium Laser", ComponentCondition.Operational), new SystemGroup(1, "Medium Laser", ComponentCondition.Destroyed),
            new SystemGroup(1, "Medium Laser (rear)", ComponentCondition.Operational), new SystemGroup(1, "Heat Sink", ComponentCondition.Damaged),
            new SystemGroup(1, "AC/20 Ammo", ComponentCondition.Operational)]),
            $"location systems group by name, rear mounting and condition: {string.Join("; ", groups)}");
        check(groups[0].Text == "2 x Medium Laser" && groups[1].Text == "Medium Laser", "grouped systems read as a count");
        check(CombatPaperdoll.SystemColor(ComponentCondition.Operational) == CombatPaperdoll.Healthy
            && CombatPaperdoll.SystemColor(ComponentCondition.Damaged) == CombatPaperdoll.LightDamage
            && CombatPaperdoll.SystemColor(ComponentCondition.Destroyed) == CombatPaperdoll.CriticalDamage,
            "systems are green when healthy, yellow when damaged and red when destroyed");
        unit.ApplyDamage(MechLocation.LeftTorso, 10000);
        check(!unit.Intact(MechLocation.LeftTorso) && CombatPaperdoll.LocationSystems(unit, MechLocation.LeftTorso)
            .All(item => item.Condition == ComponentCondition.Destroyed), "every system in a lost location is destroyed");
    }
}
