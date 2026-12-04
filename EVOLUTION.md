# Evolution mode

Evolution is a game mode on top of Gallean. It moves power from experience-levelled squads to buildings and map
control, so that losing a squad is not losing the game.

## Rules (v1)

| Rule | What it does | Where |
| --- | --- | --- |
| Building evolution | Constructing a unit building evolves every unit of that line you own, in stacks and garrisons. Units keep the levels they earned above their tier, their experience and their HP ratio. Type-locked units are left alone. The same check runs at turn start for units that joined later. | `Evolution/EvolutionCalculator.cs`, `Evolution/WorldEngine.Rules.EvolutionUnitUpgrade.cs` |
| Hire list | Cities and the capital hire the highest tier your buildings unlock instead of the base unit. | `EvolutionCalculator.GetHireableUnits` |
| Levelling | A level-up that would wait for a building gives a stat (dynamic) upgrade instead. | `UnitUpgradeCalculator` hook |
| City income | Each owned city pays 20/40/60/80/100 gold per turn by level. Rioting cities pay nothing. | `Evolution/EvolutionIncomeCalculator.cs` |
| Orbs | Not used up. Still once per battle. | `Evolution/EvolutionItemCalculator.cs`, `Evolution/WorldEngine.Rules.EvolutionKeepItems.cs` |
| Talismans | Not used up. Usable on every turn of a battle. | same |
| AI building | Unit buildings first, the branch that upgrades most of its army first; saves gold for a unit building it cannot afford yet. | `Evolution/EvolutionAiBuildOrder.cs`, `Evolution/WorldAiPlanner.ConstructBuildingAction.Evolution.cs` |
| AI difficulty | Bonus gold (0/25/50/75% by difficulty) instead of free experience. | `EvolutionIncomeCalculator.AddAiBonusGold` |

All numbers live in `src/Gallean.Engine/Evolution/EvolutionRules.cs`.

## Switch

The mode is on by default in the game. Set the environment variable `GALLEAN_EVOLUTION=0` (or `off`, `false`) to play
with upstream rules. In code, the mode is on when `GlobalVariables.Evolution` is not null; every rule checks it, and
upstream tests run with it off.

## Keeping up with upstream

- The `evolution` branch is based on an upstream release tag. To update, merge the next tag into it.
- Mode logic lives in `src/Gallean.Engine/Evolution/` and `src/Gallean.Engine.Tests/Evolution/`. Upstream files only
  carry small hooks (about 25 lines in 13 files). Find them with `git diff <tag> -- src ':!*/Evolution/*'`.
- After each merge run `dotnet test`. Upstream tests cover vanilla behaviour, the `Evolution` tests cover the mode.
