namespace Scoresheets.Core.Games.Flip7;

internal static class Flip7Texts
{
    public static readonly Dictionary<string, string> En = new()
    {
        ["flip7.Game.Tagline"] = "Push your luck · highest score wins",
        ["flip7.Round.Quick"] = "Bust",
        ["flip7.Round.Missing"] = "Enter a score for {0} (or tap Bust).",
        ["flip7.Insight.BestRound"] = "⭐ Best round: {0} +{1}",
        ["flip7.Insight.Pace"] = "⏱ Rounds to {0} at this pace",
        ["flip7.Insight.Reached"] = "reached",
        ["flip7.Insight.Hot"] = "🔥 {0} is on fire: +{1} in the last 3 rounds",
        ["flip7.Insight.BustStreak"] = "💥 {0}: {1} busts in a row",
        ["flip7.Award.BigHit"] = "💥 Big hit",
        ["flip7.Award.BigHit.Detail"] = "{0} points in round {1}",
        ["flip7.Award.Gambler"] = "🎲 Gambler",
        ["flip7.Award.Gambler.Detail"] = "{0} busts",
        ["flip7.Stats.Best"] = "Best",
        ["flip7.Stats.Busts"] = "Busts",
        ["flip7.Stats.Rate"] = "Bust %",
    };

    public static readonly Dictionary<string, string> Nl = new()
    {
        ["flip7.Game.Tagline"] = "Waag je kans · hoogste score wint",
        ["flip7.Round.Quick"] = "Bust",
        ["flip7.Round.Missing"] = "Vul een score in voor {0} (of tik op Bust).",
        ["flip7.Insight.BestRound"] = "⭐ Beste ronde: {0} +{1}",
        ["flip7.Insight.Pace"] = "⏱ Rondes tot {0} in dit tempo",
        ["flip7.Insight.Reached"] = "gehaald",
        ["flip7.Insight.Hot"] = "🔥 {0} is lekker bezig: +{1} in de laatste 3 rondes",
        ["flip7.Insight.BustStreak"] = "💥 {0}: {1} keer bust op rij",
        ["flip7.Award.BigHit"] = "💥 Voltreffer",
        ["flip7.Award.BigHit.Detail"] = "{0} punten in ronde {1}",
        ["flip7.Award.Gambler"] = "🎲 Gokker",
        ["flip7.Award.Gambler.Detail"] = "{0} keer bust",
        ["flip7.Stats.Best"] = "Beste",
        ["flip7.Stats.Busts"] = "Busts",
        ["flip7.Stats.Rate"] = "Bust %",
    };
}
