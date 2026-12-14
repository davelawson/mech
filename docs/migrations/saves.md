# Save compatibility and migrations

Read this for save loading, compatibility or migration work. Ordinary campaign tasks use the [task index](../README.md). These notes preserve upgrade behavior and compatibility limits; they are not historical gameplay defaults.

Sources: [campaign restore/version checks](../../Scripts/Campaign.cs), [save IO](../../Scripts/CampaignStore.cs), [legacy slot import](../../Scripts/SaveLibrary.cs), [roster upgrades](../../Scripts/Roster.cs), [offer upgrades and skill fallback](../../Scripts/Missions.cs). Changes to shared save formats require the [full suite](../testing/groups.md#full-suite).

`Campaign.SaveVersion` is 8. Version checks alone do not guarantee compatibility: roster identity/voice fields and feature-specific validation must also pass.

## Mission offers

- Pre-v8 saves receive a new board and lose accepted missions; pre-kind raid flags migrate to Raid/Defense with opposition intact.
- Offers saved before expiry dates (December 8, 2026) expire 14 days (`MissionTuning.LegacyExpirySlackDays`) after the company, from where it is on loading, could reach them; an accepted mission's expiry is its saved deadline.

## Enemy pilot skills

Offers without individual `Skills` records keep their ranks and use `EnemyMech.PilotSkills`: the same rating in every skill by rank (`MissionTuning.EnemySkill`; former names Green, Regular, Veteran and Elite still load as Corporal to Captain):

| Rank | Skill |
| --- | --- |
| Private | 7 (Untrained) |
| Private First Class | 6 (Green) |
| Corporal | 5 (Regular) |
| Sergeant | 4 (Veteran) |
| Lieutenant | 3 (Elite) |
| Captain | 2 (Legendary) |

## Save slots and campaign state

- Migrate legacy `campaign.json` at launch to its matching folder, named after its company.

- Older saves start salaries at their next bill.

- Older saves without travel state start in orbit at Galatea.

- Saves before version 7 initialize every tracked faction at neutral; later saves restore the saved reputation.

- Version 5 saves use the game’s tenths-of-stock-point scale; loading an older roster multiplies its armor and structure by 10.

## Roster and loadouts

- Previously owned mechs have no outstanding Wreck Reclamation fee. New saves track the fee until the first full repair starts.

- Older saves count as Established; the starting scenario itself is not saved.

- Pre-lance saves put their first four mechs in one lance.

- Pre-storage saves initialize once from their mechs; later acquisitions add none.

- Legacy grouped sinks/jets give each separated item the group's condition.

- A damaged item in a save from before hits were counted has one hit.

- Existing finance-only saves require the [initial draft](../ui/draft-lobby.md#initial-draft) while retaining their date, cash, obligations and scheduled events; loading or drafting does not overwrite the save.

## Markets

- Saves from before markets stock each market when it is first viewed.

- Saves from before sales number on from the highest id in use.

## Personnel

- Saves from before officers start with vacant posts. Each local officer list fills on its next refresh, even if the pilot list already rolled that day. A pending bill without saved staff counts uses the current roster counts and keeps its saved amount.

- Rename Salvage Appraisal to Battlefield Appraisal for both hired Maintenance specialists and local candidates, preserving grade and pay.
- For Weapons specialists in the company and on local hiring lists, rename Electronic Warfare to EMP Blast, Machine Gun Specialist to Explosive Rounds, Ammo Discipline to Ammo Conservation, and Snap Shooting to Snap Shot. Preserve their order, grade and pay.
- For Systems specialists in the company and on local hiring lists, rename Cold Start to Hot Start and preserve every other active skill. Replace retired proposals in order with unused skills from the current pool. This keeps the same grade and salary. Unknown skills and duplicates still invalidate the save.

- Saves with catalog-only pilot identities, or without required gender/voice fields, no longer load.

- Older MechWarriors start with zero banked skill-gain successes.

- Legacy histories start empty, with the message `No service record before <first-load date>` (e.g. 25 NOV 3025); never backfill.
