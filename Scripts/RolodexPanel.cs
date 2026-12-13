using Godot;

namespace Mech;

/// <summary>The personnel files: the company's MechWarriors, specialists, memorial records and local candidates.</summary>
public partial class RolodexPanel : Control
{
    public event Action? Closed;
    public event Action<string>? RecruitRequested;
    public event Action<string>? DismissRequested;
    public event Action<string>? RecruitOfficerRequested;
    public event Action<string>? DismissOfficerRequested;
    /// <summary>Apply was pressed on a voice change: the MechWarrior's id and the chosen voice's.</summary>
    public event Action<string, string>? VoiceRequested;
    public Label CardName { get; private set; } = null!;
    public Button BackButton { get; private set; } = null!;
    public Button PreviousButton { get; private set; } = null!;
    public Button NextButton { get; private set; } = null!;
    /// <summary>Recruit on a card for hire, Dismiss on an active one; hidden on memorial cards.</summary>
    public Button ActionButton { get; private set; } = null!;
    public OptionButton Section { get; private set; } = null!;
    public const int ActiveSection = 0, MemorialSection = 1, HireSection = 2, OfficerSection = 3, OfficerHireSection = 4;
    private Campaign _campaign = null!;
    private int _slot;
    private ForceRoster Roster => _campaign.Roster!;
    private PanelContainer _panel = null!;
    private VBoxContainer _index = null!;
    private VBoxContainer _card = null!;
    private TextureRect _portrait = null!;
    private Label _record = null!;
    private VBoxContainer _expertise = null!;
    private Officer? _displayedSpecialist;
    private Label _hireProblem = null!;
    /// <summary>An active MechWarrior's skills with their progress bars; hidden on other cards, whose record lists the skills.</summary>
    public SkillBars Skills { get; private set; } = null!;
    private Label _position = null!;
    /// <summary>The card's Record and History tabs; a card for hire has only its record.</summary>
    public TabContainer Tabs { get; private set; } = null!;
    public const int RecordTab = 0, HistoryTab = 1;
    /// <summary>The History tab's rows, newest first: a date and a sentence each, then any note that the record began late.</summary>
    public VBoxContainer HistoryList { get; private set; } = null!;
    /// <summary>The card's voice list: the voices that suit the MechWarrior shown, each item's id its index in <see cref="PilotVoices.All"/>.
    /// Only an active MechWarrior's voice can be changed.</summary>
    public OptionButton VoicePicker { get; private set; } = null!;
    /// <summary>Plays the chosen voice reporting for duty, as choosing one from the list does.</summary>
    public Button VoicePlayButton { get; private set; } = null!;
    /// <summary>Keep the chosen voice, or go back to the saved one. Enabled while they differ; shown only where the voice can change.</summary>
    public Button VoiceApplyButton { get; private set; } = null!;
    public Button VoiceResetButton { get; private set; } = null!;
    /// <summary>The voice chosen on the card, which may not be applied yet, and the MechWarrior it was chosen for.</summary>
    private string? _voice, _voiceFor;
    private VBoxContainer _voiceBox = null!;
    /// <summary>Whose voices the list holds, so it is refilled only when a card needs others.</summary>
    private WarriorGender? _listed;
    private int _selected;
    private abstract record Entry(string Id);
    private sealed record PilotEntry(WarriorSpec Spec, RosterWarrior? Warrior) : Entry(Spec.Id);
    private sealed record OfficerEntry(Officer Officer) : Entry(Officer.Id);
    private Entry[] _visible = [];
    private Entry? Selected => _visible.Length == 0 ? null : _visible[Math.Clamp(_selected, 0, _visible.Length - 1)];
    public string? SelectedId => Selected?.Id;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var shade = new ColorRect { Color = new Color(0, 0, 0, .65f) }; shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); AddChild(shade);
        _panel = new PanelContainer(); _panel.AddThemeStyleboxOverride("panel", Ui.Box(new Color("25291f"), Ui.Gold, 2)); AddChild(_panel);
        var body = new VBoxContainer(); body.AddThemeConstantOverride("separation", 12); _panel.AddChild(body);
        var top = new HBoxContainer(); body.AddChild(top);
        var heading = Ui.Label(top, "PERSONNEL", 22, Ui.Gold); heading.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        BackButton = Ui.Sound(Ui.Button(top, "Back to office"), Cue.UiCancel); BackButton.Pressed += RequestBack; BackButton.CustomMinimumSize = new Vector2(135, 38);
        var content = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill }; content.AddThemeConstantOverride("separation", 24); body.AddChild(content);
        var left = new VBoxContainer { CustomMinimumSize = new Vector2(180, 0) }; content.AddChild(left);
        Section = new OptionButton(); Section.AddItem("Active pilots"); Section.AddItem("In memoriam"); Section.AddItem("Pilots for hire");
        Section.AddItem("Specialists"); Section.AddItem("Specialists for hire"); left.AddChild(Section);
        Section.ItemSelected += _ => { _selected = 0; RebuildIndex(); ShowCard(); };
        _index = RosterUi.Scroll(left);
        _card = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _card.AddThemeConstantOverride("separation", 12); content.AddChild(_card);
        CardName = Ui.Label(_card, "", 23, Ui.Gold);
        Tabs = new TabContainer { SizeFlagsVertical = SizeFlags.ExpandFill }; _card.AddChild(Tabs);
        var record = new HBoxContainer { Name = "Record", SizeFlagsVertical = SizeFlags.ExpandFill }; record.AddThemeConstantOverride("separation", 20); Tabs.AddChild(record);
        _portrait = RosterUi.Picture(record, "", new Vector2(185, 160)); _portrait.SizeFlagsVertical = SizeFlags.ExpandFill;
        var details = RosterUi.Scroll(record);
        // The skill bars, with the voice controls in the space beside them.
        var summary = new HBoxContainer(); summary.AddThemeConstantOverride("separation", 24); details.AddChild(summary);
        Skills = new SkillBars { CustomMinimumSize = new Vector2(220, 0), SizeFlagsHorizontal = SizeFlags.ShrinkBegin }; summary.AddChild(Skills);
        _voiceBox = new VBoxContainer(); _voiceBox.AddThemeConstantOverride("separation", 6); summary.AddChild(_voiceBox);
        Ui.Label(_voiceBox, "Voice", 16, Ui.Muted);
        var choose = new HBoxContainer(); choose.AddThemeConstantOverride("separation", 8); _voiceBox.AddChild(choose);
        var keep = new HBoxContainer(); keep.AddThemeConstantOverride("separation", 8); _voiceBox.AddChild(keep);
        VoicePicker = new OptionButton { CustomMinimumSize = new Vector2(120, 34), FocusMode = FocusModeEnum.All }; choose.AddChild(VoicePicker);
        VoicePicker.ItemSelected += index => { _voice = PilotVoices.All[VoicePicker.GetItemId((int)index)].Id; ShowVoice(); PlayVoice(); };
        VoicePlayButton = Ui.Silent(Ui.Button(choose, "Play")); VoicePlayButton.Pressed += PlayVoice;
        VoiceApplyButton = Ui.Sound(Ui.Button(keep, "Apply"), Cue.UiConfirm); VoiceApplyButton.Pressed += ApplyVoice;
        VoiceResetButton = Ui.Sound(Ui.Button(keep, "Reset"), Cue.UiCancel);
        VoiceResetButton.Pressed += () => { if (Selected is PilotEntry pilot) { _voice = pilot.Spec.Voice; ShowVoice(); } };
        foreach (var button in new[] { VoicePlayButton, VoiceApplyButton, VoiceResetButton }) button.CustomMinimumSize = new Vector2(64, 34);
        _record = RosterUi.Text(details, "", 16);
        _expertise = new VBoxContainer(); details.AddChild(_expertise);
        _hireProblem = RosterUi.Text(details, "", 15);
        var actions = new HBoxContainer(); details.AddChild(actions);
        ActionButton = Ui.Button(actions, "Recruit"); ActionButton.CustomMinimumSize = new Vector2(190, 38);
        ActionButton.Pressed += Act;
        HistoryList = RosterUi.Scroll(Tabs); HistoryList.GetParent<Control>().Name = "History"; HistoryList.AddThemeConstantOverride("separation", 8);
        var navigation = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; navigation.AddThemeConstantOverride("separation", 12); _card.AddChild(navigation);
        PreviousButton = Ui.Button(navigation, "← Previous"); PreviousButton.Pressed += () => Move(-1);
        _position = Ui.Label(navigation, "", 13, Ui.Muted);
        NextButton = Ui.Button(navigation, "Next →"); NextButton.Pressed += () => Move(1);
        PreviousButton.CustomMinimumSize = NextButton.CustomMinimumSize = new Vector2(115, 38);
        Resized += Layout; Layout(); Hide();
    }
    /// <summary>Opens on the company's active personnel, as the given player slot.</summary>
    public void Open(Campaign campaign, int slot = Campaign.LeaderSlot, string backText = "Back to office")
    {
        BackButton.Text = backText;
        _campaign = campaign; _slot = slot; _selected = 0; Section.Select(ActiveSection); Show(); RebuildIndex(); ShowCard(); Layout();
        RosterUi.TrapFocus(this); Section.CallDeferred(Control.MethodName.GrabFocus);
    }
    /// <summary>Shows a changed campaign, keeping the section and, where it is still listed, the person on the card.</summary>
    public void Refresh(Campaign campaign)
    {
        if (!Visible || campaign.Roster is null) return;
        var shown = SelectedId; _campaign = campaign;
        RebuildIndex();
        var index = Array.FindIndex(_visible, item => item.Id == shown);
        if (index >= 0) _selected = index;
        ShowCard();
    }
    public void RequestBack() => Closed?.Invoke();

    private void RebuildIndex()
    {
        _visible = Section.Selected switch
        {
            OfficerSection => [.. Roster.Officers.OrderBy(item => item.Post).Select(item => new OfficerEntry(item))],
            OfficerHireSection => [.. _campaign.OrbitOfficers.Select(item => new OfficerEntry(item))],
            HireSection => [.. _campaign.OrbitRecruits.Select(spec => new PilotEntry(spec, null))],
            _ => [.. Roster.Warriors.Where(item => (item.Health == WarriorHealth.Dead) == (Section.Selected == MemorialSection))
                .Select(item => new PilotEntry(item.Spec, item))]
        };
        RosterUi.Clear(_index);
        for (var i = 0; i < _visible.Length; i++)
        {
            var index = i;
            var (text, tooltip) = _visible[i] switch
            {
                OfficerEntry(var officer) => ($"{officer.Title}\n{officer.Name}", $"{officer.Rank} · {RosterUi.Money(officer.Salary)} a quarter"),
                PilotEntry(var spec, var warrior) => ($"“{spec.Callsign}”\n{spec.Name}", warrior?.Status ?? $"For hire · {RosterUi.Money(spec.Salary)} a quarter"),
                _ => throw new InvalidOperationException()
            };
            var button = Ui.Button(_index, text); button.CustomMinimumSize = new Vector2(0, 58);
            button.Pressed += () => { _selected = index; ShowCard(); };
            button.TooltipText = tooltip;
        }
        RosterUi.TrapFocus(this);
    }
    private void Move(int direction)
    {
        if (_visible.Length == 0) return;
        _selected = (_selected + direction + _visible.Length) % _visible.Length; ShowCard();
    }
    private void ShowCard()
    {
        PreviousButton.Disabled = NextButton.Disabled = _visible.Length < 2;
        _expertise.Visible = Selected is OfficerEntry;
        _hireProblem.Hide();
        if (_visible.Length == 0)
        {
            ActionButton.Hide(); Skills.Hide(); _portrait.Texture = null; _voice = _voiceFor = null; ShowVoice(); _position.Text = "0 / 0"; ShowHistory(null);
            (CardName.Text, _record.Text) = Section.Selected switch
            {
                OfficerSection => ("No specialists appointed", "Select Specialists for hire to view local candidates. Each post can be held by one specialist."),
                OfficerHireSection => !_campaign.Travel.InOrbit ? ("No specialists in transit", "Specialists can only be hired in orbit.")
                    : ("No specialists for hire here", "Check back another day or visit a populated system."),
                MemorialSection => ("No memorial records", "No MechWarriors have been lost."),
                HireSection => !_campaign.Travel.InOrbit ? ("No recruits in transit", "MechWarriors can only be hired where the DropShip is in orbit.")
                    : ("No MechWarriors for hire here", "No one is looking for work in this system today. Listings change from day to day."),
                _ => ("No active pilots", "Select Pilots for hire to view local candidates."),
            };
            RosterUi.TrapFocus(this); return;
        }
        _selected = Math.Clamp(_selected, 0, _visible.Length - 1);
        _position.Text = $"{_selected + 1} / {_visible.Length}";
        if (_visible[_selected] is OfficerEntry(var officer))
        {
            ShowOfficer(officer);
            RosterUi.TrapFocus(this);
            return;
        }
        var entry = (PilotEntry)_visible[_selected]; var spec = entry.Spec;
        _portrait.Texture = RosterUi.Portrait(spec); CardName.Text = $"“{spec.Callsign}”\n{spec.Name}";
        var salary = $"Salary: {RosterUi.Money(spec.Salary)} a quarter";
        ShowHistory(entry.Warrior);
        // A voice chosen but not applied stays chosen while the same MechWarrior is shown, and is dropped on turning the card.
        if (_voiceFor != spec.Id) { _voiceFor = spec.Id; _voice = spec.Voice; }
        ShowVoice();
        if (entry.Warrior is not { } warrior)
        {
            Skills.Hide();
            _record.Text = $"FOR HIRE · {spec.Experience}\n{salary}\n\n{RosterUi.SkillLines(spec)}";
            ShowHire(_campaign.HireCost(spec), _campaign.HireProblem(spec));
        }
        else
        {
            var assignment = Roster.Assignment(warrior.Id);
            var living = warrior.Health != WarriorHealth.Dead;
            Skills.Visible = living; if (living) Skills.Show(spec, warrior.Progress);
            _record.Text = $"{(living ? "" : RosterUi.SkillLines(spec) + "\n\n")}{spec.Experience}\n{warrior.Status}\n\nPiloting: {assignment?.Spec.DisplayName ?? "Unassigned"}\nDeployments: {warrior.Deployments}\nKills: {warrior.Kills}"
                + (warrior.Health == WarriorHealth.Dead ? "" : $"\n{salary}");
            ActionButton.Visible = warrior.Health != WarriorHealth.Dead;
            ActionButton.Text = "Dismiss";
            var foreign = assignment is not null && !Roster.Controls(_slot, assignment);
            ActionButton.Disabled = foreign;
            ActionButton.TooltipText = foreign ? "This MechWarrior pilots a BattleMech in another player's lance."
                : "Dismiss this MechWarrior for good. There is no refund, and they will not be available for hire again.";
        }
        RosterUi.TrapFocus(this);
    }

    private void ShowHire(HireCost cost, string? problem)
    {
        ActionButton.Text = $"Recruit · {RosterUi.Money(cost.Total)}"; ActionButton.Disabled = problem is not null;
        ActionButton.TooltipText = (problem is null ? "" : problem + "\n\n") + $"Hiring pays {RosterUi.Money(cost.Prorated)} for the {cost.DaysLeft} days left this quarter"
            + $" and a signing bonus of {RosterUi.Money(cost.SigningBonus)}, one quarter's salary.\nSalary: {RosterUi.Money(cost.Salary)} a quarter, from the next quarterly bill.";
        ActionButton.Show();
    }

    private void ShowOfficer(Officer officer)
    {
        Skills.Hide(); ShowHistory(null);
        _voice = _voiceFor = null; ShowVoice();
        _portrait.Texture = Ui.LoadTexture($"res://Assets/Roster/{officer.Portrait}.png") ?? RosterUi.PlaceholderPortrait;
        CardName.Text = $"{officer.Name}\n{officer.Rank}";
        var hiring = Section.Selected == OfficerHireSection;
        _record.Text = $"{(hiring ? "FOR HIRE" : "IN POST")} · {officer.Title}\n{RosterUi.Money(officer.Salary)} a quarter";
        // Preserve the hovered row when a campaign update refreshes the same card.
        if (_displayedSpecialist != officer)
        {
            _displayedSpecialist = officer;
            RosterUi.Clear(_expertise);
            Ui.Label(_expertise, "Expertise  ·  Hover for details", 14, Ui.Muted);
            var active = officer.Post == OfficerPost.Systems;
            foreach (var skill in officer.Expertise) _expertise.AddChild(new SpecialistSkillLabel(skill, active));
            if (!active) RosterUi.Text(_expertise, "Expertise effects are not yet active.", 14, Ui.Muted);
        }
        if (hiring)
        {
            var problem = _campaign.HireProblem(officer);
            if (problem is not null) { _hireProblem.Text = problem; _hireProblem.Show(); }
            ShowHire(_campaign.HireCost(officer), problem);
        }
        else
        {
            ActionButton.Show(); ActionButton.Disabled = false; ActionButton.Text = "Dismiss";
            ActionButton.TooltipText = "Permanently dismiss this specialist and vacate the post. There is no salary refund.";
        }
    }

    /// <summary>Fills the History tab for a member of the company, newest first; with no one, or a MechWarrior for hire, only the
    /// Record tab is offered.</summary>
    private void ShowHistory(RosterWarrior? warrior)
    {
        RosterUi.Clear(HistoryList);
        Tabs.SetTabHidden(HistoryTab, warrior is null);
        if (warrior is null) { Tabs.CurrentTab = RecordTab; return; }
        foreach (var item in warrior.History.Reverse())
        {
            var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 16); HistoryList.AddChild(row);
            var date = Ui.Label(row, ServiceRecord.DateText(item.Date), 14, Ui.Muted); date.CustomMinimumSize = new Vector2(110, 0);
            RosterUi.Text(row, ServiceRecord.Describe(item), 15).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        }
        if (warrior.RecordsSince is { } since) RosterUi.Text(HistoryList, ServiceRecord.EarlierNote(since), 14, Ui.Muted);
        else if (warrior.History.Count == 0) RosterUi.Text(HistoryList, "No service record yet.", 14, Ui.Muted);
    }
    /// <summary>Shows the chosen voice, and what can be done with it: any card plays it, but only an active MechWarrior's own (in co-op,
    /// one not in another player's lance) can be given another.</summary>
    private void ShowVoice()
    {
        var entry = Selected as PilotEntry;
        var chosen = PilotVoices.Find(_voice);
        _voiceBox.Visible = entry is not null;
        if (entry is null) return;
        if (_listed != entry.Spec.Gender)
        {
            _listed = entry.Spec.Gender; VoicePicker.Clear();
            foreach (var item in PilotVoices.For(entry.Spec.Gender)) VoicePicker.AddItem(item.Name, PilotVoices.All.IndexOf(item));
        }
        if (chosen is null) VoicePicker.Select(-1); else VoicePicker.Select(VoicePicker.GetItemIndex(PilotVoices.All.IndexOf(chosen)));
        var assignment = entry.Warrior is null ? null : Roster.Assignment(entry.Warrior.Id);
        var foreign = assignment is not null && !Roster.Controls(_slot, assignment);
        var editable = entry.Warrior is { Health: not WarriorHealth.Dead } && !foreign;
        VoicePicker.Disabled = !editable;
        VoicePicker.TooltipText = editable ? "Choose a voice to hear it; Apply keeps it."
            : entry.Warrior is null ? "A MechWarrior's voice can be changed once they are recruited."
            : foreign ? "This MechWarrior pilots a BattleMech in another player's lance." : "";
        VoicePlayButton.Disabled = chosen is null;
        VoiceApplyButton.Visible = VoiceResetButton.Visible = editable;
        VoiceApplyButton.Disabled = VoiceResetButton.Disabled = chosen is null || _voice == entry.Spec.Voice;
    }
    private void PlayVoice()
    {
        if (PilotVoices.Find(_voice) is { } chosen) SoundPlayer.For(this)?.PlayVoice(chosen.Clip(PilotVoices.ReportingForDuty));
    }
    private void ApplyVoice()
    {
        if (VoiceApplyButton.Disabled || SelectedId is not { } id || _voice is null) return;
        VoiceRequested?.Invoke(id, _voice);
    }
    private void Act()
    {
        if (ActionButton.Disabled || SelectedId is not { } id) return;
        if (Selected is OfficerEntry)
        {
            if (Section.Selected == OfficerHireSection) RecruitOfficerRequested?.Invoke(id); else DismissOfficerRequested?.Invoke(id);
        }
        else if (Selected is PilotEntry { Warrior: null }) RecruitRequested?.Invoke(id);
        else DismissRequested?.Invoke(id);
    }
    private void Layout()
    {
        if (_panel is null) return;
        var width = Math.Min(960, Size.X - 48); var height = Math.Min(590, Size.Y - 48);
        Ui.Place(_panel, (Size.X - width) / 2, (Size.Y - height) / 2, width, height);
    }
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (Visible && @event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        { RequestBack(); GetViewport().SetInputAsHandled(); }
    }
}
