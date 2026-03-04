using System.Collections.Immutable;

namespace Playground.Projects.Yahtzee.Models;

public enum YahtzeeBox
{
    Ones,
    Twos,
    Threes,
    Fours,
    Fives,
    Sixes,
    ThreeOfAKind,
    FourOfAKind,
    FullHouse,
    SmallStraight,
    LargeStraight,
    Yahtzee,
    Chance
}

public record YahtzeeAlternative(YahtzeeBox Box, int Score, YahzeeCup Combination);

public record ScoreCard(ImmutableDictionary<YahtzeeBox, int?> Boxes, int YahtzeeBonus)
{
    public static ImmutableList<YahtzeeBox> AllBoxes { get; } = ImmutableList.Create(
        YahtzeeBox.Ones,
        YahtzeeBox.Twos,
        YahtzeeBox.Threes,
        YahtzeeBox.Fours,
        YahtzeeBox.Fives,
        YahtzeeBox.Sixes,
        YahtzeeBox.ThreeOfAKind,
        YahtzeeBox.FourOfAKind,
        YahtzeeBox.FullHouse,
        YahtzeeBox.SmallStraight,
        YahtzeeBox.LargeStraight,
        YahtzeeBox.Yahtzee,
        YahtzeeBox.Chance
    );

    public static ScoreCard Create() =>
        new(AllBoxes.ToImmutableDictionary(box => box, _ => (int?)null), 0);

    public int UpperSectionTotal =>
        new[]
        {
            YahtzeeBox.Ones, YahtzeeBox.Twos, YahtzeeBox.Threes,
            YahtzeeBox.Fours, YahtzeeBox.Fives, YahtzeeBox.Sixes
        }
        .Sum(box => Boxes[box] ?? 0);

    // Standardregel: 35 bonus om övre sektionen når minst 63.
    public int UpperBonus => UpperSectionTotal >= 63 ? 35 : 0;

    public int LowerSectionTotal =>
        new[]
        {
            YahtzeeBox.ThreeOfAKind, YahtzeeBox.FourOfAKind, YahtzeeBox.FullHouse,
            YahtzeeBox.SmallStraight, YahtzeeBox.LargeStraight, YahtzeeBox.Yahtzee, YahtzeeBox.Chance
        }
        .Sum(box => Boxes[box] ?? 0);

    // Totalen inkluderar både övre bonus och extra Yahtzee-bonus.
    public int TotalScore => UpperSectionTotal + UpperBonus + LowerSectionTotal + YahtzeeBonus;

    public override string ToString() =>
        string.Join(
            Environment.NewLine,
            AllBoxes.Select(box => $"{box,-14}: {(Boxes[box]?.ToString() ?? "-")}"))
        + Environment.NewLine
        + $"Upper bonus    : {UpperBonus}"
        + Environment.NewLine
        + $"Yahtzee bonus  : {YahtzeeBonus}"
        + Environment.NewLine
        + $"Total          : {TotalScore}";
}

public record ScoreCardSelection(
    ScoreCard UpdatedScoreCard,
    YahtzeeBox SelectedBox,
    int Score,
    ImmutableList<YahtzeeAlternative> RankedAlternatives,
    bool YahtzeeBonusAwarded);

public static class YahtzeeScoreCardExtensions
{
    public static bool IsBoxAvailable(this ScoreCard scoreCard, YahtzeeBox box) =>
        scoreCard.Boxes[box] is null;

    public static ScoreCardSelection SelectAndFillBestAvailableBox(
        this ScoreCard scoreCard,
        YahzeeCup roll,
        ImmutableList<YahzeeCup> rankedCombinations)
    {
        // En rad per boxtyp, sorterad på högst poäng först.
        var alternatives = rankedCombinations
            .Select(combo => new YahtzeeAlternative(combo.ToBox(), combo.Score, combo))
            .GroupBy(alt => alt.Box)
            .Select(group => group.OrderByDescending(x => x.Score).First())
            .OrderByDescending(alt => alt.Score)
            .ThenBy(alt => alt.Box.ToString())
            .ToImmutableList();

        var bestAvailable = alternatives.FirstOrDefault(alt => scoreCard.IsBoxAvailable(alt.Box))
            ?? ScoreCard.AllBoxes
                .Where(scoreCard.IsBoxAvailable)
                .Select(box => new YahtzeeAlternative(box, roll.ScoreForBox(box), new Chance { dice = roll.dice }))
                .OrderByDescending(alt => alt.Score)
                .ThenBy(alt => alt.Box.ToString())
                .First();

        var updatedBoxes = scoreCard.Boxes.SetItem(bestAvailable.Box, bestAvailable.Score);

        // Extra Yahtzee ger bonus bara om första Yahtzee redan gav 50.
        var hasFirstYahtzee = scoreCard.Boxes[YahtzeeBox.Yahtzee] == 50;
        var rolledYahtzee = roll.dice.GroupBy(die => die.Pip).Any(group => group.Count() == 5);
        var yahtzeeBonusAwarded = hasFirstYahtzee && rolledYahtzee;

        var updatedScoreCard = scoreCard with
        {
            Boxes = updatedBoxes,
            YahtzeeBonus = scoreCard.YahtzeeBonus + (yahtzeeBonusAwarded ? 100 : 0)
        };

        return new ScoreCardSelection(updatedScoreCard, bestAvailable.Box, bestAvailable.Score, alternatives, yahtzeeBonusAwarded);
    }

    public static YahtzeeBox ToBox(this YahzeeCup combination) =>
        combination switch
        {
            Ones => YahtzeeBox.Ones,
            Twos => YahtzeeBox.Twos,
            Threes => YahtzeeBox.Threes,
            Fours => YahtzeeBox.Fours,
            Fives => YahtzeeBox.Fives,
            Sixes => YahtzeeBox.Sixes,
            ThreeOfAKind => YahtzeeBox.ThreeOfAKind,
            FourOfAKind => YahtzeeBox.FourOfAKind,
            FullHouse => YahtzeeBox.FullHouse,
            SmallStraight => YahtzeeBox.SmallStraight,
            LargeStraight => YahtzeeBox.LargeStraight,
            Yahtzee => YahtzeeBox.Yahtzee,
            _ => YahtzeeBox.Chance
        };

    public static int ScoreForBox(this YahzeeCup roll, YahtzeeBox box)
    {
        var dice = roll.dice;
        var groups = dice.GroupBy(die => die.Pip).ToImmutableList();
        var sum = dice.Sum(die => (int)die.Pip);
        var pips = dice.Select(die => die.Pip).Distinct().OrderBy(pip => pip).ToImmutableHashSet();

        return box switch
        {
            YahtzeeBox.Ones => dice.Where(die => die.Pip == DiePip.One).Sum(die => (int)die.Pip),
            YahtzeeBox.Twos => dice.Where(die => die.Pip == DiePip.Two).Sum(die => (int)die.Pip),
            YahtzeeBox.Threes => dice.Where(die => die.Pip == DiePip.Three).Sum(die => (int)die.Pip),
            YahtzeeBox.Fours => dice.Where(die => die.Pip == DiePip.Four).Sum(die => (int)die.Pip),
            YahtzeeBox.Fives => dice.Where(die => die.Pip == DiePip.Five).Sum(die => (int)die.Pip),
            YahtzeeBox.Sixes => dice.Where(die => die.Pip == DiePip.Six).Sum(die => (int)die.Pip),
            YahtzeeBox.ThreeOfAKind => groups.Any(group => group.Count() >= 3) ? sum : 0,
            YahtzeeBox.FourOfAKind => groups.Any(group => group.Count() >= 4) ? sum : 0,
            YahtzeeBox.FullHouse => groups.Any(group => group.Count() == 3) && groups.Any(group => group.Count() == 2) ? 25 : 0,
            YahtzeeBox.SmallStraight => HasStraight(pips, 4) ? 30 : 0,
            YahtzeeBox.LargeStraight => HasStraight(pips, 5) ? 40 : 0,
            YahtzeeBox.Yahtzee => groups.Any(group => group.Count() == 5) ? 50 : 0,
            _ => sum
        };
    }

    static bool HasStraight(ImmutableHashSet<DiePip> pips, int length)
    {
        // Vi kontrollerar mot fasta mönster för small/large straight.
        var straightPatterns = length switch
        {
            4 => new[]
            {
                new[] { DiePip.One, DiePip.Two, DiePip.Three, DiePip.Four },
                new[] { DiePip.Two, DiePip.Three, DiePip.Four, DiePip.Five },
                new[] { DiePip.Three, DiePip.Four, DiePip.Five, DiePip.Six }
            },
            5 => new[]
            {
                new[] { DiePip.One, DiePip.Two, DiePip.Three, DiePip.Four, DiePip.Five },
                new[] { DiePip.Two, DiePip.Three, DiePip.Four, DiePip.Five, DiePip.Six }
            },
            _ => Array.Empty<DiePip[]>()
        };

        return straightPatterns.Any(pattern => pattern.All(pips.Contains));
    }
}
