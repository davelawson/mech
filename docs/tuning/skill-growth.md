# Skill growth

Numerical defaults.

## Skill gain lottery

After a mission each surviving MechWarrior gets one [skill gain check](../campaign/personnel.md#skill-growth) on a skill drawn by lottery. A skill's score is the sum of its uses, each times its weight; the weight is 1 ÷ the use's average per pilot in a mission battle (½ ÷ the average where a skill has two kinds of use), so each skill averages a score of about 1 (`SkillGrowth`):

| Skill | Use | Average per pilot | Weight |
| --- | --- | --- | --- |
| Gunnery | Hit landed (an LRM salvo once) | 17 | 1/17 |
| Piloting | Piloting check made | 0.28 | 0.5/0.28 |
| Piloting | 100 m moved while the side identifies an enemy | 24.5 | 0.5/24.5 |
| Sensors | Enemy first identified for the side | 1.0 | 0.5/1.0 |
| Sensors | 10 s as the only friendly identifying an enemy a friendly aims at | 4.0 | 0.5/4.0 |
| Grit | Nerve check of 12 or more | 61 | 1/61 |

The averages were measured on November 24, 2026 over 30 simulated lance battles (three mixed lances of four against randomized opposition on varied biomes, each friendly attacking the nearest enemy it can see; about 12 minutes of battle time on average). In the same battles a pilot averaged 0.18 kills, 0.18 Piloting checks passed, 0.9 defeated enemies they had first identified, and 3.2 extra Grit checks; most of those come from Panicked pilots holding on, check after check, so a pilot who panics usually banks a Grit success. Re-measure with `dotnet test --project Tests.Unit --filter "FullyQualifiedName~SkillUseRates" --explicit only --output Detailed` (`Tests/SkillUseMeasure.cs`, about ten minutes), and **revisit the weights whenever a new kind of skill check is added**.
