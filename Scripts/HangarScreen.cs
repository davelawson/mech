using System.Collections.Immutable;
using System.Globalization;
using Godot;

namespace Mech;

/// <summary>Inventory and market tabs on the left, the selected mech as a blueprint with one panel per body part, and the pilot and summary on the right.</summary>
public partial class HangarScreen : Control
{
    public const float CompactWidth = 1100;
    public event Action? BackRequested;
    public event Action<string, string?>? AssignmentRequested;
    public event Action? WarriorDetailsRequested;
    public event Action? DeploymentRequested;
    public event Action? QuickLaunchRequested;
    public event Action? ApplyRequested;
    /// <summary>Moves a mech into a lance, or into the reserves (null).</summary>
    public event Action<string, int?>? LanceRequested;
    /// <summary>Orders a repair of a mech.</summary>
    public event Action<string, RepairScope>? RepairRequested;
    /// <summary>Cancels a mech's repair order.</summary>
    public event Action<string>? CancelRepairRequested;
    /// <summary>Opening the Market tab: the market is stocked, or rolled over to today.</summary>
    public event Action? MarketViewed;
    /// <summary>Buys a number of an item from the market straight into storage.</summary>
    public event Action<string, int>? BuyToStorageRequested;
    /// <summary>Opening the Mechs tab: the mech market is stocked, or brought up to today.</summary>
    public event Action? MechMarketViewed;
    /// <summary>Asks to buy the viewed mech from the mech market.</summary>
    public event Action<MechOffer>? BuyMechRequested;
    /// <summary>Asks to sell an owned mech.</summary>
    public event Action<string>? SellMechRequested;
    /// <summary>Shift+right-click buys this many into storage.</summary>
    public const int BulkPurchase = 5;
    /// <summary>The campaign, for the date and repair bays; null shows repair orders without dates or queue places.</summary>
    public Campaign? Campaign { get; set; }
    public Button RepairArmorButton { get; private set; } = null!;
    public Button RepairAllButton { get; private set; } = null!;
    public Button CancelRepairButton { get; private set; } = null!;
    /// <summary>The selected mech's repair order: under repair until a date, or queued.</summary>
    public Label RepairText { get; private set; } = null!;
    /// <summary>A mech with a repair order cannot change its loadout.</summary>
    public bool SelectedLocked => SelectedMech.Repair is not null;
    /// <summary>The local player's slot: its own lance is the one mechs join from the reserves.</summary>
    public int Slot { get; set; } = Campaign.LeaderSlot;
    /// <summary>Adds the selected mech to the player's lance, or returns it to the reserves.</summary>
    public Button LanceButton { get; private set; } = null!;
    public Label LanceText { get; private set; } = null!;
    /// <summary>The players' names by slot in a co-op campaign, naming whose lance each is; null in single-player.</summary>
    public IReadOnlyList<string>? LanceOwners { get; set; }
    /// <summary>Whether the local player may change the selected mech: one in their own lance or the reserves.</summary>
    public bool SelectedControlled => _roster.Controls(Slot, SelectedMech);
    public Button BackButton { get; private set; } = null!;
    public Button WarriorsButton { get; private set; } = null!;
    public Button DeploymentButton { get; private set; } = null!;
    public Button QuickLaunchButton { get; private set; } = null!;
    /// <summary>Why the current mission cannot be launched apart from pending loadout changes, or null when it can.</summary>
    public string? QuickLaunchBlock { get => _quickLaunchBlock; set { _quickLaunchBlock = value; UpdateQuickLaunch(); } }
    private string? _quickLaunchBlock = "Accept a mission from the office phone first.";
    public bool CanQuickLaunch => QuickLaunchBlock is null && !HasPendingChanges && HasMechs;
    public Button ApplyButton { get; private set; } = null!;
    public Button ResetButton { get; private set; } = null!;
    public OptionButton PilotPicker { get; private set; } = null!;
    public Button AssignButton { get; private set; } = null!;
    public Button UnassignButton { get; private set; } = null!;
    public List<Button> RosterButtons { get; } = [];
    /// <summary>The bottom-left drop list choosing whose mechs the roster strip shows: one item per lance, then the reserves.</summary>
    public OptionButton LancePicker { get; private set; } = null!;
    /// <summary>The lance the roster strip shows, or null for the reserves; it always holds the selected mech.</summary>
    public int? ShownLance { get; private set; }
    public OwnedMech SelectedMech => _roster.Mechs[_selected];
    /// <summary>The selected owned mech's id, or null when the company owns none.</summary>
    public string? SelectedMechId => HasMechs ? SelectedMech.Id : null;
    public bool HasMechs => _roster is not null && _roster.Mechs.Count > 0;
    /// <summary>A mech from the mech market shown read-only in the blueprint and summary instead of the selected owned mech.</summary>
    public MechOffer? ViewedOffer { get; private set; }
    /// <summary>Whether the blueprint and summary show something other than an owned mech: a mech for sale, or nothing when the
    /// company owns no mechs.</summary>
    public bool Browsing => ViewedOffer is not null || !HasMechs;
    public const int MechsTab = 2;
    /// <summary>The mech market where the DropShip orbits, as last viewed; null in transit, before it is viewed, or on a world with none.</summary>
    public SystemMechMarket? OrbitMechMarket => MarketSystemId is { } system ? Campaign?.MechMarket(system) : null;
    public VBoxContainer MechMarketList { get; private set; } = null!;
    /// <summary>The mech market's name and how many mechs it lists, above its lines.</summary>
    public Label MechMarketText { get; private set; } = null!;
    /// <summary>One line per mech for sale, grouped by weight class.</summary>
    public List<Button> MechOfferButtons { get; } = [];
    public Button BuyButton { get; private set; } = null!;
    public Button SellButton { get; private set; } = null!;
    /// <summary>Why the viewed mech cannot be bought, or null when it can.</summary>
    public string? BuyProblem => ViewedOffer is not { } offer ? "Choose a mech from the Mechs tab"
        : OrbitMechMarket?.Offer(offer.Id) is not { } listed || listed.MechId != offer.MechId ? "Already sold"
        : offer.Price > Cash ? "Not enough C-bills" : null;
    /// <summary>What the selected mech would sell for now.</summary>
    public SaleQuote SelectedSaleQuote => MechValue.Quote(SelectedMech);
    /// <summary>Why the selected mech cannot be sold, or null when it can.</summary>
    public string? SellProblem => !HasMechs ? "No mech selected" : !SelectedControlled ? "Another player's lance"
        : MarketSystemId is not { } system ? "Mechs can only be sold in orbit"
        : !SystemRatings.HasMarket(StarChart.Instance[system]) ? "No buyers on this world" : null;
    // The summary's owned-mech controls (pilot, lance, repairs, sale), hidden while browsing.
    private readonly List<Control> _ownedOnly = [];
    // The mech's figures in the summary, hidden when there is nothing to show.
    private readonly List<Control> _mechDetails = [];
    private OwnedMech? _offerMech;
    /// <summary>The selected mech as shown: its pending loadout, when it has one.</summary>
    public OwnedMech DisplayedMech => Displayed(SelectedMech);
    public bool HasPendingChanges => _pending.Count > 0;
    public int PendingMechCount => _pending.Count;
    public bool SelectedHasPendingChanges => _pending.ContainsKey(SelectedMech.Id);
    /// <summary>The selected mech's whole loadout, applied and pending.</summary>
    public LoadoutPlan SelectedPlan => _pending.GetValueOrDefault(SelectedMech.Id) ?? SelectedMech.Plan;
    public bool SelectedOverTonnageLimit => DisplayedMech.OverTonnageLimit;
    /// <summary>Company cash, against which pending purchases are checked; nothing is paid until a loadout is applied.</summary>
    public long Cash { get => _cash; set { _cash = value; ShowFunds(); } }
    private long _cash;
    /// <summary>The small panel at the top of the hangar showing the company's cash.</summary>
    public PanelContainer FundsPanel { get; private set; } = null!;
    public Label FundsText { get; private set; } = null!;
    public static readonly Color FundsCovered = new("8fc77e"), FundsShort = new("ff6c63");
    /// <summary>The next quarterly payment: the bill due now while one is pending, otherwise the projected bill; 0 without a campaign.</summary>
    public long NextPayment => Campaign is not { } campaign ? 0 : campaign.PaymentPending ? campaign.PaymentDue : campaign.ProjectedBill;
    /// <summary>Whether cash falls short of the next quarterly payment.</summary>
    public bool FundsInsufficient => Cash < NextPayment;
    /// <summary>"Next quarterly payment: 312,000 C-bills · due in 47 days", or "… · due now" while the bill is pending.</summary>
    public string FundsTooltip => Campaign is not { } campaign ? ""
        : campaign.PaymentPending ? $"Quarterly payment: {Money(campaign.PaymentDue)} · due now"
        : $"Next quarterly payment: {Money(campaign.ProjectedBill)} · due in {campaign.DaysUntilQuarter} day{(campaign.DaysUntilQuarter == 1 ? "" : "s")}";
    /// <summary>The system whose market is open, or null while the DropShip is in transit.</summary>
    public string? MarketSystemId { get; private set; }
    /// <summary>Storage ids of the items the selected mech's pending loadout buys from the market.</summary>
    public IReadOnlyList<string> SelectedPurchases => Purchases(SelectedMech.Id);
    public long SelectedPurchaseCost => EquipmentMarket.PurchaseCost(SelectedPurchases, _roster);
    public long PendingPurchaseCost => _purchases.Keys.Sum(id => EquipmentMarket.PurchaseCost(Purchases(id), _roster));
    public bool SelectedAffordable => SelectedPurchaseCost <= Cash;
    /// <summary>The market where the DropShip orbits, as last viewed; null in transit, before it is viewed, or on a world with none.</summary>
    public SystemMarket? OrbitMarket => MarketSystemId is { } system ? Campaign?.Market(system) : null;
    /// <summary>"Only 2 Medium Laser left in the market" when the selected mech's purchases exceed the market's stock.</summary>
    public string? SelectedShortage => SelectedPurchases.Count == 0 ? null : OrbitMarket is { } market ? market.Shortage(SelectedPurchases) : "No market here";
    /// <summary>"Not enough Medium Laser in storage" when storage, with what the selected mech's pending loadout takes out and buys,
    /// lacks a spare it installs, as when a co-op player's refit has taken the last one.</summary>
    public string? SelectedStorageShortage => !SelectedHasPendingChanges ? null : PendingStorageChange(SelectedMech.Id)
        .Where(pair => _roster.Stored(pair.Key) + pair.Value < 0).Select(pair => $"Not enough {StorageCatalog.Describe(pair.Key)!.Name} in storage")
        .FirstOrDefault();
    public bool SelectedCanApply => !Browsing && SelectedHasPendingChanges && !SelectedOverTonnageLimit && SelectedAffordable && SelectedControlled && !SelectedLocked
        && SelectedShortage is null && SelectedStorageShortage is null;
    /// <summary>How many of an item the market holds beyond every mech's pending purchases.</summary>
    public int MarketLeft(string storageId) => (OrbitMarket?.Stock(storageId) ?? 0) - _purchases.Keys.Sum(id => Purchases(id).Count(item => item == storageId));
    public MechPreview Preview { get; private set; } = null!;
    public bool ArtworkLoaded => _background.Texture is not null;
    public IReadOnlyDictionary<MechLocation, HangarLocationPanel> LocationPanels => _locations;
    public PanelContainer StoragePanel { get; private set; } = null!;
    /// <summary>The left column's Inventory and Market tabs.</summary>
    public TabContainer StorageTabs { get; private set; } = null!;
    public VBoxContainer MarketList { get; private set; } = null!;
    /// <summary>The market's name and ratings and the pending purchases' total, above the market lines.</summary>
    public Label MarketText { get; private set; } = null!;
    public PanelContainer SummaryPanel { get; private set; } = null!;
    public ScrollContainer Board { get; private set; } = null!;
    public VBoxContainer StorageList { get; private set; } = null!;
    public Label SpeedText { get; private set; } = null!;
    public HangarConditionBar ArmorBar { get; private set; } = null!;
    public HangarConditionBar StructureBar { get; private set; } = null!;
    /// <summary>Heat sunk over the most heat the mech can generate, both per second.</summary>
    public HangarConditionBar CoolingBar { get; private set; } = null!;
    public Label TonnageText { get; private set; } = null!;
    /// <summary>"⚠ Over Tonnage" or "⚠ Under Tonnage" above the blueprint while the selected mech is off its rated tonnage: yellow, or
    /// red when it is too heavy to apply.</summary>
    public Label TonnageWarningText { get; private set; } = null!;
    private CenterContainer _tonnageStrip = null!;
    public bool Compact => Size.X < CompactWidth;
    private ForceRoster _roster = null!;
    private int _selected;
    private TextureRect _background = null!;
    private Label _mechName = null!;
    private Label _mechClass = null!;
    private Label _mechStatus = null!;
    private Label _pilot = null!;
    /// <summary>The assigned pilot's skills with their progress bars.</summary>
    public SkillBars PilotSkills { get; private set; } = null!;
    private TextureRect _portrait = null!;
    private Control _boardContent = null!;
    private HBoxContainer _rosterButtons = null!;
    private ScrollContainer _rosterScroll = null!;
    private readonly Dictionary<MechLocation, HangarLocationPanel> _locations = [];
    private readonly List<string> _pilotIds = [];
    // Pending loadouts by mech id, with the preview mech each one displays.
    private readonly Dictionary<string, LoadoutPlan> _pending = [];
    private readonly Dictionary<string, OwnedMech> _previews = [];
    // Installed item ids in each pending loadout that are bought from the market rather than taken from storage.
    private readonly Dictionary<string, ImmutableHashSet<string>> _purchases = [];
    private int _debugHardpoint;
    private Label? _debugMount;

    public override void _Ready()
    {
        _background = RosterUi.Picture(this, "res://Assets/Roster/hangar-background.png", Vector2.Zero);
        _background.StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered;
        var tint = new ColorRect { Color = new Color(0, .02f, .04f, .62f), MouseFilter = MouseFilterEnum.Ignore };
        tint.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); AddChild(tint);
        Preview = new MechPreview { Blueprint = true }; AddChild(Preview);
        if (OS.IsDebugBuild())
        {
            _debugMount = new Label { Position = new(12, 12), MouseFilter = MouseFilterEnum.Ignore, Visible = false };
            _debugMount.AddThemeColorOverride("font_color", Ui.Gold); Preview.AddChild(_debugMount);
        }
        Board = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, MouseFilter = MouseFilterEnum.Pass };
        AddChild(Board);
        _boardContent = new Control { MouseFilter = MouseFilterEnum.Pass }; Board.AddChild(_boardContent);
        foreach (var location in UnitLocations.Mech)
        {
            var panel = new HangarLocationPanel(location); _boardContent.AddChild(panel); _locations[location] = panel;
            panel.Dropped += (id, purchase, mount) => Install(id, location, mount, purchase);
            panel.ArmorChanged += (rear, points) => ChangeArmor(location, rear, points);
        }
        _tonnageStrip = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore }; AddChild(_tonnageStrip);
        TonnageWarningText = new Label { Visible = false, MouseFilter = MouseFilterEnum.Pass };
        TonnageWarningText.AddThemeFontSizeOverride("font_size", 16); _tonnageStrip.AddChild(TonnageWarningText);
        FundsPanel = Panel(); FundsPanel.Name = "Funds";
        FundsText = Ui.Label(FundsPanel, "", 14); FundsText.HorizontalAlignment = HorizontalAlignment.Center;
        FundsText.MouseFilter = MouseFilterEnum.Ignore;
        BackButton = Ui.Sound(Ui.Button(this, "Back to office"), Cue.UiCancel); BackButton.Pressed += () => BackRequested?.Invoke();

        StoragePanel = Panel();
        StorageTabs = new TabContainer { SizeFlagsVertical = SizeFlags.ExpandFill }; StoragePanel.AddChild(StorageTabs);
        var storage = RosterUi.Scroll(StorageTabs); storage.GetParent<Control>().Name = "Inventory";
        storage.AddThemeConstantOverride("separation", 4);
        StorageList = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        StorageList.AddThemeConstantOverride("separation", 2); storage.AddChild(StorageList);
        var market = RosterUi.Scroll(StorageTabs); market.GetParent<Control>().Name = "Market";
        StorageTabs.TabChanged += tab =>
        {
            if (tab == MarketTab) MarketViewed?.Invoke();
            else if (tab == MechsTab) MechMarketViewed?.Invoke();
            // Leaving the Mechs tab returns to the selected owned mech.
            if (tab != MechsTab && ViewedOffer is not null) { ViewedOffer = null; Refresh(); }
        };
        market.AddThemeConstantOverride("separation", 4);
        MarketText = RosterUi.Text(market, "", 12, Ui.Muted);
        MarketList = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        MarketList.AddThemeConstantOverride("separation", 2); market.AddChild(MarketList);
        var mechs = RosterUi.Scroll(StorageTabs); mechs.GetParent<Control>().Name = "Mechs";
        mechs.AddThemeConstantOverride("separation", 4);
        MechMarketText = RosterUi.Text(mechs, "", 12, Ui.Muted);
        MechMarketList = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        MechMarketList.AddThemeConstantOverride("separation", 4); mechs.AddChild(MechMarketList);

        SummaryPanel = Panel();
        var summary = RosterUi.Scroll(SummaryPanel);
        summary.AddThemeConstantOverride("separation", 6);
        var pilotRow = new HBoxContainer(); pilotRow.AddThemeConstantOverride("separation", 8); summary.AddChild(pilotRow);
        _portrait = RosterUi.Picture(pilotRow, "", new Vector2(72, 72));
        var pilotText = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; pilotText.AddThemeConstantOverride("separation", 2); pilotRow.AddChild(pilotText);
        _pilot = RosterUi.Text(pilotText, "", 13); _pilot.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        PilotSkills = new SkillBars { FontSize = 13 }; pilotText.AddChild(PilotSkills);
        PilotPicker = new OptionButton { ClipText = true, FitToLongestItem = false }; summary.AddChild(PilotPicker);
        PilotPicker.ItemSelected += _ => UpdateAssignmentAction();
        var actions = new HBoxContainer(); actions.AddThemeConstantOverride("separation", 6); summary.AddChild(actions);
        AssignButton = Ui.Button(actions, "Assign warrior"); AssignButton.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AssignButton.Pressed += () => { if (PilotPicker.Selected >= 0 && PilotPicker.Selected < _pilotIds.Count) AssignmentRequested?.Invoke(SelectedMech.Id, _pilotIds[PilotPicker.Selected]); };
        UnassignButton = Ui.Button(actions, "Unassign"); UnassignButton.Pressed += () => AssignmentRequested?.Invoke(SelectedMech.Id, null);
        WarriorsButton = Ui.Button(summary, "View personnel"); WarriorsButton.Pressed += () => WarriorDetailsRequested?.Invoke();
        var lanceRow = new HBoxContainer(); lanceRow.AddThemeConstantOverride("separation", 6); summary.AddChild(lanceRow);
        LanceText = RosterUi.Text(lanceRow, "", 13); LanceText.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        LanceButton = Ui.Button(lanceRow, "");
        LanceButton.Pressed += () => LanceRequested?.Invoke(SelectedMech.Id, SelectedMech.Lance is null ? Slot : null);
        summary.AddChild(new HSeparator());
        _mechName = RosterUi.Text(summary, "", 20, Ui.Gold);
        TonnageText = RosterUi.Text(summary, "", 20);
        _mechClass = RosterUi.Text(summary, "", 11, Ui.Muted);
        _mechStatus = RosterUi.Text(summary, "", 13, new Color("a5c4a5"));
        SpeedText = RosterUi.Text(summary, "", 13);
        ArmorBar = new HangarConditionBar(); summary.AddChild(ArmorBar);
        StructureBar = new HangarConditionBar(); summary.AddChild(StructureBar);
        CoolingBar = new HangarConditionBar(); summary.AddChild(CoolingBar);
        var repairs = new HBoxContainer(); repairs.AddThemeConstantOverride("separation", 6); summary.AddChild(repairs);
        RepairArmorButton = Ui.Button(repairs, "Repair Armor"); RepairArmorButton.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        RepairArmorButton.Pressed += () => RequestRepair(RepairScope.Armor);
        RepairAllButton = Ui.Button(repairs, "Repair All"); RepairAllButton.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        RepairAllButton.Pressed += () => RequestRepair(RepairScope.All);
        RepairText = RosterUi.Text(repairs, "", 13, HangarLocationPanel.Warning); RepairText.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        RepairText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        CancelRepairButton = Ui.Sound(Ui.Button(repairs, "Cancel Repair"), Cue.UiCancel);
        CancelRepairButton.Pressed += () => { if (SelectedMech.Repair is not null && SelectedControlled) CancelRepairRequested?.Invoke(SelectedMech.Id); };
        SellButton = Ui.Button(summary, "Sell Mech");
        SellButton.Pressed += () => { if (!Browsing && SellProblem is null) SellMechRequested?.Invoke(SelectedMech.Id); };
        BuyButton = Ui.Sound(Ui.Button(summary, "Buy"), Cue.UiConfirm);
        BuyButton.Pressed += () => { if (BuyProblem is null) BuyMechRequested?.Invoke(ViewedOffer!); };
        _ownedOnly.AddRange([pilotRow, PilotPicker, actions, WarriorsButton, lanceRow, repairs, SellButton]);
        _mechDetails.AddRange([TonnageText, _mechClass, SpeedText, ArmorBar, StructureBar, CoolingBar]);

        DeploymentButton = Ui.Button(this, "Simulate Deployment");
        DeploymentButton.Pressed += () => DeploymentRequested?.Invoke();
        QuickLaunchButton = Ui.Sound(Ui.Button(this, "Quick Launch"), Cue.UiConfirm);
        QuickLaunchButton.Pressed += () => { if (CanQuickLaunch) QuickLaunchRequested?.Invoke(); };
        ResetButton = Ui.Button(this, "Reset"); ResetButton.Pressed += ResetSelected;
        ApplyButton = Ui.Sound(Ui.Button(this, "Apply"), Cue.UiConfirm); ApplyButton.Pressed += () => { if (SelectedCanApply) ApplyRequested?.Invoke(); };
        LancePicker = new OptionButton { ClipText = true, FitToLongestItem = false }; AddChild(LancePicker);
        LancePicker.ItemSelected += item => ShowLance(item < _roster.LanceCount ? (int)item : null);
        _rosterScroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Auto, VerticalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(_rosterScroll); _rosterButtons = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _rosterButtons.AddThemeConstantOverride("separation", 8); _rosterScroll.AddChild(_rosterButtons);
        Resized += Layout; Layout(); Hide();
    }
    private void RequestRepair(RepairScope scope)
    {
        if (RepairProblem(scope) is null) RepairRequested?.Invoke(SelectedMech.Id, scope);
    }
    /// <summary>What a repair of the selected mech would take, using the spares storage holds beyond every pending loadout change.</summary>
    public RepairEstimate? SelectedRepair(RepairScope scope)
    {
        var counts = StorageCounts();
        return Repairs.Quote(_roster, SelectedMech, Repairs.Estimate(SelectedMech, scope, id => counts.GetValueOrDefault(id)));
    }
    /// <summary>Why the selected mech cannot be ordered this repair, or null when it can.</summary>
    public string? RepairProblem(RepairScope scope)
    {
        var mech = SelectedMech;
        if (!SelectedControlled) return "Another player's lance";
        if (mech.Repair is not null) return "Already ordered";
        if (SelectedHasPendingChanges) return "Apply or reset loadout changes first.";
        if (SelectedRepair(scope) is not { } estimate) return scope == RepairScope.Armor ? "No armor to repair" : "Nothing to repair";
        if (!estimate.Doable) return $"Missing parts: {Repairs.PartsText(estimate.MissingParts)}";
        return estimate.Cost > Cash ? $"{RepairDetails(estimate)}\nNot enough C-bills" : null;
    }
    /// <summary>The work line by line, then "N days · X C-bills".</summary>
    public static string RepairDetails(RepairEstimate estimate) => string.Join("\n", estimate.Lines.Append(Repairs.Text(estimate)));
    private void UpdateRepair()
    {
        var mech = SelectedMech; var order = mech.Repair;
        RepairArmorButton.Visible = RepairAllButton.Visible = order is null;
        RepairText.Visible = CancelRepairButton.Visible = order is not null;
        if (order is not null)
        {
            RepairText.Text = RepairStatus(mech);
            CancelRepairButton.Text = order.Refit ? "Cancel Refit" : "Cancel Repair";
            CancelRepairButton.Disabled = !SelectedControlled;
            CancelRepairButton.TooltipText = !SelectedControlled ? "Another player's lance"
                : order.Refit ? "Keeps the current loadout; reserved spares return to storage"
                : order.Started is null ? "Nothing has been paid yet" : $"Work has started: the {Money(order.Cost)} paid is forfeited";
            return;
        }
        foreach (var (button, scope) in new[] { (RepairArmorButton, RepairScope.Armor), (RepairAllButton, RepairScope.All) })
        {
            var problem = RepairProblem(scope);
            button.Disabled = problem is not null;
            button.FocusMode = problem is null ? FocusModeEnum.All : FocusModeEnum.None;
            button.TooltipText = problem ?? RepairDetails(SelectedRepair(scope)!)
                + (Campaign is { } campaign && campaign.ActiveRepairs >= RepairTuning.Bays ? "\nWaits for a free repair bay" : "\nPaid when work starts");
        }
    }
    /// <summary>"Under repair · completes 12 JAN 3025" or "Refitting · completes …", or where a queued order stands.</summary>
    public string RepairStatus(OwnedMech mech)
    {
        if (mech.Repair is not { } order) return "";
        var queued = order.Refit ? "Refit queued" : "Repair queued";
        if (order.Completes is { } done)
            return $"{(order.Refit ? "Refitting" : "Under repair")} · completes {done.ToString("dd MMM yyyy", CultureInfo.InvariantCulture).ToUpperInvariant()}";
        if (Campaign is not { } campaign) return queued;
        var ahead = campaign.RepairsAhead(mech);
        return ahead > 0 ? $"{queued} · {ahead} ahead" : campaign.ActiveRepairs >= RepairTuning.Bays || order.Cost == 0 ? $"{queued} · next for a bay"
            : $"{queued} · needs {Money(order.Cost)}";
    }
    /// <summary>The refit the selected mech's pending changes would order, or null when they change nothing.</summary>
    public RepairEstimate? SelectedRefit => SelectedHasPendingChanges && !SelectedOverTonnageLimit ? Repairs.Quote(_roster, SelectedMech, Repairs.RefitEstimate(SelectedMech, SelectedPlan)) : null;
    /// <summary>The refit's work line by line, then its days and when it starts.</summary>
    public string RefitDetails(RepairEstimate estimate) => string.Join("\n", estimate.Lines.Append($"Refit · {Repairs.DaysText(estimate.Days)}")
        .Append(Campaign is { } campaign && campaign.ActiveRepairs >= RepairTuning.Bays ? "Waits for a free repair bay" : "Starts today in a repair bay"));
    public const int MarketTab = 1;
    /// <summary>Buys items from the market into storage: Shift buys <see cref="BulkPurchase"/>, as many as the market holds and the
    /// company can afford. Returns whether anything was bought.</summary>
    public bool BuyToStorage(string storageId, bool bulk = false)
    {
        if (OrbitMarket is null || MarketTuning.Spec(storageId) is not { } spec) return false;
        var count = Math.Min(bulk ? BulkPurchase : 1, MarketLeft(storageId));
        while (count > 0 && EquipmentMarket.PurchaseCost(storageId, count, _roster.Has(Specialty.Wholesale)) > Cash) count--;
        if (count <= 0) return false;
        BuyToStorageRequested?.Invoke(storageId, count);
        return true;
    }
    private PanelContainer Panel()
    { var panel = new PanelContainer(); panel.AddThemeStyleboxOverride("panel", Ui.Box(new Color(.045f, .07f, .065f, .9f), Ui.Line)); AddChild(panel); return panel; }
    /// <summary>Opens the hangar on a roster, with the market of the system the DropShip orbits (none in transit) and the company's cash.</summary>
    public void Open(ForceRoster roster, string? marketSystemId = null, long cash = 0)
    {
        if (!ReferenceEquals(_roster, roster)) { _selected = 0; AbandonPending(); }
        // The mech viewed in the mech market is forgotten on leaving; the market itself may since have changed.
        ViewedOffer = null; _offerMech = null;
        _roster = roster; MarketSystemId = marketSystemId; Cash = cash; _selected = Math.Clamp(_selected, 0, Math.Max(0, roster.Mechs.Count - 1)); Board.Visible = true; Show();
        // Opening shows the player's own lance, or the first group with mechs when it has none.
        var shown = Enumerable.Range(0, roster.LanceCount).Select(lance => (int?)lance).Append(null)
            .Prepend(Slot).FirstOrDefault(lance => roster.Mechs.Any(mech => mech.Lance == lance), Slot);
        if (HasMechs && roster.Mechs[_selected].Lance != shown) _selected = roster.Mechs.ToList().FindIndex(mech => mech.Lance == shown);
        ShownLance = shown;
        BuildRosterButtons();
        ShowStorage(); ShowMarket(); ShowMechMarket(); ShowFunds();
        Select(_selected); Layout(); BackButton.CallDeferred(Control.MethodName.GrabFocus);
        // A company with no mechs opens on the mech market, where it can buy one.
        if (!HasMechs && StorageTabs.CurrentTab != MechsTab) StorageTabs.CurrentTab = MechsTab;
        else if (StorageTabs.CurrentTab == MarketTab) MarketViewed?.Invoke();
        else if (StorageTabs.CurrentTab == MechsTab) MechMarketViewed?.Invoke();
    }
    /// <summary>Takes a newer copy of the company, as a co-op player receives it from the leader, keeping the selection and the
    /// pending changes that still apply to it.</summary>
    public void Rebind(ForceRoster roster, string? marketSystemId, long cash)
    {
        if (_roster is null) return;
        var selected = SelectedMechId;
        if (marketSystemId != MarketSystemId) { ViewedOffer = null; _offerMech = null; }
        _roster = roster; MarketSystemId = marketSystemId; Cash = cash; _previews.Clear();
        foreach (var id in _pending.Keys.ToArray())
        {
            var mech = roster.Mechs.SingleOrDefault(item => item.Id == id);
            var valid = mech is not null && roster.Controls(Slot, mech);
            if (valid) try { _ = mech!.WithLoadout(_pending[id]); } catch (ArgumentException) { valid = false; }
            if (!valid) { _pending.Remove(id); _purchases.Remove(id); }
        }
        _selected = Math.Max(0, roster.Mechs.ToList().FindIndex(item => item.Id == selected));
        if (RosterButtons.Count != roster.Mechs.Count) BuildRosterButtons();
        if (IsVisibleInTree()) { Refresh(); Layout(); }
    }
    private void BuildRosterButtons()
    {
        var roster = _roster;
        RosterUi.Clear(_rosterButtons); RosterButtons.Clear();
        for (var i = 0; i < roster.Mechs.Count; i++)
        {
            var index = i; var mech = roster.Mechs[i];
            var button = Ui.Button(_rosterButtons, "");
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill; button.CustomMinimumSize = new Vector2(150, 54);
            // Kept at 54 pixels from the strip's top, level with the action buttons; the scroll bar takes the space beneath.
            button.SizeFlagsVertical = SizeFlags.ShrinkBegin;
            // Small enough for a third line, the damage notice, inside the 54-pixel button.
            button.AddThemeFontSizeOverride("font_size", RosterFontSize); button.AddThemeConstantOverride("line_spacing", -3);
            button.Pressed += () => SelectMech(index); RosterButtons.Add(button);
        }
    }
    private OwnedMech Displayed(OwnedMech mech)
    {
        if (!_pending.TryGetValue(mech.Id, out var plan)) return mech;
        if (!_previews.TryGetValue(mech.Id, out var preview)) _previews[mech.Id] = preview = mech.WithLoadout(plan);
        return preview;
    }
    /// <summary>The roster as the hangar shows it, pending loadouts included, detached from the company.</summary>
    public ForceRoster PendingRoster() => _roster.WithLoadouts(_pending);
    /// <summary>Storage ids of the items a mech's pending loadout buys from the market.</summary>
    private List<string> Purchases(string mechId) =>
        _purchases.TryGetValue(mechId, out var bought) && _pending.TryGetValue(mechId, out var plan)
            ? [.. plan.Installed.Where(item => bought.Contains(item.Id)).Select(item => item.StorageId)] : [];
    /// <summary>Takes a removable item out of the selected mech's pending loadout; the items below it in its location move up. A
    /// pending purchase taken out is simply not bought.</summary>
    public bool Remove(string itemId)
    {
        if (Browsing || !SelectedControlled || SelectedLocked) return false;
        var plan = SelectedPlan;
        if (plan.Installed.FirstOrDefault(item => item.Id == itemId) is { } installed) Change(plan with { Installed = plan.Installed.Remove(installed) });
        else if (Loadout.Removable(SelectedMech.Definition, itemId) && !plan.Removed.Contains(itemId)) Change(plan with { Removed = plan.Removed.Add(itemId) });
        else return false;
        return true;
    }
    /// <summary>Installs a spare from storage, or one bought from the market, in the first empty slots of a location of the selected
    /// mech, as a pending change; a purchase is paid for when the loadout is applied. A non-weapon dropped on a weapon mount covers
    /// it; weapons always take a mount of their own class.</summary>
    public bool Install(string storageId, MechLocation location, HardpointClass? mount = null, bool purchase = false)
    {
        if (InstallProblem(storageId, location, purchase) is not null) return false;
        var plan = SelectedPlan; var id = Loadout.NextId(SelectedMech.Installed.Concat(plan.Installed));
        if (storageId.StartsWith("weapon:", StringComparison.Ordinal)) mount = null;
        if (purchase) _purchases[SelectedMech.Id] = _purchases.GetValueOrDefault(SelectedMech.Id, []).Add(id);
        Change(plan with { Installed = plan.Installed.Add(new(id, storageId, location, mount)) });
        return true;
    }
    /// <summary>Changes the installed front or rear armor of a location of the selected mech by whole stock points, as a pending
    /// change, within zero and the location's armor limit. Returns whether the armor changed.</summary>
    public bool ChangeArmor(MechLocation location, bool rear, int points)
    {
        if (Browsing || !SelectedControlled || SelectedLocked) return false;
        var shown = DisplayedMech.Spec.Locations.Single(item => item.Location == location);
        if (rear && !EquipmentRules.HasRearArmor(location)) return false;
        var limit = EquipmentRules.ArmorLimit(shown);
        var front = rear ? shown.Armor : Math.Clamp(shown.Armor + points * CombatRules.DamageScale, 0, limit - shown.RearArmor);
        var back = rear ? Math.Clamp(shown.RearArmor + points * CombatRules.DamageScale, 0, limit - shown.Armor) : shown.RearArmor;
        if (front == shown.Armor && back == shown.RearArmor) return false;
        var stock = SelectedMech.Definition.Locations.Single(item => item.Location == location);
        var plan = SelectedPlan; var fits = plan.Armor.Where(item => item.Location != location);
        if (front != stock.Armor || back != stock.RearArmor) fits = fits.Append(new(location, front, back));
        Change(plan with { Armor = [.. fits] });
        return true;
    }
    /// <summary>Why a spare from storage, or an item bought from the market, cannot go in a location of the selected mech as shown,
    /// or null when it can.</summary>
    public string? InstallProblem(string storageId, MechLocation location, bool purchase = false) =>
        Browsing ? "Select one of your mechs" : !SelectedControlled ? "Another player's lance" : SelectedLocked ? "Under repair" : purchase ? (OrbitMarket is null ? "No market here"
                : MarketLeft(storageId) <= 0 ? "None left in the market" : Loadout.InstallProblem(DisplayedMech, storageId, location))
            : StorageCounts().GetValueOrDefault(storageId) <= 0 ? "None in storage" : Loadout.InstallProblem(DisplayedMech, storageId, location);
    private void Change(LoadoutPlan plan)
    {
        var mech = SelectedMech;
        if (!SelectedControlled || SelectedLocked) return;
        if (plan.SameAs(mech.Plan)) _pending.Remove(mech.Id); else _pending[mech.Id] = plan;
        // Purchases last only as long as their items stay in the pending loadout.
        if (_purchases.TryGetValue(mech.Id, out var bought))
        {
            bought = bought.Intersect(_pending.TryGetValue(mech.Id, out var kept) ? kept.Installed.Select(item => item.Id) : []);
            if (bought.IsEmpty) _purchases.Remove(mech.Id); else _purchases[mech.Id] = bought;
        }
        _previews.Remove(mech.Id); Refresh();
    }
    /// <summary>Storage as the selected mech's refit can use it: items its pending loadout takes out are in it, since they can go
    /// back in elsewhere in the same refit, and spares other mechs' pending loadouts take from storage are already out of it. Items
    /// taken out of other mechs only reach storage when their refits complete. Pending purchases never touch it.</summary>
    public Dictionary<string, int> StorageCounts()
    {
        var counts = _roster.Storage.ToDictionary(entry => entry.Id, entry => entry.Count, StringComparer.Ordinal);
        foreach (var id in _pending.Keys)
            foreach (var (stored, count) in PendingStorageChange(id))
                if (id == SelectedMech.Id || count < 0) counts[stored] = counts.GetValueOrDefault(stored) + count;
        foreach (var id in counts.Where(pair => pair.Value == 0 && _roster.Storage.All(entry => entry.Id != pair.Key)).Select(pair => pair.Key).ToArray())
            counts.Remove(id);
        return counts;
    }
    /// <summary>What a mech's pending loadout does to storage, item by item: what it takes out and buys, less what it installs.</summary>
    private Dictionary<string, int> PendingStorageChange(string mechId) =>
        _roster.Mechs.Single(mech => mech.Id == mechId).StorageChange(_pending[mechId]).Concat(Purchases(mechId).Select(item => (Id: item, Count: 1)))
            .GroupBy(change => change.Id, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.Sum(change => change.Count), StringComparer.Ordinal);
    /// <summary>A right click over a location panel's slots removes the item there when it is removable. Returns
    /// whether the click landed on a slot, so it does not also go back.</summary>
    public bool RightClick(Vector2 viewportPosition)
    {
        if (_roster is null || !Board.IsVisibleInTree()) return false;
        foreach (var panel in _locations.Values)
        {
            var local = panel.GetGlobalTransformWithCanvas().AffineInverse() * viewportPosition;
            if (!new Rect2(Vector2.Zero, panel.Size).HasPoint(local) || panel.BlockAt(local) is not { } block) continue;
            if (block.ItemId is { } id && Loadout.Removable(block.Kind)) Remove(id);
            return true;
        }
        // A right click on a market line buys into storage rather than going back.
        if (StorageTabs.CurrentTab == MarketTab && MarketList.IsVisibleInTree())
            foreach (var line in MarketList.GetChildren().OfType<HangarStorageLine>())
                if (line.GetGlobalRect().HasPoint(viewportPosition))
                { BuyToStorage(line.Item.Id, Input.IsKeyPressed(Key.Shift)); return true; }
        return false;
    }
    public void ResetSelected()
    {
        if (!_pending.Remove(SelectedMech.Id)) return;
        _purchases.Remove(SelectedMech.Id); _previews.Remove(SelectedMech.Id); Refresh();
    }
    /// <summary>Called once the selected mech's pending loadout has been applied to the company.</summary>
    public void CommitSelected()
    {
        _pending.Remove(SelectedMech.Id); _purchases.Remove(SelectedMech.Id); _previews.Remove(SelectedMech.Id); Refresh();
    }
    public void AbandonPending() { _pending.Clear(); _purchases.Clear(); _previews.Clear(); }
    public void Refresh()
    {
        if (_roster is null) return;
        // Salvage can add mechs to the roster while the hangar is open behind a battle.
        if (RosterButtons.Count != _roster.Mechs.Count) BuildRosterButtons();
        _selected = Math.Clamp(_selected, 0, Math.Max(0, _roster.Mechs.Count - 1));
        ShowStorage(); ShowMarket(); ShowMechMarket(); ShowFunds(); Select(_selected);
    }
    /// <summary>Selects an owned mech from the roster strip, leaving any mech viewed in the mech market.</summary>
    public void SelectMech(int index)
    {
        ViewedOffer = null; _offerMech = null;
        Select(index);
    }
    /// <summary>Shows a mech for sale read-only in the blueprint and summary, with Buy.</summary>
    public void ViewOffer(MechOffer offer)
    {
        ViewedOffer = offer; _offerMech = null;
        Refresh();
    }
    /// <summary>Stops showing a mech for sale, returning to the selected owned mech.</summary>
    public void LeaveOffer() { ViewedOffer = null; _offerMech = null; Refresh(); }
    /// <summary>Selects the owned mech with this id, leaving the mech market; false when there is none.</summary>
    public bool SelectMech(string mechId)
    {
        var index = _roster.Mechs.ToList().FindIndex(mech => mech.Id == mechId);
        if (index < 0) return false;
        ViewedOffer = null; _offerMech = null; _selected = index;
        Refresh();
        return true;
    }
    /// <summary>Forgets a sold mech's pending loadout changes and purchases.</summary>
    public void Forget(string mechId) { _pending.Remove(mechId); _purchases.Remove(mechId); _previews.Remove(mechId); }
    /// <summary>The sale confirmation's text: the price worked out, then what else the sale does.</summary>
    public string SaleDetails(OwnedMech mech)
    {
        var lines = new List<string>(MechValue.Quote(mech).Lines) { "" };
        if (_roster.Pilot(mech) is { } pilot) lines.Add($"“{pilot.Spec.Callsign}” {pilot.Spec.Name} will be unassigned and stays with the company.");
        if (mech.Repair is { } order)
            lines.Add(order.Refit ? "The refit order is cancelled; its reserved spares return to storage."
                : order.Started is null ? "The queued repair is cancelled at no cost; its parts return to storage."
                : $"The repair under way is cancelled: the {Money(order.Cost)} paid is forfeited.");
        if (_pending.ContainsKey(mech.Id)) lines.Add("Unapplied loadout changes are discarded.");
        lines.Add("Everything installed goes with it. The sale cannot be undone.");
        return string.Join("\n", lines);
    }
    /// <summary>Space shows or hides the location panels over the mech preview; Tab cycles the preview
    /// gait still → walking → running → standing up.</summary>
    public bool HandleKey(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.Space or Key.Tab } key) return false;
        if (key.Keycode == Key.Tab) Preview.Gait = (PreviewGait)(((int)Preview.Gait + 1) % Enum.GetValues<PreviewGait>().Length);
        else Board.Visible = !Board.Visible;
        return true;
    }
    /// <summary>Escape or a right click while dragging a spare cancels the drag and nothing else.</summary>
    public bool CancelDrag(InputEvent input)
    {
        if (!IsVisibleInTree() || !GetViewport().GuiIsDragging() || input is not (InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }
            or InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right })) return false;
        GetViewport().GuiCancelDrag();
        return true;
    }
    /// <summary>Dragging a spare shows the location panels, each marked with whether it can take the spare and why not.</summary>
    public override void _Notification(int what)
    {
        if (what == NotificationDragBegin && IsVisibleInTree() && _roster is not null
            && GetViewport().GuiGetDragData().Obj is HangarDragItem drag && StorageCatalog.Describe(drag.Id) is not null)
        {
            Board.Visible = true;
            foreach (var (location, panel) in _locations) panel.ShowDrop(drag.Id, InstallProblem(drag.Id, location, drag.Purchase), drag.Purchase);
        }
        else if (what == NotificationDragEnd)
            foreach (var panel in _locations.Values) panel.ShowDrop(null, null);
    }
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (!OS.IsDebugBuild() || !IsVisibleInTree() || _roster is null
            || @event is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.F6 or Key.F7 } key) return;
        CycleDebugMount(key.Keycode == Key.F7);
        GetViewport().SetInputAsHandled();
    }
    /// <summary>Debug builds: F6 selects the previewed mech's next hardpoint, F7 cycles that hardpoint's visual
    /// (including empty). The preview alone changes; the owned mech and save are untouched.</summary>
    public void CycleDebugMount(bool visual)
    {
        if (Browsing) return;
        var hardpoints = PreparedMechModels.Hardpoints(SelectedMech.Spec.Id);
        if (hardpoints.Count == 0 || Preview.Model is not { } model) return;
        var showing = _debugMount is { Visible: true };
        if (!visual) _debugHardpoint = showing ? (_debugHardpoint + 1) % hardpoints.Count : 0;
        var hardpoint = hardpoints[_debugHardpoint % hardpoints.Count];
        var current = model.Mounts.Visuals.GetValueOrDefault(hardpoint.Id);
        if (visual)
        {
            var options = hardpoint.Visuals.Append(null).ToList();
            var next = options[(options.IndexOf(current) + 1) % options.Count];
            var visuals = next is null ? model.Mounts.Visuals.Remove(hardpoint.Id) : model.Mounts.Visuals.SetItem(hardpoint.Id, next);
            Preview.ShowMounts(model.Mounts with { Visuals = visuals, Stock = false });
            current = next;
        }
        if (_debugMount is not null)
        {
            _debugMount.Text = $"{hardpoint.Id} ({hardpoint.Location}): {current ?? "empty"}   F6 next mount · F7 next visual";
            _debugMount.Visible = true;
        }
    }
    /// <summary>Shows a lance's mechs, or the reserves (null), on the roster strip, selecting its first mech unless the
    /// selected mech is already in it. Returns false for a group with no mechs.</summary>
    public bool ShowLance(int? lance)
    {
        var first = _roster.Mechs.ToList().FindIndex(mech => mech.Lance == lance);
        if (first < 0) { RebuildLancePicker(); return false; }
        ShownLance = lance;
        if (SelectedMech.Lance != lance) _selected = first;
        ViewedOffer = null; _offerMech = null;
        Refresh();
        return true;
    }
    private void RebuildLancePicker()
    {
        LancePicker.Clear();
        for (var lance = 0; lance <= _roster.LanceCount; lance++)
        {
            int? group = lance < _roster.LanceCount ? lance : null;
            var count = _roster.Mechs.Count(mech => mech.Lance == group);
            LancePicker.AddItem(group is { } shown
                ? $"{ForceRoster.LanceName(shown)}{(LanceOwners is { } owners && shown < owners.Count ? $" · {owners[shown]}" : "")} · {count}/{ForceRoster.LanceSize}"
                : $"Reserves · {count}");
            LancePicker.SetItemDisabled(lance, count == 0);
            if (group == ShownLance) LancePicker.Select(lance);
        }
    }
    public void Select(int index)
    {
        if (!HasMechs) { _selected = 0; ShowBrowsing(); return; }
        // The strip follows the selected mech: selecting one in another group, or moving it to one, shows that group.
        ShownLance = _roster.Mechs[index].Lance;
        if (index != _selected) { _debugHardpoint = 0; if (_debugMount is not null) _debugMount.Visible = false; }
        // Storage counts what the selected mech's refit can use, so it changes with the selection.
        var reselected = index != _selected;
        _selected = index; if (reselected) ShowStorage();
        if (ViewedOffer is not null) { ShowBrowsing(); return; }
        SetBrowsing(false);
        var mech = DisplayedMech; var spec = mech.Spec; var warrior = _roster.Pilot(mech);
        ShowMech(mech, _purchases.GetValueOrDefault(SelectedMech.Id, []));
        TonnageText.Text = TonnageSummary(mech);
        var warningColor = mech.OverTonnageLimit ? HangarLocationPanel.Destroyed : HangarLocationPanel.Warning;
        TonnageText.AddThemeColorOverride("font_color", spec.ExtraTons == 0 ? Ui.Text : warningColor);
        TonnageWarningText.Visible = spec.ExtraTons != 0;
        TonnageWarningText.Text = spec.ExtraTons > 0 ? "⚠ Over Tonnage" : "⚠ Under Tonnage";
        TonnageWarningText.AddThemeColorOverride("font_color", warningColor);
        TonnageWarningText.TooltipText = TonnageDetails(mech);
        _mechStatus.Text = mech.Status;
        _portrait.Texture = warrior is null ? null : Ui.LoadTexture(warrior.Spec.Artwork);
        _pilot.Text = warrior is null ? "No pilot assigned" : $"“{warrior.Spec.Callsign}”\n{warrior.Spec.Name}";
        PilotSkills.Visible = warrior is not null; if (warrior is not null) PilotSkills.Show(warrior.Spec, warrior.Progress);
        _pilot.TooltipText = warrior is null ? "" : warrior.Spec.Experience;
        UnassignButton.Disabled = warrior is null;
        PilotPicker.Clear(); _pilotIds.Clear();
        foreach (var candidate in _roster.Warriors.Where(item => item.Health != WarriorHealth.Dead))
        {
            var assignment = _roster.Assignment(candidate.Id);
            _pilotIds.Add(candidate.Id); PilotPicker.AddItem($"{candidate.Spec.Callsign}{(candidate.Ready ? "" : " · injured")}{(assignment is null ? "" : $" · {assignment.Spec.Chassis}")}");
            PilotPicker.SetItemTooltip(_pilotIds.Count - 1, $"{candidate.Spec.DisplayName}\n{RosterUi.SkillLines(candidate.Spec)}\n{candidate.Status}\n{assignment?.Spec.DisplayName ?? "Unassigned"}");
        }
        var current = warrior is null ? _pilotIds.FindIndex(id => _roster.Assignment(id) is null) : _pilotIds.IndexOf(warrior.Id);
        PilotPicker.Select(current >= 0 ? current : _pilotIds.Count > 0 ? 0 : -1);
        PilotPicker.Disabled = _pilotIds.Count == 0 || !SelectedControlled; UpdateAssignmentAction();
        if (!SelectedControlled) UnassignButton.Disabled = true;
        var lanceFull = _roster.LanceMechs(Slot).Count() >= ForceRoster.LanceSize;
        LanceText.Text = SelectedMech.Lance is { } lance ? $"{ForceRoster.LanceName(lance)}{(LanceOwners is { } owners && lance < owners.Count ? $" · {owners[lance]}" : "")} · {_roster.LanceMechs(lance).Count()}/{ForceRoster.LanceSize}" : "Reserves";
        LanceButton.Text = SelectedMech.Lance is null ? $"Add to {ForceRoster.LanceName(Slot)}" : "Move to reserves";
        LanceButton.Disabled = !_roster.Controls(Slot, SelectedMech) || SelectedMech.Lance is null && lanceFull;
        LanceButton.TooltipText = !_roster.Controls(Slot, SelectedMech) ? "Another player's lance" : SelectedMech.Lance is null && lanceFull
            ? $"A lance holds at most {ForceRoster.LanceSize} BattleMechs" : SelectedMech.Lance is null ? "Only lance mechs deploy" : "Reserve mechs do not deploy";
        var pending = SelectedHasPendingChanges; var applicable = SelectedCanApply;
        ResetButton.Disabled = !pending; ApplyButton.Disabled = !applicable; UpdateQuickLaunch(); UpdateRepair(); UpdateSale();
        ResetButton.FocusMode = pending ? FocusModeEnum.All : FocusModeEnum.None;
        ApplyButton.FocusMode = applicable ? FocusModeEnum.All : FocusModeEnum.None;
        var bought = SelectedPurchases.Count; var cost = SelectedPurchaseCost;
        ApplyButton.TooltipText = mech.OverTonnageLimit ? $"More than {EquipmentRules.TonnageLeewayPercent}% over tonnage (max {Tons(EquipmentRules.MaxTons(mech.Definition.Tonnage))} t)"
            : SelectedShortage is { } shortage ? shortage
            : SelectedStorageShortage is { } lacking ? lacking
            : string.Join("\n", new[] { SelectedRefit is { } refit ? RefitDetails(refit) : "",
                bought == 0 ? "" : $"{(SelectedAffordable ? "Buys" : "Not enough C-bills to buy")} {bought} {(bought == 1 ? "item" : "items")} · {Money(cost)}" }
                .Where(line => line.Length > 0));
        if (applicable) ApplyButton.AddThemeStyleboxOverride("normal", Ui.Box(new Color("344431"), Ui.Gold));
        else ApplyButton.RemoveThemeStyleboxOverride("normal");
        RebuildLancePicker();
        UpdateRosterButtons(index);
    }
    /// <summary>Shows a mech in the blueprint, location panels and the summary's figures.</summary>
    private void ShowMech(OwnedMech mech, ImmutableHashSet<string> purchased)
    {
        var spec = mech.Spec;
        Preview.Visible = _boardContent.Visible = true;
        foreach (var control in _mechDetails) control.Visible = true;
        Preview.Display(mech);
        var layout = CriticalLayout.For(spec); var mounts = MountLayout.For(spec, mech.Installed, layout);
        var wholesale = _roster.Has(Specialty.Wholesale);
        foreach (var (location, panel) in _locations)
        {
            panel.ReadOnly = Browsing;
            panel.Display(mech, layout[location], mounts[location], purchased, wholesale);
        }
        _mechName.Text = spec.DisplayName;
        _mechClass.Text = $"{DefinitionText.WeightClass(spec.WeightClass).ToUpperInvariant()}  ·  {spec.Role}\n{spec.Engine}";
        SpeedText.Text = SpeedSummary(spec);
        var armor = mech.Locations.Sum(item => item.Armor + item.RearArmor); var structure = mech.Locations.Sum(item => item.Structure);
        ArmorBar.Set(armor, spec.ArmorTotal, spec.Locations.Sum(EquipmentRules.ArmorLimit), "Armor");
        StructureBar.Set(structure, spec.StructureTotal, spec.StructureTotal, "Structure");
        var (generated, sunk) = CoolingRates(mech, !Browsing && _roster.Has(Specialty.Ballistics));
        var coolingNote = "";
        if (!Browsing && SystemsSkills.From(_roster).Thermodynamics)
        {
            coolingNote = $"\nThermodynamics · {Rate(sunk * CombatRules.ThermodynamicsMultiplier(CombatRules.HotHeat))}/s at {CombatRules.HotHeat}+ heat";
            sunk *= CombatRules.ThermodynamicsMultiplier(0);
        }
        CoolingBar.SetRatio(sunk / generated, CoolingText(sunk / generated),
            $"Heat generated {Rate(generated)}/s\nHeat sunk {Rate(sunk)}/s{coolingNote}\nEvery weapon firing as soon as it is ready, while running");
    }
    private void SetBrowsing(bool browsing)
    {
        foreach (var control in _ownedOnly) control.Visible = !browsing;
        BuyButton.Visible = browsing && ViewedOffer is not null;
    }
    /// <summary>The mech viewed in the mech market, read-only, with Buy; or, for a company with no mechs and nothing viewed, an empty bay.</summary>
    private void ShowBrowsing()
    {
        SetBrowsing(true);
        TonnageWarningText.Visible = false;
        ResetButton.Disabled = ApplyButton.Disabled = true;
        ResetButton.FocusMode = ApplyButton.FocusMode = FocusModeEnum.None;
        ApplyButton.RemoveThemeStyleboxOverride("normal");
        ApplyButton.TooltipText = "";
        if (ViewedOffer is { } offer)
        {
            _offerMech ??= ForceRoster.Create("For sale", [offer.Spec], []).Mechs[0];
            ShowMech(_offerMech, []);
            TonnageText.Text = TonnageSummary(_offerMech);
            TonnageText.AddThemeColorOverride("font_color", Ui.Text);
            _mechStatus.Text = $"For sale · new · {Money(offer.Price)}";
            var problem = BuyProblem;
            BuyButton.Text = $"Buy · {Money(offer.Price)}";
            BuyButton.Disabled = problem is not null;
            BuyButton.FocusMode = problem is null ? FocusModeEnum.All : FocusModeEnum.None;
            BuyButton.TooltipText = problem ?? (HasMechs && _roster.LanceMechs(Slot).Count() >= ForceRoster.LanceSize
                ? "Joins the reserves with no pilot" : $"Joins {ForceRoster.LanceName(Slot)} with no pilot");
        }
        else
        {
            Preview.Visible = _boardContent.Visible = false;
            foreach (var control in _mechDetails) control.Visible = false;
            _mechName.Text = "No BattleMechs";
            _mechStatus.Text = "Buy one from the Mechs tab";
        }
        UpdateQuickLaunch();
        if (_roster is null) return;
        RebuildLancePicker();
        UpdateRosterButtons(null);
    }
    private void UpdateSale()
    {
        var problem = SellProblem;
        SellButton.Text = $"Sell Mech · {Money(SelectedSaleQuote.Price)}";
        SellButton.Disabled = problem is not null;
        SellButton.FocusMode = problem is null ? FocusModeEnum.All : FocusModeEnum.None;
        SellButton.TooltipText = problem ?? $"Sells for {Money(SelectedSaleQuote.Price)}";
    }
    /// <summary>The roster strip: the shown group's mechs, the selected one (none while browsing) filled green.</summary>
    private void UpdateRosterButtons(int? index)
    {
        for (var i = 0; i < RosterButtons.Count; i++)
        {
            var owned = _roster.Mechs[i]; var design = owned.Definition; var damage = RosterNotice(owned);
            RosterButtons[i].Visible = owned.Lance == ShownLance;
            RosterButtons[i].Text = $"{design.Chassis}\n{design.Variant} · {design.Tonnage}t{(_pending.ContainsKey(owned.Id) ? " •" : "")}"
                + (damage is null ? "" : $"\n{damage}");
            var fill = i == index ? new Color("344431") : Ui.Panel;
            var (border, width) = DamageBorder(owned) is { } colour ? (colour, DamageBorderWidth) : (i == index ? Ui.Gold : Ui.Line, 1);
            RosterButtons[i].AddThemeStyleboxOverride("normal", RosterBox(fill, border, width));
            RosterButtons[i].AddThemeStyleboxOverride("hover", RosterBox(fill.Lightened(.08f), border, width));
            RosterButtons[i].AddThemeStyleboxOverride("pressed", RosterBox(fill.Lightened(.15f), border, width));
        }
    }
    public const int RosterFontSize = 12, DamageBorderWidth = 3;
    private static StyleBoxFlat RosterBox(Color fill, Color border, int width)
    {
        var box = Ui.Box(fill, border, width); box.ContentMarginTop = box.ContentMarginBottom = 4; return box;
    }
    /// <summary>The roster button's third line: the repair order, or else the damage.</summary>
    public static string? RosterNotice(OwnedMech mech) => mech.Repair is { } order
        ? order.Refit ? order.Started is null ? "Refit Queued" : "Refitting"
        : order.Started is null ? "Repair Queued" : "Under Repair" : DamageNotice(mech);
    /// <summary>The roster button's damage line, the worst damage first: internals, then systems, then armor.</summary>
    public static string? DamageNotice(OwnedMech mech) => mech.InternalsDamaged ? "Internals Damaged"
        : mech.SystemsDamaged ? "Systems Damaged" : mech.ArmorDamaged ? "Armour Damaged" : null;
    /// <summary>Red for internal or systems damage, yellow for armor damage alone, or none for an undamaged mech.</summary>
    public static Color? DamageBorder(OwnedMech mech) => mech.InternalsDamaged || mech.SystemsDamaged ? HangarLocationPanel.Destroyed
        : mech.ArmorDamaged ? HangarLocationPanel.Warning : null;

    public static string SpeedSummary(MechSpec spec) => CombatRules.MovementSummary(spec, "\n");
    public static string TonnageSummary(OwnedMech mech) =>
        $"{Tons(mech.Tons)} / {mech.Definition.Tonnage} t";
    private static string Tons(float tons) => tons.ToString("0.##", CultureInfo.InvariantCulture);
    /// <summary>How far the mech is off its rated tonnage and what that does to its speed, or "" at the rating.</summary>
    public static string TonnageDetails(OwnedMech mech)
    {
        var spec = mech.Spec; var rated = mech.Definition.Tonnage; var extra = spec.ExtraTons;
        if (extra == 0) return "";
        var walk = CombatRules.WalkPoints(spec);
        var lines = new List<string>
        {
            $"{Tons(Math.Abs(extra))} t {(extra > 0 ? "over" : "under")} tonnage ({Percent(extra / rated)})",
            $"Speed {(extra > 0 ? "reduced" : "increased")} by {Percent(walk / spec.Walk - 1)}: "
                + $"walk {CombatRules.KilometresPerHour(walk)} km/h (normally {CombatRules.KilometresPerHour(spec.Walk)})"
        };
        if (mech.OverTonnageLimit) lines.Add($"More than {EquipmentRules.TonnageLeewayPercent}% over tonnage: cannot be applied");
        if (mech.Tons < EquipmentRules.LightestFasterTons(rated)) lines.Add($"No further speed beyond {EquipmentRules.TonnageLeewayPercent}% under tonnage");
        return string.Join("\n", lines);
    }
    private static string Percent(float fraction) =>
        Math.Abs(fraction) < .005f ? "less than 1%" : $"{Math.Round(Math.Abs(fraction) * 100)}%";
    /// <summary>The most heat per second the mech can sustain (every usable weapon firing on cooldown, while running) and the
    /// heat per second its working sinks remove.</summary>
    public static (double Generated, double Sunk) CoolingRates(OwnedMech mech, bool ballistics = false) =>
        (mech.Spec.Weapons.Where(mech.WeaponUsable).Sum(weapon => weapon.Heat / (double)CombatRules.Cooldown(weapon, ballistics)) + CombatRules.RunningHeatRate,
            mech.EffectiveHeatSinks * mech.Spec.CoolingPerSink / CombatRules.HeatClockSeconds);
    public static string CoolingText(double ratio) => $"Cooling {Mathf.RoundToInt(ratio * 100)}%";
    public static string Money(long amount) => $"{amount.ToString("N0", CultureInfo.InvariantCulture)} C-bill{(amount == 1 ? "" : "s")}";
    private static string Rate(double perSecond) => perSecond.ToString("0.##", CultureInfo.InvariantCulture);

    private void ShowStorage()
    {
        RosterUi.Clear(StorageList);
        var lines = StorageCounts().Select(pair => new HangarStorageLine(StorageCatalog.Describe(pair.Key)!, pair.Value) { Name = $"Storage {pair.Key}" }).ToArray();
        if (lines.Length == 0) RosterUi.Text(StorageList, "No spare equipment", 12, Ui.Muted);
        ShowGrouped(StorageList, lines);
    }
    private void ShowFunds()
    {
        if (FundsText is null) return;
        FundsText.Text = Money(Cash);
        FundsText.AddThemeColorOverride("font_color", FundsInsufficient ? FundsShort : FundsCovered);
        FundsPanel.TooltipText = FundsTooltip;
    }
    private void ShowMechMarket()
    {
        if (MechMarketList is null) return;
        RosterUi.Clear(MechMarketList); MechOfferButtons.Clear();
        if (MarketSystemId is not { } system) { MechMarketText.Text = ""; RosterUi.Text(MechMarketList, "No mech market while in transit", 12, Ui.Muted); return; }
        var star = StarChart.Instance[system];
        if (!SystemRatings.HasMarket(star)) { MechMarketText.Text = ""; RosterUi.Text(MechMarketList, "No mech market on this world", 12, Ui.Muted); return; }
        if (OrbitMechMarket is not { } market) { MechMarketText.Text = $"{star.Name} mech market"; RosterUi.Text(MechMarketList, "Opening the market…", 12, Ui.Muted); return; }
        var count = market.Mechs.Count;
        MechMarketText.Text = $"{star.Name} mech market · {count} {(count == 1 ? "mech" : "mechs")}\n{SystemRatings.Name(market.Capacity)}";
        if (count == 0) RosterUi.Text(MechMarketList, market.Maximum == 0 ? "No mechs are sold on this world" : "No mechs for sale", 12, Ui.Muted);
        foreach (var group in market.Mechs.GroupBy(offer => offer.Spec.WeightClass).OrderBy(group => group.Key))
        {
            var heading = RosterUi.Text(MechMarketList, DefinitionText.WeightClass(group.Key).ToUpperInvariant(), 11, Ui.Gold);
            heading.CustomMinimumSize = new Vector2(0, 22); heading.VerticalAlignment = VerticalAlignment.Bottom;
            foreach (var offer in group.OrderBy(offer => offer.Spec.Tonnage).ThenBy(offer => offer.Spec.DisplayName, StringComparer.Ordinal).ThenBy(offer => offer.Id, StringComparer.Ordinal))
            {
                var spec = offer.Spec;
                var button = Ui.Button(MechMarketList, $"{spec.DisplayName} · {spec.Tonnage} t\n{Money(offer.Price)}");
                button.Name = $"Offer {offer.Id}"; button.Alignment = HorizontalAlignment.Left;
                button.AddThemeFontSizeOverride("font_size", RosterFontSize);
                button.TooltipText = $"{DefinitionText.WeightClass(spec.WeightClass)} · {spec.Role}\n{CombatRules.MovementSummary(spec, "  ·  ")}\nClick to view it in the bay";
                var viewed = ViewedOffer?.Id == offer.Id;
                button.AddThemeStyleboxOverride("normal", RosterBox(viewed ? new Color("344431") : Ui.Panel, viewed ? Ui.Gold : Ui.Line, 1));
                button.Pressed += () => ViewOffer(offer);
                MechOfferButtons.Add(button);
            }
        }
    }
    private void ShowMarket()
    {
        RosterUi.Clear(MarketList);
        var money = $"Pending purchases {Money(PendingPurchaseCost)}";
        if (MarketSystemId is not { } system) { MarketText.Text = money; RosterUi.Text(MarketList, "No market while in transit", 12, Ui.Muted); return; }
        var star = StarChart.Instance[system];
        if (!SystemRatings.HasMarket(star)) { MarketText.Text = money; RosterUi.Text(MarketList, "No market on this world", 12, Ui.Muted); return; }
        if (OrbitMarket is not { } market) { MarketText.Text = $"{star.Name} market\n{SystemRatings.Text(star)}\n{money}"; RosterUi.Text(MarketList, "Opening the market…", 12, Ui.Muted); return; }
        MarketText.Text = $"{star.Name} market · {market.Count} items\n{SystemRatings.Name(market.Tech)} · {SystemRatings.Name(market.Capacity)}\n{money}";
        if (market.Count == 0) RosterUi.Text(MarketList, "Sold out", 12, Ui.Muted);
        var shortages = _roster.Has(Specialty.Speculator) ? Campaign?.ForecastMarket(market) : null;
        var wholesale = _roster.Has(Specialty.Wholesale);
        if (wholesale) RosterUi.Text(MarketList, "Wholesale · 10% off 2+ identical items per order", 12, Ui.Gold);
        ShowGrouped(MarketList, market.Items.Select(entry =>
        {
            var line = HangarStorageLine.ForSale(StorageCatalog.Describe(entry.Id)!, EquipmentMarket.Price(entry.Id), MarketLeft(entry.Id));
            if (wholesale) line.TooltipText += $"\nWholesale · {Money(EquipmentMarket.PurchaseCost(entry.Id, 2, true))} for two";
            if (shortages?.Contains(entry.Id) == true)
            {
                line.Modulate = Ui.Gold;
                line.TooltipText += "\nSpeculator · Expected to sell out tomorrow";
            }
            line.Name = $"Market {entry.Id}"; return line;
        }));
    }
    /// <summary>Lines under a heading per group (Energy, Ballistic, Missile, Ammo, Equipment), by name within each.</summary>
    private static void ShowGrouped(VBoxContainer list, IEnumerable<HangarStorageLine> lines)
    {
        foreach (var group in lines.GroupBy(line => line.Item.Group).OrderBy(group => group.Key))
        {
            var heading = RosterUi.Text(list, group.Key.ToString().ToUpperInvariant(), 11, Ui.Gold);
            heading.CustomMinimumSize = new Vector2(0, 22); heading.VerticalAlignment = VerticalAlignment.Bottom;
            foreach (var line in group.OrderBy(line => line.Item.Name, StringComparer.Ordinal)) list.AddChild(line);
        }
    }
    private void UpdateQuickLaunch()
    {
        if (QuickLaunchButton is null) return;
        QuickLaunchButton.Disabled = !CanQuickLaunch;
        QuickLaunchButton.TooltipText = !HasMechs ? "The company has no BattleMechs." : QuickLaunchBlock
            ?? (HasPendingChanges ? "Apply or reset loadout changes first." : "Deploy to the current mission.");
        DeploymentButton.Disabled = !HasMechs;
        DeploymentButton.TooltipText = HasMechs ? "" : "The company has no BattleMechs.";
    }
    private void UpdateAssignmentAction()
    {
        var valid = PilotPicker.Selected >= 0 && PilotPicker.Selected < _pilotIds.Count;
        AssignButton.Disabled = !valid || SelectedMech.WarriorId == _pilotIds[PilotPicker.Selected] || !SelectedControlled;
        var other = valid ? _roster.Assignment(_pilotIds[PilotPicker.Selected]) : null;
        AssignButton.Text = other is null || other == SelectedMech ? "Assign warrior" : SelectedMech.WarriorId is null ? "Transfer warrior" : "Swap warriors";
    }
    private void Layout()
    {
        if (_background is null) return;
        Ui.Place(_background, 0, 0, Size.X, Size.Y);
        var compact = Compact;
        var leftWidth = compact ? 190 : 280; var rightWidth = compact ? 230 : 310;
        var top = 40f; var bottom = Size.Y - 78; var gap = compact ? 10 : 16;
        // The funds panel takes the right of the strip above the blueprint; the tonnage warning is centred in the rest.
        var stripLeft = 24 + leftWidth + gap; var stripWidth = Size.X - 48 - leftWidth - rightWidth - gap * 2;
        var fundsWidth = compact ? 170f : 200f;
        Ui.Place(FundsPanel, stripLeft + stripWidth - fundsWidth, 6, fundsWidth, top - 12);
        Ui.Place(_tonnageStrip, stripLeft, 0, stripWidth - fundsWidth - gap, top);
        // Compact windows lack room beside the roster strip, so the lance drop list takes the foot of the left column instead.
        const float pickerHeight = 34;
        Ui.Place(StoragePanel, 24, top, leftWidth, bottom - top - 8 - (compact ? pickerHeight + 6 : 0));
        if (compact) Ui.Place(LancePicker, 24, bottom - 8 - pickerHeight, leftWidth, pickerHeight);
        Ui.Place(SummaryPanel, Size.X - rightWidth - 24, top, rightWidth, bottom - top - 8);
        var centreX = 24 + leftWidth + gap; var centreWidth = Size.X - 48 - leftWidth - rightWidth - gap * 2;
        Ui.Place(Preview, centreX, top - 8, centreWidth, bottom - top + 8);
        Ui.Place(Board, centreX, top, centreWidth, bottom - top - 8);
        LayoutBoard(centreWidth, bottom - top - 8, compact);
        // Bottom actions, right to left; compact windows narrow them to leave the roster strip room.
        var actionX = Size.X - 24f;
        Button[] actions = [DeploymentButton, QuickLaunchButton, BackButton, ApplyButton, ResetButton];
        float[] widths = compact ? [185, 125, 125, 80, 80] : [210, 140, 150, 110, 110];
        for (var i = 0; i < actions.Length; i++) { actionX -= widths[i]; Ui.Place(actions[i], actionX, Size.Y - 66, widths[i], 54); actionX -= 8; }
        var stripX = 24f;
        if (!compact) { Ui.Place(LancePicker, 24, Size.Y - 66, 150, 54); stripX += 150 + 8; }
        Ui.Place(_rosterScroll, stripX, Size.Y - 66, actionX - stripX - 8, 62);
    }

    /// <summary>Places each body-part panel roughly over its part of a front-facing mech: its right side on the viewer's left.</summary>
    private void LayoutBoard(float width, float height, bool compact)
    {
        const float spacing = 6;
        if (!compact)
        {
            var headers = HangarLocationPanel.HeaderFor(MechLocation.Head) + HangarLocationPanel.HeaderFor(MechLocation.CenterTorso) + HangarLocationPanel.HeaderFor(MechLocation.LeftLeg);
            var row = Math.Clamp((height - headers - 2 * spacing - 40) / 24, 11, 16);
            var column = Math.Min(170, (width - spacing * 4) / 5);
            var head = HangarLocationPanel.HeightFor(MechLocation.Head, row);
            var torso = HangarLocationPanel.HeightFor(MechLocation.CenterTorso, row);
            var left = (width - column * 5 - spacing * 4) / 2;
            float X(int index) => left + index * (column + spacing);
            Place(MechLocation.Head, X(2), 0, row, column);
            Place(MechLocation.RightArm, X(0), head + spacing + 40, row, column);
            Place(MechLocation.RightTorso, X(1), head + spacing, row, column);
            Place(MechLocation.CenterTorso, X(2), head + spacing, row, column);
            Place(MechLocation.LeftTorso, X(3), head + spacing, row, column);
            Place(MechLocation.LeftArm, X(4), head + spacing + 40, row, column);
            Place(MechLocation.RightLeg, X(1), head + torso + spacing * 2, row, column);
            Place(MechLocation.LeftLeg, X(3), head + torso + spacing * 2, row, column);
        }
        else
        {
            const float row = 13;
            var column = (width - spacing * 2 - 12) / 3;
            float X(int index) => index * (column + spacing);
            var torso = HangarLocationPanel.HeightFor(MechLocation.RightTorso, row);
            var arm = HangarLocationPanel.HeightFor(MechLocation.RightArm, row);
            var head = HangarLocationPanel.HeightFor(MechLocation.Head, row);
            Place(MechLocation.RightTorso, X(0), 0, row, column);
            Place(MechLocation.RightArm, X(0), torso + spacing, row, column);
            Place(MechLocation.RightLeg, X(0), torso + arm + spacing * 2, row, column);
            Place(MechLocation.Head, X(1), 0, row, column);
            Place(MechLocation.CenterTorso, X(1), head + spacing, row, column);
            Place(MechLocation.LeftTorso, X(2), 0, row, column);
            Place(MechLocation.LeftArm, X(2), torso + spacing, row, column);
            Place(MechLocation.LeftLeg, X(2), torso + arm + spacing * 2, row, column);
        }
        var extent = _locations.Values.Aggregate(Vector2.Zero, (end, panel) => end.Max(panel.Position + panel.Size));
        _boardContent.CustomMinimumSize = new Vector2(0, extent.Y);
    }
    private void Place(MechLocation location, float x, float y, float row, float width)
    {
        var panel = _locations[location]; panel.RowHeight = row;
        Ui.Place(panel, x, y, width, HangarLocationPanel.HeightFor(location, row)); panel.QueueRedraw();
    }
}
