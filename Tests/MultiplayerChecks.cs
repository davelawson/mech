using Godot;

namespace Mech.Tests;

/// <summary>Co-op over real ENet on localhost, in one process: the app leads while an engine-free client takes the other seat, then
/// the app joins an engine-free leader.</summary>
public partial class SmokeTests
{
    private static int FreePort() => 20000 + Random.Shared.Next(30000);

    /// <summary>Lets the app and the test's own session exchange packets until a condition holds.</summary>
    private async Task Exchange(Func<bool> until, string message, CoopHost? host = null, CoopClient? client = null)
    {
        if (_app.Host is { } appHost) appHost.TerrainFactory = TestTerrains.Flat;
        if (_app.Client is { } appClient) appClient.TerrainFactory = TestTerrains.Flat;
        for (var i = 0; i < 300 && !until(); i++)
        {
            _app.Host?.Update(CoopHost.SyncInterval); host?.Update(CoopHost.SyncInterval); client?.Update();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        Check(until(), message);
    }

    /// <summary>Stands in for the router's forwarding of the co-op port.</summary>
    private sealed class FakeRouterPort : IDisposable
    {
        public bool Closed { get; private set; }
        public void Dispose() => Closed = true;
    }

    private async Task TestHostingUi()
    {
        _app.PublicAddressLookup = () => Task.FromResult<string?>("203.0.113.7");
        var router = new FakeRouterPort(); int? forwarded = null;
        _app.RouterPortOpener = port => { forwarded = port; return Task.FromResult<IDisposable?>(router); };
        await Click(_app.MainMenu.HostButton);
        var lobby = _app.Lobby;
        await Frames();
        Check(lobby.AddressLabel.IsVisibleInTree() && lobby.AddressLabel.Text.StartsWith($"Internet: 203.0.113.7:{NetProtocol.DefaultPort}") && !lobby.CopyAddressButton.Disabled,
            "the host form shows the internet address the router reports");
        Check(lobby.Visible && lobby.Hosting && !lobby.SeatsShown && lobby.ConfirmButton.Disabled, "Host Co-op opens the hosting form, which needs a name");
        Check(lobby.PlayersPicker.ItemCount == ForceRoster.MaxLances - 1 && lobby.PlayersPicker.GetItemText(lobby.PlayersPicker.ItemCount - 1) == "8 players"
            && Enumerable.Range(0, lobby.PlayersPicker.ItemCount).All(item => !lobby.PlayersPicker.IsItemDisabled(item)),
            "the host may choose two to eight players, and the catalog has MechWarriors for all of them");
        var crowded = new LobbyScreen(); AddChild(crowded); crowded.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        crowded.ShowSeats(Enumerable.Range(0, ForceRoster.MaxLances).Select(slot => new LobbySeat(slot, $"Player {slot + 1}", true)).ToArray(),
            LobbyPhase.Gathering, null, false, "");
        await Frames();
        Check(crowded.SeatLabels.Count == 8 && crowded.SeatLabels.All(label => crowded.GetGlobalRect().Encloses(label.GetGlobalRect()))
            && crowded.GetGlobalRect().Encloses(crowded.BackButton.GetGlobalRect()), "eight seats and the lobby's buttons fit on screen");
        crowded.QueueFree();
        Check(lobby.AddressLabel.Text.EndsWith($"UDP port {NetProtocol.DefaultPort} is opened on your router when you host, if it supports UPnP.") && forwarded is null,
            "the host form says the port is opened on the router once hosting");
        var port = FreePort();
        lobby.NameInput.Text = "Dave"; lobby.NameInput.EmitSignal(LineEdit.SignalName.TextChanged, "Dave"); lobby.PortInput.Value = port;
        await Click(lobby.ConfirmButton);
        Check(_app.Host is { Players: 2 } && lobby.SeatsShown && lobby.StartButton.Disabled && lobby.SeatLabels[1].Text.Contains("Open"),
            "the leader's lobby waits for the second player");
        Check(lobby.AddressLabel.IsVisibleInTree() && lobby.AddressLabel.Text.Contains($"203.0.113.7:{port}"), "the leader's lobby shows the address to join at, with the chosen port");
        await Frames();
        Check(forwarded == port && lobby.AddressLabel.Text.EndsWith($"UDP port {port} is open on your router."), "hosting opens the chosen port on the router");

        var sam = new CoopClient(ENetTransport.Connect("127.0.0.1", port), "Sam") { TerrainFactory = TestTerrains.Flat };
        try
        {
            await Exchange(() => sam.Seats.Count == 2, "a player connects to the leader's lobby", client: sam);
            sam.Claim(1);
            await Exchange(() => !lobby.StartButton.Disabled, "the leader can start once the seat is taken", client: sam);
            Check(lobby.SeatLabels[1].Text.Contains("Sam"), "the lobby names the seated player");
            await Click(lobby.StartButton);
            Check(_app.Drafting.Visible && _app.Drafting.NameInput.Visible && _app.Drafting.EstablishButton.Text == "Confirm Lance", "the leader drafts and names the company");
            await Exchange(() => sam.Draft is not null, "the other player receives their own draft", client: sam);
            await FinishDraft();
            Check(_app.Drafting.Waiting && _app.Host!.Campaign is null, "the leader waits for the other player's draft");
            sam.SubmitDraft();
            await Exchange(() => _app.Office.Visible && sam.Campaign is not null, "the company forms once every draft is in", client: sam);
            var roster = _app.State.Roster!;
            Check(_app.State.Players == 2 && roster.LanceMechs(0).Count() == 4 && roster.LanceMechs(1).Count() == 4 && _app.State.PlayerNames![1] == "Sam",
                "the co-op company has a lance for each player");

            sam.Send(new ViewRecruitsCommand());
            await Exchange(() => sam.Campaign!.OrbitOfficers.Count > 0, "the other player receives officer listings", client: sam);
            var candidate = sam.Campaign!.OrbitOfficers.First();
            sam.Send(new RecruitOfficerCommand(candidate.Id));
            await Exchange(() => sam.Campaign!.Roster!.Incumbent(candidate.Post)?.Id == candidate.Id && roster.Officers.Count == 1,
                "a joined player hires an officer for the company", client: sam);
            sam.Send(new DismissOfficerCommand(candidate.Id));
            await Exchange(() => sam.Campaign!.Roster!.Officers.Count == 0 && roster.Officers.Count == 0,
                "officer dismissal reaches both players", client: sam);

            var samMech = roster.LanceMechs(1).First();
            sam.Send(new SetLanceCommand(samMech.Id, null));
            await Exchange(() => samMech.Lance is null, "the other player's command changes the leader's campaign", client: sam);
            await Exchange(() => sam.Campaign!.Roster!.Mechs.Single(mech => mech.Id == samMech.Id).Lance is null, "the change reaches the other player", client: sam);
            string? refused = null; sam.CommandRefused += reason => refused = reason;
            sam.Send(new AdvanceDayCommand());
            await Exchange(() => refused is not null, "the leader refuses the other player's leader-only command", client: sam);

            await Click(_app.Office.HangarButton);
            Hangar(samMech);
            Check(_app.Hangar.LanceText.Text == "Reserves" && _app.Hangar.LanceButton.Text == "Add to Lance 1", "the leader may take a reserve mech");
            Hangar(roster.LanceMechs(1).First()); await Frames();
            Check(_app.Hangar.LanceText.Text.StartsWith("Lance 2 · Sam") && _app.Hangar.LanceButton.Disabled && _app.Hangar.ApplyButton.Disabled && _app.Hangar.PilotPicker.Disabled,
                "the leader cannot change another player's lance");
            Check(_app.Hangar.QuickLaunchButton.Disabled && _app.Hangar.QuickLaunchButton.TooltipText == "Accept a mission from the office phone first.",
                "the leader launches only an accepted mission");
            await Click(_app.Hangar.BackButton);
            await LeadMission(sam);

            sam.Dispose();
            await Exchange(() => _app.Dialog.Visible && _app.Dialog.Heading == "Player disconnected" && !_app.Host!.AllPresent, "the leader is told a player disconnected");
            await Click(DialogButton("Continue"));
            _app.StartAdvancing(false); await Frames();
            Check(!_app.IsAdvancing && _app.Dialog.Heading == "Time cannot advance" && _app.Dialog.Visible, "time cannot advance while a player is away");
            await Click(DialogButton("Close"));
            await Click(_app.Office.CalendarButton);
            Check(_app.Calendar.Visible && _app.Calendar.NextDayButton.Disabled && _app.Calendar.Rows.All(row => row.Disabled)
                && _app.Calendar.Note.Text.StartsWith("Time cannot advance until Sam"), "the calendar lists events but cannot advance while a player is away");
            await Click(_app.Calendar.CloseButton);

            var back = new CoopClient(ENetTransport.Connect("127.0.0.1", port), "Sam") { TerrainFactory = TestTerrains.Flat };
            try
            {
                await Exchange(() => back.Seats.Count == 2, "the player reconnects", client: back);
                back.Claim(1);
                await Exchange(() => back.Campaign is not null && _app.Host!.AllPresent, "the player retakes their seat and receives the campaign", client: back);
                await Click(DialogButton("Continue"));
                _app.StartAdvancing(false);
                Check(_app.IsAdvancing, "time advances once every player is back");
                _app.StopAdvancing();
                await StopWaiting(back, port);
                Check(router.Closed, "the router's forwarding is removed when the co-op game ends");
            }
            finally { back.Dispose(); }
        }
        finally { sam.Dispose(); }
        await TestCoopSaveSlots();
        void Hangar(OwnedMech mech) => _app.Hangar.Select(_app.State.Roster!.Mechs.ToList().IndexOf(mech));
    }

    /// <summary>Co-op saves stay apart from solo saves: Host Co-op resumes one chosen from the co-op saves, the leader's cabinet saves
    /// and loads only co-op saves, and loading one mid-game ends the game and reopens the lobby with its seats.</summary>
    private async Task TestCoopSaveSlots()
    {
        SeedSave(CampaignChecks.NewCompany(), "Solo only");
        var autosave = _app.CoopSaves.List().Single(); var saveName = autosave.Info!.Name;
        await Click(_app.MainMenu.HostButton);
        var lobby = _app.Lobby;
        Check(!lobby.CampaignPicker.IsItemDisabled(1), "a co-op save can be resumed");
        lobby.NameInput.Text = "Dave"; lobby.NameInput.EmitSignal(LineEdit.SignalName.TextChanged, "Dave");
        var port = FreePort(); lobby.PortInput.Value = port;
        lobby.CampaignPicker.Select(1); lobby.CampaignPicker.EmitSignal(OptionButton.SignalName.ItemSelected, 1);
        Check(lobby.ConfirmButton.Text == "Choose Save" && lobby.PlayersPicker.Disabled, "resuming chooses a save, whose players set the seats");
        await Click(lobby.ConfirmButton);
        Check(_app.Saves.Visible && _app.Saves.Heading.Text == "LOAD GAME · CO-OP" && !_app.Saves.SaveTab.IsVisibleInTree()
            && _app.Saves.Entries.Count == 1 && SlotName(SlotButton(0)) == saveName, "hosting lists only the co-op saves");
        await RightClick(_app.Saves.CloseButton.GetGlobalRect().GetCenter());
        Check(!_app.Saves.Visible && lobby.Visible && !lobby.SeatsShown && !_app.InSession, "closing the co-op saves returns to the hosting form");
        await Click(lobby.ConfirmButton); await Click(SlotButton(0));
        Check(!_app.Saves.Visible && _app.Host is { Players: 2 } && lobby.SeatsShown && lobby.SeatLabels[1].Text.Contains("saved for Sam") && _app.SlotId == autosave.Id,
            "choosing a co-op save opens its lobby");
        var sam = new CoopClient(ENetTransport.Connect("127.0.0.1", port), "Sam") { TerrainFactory = TestTerrains.Flat };
        try
        {
            await Exchange(() => sam.Seats.Count == 2, "the player joins the resumed lobby", client: sam);
            sam.Claim(1);
            await Exchange(() => !lobby.StartButton.Disabled, "the player retakes the saved seat", client: sam);
            await Click(lobby.StartButton);
            await Exchange(() => _app.Office.Visible && sam.Campaign is not null, "the resumed co-op campaign starts", client: sam);
            await Click(_app.Office.FilingButton);
            Check(_app.Saves.Heading.Text == "SAVE GAME · CO-OP" && _app.Saves.Entries.Count == 2 && SlotName(SlotButton(1)) == saveName,
                "the leader's cabinet lists only co-op saves");
            await Click(SlotButton(0)); _app.SaveDialog.NameInput!.Text = "Second"; await Click(DialogButton("Save"));
            Check(_app.CoopSaves.List() is [{ Info.Name: "Second" } second, _] && _app.SoloSaves.List() is [{ Info.Name: "Solo only" }] && _app.SlotId == second.Id,
                "a co-op save goes to the co-op folder");
            await Click(_app.Saves.LoadTab); await Click(SlotNamed(saveName));
            Check(_app.SaveDialog.Visible && _app.SaveDialog.Heading == "Load co-op save?" && _app.SaveDialog.Body.Contains("ends the co-op game for every player"),
                "loading a co-op save mid-game asks first");
            await Click(DialogButton("Load Game"));
            await Exchange(() => sam.Closed && _app.Host is not null && lobby.SeatsShown, "the game ends for everyone and the lobby reopens", client: sam);
            Check(_app.Host!.Players == 2 && _app.Host.Phase == LobbyPhase.Gathering && lobby.SeatLabels[1].Text.Contains("saved for Sam") && _app.SlotId == autosave.Id
                && _app.State.RequiresDraft, "the reopened lobby holds the loaded save's seats");
            await Click(lobby.BackButton);
            Check(!_app.InSession && _app.MainMenu.Visible, "leaving the reopened lobby stops hosting");
        }
        finally { sam.Dispose(); }
    }

    /// <summary>A player drops out of the app's co-op battle: everyone waits until they rejoin, and when they drop again the leader stops
    /// waiting, ending the game. The campaign keeps the save made when the mission launched.</summary>
    private async Task StopWaiting(CoopClient sam, int port)
    {
        if (_app.Dialog.Visible) await Click(DialogButton("Continue"));
        var state = _app.State; var host = _app.Host!;
        state.AcceptMission(state.Missions.Available.First(item => state.DeadlineDays(item) is not null).Id); host.MarkDirty();
        await Click(_app.Office.HangarButton);
        _app.Hangar.Select(state.Roster!.Mechs.ToList().FindIndex(mech => mech.Lance == 0)); await Frames();
        await Click(_app.Hangar.QuickLaunchButton);
        var tactical = _app.Tactical;
        await Exchange(() => sam.Deployment is not null, "the other player is pulled into force selection", client: sam);
        sam.ChooseDeployment(state.Roster.LanceMechs(1).Select(mech => mech.Id).Take(1), true);
        await Exchange(() => !tactical.LaunchButton.Disabled, "the leader can launch once the other player is ready", client: sam);
        await Click(tactical.LaunchButton); await Land(tactical);
        Check(!tactical.WaitingBanner.Visible, "nobody is waited for while every player is present");
        sam.Dispose();
        await Exchange(() => tactical.WaitingBanner.Visible, "the battle shows who it is waiting for");
        Check(tactical.WaitingText.Text == "Waiting for Sam to reconnect…" && tactical.StopWaitingButton.Visible && tactical.Simulation!.Paused,
            "the battle waits for the disconnected player, and the leader may stop waiting");
        var again = new CoopClient(ENetTransport.Connect("127.0.0.1", port), "Sam") { TerrainFactory = TestTerrains.Flat };
        try
        {
            await Exchange(() => again.Seats.Count == 2, "the player reconnects during the battle", client: again);
            again.Claim(1);
            await Exchange(() => again.Battle is not null && !tactical.WaitingBanner.Visible, "the returning player rejoins the battle and the banner clears", client: again);
        }
        finally { again.Dispose(); }
        await Exchange(() => tactical.WaitingBanner.Visible, "the battle waits again when the player drops");
        await Click(tactical.StopWaitingButton);
        Check(_app.Dialog.Visible && _app.Dialog.Heading == "Stop waiting?", "stopping the wait asks first");
        await Click(DialogButton("Stop Waiting"));
        Check(_app.MainMenu.Visible && !_app.InSession && _app.UnsavedDialog.Visible && _app.UnsavedDialog.Body.Contains("You stopped waiting for Sam"),
            "stopping the wait ends the co-op game for the leader");
        Check(_app.CoopSaves.List() is [{ } autosave] && _app.CoopSaves.Load(autosave.Id) is { Missions.Current: not null, PlayerNames.Count: 2 }
            && autosave.Info!.Name == state.Roster!.ForceName && _app.SoloSaves.List().Count == 0,
            "the campaign keeps the co-op save made when the mission launched, to fight it again");
        await Click(DialogButton("Close"));
    }

    /// <summary>The app leads a co-op mission: it opens force selection for everyone, launches once the other player is ready,
    /// and settles the battle for both.</summary>
    private async Task LeadMission(CoopClient sam)
    {
        var state = _app.State; var host = _app.Host!;
        state.AcceptMission(state.Missions.Available.First(item => state.DeadlineDays(item) is not null).Id); host.MarkDirty();
        await Click(_app.Office.HangarButton);
        _app.Hangar.Select(_app.State.Roster!.Mechs.ToList().FindIndex(mech => mech.Lance == 0)); await Frames();
        Check(!_app.Hangar.QuickLaunchButton.Disabled, "the leader can launch the accepted mission");
        await Click(_app.Hangar.QuickLaunchButton);
        var tactical = _app.Tactical;
        Check(tactical.Visible && tactical.Modal == CombatModal.ForceSelection && tactical.Coop && tactical.Leading && tactical.LaunchButton.Disabled
            && tactical.ForceChoices.Count(choice => !choice.Disabled) == 4, "the leader chooses from their own lance and waits for the other player");
        await Exchange(() => sam.Deployment is { Count: 2 }, "the other player is pulled into force selection", client: sam);
        sam.ChooseDeployment(state.Roster!.LanceMechs(1).Select(mech => mech.Id).Take(2), true);
        await Exchange(() => !tactical.LaunchButton.Disabled, "the leader can launch once the other player is ready", client: sam);
        Check(tactical.DeploymentStatus.Text.Contains("Sam · Ready · 2 mechs"), "force selection shows every player's readiness");
        await Click(tactical.LaunchButton);
        var battle = tactical.Simulation!;
        Check(battle.Drop is not null && tactical.ForceDropButton.Visible, "the leader may force a co-op drop phase to end");
        await Land(tactical);
        Check(tactical.Modal == CombatModal.None && !battle.Replica && battle.Units.Count(unit => unit.Lance == 1) == 2
            && tactical.UnitButtons.Count == battle.Units.Count(unit => unit.Lance == 0), "the leader fights with the whole company, commanding their own lance");
        Check(!_app.HasUnsavedChanges, "the campaign is saved as the mission starts");
        await Exchange(() => sam.Battle is not null, "the other player receives the battle", client: sam);
        tactical.SelectUnits(battle.Units.Where(unit => unit.Lance == 1).Select(unit => unit.Id).ToArray(), false);
        Check(tactical.Selected.Count == 0, "the leader cannot select another player's mechs");
        tactical.TogglePause(); await Frames();
        Check(battle.Paused && tactical.TimeMode != "Pause", "the leader's toggle is off while the other player's holds the battle");
        Check(tactical.PauseFlashing && tactical.PauseButton.TooltipText.Contains("Selected by Sam"),
            "the pause button flashes and names the other player holding the battle");
        sam.Send(new PauseCommand(false));
        await Exchange(() => !battle.Paused, "the battle runs once both toggles are off", client: sam);
        await Exchange(() => sam.Battle!.Elapsed > 0, "the running battle reaches the other player", client: sam);
        tactical.Battlefield.GrabFocus(); await PressKey(Key.Period);
        Check(battle.TimeScale == 1 && battle.FastPicks.SetEquals([0]) && tactical.TimeMode == "4x" && tactical.FastForwardFlashing,
            "the leader's fast-forward waits for the other player, flashing");
        await Exchange(() => sam.Battle!.FastPicks.Contains(0), "the leader's 4x pick reaches the other player", client: sam);
        sam.Send(new TimeScaleCommand(CombatSimulation.FastTimeScale));
        await Exchange(() => battle.TimeScale == 4 && sam.Battle!.TimeScale == 4, "the battle runs at 4x once both players pick it", client: sam);
        // The time buttons refresh every tenth of a second.
        await Delay(.15);
        Check(!tactical.FastForwardFlashing && tactical.FastForwardButton.TooltipText.Contains("Selected by Sam"),
            "a fast-forwarding battle's button stops flashing and names the other player");
        await PressKey(Key.Comma);
        await Exchange(() => battle.TimeScale == 1 && sam.Battle!.TimeScale == 1, "the leader's 1x slows the battle for every player", client: sam);
        await Frames();
        Check(tactical.FastForwardFlashing && !tactical.PlayButton.TooltipText.Contains("Selected by"),
            "fast-forward flashes while the other player still picks 4x");
        sam.Send(new TimeScaleCommand(1));
        await Exchange(() => battle.FastPicks.Count == 0, "the other player returns to 1x", client: sam);
        sam.Ping(new Vector2(0, 100));
        await Exchange(() => tactical.Battlefield.Pings.Any(ping => ping.Label == "Sam"), "the other player's ping appears on the leader's battlefield", client: sam);
        int? pinged = null; sam.Pinged += (slot, _) => pinged = slot;
        tactical.Battlefield.GrabFocus(); await PressKey(Key.V);
        await Exchange(() => pinged == 0, "V pings the battlefield for every player", client: sam);
        tactical.OpenMenu(); await Frames();
        Check(!tactical.EndButton.Disabled, "the leader may withdraw");
        await Click(tactical.EndButton);
        await Exchange(() => sam.Settlement is not null && sam.Battle!.Outcome == CombatOutcome.Ended, "the other player sees the leader's settlement", client: sam);
        Check(tactical.Modal == CombatModal.Results && _app.State.Missions.Current is null && !_app.HasUnsavedChanges, "the mission is settled and saved as it ends");
        await Click(tactical.ReturnButton);
        await Exchange(() => sam.Battle is null && _app.Hangar.Visible, "leaving the results returns every player to the hangar", client: sam);
        await Click(_app.Hangar.BackButton);
    }

    /// <summary>The app joins the leader's co-op mission: it is pulled into force selection, marks its force ready, and orders its own
    /// lance in the leader's battle until the leader closes the results.</summary>
    /// <summary>The leader advances time while the joined player reads the phone: losing another offer only redraws the list,
    /// losing the one being read says so in a notice and returns to the list.</summary>
    private async Task TestOfferWithdrawn(CoopHost host)
    {
        var board = host.Campaign!.Missions;
        // A restored copy repeats the board's rolls: find the first day an offer leaves, and read one that stays that day.
        var probe = Campaign.Restore(host.Campaign.Snapshot()); var days = 0; string[] left;
        do { probe.AdvanceOneDay(); days++; left = [.. board.Available.Select(item => item.Id).Where(id => probe.Missions.Find(id) is null)]; }
        while (left.Length == 0);
        var gone = board.Find(left[0])!; var viewed = board.Available.First(item => !left.Contains(item.Id));
        await Click(_app.Missions.MissionButtons[board.Available.ToList().IndexOf(viewed)]);
        Check(_app.Missions.MissionName.Text == viewed.Name, "the joined player reads an offer");
        for (var day = 0; day < days; day++) host.Campaign.AdvanceOneDay();
        host.MarkDirty();
        await Exchange(() => _app.State.Missions.Find(gone.Id) is null, "the leader's day reaches the joined player", host);
        await Frames();
        Check(!_app.Dialog.Visible && _app.Missions.MissionName.Text == viewed.Name
            && _app.Missions.MissionButtons.OfType<MissionsPanel.MissionOfferCard>().Select(card => (card.OfferTitle, card.SidesText))
                .SequenceEqual(board.Available.Select(item => (item.Name, $"{item.Employer.ShortName} vs. {item.Opponent.ShortName}"))),
            "another offer leaving the board redraws the joined player's list without a notice");
        Check(_app.Missions.MissionButtons.Count(button => button.ButtonPressed) == 1
            && _app.Missions.ViewedButton is MissionsPanel.MissionOfferCard viewedCard && viewedCard.OfferId == viewed.Id,
            "the offer being read stays selected");
        while (board.Find(viewed.Id) is not null) host.Campaign.AdvanceOneDay();
        host.MarkDirty();
        await Exchange(() => _app.Dialog.Visible && _app.Dialog.Heading == "Offer withdrawn", "the joined player is told the offer they were reading is gone", host);
        Check(_app.Dialog.Body.Contains(viewed.Name) && _app.Missions.Visible, "the notice names the withdrawn offer, over the phone");
        await Click(DialogButton("Back to offers"));
        var first = board.Available[0];
        Check(!_app.Dialog.Visible && _app.Missions.Visible && _app.Missions.MissionName.Text == first.Name
            && _app.Missions.MissionButtons.Count == MissionTuning.BoardSize && _app.GetViewport().GuiGetFocusOwner() == _app.Missions.ViewedButton
            && _app.Missions.ViewedButton == _app.Missions.MissionButtons[0],
            "closing the notice returns to the offer list, showing and focusing its first offer");
    }

    private async Task JoinMission(CoopHost host)
    {
        var campaign = host.Campaign!;
        // A patrol ends by extraction, not by beating the opposition, so this mission is fought to a victory.
        campaign.AcceptMission(campaign.Missions.Available.First(item => campaign.DeadlineDays(item) is not null && item.Kind is MissionKind.Raid or MissionKind.Defense
            && item.Opposition.Any(enemy => !UnitCatalog.Spec(enemy.MechId).IsVehicle)).Id); host.MarkDirty();
        await Exchange(() => _app.State.Missions.Current is not null, "the joined player sees the accepted mission", host);
        Check(_app.Hangar.QuickLaunchBlock == "Only the leader launches missions.", "only the leader launches missions");
        host.OpenDeployment();
        var tactical = _app.Tactical;
        await Exchange(() => tactical.Visible && tactical.Modal == CombatModal.ForceSelection, "the joined player is pulled into force selection", host);
        Check(tactical.Coop && !tactical.Leading && !tactical.BackButton.Visible && !tactical.TerrainSeedInput.IsVisibleInTree() && tactical.LaunchButton.Text == "Ready",
            "the joined player marks their force ready; the leader chooses the terrain and closes force selection");
        await Click(tactical.LaunchButton);
        await Exchange(() => host.OthersReady, "the joined player's force reaches the leader", host);
        Check(tactical.LaunchButton.Text == "Not Ready" && tactical.ForceChoices.All(choice => choice.Disabled), "a ready force is locked until it is unmarked");
        var mine = host.Deployment![1].Mechs;
        var battle = host.Launch(campaign.Roster!.LanceMechs(0).Take(1).Select(mech => mech.Id).ToArray(), 4242);
        await Exchange(() => tactical.Simulation is { Replica: true } && tactical.Modal == CombatModal.None, "the joined player sees the leader's battle", host);
        Check(tactical.UnitButtons.Count == mine.Length && tactical.Selected.All(mine.Contains) && tactical.Simulation!.Terrain.Seed == 4242,
            "the joined player commands their own lance on the leader's terrain");
        var drop = battle.Drop!;
        Check(tactical.DropBanner.Visible && !tactical.ForceDropButton.Visible && tactical.Simulation!.Drop is not null,
            "the joined player chooses their own drop site; only the leader may force the start");
        battle.Execute(new DropSiteCommand(drop.DefaultSite(0)));
        await Exchange(() => tactical.Simulation!.Drop?.Site(0).Site is not null, "the joined player sees the leader's drop site", host);
        tactical.ChooseDropSite(drop.DefaultSite(0)); await Frames();
        Check(tactical.DropText.Text.Contains("Overlaps another lance's drop site") && drop.Site(1).Site is null,
            "the joined player cannot drop onto the leader's site");
        tactical.ChooseDropSite(drop.DefaultSite(1));
        await Exchange(() => drop.Site(1).Site is not null && tactical.Simulation!.Drop?.Site(1).Site is not null && !tactical.DropReadyButton.Disabled,
            "the joined player's drop site reaches the leader and comes back in its state", host);
        await Click(tactical.DropReadyButton);
        await Exchange(() => drop.Site(1).Ready, "the joined player's Ready reaches the leader", host);
        battle.Execute(new DropReadyCommand(true));
        await Exchange(() => battle.Drop is null && tactical.Simulation!.Drop is null && !tactical.DropBanner.Visible,
            "the battle begins for every player once both are ready", host);
        await Exchange(() => tactical.Simulation!.Dropships.Count == 2 && tactical.Battlefield.DropshipModels.Count() == 2
                && tactical.Simulation.Units.Where(unit => mine.Contains(unit.Id)).All(unit => unit.Inbound),
            "every player sees each lance's DropShip, both lances inbound aboard them", host);
        battle.SkipDropships();
        await Exchange(() => tactical.Simulation!.Units.All(unit => !unit.Inbound), "the joined player's lance touches down with the leader's", host);
        tactical.TogglePause();
        await Exchange(() => !battle.PauseHolds.Contains(1), "the joined player's pause toggle reaches the leader", host);
        await Frames();
        Check(!tactical.PlayButton.Disabled && !tactical.FastForwardButton.Disabled && !tactical.PauseButton.Disabled
            && tactical.PauseButton.TooltipText.Contains("Selected by"), "every player sets their own speed; the pause tooltip names the leader holding the battle");
        battle.Execute(new PauseCommand(false));
        await Click(tactical.FastForwardButton);
        await Exchange(() => battle.FastPicks.SetEquals([1]) && battle.TimeScale == 1, "the joined player's fast-forward button reaches the leader", host);
        await Exchange(() => tactical.FastForwardFlashing && tactical.TimeMode == "4x", "the joined player's fast-forward flashes while the leader runs at 1x", host);
        battle.Execute(new TimeScaleCommand(CombatSimulation.FastTimeScale));
        await Exchange(() => tactical.Simulation!.TimeScale == 4 && !tactical.FastForwardFlashing && tactical.FastForwardButton.TooltipText.Contains("Selected by"),
            "the battle runs at 4x for the joined player once the leader picks it too", host);
        tactical.Battlefield.GrabFocus(); await PressKey(Key.Comma);
        await Exchange(() => battle.FastPicks.SetEquals([0]) && battle.TimeScale == 1, "the joined player's , key reaches the leader", host);
        battle.Execute(new TimeScaleCommand(1)); battle.Execute(new PauseCommand(true));
        tactical.SelectUnits(mine, false);
        tactical.IssueCommand(new Vector2(0, 0), null);
        await Exchange(() => mine.All(id => battle.Unit(id).Order == CombatOrder.Move), "the joined player's orders reach the leader's battle", host);
        await Exchange(() => tactical.Simulation!.Units.Where(unit => mine.Contains(unit.Id)).All(unit => unit.Order == CombatOrder.Move), "the joined player sees their orders carried out", host);
        tactical.IssueCommand(new Vector2(0, 300), null, queue: true);
        await Exchange(() => mine.All(id => battle.Unit(id).QueuedOrders.Count == 1 && tactical.Simulation!.Unit(id).QueuedOrders.Count == 1)
            && battle.Units.Where(unit => !mine.Contains(unit.Id)).All(unit => unit.QueuedOrders.Count == 0),
            "the joined player's queued orders reach the leader and come back in its state, for their lance alone", host);
        tactical.SelectUnits([mine[0]], false); await Frames();
        var weaponRow = tactical.Sidebar.FindChildren("*", "Button", true, false).OfType<WeaponToggle>().First();
        Check(weaponRow.ButtonPressed, "the joined player's weapons start switched on");
        weaponRow.ButtonPressed = false;
        await Exchange(() => !battle.Unit(mine[0]).Weapons[0].Enabled && !tactical.Simulation!.Unit(mine[0]).Weapons[0].Enabled && !weaponRow.ButtonPressed,
            "a joined player's weapon switch reaches the leader's battle and comes back", host);
        weaponRow.ButtonPressed = true;
        await Exchange(() => battle.Unit(mine[0]).Weapons[0].Enabled && tactical.Simulation!.Unit(mine[0]).Weapons[0].Enabled, "and back on again", host);
        tactical.OpenMenu(); await Frames();
        Check(tactical.EndButton.Disabled, "only the leader withdraws"); tactical.Resume(); await Frames();
        // The lightest enemy mech loses both legs, disabled but whole; the rest are destroyed.
        var enemies = battle.Units.Where(unit => unit.Side == CombatSide.Enemy).OrderBy(unit => unit.Spec.IsVehicle).ThenBy(unit => unit.Spec.WeightClass).ToArray();
        foreach (var leg in new[] { MechLocation.LeftLeg, MechLocation.RightLeg })
            enemies[0].ApplyDamage(leg, enemies[0].Locations[leg].Armor + enemies[0].Locations[leg].Structure);
        foreach (var enemy in enemies.Skip(1)) DestroyUnit(enemy);
        battle.Paused = false;
        for (var step = 0; step < 2000 && battle.Outcome == CombatOutcome.Ongoing; step++) battle.Advance(CombatRules.StepSeconds);
        Check(battle.Outcome == CombatOutcome.Victory, "the leader's battle is won");
        await Exchange(() => tactical.Modal == CombatModal.Results && tactical.SalvagePool.Count > 0, "the joined player sees the battle's results with the field's salvage", host);
        var labels = tactical.FindChildren("*", "Label", true, false).OfType<Label>().Select(label => label.Text).ToArray();
        Check(tactical.SalvagePool.Any(option => option.WholeMech && option.UnitId == enemies[0].Id) && tactical.SalvageChoices.Count == 0
            && labels.Contains("SALVAGE") && labels.Any(text => text.StartsWith("The leader is choosing salvage"))
            && labels.Any(text => text.StartsWith("Whole mech · ")), "the joined player looks over the salvage, read-only, while the leader chooses");
        Check(tactical.FindChildren("*", "Label", true, false).OfType<Label>().Where(label => label.GetParent() is HFlowContainer && label.Text.Contains(" · "))
            .All(label => label.AutowrapMode == TextServer.AutowrapMode.Off), "the joined player's salvage items keep to one line instead of wrapping letter by letter");
        Check(tactical.ReturnButton.Disabled && tactical.ReturnButton.Text == "Waiting for leader"
            && !tactical.FindChildren("*", "Button", true, false).OfType<Button>().Any(button => button.Text is "Claim Salvage" or "Take Nothing"),
            "only the leader claims salvage, and the joined player waits for the settlement");
        await PressKey(Key.Escape);
        Check(tactical.Visible, "the joined player stays on the results until the settlement arrives");
        host.FinishBattle("Salvage settled by the leader");
        await Exchange(() => tactical.SalvagePool.Count == 0 && tactical.FindChildren("*", "Label", true, false).OfType<Label>()
            .Any(label => label.Text == "Salvage settled by the leader"), "the leader's settlement replaces the salvage list", host);
        Check(!tactical.ReturnButton.Disabled && tactical.ReturnButton.Text == "Return to hangar", "the settlement lets the joined player leave the results");
        host.CloseBattle();
        await Exchange(() => host.Battle is null, "the leader leaves the results", host); await Frames();
        Check(tactical.Visible && tactical.Modal == CombatModal.Results, "the joined player stays on the results after the leader leaves them");
        await PressKey(Key.Escape);
        Check(!tactical.Visible && _app.Hangar.Visible, "the joined player returns to the hangar when they choose");
        campaign.Missions.Abandon(); host.MarkDirty();
        await Click(_app.Hangar.BackButton);
    }

    /// <summary>The leader leaves while the router is still asked to forward the port, then hosts with a router that refuses.</summary>
    private async Task TestRouterPortFailures()
    {
        var lobby = _app.Lobby;
        async Task HostLobby()
        {
            await Click(_app.MainMenu.HostButton); await Frames();
            lobby.NameInput.Text = "Dave"; lobby.NameInput.EmitSignal(LineEdit.SignalName.TextChanged, "Dave"); lobby.PortInput.Value = FreePort();
            await Click(lobby.ConfirmButton); await Frames();
        }
        var asking = new TaskCompletionSource<IDisposable?>();
        _app.RouterPortOpener = _ => asking.Task;
        await HostLobby();
        Check(lobby.SeatsShown && lobby.AddressLabel.Text.EndsWith($"Opening UDP port {lobby.PortInput.Value:0} on your router…"), "the lobby says while the port is being opened");
        await Click(lobby.BackButton);
        var late = new FakeRouterPort(); asking.SetResult(late); await Frames();
        Check(!_app.InSession && late.Closed, "a port the router opens after the leader left is closed again");

        _app.RouterPortOpener = _ => Task.FromResult<IDisposable?>(null);
        await HostLobby();
        Check(lobby.AddressLabel.Text.EndsWith($"Your router did not open UDP port {lobby.PortInput.Value:0} (UPnP may be off, or the port is forwarded to another computer). Forward it on the router for internet play."),
            "the lobby says when the router does not open the port");
        await Click(lobby.BackButton);
        Check(_app.MainMenu.Visible && !_app.InSession, "the leader leaves the lobby");
    }

    private async Task TestJoiningUi()
    {
        _app.PublicAddressLookup = () => Task.FromResult<string?>(null);
        await Click(_app.MainMenu.HostButton); await Frames();
        Check(_app.Lobby.AddressLabel.Text.Contains("your router did not say") && _app.Lobby.CopyAddressButton.Disabled,
            "the host form says when the router does not report the internet address");
        await Click(_app.Lobby.BackButton);
        await TestRouterPortFailures();
        var port = FreePort();
        using var host = new CoopHost(ENetTransport.Host(port, 1), "Dave", 2) { TerrainFactory = TestTerrains.Flat };
        await Click(_app.MainMenu.JoinButton);
        var lobby = _app.Lobby;
        Check(lobby.Visible && !lobby.Hosting && lobby.AddressInput.IsVisibleInTree(), "Join Co-op asks for the leader's address");
        lobby.NameInput.Text = "Sam"; lobby.NameInput.EmitSignal(LineEdit.SignalName.TextChanged, "Sam"); lobby.PortInput.Value = port;
        await Click(lobby.ConfirmButton);
        await Exchange(() => lobby.ClaimButtons.Count == 2 && lobby.ClaimButtons[1].Visible, "the joined player sees the free seat", host);
        Check(!lobby.ClaimButtons[0].Visible && !lobby.StartButton.Visible, "only the leader starts, and the leader's seat is taken");
        await Click(lobby.ClaimButtons[1]);
        await Exchange(() => host.CanStart && _app.LocalSlot == 1, "the joined player takes the seat", host);
        host.Start(new Random(9));
        await Exchange(() => _app.Drafting.Visible, "the joined player drafts their lance", host);
        Check(!_app.Drafting.NameInput.Visible, "only the leader names the company");
        for (var pool = 0; pool < 8; pool++) await Click(_app.Drafting.Choices[pool, 1]);
        await Click(_app.Drafting.EstablishButton);
        await Exchange(() => host.Seats[1].Drafted, "the joined player's draft reaches the leader", host);
        Check(_app.Drafting.Waiting, "the joined player waits for the leader's draft");
        host.LeaderDraft!.ForceName = "Joined Company"; host.SubmitLeaderDraft();
        await Exchange(() => _app.Office.Visible, "the company forms and the joined player reaches the office", host);
        var campaign = host.Campaign!;
        Check(!_app.IsLeader && _app.State.Roster!.ForceName == "Joined Company" && !_app.HasUnsavedChanges, "the joined player holds the leader's campaign");
        Check(campaign.Roster!.LanceMechs(1).Select(mech => mech.Definition.Id).SequenceEqual(Enumerable.Range(0, 4).Select(pool => _app.Drafting.Draft.MechCandidate(pool, 1).Id)),
            "the joined player's lance is the one they drafted");

        _app.StartAdvancing(false); await Frames();
        Check(!_app.IsAdvancing && _app.Dialog.Heading == "Time cannot advance", "only the leader advances time"); await Click(DialogButton("Close"));
        _app.ShowFiling(); await Frames();
        Check(_app.Dialog.Body.Contains("Only the leader saves"), "only the leader saves and loads"); await Click(DialogButton("Close"));
        await Click(_app.Office.PhoneButton);
        await Click(_app.Missions.NegotiateButton);
        var negotiation = _app.Negotiation;
        Check(negotiation.Visible && negotiation.AcceptButton.Disabled && negotiation.AcceptButton.TooltipText == "Only the leader accepts missions."
            && negotiation.ProposeButton.Disabled && negotiation.WalkAwayButton.Disabled && negotiation.Steppers.Values.All(pair => pair.Lower.Disabled && pair.Raise.Disabled)
            && negotiation.HintText == "The leader is negotiating these terms.", "only the leader negotiates and accepts missions; the others follow read-only");
        await PressKey(Key.Escape);
        Check(!negotiation.Visible && _app.Missions.Visible, "back from a followed negotiation returns to the offers");
        await TestOfferWithdrawn(host);
        await PressKey(Key.Escape);

        await Click(_app.Office.HangarButton);
        var mine = campaign.Roster.LanceMechs(1).First();
        _app.Hangar.Select(_app.State.Roster!.Mechs.ToList().FindIndex(mech => mech.Id == mine.Id)); await Frames();
        Check(!_app.Hangar.LanceButton.Disabled && _app.Hangar.LanceText.Text.StartsWith("Lance 2 · Sam"), "the joined player manages their own lance");
        await Click(_app.Hangar.LanceButton);
        await Exchange(() => mine.Lance is null && _app.Hangar.LanceText.Text == "Reserves", "the joined player's change goes through the leader and back", host);
        _app.Hangar.Select(0); await Frames();
        Check(_app.Hangar.LanceButton.Disabled && _app.Hangar.InstallProblem("weapon:medium-laser", MechLocation.LeftArm) == "Another player's lance",
            "the joined player cannot change the leader's lance");
        await Click(_app.Hangar.BackButton);

        while (campaign.Date < new DateOnly(3025, 4, 1)) campaign.AdvanceOneDay();
        host.MarkDirty();
        await Exchange(() => _app.Dialog.Visible && _app.Dialog.Heading == "Quarterly finances", "the joined player sees the quarterly bill", host);
        Check(DialogButton("Waiting for leader").Disabled, "only the leader settles the bill");
        campaign.PayNow(); host.MarkDirty();
        await Exchange(() => !_app.Dialog.Visible, "the bill closes once the leader pays", host);
        await JoinMission(host);

        var saved = Campaign.Restore(campaign.Snapshot());
        host.Dispose();
        await Exchange(() => _app.MainMenu.Visible && _app.UnsavedDialog.Visible && !_app.InSession, "the joined player returns to the menu when the connection drops");
        Check(_app.UnsavedDialog.Body.Contains("lost") && _app.State.RequiresDraft, "the joined player is told why, and keeps no copy of the campaign");
        using var resumed = new CoopHost(ENetTransport.Host(port, 1), "Dave", 2, saved) { TerrainFactory = TestTerrains.Flat };
        await Click(DialogButton("Rejoin"));
        await Exchange(() => resumed.CanStart && _app.LocalSlot == 1, "Rejoin reconnects to the leader and retakes the same seat", resumed);
        resumed.Start();
        await Exchange(() => _app.Office.Visible && _app.State.Roster is not null, "the rejoined player returns to the campaign", resumed);
        resumed.Shutdown("The leader left the game.");
        await Exchange(() => resumed.Finished, "the leader's connection closes once the other player has gone", resumed);
        await Exchange(() => _app.MainMenu.Visible && _app.UnsavedDialog.Visible && !_app.InSession, "the joined player returns to the menu when the leader leaves");
        Check(_app.UnsavedDialog.Body == "The leader left the game." && !_app.UnsavedDialog.FindChildren("*", "Button", true, false).OfType<Button>().Any(button => button.Text == "Rejoin" && button.IsInsideTree()),
            "a player whose leader ended the game is told so, with no seat to rejoin");
        await Click(DialogButton("Close"));
    }
}
