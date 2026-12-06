namespace Scoresheets.Core.Games.Slingz;

internal static class SlingzTexts
{
    public static readonly Dictionary<string, string> En = new()
    {
        ["slingz.Game.Tagline"] = "Quickstop · fewest bolts wins",
        ["slingz.Unit"] = "bolts",
        ["slingz.Setup.TargetExplain"] = "The game ends after the round in which someone reaches {0}. Fewest bolts wins.",
        ["slingz.Round.Hint"] = "Lightning bolts on the cards left in hand",
        ["slingz.Round.Quick"] = "out",
        ["slingz.Round.Missing"] = "Enter the bolts for {0} (or tap 0 · out).",
        ["slingz.Standings.Away"] = "{0} is {1} away from {2}",
        ["slingz.Result.PointsRounds"] = "{0} bolts · {1}",
        ["slingz.Result.Chart"] = "Bolts by round",
        ["slingz.Insight.WorstRound"] = "⚡ {0} got stuck with {1} this round",
        ["slingz.Insight.Clean"] = "🎯 Slung all cards: {0}",
        ["slingz.Insight.EndsIn.One"] = "⏳ The game ends in about {0} round",
        ["slingz.Insight.EndsIn.Other"] = "⏳ The game ends in about {0} rounds",
        ["slingz.Insight.Roll"] = "🍀 {0} is on a roll: only {1} in the last 3 rounds",
        ["slingz.Insight.Cold"] = "🥶 {0} is having a rough time: {1} in the last 3 rounds",
        ["slingz.Insight.CleanStreak"] = "🎯 {0}: out first {1} rounds in a row",
        ["slingz.Award.Magnet"] = "⚡ Lightning rod",
        ["slingz.Award.Magnet.Detail"] = "{0} bolts in round {1}",
        ["slingz.Award.CleanSheet"] = "🎯 Quickest tongue",
        ["slingz.Award.CleanSheet.Detail"] = "out first {0} times",
        ["slingz.Award.Comeback.Detail"] = "was {0} bolts behind",
        ["slingz.Award.SlowStarter.Detail"] = "worst after round 3, finished #{0}",
        ["slingz.Stats.Worst"] = "Worst",
        ["slingz.Stats.Clean"] = "Out",
        ["slingz.Stats.Points"] = "Bolts",
        ["slingz.Stats.Rate"] = "Out %",
    };

    public static readonly Dictionary<string, string> Nl = new()
    {
        ["slingz.Game.Tagline"] = "Quickstop · minste bliksems wint",
        ["slingz.Unit"] = "bliksems",
        ["slingz.Setup.TargetExplain"] = "Het spel eindigt na de ronde waarin iemand {0} haalt. De minste bliksems wint.",
        ["slingz.Round.Hint"] = "Bliksems op de kaarten die je nog hebt",
        ["slingz.Round.Quick"] = "uit",
        ["slingz.Round.Missing"] = "Vul de bliksems in voor {0} (of tik op 0 · uit).",
        ["slingz.Standings.Away"] = "{0} zit {1} van {2} af",
        ["slingz.Result.PointsRounds"] = "{0} bliksems · {1}",
        ["slingz.Result.Chart"] = "Bliksems per ronde",
        ["slingz.Insight.WorstRound"] = "⚡ {0} bleef zitten met {1} deze ronde",
        ["slingz.Insight.Clean"] = "🎯 Alle kaarten kwijt: {0}",
        ["slingz.Insight.EndsIn.One"] = "⏳ Het spel eindigt over ongeveer {0} ronde",
        ["slingz.Insight.EndsIn.Other"] = "⏳ Het spel eindigt over ongeveer {0} rondes",
        ["slingz.Insight.Roll"] = "🍀 {0} is goed op dreef: maar {1} in de laatste 3 rondes",
        ["slingz.Insight.Cold"] = "🥶 {0} heeft het zwaar: {1} in de laatste 3 rondes",
        ["slingz.Insight.CleanStreak"] = "🎯 {0}: {1} rondes op rij als eerste uit",
        ["slingz.Award.Magnet"] = "⚡ Bliksemafleider",
        ["slingz.Award.Magnet.Detail"] = "{0} bliksems in ronde {1}",
        ["slingz.Award.CleanSheet"] = "🎯 Snelste tong",
        ["slingz.Award.CleanSheet.Detail"] = "{0} keer als eerste uit",
        ["slingz.Award.Comeback.Detail"] = "stond {0} bliksems achter",
        ["slingz.Award.SlowStarter.Detail"] = "slechtste na ronde 3, eindigde #{0}",
        ["slingz.Stats.Worst"] = "Slechtst",
        ["slingz.Stats.Clean"] = "Uit",
        ["slingz.Stats.Points"] = "Bliksems",
        ["slingz.Stats.Rate"] = "Uit %",
    };
}
