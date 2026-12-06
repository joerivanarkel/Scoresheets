# Scoresheets: technology choice & architecture

## 1. Technology choice

**One shared Blazor UI, two hosts:** the same Razor components run in the Android app (.NET MAUI Blazor Hybrid) and on the website (Blazor WebAssembly). Screens, styling and texts are written once.

| Option | Verdict |
|---|---|
| **.NET MAUI Blazor Hybrid + Blazor WebAssembly (.NET 10 LTS)** | **Chosen.** One Razor UI for both targets. MAUI packages it as an APK with the .NET code running natively, and the web host runs it in the browser as an installable, offline-capable PWA. Microsoft ships this exact setup as the "MAUI Blazor Hybrid and Web App" template. Long Term Support until Nov 2028. |
| .NET MAUI with XAML + a separate Blazor site | Gives a slightly more native look, but every screen would be built twice (XAML and Razor). Not worth it for a scoresheet. |
| Avalonia / Uno Platform | Both do mobile + WebAssembly from one codebase, but with a smaller ecosystem and heavier setup for a small app. |

### Libraries

| Concern | Choice | Why |
|---|---|---|
| UI | Razor components (`Microsoft.AspNetCore.Components.Web`) + one CSS file | No component library needed. |
| Chart | **Plain SVG** rendered by a Razor component (`ScoreChart`) | One line chart needs no dependency, and it looks identical in the app and the browser. |
| i18n | Own `Localizer` + string tables in `Scoresheets.Core` (EN, NL) | Switching language re-renders instantly, with no satellite assemblies or page reload. A unit test keeps both languages complete. |
| Persistence | `System.Text.Json` (source-generated) on a tiny `IKeyValueStore` | Files on Android, `localStorage` in the browser. The data is tiny, so no database. |
| Tests | xUnit on `Scoresheets.Core` (plain `net10.0`) | Game, session and translation rules are tested without an emulator or browser. |

## 2. Scope: one app, many games

Players work out their own round score at the table; the app only needs **a few numbers per player per round** (usually one, two for Wizard). It keeps the running totals, shows the standings after every round, ends the game the way that game ends, and counts **games won per session** (a games night with the same players and the same game).

Every game is a **definition** (`GameDefinition`): who wins, when the game ends, what is typed per round, how that becomes a score, what is checked, and the game's own insights, awards and stats. The engine, the stats and all screens are generic and read the definition. Adding a game is described in [ADDING-A-GAME.md](ADDING-A-GAME.md); the games' rules are in [docs/games](games/).

| Game | Typed per player per round | Wins | Ends |
|---|---|---|---|
| [Flip 7](games/flip7.md) | score 0–171 (**Bust** = 0) | highest | after the round in which someone has ≥ 200 (150/200/250); a tie at the top plays another round |
| [Take 5](games/take5.md) | bull's heads 0–171, round total ≤ 171 (**clean** = 0) | lowest | after the round in which someone has ≥ 66 (50/66/100) |
| [Slingz](games/slingz.md) | bolts 0–50 (**out** = 0) | lowest | after the round in which someone has ≥ 40 (30/40/50) |
| [Wizard](games/wizard.md) | bid before, tricks after the round | highest | after 60 ÷ players rounds |

## 3. Solution layout

```
scoresheets/
├─ Scoresheets.slnx
├─ src/
│  ├─ Scoresheets.Core/        net10.0: pure rules, no UI
│  │  ├─ Games/                GameDefinition, GameCatalog, PenaltyGame (lowest-wins base)
│  │  │  ├─ Flip7/ Take5/ Slingz/ Wizard/   one folder per game: definition + EN/NL texts
│  │  ├─ Models/               Session, Game, Round, Player, GameSettings, ScoresheetsJsonContext
│  │  ├─ Services/             GameEngine (totals, standings, end of game), SessionEngine (next game, wins),
│  │  │                        GameStats + SessionStats (insights, awards, win chance, stats)
│  │  └─ Localization/         Language, CommonTexts, Texts (merges all tables), Localizer, GameTexts
│  ├─ Scoresheets.UI/          Razor class library: THE user interface
│  │  ├─ Pages/                Home (game picker), Setup, RoundEntry, Standings, Result, SessionPage
│  │  ├─ Components/           AppBar, Themed, GameIcon, LanguageSwitch, WinList, ScoreChart (SVG), RoundsTable, ConfirmDialog
│  │  ├─ Services/             IKeyValueStore, SessionStore, LanguageSettings, AddScoresheetsUi()
│  │  └─ wwwroot/              app.css, icons/<game>.svg
│  ├─ Scoresheets.App/         net10.0-android: MAUI host, BlazorWebView + FileKeyValueStore
│  └─ Scoresheets.Web/         net10.0 Blazor WebAssembly host: LocalStorageKeyValueStore, PWA manifest + service worker
├─ tests/
│  ├─ Scoresheets.Core.Tests/  xUnit: one class per game, sessions, localization
│  └─ e2e/e2e.js               Playwright: every game played through at three screen sizes
└─ .github/workflows/          build-apk.yml (APK), deploy-web.yml (GitHub Pages)
```

## 4. Layers

```
 ┌── Scoresheets.App (Android) ──┐         ┌── Scoresheets.Web (browser) ──┐
 │ BlazorWebView           │         │ WebAssembly + PWA        │
 │ FileKeyValueStore       │         │ LocalStorageKeyValueStore│
 └───────────┬─────────────┘         └────────────┬─────────────┘
             └──────────────┬────────────────────┘
                            ▼
 ┌──────────────────── Scoresheets.UI (Razor) ────────────────────────┐
 │ Pages + Components  ──▶  SessionStore, LanguageSettings       │
 │                          (on IKeyValueStore, from the host)   │
 └────────────────────────────┬──────────────────────────────────┘
                              ▼
 ┌──────────────────── Scoresheets.Core ──────────────────────────────┐
 │ GameCatalog → GameDefinition (one per game)                   │
 │ SessionEngine · GameEngine · GameStats · Localizer · Models   │
 └───────────────────────────────────────────────────────────────┘
```

* A host only adds one thing: where data is stored (`IKeyValueStore`). Everything else is shared.
* Pages inherit `LocalizedComponent`, which re-renders them when the language changes.
* The engines are static and stateless, working on the model objects, so they're easy to test. They find a game's rules with `GameEngine.Definition(game)` (by `Game.GameId`).
* Pages wrap their content in `<Themed Game="def">`, which sets the game's colours (`GamePalette` plus the accent) as CSS variables, and through `scoresheetsTheme` in `index.html` also on the whole page: the desktop frame, the page background and the browser bar. Each game has its own frame and page colour; the home screen uses the app's neutral colours. **Dark mode:** `data-theme` on `<html>` switches every colour variable to its dark value (each game has dark page colours too). The ◐ / ☀ / ☾ switch on home sets Auto (follow the device), Light or Dark; `ThemeSettings` saves it, and on the website an inline script applies it before Blazor starts, so there is no light flash. The rest of the styling is shared.

## 5. Internationalisation (EN / NL)

* Shared texts live in `Localization/CommonTexts.cs`; each game has its own `<Name>Texts.cs` with keys prefixed by the game id. `Texts` merges them (a duplicate key fails at start-up). Every table exists in EN and NL with the same keys, e.g. `["Standings.Title"] = "Standings"` / `"Tussenstand"`. Placeholders use `string.Format`: `L["Round.Title", 6]` → "Ronde 6".
* **Per-game words:** `L.For("take5")` returns a `GameTexts` that looks up `take5.Unit` first and falls back to `Unit`. That's how one screen says "points", "bull's heads" or "bolts", and "Bust", "clean" or "out".
* Plurals use `.One`/`.Other` keys: `L.Plural("Wins", 2)` → "2 overwinningen".
* Dates follow the language (`nl-NL` / `en-GB`): "vr 6 dec" / "Fri 6 Dec". The website loads full culture data for this (`BlazorWebAssemblyLoadAllGlobalizationData`).
* **Choosing the language:** an EN | NL switch on the home screen. The choice is saved. The first time, the device or browser language decides (Dutch for `nl-*`, otherwise English).
* **Safety net:** a unit test fails if a key is missing in one language or the placeholders differ. A missing key shows the key itself instead of a blank.
* **Adding a language:** add a value to `Language`, a table to `CommonTexts` and to every game's texts, a case in `Texts.For`, and a button in `LanguageSwitch`.

## 6. Domain model

```csharp
record GameSettings { int TargetScore; List<string> Options; }     // limit (target games) and house rules switched on

class Player  { Guid Id; string Name; string ColorHex; }
class Session { Guid Id; string GameId; DateTime StartedAt; DateTime? EndedAt; List<Player> Players; GameSettings Settings; List<Game> Games; }
class Game    { Guid Id; string GameId; int Number; DateTime? FinishedAt; GameSettings Settings; List<Player> Players;
                List<Round> Rounds; Dictionary<Guid, int>? Pending; }      // Pending: Wizard bids before the round is played
class Round   { int Number; Dictionary<Guid, int[]> Inputs; Dictionary<Guid, int> Scores; }  // what was typed, and the score from it
```

Everything else is **derived** rather than stored, so editing a round automatically corrects totals, the winner and the session's win count:

| Derived | Rule |
|---|---|
| Round score | `def.Score(inputs)`: the typed number, or Wizard's bid/tricks formula |
| Total | sum of a player's round scores |
| Standings | players by total, best first (`def.Direction`); ties share a position |
| Game finished | target games: after a round in which the highest total ≥ the limit; fixed-round games: after the last round. With `TieRule.PlayAnotherRound` a shared best total keeps the game going |
| Winner | everyone with the best total |
| Session wins | +1 per finished game for each winner |
| Chance to win | 2,000 simulated endings; each round score is drawn from the player's own scores, mixed with everyone's while there are few rounds, and must pass `def.IsPlausibleRound` (Take 5: at most 171 heads). Follows the direction, end condition and tie rule. Seeded by the game state, so it doesn't change on re-render |

Before a round is saved, `GameEngine.Check` makes sure every player has every value, each value is within the field's range for that round (`def.FieldMax`), and the game's own checks pass (`def.Validate`: Take 5's 171 heads, Wizard's tricks adding up to the round number).

## 7. Screens & flow

```
Home ──pick a game──▶ Setup ──Start──▶ Enter round ──Save──▶ Standings ──Next round──┐
  │                                         ▲                    │                  │
  │                                         └────────────────────┼──────────────────┘
  │                                                    the game's end is reached
  │                                                              ▼
  └──Continue / tap session──▶ Session ◀──────────────────── Result (graph)
                               (wins, games) ──Next game──▶ Enter round (game n+1)
```

| Screen | Purpose |
|---|---|
| **Home** | The running session of each game (wins so far, **Continue game / Next game**), the **game picker** (icon, tagline, player range), and earlier sessions. Picking a game that has a running session asks to end it first: one running session per game. |
| **Setup** | Add players within the game's range (recent names one tap away), then the limit (target games: the fixed choices or **Own…** within the game's range), the number of rounds (Wizard) and any house rules. |
| **Enter round** | One field per player per typed value, plus the game's quick button (**Bust**, **0 · clean**, **0 · out**). The keyboard opens on the first empty field and *Next* jumps on. Two-step games (Wizard) first take the bids, showing over/underbid, save them, then take the tricks and show each round score as you type. |
| **Standings** | Totals ranked best first (👑), this round's score coloured good/bad for the game's direction, and a bar per player: amber-to-red toward the limit (lowest wins), a progress bar toward the target (highest wins), or one round-progress bar (fixed rounds). Shows "Ben is 9 away from 66", "Anna needs 40 more to reach 200" or "Round 7 of 15 played", *Edit round n*, *All rounds* (heatmap: green good, red bad) and the **insights** from `GameStats.Insights`. |
| **Result** | Winner with margin and the round from which they led for good, a **line chart of each player's total per round** (dashed limit line; below 0 when totals are negative), the final ranking, **awards**, **stats per player** (average, the game's columns, spread), the round heatmap and the session's win tally. **Next game** starts game n+1 with the same players. |
| **Session** | Games won per player, a chart of wins per game, session stats (wins, average place, points, longest win streak, the game's rate such as bust % or exact bids %), the list of games (with each game's limit when they differ), **Settings**, **End session**. |
| **Settings** | The limit and house rules of the session, changeable between games (also linked from the result of the last game). `SessionEngine.ChangeSettings` stores them for the following games and also applies them to the current game if it has no rounds yet; a game that has started keeps its own copy, so its result never changes. |

Routes (relative to the base URL, so they also work under `/<repository>/` on GitHub Pages):

| Screen | Route |
|---|---|
| Home | `/` |
| Setup | `/setup/{gameId}` |
| Enter round | `/session/{id}/round` · edit: `/session/{id}/round/{n}` |
| Standings | `/session/{id}/standings` |
| Result | `/session/{id}/result` · older game: `/session/{id}/result/{game}` |
| Session | `/session/{id}` |
| Settings | `/session/{id}/settings` |

The score loop navigates with `replace: true` (enter round ⇄ standings), so it never grows the history: Android's back button and the browser's back button both go straight home.

## 8. Persistence

* `SessionStore` stores each session (with all its games and rounds) as JSON under key `session:<id>`, saved after **every** round. The language choice is stored under `setting:language`.
* **Android:** `FileKeyValueStore` uses one file per key in the app's private folder, written atomically (temp file + move).
* **Website:** `LocalStorageKeyValueStore` uses the browser's `localStorage`. Data stays on that device and browser, with no server and no account. The app and the website therefore have **separate** data.

## 9. Build & deploy

**Android APK** (`.github/workflows/build-apk.yml`, every push/PR, plus a Release for `v*` tags):

1. Runs the Core tests.
2. Installs JDK 17, the .NET 10 SDK and the `maui-android` workload.
3. Runs `dotnet publish -f net10.0-android -c Release -p:AndroidPackageFormats=apk`.

The optional `ANDROID_KEYSTORE_*` secrets sign the APK with your key; otherwise it uses the debug key.

**Website** (`.github/workflows/deploy-web.yml`):

1. On every push/PR: tests, then `dotnet publish src/Scoresheets.Web -c Release`.
2. Sets `<base href="/<repository>/">`, copies `index.html` to `404.html` (so deep links work) and adds `.nojekyll`.
3. On `main` only: deploys to **GitHub Pages** at `https://<user>.github.io/<repository>/`.

One-time setup: **Settings → Pages → Source: GitHub Actions**. The site is a PWA: "Add to home screen" installs it, and it works offline after the first visit.

## 10. Possible later additions

More games (see [ADDING-A-GAME.md](ADDING-A-GAME.md)), sync between devices (e.g. a small backend or sharing a session via a link), sharing the result as an image, all-time statistics, more languages.
