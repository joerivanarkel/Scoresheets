# Take 5 (6 nimmt!): rules summary (what the app needs to know)

Definition: `src/Scoresheets.Core/Games/Take5/Take5Game.cs` (built on `PenaltyGame`). Tests: `Take5Tests.cs`.

*Take 5* is the English name of *6 nimmt!*, a card game by Wolfgang Kramer, first published by AMIGO in 1994. You try to take as few **bull's heads** (*Hornochsen*, Dutch *hoornossen*) as possible.

> This app is an unofficial scoresheet. It is not affiliated with AMIGO or the publishers of Take 5 / 6 nimmt!, and it uses none of the game's artwork.

## Deck: 104 cards, 171 bull's heads

Every card has a number from 1 to 104 and shows 1–7 bull's heads. The heads are penalty points.

| Cards | Heads each | Count | Heads |
|---|---|---|---|
| 55 | 7 | 1 | 7 |
| other multiples of 11 (11, 22, … 99) | 5 | 8 | 40 |
| multiples of 10 (10, 20, … 100) | 3 | 10 | 30 |
| other multiples of 5 (5, 15, … 95) | 2 | 9 | 18 |
| every other card | 1 | 76 | 76 |
| **Total** | | **104** | **171** |

The app has this as `Deck.BullHeads(card)`, and a unit test checks that the deck adds up to 171.

## A round (one hand)

- **2–10 players.** Each player gets **10 cards**, so a round is 10 turns. Four cards start four rows on the table.
- Every turn, all players pick a card at the same time. The cards are placed from lowest to highest, each on the row whose last card is the highest one still below it.
- The **6th card** in a row takes the five cards before it: that player takes those cards and their heads, and their card starts the row again.
- A card lower than every row's last card: that player takes a row of their choice, and their card starts it again.
- After 10 turns, every player counts the bull's heads in the cards they took. **That is their round score. 0 is a good round.**

## End of game

- After every round, add each player's round score to their running total.
- The game ends **after the round in which at least one player has 66 or more**.
- The **lowest total wins**. A tie for the lowest total is a **shared win**; there is no extra round.
- Players may agree on another limit before starting. The app offers **50 / 66 / 100** and defaults to 66. **Own…** takes any limit from 10 to 500.

## What the app checks when you enter a round

- Every player needs a score; a forgotten player can't be saved as a silent 0.
- Each score is a whole number from **0 to 171**.
- The round's scores together can't be more than **171**: there are only that many heads in the deck.
- There is no minimum total: the cards that start the rows at the end of a round aren't counted.

## The scoresheet

```
          | Anna | Ben | Cleo | Dev
----------+------+-----+------+-----
Round 1   |   3  | 12  |   0  |  7      <- round score
          |   3  | 12  |   0  |  7      <- running total
Round 2   |   8  |  0  |  23  |  5
          |  11  | 12  |  23  | 12
...
Limit: 66 · lowest total wins
```

Sources: [Wikipedia: 6 nimmt!](https://en.wikipedia.org/wiki/6_nimmt!), [gamerules.com: Take 5](https://gamerules.com/rules/take-5/), [officialgamerules.org: 6 nimmt!](https://officialgamerules.org/game-rules/6-nimmt-rules/). Check them against the rulebook in your box.
