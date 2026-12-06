# Adding a game

A game is **a definition, texts, an icon, tests and a rules page**. The engine, the stats and every screen work from the definition, so normally no UI code is needed. Slingz is the smallest example (about 20 lines on top of `PenaltyGame`); Wizard is the largest (two-step entry, fixed rounds, house rule).

## Checklist

1. **Rules first.** Write `docs/games/<id>.md`: what one round produces per player, who wins, when the game ends, what the app checks, and your sources. Note where sources disagree.

2. **Definition.** Add `src/Scoresheets.Core/Games/<Name>/<Name>Game.cs`, a subclass of `GameDefinition`:

   | Member | What to give |
   |---|---|
   | `Id` | Short, stable, lowercase (`"take5"`). It's stored in saved data, routes and text keys: never change it. |
   | `Name`, `Accent`, `OnAccent` | Display name (not translated), the game's colour and the text colour on it. |
   | `Palette` | `new GamePalette(deep, paper, sand, line, darkPaper, darkSand, darkLine)`: the frame and result banner, the page, chips and buttons, borders, and the last three again for dark mode (dark, tinted with the game's hue). Pick a hue that matches the icon; the page colour must differ from every other game's (a test checks). |
   | `MinPlayers`, `MaxPlayers` | Player range for setup. |
   | `Direction`, `Tie` | `HigherWins` / `LowerWins`; `SharedWin` or `PlayAnotherRound`. |
   | `End` | `new TargetReached([options], default, min, max)`: the limit buttons, the default, and the range for an own limit or `new FixedRounds(players => …)`. |
   | `Fields` | What is typed per player per round. One score: `[Score(max, new QuickValue(0, "Round.Quick"))]`. Several: `[new("bid", 0, 20), new("tricks", 0, 20)]`. |
   | `Score(inputs, game, round)` | Round score from the inputs (default: the first input). |
   | `FieldMax`, `Validate`, `IsPlausibleRound` | Per-round limits, cross-player checks (return `new RoundError("Round.Key", args)`), and what a simulated round may look like for the win chance. |
   | `TwoStepEntry`, `ValidatePending` | First field before the round, the rest after (Wizard). Needs the texts `Round.BidsTitle`, `TricksTitle`, `BidsStatus`, `Over`, `Under`, `Even`, `SaveBids`, `EditBids`, `BidOf`. |
   | `HouseRules` | Optional switches for setup; check them with `game.Settings.Has(key)`. |
   | `StatColumns`, `SessionRate` | Extra columns in the result's stats table and the rate in the session stats. |
   | `Insights`, `Awards`, `ComebackThreshold` | The game's own observations and awards. Shared ones (new leader, lead changes, Steady, Comeback, Slow starter) come for free; add `GameStats.ChanceInsight(g, t)` where you want the chance to win. |

   A lowest-wins game with one penalty number per round can derive from `PenaltyGame` and only set the numbers (see `SlingzGame`).

3. **Register** it in `GameCatalog.All` (the order is the game picker's order).

4. **Texts.** Add `<Name>Texts.cs` next to the definition with an `En` and an `Nl` table, every key prefixed with `<id>.`, and merge both tables in `Localization/Texts.cs`. A game key overrides the shared key of the same name, so only add what differs: at least `Game.Tagline`, usually `Unit`, `Round.Hint`, `Round.Missing`, `Round.Quick`, `Result.PointsRounds`, `Setup.TargetExplain` (or `Setup.RoundsExplain`), `Stats.*` headers, `HouseRule.<key>`, and the texts your insights and awards use. The localization tests fail if EN and NL differ or a key the definition needs is missing.

5. **Icon.** Add `src/Scoresheets.UI/wwwroot/icons/<id>.svg`: 512×512, rounded square background, **paths and shapes only, no `<text>`** (the MAUI icon generator and some renderers don't draw text). Make it original: no publisher artwork or logo.

6. **Tests.** Add `tests/Scoresheets.Core.Tests/<Name>Tests.cs`: the score formula, validation, when the game ends and who wins, and the game's insights and awards. Use `TestHelpers.Play(def, players, rounds)`.

7. **End to end.** Add the game to `tests/e2e/e2e.js` (start, a round with the quick button, a rejected round, play to the end, check the winner).

8. **README.** Add the game to the list and its rules page to the docs.

## Run

```bash
dotnet test tests/Scoresheets.Core.Tests
dotnet run --project src/Scoresheets.Web
```
