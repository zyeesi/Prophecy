using System;
using System.Collections.Generic;
using System.Linq;

namespace Prophecy.Crafting;

/// <summary>What the active omens do together, in sentences.</summary>
public static class OmenText
{
    private static readonly string[] Numbers = ["No", "One", "Two", "Three", "Four", "Five", "Six"];

    private static string Number(int count) => count < Numbers.Length ? Numbers[count] : count.ToString();

    /// <param name="p">Null for the Divine Orb.</param>
    public static IReadOnlyList<string> Of(Omens omens, Prediction p)
    {
        var result = new List<string>();
        if (omens.OnlyImplicits)
            result.Add("Only implicit modifiers will get new values.");
        if (omens.Active.Count == 0 || p == null)
            return result;

        if (p.Kind == OrbKind.Desecrate && omens.Adds is { } hidden)
            result.Add($"The desecrated modifier will be a {Side(hidden)}.");
        if (p.Kind == OrbKind.Random && (omens.Adds != null || omens.Count > 1))
            result.Add(Added(p.Adds, omens.Count, omens.Adds is { } adds ? Side(adds) + " " : ""));

        var removes = omens.Removes is { } side ? Side(side) + " " : "";
        if (omens.RemovesLowest)
            result.Add($"The {removes}modifier with the lowest level will be removed.");
        else if (omens.Removes != null || omens.RemovesDesecrated)
            result.Add($"One random {(omens.RemovesDesecrated ? "desecrated " : "")}{removes}modifier will be removed.");

        if (omens.UsesQuality)
            result.Add(p.Quality is { } quality ? $"{quality.Mods} have {quality.Multiplier.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)} times the weight."
                : "The item has no catalyst quality to use up.");
        return result;
    }

    private static string Added(int count, int wanted, string kind) => count < wanted
        ? $"Only {Number(count).ToLowerInvariant()} random {kind}modifier{(count == 1 ? "" : "s")} will be added, because there is no room for more."
        : $"{Number(count)} random {kind}modifier{(count == 1 ? "" : "s")} will be added.";

    private static string Side(bool prefix) => prefix ? "prefix" : "suffix";
}
