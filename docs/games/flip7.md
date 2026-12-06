# Flip 7: rules summary (what the app needs to know)

Definition: `src/Scoresheets.Core/Games/Flip7/Flip7Game.cs`. Tests: `Flip7Tests.cs`.

> This app is an unofficial scoresheet. It is not affiliated with The Op Games, and it uses none of the game's artwork.

Flip 7 (The Op Games, 2024, designed by Eric Olsen) is a push-your-luck card game for 3+ players.

## Deck: 94 cards

| Type | Cards | Count |
|---|---|---|
| Number | one `0`, one `1`, two `2`s, three `3`s … twelve `12`s | 79 |
| Modifier | `+2`, `+4`, `+6`, `+8`, `+10`, `x2` (one each) | 6 |
| Action | 3× Freeze, 3× Flip Three, 3× Second Chance | 9 |

## A round

- The dealer deals one card face up to each player. On their turn a player either **hits** (takes another card) or **stays** (banks what they have).
- **Bust:** a player who gets a number they already have is out of the round and **scores 0**.
- **Freeze:** the target player stops and banks their current cards.
- **Flip Three:** the target must take the next three cards. Any action card drawn during it resolves after all three are flipped.
- **Second Chance:** lets a player throw away one duplicate instead of busting. A player can hold only one. Unused ones are discarded at the end of the round.
- **Flip 7:** a player with **7 unique number cards** ends the round right away and gets a **+15 bonus**. Action and modifier cards don't count toward the 7.

## Round scoring order (this is what the app works out)

1. Add up the number cards (the `0` counts as a card for Flip 7 but adds 0 points).
2. If you have **x2**, double **only that number total**.
3. Add the `+2` to `+10` modifiers.
4. Add **+15** if you got Flip 7. The x2 does not double this bonus.
5. A busted player scores **0** for the round, whatever cards they had.

`round = (Σnumbers × (x2 ? 2 : 1)) + Σmodifiers + (flip7 ? 15 : 0)`, or `0` if busted.

Highest possible round: 12+11+10+9+8+7+6 = 63, ×2 = 126, +30 (all + cards) +15 = **171**.

## End of game

- After every round, add each player's round score to their running total.
- When **at least one player has 200 or more at the end of a round**, the game ends and the **highest total wins**.
- **Ties:** the official tie-break couldn't be confirmed. The app plays **another round until the tie is broken** (`TieRule.PlayAnotherRound`). Check this against the rulebook in your box.
- The app offers the limits **150 / 200 / 250** and defaults to 200. **Own…** takes any limit from 50 to 1000.

## What the app checks when you enter a round

- Every player needs a score: a forgotten player can't be saved as a silent 0. **Bust** enters 0 in one tap.
- Each score is a whole number from **0 to 171** (the highest possible round, see above).

## The scoresheet

The rulebook says to use the score sheet to keep a **running (cumulative) total for each player**. The usual layout, which this app copies:

```
          | Anna | Ben | Cleo | Dev
----------+------+-----+------+-----
Round 1   |  23  |  0  |  41  | 17      <- round score
          |  23  |  0  |  41  | 17      <- running total
Round 2   |  18  | 35  |   0  | 52
          |  41  | 35  |  41  | 69
...       |      |     |      |
Target: 200
```

One column per player, one row per round, each cell holding the round score and the running total. Players work out their round score with the formula above and type the number.

Sources: Board Game Arena game panel, [officialgamerules.org](https://officialgamerules.org/game-rules/flip-7/), The Op Games FAQ, Asmodee "How to play Flip 7".
