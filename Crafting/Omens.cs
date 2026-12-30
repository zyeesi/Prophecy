using System;
using System.Collections.Generic;
using System.Linq;

namespace Prophecy.Crafting;

/// <summary>What the active omens change about the next use of an orb.</summary>
public sealed record Omens
{
    public static readonly Omens None = new();

    /// <summary>The names of those that count for the orb, and what they do.</summary>
    public IReadOnlyList<string> Active { get; init; } = [];
    /// <summary>The names of those that the orb triggers as well, but that aren't in the odds.</summary>
    public IReadOnlyList<string> Unknown { get; init; } = [];
    /// <summary>Why they can't be used together, or null.</summary>
    public string Conflict { get; init; }

    /// <summary>The mods it adds: only prefixes (true), only suffixes, or either (null).</summary>
    public bool? Adds { get; init; }
    /// <summary>The same for the mods it removes.</summary>
    public bool? Removes { get; init; }
    /// <summary>How many mods it adds, if there is room for them.</summary>
    public int Count { get; init; } = 1;
    /// <summary>It removes the mod with the lowest level.</summary>
    public bool RemovesLowest { get; init; }
    /// <summary>It removes only desecrated mods.</summary>
    public bool RemovesDesecrated { get; init; }
    /// <summary>The catalyst quality is used up to make mods of its type likelier.</summary>
    public bool UsesQuality { get; init; }
    /// <summary>A Divine Orb changes only implicit mods.</summary>
    public bool OnlyImplicits { get; init; }

    private const string Root = "Metadata/Items/Currency/";

    /// <summary>What the names of omens start with, and the currencies that trigger them.</summary>
    private static readonly (string Start, Func<Orb, bool> For)[] Triggers =
    [
        ("OmenOnExalt", o => o is { Kind: OrbKind.Random, Needs: Rarity.Rare, Removes: false }),
        ("OmenOnRegal", o => o is { Kind: OrbKind.Random, Needs: Rarity.Magic, Makes: Rarity.Rare }),
        ("OmenOnChaos", o => o is { Kind: OrbKind.Random, Removes: true }),
        ("OmenOnPerfectEssence", o => o is { Kind: OrbKind.Essence, Removes: true }),
        ("OmenOnAnnul", o => o.Kind == OrbKind.Remove), ("OmenOnVaal", o => o.Kind == OrbKind.Corrupt),
        ("OmenOnDivine", o => o.Kind == OrbKind.Divine), ("OmenOnAbyss", o => o.Kind == OrbKind.Desecrate)
    ];

    /// <summary>They only change what a desecrated mod can be when it is revealed, or a waystone.</summary>
    private static readonly string[] WithoutEffect = ["OmenOnAbyssRerollOptions", "OmenOnChaosMap"];

    /// <summary>
    /// Only omens that can still be found. Those that no longer drop are left out on purpose: Corruption, both of Coronation,
    /// Greater Annulment, and the Homogenising ones.
    /// </summary>
    private static readonly Dictionary<string, Func<Omens, Omens>> Effects = new()
    {
        ["OmenOnExaltAddPrefixes"] = o => o with { Adds = true }, ["OmenOnExaltAddSuffixes"] = o => o with { Adds = false },
        ["OmenOnAbyssAddPrefixes"] = o => o with { Adds = true }, ["OmenOnAbyssAddSuffixes"] = o => o with { Adds = false },
        ["OmenOnChaosPrefix"] = o => o with { Removes = true }, ["OmenOnChaosSuffix"] = o => o with { Removes = false },
        ["OmenOnAnnulRemovePrefixes"] = o => o with { Removes = true }, ["OmenOnAnnulRemoveSuffixes"] = o => o with { Removes = false },
        ["OmenOnPerfectEssencePrefix"] = o => o with { Removes = true }, ["OmenOnPerfectEssenceSuffix"] = o => o with { Removes = false },
        ["OmenOnExaltAddTwoMods"] = o => o with { Count = 2 },
        ["OmenOnChaosLowestLevelMod"] = o => o with { RemovesLowest = true },
        ["OmenOnAnnulRemoveAbyssMod"] = o => o with { RemovesDesecrated = true },
        ["OmenOnExaltConsumeQuality"] = o => o with { UsesQuality = true },
        ["OmenOnDivineRerollImplicits"] = o => o with { OnlyImplicits = true }
    };

    /// <param name="active">The metadata paths and names of the omens that are active, whatever they are for.</param>
    public static Omens For(Orb orb, IEnumerable<(string Path, string Name)> active)
    {
        var result = None;
        var (known, unknown) = (new List<string>(), new List<string>());
        foreach (var (path, name) in active.DistinctBy(o => o.Path))
        {
            if (!path.StartsWith(Root, StringComparison.Ordinal))
                continue;
            var key = path[Root.Length..];
            if (WithoutEffect.Any(key.StartsWith) || !Triggers.Any(t => key.StartsWith(t.Start, StringComparison.Ordinal) && t.For(orb)))
                continue;
            if (!Effects.TryGetValue(key, out var effect))
            {
                unknown.Add(name);
                continue;
            }

            var next = effect(result);
            if (result.Adds != null && next.Adds != result.Adds || result.Removes != null && next.Removes != result.Removes)
                result = result with { Conflict = "This combination of Omens is not valid" };
            else
                result = next;
            known.Add(name);
        }

        return known.Count + unknown.Count == 0 ? None : result with
        {
            Active = known, Unknown = unknown, Conflict = result.Conflict == null ? null : $"{result.Conflict}:\n{string.Join("\n", known)}"
        };
    }
}

/// <summary>Catalyst quality of an item.</summary>
/// <param name="Tag">The type of the mods it is for, such as "lightning".</param>
/// <param name="Name">As in the game's tooltip, such as "Quality (Lightning Modifiers)".</param>
public sealed record CatalystQuality(string Tag, string Name, int Amount)
{
    /// <summary>The mods it is for, as in the tooltip: "Lightning modifiers".</summary>
    public string Mods
    {
        get
        {
            var (from, to) = (Name.IndexOf('('), Name.LastIndexOf(')'));
            return from >= 0 && to > from ? Name[(from + 1)..to].Replace(" Modifiers", " modifiers") : $"{Tag} modifiers";
        }
    }

    private const int Usual = 20; // the maximum without anything that raises it

    /// <summary>
    /// How much likelier it makes a mod of that type when an omen uses it up. Not in the game's files: this is what Craft of
    /// Exile uses, 5 times at 20%.
    /// </summary>
    public double Multiplier => 1 + 0.2 * Math.Min(Amount, Usual) + 0.12 * Math.Max(0, Amount - Usual);
}
