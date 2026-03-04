using System.Collections.Immutable;
using Playground.Projects.Yahtzee.Extensions;
using Playground.Projects.Yahtzee.Models;
using PlayGround.Extensions;

namespace Playground.Projects.Yahtzee;

public static class YahzeeGame
{
    record PlayerState(Player Player, ScoreCard ScoreCard, ImmutableList<TurnResult> Turns);
    record TurnResult(
        int Round,
        ImmutableList<YahzeeCup> RollHistory,
        YahzeeCup FinalRoll,
        ImmutableList<YahtzeeAlternative> RankedAlternatives,
        YahtzeeBox SelectedBox,
        int ScoreInSelectedBox,
        bool YahtzeeBonusAwarded);

    public static void RunSimulation()
    {
        Console.Write("Antal spelare (tomt/ogiltigt = 3): ");
        var playerCountInput = Console.ReadLine();
        var playerCount = int.TryParse(playerCountInput, out var parsedCount) && parsedCount > 0
            ? parsedCount
            : 3;

        // Skapa spelare dynamiskt: Player1, Player2, ...
        ImmutableList<Player> players = Enumerable.Range(1, playerCount)
            .Select(i => new Player($"Player{i}", new YahzeeCup()))
            .ToImmutableList();

        Console.WriteLine("YAHTZEE SIMULATION");
        Console.WriteLine("==================");

        var initialState = players
            .Select(player => new PlayerState(player, ScoreCard.Create(), ImmutableList<TurnResult>.Empty))
            .ToImmutableList();

        // 13 rundor motsvarar ett helt Yahtzee-parti.
        var finalState = Enumerable.Range(1, 13)
            .Aggregate(initialState, (state, round) =>
                state
                    .Select(playerState => PlayTurn(playerState, round))
                    .ToImmutableList()
                    .Tap(roundState => PrintRoundSummary(round, roundState)));

        PrintFinalSummary(finalState);
    }

    static PlayerState PlayTurn(PlayerState playerState, int round)
    {
        // Första kastet: alla 5 tärningar rullas.
        var firstRoll = playerState.Player.YahzeeCup.ShakeAndRoll();
        // Andra kastet: behåll slumpmässigt antal tärningar och rulla resten.
        var secondRoll = firstRoll.ReRollKeeping(Random.Shared.Next(1, 6));
        // Ibland stannar vi efter andra kastet, annars kör vi ett tredje.
        var shouldRollThird = Random.Shared.NextDouble() < 0.8;
        var thirdRollOrSecond = secondRoll.Alt(
            cup => shouldRollThird ? cup.ReRollKeeping(Random.Shared.Next(1, 6)) : null,
            cup => cup);

        var history = shouldRollThird
            ? ImmutableList.Create(firstRoll, secondRoll, thirdRollOrSecond)
            : ImmutableList.Create(firstRoll, secondRoll);

        // Hämta alternativ och fyll bästa lediga ruta på scorecard.
        var selection = thirdRollOrSecond
            .Map(
                ((Func<YahzeeCup, ImmutableList<YahzeeCup>>)(roll => roll.GetYahtzeeCombinationsDescending()))
                .Compose(ranked => playerState.ScoreCard.SelectAndFillBestAvailableBox(thirdRollOrSecond, ranked)));

        var turnResult = new TurnResult(
            round,
            history,
            thirdRollOrSecond,
            selection.RankedAlternatives,
            selection.SelectedBox,
            selection.Score,
            selection.YahtzeeBonusAwarded);

        // Returnera ny immutable spelarstatus med uppdaterat scorecard och turhistorik.
        return playerState with
        {
            ScoreCard = selection.UpdatedScoreCard,
            Turns = playerState.Turns.Add(turnResult)
        };
    }

    static void PrintRoundSummary(int round, ImmutableList<PlayerState> roundState)
    {
        Console.WriteLine($"\nRound {round}");
        Console.WriteLine(new string('-', 40));

        roundState
            .Select(state => (state.Player.Name, Turn: state.Turns.Last()))
            .ToList()
            .ForEach(entry =>
            {
                var rollHistoryText = string.Join(" -> ", entry.Turn.RollHistory.Select(FormatDice));
                var rankedText = string.Join(", ", entry.Turn.RankedAlternatives.Select(alt => $"{alt.Box}({alt.Score})"));
                var bestAlternative = entry.Turn.RankedAlternatives.FirstOrDefault();
                var bonusText = entry.Turn.YahtzeeBonusAwarded ? " + YahtzeeBonus(100)" : string.Empty;

                Console.WriteLine($"{entry.Name}: {rollHistoryText}");
                Console.WriteLine($"  Slutkast: {FormatDice(entry.Turn.FinalRoll)}");
                Console.WriteLine(
                    bestAlternative is null
                        ? "  Bästa möjliga: -"
                        : $"  Bästa möjliga: {bestAlternative.Box} ({bestAlternative.Score})");
                Console.WriteLine($"  Ranked alternatives: {rankedText}");
                Console.WriteLine($"  Vald ruta: {entry.Turn.SelectedBox} = {entry.Turn.ScoreInSelectedBox}{bonusText}");
            });

        var roundScores = roundState
            .Select(state =>
            {
                var turn = state.Turns.Last();
                // Rundpoäng inkluderar eventuell Yahtzee-bonus för just denna runda.
                var roundPoints = turn.ScoreInSelectedBox + (turn.YahtzeeBonusAwarded ? 100 : 0);
                return (state.Player.Name, RoundPoints: roundPoints);
            })
            .ToImmutableList();

        var winnerSummary = roundScores.Fork(
            scores => scores.Max(x => x.RoundPoints),
            scores => scores,
            (maxScore, scores) => (
                WinningPoints: maxScore,
                Winners: scores.Where(x => x.RoundPoints == maxScore).Select(x => x.Name)));

        Console.WriteLine($"Winner: {string.Join(", ", winnerSummary.Winners)} ({winnerSummary.WinningPoints} points)");
    }

    static void PrintFinalSummary(ImmutableList<PlayerState> finalState)
    {
        Console.WriteLine("\nFinal Result");
        Console.WriteLine("============");

        finalState.ForEach(state =>
        {
            Console.WriteLine($"\n{state.Player.Name}");
            Console.WriteLine(state.ScoreCard);
        });

        // Hanterar även oavgjort i totalen.
        var highestScore = finalState.Max(state => state.ScoreCard.TotalScore);
        var winners = finalState
            .Where(state => state.ScoreCard.TotalScore == highestScore)
            .Select(state => state.Player.Name);

        Console.WriteLine($"\nOverall winner: {string.Join(", ", winners)} with {highestScore} points");
    }

    static string FormatDice(YahzeeCup cup) =>
        "[" + string.Join(",", cup.dice.Select(die => (int)die.Pip)) + "]";
}
