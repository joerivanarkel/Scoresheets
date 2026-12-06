# Take 5 Scoresheet: technology choice & architecture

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

## 2. Scope: kept simple on purpose

Players count the bull's heads in the cards they took (the rules are in [RULES.md](RULES.md)). The app only needs **one number per player per round**. It tracks the running totals, shows the standings after each round, ends the game after the round in which someone reaches the limit (lowest total wins), and counts **games won per session** (a games night with the same players).

## 3. Solution layout

```
take5-scoresheet/
├─ Scoresheets.slnx
├─ src/
│  ├─ Scoresheets.Core/              net10.0: pure rules, no UI
│  │  ├─ Models/               Session, Game, Round, Player, GameSettings, Deck, ScoresheetsJsonContext
│  │  ├─ Services/             GameEngine (totals, standings, end of game), SessionEngine (next game, wins),
│  │  │                        GameStats + SessionStats (insights, awards, win chance, stats)
│  │  └─ Localization/         Language, Texts (EN + NL tables), Localizer
│  ├─ Scoresheets.UI/                Razor class library: THE user interface
│  │  ├─ Pages/                Home, Setup, RoundEntry, Standings, Result, SessionPage
│  │  ├─ Components/           AppBar, LanguageSwitch, WinList, ScoreChart (SVG), ConfirmDialog
│  │  ├─ Services/             IKeyValueStore, SessionStore, LanguageSettings, AddScoresheetsUi()
│  │  └─ wwwroot/app.css       styling
│  ├─ Scoresheets.App/               net10.0-android: MAUI host, BlazorWebView + FileKeyValueStore
│  └─ Scoresheets.Web/               net10.0 Blazor WebAssembly host: LocalStorageKeyValueStore, PWA manifest + service worker
├─ tests/Scoresheets.Core.Tests/     xUnit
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
 │ SessionEngine · GameEngine · Localizer/Texts · Models         │
 └───────────────────────────────────────────────────────────────┘
```

* A host only adds one thing: where data is stored (`IKeyValueStore`). Everything else is shared.
* Pages inherit `LocalizedComponent`, which re-renders them when the language changes.
* The engines are static and stateless, working on the model objects, so they're easy to test.

## 5. Internationalisation (EN / NL)

* All texts live in `Scoresheets.Core/Localization/Texts.cs` as two tables with the same keys, e.g. `["Standings.Title"] = "Standings"` / `"Tussenstand"`. Placeholders use `string.Format`: `L["Round.Title", 6]` → "Ronde 6".
* Plurals use `.One`/`.Other` keys: `L.Plural("Wins", 2)` → "2 overwinningen".
* Dates follow the language (`nl-NL` / `en-GB`): "vr 6 dec" / "Fri 6 Dec". The website loads full culture data for this (`BlazorWebAssemblyLoadAllGlobalizationData`).
* **Choosing the language:** an EN | NL switch on the home screen. The choice is saved. The first time, the device or browser language decides (Dutch for `nl-*`, otherwise English).
* **Safety net:** a unit test fails if a key is missing in one language or the placeholders differ. A missing key shows the key itself instead of a blank.
* **Adding a language:** add a value to `Language`, a table in `Texts`, a case in `Texts.For`, and a button in `LanguageSwitch`.

## 6. Domain model

```csharp
record GameSettings { int TargetScore = 66; const int MaxRoundScore = 171; const int MaxRoundTotal = 171; }
static class Deck   { int BullHeads(int card); const int TotalBullHeads = 171; }

class Player  { Guid Id; string Name; string ColorHex; }
class Session { Guid Id; DateTime StartedAt; DateTime? EndedAt; List<Player> Players; GameSettings Settings; List<Game> Games; }
class Game    { Guid Id; int Number; DateTime? FinishedAt; GameSettings Settings; List<Player> Players; List<Round> Rounds; }
class Round   { int Number; Dictionary<Guid, int> Scores; }   // bull's heads per player id; 0 is a clean round
```

Everything else is **derived** rather than stored, so editing a round automatically corrects totals, the winner and the session's win count:

| Derived | Rule |
|---|---|
| Total | sum of a player's round scores |
| Standings | players by total, **lowest** first; ties share a position |
| Game finished | after a round, the highest total ≥ the limit (66 by default) |
| Winner | everyone with the **lowest** total; a tie is a shared win |
| Session wins | +1 per finished game for each winner |
| Chart series | running total per player, index 0 = 0 |
| Clean rounds | a round score of 0 (what the **0 · clean** button enters) |
| Chance to win | 2,000 simulated endings; each round score is drawn from the player's own scores, mixed with everyone's while there are few rounds; a simulated round never takes more than 171 heads. The lowest total wins, shared wins are split. Seeded by the game state, so it doesn't change on re-render |

A round score must be 0–171, the round's scores together can't be more than 171 (the deck has 171 bull's heads), and every player needs one, so a forgotten player can't be saved as a silent 0.

## 7. Screens & flow

```
Home ──New session──▶ Setup ──Start──▶ Enter scores ──Save──▶ Standings ──Next round──┐
  │                                         ▲                    │                  │
  │                                         └────────────────────┼──────────────────┘
  │                                                  someone ≥ 66 after a round
  │                                                              ▼
  └──Continue / tap session──▶ Session ◀──────────────────── Result (graph)
                               (wins, games) ──Next game──▶ Enter scores (game n+1)
```

| Screen | Purpose |
|---|---|
| **Home** | The running session with wins so far and **Continue game / Next game**. Earlier sessions are listed below. **+ New session** (ends the current one). |
| **Setup** | Add 2–10 players (recent names one tap away), pick the limit (50/66/100). Creates the session and game 1. |
| **Enter scores** | One numeric field per player (bull's heads) plus a **0 · clean** button. The keyboard opens on the first empty field and *Next* jumps to the next player. Save checks every player has a valid score and the round totals at most 171. |
| **Standings** | After each round: totals ranked lowest first (👑 for the lowest), this round's heads (+7) and a **danger bar** that fills toward the limit, amber to red. Shows who is closest to the limit ("Ben is 9 away from 66"), has *Edit round n* and *All rounds* (a heatmap: more heads = stronger red, clean = green), then **Next round**. **Insights:** new leader / lead changes, most heads this round, clean players, chance to win, rounds until the end, on a roll / cold streak, clean streaks. |
| **Result** | Winner (lowest total) with margin of victory and the round from which they led for good, a **line chart of each player's total per round** (dashed limit line), the final ranking, **awards** (Bull magnet, Clean sheet, Steady, Comeback, Slow starter), **stats per player** (average, worst round, clean rounds, spread), the round heatmap and the session's win tally. **Next game** starts game n+1 with the same players. |
| **Session** | Games won per player, a chart of wins per game, session stats (wins, average place, total heads, longest win streak, clean %), the list of games (tap one to see its result and graph again), **End session**. |

Routes (relative to the base URL, so they also work under `/<repository>/` on GitHub Pages):

| Screen | Route |
|---|---|
| Home | `/` |
| Setup | `/setup` |
| Enter scores | `/session/{id}/round` · edit: `/session/{id}/round/{n}` |
| Standings | `/session/{id}/standings` |
| Result | `/session/{id}/result` · older game: `/session/{id}/result/{game}` |
| Session | `/session/{id}` |

The score loop navigates with `replace: true` (enter scores ⇄ standings), so it never grows the history: Android's back button and the browser's back button both go straight home.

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

Sync between devices (e.g. a small backend or sharing a session via a link), sharing the result as an image, all-time statistics, more languages.
