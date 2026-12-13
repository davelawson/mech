using Godot;

namespace Mech.Tests;

public partial class SmokeTests
{
    private async Task TestLaunchIntro()
    {
        // Keep the menu behind the film so a skip that leaks through can activate the focused New Company button.
        var layer = new CanvasLayer();
        AddChild(layer);
        foreach (var ending in new[] { "automatic", "keyboard", "mouse" })
        {
            var intro = new LaunchIntro();
            var finishes = 0;
            intro.Finished += () => finishes++;
            layer.AddChild(intro);
            intro.SetProcess(false);
            if (ending == "automatic")
            {
                var sound = intro.GetChildren().OfType<SoundPlayer>().Single();
                double now = 0;
                sound.Clock = () => now;
                void Advance(double seconds)
                {
                    now += seconds;
                    intro._Process(seconds);
                }

                Advance(1.5);
                await Capture("launch-galatea");
                Advance(4);
                await Capture("launch-drive");
                Advance(4.4);
                var models = intro.FindChildren("*", "Node3D", true, false).OfType<MechModel>().ToArray();
                var lance = models.Where(model => model.IsVisibleInTree()).ToArray();
                var enemy = models.Single(model => model.ChassisId == "atlas");
                Check(lance.Length == 4 && !enemy.Visible && lance.All(model => model.Position.Y is > 0 and < 44),
                    "all four mechs leave the Leopard and descend together");
                await Capture("launch-release");
                Advance(1);
                Check(sound.Count(Cue.ShellExplosion) > 0 && sound.Count(Cue.FireAutocannon) > 0 && sound.Count(Cue.Landing) == 0,
                    "the lance comes under fire before touchdown");
                await Capture("launch-under-fire");
                // Step through the four staggered touchdowns.
                double[] intervals = [.4, .3, .4, .5];
                for (var i = 0; i < intervals.Length; i++)
                {
                    Advance(intervals[i]);
                    var landed = lance.Count(model => Mathf.IsZeroApprox(model.Position.Y));
                    Check(landed == i + 1 && sound.Count(Cue.Landing) == i + 1,
                        $"mech {i + 1} lands with its own impact ({landed} down, {sound.Count(Cue.Landing)} sounds)");
                }
                await Capture("launch-landing");
                Advance(1.5);
                Check(lance.All(model => model.Position.Z < 3), "the lance advances after landing");
                await Capture("launch-advance");
                Advance(2);
                Check(enemy.IsVisibleInTree() && sound.VoiceClip == new PilotVoice("af_kore").Clip("assault-mech-spotted", PilotVoices.Stressed),
                    "the enemy Atlas emerges with its contact call");
                await Capture("launch-contact");
                Advance(.9);
                // Sample the whole barrage, including gaps between waves. Ignore the Atlas's earlier shot.
                var start = now;
                double[] Times(Cue cue) => sound.Recent.Where(item => item.Cue == cue && item.At > start).Select(item => item.At).ToArray();
                void PlayUntil(double end)
                {
                    while (now < end - .001) Advance(Math.Min(.05, end - now));
                }
                PlayUntil(17.35);
                Check(sound.VoiceClip == new PilotVoice("am_onyx").Clip(PilotVoices.TargetAck, PilotVoices.Stressed),
                    "the pilot acknowledges the contact");
                await Capture("launch-counterattack");
                PlayUntil(19.4);
                await Capture("launch-salvo");
                PlayUntil(21);
                await Capture("launch-chase");
                PlayUntil(22.55);
                await Capture("launch-impact");
                PlayUntil(24);
                var waves = Times(Cue.FireSmallLaser);
                Check(waves.Length >= 2 && waves[^1] - waves[0] >= 5 &&
                    new[] { Cue.FireAutocannon, Cue.FirePpc, Cue.FireMissiles }.All(cue => Times(cue).SequenceEqual(waves)),
                    "all four fire together in repeated volleys spanning at least five seconds");
                var hits = Times(Cue.ShellExplosion);
                Check(hits.Length == waves.Length && Times(Cue.PpcBurst).Length == waves.Length &&
                    Times(Cue.MissileExplosion).Last() - hits.First() >= 5 && sound.Count(Cue.AmmoExplosion) == 0,
                    "over five seconds of impacts reach the Atlas before the ammo explosion");
                PlayUntil(24.55);
                Check(sound.Count(Cue.AmmoExplosion) == 1 && sound.Count(Cue.Knockdown) == 0 &&
                    Math.Abs(enemy.Rotation.X) < .2f && sound.VoiceClip == new PilotVoice("am_onyx").Clip("enemy-ammo-explosion", PilotVoices.Stressed),
                    "the ammo detonates while the Atlas is still standing and the pilot calls it out");
                await Capture("launch-ammo-explosion");
                PlayUntil(27);
                var reinforcements = models.Except(lance).Where(model => model != enemy).ToArray();
                Check(enemy.Rotation.X < -1.4f && sound.Count(Cue.Knockdown) == 1 && reinforcements.All(model => !model.Visible) &&
                    sound.VoiceClip == new PilotVoice("am_onyx").Clip("target-destroyed", PilotVoices.Stressed),
                    "the Atlas falls and the pilot confirms it before the second lance appears");
                await Capture("launch-aftermath");
                Advance(1.5);
                Check(reinforcements.Length == 4 && reinforcements.Select(model => model.ChassisId).Distinct().Count() == 4 &&
                    reinforcements.All(model => model.IsVisibleInTree() &&
                        DraftCatalog.Mech(model.ChassisId).WeightClass is MechWeightClass.Heavy or MechWeightClass.Assault) &&
                    sound.VoiceClip == new PilotVoice("am_fenrir").Clip("heavy-mech-spotted", PilotVoices.Stressed),
                    "a new contact call reveals four distinct heavy or assault mechs");
                var positions = reinforcements.ToDictionary(model => model, model => model.Position.Z);
                await Capture("launch-reinforcements");
                Advance(2.5);
                Check(reinforcements.All(model => model.Position.Z > positions[model] + 7 && model.Position.Z < enemy.Position.Z) &&
                    sound.VoiceClip == new PilotVoice("af_kore").Clip("panic", PilotVoices.Stressed),
                    "all four advance behind the wreck as the pilot calls for retreat");
                await Capture("launch-retreat");
                Advance(2.5);
                await Capture("launch-title");
                Check(sound.Count(Cue.FirstLight) == 1 && SoundBank.Cues[Cue.FirstLight].Bus == SoundBus.Music,
                    "the launch score plays once on the music bus");
                Check(finishes == 0, "the title is still on screen before the final fade");
                Advance(2.51); // Step just beyond 36 seconds, allowing for float rounding.
            }
            else if (ending == "keyboard") { intro._Process(24.5); await PressKey(Key.Enter); }
            else await Click(_app.MainMenu.NewButton);
            Check(finishes == 1 && _app.MainMenu.Visible && !_app.Dialog.Visible, $"{ending} launch ending leaves the menu alone");
            intro._Process(37);
            Check(finishes == 1, "the film hands off only once");
            intro.QueueFree();
            await Frames();
        }
        layer.QueueFree();
    }

    private async Task ResumeFromMenu()
    {
        _app.ShowMainMenu(); await Frames();
        Check(_app.MainMenu.Visible && _app.MainMenu.ResumeButton.Visible && !_app.Dialog.Visible,
            "entering menu retains a resumable campaign without a confirmation");
        await Click(_app.MainMenu.ResumeButton);
        Check(!_app.MainMenu.Visible && !_app.IsAdvancing, "Resume leaves campaign time paused");
    }

    private async Task TestMenuResumeUi()
    {
        _app.ShowOffice(); await Frames();
        var state = _app.State;
        _app.StartAdvancing(true);
        _app.ShowMainMenu();
        Check(_app.MainMenu.VersionLabel.Visible == (MainMenuScreen.Version.Length > 0)
            && (MainMenuScreen.Version.Length == 0 || _app.MainMenu.VersionLabel.Text == $"Version {MainMenuScreen.Version}"),
            "the main menu shows the build version once an export has stamped one");
        var date = state.Date;
        await Delay(.15);
        Check(!_app.IsAdvancing && state.Date == date, "campaign time stays frozen in the menu");
        await Click(_app.MainMenu.ResumeButton);
        Check(_app.Office.Visible && ReferenceEquals(state, _app.State) && !_app.IsAdvancing,
            "office Resume retains the live company and pauses its clock");

        _app.ShowMap(); await Frames();
        _app.StarMap.Viewport.ZoomBy(2);
        _app.StarMap.Viewport.Transform.Pan(new Vector2(50, 40));
        _app.StarMap.Search.Text = "Galatea";
        _app.StarMap.Search.GrabFocus();
        var zoom = _app.StarMap.Viewport.Transform.Zoom;
        var offset = _app.StarMap.Viewport.Transform.Offset;
        await ResumeFromMenu();
        Check(_app.StarMap.Visible && !_app.Office.Visible && _app.StarMap.Search.Text == "Galatea"
            && _app.StarMap.Search.HasFocus() && _app.StarMap.Viewport.Transform.Zoom == zoom
            && _app.StarMap.Viewport.Transform.Offset.IsEqualApprox(offset),
            "Resume restores the map view, search and focus");
        _app.StarMap.Search.Text = "";
        _app.StarMap.Viewport.Fit();

        _app.ShowHangar(); await Frames();
        _app.Hangar.Select(2);
        var selected = _app.Hangar.SelectedMech;
        _app.ShowMainMenu(); await Frames();
        await PressKey(Key.Escape);
        Check(_app.Hangar.Visible && !_app.MainMenu.Visible && !_app.Office.Visible && _app.Hangar.SelectedMech == selected,
            "Escape in the main menu restores the hangar mech without rebuilding controls");
        _app.ShowMainMenu(); await Frames();
        await Click(_app.MainMenu.ResumeButton);
        Check(_app.Hangar.Visible && !_app.Office.Visible && _app.Hangar.SelectedMech == selected,
            "Resume restores hangar mech without rebuilding controls");
        _app.ShowWarriors(); await Frames();
        Check(_app.Rolodex.Visible && _app.Hangar.Visible, "personnel opens over hangar before resuming");
        await Click(_app.Rolodex.NextButton);
        var card = _app.Rolodex.CardName.Text;
        await ResumeFromMenu();
        Check(_app.Rolodex.Visible && _app.Hangar.Visible && _app.Rolodex.CardName.Text == card,
            $"Resume restores the personnel card over its original hangar (personnel={_app.Rolodex.Visible}, hangar={_app.Hangar.Visible}, card={_app.Rolodex.CardName.Text == card})");
        await PressKey(Key.Escape);
        Check(!_app.Rolodex.Visible && _app.Hangar.Visible && _app.Hangar.WarriorsButton.HasFocus(),
            "resumed personnel still returns to its hangar parent");

        _app.ShowOffice(); _app.ShowMissions(); await Frames();
        var mission = _app.Missions.MissionName.Text;
        _app.Missions.CloseButton.GrabFocus();
        await ResumeFromMenu();
        Check(_app.Missions.Visible && _app.Office.Visible && _app.Missions.MissionName.Text == mission
            && _app.Missions.CloseButton.HasFocus(), "Resume restores the mission panel and focus");
        await PressKey(Key.Escape);

        // A menu confirmation must not replace the contents of a suspended strategic dialog.
        state.AdvanceOneDay();
        SeedSave(state);
        _app.ShowFinances(); await Frames();
        var heading = _app.Dialog.Heading;
        var close = DialogButton("Close"); close.GrabFocus();
        _app.ShowMainMenu(); await Frames();
        await Click(_app.MainMenu.NewButton);
        Check(_app.UnsavedDialog.Visible && _app.UnsavedDialog.Heading == "Start a new company?",
            "new company warns about unsaved changes");
        await PressKey(Key.Escape);
        await Click(_app.MainMenu.ResumeButton);
        Check(_app.Dialog.Visible && _app.Dialog.Heading == heading && close.HasFocus(),
            "canceling replacement preserves suspended dialog contents and focus");
        GetWindow().EmitSignal(Window.SignalName.CloseRequested); await Frames();
        Check(_app.UnsavedDialog.Visible && _app.Dialog.Visible && _app.UnsavedDialog.Heading == "Quit game?",
            "window close protects unsaved progress over an existing dialog");
        GetWindow().EmitSignal(Window.SignalName.CloseRequested); await Frames();
        await RightClick(DialogButton("Cancel").GetGlobalRect().GetCenter());
        Check(!_app.UnsavedDialog.Visible && _app.Dialog.Visible && close.HasFocus() && ReferenceEquals(state, _app.State),
            "canceling repeated window close preserves the original modal and company");
        await Click(close);
        Check(!_app.Dialog.Visible && _app.Office.SafeButton.HasFocus(), "original modal still closes with its original return focus");
    }

    private async Task SaveMenuTestCompany()
    {
        _app.ShowOffice(); _app.ShowFiling(); await Frames();
        await Click(SlotButton(0)); await Click(DialogButton("Save"));
        Check(_app.Saves.Status.Text.StartsWith("Saved ") && !_app.HasUnsavedChanges,
            "successful manual save clears unsaved changes");
        await Click(_app.Saves.CloseButton);
    }

    private async Task TestUnsavedChangesUi()
    {
        _app.StartNewCompany(); await FinishDraft();
        Check(_app.HasUnsavedChanges, "newly established company is unsaved before its first save");
        await SaveMenuTestCompany();
        await ResumeFromMenu();
        _app.ShowMap(); await Frames(); _app.StarMap.Viewport.ZoomBy(2);
        _app.ShowHangar(); await Frames(); _app.Hangar.Select(1);
        Check(!_app.HasUnsavedChanges, "navigation, zoom and selections do not mark campaign data unsaved");
        _app.ShowOffice(); _app.ShowMissions(); await Frames();
        Check(_app.HasUnsavedChanges, "marking new mission offers seen counts as unsaved campaign data");
        await PressKey(Key.Escape); await SaveMenuTestCompany();

        var roster = _app.State.Roster!;
        var mech = roster.Mechs[0]; var warrior = mech.WarriorId;
        roster.Assign(mech.Id, null);
        Check(_app.HasUnsavedChanges, "assignment changes are detected without UI notifications");
        roster.Assign(mech.Id, warrior);
        Check(!_app.HasUnsavedChanges, "reverting campaign data to its saved values clears unsaved status");
        _app.State.AdvanceOneDay();
        Check(_app.HasUnsavedChanges, "advancing campaign time marks progress unsaved");

        _app.ShowMainMenu(); await Frames();
        var state = _app.State;
        await Click(_app.MainMenu.QuitButton);
        Check(_app.UnsavedDialog.Visible && _app.UnsavedDialog.Heading == "Quit game?"
            && DialogButton("Quit Without Saving").IsVisibleInTree(), "menu Quit offers an explicit discard action");
        await Click(DialogButton("Cancel"));
        Check(_app.MainMenu.Visible && !_app.UnsavedDialog.Visible && _app.HasUnsavedChanges
            && ReferenceEquals(state, _app.State) && _app.MainMenu.QuitButton.HasFocus(),
            "canceling Quit keeps the company, changes and menu focus");
        await Click(_app.MainMenu.LoadButton);
        Check(_app.Saves.Visible && !_app.SaveDialog.Visible && ReferenceEquals(state, _app.State), "menu Load opens the save grid without asking yet");
        await Click(SlotButton(0));
        Check(_app.SaveDialog.Visible && _app.SaveDialog.Body.Contains("unsaved changes"), "dirty menu Load requests confirmation on choosing a save");
        await Click(DialogButton("Cancel"));
        Check(ReferenceEquals(state, _app.State) && _app.HasUnsavedChanges && _app.Saves.Visible && SlotButton(0).HasFocus(),
            "canceling Load retains unsaved progress and returns to the grid");
        await Click(SlotButton(0)); await Click(DialogButton("Load Game"));
        Check(!ReferenceEquals(state, _app.State) && !_app.HasUnsavedChanges && !_app.Saves.Visible && _app.Office.Visible,
            "successful load establishes a clean comparison baseline");
        _app.ShowMainMenu(); await Frames(); await Click(_app.MainMenu.LoadButton); await Click(SlotButton(0));
        Check(_app.Office.Visible && !_app.SaveDialog.Visible && !_app.HasUnsavedChanges, "clean menu Load skips discard confirmation");
        _app.ShowFiling(); await Frames(); await Click(_app.Saves.LoadTab); await Click(SlotButton(0));
        Check(_app.Office.Visible && !_app.Saves.Visible && !_app.SaveDialog.Visible, "clean filing Load skips discard confirmation");

        _app.State.AdvanceOneDay();
        _app.ShowFinances(); await Frames();
        var close = DialogButton("Close");
        var newest = _app.SoloSaves.PathOf(_app.SoloSaves.List()[0].Id);
        var saved = System.IO.File.ReadAllText(newest);
        System.IO.File.WriteAllText(newest, "invalid save");
        _app.ShowMainMenu(); await Frames();
        state = _app.State;
        await Click(_app.MainMenu.LoadButton); await Click(SlotNamed("Unreadable save")); await Click(DialogButton("Load Game"));
        Check(_app.SaveDialog.Heading == "Unable to load" && ReferenceEquals(state, _app.State) && _app.HasUnsavedChanges,
            "failed menu load retains company and dirty baseline");
        await Click(DialogButton("Close")); await Click(_app.Saves.CloseButton);
        Check(_app.MainMenu.Visible && _app.MainMenu.LoadButton.HasFocus(), "closing the grid returns to Load Game");
        await Click(_app.MainMenu.ResumeButton);
        Check(_app.Dialog.Visible && _app.Dialog.Heading == "Quarterly finances" && GodotObject.IsInstanceValid(close),
            "failed menu load also preserves the suspended strategic dialog");
        await Click(close);
        System.IO.File.WriteAllText(newest, saved);

        // Replacing the solo save folder with a file forces a real, isolated storage failure.
        var folder = _app.SoloSaves.Directory; var aside = folder + "-aside";
        System.IO.Directory.Move(folder, aside); System.IO.File.WriteAllText(folder, "");
        try
        {
            _app.ShowFiling(); await Frames(); await Click(SlotButton(0)); await Click(DialogButton("Save"));
            Check(_app.SaveDialog.Heading == "Unable to save" && _app.HasUnsavedChanges, "failed save does not clear unsaved changes");
            await Click(DialogButton("Back"));
            Check(_app.Saves.Visible && !_app.SaveDialog.Visible, "Back from a failed save returns to the grid");
            await Click(_app.Saves.CloseButton);
        }
        finally
        {
            System.IO.File.Delete(folder);
            System.IO.Directory.Move(aside, folder);
        }
        _app.ShowOffice();
        await SaveMenuTestCompany();
        _app.ShowMainMenu(); await Frames(); await Click(_app.MainMenu.NewButton);
        Check(_app.Dialog.Visible && _app.Dialog.Heading == "Starting scenario" && !_app.UnsavedDialog.Visible,
            "clean New Company skips confirmation and asks for a starting scenario");
        await ChooseScenario();
        Check(_app.Drafting.Visible && !_app.MainMenu.ResumeButton.IsVisibleInTree(), "choosing a scenario discards the old resume destination");
        await FinishDraft(); await SaveMenuTestCompany();
    }
}
