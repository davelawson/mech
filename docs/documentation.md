# Documentation maintenance

Use [the task index](README.md) to select a topic. It is a routing table, not a reading list. Open only the files relevant to the task; use heading searches for glossary entries and large lookup tables. Ordinary main-checkout work does not need the worktree procedure, asset recipes, history or unrelated backlogs.

## Ownership

- `campaign/` and `combat/` own current game behavior. `models/` owns runtime model contracts. `CONTEXT.md` defines terms, without implementation details.
- `tuning/` owns combat constants, formulas and generation parameters. Campaign prices/timing remain in their campaign topic unless the index names a separate numerical owner. Rule/UI explanations link to these owners instead of maintaining competing values.
- `ui/` owns controls, layout, visual feedback and formatting. It may name a gameplay action, but must link to the rule owner for its effects. `audio/` owns sound routing and playback.
- `assets/` owns offline preparation, exact generation prompts and source/license evidence. Keep these out of ordinary gameplay context. `Data/README.md` and fixture attribution remain with their data.
- `testing/` owns runner/group policy and acceptance coverage. `workflows/` owns conditional contributor procedures. `backlog/` contains proposals, never confirmed behavior.
- `history/` and ADRs preserve rationale and superseded decisions. They do not override current rules. The old flat documents are compatibility indexes, not additional authorities.

The index's Rules column identifies the primary behavior owner. Numerical lookup pages are authoritative for their defaults; presentation pages reference behavior rather than redefining it. When a repeated summary is useful, keep it short and link its owner. Resolve contradictions against confirmed decisions and code; flag genuine ambiguity instead of inventing a new rule.

## Updating a topic

1. Update the existing section in place. Do not append another dated version of the same feature. Keep decisions/rationale in an ADR or history when useful.
2. Keep one rule or parameter set in one owning section. Move shared material to that owner and link it from consumers; avoid copying across campaign, combat and UI files.
3. Keep rules and presentation separate. Move detailed pixel values, colours, widget behavior and effects to UI/default pages; source hashes and reproduction commands belong in asset recipes.
4. Aim for 1,000–2,000 words per topic. Split at a feature boundary before raising the budget; combine closely related tiny fragments so one task does not need many files.
5. If ownership changes, update the task index and incoming links. Preserve established external anchors in compatibility indexes. Do not add substantive rules to those indexes.
6. Update only relevant backlog topics, proposing content changes for approval under `AI.md`. The backlog index replaces the former requirement to read every idea on every task.

## Check

Run from the repository root:

```sh
python3 docs/tools/check-context.py
```

The dependency-free checker validates local Markdown links/anchors, balanced code fences, dated addenda in active topic headings, and word budgets in `docs/tools/context-budgets.json`. CI runs the same command. Index/root limits keep mandatory context small; existing setup instructions, the glossary and test-group lookup have explicit bounded exceptions. Documentation changes do not require the game suite; changes to the checker also exercise failure cases with temporary Markdown fixtures.
