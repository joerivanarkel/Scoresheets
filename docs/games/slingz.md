# Slingz (Quickstop): rules summary (what the app needs to know)

Definition: `src/Scoresheets.Core/Games/Slingz/SlingzGame.cs` (built on `PenaltyGame`). Tests: `SlingzTests.cs`.

*Slingz* (Blue Orange Games, 2024) is a fast shedding card game; in Dutch-speaking countries it is sold as *Quickstop*. ([BoardGameGeek](https://boardgamegeek.com/boardgame/419421/slingz))

> This app is an unofficial scoresheet. It is not affiliated with Blue Orange Games, and it uses none of the game's artwork.

## ⚠️ Sources disagree

The online rule summaries don't agree on how Slingz is scored. Some describe penalty points for the cards left in hand, some don't give a limit, and the numbers vary. The app follows the most common description below. **Check it against the rulebook in your box** and adjust `SlingzGame` (limit options, field maximum) if yours differs:

- [Geeky Hobbies: Slingz rules](https://www.geekyhobbies.com/slingz-rules/)
- [officialgamerules.org: Slingz](https://officialgamerules.org/game-rules/slingz/)
- [Blue Orange Games: Slingz](https://blueorangegames.com/games/slingz)
- [BoardGameGeek: Quickstop review](https://boardgamegeek.com/thread/3397294/quickstop-review)

## A round

- Everyone races to get rid of their cards. The round ends when one player has played their last card.
- Every other player counts the **lightning bolts** on the cards still in their hand. **That is their round score.**
- The player who went out scores **0** (the app's **0 · out** button).

## End of game

- After every round, add each player's bolts to their running total.
- The game ends **after the round in which at least one player has 40 or more**. The app offers **30 / 40 / 50** and defaults to 40. **Own…** takes any limit from 10 to 200.
- The **fewest bolts win**. A tie for the lowest total is a **shared win**.

## What the app checks

- Every player needs a score; each score is a whole number from **0 to 50**.
- There is no check on the round total (the number of bolts in the deck isn't confirmed).

## Insights and awards

The same set as Take 5, with bolts: most bolts this round, who went out, chance to win, rounds until the end, on a roll / cold streak, "out" streaks; awards ⚡ *Lightning rod* (most bolts in one round) and *Clean sheet* (went out most often) plus the shared Steady, Comeback and Slow starter.
