# Mech

A standalone BattleTech mercenary company management game built with **Godot and C#**, targeting Windows 11 x64, Linux x64, and macOS on Apple Silicon and Intel.

You draft a company of four BattleMechs and four MechWarriors, alone or in co-op where each player drafts and commands their own lance, then run it from a painted DropShip office: advance the calendar, pay quarterly bills, travel the 3025 Inner Sphere map, accept missions from the phone, refit mechs and buy equipment in the hangar, and fight missions or practice simulations in real-time tactical combat. Game rules live in [`docs/`](#structure-and-design), not in this README.

## Development prerequisites

- [Godot **4.7.2 .NET**](https://godotengine.org/download/) and its matching **.NET export templates**. The standard Godot edition does not run C# projects. Install export templates through Editor → Manage Export Templates.
- [.NET SDK **10.0.402**](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) or a newer patch in its feature band, as specified by `global.json`. The game targets .NET 10.
- Bash for the convenience commands below (available on Linux and macOS), and the `zip` command when packaging the Windows build. A Windows-specific development launcher is deferred; the exported Windows game needs neither tool.

Put `dotnet` on PATH and set `GODOT_BIN` to your .NET Godot executable if it is not already discoverable:

```sh
# Linux example; use the path where you extracted the .NET editor.
export GODOT_BIN="$HOME/tools/Godot_v4.7.2-stable_mono_linux_x86_64/Godot_v4.7.2-stable_mono_linux.x86_64"
# macOS example:
# export GODOT_BIN="/Applications/Godot_mono.app/Contents/MacOS/Godot"

./scripts/mech editor
./scripts/mech run
```

The script verifies the Godot version, builds C#, and imports assets before running. It also discovers the tools installed for this rewrite under `~/.local/share/mech-tools/`, without changing your existing Godot or shell configuration. Personal editor setup is left to you.

All artwork and the stock mech catalog are packaged locally. Running the game requires no network connection or separate .NET installation; only **Update** on the main menu contacts a server, when clicked. The map source link optionally opens the original PDF in the system browser.

Co-op games connect directly to the leader's computer on UDP port 24525 (changeable in the lobby). On a local network nothing else is needed. Over the internet, the game asks the leader's router to forward that port over UPnP; if the router does not, the leader forwards it by hand. The host menu shows the leader's internet address when the router supports UPnP, along with their local-network address. Every player must run the same build.

## Controls

Behavior behind each input is specified in [docs/design.md](docs/design.md) (strategy screens) and [docs/combat-design.md](docs/combat-design.md) with [docs/combat-tuning.md](docs/combat-tuning.md) (tactical combat).

| Input | Action |
| --- | --- |
| **Global** | |
| Right-click | Close the topmost popup, confirmation or subscreen (outside combat and the initial draft) |
| Escape | Return toward the office; in the office, open the main menu |
| Header **Main menu** | Open the main menu |
| **Audio** (main menu) | Set master, music, effects and interface volume, or mute all sound |
| **Update** (main menu) | Check for a newer version; Windows and Linux builds download and install it, other builds open the download page |
| **Initial draft** | |
| Click candidate | Select it for that pool |
| **…** | Inspect the full record without selecting |
| **Establish Company** | Commit the company name and all eight choices |
| **Confirm Lance** (co-op) | Commit your eight choices, then wait for the other players |
| **Co-op lobby** | |
| **Host Co-op** / **Join Co-op** (main menu) | Open a lobby for a new or saved co-op campaign / join one by address and port |
| **Take seat** | Claim a free player slot |
| **Start Campaign** (leader) | Begin once every seat is filled |
| **Copy address** (host menu) | Copy the internet address and port for the other players |
| **Rejoin** (after a dropped connection) | Reconnect to the same leader and retake your seat |
| **Office** | |
| Click wall chart, or Tab then Enter/Space | Open the star map |
| Click calendar | Upcoming events; click one to advance to its date, or **Next Day** |
| Click “Snooze...” post-it | Advance one day |
| Click anywhere while time advances | Stop time (and activate the clicked object) |
| Click rolodex / porthole / safe / phone / filing cabinet | Personnel / hangar / finances / missions / save and load |
| Right-click empty office | Stop time and open the main menu |
| **Star map** | |
| Click a named system, or destination search | Preview a route |
| **Embark** / **Cancel Journey** | Commit / cancel the journey |
| Drag, or arrow keys | Pan |
| Scroll, + / − | Zoom |
| Home | Fit the complete chart |
| **Find DropShip**, or the gold arrow | Center the DropShip |
| **Mission phone** | |
| Click an offer | Show its briefing |
| **Negotiate Terms** / **Abandon Mission** (leader in co-op) | Open the selected offer's negotiation / give up the current mission |
| **Negotiation** | |
| − / + beside a term | Lower / raise the proposal: payment and insurance by 10,000 C-bills, salvage by 1 pick |
| Shift+click − / + | Lower / raise payment or insurance by 100,000 C-bills |
| **Reset** / **Propose Terms** | Return the proposal to the standing terms / put it to the employer |
| **Walk Away** / **Accept Mission** (leader in co-op) | Break off negotiations / take the standing terms |
| **Hangar** | |
| Click a mech along the bottom | Select it |
| **Assign warrior** / **Unassign** | Put the chosen MechWarrior in the selected mech / take its pilot out |
| Right-drag the mech | Spin it; it springs back to front-on on release |
| Space | Hide or show the location panels over the mech |
| Tab | Cycle the mech preview: still, walking, running, standing up from a knockdown |
| F6 / F7 (debug builds) | Select the previewed mech's next hardpoint / cycle its weapon visual |
| Hover a critical slot | Item mass, slots and condition |
| Right-click a weapon, ammo bin, heat sink or jump jet | Remove it (pending until applied) |
| **Inventory** / **Market** tabs | Show spares in storage / systems for sale where the DropShip is in orbit |
| Drag a storage line onto a location panel | Install the spare there (pending until applied); Escape or right-click cancels the drag |
| Drag a market line onto a location panel | Buy and install it (a pending purchase until applied) |
| **Apply** / **Reset** | Commit / discard the selected mech's pending loadout changes |
| **Move to reserves** / **Add to Lance N** | Take the selected mech out of your lance / put a reserve mech into it |
| **Simulate Deployment** | Choose Randomized enemy or Mirror match, then 1–4 mechs and a terrain seed |
| **Quick Launch** (leader in co-op) | Fight the accepted mission: choose 1–4 mechs, then **Launch mission** |
| **Ready** / **Not Ready** (co-op force selection) | Mark your chosen mechs ready for the leader to launch / unlock them |
| **Combat** | |
| Left-click inside the drop zone (drop phase) | Choose or move your lance's drop site |
| **Ready** / **Force Start** (drop phase) | Confirm your drop site / (leader) drop every lance still choosing at a random site and begin |
| Click / drag | Select friendly mechs |
| Shift+click | Add to / remove from selection |
| 1–4 / Shift+1–4 | Select / toggle a deployment slot |
| 5 | Select the whole lance |
| Right-click ground / enemy / friendly | Move / set priority target / Follow |
| Alt+right-click / Ctrl+right-click | The same, setting the selection to Walk / Run |
| Shift+right-click ground / friendly | Queue a Move / Follow behind the selection's other orders |
| Z | Stop the selection and clear its orders |
| X / C | Set the desired speed to walk / run |
| Drag / click the sidebar speed gauge | Set the selection's desired speed (10 km/h up to run speed) |
| Drag / click the sidebar ammo gauge | Set how sparingly the selection fires ammunition (left: freely; right: optimal shots only) |
| J, then right-click ground | Jump there (Escape cancels) |
| F | Turn Hold fire on or off |
| Command strip buttons | Stop, Walk, Run, Jump, range rings, shoulder view, battle log and controls |
| R / command strip range button | Cycle the selection's rings: sensor range, weapon range, firing arcs |
| Drag / click the sidebar heat bar | Set the selection's heat limit (0–60): weapons and jumps wait while heat is above it |
| **✕** beside the priority target | Remove the selection's priority target |
| **Eject**, pressed twice | The selection's MechWarriors eject: they survive, injured, and their mechs are left disabled |
| **Accept** / **Refuse** (surrender notice; co-op leader) | Take a surrendering enemy's pilot hostage / refuse, so an unarmed enemy flees |
| **Maintain Range** checkbox / slider | Keep (or stop keeping) the preferred distance from the priority target / set that distance |
| Space | Pause or resume (in co-op, your own pause toggle) |
| , / . | Resume at 1x / fast-forward at 4x (in co-op, the leader only) |
| V (co-op) | Ping the ground under the cursor for every player |
| **Stop Waiting** (co-op leader) | End the game while a player is disconnected; the campaign resumes from the mission-start save |
| WASD / arrows, middle-drag | Pan (hold Shift for 5× speed) |
| Wheel | Zoom about the cursor (scrolls the battle log while over it) |
| Click / drag the minimap | Carry the camera there |
| M | Show or hide the minimap |
| Click an alert | Carry the camera to the mech it concerns |
| **Pause automatically on** (Combat menu) | Pause on first contact, an own mech crippled, or an own pilot panicking |
| Right-drag, Q/E, Shift+middle-drag | Rotate |
| Home | Arena overview |
| Backtick (`` ` ``) | Reset camera and frame the selection |
| T | Shoulder view of each selected mech in turn, with sight lines to detected enemies, then back to the overhead camera |
| Shift+backtick (~) | Toggle the battle log |
| ? (Shift+/) | Show or hide the controls panel (the battle keeps running) |
| Hover a detected enemy | Show each selected mech's range to it and best shot |
| Hover a paperdoll location | List the systems installed there by condition |
| Escape | Combat menu (Resume, Mission Details, Audio, and End Simulation or, in a mission, Withdraw or End Battle) |

## Build and test

```sh
./scripts/mech build
./scripts/mech unit
./scripts/mech test [group...]
./scripts/mech test --list
./scripts/mech capture [group...]
```

Tests are split into screen-sized groups (`menu`, `draft`, `office`, `map`, `roster`, `hangar`, `missions`, `finance`, `catalog`, `combat-sim`, `combat-ui`, `mech-visuals`, `multiplayer`, `layout`, `update`), plus `combat-layout`, a quick subset of `combat-ui` that the full run skips. With no group named, the full suite runs. Groups run in parallel processes (`MECH_TEST_JOBS`, default 4) with their logs in `TestResults/test-logs/`. `catalog` and `combat-sim` are unit tests only. See [testing](docs/testing.md) for what each group covers and when to run the full suite.

`unit` runs the engine-free model checks with `dotnet test --project Tests.Unit`, without Godot; CI runs it on every push. `test` runs the unit classes for the named groups too. `test` runs a C# headless Godot test scene with a nonzero exit code on failure. It checks all ten tactical acceptance scenarios, campaign isolation, deployment eligibility, simultaneous fire, location damage, shared detection, pursuit, targeting, AI, and actual combat controls, heat and climate, jumping, terrain and biomes, alongside star routing, system owners, travel, quarterly finances, saves, missions, reputation, Quick Launch and mission settlement, drafting, assignments, loadouts and market purchases, health, navigation and resizing, and co-op sessions played over ENet loopback. Tests use isolated temporary saves. `capture` runs the same checks with a graphical display and saves deployment, combat, damage reports, draft, rolodex, hangar, office, mission, map, menu, finance, and payment screenshots to `TestResults/`.

After building, the menu and unsaved-change checks can also run directly:

```sh
timeout 90s "$GODOT_BIN" --headless --path . --scene res://Tests/SmokeTests.tscn -- --groups=menu --menu-quit
```

This checks explicit navigation routes, nested popup and modal back actions, draft abandonment, screen restoration and focus recovery, dirty and clean replacement flows, canceled quit, save/load failures, and clean menu Quit. Use `--clean-window-quit` instead to check clean window close, or `--discard-quit` to check confirmed Quit Without Saving. These exit checks use separate processes because success terminates the game.

The focused callback-queue regression can run without desktop mouse focus. After building, run the following with the pinned .NET Godot executable; the external timeout also catches layout loops that block engine timers:

```sh
timeout 90s "$GODOT_BIN" --headless --path . --scene res://Tests/SmokeTests.tscn -- --groups=combat-layout
# Render the same cases and save contact-preview/inspection captures:
timeout 90s "$GODOT_BIN" --path . --scene res://Tests/SmokeTests.tscn -- --groups=combat-layout --screenshots
```

These layout checks also run in the `combat-ui` group. The isolated scrollbar reproduction sweeps panel heights around the former freeze threshold; live contact checks cover detection before firing, information-band changes and resizing.

The equivalent direct commands, once tools are on PATH, are:

```sh
dotnet build Mech.csproj
godot --headless --path . --editor --import
godot --headless --path . --scene res://Tests/SmokeTests.tscn
godot --path .
```

`godot` above must be the pinned .NET editor. The test scene is excluded from release exports; its C# test runner is also excluded from release compilation.

## Desktop exports

```sh
./scripts/mech export-linux
./scripts/mech export-macos
./scripts/mech export-windows
# Or build all three:
./scripts/mech exports
# Start the next feature set (any export command takes --feature):
./scripts/mech exports --feature
# Show the version:
./scripts/mech version
```

**Versions** read `0.<feature>.<build>`, such as `0.01.07`, and appear in each archive's name and on the main menu. `version.cfg` holds the feature and build numbers and a hash of the exported content; commit it with each export. Every export command first compares that hash with the current content: if anything an export is built from changed (anything but tests, docs, `scripts/` and Markdown), the build number rises by one; if not, the export keeps the last version, so Linux, Windows and macOS exports of the same content share a version. The feature number rises only through an export given `--feature`, such as `./scripts/mech exports --feature`, which raises it by one and resets the build number to 0 whether or not the content changed: `0.02.05` becomes `0.03.00`. Run it once per feature set; each run raises the feature number again. The first number stays 0. Each export writes its version into `project.godot` (`config/version`), where the game reads it.

- **Windows 11 (Intel/AMD x64):** `Builds/Mech-windows-x64-<version>.zip`. Extract the entire archive to a folder, then launch `Mech.exe`. Keep `Mech.pck` and the `data_Mech_windows_x86_64` runtime directory beside the executable. The runtime is bundled, so players do not install .NET separately. This is an unsigned development build without an installer.
- **Linux:** `Builds/Mech-linux-x64-<version>.tar.gz`. Extract the entire archive, then run `./Mech.x86_64`. Keep its `data_Mech_linuxbsd_x86_64` directory beside the executable; it contains the bundled .NET runtime and game assembly.
- **macOS 14 or newer:** `Builds/Mech-macos-universal-<version>.zip` (also left at `Builds/macOS/Mech.zip`), containing a Universal 2 `.app` with both Apple Silicon and Intel runtime payloads. Extract and open `Mech.app`. The development preset uses ad-hoc signing, without Apple notarization. macOS may require explicit approval in System Settings → Privacy & Security for downloaded development builds.

The Compatibility renderer supports the 2D command screens and the procedural 3D tactical arena. Windows executable resource modification is disabled so development exports can be produced from Linux/macOS without Windows resource-editing tools. Public-release signing and macOS notarization are outside this first slice.

### Creating a release

A release puts the Windows and Linux archives on [GitHub Releases](https://github.com/davelawson/mech/releases), where the game's [Update](docs/design.md#updates-confirmed-december-1-2026) finds them. It needs `gh` (logged in), `openssl`, `zip` and `sha256sum`. AI assistants publish only when asked.

For each release, on `main`:

1. Commit every change that goes into it. The build number rises by itself; to start a new feature set instead (`0.02.07` → `0.03.00`), give the export in step 2 `--feature`.
2. Stamp the version and build the exports, then commit and push the stamp:

   ```sh
   ./scripts/mech exports
   git add version.cfg project.godot
   git commit -m "version $(./scripts/mech version)"
   git push
   ```

3. Publish:

   ```sh
   ./scripts/mech publish
   ```

   Once its exports finish it waits for the signing key's passphrase, which does not show while typed. It then uploads about 0.7 GB. The release is public once it prints `Published v<version>.`
4. Check that **Update** in an installed older version offers the new one.

Don't create the release or its tag on GitHub by hand: `publish` makes both. It refuses unless the tree is clean, `HEAD` is the pushed `main`, the stamped version matches the content (if not, repeat step 2), and that version is not yet public. It exports again, signs the manifest (`update.json`), uploads everything to a draft release tagged `v<version>`, and only then makes it public. If it fails, run it again: at most a draft is left, which the next run replaces.

Fix a broken release by publishing a higher version, because the game never installs an older one. Builds before 0.01.06, the first release with the updater, need one last download by hand.

**The signing key** already exists: `./scripts/mech publish-key` made it, once. Its passphrase-encrypted private half is at `~/.config/mech/update-key.pem`, outside the repository, and its public half is in `Scripts/UpdateKey.cs`. Back up the private key and passphrase, because without them installed games can only be updated by hand. To publish from another machine, copy the private key to the same place there.

### Platform verification

| Target | Export/package inspection | Native launch and input |
| --- | --- | --- |
| Linux x64 | Verified | Verified |
| Windows 11 x64 | Verified x64 executable, resource pack, bundled runtime, and ZIP integrity | Pending Windows environment |
| macOS Apple Silicon and Intel | Verified Universal 2 bundle and both runtimes | Pending Mac hardware |

The Windows updater is **unverified on real Windows**. Under Wine 11 (from Proton), a Windows export updated itself to another over a local server, and put the old version back when a file was locked. Wine lacks the key import behind the signature check, so that check was verified on Linux only. On Linux, an export updated itself to another over a local server with the signature check, put the old version back when a file could not be moved, and updated with a second copy running. The first live trial, on each platform, is one version installed by hand and the next through Update.

The native acceptance loop is: launch without a separately installed .NET runtime → open the wall map → pan/zoom with mouse and keyboard → resize the window → return to the office and reopen the map. Producing and inspecting a cross-platform export on Linux does not establish native runtime verification.

## Voice clips

Pilot voice clips are rendered offline with text-to-speech by the Python tools in `scripts/voice/`, into `Assets/Audio/voice/` as Ogg files the game ships. The tools themselves are development only and are not exported with the game. What each script does is in [docs/audio.md](docs/audio.md#voice-tools).

Prerequisites: an NVIDIA GPU, [uv](https://docs.astral.sh/uv/), `ffmpeg` with the `rubberband` filter, `espeak-ng`, and VLC for playback. On Debian or Ubuntu:

```sh
curl -LsSf https://astral.sh/uv/install.sh | sh
sudo apt install ffmpeg espeak-ng vlc
```

Set up the Python environment once. `uv sync` creates `scripts/voice/.venv/` from `pyproject.toml` and `uv.lock`, with Python 3.11 and every pinned package:

```sh
cd scripts/voice
uv sync
```

Generate the clips, then play them. `uv run` uses `.venv/` without activating it. The first run downloads a few GB of model weights into the Hugging Face cache.

```sh
uv run python generate-assets.py    # renders new or changed Assets/Audio/voice/<line>/<voice>_<level>.ogg clips
cd ../../Assets/Audio/voice
cvlc --play-and-exit heavy-mech-spotted/am_onyx_calm.ogg    # play one clip
cvlc --play-and-exit heavy-mech-spotted/*_stressed.ogg      # play several, one after another
cvlc --play-and-exit */am_onyx_*.ogg                        # every line from one voice
```

A clip is rendered again when the script's text or settings for it, or its reference voice, have changed; clips that are still current are kept. Delete a clip to render a new take of it. Commit new clips with their `.import` files (made by `./scripts/mech build` or `run`) and `scripts/voice/manifest.json`, which records what each clip was rendered from. To regenerate the reference voices in `voice-references/`, run `uv run python kokoro_voices.py`.

## Structure and design

`Scenes/` contains the command shell, office, and map scenes. `Scripts/` contains their C# behavior, native menus/dialogs, shared Control styling, map geometry, the scene-independent campaign model with atomic manual saves, the isolated combat model plus procedural battlefield/UI, and the co-op session, protocol and ENet transport. `Assets/` holds only active runtime artwork, prepared models, their required textures and import settings. Model preparation reads external MW5 source exports directly; see [mech models](docs/mech-models.md). `Tests/` contains the native acceptance scene and campaign/combat checks; `Tests.Unit/` holds the engine-free model checks. There is no browser application or Node.js dependency.

- [Confirmed design](docs/design.md)
- [Tactical combat design](docs/combat-design.md) and [implementation defaults](docs/combat-tuning.md)
- [Mech models and condition display](docs/mech-models.md)
- [Domain glossary](CONTEXT.md)
- [Strategy and combat boundary](docs/adr/0001-strategy-and-combat-boundary.md) and [continuous combat timing](docs/adr/0002-continuous-combat-timing.md), and [cooperative multiplayer](docs/adr/0003-cooperative-multiplayer.md)
- [Artwork sources, image-edit prompts, and measured display regions](docs/artwork.md)
- [Sound cues, music and CC0 audio sources](docs/audio.md)
- [Classic stock unit data, source revision and attribution](Data/README.md)

Godot Engine is distributed under the [MIT license](https://godotengine.org/license/). The third-party BattleTech map retains its original rights and attribution.
