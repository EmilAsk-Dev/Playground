using System.Collections.Immutable;
using Playground.Projects.Yahtzee.Models;

namespace Playground.Projects.Yahtzee.Extensions;

public static class CupOfDiceExtensions
{
    public static CupOfDice ShakeAndRoll(this CupOfDice cup)
    {
        if (cup.dice.Count <= 0) return cup;

        var rolledDies = cup.dice
            .Select(_ => new Die((DiePip)Random.Shared.Next((int)DiePip.One, (int)DiePip.Six + 1)))
            .ToImmutableList();

        return cup with { dice = rolledDies };
    }

    public static YahzeeCup ShakeAndRoll(this YahzeeCup cup)
    {
        if (cup.dice.Count <= 0) return cup;

        var rolledDies = cup.dice
            .Select(_ => new Die((DiePip)Random.Shared.Next((int)DiePip.One, (int)DiePip.Six + 1)))
            .ToImmutableList();

        return cup with { dice = rolledDies };
    }

    public static YahzeeCup ReRollKeeping(this YahzeeCup cup, int keepCount)
    {
        if (cup.dice.Count <= 0) return cup;

        keepCount = Math.Clamp(keepCount, 0, cup.dice.Count);
        if (keepCount == cup.dice.Count) return cup;

        var indexesToKeep = Enumerable.Range(0, cup.dice.Count)
            .OrderBy(_ => Random.Shared.Next())
            .Take(keepCount)
            .ToImmutableHashSet();

        var rolledDies = cup.dice
            .Select((die, index) => indexesToKeep.Contains(index)
                ? die
                : new Die((DiePip)Random.Shared.Next((int)DiePip.One, (int)DiePip.Six + 1)))
            .ToImmutableList();

        return cup with { dice = rolledDies };
    }
}
