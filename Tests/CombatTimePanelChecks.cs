using Godot;

namespace Mech.Tests;

public partial class SmokeTests
{
    /// <summary>The time panel: elapsed time, cassette icon buttons, their tooltips and hotkeys, and fast-forward. Starts and ends paused at 1x.</summary>
    /// <summary>A time button drawn in the flash yellow rather than its translucent overlay box.</summary>
    private static bool Flashing(Button button) => button.GetThemeStylebox("normal") is StyleBoxFlat box && box.BgColor == CombatScreen.FlashYellow;
    private async Task TestTimePanel()
    {
        var tactical = _app.Tactical; var field = tactical.Battlefield; var sim = tactical.Simulation!;
        var panel = tactical.PauseButton.GetParent().GetParent().GetParent<Control>();
        var rect = panel.GetGlobalRect(); var screen = tactical.GetGlobalRect();
        Check(Math.Abs(rect.GetCenter().X - screen.GetCenter().X) <= 1 && rect.Position.Y - screen.Position.Y <= 8 && rect.End.Y - screen.Position.Y <= 80
            && field.GetGlobalRect().Encloses(rect) && panel.GetThemeStylebox("panel") is StyleBoxFlat { BgColor.A: < 1 },
            $"the time panel floats, translucent, at the top center of the battlefield ({rect})");
        Check(new[] { tactical.PauseButton, tactical.PlayButton, tactical.FastForwardButton }.All(button => button.Text == ""
            && button.GetChildren().OfType<TimeControlIcon>().Any()), "the time buttons show icons rather than text");
        Check(tactical.PauseButton.TooltipText == "Pause  [Space]" && tactical.PlayButton.TooltipText == "1x  [,]"
            && tactical.FastForwardButton.TooltipText == "4x  [.]", "time button tooltips name their speeds and hotkeys");
        Check(sim.Paused && tactical.TimeMode == "Pause" && sim.TimeScale == 1, "the time panel shows the paused battle at 1x");
        Check(tactical.PauseFlashing && !tactical.FastForwardFlashing, "the pause button flashes while the battle is paused");
        var flashed = false; var steady = false;
        for (var i = 0; i < 20 && !(flashed && steady); i++)
        {
            tactical._Process(.1); tactical.Battlefield._Process(.1); await Frames();
            var yellow = Flashing(tactical.PauseButton);
            flashed |= yellow; steady |= !yellow;
        }
        Check(flashed && steady, "the paused pause button alternates between its own colour and yellow");
        Check(tactical.Notice is null && !tactical.ObjectiveLabel.Text.Contains("PAUSED"), $"no overlay text speaks of pausing ({tactical.ObjectiveLabel.Text})");
        await Frames();
        var elapsed = TimeSpan.FromSeconds(sim.Elapsed);
        Check(tactical.TimeLabel.Text == elapsed.ToString(@"mm\:ss"), $"the time panel shows the elapsed time ({tactical.TimeLabel.Text})");
        await Capture("combat-time-panel");

        await Click(tactical.PauseButton);
        Check(!sim.Paused && tactical.TimeMode == "1x", "the pause button resumes a paused battle, as Space does");
        Check(!tactical.PauseFlashing && !Flashing(tactical.PauseButton), "a running battle's pause button does not flash");
        await Click(tactical.PauseButton);
        Check(sim.Paused && tactical.TimeMode == "Pause", "the pause button pauses, as Space does");

        tactical.OpenMenu();
        await PressKey(Key.Period);
        Check(sim.Paused && sim.TimeScale == 1, "speed hotkeys do nothing while a modal is open");
        Check(!tactical.PauseFlashing, "the pause button does not flash while a modal is open");
        await PressKey(Key.Escape);
        // Clicking a time button leaves no control holding the keyboard: the hotkeys still reach the battle.
        await Click(tactical.PlayButton); await Click(tactical.PauseButton);
        Check(sim.Paused && GetViewport().GuiGetFocusOwner() is not BaseButton, "clicked time buttons never take keyboard focus");
        await PressKey(Key.Period);
        Check(!sim.Paused && sim.TimeScale == 4 && tactical.TimeMode == "4x", ". resumes the battle at 4x right after clicking Pause");
        var from = sim.Elapsed;
        tactical._Process(.3); var advanced = sim.Elapsed - from;
        tactical.Battlefield._Process(.3); await Frames();
        Check(Math.Abs(advanced - 1.2) < CombatRules.StepSeconds + .001,
            $"fast-forward advances four simulation seconds per supplied second ({advanced:0.00}s in 0.3s)");
        await PressKey(Key.Space);
        Check(sim.Paused && sim.TimeScale == 4 && tactical.TimeMode == "Pause", "Space pauses a fast-forwarding battle and keeps its speed");
        await PressKey(Key.Comma);
        Check(!sim.Paused && sim.TimeScale == 1 && tactical.TimeMode == "1x", ", resumes the battle at 1x");
        await Click(tactical.FastForwardButton);
        Check(!sim.Paused && sim.TimeScale == 4 && !tactical.FastForwardButton.HasFocus() && !tactical.FastForwardFlashing,
            "the fast-forward button sets 4x without taking focus");
        await Click(tactical.PlayButton);
        Check(sim.TimeScale == 1, "the play button sets 1x");
        await PressKey(Key.Space);
        Check(sim.Paused && sim.TimeScale == 1, "the battle is paused at 1x again");
    }
}
