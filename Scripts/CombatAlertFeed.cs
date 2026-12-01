using Godot;

namespace Mech;

/// <summary>The alert feed: a short list of what just happened, the newest at the top, beside the details panel. Each line fades after a while,
/// sooner when there are too many, and clicking one carries the camera to the mech it concerns. The space between lines is the battlefield's.</summary>
public partial class CombatAlertFeed : Control
{
    private sealed class Line(CombatAlert alert, Button button) { public CombatAlert Alert { get; } = alert; public Button Button { get; } = button; public double Age { get; set; } }
    public event Action<CombatAlert>? Chosen;
    /// <summary>How long a line stays, and how long an urgent one does, in seconds. Both fade over the last of it.</summary>
    public const double Seconds = 9, CriticalSeconds = 14, FadeSeconds = 1;
    public const float LineHeight = 26, LineGap = 3;
    /// <summary>The most lines shown; the oldest make way.</summary>
    public int Limit { get; set; } = 6;
    private readonly List<Line> _lines = [];
    /// <summary>The alerts on show, newest first.</summary>
    public IReadOnlyList<CombatAlert> Alerts => [.. _lines.Select(line => line.Alert)];
    public IReadOnlyList<Button> Buttons => [.. _lines.Select(line => line.Button)];

    public CombatAlertFeed() { MouseFilter = MouseFilterEnum.Ignore; FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled; }
    public static Color LevelColor(AlertLevel level) => level switch
    {
        AlertLevel.Critical => new Color("ff6a5a"), AlertLevel.Warning => new Color("f1b04c"), AlertLevel.Good => new Color("8fd48a"), _ => Ui.Text
    };
    public void Add(CombatAlert alert)
    {
        var color = LevelColor(alert.Level);
        var button = new Button { Text = alert.Text, Alignment = HorizontalAlignment.Left, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            FocusMode = FocusModeEnum.None, TooltipText = alert.UnitId is null ? "" : "Show on the battlefield" };
        button.AddThemeFontSizeOverride("font_size", 13);
        foreach (var state in new[] { "font_color", "font_hover_color", "font_pressed_color" }) button.AddThemeColorOverride(state, color);
        StyleBoxFlat Fill(float alpha)
        {
            var box = new StyleBoxFlat { BgColor = new Color(0, 0, 0, alpha), BorderColor = color, ContentMarginLeft = 10, ContentMarginRight = 8 };
            box.BorderWidthLeft = 3; return box;
        }
        foreach (var state in new[] { "normal", "disabled" }) button.AddThemeStyleboxOverride(state, Fill(.62f));
        foreach (var state in new[] { "hover", "pressed" }) button.AddThemeStyleboxOverride(state, Fill(.82f));
        // A line with nowhere to go lets clicks through to the battlefield.
        if (alert.UnitId is null) button.MouseFilter = MouseFilterEnum.Ignore;
        button.Pressed += () => Chosen?.Invoke(alert);
        AddChild(button); _lines.Insert(0, new(alert, button));
        while (_lines.Count > Limit) Remove(_lines[^1]);
        Arrange();
    }
    public void Clear() { while (_lines.Count > 0) Remove(_lines[^1]); }
    private void Remove(Line line) { _lines.Remove(line); RemoveChild(line.Button); line.Button.QueueFree(); }
    /// <summary>Ages the lines by real time, whether or not the battle is paused.</summary>
    public void Advance(double delta)
    {
        foreach (var line in _lines.ToArray())
        {
            line.Age += delta;
            var left = (line.Alert.Level == AlertLevel.Critical ? CriticalSeconds : Seconds) - line.Age;
            if (left <= 0) { Remove(line); Arrange(); }
            else line.Button.Modulate = new Color(1, 1, 1, (float)Math.Min(1, left / FadeSeconds));
        }
    }
    public void Arrange()
    {
        for (var i = 0; i < _lines.Count; i++) Ui.Place(_lines[i].Button, 0, i * (LineHeight + LineGap), Size.X, LineHeight);
    }
    public override void _Ready() => Resized += Arrange;
}
