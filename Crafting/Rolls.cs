using System;
using System.Collections.Generic;
using System.Linq;

namespace Prophecy.Crafting;

/// <summary>A line of text of a mod on the item, with the values a Divine Orb can give it.</summary>
/// <param name="Key">The same after each roll.</param>
/// <param name="Group">Implicit, Prefix, Suffix or Unique.</param>
/// <param name="Text">With the ranges.</param>
/// <param name="Now">Of the number that has a range. The average when more than one has ("Adds (1-2) to (41-47)").</param>
/// <param name="Fractured">The orb leaves it as it is.</param>
/// <param name="Values">What it can be, lowest first, with the chance of at least that. One or none when it can't change.</param>
/// <param name="Average">The values are averages.</param>
public sealed record RollLine(string Key, string Group, string Text, double? Now, bool Fractured, IReadOnlyList<(double Value, double AtLeast)> Values,
    bool Average = false)
{
    private const double Tolerance = 1e-6;
    private const int MostSteps = 100;

    /// <summary>It has too many values to go through one by one, so it goes by percent of the range.</summary>
    public bool ByPercent => Values.Count - 1 > MostSteps;

    /// <summary>The values that can be picked, lowest first.</summary>
    public IReadOnlyList<double> Stops { get; } = Values.Count - 1 <= MostSteps ? Values.Select(v => v.Value).ToArray()
        : Enumerable.Range(0, MostSteps + 1).Select(i => Values[0].Value + (Values[^1].Value - Values[0].Value) * i / MostSteps)
            .Select(wanted => Values.MinBy(v => Math.Abs(v.Value - wanted)).Value).Distinct().ToArray();

    /// <summary>How far a value is in the range, from 0 for the lowest to 1 for the highest.</summary>
    public double Part(double value) => (value - Values[0].Value) / (Values[^1].Value - Values[0].Value);

    public bool IsImplicit => Group == "Implicit";

    /// <summary>An omen keeps the orb from changing it.</summary>
    public bool Fixed { get; init; }

    public bool CanRoll => !Fractured && !Fixed && Values.Count > 1;

    /// <summary>The chance of this value or a higher one.</summary>
    public double AtLeast(double value) => Values.FirstOrDefault(v => v.Value >= value - Tolerance).AtLeast;

    /// <summary>The chance of this value or a lower one.</summary>
    public double AtMost(double value) => 1 - Values.FirstOrDefault(v => v.Value > value + Tolerance).AtLeast;

    /// <summary>The chance of a value that is good enough.</summary>
    public double Chance(RollPick pick) => pick.Lower ? AtMost(pick.Value) : AtLeast(pick.Value);

    /// <summary>The place of the closest value in Stops.</summary>
    public int IndexOf(double value) => Enumerable.Range(0, Stops.Count).MinBy(i => Math.Abs(Stops[i] - value));

    /// <param name="now">For each number of the text what the item has.</param>
    /// <param name="numbers">For each number of the text what every roll gives.</param>
    public static RollLine Make(string key, string group, string text, bool fractured, IReadOnlyList<double> now,
        IReadOnlyList<IReadOnlyList<double>> numbers)
    {
        // A number without a range says nothing about the roll: "Adds 1 to (300-500)" goes by the second one alone.
        var ranges = Enumerable.Range(0, numbers.Count).Where(i => numbers[i].Distinct().Skip(1).Any()).ToList();
        if (ranges.Count == 0)
            return new RollLine(key, group, text, now.Count == 1 ? now[0] : null, fractured, Array.Empty<(double, double)>());
        return new RollLine(key, group, text, ranges.Average(i => now[i]), fractured, Spread(ranges.Select(i => numbers[i]).ToList()),
            ranges.Count > 1);
    }

    /// <summary>
    /// What a line can be, and how likely. Each number of the text rolls on its own, and all its rolls are as likely.
    /// </summary>
    /// <param name="numbers">For each number of the text what every roll gives. The same value can be there more than once.</param>
    public static IReadOnlyList<(double Value, double AtLeast)> Spread(IReadOnlyList<IReadOnlyList<double>> numbers)
    {
        if (numbers.Count == 0)
            return Array.Empty<(double, double)>();
        var sums = new Dictionary<double, double> { [0] = 1 };
        foreach (var rolls in numbers)
        {
            var next = new Dictionary<double, double>();
            foreach (var roll in rolls.GroupBy(r => r))
            foreach (var (sum, chance) in sums)
            {
                var key = Math.Round(sum + roll.Key, 4);
                next[key] = next.GetValueOrDefault(key) + chance * roll.Count() / rolls.Count;
            }

            sums = next;
        }

        var left = 1.0;
        var result = new List<(double, double)>();
        foreach (var (sum, chance) in sums.OrderBy(s => s.Key))
        {
            result.Add((sum / numbers.Count, left));
            left -= chance;
        }

        return result;
    }
}

/// <summary>What the user wants for a line: this value or a higher one.</summary>
/// <param name="Lower">Or a lower one instead.</param>
/// <param name="Beyond">The wheel went one notch past the end of the bar. The next one removes the pick.</param>
public sealed record RollPick(string Key, double Value, bool Lower = false, bool Beyond = false);
