# Platform audio

Unimplemented ideas and known issues.

## Lobby

Right click shouldn't go back a screen here (opt the Lobby out of right-click back, as the draft is).

## Main Menu

- Smaller updates: split the models into their own pack, separate the Linux pack from its executable, and download only files whose hash changed.

- Check for a newer version at launch, so the button can read "Update available".

- Show release notes in the Update dialog.

- Update on macOS: publish an archive and install it.

- Refuse to install an update while a second copy of the game is running from the same folder.

## File Menu

- Display wealth, funds, date, and company name for each save

## Networking

- Sporadic lag from Matt's end.  Can we add logging for events like that in multiplayer.

## Audio

- Flamers make no sound where the stream lands, unlike shells, bullets and missiles. Add a fire-roar cue, and check that the firing cue lasts as long as the one-second stream.

- Give pilot voices their own Voice bus and a slider in the Audio panel; they play on the Interface bus for now.

- Render the British voices (`bf_*`, `bm_*`; their reference clips are already in `scripts/voice/voice-references/`) and add them to `PilotVoices.All`.

- Vary order answers so repeated orders sound less samey: render a few takes of each line and pick one at random, or let the selected MechWarriors take turns answering instead of always the first selected.

- Let a MechWarrior's death and ejection reports cut in ahead of the radio calls waiting: one is dropped when three calls already wait (`SoundPlayer.VoiceQueueLimit`).

- In co-op, battle reports (surrender offers, capture calls, *Objective reached.*) are heard only by the player whose mech is nearest. Consider letting every player hear the ones about the whole company.

- A control zone capture that stalls and starts again (control falls back to the enemy's end, then the company pushes again) is called *We're claiming an objective.* again. Consider calling each side's capture once per zone.

<a id="video"></a>
