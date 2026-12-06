# Wizard: rules summary (what the app needs to know)

Definition: `src/Scoresheets.Core/Games/Wizard/WizardGame.cs`. Tests: `WizardTests.cs`.

*Wizard* (Ken Fisher, 1984; Amigo / U.S. Games) is a trick-taking game in which you bid exactly how many tricks you'll take.

> This app is an unofficial scoresheet. It is not affiliated with the publishers of Wizard, and it uses none of the game's artwork.

## Rounds

- **3–6 players.** The deck has 60 cards, so the game has **60 ÷ players rounds**: 20 with 3 players, 15 with 4, 12 with 5, 10 with 6.
- In round *n* everyone gets *n* cards, so there are *n* tricks to take.

## A round in the app: two steps

1. **Bids.** After the cards are dealt (and trump is turned up), everyone says how many tricks they'll take: 0 to *n*. Enter the bids and tap **Save bids**. The app shows whether the bids add up to more or less than *n* (overbid / underbid). The bids are saved straight away, so closing the app mid-round loses nothing.
2. **Tricks.** After the round, enter how many tricks each player took. The tricks must add up to exactly *n*. Each player's round score is shown as you type.

## Scoring

| Result | Score |
|---|---|
| Bid exactly right | **20 + 10 per trick taken** (a bid of 0 that hits scores 20) |
| Wrong | **−10 per trick off** (bid 3, took 1: −20) |

Totals can go below 0; the chart and the round heatmap show negative scores.

## End of game

- After the last round, the **highest total wins**. A tie is a shared win.

## House rule (optional)

- **The bids may not add up to the number of tricks** ("Wizard Rule" in some groups): then at least one player must miss. Switch it on in setup; the app then refuses bids that add up to *n*.

## Insights and awards

- Insights: who bid exactly right this round, big misses ("Anna bid 3 but took 1"), chance to win, rounds to go, exact-bid streaks.
- Awards: 🎯 *Sharpshooter* (most exact bids), 🎲 *Overreacher* (most overbids), 🧙 *Wizard move* (biggest single round), plus Steady, Comeback and Slow starter.
- Stats: best round and exact bids per player; in the session: exact %.

Sources: [Wikipedia: Wizard (card game)](https://en.wikipedia.org/wiki/Wizard_(card_game)), [U.S. Games: Wizard FAQ](https://www.usgamesinc.com/Wizard-FAQ.html), [gamerules.com: Wizard](https://gamerules.com/rules/wizard/). Check them against the rulebook in your box.
