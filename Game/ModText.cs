using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using ExileCore2;
using ExileCore2.PoEMemory.FilesInMemory;
using ExileCore2.Shared.Enums;

namespace Prophecy.Game;

/// <summary>
/// The game's own text of a mod, in the game's language. HUD's TranslateMod uses a bundled file that is older than
/// its stat numbers and gives the text of a neighbouring stat, so this reads the live table.
/// </summary>
public sealed class ModText
{
    private sealed record Section(string Text, (int Min, int Max)[] Ranges, StatHandling[] Handling);

    private sealed record Entry(GameStat[] Stats, Section[] Sections);

    private readonly Dictionary<GameStat, List<Entry>> _byStat = new();

    public int Entries { get; }

    public ModText(GameController gc)
    {
        foreach (var d in gc.Files.StatDescriptions.EntriesList)
        {
            if (d?.Stats is not { Count: > 0 } stats)
                continue;
            var entry = new Entry(stats.ToArray(), (d.Sections ?? new List<StatDescriptionSection>())
                .Where(s => !string.IsNullOrEmpty(s?.String))
                .Select(s => new Section(s.String,
                    s.StatRanges?.Select(r => (r.Item1, r.Item2)).ToArray() ?? Array.Empty<(int, int)>(),
                    s.StatConversionTypes?.ToArray() ?? Array.Empty<StatHandling>())).ToArray());
            Entries++;
            foreach (var stat in stats.Distinct())
            {
                if (!_byStat.TryGetValue(stat, out var list))
                    _byStat[stat] = list = new List<Entry>();
                // The game's file has some twice, a few of them with an older wording first.
                var same = list.FindIndex(e => e.Stats.SequenceEqual(entry.Stats));
                if (same < 0)
                    list.Add(entry);
                else if (entry.Sections.Length > 0)
                    list[same] = entry;
            }
        }
    }

    /// <summary>The text without numbers, e.g. "{0:+d} to [Spirit|Spirit]". For the debug dump.</summary>
    public string Template(ModsDat.ModRecord mod) =>
        mod == null ? null : string.Join(", ", Find(mod).Select(f => f.Section?.Text.ReplaceLineEndings(" | ")));

    /// <summary>The text with the mod's ranges, e.g. "+(30-33) to Spirit".</summary>
    public string Ranges(ModsDat.ModRecord mod)
    {
        var lines = Find(mod).Select(f => f.Section == null ? null : Format(f.Section, f.Values)).Where(t => !string.IsNullOrEmpty(t)).ToList();
        return lines.Count > 0 ? string.Join(", ", lines) : mod.Key; // a mod without a text still has to be told apart
    }

    /// <summary>Only the numbers of that text, e.g. "+(30-33)" or "(26-39) to (44-66)". The text itself when it has none.</summary>
    public string Values(ModsDat.ModRecord mod)
    {
        var numbers = Find(mod).Where(f => f.Section != null).Select(f => Numbers(f.Section, f.Values)).Where(n => n.Length > 0).ToList();
        return numbers.Count > 0 ? string.Join(", ", numbers) : Ranges(mod);
    }

    /// <summary>
    /// Each text of a mod that is on an item, with its numbers: what they are now, and what every roll gives.
    /// </summary>
    /// <param name="values">The item's, in the order of the mod's stats.</param>
    public IReadOnlyList<(string Text, double[] Now, double[][] Numbers)> Rolls(ModsDat.ModRecord mod, IReadOnlyList<int> values)
    {
        var now = (mod.StatNames ?? []).Zip(values).Where(s => s.First != null).GroupBy(s => s.First.MatchingStat)
            .ToDictionary(g => g.Key, g => g.First().Second);
        var lines = Find(mod).Where(f => f.Section != null).Select(f =>
        {
            var numbers = Slots(f.Section).Where(i => i < f.Values.Length && Shown(0, f.Section, i) != null && now.ContainsKey(f.Stats[i])).ToList();
            return (Format(f.Section, f.Values), numbers.Select(i => Shown(now[f.Stats[i]], f.Section, i).Value).ToArray(),
                numbers.Select(i => Enumerable.Range(Math.Min(f.Values[i].Min, f.Values[i].Max), Math.Abs(f.Values[i].Max - f.Values[i].Min) + 1)
                    .Select(v => Shown(v, f.Section, i).Value).ToArray()).ToArray());
        }).ToList();
        return lines.Count > 0 ? lines : [(mod.Key, [], [])];
    }

    /// <summary>Which of the stats the text has numbers of.</summary>
    private static IEnumerable<int> Slots(Section section)
    {
        var next = 0;
        return Slot.Matches(section.Text).Select(m => Index(m, ref next)).Distinct().ToList();
    }

    /// <summary>"{}" takes the values in order.</summary>
    private static int Index(Match slot, ref int next) =>
        slot.Groups[1].Length > 0 ? int.Parse(slot.Groups[1].Value, CultureInfo.InvariantCulture) : next++;

    /// <summary>A value as the game's tooltip rounds it, or null when it isn't shown as a number.</summary>
    private static double? Shown(int value, Section section, int index)
    {
        var handling = index < section.Handling.Length ? section.Handling[index] : StatHandling.NoFunction;
        var name = handling.ToString();
        var decimals = name.Contains("0dp") ? 0 : name.Contains("1dp") || handling == StatHandling.PerMinuteToPerSecond ? 1 : 2;
        return Convert(value, handling) is { } shown ? Math.Round(shown, decimals, MidpointRounding.AwayFromZero) : null;
    }

    public static IEnumerable<(StatsDat.StatRecord Stat, int Min, int Max)> Stats(ModsDat.ModRecord mod)
    {
        if (mod?.StatNames == null || mod.StatRange == null)
            yield break;
        for (var i = 0; i < Math.Min(mod.StatNames.Length, mod.StatRange.Length); i++)
            if (mod.StatNames[i] != null && mod.StatRange[i] != null)
                yield return (mod.StatNames[i], mod.StatRange[i].Min, mod.StatRange[i].Max);
    }

    /// <summary>
    /// The texts of the mod's stats, with the section that is for its values. A text can be for several stats. One that the
    /// mod has completely comes first. If a stat has none, the missing stats count as 0, as in the game: increased Physical
    /// Damage of weapons shares its text with "No Physical Damage".
    /// </summary>
    private IEnumerable<(Section Section, (int Min, int Max)[] Values, GameStat[] Stats)> Find(ModsDat.ModRecord mod)
    {
        var stats = Stats(mod).GroupBy(s => s.Stat.MatchingStat).ToDictionary(g => g.Key, g => (g.First().Min, g.First().Max));
        return stats.Keys.SelectMany(stat =>
        {
            if (!_byStat.TryGetValue(stat, out var entries))
                return Enumerable.Empty<Entry>();
            var complete = entries.Where(e => e.Stats.All(stats.ContainsKey)).ToList();
            return complete.Count > 0 ? complete : entries.Where(e => Fitting(e) != null).Take(1);
        }).Distinct().Select(e => (Fitting(e) ?? e.Sections.FirstOrDefault(), Values(e), e.Stats)).ToList();

        (int Min, int Max)[] Values(Entry e) => e.Stats.Select(s => stats.GetValueOrDefault(s)).ToArray();

        // Sections differ in the values they are for, e.g. "increased" above 0 and "reduced" below.
        Section Fitting(Entry e)
        {
            var values = Values(e);
            return e.Sections.FirstOrDefault(s => values.Select((v, i) => (v, i)).All(x =>
                x.i >= s.Ranges.Length || x.v.Max >= s.Ranges[x.i].Min && x.v.Max <= s.Ranges[x.i].Max));
        }
    }

    private static readonly Regex Slot = new(@"\{(\d*)(?::([^}]*))?\}");

    private static string Format(Section section, (int Min, int Max)[] values)
    {
        var next = 0;
        var text = Slot.Replace(section.Text, m => Fill(m, section, values, ref next));
        return Regex.Replace(text.ReplaceLineEndings(" / "), @"\[(?:[^\]|]*\|)?([^\]|]*)\]", "$1");
    }

    private static string Numbers(Section section, (int Min, int Max)[] values)
    {
        var (text, result, next, end) = (section.Text, "", 0, 0);
        foreach (Match m in Slot.Matches(text))
        {
            if (result.Length > 0)
                result += text[end..m.Index] == " to " ? " to " : ", ";
            result += Fill(m, section, values, ref next);
            end = m.Index + m.Length;
            if (end < text.Length && text[end] == '%')
                (result, end) = (result + "%", end + 1);
        }

        return result;
    }

    /// <param name="next">"{}" takes the values in order.</param>
    private static string Fill(Match slot, Section section, (int Min, int Max)[] values, ref int next)
    {
        var i = Index(slot, ref next);
        if (i >= values.Length)
            return "#";
        var handling = i < section.Handling.Length ? section.Handling[i] : StatHandling.NoFunction;
        var (a, b) = (Convert(values[i].Min, handling), Convert(values[i].Max, handling));
        if (a is not { } min || b is not { } max)
            return "#";
        if (Math.Abs(min) > Math.Abs(max))
            (min, max) = (max, min);
        var sign = slot.Groups[2].Value.Contains('+') ? max < 0 ? "-" : "+" : "";
        if (sign == "-")
            (min, max) = (-min, -max);
        return sign + (min == max ? Number(max) : $"({Number(min)}-{Number(max)})");
    }

    private static string Number(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>How the game shows a stat's value, or null for conversions that don't give a number.</summary>
    private static double? Convert(int v, StatHandling handling) => handling switch
    {
        StatHandling.NoFunction => v,
        StatHandling.Negate => -v,
        StatHandling.PerMinuteToPerSecond or StatHandling.PerMinuteToPerSecond0dp or StatHandling.PerMinuteToPerSecond1dp or
            StatHandling.PerMinuteToPerSecond2dp or StatHandling.PerMinuteToPerSecond2dpIfRequired => v / 60.0,
        StatHandling.PermyriadPerMinuteToPercentPerSecond => v / 6000.0,
        StatHandling.DecisecondsToSeconds or StatHandling.DivideByTen0dp or StatHandling.DivideByTen1dp or
            StatHandling.DivideByTen1dpIfRequired or StatHandling.LocationUnitsToMetres => v / 10.0,
        StatHandling.MillisecondsToSeconds or StatHandling.MillisecondsToSeconds0dp or StatHandling.MillisecondsToSeconds1dp or
            StatHandling.MillisecondsToSeconds2dp or StatHandling.MillisecondsToSeconds2dpIfRequired or
            StatHandling.DivideByOneThousand => v / 1000.0,
        StatHandling.DivideByOneHundred or StatHandling.DivideByOneHundred0dp or StatHandling.DivideByOneHundred1dp or
            StatHandling.DivideByOneHundred2dp or StatHandling.DivideByOneHundred2dpIfRequired => v / 100.0,
        StatHandling.DivideByOneHundredAndNegate => -v / 100.0,
        StatHandling.DivideByTwo0dp => v / 2.0,
        StatHandling.DivideByThree => v / 3.0,
        StatHandling.DivideByFour => v / 4.0,
        StatHandling.DivideByFive => v / 5.0,
        StatHandling.DivideBySix => v / 6.0,
        StatHandling.DivideByTwelve => v / 12.0,
        StatHandling.DivideByFifteen0dp => v / 15.0,
        StatHandling.DivideByTwenty => v / 20.0,
        StatHandling.DivideByFifty => v / 50.0,
        StatHandling.Double => v * 2.0,
        StatHandling.NegateAndDouble => v * -2.0,
        StatHandling.TimesOnePointFive => v * 1.5,
        StatHandling.MultiplyByFour => v * 4.0,
        StatHandling.MultiplyByFourAndNegate => v * -4.0,
        StatHandling.MultiplyByTen => v * 10.0,
        StatHandling.TimesTwenty => v * 20.0,
        StatHandling.InvertChance => 100.0 - v,
        _ => null
    };
}
