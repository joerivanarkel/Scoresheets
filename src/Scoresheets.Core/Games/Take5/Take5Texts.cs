namespace Scoresheets.Core.Games.Take5;

internal static class Take5Texts
{
    public static readonly Dictionary<string, string> En = new()
    {
        ["take5.Game.Tagline"] = "Bull's heads · lowest score wins",
        ["take5.Unit"] = "bull's heads",
        ["take5.Setup.TargetExplain"] = "The game ends after the round in which someone reaches {0}. Lowest score wins.",
        ["take5.Round.Hint"] = "Bull's heads taken this round",
        ["take5.Round.Quick"] = "clean",
        ["take5.Round.Missing"] = "Enter the bull's heads for {0} (or tap 0 · clean).",
        ["take5.Round.TooMany"] = "This round adds up to {0}, but the deck only has {1} bull's heads.",
        ["take5.Result.PointsRounds"] = "{0} bull's heads · {1}",
        ["take5.Result.Chart"] = "Bull's heads by round",
        ["take5.Insight.WorstRound"] = "🐂 {0} took {1} this round",
        ["take5.Insight.Clean"] = "✨ Clean round: {0}",
        ["take5.Insight.EndsIn.One"] = "⏳ The game ends in about {0} round",
        ["take5.Insight.EndsIn.Other"] = "⏳ The game ends in about {0} rounds",
        ["take5.Insight.Roll"] = "🍀 {0} is on a roll: only {1} in the last 3 rounds",
        ["take5.Insight.Cold"] = "🥶 {0} is having a rough time: {1} in the last 3 rounds",
        ["take5.Insight.CleanStreak"] = "✨ {0}: {1} clean rounds in a row",
        ["take5.Award.Magnet"] = "🐂 Bull magnet",
        ["take5.Award.Magnet.Detail"] = "{0} heads in round {1}",
        ["take5.Award.CleanSheet"] = "✨ Clean sheet",
        ["take5.Award.CleanSheet.Detail"] = "{0} clean rounds",
        ["take5.Award.Comeback.Detail"] = "was {0} heads behind",
        ["take5.Award.SlowStarter.Detail"] = "worst after round 3, finished #{0}",
        ["take5.Stats.Worst"] = "Worst",
        ["take5.Stats.Clean"] = "Clean",
        ["take5.Stats.Points"] = "Heads",
        ["take5.Stats.Rate"] = "Clean %",
    };

    public static readonly Dictionary<string, string> Nl = new()
    {
        ["take5.Game.Tagline"] = "Hoornossen · laagste score wint",
        ["take5.Unit"] = "hoornossen",
        ["take5.Setup.TargetExplain"] = "Het spel eindigt na de ronde waarin iemand {0} haalt. De laagste score wint.",
        ["take5.Round.Hint"] = "Hoornossen gepakt deze ronde",
        ["take5.Round.Quick"] = "schoon",
        ["take5.Round.Missing"] = "Vul de hoornossen in voor {0} (of tik op 0 · schoon).",
        ["take5.Round.TooMany"] = "Deze ronde telt op tot {0}, maar het spel heeft maar {1} hoornossen.",
        ["take5.Result.PointsRounds"] = "{0} hoornossen · {1}",
        ["take5.Result.Chart"] = "Hoornossen per ronde",
        ["take5.Insight.WorstRound"] = "🐂 {0} pakte {1} deze ronde",
        ["take5.Insight.Clean"] = "✨ Schone ronde: {0}",
        ["take5.Insight.EndsIn.One"] = "⏳ Het spel eindigt over ongeveer {0} ronde",
        ["take5.Insight.EndsIn.Other"] = "⏳ Het spel eindigt over ongeveer {0} rondes",
        ["take5.Insight.Roll"] = "🍀 {0} is goed op dreef: maar {1} in de laatste 3 rondes",
        ["take5.Insight.Cold"] = "🥶 {0} heeft het zwaar: {1} in de laatste 3 rondes",
        ["take5.Insight.CleanStreak"] = "✨ {0}: {1} schone rondes op rij",
        ["take5.Award.Magnet"] = "🐂 Ossenmagneet",
        ["take5.Award.Magnet.Detail"] = "{0} hoornossen in ronde {1}",
        ["take5.Award.CleanSheet"] = "✨ Schone lei",
        ["take5.Award.CleanSheet.Detail"] = "{0} schone rondes",
        ["take5.Award.Comeback.Detail"] = "stond {0} hoornossen achter",
        ["take5.Award.SlowStarter.Detail"] = "slechtste na ronde 3, eindigde #{0}",
        ["take5.Stats.Worst"] = "Slechtst",
        ["take5.Stats.Clean"] = "Schoon",
        ["take5.Stats.Points"] = "Ossen",
        ["take5.Stats.Rate"] = "Schoon %",
    };
}
