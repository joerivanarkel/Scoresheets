# Scoresheets

Score keeping for card games, as an **Android app** and a **website** from one .NET 10 codebase (shared Blazor UI: MAUI Blazor Hybrid for Android, Blazor WebAssembly for the web). Each game is a small rules definition on a shared framework, so a new game needs no new screens.

**Website:** https://joerivanarkel.github.io/Scoresheets/ · **Android:** [latest APK](https://github.com/joerivanarkel/Scoresheets/releases/latest)

| | Game | Round | Wins |
|---|---|---|---|
| <img src="src/Scoresheets.UI/wwwroot/icons/flip7.svg" width="40"> | **Flip 7** | one score per player, **Bust** = 0 | highest, at 200 (150/200/250) |
| <img src="src/Scoresheets.UI/wwwroot/icons/take5.svg" width="40"> | **Take 5** (6 nimmt!) | bull's heads per player, **0 · clean** | lowest, when someone reaches 66 (50/66/100) |
| <img src="src/Scoresheets.UI/wwwroot/icons/slingz.svg" width="40"> | **Slingz** (Quickstop) | bolts left in hand, **0 · out** | fewest, when someone reaches 40 (30/40/50) |
| <img src="src/Scoresheets.UI/wwwroot/icons/wizard.svg" width="40"> | **Wizard** | bids before, tricks after the round | highest after 60 ÷ players rounds |

- Pick a game, add the players and start a session (a games night)
- After each round, type everyone's score; the app checks what the game allows (Take 5: at most 171 heads a round; Wizard: the tricks add up to the round number, optional "bids may not add up" house rule)
- Standings after every round, ranked the game's way, with insights: new leader, best/worst round, chance to win, rounds until the end, streaks
- The result screen shows the winner, a **chart of everyone's total per round**, awards and stats
- Keep playing: the session counts **games won per player**; one running session per game
- **English and Dutch** (switch on the home screen; the device/browser language is the default)
- Saved after every round; the website works offline and can be installed to the home screen

> Unofficial scoresheets, not affiliated with the publishers of these games. The app uses none of the games' artwork, logos or look.

## Docs
- Rules per game: [Flip 7](docs/games/flip7.md) · [Take 5](docs/games/take5.md) · [Slingz](docs/games/slingz.md) · [Wizard](docs/games/wizard.md)
- [Adding a game](docs/ADDING-A-GAME.md)
- [Technology choice & architecture](docs/ARCHITECTURE.md)

## Run & build locally
Run the website (http://localhost:5000 or the port shown):
```bash
dotnet run --project src/Scoresheets.Web
```

Run the tests:
```bash
dotnet test tests/Scoresheets.Core.Tests
```

Run the end-to-end check (Playwright, against the published site):
```bash
dotnet publish src/Scoresheets.Web -c Release -o out
```
```bash
(cd out/wwwroot && python3 -m http.server 8765) &
```
```bash
node tests/e2e/e2e.js shots
```

Build the Android APK:
```bash
dotnet workload install maui-android
```
```bash
dotnet publish src/Scoresheets.App/Scoresheets.App.csproj -f net10.0-android -c Release -p:AndroidPackageFormats=apk -o out
```

## CI / CD
- `.github/workflows/build-apk.yml` runs the tests and builds the APK on every push/PR (find it under the run's **Artifacts**). A `v1.2.3` tag also publishes a GitHub Release with the APK. Add the `ANDROID_KEYSTORE_*` secrets to sign with your own key, so that new versions install over old ones.
- `.github/workflows/deploy-web.yml` builds the website on every push/PR and deploys `main` to **GitHub Pages** at `https://<user>.github.io/<repository>/`. One-time setup: *Settings → Pages → Source: GitHub Actions*.

## History
Flip 7 and Take 5 started as separate apps ([Flip7Scoresheet](https://github.com/joerivanarkel/Flip7Scoresheet), [Take5Scoresheet](https://github.com/joerivanarkel/Take5Scoresheet)); both now live here as games on the shared framework.
