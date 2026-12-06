# Take 5 Scoresheet

A simple score keeper for the card game **Take 5** (also sold as *6 nimmt!*), as an **Android app** and a **website** from one .NET 10 codebase (shared Blazor UI: MAUI Blazor Hybrid for Android, Blazor WebAssembly for the web). It is built the same way as [Flip 7 Scoresheet](https://github.com/joerivanarkel/Flip7Scoresheet).

**Website:** https://joerivanarkel.github.io/Take5Scoresheet/ · **Android:** [latest APK](https://github.com/joerivanarkel/Take5Scoresheet/releases/latest)

- Set up a session (games night) with 2–10 players and pick the limit: 50, **66** or 100
- After each round, type everyone's **bull's heads** (or tap **0 · clean**)
- See the standings after every round: lowest total first, a danger bar toward the limit, and insights (worst round, clean rounds, chance to win, rounds until the end, streaks)
- When someone reaches the limit, the lowest total wins. The result screen shows the winner, a **chart of everyone's total per round**, awards and stats
- Keep playing: the session counts **games won per player**
- **English and Dutch** (switch on the home screen; the device/browser language is the default)
- Saved after every round; the website works offline and can be installed to the home screen

> Unofficial scoresheet. Not affiliated with AMIGO or the publishers of Take 5 / 6 nimmt!. The app uses none of the game's artwork, logo or look.

## Docs
- [Rules & scoresheet](docs/RULES.md)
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

Build the Android APK:
```bash
dotnet workload install maui-android
dotnet publish src/Scoresheets.App/Scoresheets.App.csproj -f net10.0-android -c Release -p:AndroidPackageFormats=apk -o out
```

## CI / CD
- `.github/workflows/build-apk.yml` runs the tests and builds the APK on every push/PR (find it under the run's **Artifacts**). A `v1.2.3` tag also publishes a GitHub Release with the APK. Add the `ANDROID_KEYSTORE_*` secrets to sign with your own key, so that new versions install over old ones.
- `.github/workflows/deploy-web.yml` builds the website on every push/PR and deploys `main` to **GitHub Pages** at `https://<user>.github.io/<repository>/`. One-time setup: *Settings → Pages → Source: GitHub Actions*.

## Rule sources
- Wikipedia: 6 nimmt! – https://en.wikipedia.org/wiki/6_nimmt!
- gamerules.com: Take 5 – https://gamerules.com/rules/take-5/
- Official Game Rules: 6 nimmt! – https://officialgamerules.org/game-rules/6-nimmt-rules/
