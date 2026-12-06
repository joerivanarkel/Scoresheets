namespace Scoresheets.Core.Games.Take5;

/// <summary>The Take 5 deck: cards 1–104, each worth 1–7 bull's heads (penalty points).</summary>
public static class Deck
{
    public const int Cards = 104;
    public const int TotalBullHeads = 171;

    /// <summary>Bull's heads on a card: 55 → 7, other multiples of 11 → 5, multiples of 10 → 3, other multiples of 5 → 2, else 1.</summary>
    public static int BullHeads(int card)
    {
        if (card is < 1 or > Cards) throw new ArgumentOutOfRangeException(nameof(card), "Cards are numbered 1 to 104.");
        if (card == 55) return 7;
        if (card % 11 == 0) return 5;
        if (card % 10 == 0) return 3;
        if (card % 5 == 0) return 2;
        return 1;
    }
}
