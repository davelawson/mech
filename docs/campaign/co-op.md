# Campaign co-op

Behavior owner for this topic. Related: [Draft/lobby UI](../ui/draft-lobby.md).

## Lances and player slots

A company has one fixed lance per player slot (one in solo); each holds up to four mechs. Others are reserves. Only the player's own lance appears in force selection; reserves never deploy.

Every campaign edit is a command from a player slot. [ADR 0003](../adr/0003-cooperative-multiplayer.md#roles-and-ownership) defines leader powers and ownership. Any player can hire or dismiss a company officer and recruit a MechWarrior. Dismissing a MechWarrior requires an unassigned warrior or control of their mech. Transfers require control of both mechs, and a player may add only to their own lance.

## Co-op sessions

[ADR 0003](../adr/0003-cooperative-multiplayer.md) defines authority, protocol and shared resources.

- **Sync:** leader applies/validates commands; refusals show Not possible. Broadcast changing campaign at most 5 Hz, retaining pending hangar changes that remain valid. Players browse independently. Other lances are read-only.

- **Saves:** leader saves co-op slots with player names. Loading mid-game confirms, ends the session and reopens the host lobby with the same name/port and loaded seats; show Ending the previous game… until notifications finish. Others rejoin. Local simulated deployments remain available on each player's own lance.

- **Leaving/reconnecting:** see [Co-op disconnects](#co-op-disconnects). Leaving via main menu/draft confirms; the leader leaving ends the game for everyone.

## Co-op missions

- Scale the mission board to all lance mechs; regenerate it when the company forms. Reward follows opposition difficulty.

- Only the leader may Quick Launch, requiring an accepted mission, no bill due and every player connected (plus normal launch checks). Pull everyone through the hangar into force selection. Each chooses 1–4 own-lance mechs and Ready locks them until Not Ready; show everyone's readiness. Only the leader controls terrain seed/Back to hangar (closes for all), and launches once the others are ready.

- Hold campaign commands until results close. Only the leader withdraws, chooses salvage and settles; everyone sees the same results/settlement. Others see Waiting for leader until the settlement arrives, then each player returns to the hangar independently; a player still on the results when the leader launches the next mission is pulled into its force selection.

- Autosave on the leader at launch and settlement to the session's resumed/last-saved co-op slot, retaining its name; new sessions create a company-named slot on first autosave.

- Disconnecting in force selection clears readiness; in battle it pauses. A returning player retakes their seat and rejoins the current selection/battle. See [combat sync](../combat/co-op.md#co-op-battles) and [disconnects](#co-op-disconnects).

## Co-op disconnects

Quitting, window close and connection loss all count; detect a dropped connection within ten seconds.

- Outside missions, tell everyone and block time/launch until reconnection; other actions stay available.

- Force selection/battle shows Waiting for <player> to reconnect…; a missing player pauses battle.

- Leader's Stop Waiting confirms and ends the session for all. Resume the mission-start autosave via Host Co-op to retry; tell others why the game ended.

- Rejoin reconnects to the same leader/name and retakes the seat when free, restoring the current campaign/selection/battle. Join Co-op/Take seat also works.

- Leader departure returns others to the main menu with The leader left the game; connection failure instead says The connection to the leader was lost. Neither offers Rejoin nor retains a local campaign copy.

Save compatibility: [migration reference](../migrations/saves.md#roster-and-loadouts); read only when working on older saves.
