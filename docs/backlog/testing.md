# Testing

Unimplemented ideas and known issues.


- The missions check `a patrol whose opposition is not grouped by leg is rejected` sometimes passes by chance, since it builds the patrol from a randomly generated offer; seed it

- The combat-ui check `claiming settles the mission and the whole mech joins the reserves` failed once in several runs; find out why and make it robust

- The `combat-ui` check "model-only contact accepts an actual mouse priority target" fails intermittently.

- The multiplayer checks wait a fixed number of frames for the network, so a wait can run out under load (`the battle runs once both toggles are off` failed once in a full run); wait by time instead.

- `scripts/mech capture` crashes in the NVIDIA driver (615.71) at start-up, before any game code runs.

- The combat-ui check `rendered mechs stand at the simulation hill elevation` is unreliable in slow rendered runs.

- `TestSalvageUi` (combat-ui) fails when the random campaign offers no raid or defense whose lightest enemy can be claimed whole (`Sequence contains no matching element`). Seed the campaign or choose the offer robustly.

- The unit check `generated-terrain engagement completes without entering impassable terrain` (`TerrainEngagements`) fails on main as of December 3, 2026, and still did on December 4 and December 6. It fails the same way every run: mech-1 and enemy-1 are still attacking after 1,200 s without a result.
